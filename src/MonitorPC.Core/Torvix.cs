using System.Diagnostics;
using System.Text.Json;
using Microsoft.Win32;

namespace MonitorPC.Core;

public enum EstadoTorvix { NoInstalado, Activo, Parado }

/// <summary>Lo que se puede saber de Torvix leyendo el equipo: nada sale de él y nada se le pide a Torvix.</summary>
public sealed record InfoTorvix(EstadoTorvix Estado, string? Version, string? Carpeta, DateTime? Firmas)
{
    public static readonly InfoTorvix Ninguno = new(EstadoTorvix.NoInstalado, null, null, null);
}

public static class TorvixLocal
{
    public const string Web = "https://torvix.innovanet.uy";

    // Solo para las capturas del manual: hace como si Torvix no estuviera instalado.
    public static bool Simulado;

    public static InfoTorvix Leer()
    {
        if (Simulado) return InfoTorvix.Ninguno;
        var (version, carpeta) = Instalacion();
        bool instalado = version != null || Servicio("TorvixSvc");
        if (!instalado) return InfoTorvix.Ninguno;
        var p = Process.GetProcessesByName("torvix-svc");
        bool corre = p.Length > 0;
        foreach (var x in p) x.Dispose();
        return new(corre ? EstadoTorvix.Activo : EstadoTorvix.Parado, version, carpeta, UltimaActualizacion());
    }

    static bool Servicio(string nombre)
    {
        try { using var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + nombre); return k != null; }
        catch { return false; }
    }

    static (string? Version, string? Carpeta) Instalacion()
    {
        foreach (var vista in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, vista);
                using var k = baseKey.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Torvix");
                if (k == null) continue;
                return (k.GetValue("DisplayVersion") as string, k.GetValue("InstallLocation") as string);
            }
            catch { }
        }
        return (null, null);
    }

    // Fecha de la última actualización de firmas, del archivo de estado que deja Torvix.
    static DateTime? UltimaActualizacion()
    {
        try
        {
            string ruta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Torvix", "update-status.json");
            if (!File.Exists(ruta)) return null;
            using var d = JsonDocument.Parse(File.ReadAllText(ruta));
            if (d.RootElement.TryGetProperty("last_update", out var v) && v.TryGetInt64(out long s) && s > 0)
                return DateTimeOffset.FromUnixTimeSeconds(s).LocalDateTime;
        }
        catch { }
        return null;
    }

    public static bool Abrir(InfoTorvix t)
    {
        try
        {
            string exe = Path.Combine(t.Carpeta ?? @"C:\Program Files\Torvix", "torvix-ui.exe");
            if (!File.Exists(exe)) return false;
            Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true });
            return true;
        }
        catch { return false; }
    }

    public static void AbrirWeb()
    {
        try { Process.Start(new ProcessStartInfo(Web) { UseShellExecute = true }); } catch { }
    }
}
