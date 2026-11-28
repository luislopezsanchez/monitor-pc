using System.Globalization;

namespace MonitorPC;

/// <summary>Barras de amenazas aisladas de los últimos 7 días (hoy a la derecha).</summary>
sealed class BarrasAmenazas : FrameworkElement
{
    static readonly string[] Letras = ["D", "L", "M", "X", "J", "V", "S"];
    int[] _v = new int[7];

    public BarrasAmenazas() { Height = 62; }
    public void Fijar(int[] v) { _v = v; InvalidateVisual(); }

    protected override void OnRender(DrawingContext dc)
    {
        int n = _v.Length;
        double w = ActualWidth, alto = ActualHeight - 28, slot = w / n, barra = 16;
        int max = Math.Max(1, _v.Max());
        double ppd = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var tipo = new Typeface(Tema.Fuente, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        for (int i = 0; i < n; i++)
        {
            var dia = DateTime.Today.AddDays(i - (n - 1));
            bool hoy = i == n - 1;
            double cx = slot * i + slot / 2;
            double h = _v[i] == 0 ? 3 : Math.Max(5, alto * _v[i] / max);
            var color = _v[i] == 0 ? Tema.Pista : hoy ? Tema.Ambar : Tema.Alfa(Tema.Ambar, 150);
            dc.DrawRoundedRectangle(color, null, new Rect(cx - barra / 2, 12 + alto - h, barra, h), 3, 3);
            if (_v[i] > 0)
            {
                var num = new FormattedText(_v[i].ToString(), CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, tipo, 10, hoy ? Tema.Texto : Tema.Suave, ppd);
                dc.DrawText(num, new Point(cx - num.Width / 2, 12 + alto - h - num.Height - 1));
            }
            var ft = new FormattedText(Letras[(int)dia.DayOfWeek], CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, tipo, 10.5, hoy ? Tema.Texto : Tema.Suave, ppd);
            if (hoy) dc.DrawRoundedRectangle(Tema.Resalte, null, new Rect(cx - 10, alto + 14, 20, 14), 4, 4);
            dc.DrawText(ft, new Point(cx - ft.Width / 2, alto + 14.5));
        }
    }
}

/// <summary>Contenido de la pestaña de Torvix: su estado y actividad si está instalado y, si no, la invitación a instalarlo.</summary>
sealed class VistaTorvix : StackPanel
{
    readonly InfoTorvix _t;
    readonly DetalleTorvix? _d;
    readonly Action _ocultar;

    public VistaTorvix(InfoTorvix t, DetalleTorvix? d, Action ocultar)
    {
        _t = t; _d = d; _ocultar = ocultar;
        if (t.Estado == EstadoTorvix.NoInstalado) Invitacion();
        else Estado();
    }

    static TextBlock T(string texto, double tam, Brush color, bool negrita = false, double arriba = 0, HorizontalAlignment ha = HorizontalAlignment.Left) => new()
    {
        Text = texto, FontSize = tam, Foreground = color, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, arriba, 0, 0),
        FontWeight = negrita ? FontWeights.SemiBold : FontWeights.Normal, HorizontalAlignment = ha,
        TextAlignment = ha == HorizontalAlignment.Center ? TextAlignment.Center : TextAlignment.Left,
    };

    static Border Boton(string texto, bool principal, Action clic)
    {
        var b = new Border
        {
            CornerRadius = new CornerRadius(principal ? 9 : 8), Padding = new Thickness(principal ? 22 : 14, principal ? 8 : 5, principal ? 22 : 14, principal ? 8 : 5), Cursor = Cursors.Hand,
            Background = principal ? Tema.Cian : Tema.Tarjeta2, BorderBrush = Tema.Borde, BorderThickness = new Thickness(principal ? 0 : 1),
            Child = new TextBlock { Text = texto, FontSize = principal ? 13 : 12, FontWeight = principal ? FontWeights.SemiBold : FontWeights.Normal, Foreground = principal ? new SolidColorBrush(Color.FromRgb(6, 16, 15)) : Tema.Texto },
        };
        b.MouseLeftButtonDown += (_, e) => { e.Handled = true; clic(); };
        return b;
    }

    static string Fecha(DateTime? d)
    {
        if (d is not DateTime x) return "—";
        if (x.Date == DateTime.Today) return "hoy " + x.ToString("HH:mm");
        if (x.Date == DateTime.Today.AddDays(-1)) return "ayer " + x.ToString("HH:mm");
        return x.ToString("d MMM", new CultureInfo("es-ES"));
    }

    static string Hora(DateTime x) => x.Date == DateTime.Today ? x.ToString("HH:mm") : x.Date == DateTime.Today.AddDays(-1) ? "ayer" : x.ToString("d MMM", new CultureInfo("es-ES"));

    static TextBlock Seccion(string texto) => T(texto, 10, Tema.Suave, true, 12);

    void Invitacion()
    {
        Children.Add(new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse("M12,1.5 L21.5,5 L21.5,12.2 C21.5,17.5 17.6,21.5 12,24.5 C6.4,21.5 2.5,17.5 2.5,12.2 L2.5,5 Z"), Stroke = Tema.Suave,
            StrokeThickness = 1.5, StrokeLineJoin = PenLineJoin.Round, Stretch = Stretch.Uniform, Width = 38, Height = 42, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 0),
        });
        Children.Add(T("Completa tu equipo con Torvix", 15, Tema.Texto, true, 8, HorizontalAlignment.Center));
        Children.Add(T("Un antivirus independiente que se suma a la protección de Windows.", 12, Tema.Suave, false, 4, HorizontalAlignment.Center));
        var lista = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 10, 0, 12) };
        foreach (var l in new[] { "Vigila archivos, web y memorias USB en tiempo real", "Se actualiza solo y casi no se nota", "Explica en lenguaje llano lo que encuentra" })
        {
            var fila = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };
            fila.Children.Add(new TextBlock { Text = "✓  ", FontSize = 12, Foreground = Tema.Cian, FontWeight = FontWeights.Bold });
            fila.Children.Add(new TextBlock { Text = l, FontSize = 12, Foreground = Tema.Texto });
            lista.Children.Add(fila);
        }
        Children.Add(lista);
        var cta = Boton("Descargar Torvix", true, TorvixLocal.AbrirWeb);
        cta.HorizontalAlignment = HorizontalAlignment.Center;
        Children.Add(cta);
        var ocultar = new TextBlock { Text = "Ocultar este hueco", FontSize = 11, Foreground = Tema.Suave, TextDecorations = TextDecorations.Underline, Cursor = Cursors.Hand, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 10, 0, 2) };
        ocultar.MouseLeftButtonDown += (_, e) => { e.Handled = true; _ocultar(); };
        Children.Add(ocultar);
        Children.Add(T("Se puede volver a mostrar desde Ajustes.", 10, Tema.Suave, false, 2, HorizontalAlignment.Center));
    }

    UniformGrid Hechos(params (string Nombre, string Valor, Brush? Color)[] datos)
    {
        var g = new UniformGrid { Columns = 4, Margin = new Thickness(0, 8, 0, 0) };
        foreach (var (n, v, c) in datos)
        {
            var sp = new StackPanel { Margin = new Thickness(0, 0, 8, 0) };
            sp.Children.Add(new TextBlock { Text = n, FontSize = 10, Foreground = Tema.Suave });
            sp.Children.Add(new TextBlock { Text = v, FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = c ?? Tema.Texto, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = v });
            g.Children.Add(sp);
        }
        return g;
    }

    /// <summary>Fila de escudo: punto de color, nombre y estado.</summary>
    static Grid Escudo(string nombre, string estado, bool ok)
    {
        var g = new Grid { Margin = new Thickness(0, 3, 0, 3) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
        g.ColumnDefinitions.Add(new ColumnDefinition());
        var punto = new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(4), Background = ok ? Tema.Cian : Tema.Suave, VerticalAlignment = VerticalAlignment.Center };
        var n = T(nombre, 12, Tema.Texto);
        var e = T(estado, 12, ok ? Tema.Texto : Tema.Suave);
        e.TextAlignment = TextAlignment.Right; e.HorizontalAlignment = HorizontalAlignment.Right; e.TextWrapping = TextWrapping.NoWrap; e.TextTrimming = TextTrimming.CharacterEllipsis; e.ToolTip = estado;
        Grid.SetColumn(n, 1); Grid.SetColumn(e, 2);
        g.Children.Add(punto); g.Children.Add(n); g.Children.Add(e);
        return g;
    }

    void Estado()
    {
        bool activo = _t.Estado == EstadoTorvix.Activo;
        var d = _d;

        var cab = new DockPanel();
        var desde = T(d?.EnMarchaDesde is DateTime m && activo ? "en marcha desde " + Fecha(m) : "", 11, Tema.Suave);
        DockPanel.SetDock(desde, Dock.Right);
        cab.Children.Add(desde);
        cab.Children.Add(T("TORVIX", 10, Tema.Suave, true));
        Children.Add(cab);

        if (!activo)
        {
            var av = new Border { CornerRadius = new CornerRadius(9), Padding = new Thickness(10, 7, 10, 7), Margin = new Thickness(0, 6, 0, 0), BorderThickness = new Thickness(1), Background = Tema.Alfa(Tema.Coral, 34), BorderBrush = Tema.Alfa(Tema.Coral, 100) };
            var sp = new StackPanel();
            sp.Children.Add(T("▲ La protección de Torvix está parada", 12, Tema.Coral, true));
            sp.Children.Add(T("No se vigilan archivos, web ni memorias USB. Ábrelo y reactívala.", 11.5, Tema.Texto, false, 3));
            av.Child = sp;
            Children.Add(av);
        }

        string firmas = d?.FirmasVersion ?? "—";
        Children.Add(Hechos(
            ("Protección", activo ? "Activa" : "Parada", activo ? null : Tema.Coral),
            ("Versión", _t.Version ?? "—", null),
            ("Firmas", firmas + (d?.FirmasTotal is long ft ? $" · {ft / 1e6:0.0} M".Replace('.', ',') : ""), null),
            ("Actualizadas", Fecha(d?.FirmasFecha ?? _t.Firmas) + (d?.FirmasAuto == true ? " (auto)" : ""), null)));

        if (d == null)
        {
            Children.Add(T("Leyendo la actividad de Torvix…", 11.5, Tema.Suave, false, 12));
        }
        else
        {
            string analisis = d.UltimoAnalisis is DateTime a ? Fecha(a) : "ninguno";
            Children.Add(Hechos(
                ("Último análisis", analisis, d.AnalisisLimpio == false ? Tema.Ambar : null),
                ("Amenazas hoy", d.AmenazasHoy.ToString("N0"), d.AmenazasHoy > 0 ? Tema.Ambar : null),
                ("En cuarentena", d.Cuarentena.ToString("N0"), null),
                ("USB revisadas hoy", d.UsbHoy.ToString("N0"), null)));

            Children.Add(Seccion("AMENAZAS AISLADAS · ÚLTIMOS 7 DÍAS"));
            var barras = new BarrasAmenazas { Margin = new Thickness(0, 2, 0, 0) };
            barras.Fijar(d.AmenazasSemana);
            Children.Add(barras);

            Children.Add(Seccion("ESCUDOS"));
            Children.Add(Escudo("Archivos", activo ? "vigilando en tiempo real" : "parado", activo));
            Children.Add(Escudo("Web", d.NavegadorConectado ? "extensión conectada" : "sin extensión en el navegador", d.NavegadorConectado && activo));
            Children.Add(Escudo("Memorias USB", activo ? (d.UsbHoy > 0 ? $"{d.UsbHoy} revisada(s) hoy" : "vigilando") : "parado", activo));
            Children.Add(Escudo("Red", d.RedActiva ? $"{d.RedIps:N0} IP vigiladas · {d.RedBloqueos} bloqueos" : "desactivada", d.RedActiva && activo));
            if (d.Dispositivos > 0) Children.Add(Escudo("Red de casa", $"{d.Dispositivos} dispositivos conocidos", activo));

            Children.Add(Seccion("ACTIVIDAD RECIENTE"));
            if (d.Recientes.Count == 0) Children.Add(T("Sin actividad registrada.", 11.5, Tema.Suave, false, 3));
            foreach (var e in d.Recientes)
            {
                var fila = new Grid { Margin = new Thickness(0, 3, 0, 0) };
                fila.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
                fila.ColumnDefinitions.Add(new ColumnDefinition());
                var h = T(Hora(e.Hora), 11, Tema.Suave);
                var sp = new StackPanel { Orientation = Orientation.Horizontal };
                var titulo = new TextBlock { Text = e.Titulo + (e.Veces > 1 ? $" ×{e.Veces}" : ""), FontSize = 11.5, FontWeight = FontWeights.SemiBold, Foreground = e.Nivel == Nivel.Normal ? Tema.Texto : Tema.Ambar };
                var detalle = new TextBlock { Text = "  " + e.Detalle, FontSize = 11, Foreground = Tema.Suave, TextTrimming = TextTrimming.CharacterEllipsis };
                var dock = new DockPanel();
                DockPanel.SetDock(titulo, Dock.Left);
                dock.Children.Add(titulo); dock.Children.Add(detalle);
                dock.ToolTip = $"{e.Hora:d MMM HH:mm} · {e.Titulo} · {e.Detalle}";
                Grid.SetColumn(dock, 1);
                fila.Children.Add(h); fila.Children.Add(dock);
                Children.Add(fila);
            }
        }

        var botones = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0) };
        botones.Children.Add(Boton("Abrir Torvix", false, () => TorvixLocal.Abrir(_t)));
        Children.Add(botones);
        Children.Add(T("El widget solo lee lo que Torvix deja en este equipo; no se conecta a ningún servidor.", 10, Tema.Suave, false, 10));
    }
}
