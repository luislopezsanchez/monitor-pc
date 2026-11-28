using System.Diagnostics;
using System.Runtime.InteropServices;

namespace MonitorPC.Core;

public sealed record LecturaFps(double Fps, int Pid, string App, bool PantallaCompleta);

/// <summary>
/// Fotogramas por segundo de la aplicación en uso, contando los eventos «Present» de Windows (ETW).
/// Es el mismo método que usa PresentMon. Exige administrador; sin él, no hay dato.
/// </summary>
public sealed class Fps : IDisposable
{
    const string Sesion = "MonitorPC-FPS";
    const uint DxgKrnl = 0x802EC45A, Dxgi = 0xCA11C036, D3D9 = 0x783ACA0A;
    static readonly Guid GDxgKrnl = new("802ec45a-1e99-4b83-9920-87c98277ba9d"),
        GDxgi = new("ca11c036-0102-4a2d-a6ad-f03cfed5d3c9"), GD3D9 = new("783aca0a-790e-4d7f-8451-aa850511c6b9");

    delegate void Retorno(IntPtr registro);

    ulong _sesion, _traza = ulong.MaxValue;
    IntPtr _log, _nombre;
    Retorno? _cb;
    Thread? _hilo;
    readonly object _l = new();
    Dictionary<int, int> _api = [], _nucleo = [];
    long _t0;
    readonly Dictionary<int, string> _nombres = [];
    readonly int _yo = Environment.ProcessId;

    public bool Activo { get; private set; }
    /// <summary>Presentaciones por proceso del último intervalo (diagnóstico).</summary>
    public IReadOnlyDictionary<int, int> Cuentas { get; private set; } = new Dictionary<int, int>();

    static IntPtr Cero(int n)
    {
        var p = Marshal.AllocHGlobal(n);
        Marshal.Copy(new byte[n], 0, p, n);
        return p;
    }

    static IntPtr Propiedades()
    {
        const int tam = 120 + 1024;
        var p = Cero(tam);
        Marshal.WriteInt32(p, 0, tam);       // Wnode.BufferSize
        Marshal.WriteInt32(p, 40, 1);        // Wnode.ClientContext: reloj de alta resolución
        Marshal.WriteInt32(p, 44, 0x20000);  // Wnode.Flags: WNODE_FLAG_TRACED_GUID
        Marshal.WriteInt32(p, 64, 0x100);    // LogFileMode: tiempo real
        Marshal.WriteInt32(p, 68, 1);        // FlushTimer: 1 s
        Marshal.WriteInt32(p, 116, 120);     // LoggerNameOffset
        return p;
    }

    public bool Abrir()
    {
        try
        {
            // Una sesión que quedó de un cierre anterior impediría crear la nueva.
            var p = Propiedades();
            ControlTraceW(0, Sesion, p, 1);
            Marshal.FreeHGlobal(p);

            p = Propiedades();
            uint r = StartTraceW(out _sesion, Sesion, p);
            Marshal.FreeHGlobal(p);
            if (r != 0) return false;

            EnableTraceEx2(_sesion, GDxgKrnl, 1, 4, 0x8000000, 0, 0, IntPtr.Zero); // solo «Present»
            EnableTraceEx2(_sesion, GDxgi, 1, 4, 0, 0, 0, IntPtr.Zero);
            EnableTraceEx2(_sesion, GD3D9, 1, 4, 0, 0, 0, IntPtr.Zero);

            _cb = AlLlegar;
            _nombre = Marshal.StringToHGlobalUni(Sesion);
            _log = Cero(512);                                  // EVENT_TRACE_LOGFILEW (448 bytes en x64)
            Marshal.WriteIntPtr(_log, 8, _nombre);             // LoggerName
            Marshal.WriteInt32(_log, 28, 0x10000100);          // tiempo real + EVENT_RECORD
            Marshal.WriteIntPtr(_log, 424, Marshal.GetFunctionPointerForDelegate(_cb)); // EventRecordCallback
            _traza = OpenTraceW(_log);
            if (_traza is ulong.MaxValue or 0xFFFFFFFF) { Dispose(); return false; }

            _t0 = Stopwatch.GetTimestamp();
            _hilo = new Thread(() => { try { ProcessTrace([_traza], 1, IntPtr.Zero, IntPtr.Zero); } catch { } })
            { IsBackground = true, Name = "FPS", Priority = ThreadPriority.BelowNormal };
            _hilo.Start();
            Activo = true;
            return true;
        }
        catch { Dispose(); return false; }
    }

    void AlLlegar(IntPtr reg)
    {
        // EVENT_HEADER: ProcessId en 12, ProviderId en 24, EventDescriptor.Id en 40.
        uint prov = (uint)Marshal.ReadInt32(reg, 24);
        int id = (ushort)Marshal.ReadInt16(reg, 40);
        bool api = (prov == Dxgi && id == 42) || (prov == D3D9 && id == 1);
        if (!api && !(prov == DxgKrnl && id == 184)) return;
        int pid = Marshal.ReadInt32(reg, 12);
        lock (_l)
        {
            var d = api ? _api : _nucleo;
            d.TryGetValue(pid, out int n);
            d[pid] = n + 1;
        }
    }

    string? Nombre(int pid)
    {
        if (_nombres.TryGetValue(pid, out var n)) return n;
        if (_nombres.Count > 400) _nombres.Clear();
        try { using var p = Process.GetProcessById(pid); n = p.ProcessName; } catch { return null; }
        return _nombres[pid] = n;
    }

    /// <summary>Se llama una vez por segundo. Devuelve la aplicación en primer plano si dibuja; si no, la que más dibuja.</summary>
    public LecturaFps? Leer()
    {
        if (!Activo) return null;
        Dictionary<int, int> api, nucleo;
        long ahora = Stopwatch.GetTimestamp();
        lock (_l) { api = _api; nucleo = _nucleo; _api = []; _nucleo = []; }
        double seg = (ahora - _t0) / (double)Stopwatch.Frequency;
        _t0 = ahora;
        if (seg < 0.2) return null;

        // Se prefiere la cuenta de la API gráfica; la del núcleo cubre Vulkan y OpenGL.
        foreach (var (pid, n) in nucleo) if (!api.ContainsKey(pid)) api[pid] = n;

        Cuentas = api;
        var h = GetForegroundWindow();
        GetWindowThreadProcessId(h, out int frente);
        bool Vale(int pid) => pid != _yo && pid > 4 && Nombre(pid) is string n
            && !n.Equals("dwm", StringComparison.OrdinalIgnoreCase) && !n.Equals("MonitorPC", StringComparison.OrdinalIgnoreCase)
            && !n.Contains("overlay", StringComparison.OrdinalIgnoreCase); // superposiciones (NVIDIA, Steam…): no son la aplicación

        if (api.TryGetValue(frente, out int cf) && cf / seg >= 1 && Vale(frente))
            return new(cf / seg, frente, Nombre(frente)!, Completa(h));
        foreach (var (pid, n) in api.OrderByDescending(k => k.Value))
        {
            if (n / seg < 1) break;
            if (Vale(pid)) return new(n / seg, pid, Nombre(pid)!, false);
        }
        return null;
    }

    static bool Completa(IntPtr h)
    {
        var mi = new MONITORINFO { cbSize = 40 };
        return GetWindowRect(h, out var r) && GetMonitorInfoW(MonitorFromWindow(h, 2), ref mi)
            && r.L <= mi.Monitor.L && r.T <= mi.Monitor.T && r.R >= mi.Monitor.R && r.B >= mi.Monitor.B;
    }

    public void Dispose()
    {
        Activo = false;
        try
        {
            if (_traza is not (ulong.MaxValue or 0xFFFFFFFF)) { CloseTrace(_traza); _traza = ulong.MaxValue; }
            if (_sesion != 0)
            {
                var p = Propiedades();
                ControlTraceW(_sesion, null, p, 1);
                Marshal.FreeHGlobal(p);
                _sesion = 0;
            }
            _hilo?.Join(2000);
        }
        catch { }
    }

    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] struct MONITORINFO { public int cbSize; public RECT Monitor, Trabajo; public int Flags; }

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern uint StartTraceW(out ulong sesion, string nombre, IntPtr prop);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern uint ControlTraceW(ulong sesion, string? nombre, IntPtr prop, uint control);
    [DllImport("advapi32.dll")] static extern uint EnableTraceEx2(ulong sesion, in Guid proveedor, uint control, byte nivel, ulong cualquiera, ulong todas, uint espera, IntPtr param);
    [DllImport("advapi32.dll")] static extern ulong OpenTraceW(IntPtr log);
    [DllImport("advapi32.dll")] static extern uint ProcessTrace(ulong[] trazas, uint n, IntPtr ini, IntPtr fin);
    [DllImport("advapi32.dll")] static extern uint CloseTrace(ulong traza);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, uint f);
    [DllImport("user32.dll")] static extern bool GetMonitorInfoW(IntPtr m, ref MONITORINFO mi);
}
