global using System.Windows;
global using System.Windows.Controls;
global using System.Windows.Controls.Primitives;
global using System.Windows.Input;
global using System.Windows.Media;
global using MonitorPC.Core;

namespace MonitorPC;

static class Tema
{
    static SolidColorBrush B(string hex)
    {
        var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        b.Freeze();
        return b;
    }

    public static readonly Color ColorFondo = (Color)ColorConverter.ConvertFromString("#14171C");
    public static readonly Brush Texto = B("#F2F4F7"), Suave = B("#8E96A3"), Tarjeta = B("#1C2027"), Tarjeta2 = B("#15181D"),
        FondoPanel = B("#101216"), Pista = B("#2B313B"), Cian = B("#3DD6C6"), Ambar = B("#F5B544"), Coral = B("#FF6B6B"),
        Azul = B("#5AA9F5"), Resalte = B("#16FFFFFF"), Borde = B("#24FFFFFF"), Rejilla = B("#14FFFFFF");

    public static readonly FontFamily Fuente = new("Segoe UI Variable Display, Segoe UI");

    public static Brush De(Nivel n) => n switch { Nivel.Critico => Coral, Nivel.Advertencia => Ambar, _ => Cian };

    public static Brush Alfa(Brush b, byte alfa)
    {
        var c = ((SolidColorBrush)b).Color;
        var r = new SolidColorBrush(Color.FromArgb(alfa, c.R, c.G, c.B));
        r.Freeze();
        return r;
    }
}
