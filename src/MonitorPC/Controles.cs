using System.Globalization;
using System.Windows.Media.Animation;

namespace MonitorPC;

/// <summary>Anillo de porcentaje con transición animada y color por estado.</summary>
public class Anillo : FrameworkElement
{
    public static readonly DependencyProperty MostradoProperty = DependencyProperty.Register(nameof(Mostrado), typeof(double),
        typeof(Anillo), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public double Mostrado { get => (double)GetValue(MostradoProperty); set => SetValue(MostradoProperty, value); }

    public double Grosor = 5, TamTexto = 13;
    public bool SinPista;
    double? _valor;
    Nivel _nivel;
    string _texto = "–";
    bool _pulso;

    public void Fijar(double? valor, Nivel nivel = Nivel.Normal, string? texto = null)
    {
        _nivel = nivel;
        _texto = texto ?? (valor is double v ? v.ToString("0") : "–");
        double destino = valor ?? 0;
        if (_valor == null || !IsVisible)
        {
            BeginAnimation(MostradoProperty, null);
            Mostrado = destino;
        }
        else if (Math.Abs(destino - Mostrado) > 1)
        {
            var a = new DoubleAnimation(destino, TimeSpan.FromMilliseconds(350)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            Timeline.SetDesiredFrameRate(a, 20);
            BeginAnimation(MostradoProperty, a);
        }
        _valor = valor;

        // Pulso discreto en estado crítico.
        bool pulso = nivel == Nivel.Critico && IsVisible;
        if (pulso != _pulso)
        {
            _pulso = pulso;
            if (pulso)
            {
                var p = new DoubleAnimation(1, 0.5, TimeSpan.FromMilliseconds(800)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever };
                Timeline.SetDesiredFrameRate(p, 15);
                BeginAnimation(OpacityProperty, p);
            }
            else BeginAnimation(OpacityProperty, null);
        }
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight, r = Math.Min(w, h) / 2 - Grosor / 2;
        if (r <= 0) return;
        var c = new Point(w / 2, h / 2);
        var color = _valor == null ? Tema.Suave : Tema.De(_nivel);
        if (!SinPista)
        {
            dc.DrawEllipse(null, new Pen(Tema.Pista, Grosor), c, r, r);
            double f = Math.Clamp(Mostrado / 100, 0, 1);
            var pen = new Pen(color, Grosor) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            if (f > 0.999) dc.DrawEllipse(null, pen, c, r, r);
            else if (f > 0.004)
            {
                double ang = f * 2 * Math.PI;
                var g = new StreamGeometry();
                using (var ctx = g.Open())
                {
                    ctx.BeginFigure(new Point(c.X, c.Y - r), false, false);
                    ctx.ArcTo(new Point(c.X + r * Math.Sin(ang), c.Y - r * Math.Cos(ang)), new Size(r, r), 0, f > 0.5, SweepDirection.Clockwise, true, false);
                }
                g.Freeze();
                dc.DrawGeometry(null, pen, g);
            }
        }
        var ft = new FormattedText(_texto, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            new Typeface(Tema.Fuente, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal),
            SinPista ? TamTexto * 1.5 : TamTexto, SinPista ? Tema.Suave : Tema.Texto, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.DrawText(ft, new Point(c.X - ft.Width / 2, c.Y - ft.Height / 2));
    }
}

/// <summary>Barra de progreso fina con color por estado.</summary>
public class Barra : FrameworkElement
{
    double? _valor;
    Nivel _nivel;
    public Barra() { Height = 5; }

    public void Fijar(double? valor, Nivel nivel = Nivel.Normal) { _valor = valor; _nivel = nivel; InvalidateVisual(); }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight, r = h / 2;
        dc.DrawRoundedRectangle(Tema.Pista, null, new Rect(0, 0, w, h), r, r);
        if (_valor is double v && v > 0.5)
            dc.DrawRoundedRectangle(Tema.De(_nivel), null, new Rect(0, 0, Math.Max(h, w * Math.Clamp(v, 0, 100) / 100), h), r, r);
    }
}

/// <summary>Minigráfico de tendencia del widget (último minuto).</summary>
public class MiniGrafico : FrameworkElement
{
    public Serie? Serie, Serie2;
    public Brush Trazo = Tema.Cian, Trazo2 = Tema.Ambar;
    public bool Fijo100 = true;
    public double MinEscala = 1;
    public int Puntos = 60;

    public void Refrescar() => InvalidateVisual();

    protected override void OnRender(DrawingContext dc)
    {
        if (Serie == null) return;
        double[] a = Cola(Serie.Copia()), b = Serie2 != null ? Cola(Serie2.Copia()) : [];
        double max = Fijo100 ? 100 : Math.Max(MinEscala, Math.Max(Maximo(a), Maximo(b)) * 1.15);
        Dibujar(dc, a, max, Trazo, true);
        if (b.Length > 0) Dibujar(dc, b, max, Trazo2, false);
    }

    double[] Cola(double[] d) => d.Length > Puntos ? d[^Puntos..] : d;
    static double Maximo(double[] d) { double m = 0; foreach (var v in d) if (!double.IsNaN(v) && v > m) m = v; return m; }

    void Dibujar(DrawingContext dc, double[] d, double max, Brush trazo, bool relleno)
    {
        if (d.Length < 2) return;
        double w = ActualWidth, h = ActualHeight - 1, paso = w / (Puntos - 1);
        var linea = new StreamGeometry();
        var area = new StreamGeometry();
        using (var l = linea.Open())
        using (var ar = area.Open())
        {
            for (int k = 0; k < d.Length; k++)
            {
                double x = w - (d.Length - 1 - k) * paso;
                double y = h - Math.Clamp((double.IsNaN(d[k]) ? 0 : d[k]) / max, 0, 1) * (h - 1);
                var p = new Point(x, y);
                if (k == 0) { l.BeginFigure(p, false, false); ar.BeginFigure(new Point(x, h), true, true); ar.LineTo(p, false, false); }
                else { l.LineTo(p, true, true); ar.LineTo(p, false, false); }
            }
            ar.LineTo(new Point(w, h), false, false);
        }
        linea.Freeze(); area.Freeze();
        if (relleno) dc.DrawGeometry(Tema.Alfa(trazo, 38), null, area);
        dc.DrawGeometry(null, new Pen(trazo, 1.3) { LineJoin = PenLineJoin.Round }, linea);
    }
}

/// <summary>Gráfico del panel: una o dos series, rejilla y escala.</summary>
public class Grafico : FrameworkElement
{
    double[] _a = [], _b = [];
    public bool Fijo100;
    public double MinEscala = 1;
    public int Capacidad = 300;
    public Func<double, string> Formato = v => v.ToString("0");
    public Brush TrazoA = Tema.Cian, TrazoB = Tema.Ambar;
    public string? LeyendaA, LeyendaB;

    public Grafico() { Height = 150; }

    public void Fijar(double[] a, double[]? b = null, int? capacidad = null)
    {
        _a = a; _b = b ?? [];
        if (capacidad != null) Capacidad = Math.Max(2, capacidad.Value);
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        const double der = 62, sup = 20, inf = 6;
        double pw = w - der, ph = h - sup - inf;
        if (pw <= 10 || ph <= 10) return;
        double max = Fijo100 ? 100 : Math.Max(MinEscala, Math.Max(Maximo(_a), Maximo(_b)) * 1.2);
        var ppd = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var tipo = new Typeface(Tema.Fuente, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        for (int i = 0; i <= 2; i++)
        {
            double y = sup + ph * i / 2;
            dc.DrawLine(new Pen(Tema.Rejilla, 1), new Point(0, y), new Point(pw, y));
            var ft = new FormattedText(Formato(max * (2 - i) / 2), CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, tipo, 10.5, Tema.Suave, ppd);
            dc.DrawText(ft, new Point(pw + 6, y - ft.Height / 2));
        }
        double x = 0;
        foreach (var (ley, color) in new[] { (LeyendaA, TrazoA), (LeyendaB, TrazoB) })
        {
            if (ley == null) continue;
            dc.DrawRoundedRectangle(color, null, new Rect(x, 5, 9, 9), 2, 2);
            var ft = new FormattedText(ley, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, tipo, 11, Tema.Suave, ppd);
            dc.DrawText(ft, new Point(x + 13, 2));
            x += ft.Width + 28;
        }
        dc.PushTransform(new TranslateTransform(0, sup));
        Dibujar(dc, _a, max, TrazoA, true, pw, ph);
        Dibujar(dc, _b, max, TrazoB, false, pw, ph);
        dc.Pop();
    }

    static double Maximo(double[] d) { double m = 0; foreach (var v in d) if (!double.IsNaN(v) && v > m) m = v; return m; }

    void Dibujar(DrawingContext dc, double[] d, double max, Brush trazo, bool relleno, double w, double h)
    {
        if (d.Length < 2) return;
        double paso = w / (Capacidad - 1);
        var linea = new StreamGeometry();
        var area = new StreamGeometry();
        using (var l = linea.Open())
        using (var ar = area.Open())
        {
            bool abierto = false;
            double x0 = 0, xu = 0;
            for (int k = 0; k < d.Length; k++)
            {
                double x = w - (d.Length - 1 - k) * paso;
                if (x < 0) continue;
                if (double.IsNaN(d[k]))
                {
                    if (abierto) { ar.LineTo(new Point(xu, h), false, false); abierto = false; }
                    continue;
                }
                var p = new Point(x, h - Math.Clamp(d[k] / max, 0, 1) * h);
                if (!abierto)
                {
                    l.BeginFigure(p, false, false);
                    ar.BeginFigure(new Point(x, h), true, true); ar.LineTo(p, false, false);
                    abierto = true; x0 = x;
                }
                else { l.LineTo(p, true, true); ar.LineTo(p, false, false); }
                xu = x;
            }
            if (abierto) ar.LineTo(new Point(xu, h), false, false);
        }
        linea.Freeze(); area.Freeze();
        if (relleno) dc.DrawGeometry(Tema.Alfa(trazo, 34), null, area);
        dc.DrawGeometry(null, new Pen(trazo, 1.5) { LineJoin = PenLineJoin.Round }, linea);
    }
}
