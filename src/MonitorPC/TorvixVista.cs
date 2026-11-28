using System.Globalization;

namespace MonitorPC;

/// <summary>Contenido de la pestaña de Torvix: su estado si está instalado y, si no, la invitación a instalarlo.</summary>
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
            CornerRadius = new CornerRadius(principal ? 9 : 8), Padding = new Thickness(principal ? 22 : 14, principal ? 8 : 6, principal ? 22 : 14, principal ? 8 : 6), Cursor = Cursors.Hand,
            Background = principal ? Tema.Cian : Tema.Tarjeta2, BorderBrush = Tema.Borde, BorderThickness = new Thickness(principal ? 0 : 1),
            Child = new TextBlock { Text = texto, FontSize = principal ? 13 : 12, FontWeight = FontWeights.SemiBold, Foreground = principal ? new SolidColorBrush(Color.FromRgb(6, 16, 15)) : Tema.Texto },
        };
        b.MouseEnter += (_, _) => { if (!principal) b.Background = Tema.Pista; };
        b.MouseLeave += (_, _) => { if (!principal) b.Background = Tema.Tarjeta2; };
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

    /// <summary>Fila como las de las demás pestañas: nombre, barra y valor.</summary>
    static Grid Fila(string nombre, double porc, string valor, Brush? color = null, string? ayuda = null)
    {
        var g = new Grid { Margin = new Thickness(0, 3, 0, 3), Background = Brushes.Transparent, ToolTip = ayuda };
        g.ColumnDefinitions.Add(new ColumnDefinition());
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(72) });
        var n = new TextBlock { Text = nombre, FontSize = 12, Foreground = Tema.Texto, TextTrimming = TextTrimming.CharacterEllipsis };
        var b = new Barra { Height = 4, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
        b.Fijar(porc, Nivel.Normal);
        var v = new TextBlock { Text = valor, FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = color ?? Tema.Texto, HorizontalAlignment = HorizontalAlignment.Right, TextTrimming = TextTrimming.CharacterEllipsis };
        Grid.SetColumn(b, 1); Grid.SetColumn(v, 2);
        g.Children.Add(n); g.Children.Add(b); g.Children.Add(v);
        return g;
    }

    enum EstadoEscudo { Activo, Parado, Falta, Desconocido }

    /// <summary>Etiqueta de escudo: punto de color, nombre y estado en palabras. Cian activo, rojo parado, gris si falta algo.</summary>
    static Border Escudo(string nombre, EstadoEscudo e, string ayuda)
    {
        var color = e switch { EstadoEscudo.Activo => Tema.Cian, EstadoEscudo.Parado => Tema.Coral, _ => Tema.Suave };
        string texto = e switch { EstadoEscudo.Activo => "Activo", EstadoEscudo.Parado => "Parado", EstadoEscudo.Falta => nombre == "Web" ? "Sin extensión" : "Apagado", _ => "—" };
        var dock = new DockPanel();
        var est = new TextBlock { Text = texto, FontSize = 11.5, FontWeight = FontWeights.SemiBold, Foreground = color, VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(est, Dock.Right);
        var punto = new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(4), Background = color, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(punto, Dock.Left);
        dock.Children.Add(est); dock.Children.Add(punto);
        dock.Children.Add(new TextBlock { Text = nombre, FontSize = 12, Foreground = Tema.Texto, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
        return new Border
        {
            Child = dock, CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 3, 6, 3),
            Background = Tema.Alfa(color, 22), BorderBrush = Tema.Alfa(color, 70), BorderThickness = new Thickness(1), ToolTip = ayuda,
        };
    }

    void Estado()
    {
        bool activo = _t.Estado == EstadoTorvix.Activo;
        var d = _d;

        if (!activo)
        {
            var av = new Border { CornerRadius = new CornerRadius(9), Padding = new Thickness(10, 7, 10, 7), Margin = new Thickness(0, 0, 0, 8), BorderThickness = new Thickness(1), Background = Tema.Alfa(Tema.Coral, 34), BorderBrush = Tema.Alfa(Tema.Coral, 100) };
            var sp = new StackPanel();
            sp.Children.Add(T("▲ La protección de Torvix está parada", 12, Tema.Coral, true));
            sp.Children.Add(T("No se vigilan archivos, web ni memorias USB. Ábrelo y reactívala.", 11.5, Tema.Texto, false, 3));
            av.Child = sp;
            Children.Add(av);
        }

        // Cuatro datos clave, como en las demás pestañas. El detalle técnico va al pasar el ratón.
        var hechos = new UniformGrid { Columns = 4 };
        string ayudaFirmas = d?.FirmasVersion is string fv ? $"Firmas {fv}" + (d.FirmasTotal is long ft ? $" · {ft:N0} firmas" : "") + (d.FirmasAuto == true ? " · actualización automática" : "") : "Fecha de la última actualización de firmas";
        foreach (var (n, v, c, ayuda) in new (string, string, Brush?, string?)[]
        {
            ("Protección", activo ? "Activa" : "Parada", activo ? null : Tema.Coral, d?.EnMarchaDesde is DateTime m && activo ? "En marcha desde " + Fecha(m) : null),
            ("Versión", _t.Version ?? "—", null, null),
            ("Firmas", Fecha(d?.FirmasFecha ?? _t.Firmas), null, ayudaFirmas),
            ("Último análisis", Fecha(d?.UltimoAnalisis), d?.AnalisisLimpio == false ? Tema.Ambar : null,
                d?.UltimoAnalisis == null ? null : d.AnalisisLimpio == false ? "Encontró amenazas" : d.AnalisisArchivos is long na && na > 0 ? $"{na:N0} archivos, sin amenazas" : "Sin amenazas"),
        })
        {
            var sp = new StackPanel { Margin = new Thickness(0, 0, 8, 0), Background = Brushes.Transparent, ToolTip = ayuda };
            sp.Children.Add(new TextBlock { Text = n, FontSize = 10.5, Foreground = Tema.Suave });
            sp.Children.Add(new TextBlock { Text = v, FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = c ?? Tema.Texto, TextTrimming = TextTrimming.CharacterEllipsis });
            hechos.Children.Add(sp);
        }
        Children.Add(hechos);

        // Escudos: un estado (encendido o no), no una cantidad. Etiquetas con punto de color, dos por fila.
        Children.Add(Seccion("ESCUDOS"));
        bool web = activo && d?.NavegadorConectado == true;
        var escudos = new UniformGrid { Columns = 2, Margin = new Thickness(0, 2, 0, 0) };
        escudos.Children.Add(Escudo("Archivos", activo ? EstadoEscudo.Activo : EstadoEscudo.Parado, "Vigilancia de archivos en tiempo real"));
        escudos.Children.Add(Escudo("Web", web ? EstadoEscudo.Activo : d == null ? EstadoEscudo.Desconocido : activo ? EstadoEscudo.Falta : EstadoEscudo.Parado,
            web ? "La extensión de Torvix está conectada al navegador" : "La protección web necesita la extensión de Torvix en el navegador"));
        escudos.Children.Add(Escudo("USB", activo ? EstadoEscudo.Activo : EstadoEscudo.Parado, "Revisión de memorias USB al conectarlas"));
        escudos.Children.Add(Escudo("Red", d?.RedActiva == true ? (activo ? EstadoEscudo.Activo : EstadoEscudo.Parado) : d == null ? EstadoEscudo.Desconocido : EstadoEscudo.Falta,
            d?.RedActiva == true ? $"{d.RedIps:N0} direcciones peligrosas vigiladas · {d.RedBloqueos} bloqueos" : "Protección de red desactivada en Torvix"));
        Children.Add(escudos);

        // Hoy: barras relativas entre sí.
        Children.Add(Seccion("HOY"));
        if (d == null) Children.Add(T("Leyendo la actividad de Torvix…", 11.5, Tema.Suave, false, 3));
        else
        {
            double max = Math.Max(1, Math.Max(d.AmenazasHoy, Math.Max(d.UsbHoy, d.Cuarentena)));
            string recientes = d.Recientes.Count == 0 ? "Sin actividad registrada"
                : "Actividad reciente:\n" + string.Join("\n", d.Recientes.Select(e => $"{e.Hora:HH:mm}  {e.Titulo}{(e.Veces > 1 ? $" ×{e.Veces}" : "")} · {e.Detalle}"));
            int semana = d.AmenazasSemana.Sum();
            Children.Add(Fila("Amenazas aisladas", 100 * d.AmenazasHoy / max, d.AmenazasHoy.ToString("N0"), null, recientes));
            Children.Add(Fila("Memorias USB revisadas", 100 * d.UsbHoy / max, d.UsbHoy.ToString("N0")));
            Children.Add(Fila("En cuarentena", 100 * d.Cuarentena / max, d.Cuarentena.ToString("N0"), null, $"Últimos 7 días: {semana} amenaza(s) aisladas"));
        }

        var botones = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0) };
        botones.Children.Add(Boton("Abrir Torvix", false, () => TorvixLocal.Abrir(_t)));
        Children.Add(botones);
        Children.Add(T("Datos leídos de Torvix en este equipo.", 10, Tema.Suave, false, 8));
    }
}
