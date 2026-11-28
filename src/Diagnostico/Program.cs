// Diagnóstico: qué métricas se pueden leer en este equipo, con qué fuente y con qué permisos.
// Uso: Diagnostico.exe [archivo-de-salida.md]
using System.Diagnostics;
using System.Management;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using LibreHardwareMonitor.Hardware;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

Console.OutputEncoding = Encoding.UTF8;
var filas = new List<string[]>();
bool admin = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);

void Fila(string area, string metrica, string fuente, string estado, string valor) =>
    filas.Add([area, metrica, fuente, estado, valor]);

void Probar(string area, string metrica, string fuente, Func<string?> leer)
{
    try
    {
        var v = leer();
        if (string.IsNullOrWhiteSpace(v)) Fila(area, metrica, fuente, "No disponible", "");
        else Fila(area, metrica, fuente, "Disponible", v);
    }
    catch (Exception e)
    {
        Fila(area, metrica, fuente, e is UnauthorizedAccessException ? "Permisos insuficientes" : "Error", e.Message);
    }
}

string GB(double bytes) => (bytes / 1073741824.0).ToString("0.0") + " GB";

// ---------- Contadores de Windows (PDH, nombres en inglés: no dependen del idioma) ----------
using var pdh = new Pdh();
var cCpu = pdh.Add(@"\Processor Information(_Total)\% Processor Utility");
var cCpuNucleos = pdh.Add(@"\Processor Information(*)\% Processor Utility");
var cCpuRend = pdh.Add(@"\Processor Information(_Total)\% Processor Performance");
var cGpuMotor = pdh.Add(@"\GPU Engine(*)\Utilization Percentage");
var cGpuDed = pdh.Add(@"\GPU Adapter Memory(*)\Dedicated Usage");
var cGpuComp = pdh.Add(@"\GPU Adapter Memory(*)\Shared Usage");
var cDiscoL = pdh.Add(@"\PhysicalDisk(*)\Disk Read Bytes/sec");
var cDiscoE = pdh.Add(@"\PhysicalDisk(*)\Disk Write Bytes/sec");
var cRedR = pdh.Add(@"\Network Interface(*)\Bytes Received/sec");
var cRedE = pdh.Add(@"\Network Interface(*)\Bytes Sent/sec");
pdh.Collect();
Thread.Sleep(1000); // los contadores de velocidad necesitan dos muestras
pdh.Collect();

// ---------- CPU ----------
const string PDH = "Contador de Windows";
Probar("CPU", "Modelo", "Registro", () =>
    Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString", null)?.ToString()?.Trim());
Probar("CPU", "Hilos lógicos", ".NET", () => Environment.ProcessorCount.ToString());
Probar("CPU", "Uso total", PDH, () => pdh.Value(cCpu) is double v ? $"{v:0.0} %" : null);
Probar("CPU", "Uso por hilo", PDH, () =>
{
    var n = pdh.Array(cCpuNucleos).Where(x => !x.Name.Contains("_Total")).ToList();
    return n.Count == 0 ? null : $"{n.Count} hilos; máx {n.Max(x => x.Value):0} %";
});
Probar("CPU", "Frecuencia actual", PDH + " + Registro", () =>
{
    var baseMhz = Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "~MHz", null);
    return pdh.Value(cCpuRend) is double p && baseMhz is int m ? $"{m * p / 100000.0:0.00} GHz (base {m / 1000.0:0.00})" : null;
});
Probar("CPU", "Procesos (lista)", ".NET", () => Process.GetProcesses().Length + " procesos");

// ---------- Memoria ----------
Probar("RAM", "Total / en uso", "GlobalMemoryStatusEx", () =>
{
    var m = new Native.MEMORYSTATUSEX { dwLength = 64 };
    if (!Native.GlobalMemoryStatusEx(ref m)) return null;
    return $"{GB(m.ullTotalPhys - m.ullAvailPhys)} de {GB(m.ullTotalPhys)} ({m.dwMemoryLoad} %)";
});
Probar("RAM", "Caché / comprometida", "GetPerformanceInfo", () =>
{
    var p = new Native.PERFORMANCE_INFORMATION { cb = (uint)Marshal.SizeOf<Native.PERFORMANCE_INFORMATION>() };
    if (!Native.GetPerformanceInfo(ref p, p.cb)) return null;
    double pag = p.PageSize;
    return $"caché {GB(p.SystemCache * pag)}; comprometida {GB(p.CommitTotal * pag)} de {GB(p.CommitLimit * pag)}";
});
Probar("RAM", "Módulos y velocidad", "WMI", () =>
{
    var l = new List<string>();
    using var s = new ManagementObjectSearcher("select Capacity,Speed,ConfiguredClockSpeed from Win32_PhysicalMemory");
    foreach (ManagementObject o in s.Get())
        l.Add($"{GB(Convert.ToDouble(o["Capacity"]))} a {o["ConfiguredClockSpeed"] ?? o["Speed"]} MHz");
    return l.Count == 0 ? null : string.Join("; ", l);
});

// ---------- GPU ----------
Probar("GPU", "Adaptadores y VRAM", "Registro", () =>
{
    var l = new List<string>();
    using var cls = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}");
    if (cls == null) return null;
    foreach (var n in cls.GetSubKeyNames())
    {
        try
        {
            using var k = cls.OpenSubKey(n);
            var nombre = k?.GetValue("DriverDesc")?.ToString();
            if (nombre == null) continue;
            var mem = k!.GetValue("HardwareInformation.qwMemorySize");
            l.Add(mem is long q ? $"{nombre} ({GB(q)})" : nombre);
        }
        catch { }
    }
    return l.Count == 0 ? null : string.Join("; ", l);
});
Probar("GPU", "Uso por motor", PDH, () =>
{
    var porAdaptador = pdh.Array(cGpuMotor)
        .Select(x => (Luid: Trozo(x.Name, "luid_", "_phys"), Motor: x.Name[(x.Name.IndexOf("engtype_") + 8)..], x.Value))
        .GroupBy(x => x.Luid)
        .Select(g => g.Key[^6..] + ": " + string.Join(", ",
            g.GroupBy(x => x.Motor).Select(m => (m.Key, V: m.Sum(x => x.Value))).OrderByDescending(m => m.V).Take(3).Select(m => $"{m.Key} {m.V:0} %")))
        .ToList();
    return porAdaptador.Count == 0 ? null : string.Join(" | ", porAdaptador);
});
Probar("GPU", "VRAM dedicada en uso", PDH, () =>
{
    var a = pdh.Array(cGpuDed);
    return a.Count == 0 ? null : string.Join(" | ", a.Select(x => $"{Trozo(x.Name, "luid_", "_phys")[^6..]}: {GB(x.Value)}"));
});
Probar("GPU", "VRAM compartida en uso", PDH, () =>
{
    var a = pdh.Array(cGpuComp);
    return a.Count == 0 ? null : string.Join(" | ", a.Select(x => $"{Trozo(x.Name, "luid_", "_phys")[^6..]}: {GB(x.Value)}"));
});

// ---------- Almacenamiento ----------
Probar("Disco", "Volúmenes y espacio", "DriveInfo", () =>
    string.Join("; ", DriveInfo.GetDrives().Where(d => d.IsReady && d.DriveType == DriveType.Fixed)
        .Select(d => $"{d.Name} {GB(d.TotalSize - d.TotalFreeSpace)} de {GB(d.TotalSize)}")));
int discoSistema = -1;
Probar("Disco", "Disco físico del sistema", "IOCTL de volumen", () =>
{
    var letra = Path.GetPathRoot(Environment.SystemDirectory)![..2];
    discoSistema = Native.DiscoDeVolumen(letra);
    return discoSistema < 0 ? null : $"{letra} está en el disco {discoSistema}";
});
for (int i = 0; i < 16; i++)
{
    var nombre = Native.NombreDisco(i);
    if (nombre == null) continue;
    int n = i;
    var etiqueta = $"Disco {n}{(n == discoSistema ? " (sistema)" : "")}: {nombre}";
    Probar("Disco", etiqueta + " — temperatura", "IOCTL de almacenamiento", () =>
        Native.TemperaturaDisco(n) is short t ? $"{t} °C" : null);
}
Probar("Disco", "Lectura / escritura", PDH, () =>
{
    var l = pdh.Array(cDiscoL).Where(x => x.Name != "_Total").ToList();
    var e = pdh.Array(cDiscoE).ToDictionary(x => x.Name, x => x.Value);
    return l.Count == 0 ? null : string.Join("; ", l.Select(x => $"[{x.Name}] L {x.Value / 1048576:0.0} E {e.GetValueOrDefault(x.Name) / 1048576:0.0} MB/s"));
});

// ---------- Red ----------
Probar("Red", "Adaptador activo e IP", ".NET", () =>
{
    var l = NetworkInterface.GetAllNetworkInterfaces()
        .Where(n => n.OperationalStatus == OperationalStatus.Up && n.GetIPProperties().GatewayAddresses.Count > 0)
        .Select(n => $"{n.Description} ({n.Speed / 1_000_000} Mb/s)").ToList();
    return l.Count == 0 ? null : string.Join("; ", l);
});
Probar("Red", "Descarga / subida", PDH, () =>
{
    var r = pdh.Array(cRedR);
    var e = pdh.Array(cRedE).ToDictionary(x => x.Name, x => x.Value);
    return r.Count == 0 ? null : $"{r.Count} adaptadores; total ↓ {r.Sum(x => x.Value) / 1024:0} ↑ {e.Values.Sum() / 1024:0} KB/s";
});
Probar("Red", "Bytes acumulados", ".NET", () =>
{
    var n = NetworkInterface.GetAllNetworkInterfaces().Where(x => x.OperationalStatus == OperationalStatus.Up
        && x.NetworkInterfaceType != NetworkInterfaceType.Loopback).ToList();
    return n.Count == 0 ? null : $"↓ {GB(n.Sum(x => x.GetIPStatistics().BytesReceived))} ↑ {GB(n.Sum(x => x.GetIPStatistics().BytesSent))}";
});

// ---------- Energía ----------
Probar("Energía", "Batería", "GetSystemPowerStatus", () =>
{
    if (!Native.GetSystemPowerStatus(out var s)) return null;
    return s.BatteryFlag == 128 || s.BatteryFlag == 255 ? "Sin batería (equipo de escritorio)" : $"{s.BatteryLifePercent} %, {(s.ACLineStatus == 1 ? "enchufado" : "con batería")}";
});

// ---------- Sensores de hardware (LibreHardwareMonitor) ----------
var sensores = new List<string[]>();
try
{
    var pc = new Computer
    {
        IsCpuEnabled = true, IsGpuEnabled = true, IsMemoryEnabled = true,
        IsMotherboardEnabled = true, IsStorageEnabled = true, IsControllerEnabled = true,
    };
    pc.Open();
    void Recorrer(IHardware h)
    {
        h.Update();
        foreach (var s in h.Sensors)
            sensores.Add([h.HardwareType.ToString(), h.Name, s.SensorType.ToString(), s.Name,
                s.Value is float v ? v.ToString("0.##") : "(sin lectura)"]);
        foreach (var sub in h.SubHardware) Recorrer(sub);
    }
    foreach (var h in pc.Hardware) Recorrer(h);
    pc.Close();
}
catch (Exception e)
{
    sensores.Add(["Error", e.GetType().Name, "", e.Message, ""]);
}

// ---------- Informe ----------
var sb = new StringBuilder();
sb.AppendLine($"# Diagnóstico de métricas — {Environment.MachineName}");
sb.AppendLine();
sb.AppendLine($"- Fecha: {DateTime.Now:yyyy-MM-dd HH:mm}");
sb.AppendLine($"- Windows: {Environment.OSVersion.Version}");
sb.AppendLine($"- Ejecutado como administrador: {(admin ? "SÍ" : "NO")}");
sb.AppendLine();
sb.AppendLine("## Fuentes nativas de Windows");
sb.AppendLine();
sb.AppendLine("| Área | Métrica | Fuente | Estado | Valor |");
sb.AppendLine("| :--- | :--- | :--- | :--- | :--- |");
foreach (var f in filas) sb.AppendLine("| " + string.Join(" | ", f.Select(x => x.Replace("|", "/"))) + " |");
sb.AppendLine();
sb.AppendLine("## Sensores de hardware (LibreHardwareMonitor)");
sb.AppendLine();
sb.AppendLine("| Tipo | Componente | Sensor | Nombre | Valor |");
sb.AppendLine("| :--- | :--- | :--- | :--- | :--- |");
foreach (var s in sensores) sb.AppendLine("| " + string.Join(" | ", s) + " |");
Console.WriteLine(sb.ToString());
if (args.Length > 0) File.WriteAllText(args[0], sb.ToString(), new UTF8Encoding(true));

static string Trozo(string s, string desde, string hasta)
{
    int a = s.IndexOf(desde), b = s.IndexOf(hasta);
    return a >= 0 && b > a ? s[(a + desde.Length)..b] : s;
}

// ================= Acceso nativo =================
sealed class Pdh : IDisposable
{
    const uint FMT = 0x200 | 0x8000; // double, sin tope de 100
    readonly IntPtr _q;

    public Pdh() { PdhOpenQueryW(null, IntPtr.Zero, out _q); }
    public IntPtr Add(string ruta) => PdhAddEnglishCounterW(_q, ruta, IntPtr.Zero, out var c) == 0 ? c : IntPtr.Zero;
    public void Collect() => PdhCollectQueryData(_q);
    public void Dispose() => PdhCloseQuery(_q);

    public double? Value(IntPtr c)
    {
        if (c == IntPtr.Zero) return null;
        return PdhGetFormattedCounterValue(c, FMT, out _, out var v) == 0 && v.CStatus == 0 ? v.Double : null;
    }

    public List<(string Name, double Value)> Array(IntPtr c)
    {
        var res = new List<(string, double)>();
        if (c == IntPtr.Zero) return res;
        uint tam = 0;
        PdhGetFormattedCounterArrayW(c, FMT, ref tam, out _, IntPtr.Zero);
        if (tam == 0) return res;
        var buf = Marshal.AllocHGlobal((int)tam);
        try
        {
            if (PdhGetFormattedCounterArrayW(c, FMT, ref tam, out uint n, buf) != 0) return res;
            for (int i = 0; i < n; i++)
            {
                var p = buf + i * 24;
                var nombre = Marshal.PtrToStringUni(Marshal.ReadIntPtr(p)) ?? "";
                if (Marshal.ReadInt32(p + 8) != 0) continue;
                res.Add((nombre, BitConverter.Int64BitsToDouble(Marshal.ReadInt64(p + 16))));
            }
        }
        finally { Marshal.FreeHGlobal(buf); }
        return res;
    }

    [StructLayout(LayoutKind.Explicit, Size = 16)]
    struct VALOR { [FieldOffset(0)] public uint CStatus; [FieldOffset(8)] public double Double; }

    [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern int PdhOpenQueryW(string? src, IntPtr user, out IntPtr q);
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern int PdhAddEnglishCounterW(IntPtr q, string ruta, IntPtr user, out IntPtr c);
    [DllImport("pdh.dll")] static extern int PdhCollectQueryData(IntPtr q);
    [DllImport("pdh.dll")] static extern int PdhCloseQuery(IntPtr q);
    [DllImport("pdh.dll")] static extern int PdhGetFormattedCounterValue(IntPtr c, uint fmt, out uint tipo, out VALOR v);
    [DllImport("pdh.dll")] static extern int PdhGetFormattedCounterArrayW(IntPtr c, uint fmt, ref uint tam, out uint n, IntPtr buf);
}

static class Native
{
    [StructLayout(LayoutKind.Sequential)]
    public struct MEMORYSTATUSEX
    {
        public uint dwLength, dwMemoryLoad;
        public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
    }
    [DllImport("kernel32.dll")] public static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX m);

    [StructLayout(LayoutKind.Sequential)]
    public struct PERFORMANCE_INFORMATION
    {
        public uint cb;
        public nuint CommitTotal, CommitLimit, CommitPeak, PhysicalTotal, PhysicalAvailable, SystemCache, KernelTotal, KernelPaged, KernelNonpaged, PageSize;
        public uint HandleCount, ProcessCount, ThreadCount;
    }
    [DllImport("psapi.dll")] public static extern bool GetPerformanceInfo(ref PERFORMANCE_INFORMATION p, uint cb);

    [StructLayout(LayoutKind.Sequential)]
    public struct SYSTEM_POWER_STATUS
    {
        public byte ACLineStatus, BatteryFlag, BatteryLifePercent, SystemStatusFlag;
        public uint BatteryLifeTime, BatteryFullLifeTime;
    }
    [DllImport("kernel32.dll")] public static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS s);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFileW(string nombre, uint acceso, uint compartir, IntPtr sa, uint creacion, uint flags, IntPtr plantilla);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool DeviceIoControl(SafeFileHandle h, uint codigo, byte[]? ent, int tamEnt, byte[] sal, int tamSal, out int devueltos, IntPtr ov);

    // Acceso 0: solo consulta, no requiere administrador.
    static SafeFileHandle Abrir(string ruta) => CreateFileW(ruta, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);

    static byte[]? Propiedad(int disco, int idPropiedad, int tam)
    {
        using var h = Abrir($@"\\.\PhysicalDrive{disco}");
        if (h.IsInvalid) return null;
        var ent = new byte[12];
        BitConverter.GetBytes(idPropiedad).CopyTo(ent, 0);
        var sal = new byte[tam];
        return DeviceIoControl(h, 0x002D1400, ent, ent.Length, sal, sal.Length, out _, IntPtr.Zero) ? sal : null;
    }

    public static int DiscoDeVolumen(string letra)
    {
        using var h = Abrir($@"\\.\{letra}");
        if (h.IsInvalid) return -1;
        var sal = new byte[64];
        return DeviceIoControl(h, 0x00560000, null, 0, sal, sal.Length, out _, IntPtr.Zero) ? BitConverter.ToInt32(sal, 8) : -1;
    }

    public static string? NombreDisco(int disco)
    {
        var d = Propiedad(disco, 0, 1024);
        if (d == null) return null;
        string Cadena(int pos)
        {
            int o = BitConverter.ToInt32(d, pos);
            if (o <= 0 || o >= d.Length) return "";
            int fin = System.Array.IndexOf(d, (byte)0, o);
            return Encoding.ASCII.GetString(d, o, (fin < 0 ? d.Length : fin) - o).Trim();
        }
        string[] bus = ["?", "SCSI", "ATAPI", "ATA", "1394", "SSA", "Fibre", "USB", "RAID", "iSCSI", "SAS", "SATA", "SD", "MMC", "Virtual", "VHD", "Spaces", "NVMe"];
        int b = BitConverter.ToInt32(d, 28);
        return $"{(Cadena(12) + " " + Cadena(16)).Trim()} [{(b >= 0 && b < bus.Length ? bus[b] : "?")}]";
    }

    public static short? TemperaturaDisco(int disco)
    {
        var d = Propiedad(disco, 52, 512);
        if (d == null || BitConverter.ToUInt16(d, 12) == 0) return null;
        short t = BitConverter.ToInt16(d, 26);
        return t > 0 && t < 120 ? t : null;
    }
}
