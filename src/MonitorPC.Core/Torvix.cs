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

public sealed record EventoTorvix(DateTime Hora, string Titulo, string Detalle, Nivel Nivel, int Veces = 1);

/// <summary>Detalle de Torvix leído de lo que deja en el equipo. Cualquier dato puede faltar (null o 0).</summary>
public sealed record DetalleTorvix(
    string? FirmasVersion, long? FirmasTotal, DateTime? FirmasFecha, bool? FirmasAuto,
    DateTime? EnMarchaDesde, DateTime? UltimoAnalisis, bool? AnalisisLimpio, long? AnalisisArchivos,
    int AmenazasHoy, int[] AmenazasSemana, int UsbHoy, int Cuarentena,
    bool RedActiva, int RedIps, int RedBloqueos, int Dispositivos, bool NavegadorConectado,
    IReadOnlyList<EventoTorvix> Recientes)
{
    /// <summary>Cambia cuando cambia algo visible: sirve para redibujar solo cuando hace falta.</summary>
    public string Huella => string.Join("|", FirmasVersion, FirmasFecha?.Ticks, UltimoAnalisis?.Ticks, AmenazasHoy, string.Join(",", AmenazasSemana),
        UsbHoy, Cuarentena, RedActiva, RedIps, RedBloqueos, Dispositivos, NavegadorConectado, Recientes.FirstOrDefault()?.Hora.Ticks, Recientes.Count);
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

    // ---- Detalle: lo que Torvix deja escrito en este equipo (solo lectura; cada dato se lee por separado y puede faltar) ----

    static readonly string Raiz = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Torvix");

    static string? LeerTexto(string ruta)
    {
        try
        {
            using var fs = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var sr = new StreamReader(fs);
            return sr.ReadToEnd();
        }
        catch { return null; }
    }

    static DateTime? Epoch(long s) => s > 0 ? DateTimeOffset.FromUnixTimeSeconds(s).LocalDateTime : null;

    public static DetalleTorvix LeerDetalle()
    {
        string datos = Path.Combine(Raiz, "Data"), logs = Path.Combine(Raiz, "Logs");

        // Firmas: la última entrada del historial de actualizaciones.
        string? fv = null; long? ft = null; DateTime? ff = null; bool? fa = null;
        try
        {
            if (LeerTexto(Path.Combine(Raiz, "update-history.json")) is string h)
            {
                using var d = JsonDocument.Parse(h);
                if (d.RootElement.ValueKind == JsonValueKind.Array && d.RootElement.GetArrayLength() > 0)
                {
                    var e = d.RootElement[0];
                    if (e.TryGetProperty("v", out var v) && v.TryGetInt64(out long vn)) fv = "v" + vn;
                    if (e.TryGetProperty("total", out var t) && t.TryGetInt64(out long tn)) ft = tn;
                    if (e.TryGetProperty("at", out var a) && a.TryGetInt64(out long an)) ff = Epoch(an);
                    if (e.TryGetProperty("auto", out var au) && au.ValueKind is JsonValueKind.True or JsonValueKind.False) fa = au.GetBoolean();
                }
            }
        }
        catch { }

        DateTime? marcha = null;
        try { if (LeerTexto(Path.Combine(datos, "en-marcha.marca")) is string m && long.TryParse(m.Trim(), out long ms)) marcha = Epoch(ms); } catch { }

        // Actividad: se recorre el registro y solo se interpretan las líneas de los tipos que interesan.
        DateTime? ultimoAn = null; bool? anLimpio = null; long? anArchivos = null;
        int hoyAmen = 0, usbHoy = 0;
        var semana = new int[7];
        var rec = new List<EventoTorvix>();
        try
        {
            if (LeerTexto(Path.Combine(logs, "activity.jsonl")) is string log)
            {
                var hoy = DateTime.Today;
                foreach (var linea in log.Split('\n'))
                {
                    int ik = linea.IndexOf("\"k\":\"", StringComparison.Ordinal);
                    if (ik < 0) continue;
                    int fk = linea.IndexOf('"', ik + 5);
                    if (fk < 0) continue;
                    string k = linea.Substring(ik + 5, fk - ik - 5);
                    if (k is not ("threat_quarantined" or "scan_ok" or "scan_found" or "sig_update" or "rt_usb_done" or "ip_rep_alert" or "lan_alert" or "home_new_device")) continue;
                    try
                    {
                        using var d = JsonDocument.Parse(linea);
                        var r = d.RootElement;
                        if (!r.TryGetProperty("t", out var tp) || !tp.TryGetInt64(out long ts)) continue;
                        var hora = DateTimeOffset.FromUnixTimeSeconds(ts).LocalDateTime;
                        string a = r.TryGetProperty("a", out var ap) ? ap.ToString() : "", b = r.TryGetProperty("b", out var bp) ? bp.ToString() : "";
                        long n = r.TryGetProperty("n", out var np) && np.TryGetInt64(out long nn) ? nn : 0;
                        int dia = (hoy - hora.Date).Days;
                        switch (k)
                        {
                            case "threat_quarantined":
                                if (dia is >= 0 and < 7) semana[6 - dia]++;
                                if (dia == 0) hoyAmen++;
                                rec.Add(new(hora, "Amenaza aislada", $"{a} · {Nombre(b)}", Nivel.Advertencia));
                                break;
                            case "scan_ok":
                                ultimoAn = hora; anLimpio = true; anArchivos = n;
                                rec.Add(new(hora, "Análisis completado", n > 0 ? $"{n:N0} archivos, sin amenazas" : "sin amenazas", Nivel.Normal));
                                break;
                            case "scan_found":
                                ultimoAn = hora; anLimpio = false; anArchivos = n;
                                rec.Add(new(hora, "Análisis con hallazgos", b.Length > 0 ? $"{b} hallazgo(s)" : "revisa los resultados", Nivel.Advertencia));
                                break;
                            case "sig_update":
                                rec.Add(new(hora, "Firmas actualizadas", a, Nivel.Normal));
                                break;
                            case "rt_usb_done":
                                if (dia == 0) usbHoy++;
                                rec.Add(new(hora, "Memoria USB revisada", $"{a} · {b}", Nivel.Normal));
                                break;
                            case "ip_rep_alert":
                                rec.Add(new(hora, "Conexión sospechosa", a, Nivel.Advertencia));
                                break;
                            case "lan_alert":
                                rec.Add(new(hora, "Aviso en la red local", b.Length > 60 ? b[..60] + "…" : b, Nivel.Advertencia));
                                break;
                            case "home_new_device":
                                rec.Add(new(hora, "Dispositivo nuevo en la red", a, Nivel.Normal));
                                break;
                        }
                    }
                    catch { }
                }
            }
        }
        catch { }
        // Los sucesos idénticos y seguidos se juntan en uno («Amenaza aislada ×6»).
        var recientes = new List<EventoTorvix>();
        foreach (var e in rec.OrderByDescending(e => e.Hora))
        {
            if (recientes.Count > 0 && recientes[^1].Titulo == e.Titulo && recientes[^1].Detalle == e.Detalle) recientes[^1] = recientes[^1] with { Veces = recientes[^1].Veces + 1 };
            else if (recientes.Count < 6) recientes.Add(e);
        }

        int cuarentena = 0;
        try
        {
            string blobs = Path.Combine(Raiz, "Quarantine", "blobs");
            if (Directory.Exists(blobs)) cuarentena = Directory.EnumerateFiles(blobs, "*", SearchOption.AllDirectories).Count();
        }
        catch { }

        bool redActiva = false; int ips = 0, bloqueos = 0, disp = 0;
        try
        {
            if (LeerTexto(Path.Combine(datos, "amenazas-red.json")) is string s)
            {
                using var d = JsonDocument.Parse(s);
                var r = d.RootElement;
                redActiva = r.TryGetProperty("enabled", out var en) && en.ValueKind == JsonValueKind.True;
                if (r.TryGetProperty("cuenta", out var c) && c.TryGetInt32(out int cn)) ips = cn;
                if (r.TryGetProperty("hits", out var hs) && hs.ValueKind == JsonValueKind.Array) bloqueos = hs.GetArrayLength();
            }
        }
        catch { }
        try
        {
            if (LeerTexto(Path.Combine(datos, "red-casa.json")) is string s)
            {
                using var d = JsonDocument.Parse(s);
                if (d.RootElement.TryGetProperty("redes", out var redes) && redes.ValueKind == JsonValueKind.Object)
                    foreach (var rd in redes.EnumerateObject())
                        if (rd.Value.TryGetProperty("dispositivos", out var ds) && ds.ValueKind == JsonValueKind.Object) disp += ds.EnumerateObject().Count();
            }
        }
        catch { }

        bool navegador = false;
        try { var p = Process.GetProcessesByName("torvix-nmhost"); navegador = p.Length > 0; foreach (var x in p) x.Dispose(); } catch { }

        return new(fv, ft, ff, fa, marcha, ultimoAn, anLimpio, anArchivos, hoyAmen, semana, usbHoy, cuarentena, redActiva, ips, bloqueos, disp, navegador, recientes);
    }

    static string Nombre(string ruta)
    {
        try { return ruta.Contains('\\') || ruta.Contains('/') ? Path.GetFileName(ruta) : ruta; } catch { return ruta; }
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
