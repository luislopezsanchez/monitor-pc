using System.Text.Json;
using System.Text.Json.Serialization;

namespace MonitorPC.Core;

public sealed class Config
{
    public double? X { get; set; }
    public double? Y { get; set; }
    public double Opacidad { get; set; } = 0.9;
    public bool SiempreVisible { get; set; } = true;
    /// <summary>Pegado al escritorio: siempre detrás de las demás ventanas.</summary>
    public bool Anclado { get; set; }
    public bool Horizontal { get; set; }
    // El usuario ocultó el hueco de Torvix (solo se muestra mientras Torvix no está instalado).
    public bool TorvixOculto { get; set; }
    /// <summary>Widget ampliado (con el detalle) o solo la barra.</summary>
    public bool Ampliado { get; set; }
    public string Pestana { get; set; } = "cpu";
    public bool Bloqueado { get; set; }
    public bool Historial { get; set; } = true;
    public bool Avisos { get; set; } = true;
    /// <summary>Módulos del widget que el usuario ocultó: cpu, ram, gpu, disco, red.</summary>
    public List<string> Ocultos { get; set; } = [];

    public double CargaAdv { get; set; } = 70;
    public double CargaCrit { get; set; } = 90;
    public double TempAdv { get; set; } = 75;
    public double TempCrit { get; set; } = 85;
    public double DiscoTempAdv { get; set; } = 65;
    public double DiscoTempCrit { get; set; } = 75;
    public double DiscoLibreAdv { get; set; } = 10;
    public double DiscoLibreCrit { get; set; } = 5;

    [JsonIgnore] public string Ruta { get; private set; } = "";

    public static string CarpetaPorDefecto =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MonitorPC");

    static readonly JsonSerializerOptions Opc = new() { WriteIndented = true };

    public static Config Cargar(string? carpeta = null)
    {
        string ruta = Path.Combine(carpeta ?? CarpetaPorDefecto, "config.json");
        Config c;
        try { c = File.Exists(ruta) ? JsonSerializer.Deserialize<Config>(File.ReadAllText(ruta)) ?? new() : new(); }
        catch { c = new(); } // archivo dañado: valores por defecto
        c.Ruta = ruta;
        c.Opacidad = Math.Clamp(c.Opacidad, 0.3, 1);
        if (c.CargaCrit <= c.CargaAdv) { c.CargaAdv = 70; c.CargaCrit = 90; }
        if (c.TempCrit <= c.TempAdv) { c.TempAdv = 75; c.TempCrit = 85; }
        return c;
    }

    /// <summary>Para registrar los fallos al guardar (el núcleo no escribe registros por su cuenta).</summary>
    public static Action<Exception>? Error;

    public void Guardar()
    {
        if (Ruta.Length == 0) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Ruta)!);
            File.WriteAllText(Ruta, JsonSerializer.Serialize(this, Opc));
        }
        catch (Exception e) { Error?.Invoke(e); }
    }
}
