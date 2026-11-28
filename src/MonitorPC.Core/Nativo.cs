using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace MonitorPC.Core;

/// <summary>Contadores de rendimiento de Windows por nombre en inglés (no dependen del idioma del sistema).</summary>
public sealed unsafe class Pdh : IDisposable
{
    public delegate void Visita(ReadOnlySpan<char> instancia, double valor);

    const uint FMT = 0x200 | 0x8000; // double, sin tope de 100
    const int MAS_DATOS = unchecked((int)0x800007D2);
    readonly IntPtr _q;
    IntPtr _buf;
    uint _tam;

    public Pdh() { PdhOpenQueryW(null, IntPtr.Zero, out _q); }

    /// <summary>Devuelve IntPtr.Zero si el contador no existe en este equipo.</summary>
    public IntPtr Add(string ruta) => PdhAddEnglishCounterW(_q, ruta, IntPtr.Zero, out var c) == 0 ? c : IntPtr.Zero;

    public void Collect() => PdhCollectQueryData(_q);

    public double? Valor(IntPtr c)
    {
        if (c == IntPtr.Zero) return null;
        return PdhGetFormattedCounterValue(c, FMT, out _, out var v) == 0 && v.CStatus == 0 ? v.Double : null;
    }

    /// <summary>Recorre las instancias de un contador con comodín sin crear cadenas.</summary>
    public void Recorrer(IntPtr c, Visita visita)
    {
        if (c == IntPtr.Zero) return;
        uint tam = _tam;
        int r = PdhGetFormattedCounterArrayW(c, FMT, ref tam, out uint n, _buf);
        if (r == MAS_DATOS)
        {
            if (_buf != IntPtr.Zero) Marshal.FreeHGlobal(_buf);
            _tam = tam + 8192;
            _buf = Marshal.AllocHGlobal((int)_tam);
            tam = _tam;
            r = PdhGetFormattedCounterArrayW(c, FMT, ref tam, out n, _buf);
        }
        if (r != 0) return;
        for (int i = 0; i < n; i++)
        {
            byte* p = (byte*)_buf + i * 24;
            if (*(int*)(p + 8) != 0) continue;
            var nombre = MemoryMarshal.CreateReadOnlySpanFromNullTerminated(*(char**)p);
            visita(nombre, *(double*)(p + 16));
        }
    }

    public void Dispose()
    {
        PdhCloseQuery(_q);
        if (_buf != IntPtr.Zero) { Marshal.FreeHGlobal(_buf); _buf = IntPtr.Zero; }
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

public sealed record Adaptador(string Nombre, ulong VramDedicada, ulong Compartida, string Luid, bool Software);

/// <summary>Lista de adaptadores gráficos (DXGI): nombre, VRAM real e identificador para cruzar con los contadores.</summary>
public static unsafe class Dxgi
{
    [DllImport("dxgi.dll")] static extern int CreateDXGIFactory1(Guid* riid, void** fabrica);

    public static List<Adaptador> Enumerar()
    {
        var lista = new List<Adaptador>();
        var iid = new Guid("770aae78-f26f-4dba-a829-253c83d1b387");
        void* f;
        if (CreateDXGIFactory1(&iid, &f) < 0) return lista;
        byte* d = stackalloc byte[320];
        try
        {
            var enumerar = (delegate* unmanaged[Stdcall]<void*, uint, void**, int>)(*(void***)f)[12];
            for (uint i = 0; i < 16; i++)
            {
                void* a;
                if (enumerar(f, i, &a) < 0) break;
                var vt = *(void***)a;
                new Span<byte>(d, 320).Clear();
                if (((delegate* unmanaged[Stdcall]<void*, byte*, int>)vt[10])(a, d) >= 0)
                {
                    string nombre = new string((char*)d).Trim();
                    ulong ded = *(ulong*)(d + 272), comp = *(ulong*)(d + 288);
                    uint bajo = *(uint*)(d + 296);
                    int alto = *(int*)(d + 300);
                    uint flags = *(uint*)(d + 304);
                    lista.Add(new(nombre, ded, comp, $"0x{alto:X8}_0x{bajo:X8}", (flags & 2) != 0));
                }
                ((delegate* unmanaged[Stdcall]<void*, uint>)vt[2])(a);
            }
        }
        finally { ((delegate* unmanaged[Stdcall]<void*, uint>)(*(void***)f)[2])(f); }
        return lista;
    }
}

public static class Nativo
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

    // Acceso 0: solo consulta de propiedades, no requiere administrador.
    static SafeFileHandle Abrir(string ruta, uint acceso = 0) => CreateFileW(ruta, acceso, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);

    static byte[]? Propiedad(int disco, int idPropiedad, int tam)
    {
        using var h = Abrir($@"\\.\PhysicalDrive{disco}");
        if (h.IsInvalid) return null;
        var ent = new byte[12];
        BitConverter.GetBytes(idPropiedad).CopyTo(ent, 0);
        var sal = new byte[tam];
        return DeviceIoControl(h, 0x002D1400, ent, ent.Length, sal, sal.Length, out _, IntPtr.Zero) ? sal : null;
    }

    /// <summary>Número del disco físico que contiene un volumen ("C:"), o -1.</summary>
    public static int DiscoDeVolumen(string letra)
    {
        using var h = Abrir($@"\\.\{letra}");
        if (h.IsInvalid) return -1;
        var sal = new byte[64];
        return DeviceIoControl(h, 0x00560000, null, 0, sal, sal.Length, out _, IntPtr.Zero) ? BitConverter.ToInt32(sal, 8) : -1;
    }

    static readonly string[] Buses = ["?", "SCSI", "ATAPI", "ATA", "1394", "SSA", "Fibre", "USB", "RAID", "iSCSI", "SAS", "SATA", "SD", "MMC", "Virtual", "VHD", "Spaces", "NVMe"];

    public static (string Nombre, string Bus)? InfoDisco(int disco)
    {
        var d = Propiedad(disco, 0, 1024);
        if (d == null) return null;
        string Cadena(int pos)
        {
            int o = BitConverter.ToInt32(d, pos);
            if (o <= 0 || o >= d.Length) return "";
            int fin = Array.IndexOf(d, (byte)0, o);
            return Encoding.ASCII.GetString(d, o, (fin < 0 ? d.Length : fin) - o).Trim();
        }
        int b = BitConverter.ToInt32(d, 28);
        var nombre = (Cadena(12) + " " + Cadena(16)).Trim();
        return (nombre.Length == 0 ? $"Disco {disco}" : nombre, b >= 0 && b < Buses.Length ? Buses[b] : "?");
    }

    public static double? TemperaturaDisco(int disco)
    {
        var d = Propiedad(disco, 52, 512);
        if (d == null || BitConverter.ToUInt16(d, 12) == 0) return null;
        return Util.Temp(BitConverter.ToInt16(d, 26));
    }

    /// <summary>Tamaño del disco en bytes. Exige permiso de lectura (administrador).</summary>
    public static long? TamanoDisco(int disco)
    {
        using var h = Abrir($@"\\.\PhysicalDrive{disco}", 0x80000000);
        if (h.IsInvalid) return null;
        var sal = new byte[8];
        return DeviceIoControl(h, 0x0007405C, null, 0, sal, sal.Length, out _, IntPtr.Zero) ? BitConverter.ToInt64(sal, 0) : null;
    }
}
