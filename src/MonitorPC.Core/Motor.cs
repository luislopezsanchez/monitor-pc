using System.Diagnostics;
using System.Management;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32;

namespace MonitorPC.Core;

/// <summary>
/// Recolector único de métricas. Un hilo en segundo plano toma una muestra por segundo
/// y la publica; el widget y el panel solo leen. Cada fuente va aislada: si una falla, el resto sigue.
/// </summary>
public sealed class Motor : IDisposable
{
    public event Action<Instantanea>? Muestra;
    public Instantanea? Ultima { get; private set; }
    public Equipo Equipo { get; private set; } = new("", Environment.ProcessorCount, 0, "", false);
    /// <summary>La lista de procesos solo se calcula cuando alguien la está mirando.</summary>
    public volatile bool ConProcesos;
    /// <summary>Lo mismo, pedido por la vista ampliada del widget.</summary>
    public volatile bool ConProcesosWidget;
    /// <summary>Interruptores de diagnóstico para medir el coste de cada fuente.</summary>
    public bool UsarSensores = true, UsarContadoresGpu = true, UsarFps = true;
    /// <summary>Recibe avisos de diagnóstico del motor (p. ej. un paso que tarda demasiado).</summary>
    public static Action<string>? Traza;
    readonly Stopwatch _paso = new();
    string _lento = "";
    int _trazas;
    Timer? _vigia;
    InfoTorvix _torvix = InfoTorvix.Ninguno;
    void EnFondo(string nombre, Action a, Func<bool> ocupado, Action<bool> poner)
    {
        if (ocupado()) return;
        poner(true);
        Task.Run(() =>
        {
            var sw = Stopwatch.StartNew();
            Seguro(a);
            if (sw.ElapsedMilliseconds > 3000 && _trazas++ < 20) Traza?.Invoke($"paso lento (en segundo plano): {nombre} {sw.ElapsedMilliseconds} ms");
            poner(false);
        });
    }

    void Medir(string nombre, Action a)
    {
        _paso.Restart();
        _lento = nombre;
        Seguro(a);
        _paso.Stop();
        if (_paso.ElapsedMilliseconds > 1500 && _trazas++ < 20) Traza?.Invoke($"paso lento: {nombre} {_paso.ElapsedMilliseconds} ms");
    }

    public readonly Serie SCpu = new(), SRam = new(), SGpu = new(), SVram = new(), SBajada = new(), SSubida = new(),
        SLectura = new(), SEscritura = new(), STempCpu = new(), STempGpu = new(), SActividad = new(), SGhz = new();

    readonly ManualResetEvent _fin = new(false);
    Thread? _hilo;
    bool _admin;

    Pdh _pdh = null!;
    IntPtr _cCpu, _cHilos, _cRend, _cGpuMotor, _cGpuDed, _cGpuComp, _cDiscoL, _cDiscoE, _cDiscoIdle;
    // Tendencias para el diagnóstico: programas que acaparan CPU o crecen en memoria, y apagados inesperados.
    readonly Dictionary<string, (DateTime Desde, double Cpu)> _cpuAlta = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, List<(DateTime T, double Ram)>> _ramHist = new(StringComparer.OrdinalIgnoreCase);
    Tendencia? _sostCpu, _creceRam;
    int? _apagados;
    volatile bool _ocupApag;
    readonly Sensores _sens = new();
    readonly Fps _fps = new();
    Adaptador? _gpuAd;
    int _baseMhz;

    readonly List<(int Orden, double Uso)> _hilos = [];
    readonly Dictionary<string, double> _motores = [];
    readonly Dictionary<string, int> _engIdx = [];
    readonly Dictionary<long, double> _pidEng = [];
    readonly Dictionary<int, string?> _nomPid = [];
    readonly Dictionary<int, double> _lect = [], _escr = [];
    // Se sustituyen enteros desde el hilo de segundo plano: el bucle de muestras nunca los ve a medio escribir.
    Dictionary<int, double?> _tempIoctl = [];
    Dictionary<int, long?> _tamDisco = [];
    volatile bool _ocupTopo, _ocupDiscos;
    List<(int Numero, string Nombre, string Bus, bool Sistema, List<Volumen> Volumenes)> _topo = [];
    Volumen? _volSistema;
    int? _bateria; bool? _enchufado;

    NetworkInterface[] _redes = [];
    long _redPrevB = -1, _redPrevS = -1, _sesionB, _sesionS;
    string? _redNombre, _redIp; long? _redEnlace;

    readonly Dictionary<int, TimeSpan> _prevCpu = [];
    long _prevProcTicks;
    IReadOnlyList<Proceso> _topCpu = [], _topRam = [];

    public void Iniciar()
    {
        // Vigía: si un paso lleva más de 5 s sin terminar, lo anota (un paso colgado no llegaría a anotarse solo).
        _vigia = new Timer(_ => { if (_paso.IsRunning && _paso.ElapsedMilliseconds > 5000 && _trazas++ < 20) Traza?.Invoke($"bloqueado en: {_lento} ({_paso.ElapsedMilliseconds / 1000} s)"); }, null, 5000, 5000);
        _hilo = new Thread(Bucle) { IsBackground = true, Name = "Motor", Priority = ThreadPriority.BelowNormal };
        _hilo.Start();
    }

    public void Dispose()
    {
        _fin.Set();
        _hilo?.Join(3000);
    }

    static void Seguro(Action a) { try { a(); } catch { } }

    void Bucle()
    {
        Seguro(Preparar);
        var sw = Stopwatch.StartNew();
        long proximo = 1000, n = 0;
        while (!_fin.WaitOne((int)Math.Max(0, proximo - sw.ElapsedMilliseconds)))
        {
            proximo += 1000;
            if (proximo < sw.ElapsedMilliseconds) proximo = sw.ElapsedMilliseconds + 1000; // tras suspender el equipo
            Seguro(() => Tick(n));
            n++;
        }
        _sens.Dispose();
        _fps.Dispose();
        _pdh?.Dispose();
    }

    void Preparar()
    {
        _admin = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
        const string clave = @"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0";
        string cpu = Registry.GetValue(clave, "ProcessorNameString", null)?.ToString()?.Trim() ?? "Procesador";
        _baseMhz = Registry.GetValue(clave, "~MHz", null) is int m ? m : 0;
        string modulos = "";
        Seguro(() =>
        {
            var l = new List<string>();
            using var s = new ManagementObjectSearcher("select Capacity,Speed,ConfiguredClockSpeed from Win32_PhysicalMemory");
            foreach (ManagementObject o in s.Get())
                l.Add($"{Util.Tam(Convert.ToDouble(o["Capacity"]))} a {o["ConfiguredClockSpeed"] ?? o["Speed"]} MHz");
            modulos = string.Join(" + ", l);
        });
        Equipo = new(cpu, Environment.ProcessorCount, _baseMhz, modulos, _admin);

        _pdh = new Pdh();
        _cCpu = _pdh.Add(@"\Processor Information(_Total)\% Processor Utility");
        if (_cCpu == IntPtr.Zero) _cCpu = _pdh.Add(@"\Processor(_Total)\% Processor Time");
        _cHilos = _pdh.Add(@"\Processor Information(*)\% Processor Utility");
        if (_cHilos == IntPtr.Zero) _cHilos = _pdh.Add(@"\Processor(*)\% Processor Time");
        _cRend = _pdh.Add(@"\Processor Information(_Total)\% Processor Performance");
        if (UsarContadoresGpu)
        {
            _cGpuMotor = _pdh.Add(@"\GPU Engine(*)\Utilization Percentage");
            _cGpuDed = _pdh.Add(@"\GPU Adapter Memory(*)\Dedicated Usage");
            _cGpuComp = _pdh.Add(@"\GPU Adapter Memory(*)\Shared Usage");
        }
        _cDiscoL = _pdh.Add(@"\PhysicalDisk(*)\Disk Read Bytes/sec");
        _cDiscoE = _pdh.Add(@"\PhysicalDisk(*)\Disk Write Bytes/sec");
        _cDiscoIdle = _pdh.Add(@"\PhysicalDisk(*)\% Idle Time");
        _pdh.Collect();

        // GPU principal: la real con más memoria dedicada. Si solo hay integrada, esa.
        Seguro(() => _gpuAd = Dxgi.Enumerar().Where(a => !a.Software && !a.Nombre.Contains("Basic Render"))
            .OrderByDescending(a => a.VramDedicada).FirstOrDefault());
        Seguro(() => _torvix = TorvixLocal.Leer());
        // La primera vez, antes de la primera muestra: así nunca sale un widget sin discos ni red.
        Seguro(Topologia); Seguro(ElegirRed);
        if (UsarSensores) Seguro(() => _sens.Abrir(_admin, _gpuAd?.Nombre));
        if (_admin && UsarFps) Seguro(() => _fps.Abrir());
    }

    void Tick(long n)
    {
        _pdh.Collect();
        // Lo lento (discos que despiertan, lectura S.M.A.R.T.) va en segundo plano: el widget no se congela.
        if (n % 30 == 0 && n > 0) { EnFondo("topología", Topologia, () => _ocupTopo, v => _ocupTopo = v); Medir("red", ElegirRed); }
        if (n % 5 == 0 && n > 0) Medir("torvix", () => _torvix = TorvixLocal.Leer());
        if (n % 3 == 0 && !_ocupDiscos) Medir("sensores", _sens.Rapido); // la fuente más cara del motor: cada 3 s
        if (_admin && _sens.HayDiscos && n % 300 == 2) EnFondo("discos", _sens.LeerDiscos, () => _ocupDiscos, v => _ocupDiscos = v);
        if (ConProcesos || ConProcesosWidget) { if (n % 2 == 0) Medir("procesos", Procesos); }
        else if (n % 10 == 0) Medir("procesos", Procesos); // también sin mirarlos: así se detectan programas que acaparan
        if (n % 1800 == 20) EnFondo("apagados", LeerApagados, () => _ocupApag, v => _ocupApag = v); // cada 30 min

        // CPU
        double? cpu = Util.Porc(_pdh.Valor(_cCpu));
        _hilos.Clear();
        _pdh.Recorrer(_cHilos, (nom, v) =>
        {
            if (!nom.Contains("_Total", StringComparison.Ordinal)) _hilos.Add((Util.OrdenHilo(nom), Math.Clamp(v, 0, 100)));
        });
        _hilos.Sort((a, b) => a.Orden.CompareTo(b.Orden));
        var hilos = new double[_hilos.Count];
        for (int i = 0; i < hilos.Length; i++) hilos[i] = _hilos[i].Uso;
        double? ghz = _pdh.Valor(_cRend) is double p && _baseMhz > 0 && p > 0 ? _baseMhz * p / 100000.0 : null;

        // Memoria
        double ramTotal = 0, ramUsada = 0; double? cache = null, comp = null, limite = null;
        var ms = new Nativo.MEMORYSTATUSEX { dwLength = 64 };
        if (Nativo.GlobalMemoryStatusEx(ref ms)) { ramTotal = ms.ullTotalPhys; ramUsada = ms.ullTotalPhys - ms.ullAvailPhys; }
        var pi = new Nativo.PERFORMANCE_INFORMATION { cb = (uint)Marshal.SizeOf<Nativo.PERFORMANCE_INFORMATION>() };
        if (Nativo.GetPerformanceInfo(ref pi, pi.cb))
        {
            double pag = pi.PageSize;
            cache = pi.SystemCache * pag; comp = pi.CommitTotal * pag; limite = pi.CommitLimit * pag;
        }

        // GPU
        Gpu? gpu = null;
        if (_gpuAd != null)
        {
            string luid = _gpuAd.Luid;
            _motores.Clear();
            var mot = _motores.GetAlternateLookup<ReadOnlySpan<char>>();
            var eng = _engIdx.GetAlternateLookup<ReadOnlySpan<char>>();
            _pidEng.Clear();
            _pdh.Recorrer(_cGpuMotor, (nom, v) =>
            {
                if (!nom.Contains(luid, StringComparison.OrdinalIgnoreCase)) return;
                int i = nom.IndexOf("engtype_");
                if (i < 0) return;
                var k = nom[(i + 8)..];
                mot.TryGetValue(k, out double a);
                mot[k] = a + v;
                // Por proceso: «pid_1234_luid_..._engtype_3D». Se suma por motor y luego se toma el motor más cargado.
                if (v <= 0 || !nom.StartsWith("pid_")) return;
                int f = nom[4..].IndexOf('_');
                if (f <= 0 || !int.TryParse(nom.Slice(4, f), out int pid)) return;
                if (!eng.TryGetValue(k, out int ix)) { ix = _engIdx.Count; eng[k] = ix; }
                long clave = (long)pid * 64 + ix;
                _pidEng.TryGetValue(clave, out double b);
                _pidEng[clave] = b + v;
            });
            double? uso = _motores.Count > 0 ? Util.Porc(_motores.Values.Max()) : _sens.GpuCarga;
            double? ded = null, compartida = null;
            _pdh.Recorrer(_cGpuDed, (nom, v) => { if (nom.Contains(luid, StringComparison.OrdinalIgnoreCase)) ded = v; });
            _pdh.Recorrer(_cGpuComp, (nom, v) => { if (nom.Contains(luid, StringComparison.OrdinalIgnoreCase)) compartida = v; });
            bool dedicada = _gpuAd.VramDedicada > 600_000_000;
            var motores = _motores.Where(m => m.Value >= 0.5).OrderByDescending(m => m.Value).Take(6).ToList();
            gpu = new Gpu(_gpuAd.Nombre, dedicada, uso, dedicada ? ded : null, dedicada ? _gpuAd.VramDedicada : null, compartida,
                _sens.GpuTemp, _sens.GpuVatios, _sens.GpuRelojNucleo, _sens.GpuRelojMemoria, _sens.GpuVentilador, motores);
        }

        // Discos
        _lect.Clear(); _escr.Clear();
        _pdh.Recorrer(_cDiscoL, (nom, v) => { if (Util.NumeroDisco(nom) is int d) _lect[d] = v; });
        _pdh.Recorrer(_cDiscoE, (nom, v) => { if (Util.NumeroDisco(nom) is int d) _escr[d] = v; });
        var discos = new List<Disco>(_topo.Count);
        foreach (var t in _topo)
        {
            double? temp = _tempIoctl.GetValueOrDefault(t.Numero), vida = null;
            var tam = _tamDisco.GetValueOrDefault(t.Numero);
            foreach (var s in _sens.Discos)
            {
                bool igual = Util.NombresCoinciden(s.Nombre, t.Nombre)
                    || (tam is long b && s.TamGb is double g && Math.Abs(b / 1e9 - g) / g < 0.01);
                if (!igual) continue;
                temp = s.Temp ?? temp; vida = s.Vida;
                break;
            }
            discos.Add(new Disco(t.Numero, t.Nombre, t.Bus, t.Sistema, t.Volumenes,
                _lect.TryGetValue(t.Numero, out var l) ? l : null, _escr.TryGetValue(t.Numero, out var e) ? e : null, temp, vida));
        }
        var sis = discos.FirstOrDefault(d => d.EsSistema);
        // Actividad del disco del sistema (% del tiempo ocupado): al 100 % el equipo se nota lento.
        double? actividad = null;
        if (sis != null)
        {
            int num = sis.Numero;
            _pdh.Recorrer(_cDiscoIdle, (nom, v) => { if (Util.NumeroDisco(nom) == num) actividad = Math.Clamp(100 - v, 0, 100); });
        }

        // Red
        double? bajada = null, subida = null;
        Seguro(() =>
        {
            if (_redes.Length == 0) return;
            long b = 0, s = 0;
            foreach (var r in _redes) { var st = r.GetIPStatistics(); b += st.BytesReceived; s += st.BytesSent; }
            if (_redPrevB >= 0 && b >= _redPrevB && s >= _redPrevS)
            {
                bajada = b - _redPrevB; subida = s - _redPrevS;
                _sesionB += b - _redPrevB; _sesionS += s - _redPrevS;
            }
            _redPrevB = b; _redPrevS = s;
        });

        IReadOnlyList<Proceso> topGpu = [];
        Medir("gpu-procesos", () => topGpu = ProcesosGpu());
        LecturaFps? fps = null;
        Medir("fps", () => fps = _fps.Leer());

        var ins = new Instantanea
        {
            Hora = DateTime.Now,
            NivelSensores = !_admin ? 1 : _sens.CpuConSensores ? 3 : 2,
            CpuUso = cpu, CpuHilos = hilos, CpuGhz = ghz, CpuTemp = _sens.CpuTemp, CpuVatios = _sens.CpuVatios,
            RamTotal = ramTotal, RamUsada = ramUsada, RamCache = cache, RamComprometida = comp, RamLimite = limite,
            Gpu = gpu, Fps = fps, Discos = discos, VolumenSistema = _volSistema,
            RedBajada = bajada, RedSubida = subida, RedSesionBajada = _sesionB, RedSesionSubida = _sesionS,
            RedAdaptador = _redNombre, RedIp = _redIp, RedEnlaceMbps = _redEnlace,
            Bateria = _bateria, Enchufado = _enchufado,
            Ventiladores = _sens.Ventiladores, TopCpu = _topCpu, TopRam = _topRam, TopGpu = topGpu, Torvix = _torvix,
            CpuBaseGhz = _baseMhz > 0 ? _baseMhz / 1000.0 : null, DiscoActividad = actividad,
            CpuSostenida = _sostCpu, MemoriaCreciente = _creceRam, ApagadosInesperados = _apagados,
        };

        SCpu.Add(cpu); SRam.Add(ramTotal > 0 ? ins.RamPorc : null); SGpu.Add(gpu?.Uso);
        SVram.Add(gpu is { VramTotal: > 0, VramUsada: not null } ? 100 * gpu.VramUsada / gpu.VramTotal : null);
        SBajada.Add(bajada); SSubida.Add(subida); SLectura.Add(sis?.Lectura); SEscritura.Add(sis?.Escritura);
        STempCpu.Add(ins.CpuTemp); STempGpu.Add(gpu?.Temp); SActividad.Add(actividad); SGhz.Add(ghz);

        Ultima = ins;
        Medir("muestra", () => Muestra?.Invoke(ins));
    }

    /// <summary>Discos físicos, volúmenes, temperaturas básicas y batería. Cada 30 s: detecta USB que entran y salen.</summary>
    void Topologia()
    {
        string letraSis = Path.GetPathRoot(Environment.SystemDirectory)![..2];
        var porDisco = new Dictionary<int, List<Volumen>>();
        _volSistema = null;
        foreach (var d in DriveInfo.GetDrives())
        {
            try
            {
                if (!d.IsReady || d.DriveType is not (DriveType.Fixed or DriveType.Removable)) continue;
                string letra = d.Name[..2];
                var v = new Volumen(letra, d.VolumeLabel, d.TotalSize, d.TotalFreeSpace);
                if (letra.Equals(letraSis, StringComparison.OrdinalIgnoreCase)) _volSistema = v;
                int n = Nativo.DiscoDeVolumen(letra);
                if (n < 0) continue;
                if (!porDisco.TryGetValue(n, out var l)) porDisco[n] = l = [];
                l.Add(v);
            }
            catch { }
        }
        var topo = new List<(int, string, string, bool, List<Volumen>)>();
        var temps = new Dictionary<int, double?>();
        var tams = new Dictionary<int, long?>(_tamDisco);
        foreach (var (n, vols) in porDisco.OrderBy(k => k.Key))
        {
            var info = Nativo.InfoDisco(n);
            bool sis = vols.Any(v => v.Letra.Equals(letraSis, StringComparison.OrdinalIgnoreCase));
            topo.Add((n, info?.Nombre ?? $"Disco {n}", info?.Bus ?? "?", sis, vols));
            temps[n] = Nativo.TemperaturaDisco(n);
            if (_admin && !tams.ContainsKey(n)) tams[n] = Nativo.TamanoDisco(n);
        }
        _tempIoctl = temps; _tamDisco = tams;
        _topo = topo;

        if (Nativo.GetSystemPowerStatus(out var ps) && ps.BatteryFlag != 128 && ps.BatteryFlag != 255 && ps.BatteryLifePercent <= 100)
        {
            _bateria = ps.BatteryLifePercent; _enchufado = ps.ACLineStatus == 1;
        }
        else { _bateria = null; _enchufado = null; }
    }

    /// <summary>Adaptadores con salida a la red (puerta de enlace). Evita contar dos veces el tráfico de adaptadores virtuales.</summary>
    void ElegirRed()
    {
        var todas = NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up
                && n.NetworkInterfaceType is not (NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel)).ToList();
        var conPuerta = todas.Where(n => { try { return n.GetIPProperties().GatewayAddresses.Count > 0; } catch { return false; } }).ToList();
        var elegidas = (conPuerta.Count > 0 ? conPuerta : todas).ToArray();
        string ids = string.Join("|", elegidas.Select(e => e.Id)), antes = string.Join("|", _redes.Select(e => e.Id));
        if (ids != antes) { _redPrevB = _redPrevS = -1; }
        _redes = elegidas;
        var p = elegidas.FirstOrDefault();
        _redNombre = p?.Description;
        _redEnlace = p != null && p.Speed > 0 ? p.Speed / 1_000_000 : null;
        _redIp = p?.GetIPProperties().UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork)?.Address.ToString();
    }

    /// <summary>Junta las copias de un mismo programa, como el Administrador de tareas.</summary>
    static List<Proceso> Agrupar(IEnumerable<Proceso> l, Func<Proceso, double> orden) =>
        l.GroupBy(p => p.Nombre, StringComparer.OrdinalIgnoreCase)
         .Select(g => new Proceso(g.Key, g.First().Id, Math.Min(100, g.Sum(x => x.Cpu)), g.Sum(x => x.Ram)) { Ids = g.Select(x => x.Id).ToArray() })
         .OrderByDescending(orden).Take(8).ToList();

    List<Proceso> ProcesosGpu()
    {
        var porPid = new Dictionary<int, double>();
        foreach (var (clave, v) in _pidEng)
        {
            int pid = (int)(clave / 64);
            if (!porPid.TryGetValue(pid, out double m) || v > m) porPid[pid] = v;
        }
        if (_nomPid.Count > 400) _nomPid.Clear();
        var l = new List<Proceso>();
        foreach (var (pid, v) in porPid.OrderByDescending(k => k.Value).Take(12))
        {
            if (v < 0.5) break;
            if (!_nomPid.TryGetValue(pid, out var n))
            {
                try { using var p = Process.GetProcessById(pid); n = p.ProcessName; } catch { n = null; }
                _nomPid[pid] = n;
            }
            if (n != null) l.Add(new Proceso(n, pid, Math.Min(100, v), 0));
        }
        return Agrupar(l, p => p.Cpu);
    }

    void Procesos()
    {
        long ahora = Stopwatch.GetTimestamp();
        double seg = _prevProcTicks == 0 ? 0 : (ahora - _prevProcTicks) / (double)Stopwatch.Frequency;
        _prevProcTicks = ahora;
        var lista = new List<Proceso>(512);
        var vistos = new HashSet<int>();
        foreach (var p in Process.GetProcesses())
        {
            try
            {
                if (p.Id == 0) continue;
                var t = p.TotalProcessorTime;
                double uso = 0;
                if (seg > 0 && _prevCpu.TryGetValue(p.Id, out var antes) && t >= antes)
                    uso = (t - antes).TotalSeconds / seg / Environment.ProcessorCount * 100;
                _prevCpu[p.Id] = t;
                vistos.Add(p.Id);
                lista.Add(new Proceso(p.ProcessName, p.Id, Math.Clamp(uso, 0, 100), p.WorkingSet64));
            }
            catch { }
            finally { p.Dispose(); }
        }
        foreach (var id in _prevCpu.Keys.Where(k => !vistos.Contains(k)).ToList()) _prevCpu.Remove(id);
        _topCpu = Agrupar(lista, p => p.Cpu);
        _topRam = Agrupar(lista, p => p.Ram);
        if (seg > 0) Tendencias();
    }

    // Programas fuera de lo normal: CPU alta sostenida (≥ 25 % del total durante 3 min) o memoria que no para de crecer.
    void Tendencias()
    {
        var ahora = DateTime.Now;
        var altos = _topCpu.Where(p => p.Cpu >= 25 && p.Nombre is not ("Idle" or "System" or "MonitorPC")).ToList();
        foreach (var k in _cpuAlta.Keys.Where(k => !altos.Any(p => p.Nombre.Equals(k, StringComparison.OrdinalIgnoreCase))).ToList()) _cpuAlta.Remove(k);
        foreach (var p in altos)
            _cpuAlta[p.Nombre] = _cpuAlta.TryGetValue(p.Nombre, out var a) ? (a.Desde, (a.Cpu + p.Cpu) / 2) : (ahora, p.Cpu);
        _sostCpu = _cpuAlta.Where(k => ahora - k.Value.Desde >= TimeSpan.FromMinutes(3)).OrderByDescending(k => k.Value.Cpu)
            .Select(k => new Tendencia(k.Key, k.Value.Cpu, 0, (int)(ahora - k.Value.Desde).TotalMinutes)).FirstOrDefault();

        // Memoria: se guarda la de los que más ocupan durante 20 minutos.
        foreach (var p in _topRam)
        {
            if (!_ramHist.TryGetValue(p.Nombre, out var l)) _ramHist[p.Nombre] = l = [];
            l.Add((ahora, p.Ram));
        }
        foreach (var (k, l) in _ramHist.ToList())
        {
            l.RemoveAll(x => ahora - x.T > TimeSpan.FromMinutes(20));
            if (l.Count == 0) _ramHist.Remove(k);
        }
        Tendencia? crece = null;
        foreach (var (k, l) in _ramHist)
        {
            if (l.Count < 6 || l[^1].T - l[0].T < TimeSpan.FromMinutes(5)) continue;
            double ini = l[0].Ram, fin = l[^1].Ram;
            bool sigue = l[^1].Ram >= l[^2].Ram && l[^2].Ram >= l[^3].Ram;
            if (fin - ini >= 1.5e9 && fin >= 2 * ini && sigue && (crece == null || fin - ini > crece.Valor - crece.Desde))
                crece = new Tendencia(k, fin, ini, (int)(l[^1].T - l[0].T).TotalMinutes);
        }
        _creceRam = crece;
    }

    // Apagados sin cerrar bien en 7 días (evento 41 de Kernel-Power en el registro del sistema).
    void LeerApagados()
    {
        try
        {
            var q = new System.Diagnostics.Eventing.Reader.EventLogQuery("System", System.Diagnostics.Eventing.Reader.PathType.LogName,
                "*[System[Provider[@Name='Microsoft-Windows-Kernel-Power'] and (EventID=41) and TimeCreated[timediff(@SystemTime) <= 604800000]]]");
            using var r = new System.Diagnostics.Eventing.Reader.EventLogReader(q);
            int n = 0;
            for (var e = r.ReadEvent(); e != null; e = r.ReadEvent()) { n++; e.Dispose(); }
            _apagados = n;
        }
        catch { _apagados = null; }
    }
}
