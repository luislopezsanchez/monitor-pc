namespace MonitorPC.Core;

public static class Util
{
    // Validación de rangos: lo que no es creíble se trata como «sin dato».
    public static double? Temp(double? v) => v is > 1 and < 125 ? v : null;
    public static double? Vatios(double? v) => v is > 0.5 and < 2000 ? v : null;
    public static double? Porc(double? v) => v is double d && !double.IsNaN(d) ? Math.Clamp(d, 0, 100) : null;
    public static double? Rpm(double? v) => v is >= 0 and < 30000 ? v : null;
    public static double? Positivo(double? v) => v is > 0 && !double.IsInfinity(v.Value) ? v : null;

    public static Nivel NivelDe(double? v, double adv, double crit) =>
        v is not double d ? Nivel.Normal : d >= crit ? Nivel.Critico : d >= adv ? Nivel.Advertencia : Nivel.Normal;

    /// <summary>Para valores donde lo malo es estar por debajo (espacio libre).</summary>
    public static Nivel NivelBajo(double? v, double adv, double crit) =>
        v is not double d ? Nivel.Normal : d <= crit ? Nivel.Critico : d <= adv ? Nivel.Advertencia : Nivel.Normal;

    public static Nivel Max(Nivel a, Nivel b) => a > b ? a : b;

    /// <summary>"2 C: D:" → 2. Devuelve null para "_Total" u otros.</summary>
    public static int? NumeroDisco(ReadOnlySpan<char> instancia)
    {
        int fin = instancia.IndexOf(' ');
        var n = fin < 0 ? instancia : instancia[..fin];
        return int.TryParse(n, out int r) ? r : null;
    }

    /// <summary>"0,5" (nodo, hilo) → clave de orden.</summary>
    public static int OrdenHilo(ReadOnlySpan<char> instancia)
    {
        int c = instancia.IndexOf(',');
        if (c < 0) return int.TryParse(instancia, out int s) ? s : int.MaxValue;
        return int.TryParse(instancia[..c], out int nodo) && int.TryParse(instancia[(c + 1)..], out int h) ? nodo * 10000 + h : int.MaxValue;
    }

    public static string Norm(string s) => new string(s.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

    public static bool NombresCoinciden(string a, string b)
    {
        a = Norm(a); b = Norm(b);
        return a.Length > 3 && b.Length > 3 && (a.Contains(b) || b.Contains(a));
    }

    public static string Tam(double bytes)
    {
        if (bytes >= 1099511627776.0) return (bytes / 1099511627776.0).ToString("0.00") + " TB";
        if (bytes >= 1073741824.0) return (bytes / 1073741824.0).ToString("0.0") + " GB";
        if (bytes >= 1048576.0) return (bytes / 1048576.0).ToString("0") + " MB";
        return (bytes / 1024.0).ToString("0") + " KB";
    }

    public static string Velocidad(double bytesSeg)
    {
        if (bytesSeg >= 1048576.0) return (bytesSeg / 1048576.0).ToString("0.0") + " MB/s";
        if (bytesSeg >= 1024.0) return (bytesSeg / 1024.0).ToString("0") + " KB/s";
        return "0 KB/s";
    }
}
