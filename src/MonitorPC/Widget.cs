using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Media.Animation;

namespace MonitorPC;

/// <summary>Línea fina bajo cada valor de la barra; se desliza hasta el valor nuevo.</summary>
sealed class Linea : FrameworkElement
{
    public static readonly DependencyProperty MostradoProperty = DependencyProperty.Register(nameof(Mostrado), typeof(double),
        typeof(Linea), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public double Mostrado { get => (double)GetValue(MostradoProperty); set => SetValue(MostradoProperty, value); }
    Nivel _n;
    bool _ini;

    public Linea() { Height = 2; }

    public void Fijar(double? valor, Nivel n)
    {
        double d = Math.Clamp(valor ?? 0, 0, 100);
        if (n != _n) { _n = n; InvalidateVisual(); }
        if (!_ini || !IsVisible) { _ini = true; BeginAnimation(MostradoProperty, null); Mostrado = d; }
        else if (Math.Abs(d - Mostrado) > 0.8)
        {
            var a = new DoubleAnimation(d, TimeSpan.FromMilliseconds(600)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            Timeline.SetDesiredFrameRate(a, 20);
            BeginAnimation(MostradoProperty, a);
        }
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        dc.DrawRoundedRectangle(Tema.Pista, null, new Rect(0, 0, w, h), 1, 1);
        if (Mostrado > 0.5) dc.DrawRoundedRectangle(Tema.De(_n), null, new Rect(0, 0, Math.Max(h, w * Mostrado / 100), h), 1, 1);
    }
}

/// <summary>
/// Círculo principal, a la izquierda: el escudo de Torvix. Con Torvix en marcha muestra su estado en color; parado, en rojo
/// y latiendo; sin Torvix, un hueco discontinuo con «+» que respira despacio y que invita a completar el equipo.
/// </summary>
sealed class Orbe : FrameworkElement
{
    public static readonly DependencyProperty FaseProperty = DependencyProperty.Register(nameof(Fase), typeof(double),
        typeof(Orbe), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public double Fase { get => (double)GetValue(FaseProperty); set => SetValue(FaseProperty, value); }

    static readonly Geometry Escudo = Geometry.Parse("M12,1.5 L21.5,5 L21.5,12.2 C21.5,17.5 17.6,21.5 12,24.5 C6.4,21.5 2.5,17.5 2.5,12.2 L2.5,5 Z");
    static readonly Geometry Tic = Geometry.Parse("M7.6,12.8 L10.8,16 L16.6,9.6");
    static readonly Brush Fondo = Fijo(Color.FromRgb(0x17, 0x1B, 0x22)), Gris = Fijo(Color.FromRgb(0x8A, 0x97, 0xA8)), Tinta = Fijo(Color.FromRgb(0x0B, 0x0E, 0x12));
    static Brush Fijo(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }

    EstadoTorvix _e = EstadoTorvix.NoInstalado;
    string _modo = "";

    public Orbe() { Width = Height = 48; Cursor = Cursors.Hand; }

    public void Fijar(EstadoTorvix e)
    {
        if (e != _e) { _e = e; InvalidateVisual(); }
        string modo = IsVisible ? e.ToString() : "";
        if (modo == _modo) return;
        _modo = modo;
        BeginAnimation(FaseProperty, null); BeginAnimation(OpacityProperty, null); Opacity = 1; Fase = 0;
        if (modo == nameof(EstadoTorvix.NoInstalado))
        {
            var a = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(2200)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase() };
            Timeline.SetDesiredFrameRate(a, 10);
            BeginAnimation(FaseProperty, a);
        }
        else if (modo == nameof(EstadoTorvix.Parado))
        {
            var p = new DoubleAnimation(1, 0.5, TimeSpan.FromMilliseconds(700)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever };
            Timeline.SetDesiredFrameRate(p, 15);
            BeginAnimation(OpacityProperty, p);
        }
    }

    protected override void OnRender(DrawingContext dc)
    {
        double R = ActualWidth / 2;
        var c = new Point(R, R);
        var cian = ((SolidColorBrush)Tema.Cian).Color;
        switch (_e)
        {
            case EstadoTorvix.Activo:
                dc.DrawEllipse(Fondo, new Pen(Tema.Alfa(Tema.Cian, 190), 1.3), c, R - 0.7, R - 0.7);
                Dibujar(dc, Tema.Cian, Tema.Alfa(Tema.Cian, 45), true);
                break;
            case EstadoTorvix.Parado:
                dc.DrawEllipse(Fondo, new Pen(Tema.Coral, 1.3), c, R - 0.7, R - 0.7);
                Dibujar(dc, Tema.Coral, Tema.Alfa(Tema.Coral, 45), false);
                dc.DrawLine(new Pen(Tema.Coral, 2.2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, new Point(24, 19), new Point(24, 25));
                dc.DrawEllipse(Tema.Coral, null, new Point(24, 28.6), 1.3, 1.3);
                break;
            default:
                // Contorno discontinuo que pasa despacio del gris al color de acento.
                var g = ((SolidColorBrush)Gris).Color;
                byte M(byte a, byte b) => (byte)(a + (b - a) * Fase);
                var borde = new SolidColorBrush(Color.FromRgb(M(g.R, cian.R), M(g.G, cian.G), M(g.B, cian.B)));
                if (Fase > 0.5) dc.DrawEllipse(Tema.Alfa(Tema.Cian, (byte)(30 * (Fase - 0.5) * 2)), null, c, R - 0.7, R - 0.7);
                dc.DrawEllipse(null, new Pen(borde, 1.5) { DashStyle = new DashStyle([3, 3], 0) }, c, R - 0.7, R - 0.7);
                Dibujar(dc, Gris, null, false);
                // Insignia «+»
                var p = new Point(R * 2 - 8, R * 2 - 8);
                dc.DrawEllipse(Tema.Cian, new Pen(Tinta, 2), p, 9.5, 9.5);
                var lapiz = new Pen(Tinta, 2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
                dc.DrawLine(lapiz, new Point(p.X - 4, p.Y), new Point(p.X + 4, p.Y));
                dc.DrawLine(lapiz, new Point(p.X, p.Y - 4), new Point(p.X, p.Y + 4));
                break;
        }
    }

    static void Dibujar(DrawingContext dc, Brush trazo, Brush? relleno, bool tic)
    {
        dc.PushTransform(new TranslateTransform(12, 10.5));
        dc.DrawGeometry(relleno, new Pen(trazo, 1.8) { LineJoin = PenLineJoin.Round }, Escudo);
        if (tic) dc.DrawGeometry(null, new Pen(trazo, 2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }, Tic);
        dc.Pop();
    }
}
/// <summary>Un valor de la barra compacta: título, cifra, dato secundario y línea animada.</summary>
sealed class Segmento : Border
{
    readonly TextBlock _titulo, _valor, _extra;
    readonly Linea _linea = new() { Margin = new Thickness(0, 2, 0, 0) };
    bool _activo;

    public Segmento(string titulo, double ancho)
    {
        Width = ancho; Padding = new Thickness(6, 1, 6, 2); CornerRadius = new CornerRadius(7); Cursor = Cursors.Hand;
        Background = Brushes.Transparent; VerticalAlignment = VerticalAlignment.Center;
        _titulo = new TextBlock { Text = titulo, FontSize = 8.5, FontWeight = FontWeights.SemiBold, Foreground = Tema.Suave };
        _valor = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis, FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = Tema.Texto };
        _extra = new TextBlock { FontSize = 9.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(4, 0, 0, 1), VerticalAlignment = VerticalAlignment.Bottom };
        var v = new StackPanel { Orientation = Orientation.Horizontal };
        v.Children.Add(_valor); v.Children.Add(_extra);
        var sp = new StackPanel();
        sp.Children.Add(_titulo); sp.Children.Add(v); sp.Children.Add(_linea);
        Child = sp;
        MouseEnter += (_, _) => Background = Tema.Resalte;
        MouseLeave += (_, _) => Background = _activo ? Tema.Resalte : Brushes.Transparent;
    }

    public void Poner(string valor, string extra, double? porc, Nivel n)
    {
        _valor.Text = valor; _extra.Text = extra;
        var c = n == Nivel.Normal ? Tema.Suave : Tema.De(n);
        _titulo.Foreground = c; _extra.Foreground = c;
        _linea.Fijar(porc, n);
    }

    public void Activo(bool a) { _activo = a; if (!IsMouseOver) Background = a ? Tema.Resalte : Brushes.Transparent; }
}

/// <summary>Pestaña de la vista ampliada: anillo y nombre.</summary>
sealed class Pestana : Border
{
    public readonly Anillo Anillo = new() { Width = 40, Height = 40, Grosor = 4, TamTexto = 10.5, HorizontalAlignment = HorizontalAlignment.Center };
    readonly TextBlock _t;

    public Pestana(string nombre)
    {
        Padding = new Thickness(0, 6, 0, 5); CornerRadius = new CornerRadius(10, 10, 0, 0); Cursor = Cursors.Hand;
        BorderThickness = new Thickness(0, 2, 0, 0); BorderBrush = Brushes.Transparent; Background = Brushes.Transparent;
        _t = new TextBlock { Text = nombre, FontSize = 9, FontWeight = FontWeights.SemiBold, Foreground = Tema.Suave, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 3, 0, 0) };
        var sp = new StackPanel();
        sp.Children.Add(Anillo); sp.Children.Add(_t);
        Child = sp;
    }

    public void Activa(bool a, Nivel n)
    {
        Background = a ? Tema.Tarjeta : Brushes.Transparent;
        BorderBrush = a ? Tema.De(n) : Brushes.Transparent;
        _t.Foreground = a ? Tema.Texto : Tema.Suave;
    }
}

/// <summary>Widget de escritorio: barra compacta con los valores clave y, al ampliar, el detalle de cada recurso.</summary>
sealed class Widget : Window
{
    static readonly (string Clave, string Nombre, double Ancho)[] Mods =
        [("cpu", "CPU", 68), ("ram", "RAM", 48), ("gpu", "GPU", 72), ("disco", "DISCO", 48), ("red", "RED", 86), ("bat", "BATERÍA", 58)];

    readonly Contexto _c;
    readonly Border _marco;
    readonly StackPanel _detalle = new() { Margin = new Thickness(4, 0, 4, 4), Visibility = Visibility.Collapsed };
    readonly Orbe _orbe = new() { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
    StackPanel _barra = null!;
    bool _orbeVisible = true;
    // Pestaña de Torvix (se abre con el círculo): sustituye al contenido normal mientras está abierta.
    readonly StackPanel _tvCont = new();
    Border _tvBorde = null!;
    string _tvFirma = "";
    readonly Dictionary<string, (UIElement Sep, UIElement Caja)> _cajas = [];
    readonly Dictionary<string, Segmento> _seg = [];
    readonly Dictionary<string, Pestana> _tab = [];
    readonly UniformGrid _tabs = new() { Rows = 1 };
    readonly RotateTransform _giro = new(0, 6, 6);
    readonly Dictionary<string, bool> _hay = new() { ["cpu"] = true, ["ram"] = true, ["gpu"] = false, ["disco"] = true, ["red"] = true, ["bat"] = false };

    readonly Border _aviso;
    readonly TextBlock _avTitulo, _avDatos, _avIr, _subtitulo, _pieTexto;
    readonly TextBlock[] _hNombre = new TextBlock[4], _hValor = new TextBlock[4];
    readonly MiniGrafico _graf = new() { Height = 40, Margin = new Thickness(0, 8, 0, 2), Puntos = 120 };
    readonly FilaLista[] _filas = new FilaLista[5];
    readonly TextBlock _leyenda = new() { FontSize = 10, Foreground = Tema.Suave, Margin = new Thickness(0, 0, 0, 2) };
    readonly Hilos _hilos = new();
    readonly StackPanel _hilosCaja = new();
    readonly ListaDiscos _discos = new();
    readonly Semana _semana = new();
    readonly StackPanel _semanaCaja = new();
    readonly StackPanel _todo = new();
    DateTime _semanaLeida;
    // Diagnóstico dentro del widget: sustituye al contenido de la pestaña mientras está abierto.
    bool _verDiag;
    string _diagFirma = "";
    readonly StackPanel _diag = new();
    Border _diagBorde = null!, _contenido = null!;
    UniformGrid _hechos = null!;
    readonly TextBlock _equipo = new() { FontSize = 10.5, Foreground = Tema.Suave, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 0, 8) };
    readonly TextBlock _panelTxt = new() { Text = "Historial y ajustes", FontSize = 11.5, Foreground = Tema.Texto };
    bool _franjaSensores;
    readonly Border _piePunto = new() { Width = 8, Height = 8, CornerRadius = new CornerRadius(4), Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
    List<Hallazgo> _hallazgos = [];
    // Franja bajo la barra: solo aparece cuando hay un aviso y el widget está reducido.
    readonly Border _franja;
    readonly TextBlock _frTitulo = new() { FontSize = 11, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
    readonly TextBlock _frDatos = new() { FontSize = 11, Foreground = Tema.Texto, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    readonly TextBlock _frIr = new() { Text = "Qué hacer ›", FontSize = 11, FontWeight = FontWeights.SemiBold, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };

    public Widget(Contexto c)
    {
        _c = c;
        Title = "Monitor PC"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ShowInTaskbar = false; ResizeMode = ResizeMode.NoResize; SizeToContent = SizeToContent.WidthAndHeight;
        FontFamily = Tema.Fuente; UseLayoutRounding = true; ShowActivated = false;

        // Barra compacta
        var barra = _barra = new StackPanel { Orientation = Orientation.Horizontal, Height = 30, Margin = new Thickness(26, 4, 5, 4) };
        _orbe.MouseLeftButtonDown += (_, e) => { e.Handled = true; ArrastrarOClic(() => Pestana("tv")); };

        foreach (var (clave, nombre, ancho) in Mods)
        {
            var s = new Segmento(nombre, ancho);
            s.MouseLeftButtonDown += (_, e) => { e.Handled = true; ArrastrarOClic(() => { if (clave != "bat") Pestana(clave); }); };
            _seg[clave] = s;
            // Separador vertical fino entre valores, como divisor.
            var sep = new Border { Width = 1, Height = 18, Background = Tema.Alfa(Tema.Texto, 40), Margin = new Thickness(2, 0, 2, 0), VerticalAlignment = VerticalAlignment.Center };
            var caja = new StackPanel { Orientation = Orientation.Horizontal };
            caja.Children.Add(sep); caja.Children.Add(s);
            _cajas[clave] = (sep, caja);
            barra.Children.Add(caja);
        }
        var flecha = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse("M2,4 L6,8 L10,4"), Stroke = Tema.Texto, StrokeThickness = 1.6, Width = 12, Height = 12,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, RenderTransform = _giro,
        };
        var mas = new Border
        {
            Width = 22, Height = 22, CornerRadius = new CornerRadius(11), Background = Tema.Tarjeta, BorderBrush = Tema.Borde, BorderThickness = new Thickness(1),
            Margin = new Thickness(3, 0, 0, 0), Cursor = Cursors.Hand, Child = flecha, VerticalAlignment = VerticalAlignment.Center, ToolTip = "Ampliar o reducir",
        };
        mas.MouseEnter += (_, _) => mas.Background = Tema.Pista;
        mas.MouseLeave += (_, _) => mas.Background = Tema.Tarjeta;
        mas.MouseLeftButtonDown += (_, e) => { e.Handled = true; Ampliar(!_c.Config.Ampliado); };
        barra.Children.Add(mas);

        // Vista ampliada
        foreach (var (clave, nombre, _) in Mods)
        {
            if (clave == "bat") continue;
            var p = new Pestana(nombre);
            p.MouseLeftButtonDown += (_, e) => { e.Handled = true; Pestana(clave); };
            _tab[clave] = p;
            _tabs.Children.Add(p);
        }
        _avTitulo = new TextBlock { FontSize = 11.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
        _avDatos = new TextBlock { FontSize = 11.5, Foreground = Tema.Texto, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        _avIr = new TextBlock { Text = "Qué hacer ›", FontSize = 11.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        var avDock = new DockPanel();
        DockPanel.SetDock(_avIr, Dock.Right); DockPanel.SetDock(_avTitulo, Dock.Left);
        avDock.Children.Add(_avIr); avDock.Children.Add(_avTitulo); avDock.Children.Add(_avDatos);
        _aviso = new Border { CornerRadius = new CornerRadius(9), Padding = new Thickness(10, 7, 10, 7), Margin = new Thickness(0, 0, 0, 11), BorderThickness = new Thickness(1), Cursor = Cursors.Hand, Child = avDock };
        _aviso.MouseLeftButtonDown += (_, e) => { e.Handled = true; Diagnostico(); };

        var hechos = _hechos = new UniformGrid { Columns = 4 };
        for (int i = 0; i < 4; i++)
        {
            _hNombre[i] = new TextBlock { FontSize = 10, Foreground = Tema.Suave };
            _hValor[i] = new TextBlock { FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = Tema.Texto, TextTrimming = TextTrimming.CharacterEllipsis };
            var sp = new StackPanel { Margin = new Thickness(0, 0, 8, 0) };
            sp.Children.Add(_hNombre[i]); sp.Children.Add(_hValor[i]);
            hechos.Children.Add(sp);
        }
        _subtitulo = new TextBlock { FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = Tema.Suave, Margin = new Thickness(0, 8, 0, 3) };
        _hilosCaja.Children.Add(new TextBlock { Text = "CARGA POR HILO", FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = Tema.Suave, Margin = new Thickness(0, 8, 0, 4) });
        _hilosCaja.Children.Add(_hilos);
        _semanaCaja.Children.Add(new TextBlock { Text = "ÚLTIMOS 7 DÍAS", FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = Tema.Suave, Margin = new Thickness(0, 10, 0, 3) });
        _semanaCaja.Children.Add(_semana);
        var cont = new StackPanel();
        cont.Children.Add(_equipo); cont.Children.Add(_aviso); cont.Children.Add(hechos); cont.Children.Add(_graf); cont.Children.Add(_leyenda);
        cont.Children.Add(_hilosCaja); cont.Children.Add(_subtitulo); cont.Children.Add(_discos);
        for (int i = 0; i < _filas.Length; i++) { _filas[i] = new FilaLista(); cont.Children.Add(_filas[i]); }
        cont.Children.Add(_semanaCaja);        var contenido = _contenido = new Border { Background = Tema.Tarjeta, CornerRadius = new CornerRadius(0, 0, 12, 12), Padding = new Thickness(12, 10, 12, 10), Child = cont };
        _tvBorde = new Border { Background = Tema.Tarjeta, CornerRadius = new CornerRadius(12), Padding = new Thickness(12, 10, 12, 10), Child = _tvCont, Visibility = Visibility.Collapsed };
        _diagBorde = new Border { Background = Tema.Tarjeta, CornerRadius = new CornerRadius(12), Padding = new Thickness(12, 10, 12, 10), Child = _diag, Visibility = Visibility.Collapsed };

        _pieTexto = new TextBlock { FontSize = 11.5, Foreground = Tema.Suave, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        var panel = new Border
        {
            Background = Tema.Tarjeta, BorderBrush = Tema.Borde, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 3, 10, 3), Cursor = Cursors.Hand,
            Child = _panelTxt,
        };
        panel.MouseEnter += (_, _) => panel.Background = Tema.Pista;
        panel.MouseLeave += (_, _) => panel.Background = Tema.Tarjeta;
        panel.MouseLeftButtonDown += (_, e) => { e.Handled = true; _c.AbrirPanel("Historial"); };
        var pie = new DockPanel { Margin = new Thickness(6, 8, 2, 2) };
        DockPanel.SetDock(panel, Dock.Right); DockPanel.SetDock(_piePunto, Dock.Left);
        pie.Children.Add(panel); pie.Children.Add(_piePunto); pie.Children.Add(_pieTexto);

        _detalle.Children.Add(_tabs); _detalle.Children.Add(contenido); _detalle.Children.Add(_diagBorde); _detalle.Children.Add(_tvBorde); _detalle.Children.Add(pie);

        var frDock = new DockPanel();
        DockPanel.SetDock(_frIr, Dock.Right); DockPanel.SetDock(_frTitulo, Dock.Left);
        frDock.Children.Add(_frIr); frDock.Children.Add(_frTitulo); frDock.Children.Add(_frDatos);
        _franja = new Border
        {
            CornerRadius = new CornerRadius(8), Padding = new Thickness(9, 4, 9, 4), Margin = new Thickness(26, 0, 5, 6), BorderThickness = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Left,
            Cursor = Cursors.Hand, Child = frDock, Visibility = Visibility.Collapsed,
        };
        // Mismo ancho que la barra: un texto largo no debe ensanchar el widget.
        _franja.SetBinding(WidthProperty, new System.Windows.Data.Binding("ActualWidth") { Source = barra });
        _franja.MouseLeftButtonDown += (_, e) => { e.Handled = true; ArrastrarOClic(() => { if (_franjaSensores) _c.ReiniciarComoAdmin(); else Diagnostico(); }); };

        _todo.Children.Add(barra); _todo.Children.Add(_franja); _todo.Children.Add(_detalle);
        _marco = new Border { BorderThickness = new Thickness(1), BorderBrush = Tema.Borde, Child = _todo };
        _marco.MouseLeftButtonDown += (_, _) => ArrastrarOClic(null);
        // El círculo va por encima de la barra y sobresale de su alto.
        _marco.Margin = new Thickness(24, 4, 0, 0);
        var capa = new Grid();
        capa.Children.Add(_marco); capa.Children.Add(_orbe);
        Content = capa;
        ContextMenu = new ContextMenu();
        ContextMenuOpening += (_, _) => LlenarMenu();
        AplicarConfig();
        Loaded += (_, _) => { Colocar(); Encajar(); };
        SizeChanged += (_, _) => Encajar();
    }

    /// <summary>Mantiene el widget dentro del monitor en el que está (al ampliar o cambiar de tamaño).</summary>
    void Encajar()
    {
        if (!IsLoaded) return;
        var a = System.Windows.Forms.Screen.FromHandle(new WindowInteropHelper(this).Handle).WorkingArea;
        var dpi = VisualTreeHelper.GetDpi(this);
        double l = a.Left / dpi.DpiScaleX, t = a.Top / dpi.DpiScaleY, r = a.Right / dpi.DpiScaleX, b = a.Bottom / dpi.DpiScaleY;
        if (Left + ActualWidth > r) Left = Math.Max(l, r - ActualWidth - 8);
        if (Top + ActualHeight > b) Top = Math.Max(t, b - ActualHeight - 8);
        if (Left < l) Left = l;
        if (Top < t) Top = t;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var h = new WindowInteropHelper(this).Handle;
        SetWindowLongPtrW(h, -20, GetWindowLongPtrW(h, -20) | 0x80); // fuera de Alt+Tab
        HwndSource.FromHwnd(h)!.AddHook(Gancho);
        if (_c.Config.Anclado) AlFondo();
    }

    /// <summary>Anclado al escritorio: Windows nunca lo sube por encima de otra ventana.</summary>
    nint Gancho(nint h, int msg, nint w, nint l, ref bool hecho)
    {
        if (msg == 0x46 && _c.Config.Anclado) // WM_WINDOWPOSCHANGING
        {
            Marshal.WriteIntPtr(l, 8, 1);                                   // hwndInsertAfter = HWND_BOTTOM
            Marshal.WriteInt32(l, 32, Marshal.ReadInt32(l, 32) & ~0x4);     // quitar SWP_NOZORDER
        }
        return 0;
    }

    void AlFondo()
    {
        var h = new WindowInteropHelper(this).Handle;
        if (h != 0) SetWindowPos(h, 1, 0, 0, 0, 0, 0x13); // sin mover, sin redimensionar, sin activar
    }

    [DllImport("user32.dll")] static extern nint GetWindowLongPtrW(nint h, int i);
    [DllImport("user32.dll")] static extern nint SetWindowLongPtrW(nint h, int i, nint v);
    [DllImport("user32.dll")] static extern bool SetWindowPos(nint h, nint tras, int x, int y, int cx, int cy, uint f);

    void Colocar()
    {
        var cfg = _c.Config;
        double vx = SystemParameters.VirtualScreenLeft, vy = SystemParameters.VirtualScreenTop,
            vw = SystemParameters.VirtualScreenWidth, vh = SystemParameters.VirtualScreenHeight;
        if (cfg.X is double x && cfg.Y is double y && x >= vx && y >= vy && x + 60 <= vx + vw && y + 60 <= vy + vh) { Left = x; Top = y; }
        else
        {
            var a = SystemParameters.WorkArea;
            Left = a.Right - ActualWidth - 18; Top = a.Top + 18;
        }
    }

    /// <summary>Si el ratón no se movió, es un clic; si se movió, se arrastró el widget.</summary>
    void ArrastrarOClic(Action? clic)
    {
        double x = Left, y = Top;
        if (!_c.Config.Bloqueado) { try { DragMove(); } catch { } }
        if (Math.Abs(Left - x) < 3 && Math.Abs(Top - y) < 3) clic?.Invoke();
        else { Encajar(); _c.Config.X = Left; _c.Config.Y = Top; _c.Config.Guardar(); }
    }

    /// <summary>Abre el diagnóstico dentro del widget (o lo cierra si ya estaba abierto).</summary>
    public void Diagnostico()
    {
        _verDiag = !(_verDiag && _c.Config.Ampliado);
        _c.Config.Ampliado = true;
        _diagFirma = "";
        _c.AplicarConfig();
    }

    public void Ampliar(bool si)
    {
        if (!si) _verDiag = false;
        _c.Config.Ampliado = si;
        _c.AplicarConfig();
    }

    public void Pestana(string clave)
    {
        if (!_tab.ContainsKey(clave) && clave != "tv") return;
        _c.Config.Pestana = clave; _c.Config.Ampliado = true; _verDiag = false;
        _c.AplicarConfig();
    }

    public void AplicarConfig()
    {
        var cfg = _c.Config;
        Topmost = cfg.SiempreVisible && !cfg.Anclado;
        if (cfg.Anclado) AlFondo();
        var f = Tema.ColorFondo;
        var fondo = new SolidColorBrush(Color.FromArgb((byte)(cfg.Opacidad * 255), f.R, f.G, f.B));
        fondo.Freeze();
        _marco.Background = fondo;
        _marco.CornerRadius = new CornerRadius(cfg.Ampliado ? 16 : 19);
        _detalle.Visibility = cfg.Ampliado ? Visibility.Visible : Visibility.Collapsed;
        _giro.Angle = cfg.Ampliado ? 180 : 0;
        Visibilidad();
        if (_c.Motor.Ultima is { } s) Actualizar(s);
    }

    void Visibilidad()
    {
        var cfg = _c.Config;
        bool Ver(string k) => _hay[k] && !cfg.Ocultos.Contains(k);
        bool primero = true;
        foreach (var (clave, _, _) in Mods)
        {
            var (sep, caja) = _cajas[clave];
            bool ver = Ver(clave);
            caja.Visibility = ver ? Visibility.Visible : Visibility.Collapsed;
            sep.Visibility = ver && !primero ? Visibility.Visible : Visibility.Collapsed;
            if (ver) primero = false;
        }
        // Ancho fijo del widget: margen del círculo + valores visibles + separadores + botón. Nada lo puede ensanchar.
        double ancho = (_orbeVisible ? 26 : 8) + 25 + 5;
        _orbe.Visibility = _orbeVisible ? Visibility.Visible : Visibility.Collapsed;
        _marco.Margin = new Thickness(_orbeVisible ? 24 : 0, 4, 0, 0);
        _barra.Margin = new Thickness(_orbeVisible ? 26 : 8, 4, 5, 4);
        _franja.Margin = new Thickness(_orbeVisible ? 26 : 8, 0, 5, 6);
        int vis = 0;
        foreach (var (clave, _, w) in Mods) if (Ver(clave)) { ancho += w; vis++; }
        _todo.Width = ancho + 5 * Math.Max(0, vis - 1);
        foreach (var (clave, p) in _tab) p.Visibility = Ver(clave) ? Visibility.Visible : Visibility.Collapsed;
        if (cfg.Pestana == "tv" && !_orbeVisible) cfg.Pestana = "cpu";
        if (cfg.Pestana != "tv" && (!_tab.TryGetValue(cfg.Pestana, out var act) || act.Visibility != Visibility.Visible))
            cfg.Pestana = _tab.FirstOrDefault(t => t.Value.Visibility == Visibility.Visible).Key ?? "cpu";
        _tabs.Columns = Math.Max(1, _tab.Values.Count(p => p.Visibility == Visibility.Visible));
    }

    public void Actualizar(Instantanea s)
    {
        var cfg = _c.Config;
        _c.Motor.ConProcesosWidget = IsVisible && cfg.Ampliado && cfg.Pestana is "cpu" or "ram";
        if (!IsVisible) return;
        bool cambio = false;
        void Hay(string k, bool v) { if (_hay[k] != v) { _hay[k] = v; cambio = true; } }
        Hay("gpu", s.Gpu != null);
        Hay("disco", s.VolumenSistema != null);
        Hay("red", s.RedAdaptador != null);
        Hay("bat", s.Bateria != null);
        bool verOrbe = s.Torvix.Estado != EstadoTorvix.NoInstalado || !cfg.TorvixOculto;
        if (verOrbe != _orbeVisible) { _orbeVisible = verOrbe; cambio = true; }
        if (cambio) Visibilidad();

        _hallazgos = _c.Diagnosticar(s);
        Nivel N(string m) => Reglas.Peor(_hallazgos, m);
        _orbe.Fijar(s.Torvix.Estado);
        _orbe.ToolTip = s.Torvix.Estado switch
        {
            EstadoTorvix.Activo => "Torvix: protección en marcha" + (s.Torvix.Version != null ? $" (versión {s.Torvix.Version})" : "") + "\nClic: ver detalle",
            EstadoTorvix.Parado => "Torvix: la protección está parada\nClic: ver qué hacer",
            _ => "Torvix no está instalado\nClic: completar tu equipo con Torvix",
        };        string tab = cfg.Pestana;
        foreach (var (clave, seg) in _seg) seg.Activo(cfg.Ampliado && !_verDiag && clave == tab);

        _seg["cpu"].Poner(s.CpuUso is double cu ? $"{cu:0}%" : "–", s.CpuTemp is double ct ? $"{ct:0}°" : "", s.CpuUso, N("cpu"));
        _seg["ram"].Poner($"{s.RamPorc:0}%", "", s.RamPorc, N("ram"));
        if (s.Gpu is { } g) _seg["gpu"].Poner(g.Uso is double gu ? $"{gu:0}%" : "–", g.Temp is double gt ? $"{gt:0}°" : "", g.Uso, N("gpu"));
        if (s.VolumenSistema is { } vs) _seg["disco"].Poner($"{vs.PorcUsado:0}%", "", vs.PorcUsado, N("disco"));
        double maxRed = Math.Max(100 * 1024, Maximo(_c.Motor.SBajada.Copia()));
        _seg["red"].Poner("↓ " + (s.RedBajada is double rb ? Util.Velocidad(rb) : "–"), "", 100 * (s.RedBajada ?? 0) / maxRed, Nivel.Normal);
        if (s.Bateria is int bat) _seg["bat"].Poner($"{bat}%", s.Enchufado == true ? "⚡" : "", bat, N("bat"));

        Franja(cfg.Ampliado);
        if (!cfg.Ampliado) return;
        _tab["cpu"].Anillo.Fijar(s.CpuUso, N("cpu"), s.CpuUso is double a1 ? $"{a1:0}%" : "–");
        _tab["ram"].Anillo.Fijar(s.RamPorc, N("ram"), $"{s.RamPorc:0}%");
        _tab["gpu"].Anillo.Fijar(s.Gpu?.Uso, N("gpu"), s.Gpu?.Uso is double a2 ? $"{a2:0}%" : "–");
        _tab["disco"].Anillo.Fijar(s.VolumenSistema?.PorcUsado, N("disco"), s.VolumenSistema is { } a3 ? $"{a3.PorcUsado:0}%" : "–");
        _tab["red"].Anillo.Fijar(100 * (s.RedBajada ?? 0) / maxRed, Nivel.Normal, "⇅");
        foreach (var (clave, p) in _tab) p.Activa(!_verDiag && clave == tab, N(clave));
        bool verTv = !_verDiag && tab == "tv";
        _contenido.Visibility = _verDiag || verTv ? Visibility.Collapsed : Visibility.Visible;
        _diagBorde.Visibility = _verDiag ? Visibility.Visible : Visibility.Collapsed;
        _tvBorde.Visibility = verTv ? Visibility.Visible : Visibility.Collapsed;
        if (_verDiag) PintarDiag(s);
        else if (verTv) PintarTv(s);
        else Detalle(s, tab, N(tab));

        var peor = Reglas.Peor(_hallazgos);
        _piePunto.Background = Tema.De(peor);
        _pieTexto.Text = _hallazgos.Count == 0 ? "Todo en orden"
            : $"{_hallazgos.Count} {(_hallazgos.Count == 1 ? "aviso" : "avisos")} · {_hallazgos[0].Corto}";
    }

    /// <summary>Pestaña de Torvix: su estado si está instalado y, si no, la invitación a instalarlo.</summary>
    void PintarTv(Instantanea s)
    {
        var tv = s.Torvix;
        string firma = $"{tv.Estado}|{tv.Version}|{tv.Firmas:yyyyMMddHHmm}";
        if (firma == _tvFirma) return;
        _tvFirma = firma;
        _tvCont.Children.Clear();
        TextBlock T(string texto, double tam, Brush color, bool negrita = false, double arriba = 0, HorizontalAlignment ha = HorizontalAlignment.Left) => new()
        {
            Text = texto, FontSize = tam, Foreground = color, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, arriba, 0, 0),
            FontWeight = negrita ? FontWeights.SemiBold : FontWeights.Normal, HorizontalAlignment = ha,
            TextAlignment = ha == HorizontalAlignment.Center ? TextAlignment.Center : TextAlignment.Left,
        };
        Border Boton(string texto, bool principal, Action clic)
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

        if (tv.Estado == EstadoTorvix.NoInstalado)
        {
            _tvCont.Children.Add(new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M12,1.5 L21.5,5 L21.5,12.2 C21.5,17.5 17.6,21.5 12,24.5 C6.4,21.5 2.5,17.5 2.5,12.2 L2.5,5 Z"), Stroke = Tema.Suave,
                StrokeThickness = 1.5, StrokeLineJoin = PenLineJoin.Round, Stretch = Stretch.Uniform, Width = 38, Height = 42, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 0),
            });
            _tvCont.Children.Add(T("Completa tu equipo con Torvix", 15, Tema.Texto, true, 8, HorizontalAlignment.Center));
            _tvCont.Children.Add(T("Un antivirus independiente que se suma a la protección de Windows.", 12, Tema.Suave, false, 4, HorizontalAlignment.Center));
            var lista = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 10, 0, 12) };
            foreach (var l in new[] { "Vigila archivos, web y memorias USB en tiempo real", "Se actualiza solo y casi no se nota", "Explica en lenguaje llano lo que encuentra" })
            {
                var fila = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };
                fila.Children.Add(new TextBlock { Text = "✓  ", FontSize = 12, Foreground = Tema.Cian, FontWeight = FontWeights.Bold });
                fila.Children.Add(new TextBlock { Text = l, FontSize = 12, Foreground = Tema.Texto });
                lista.Children.Add(fila);
            }
            _tvCont.Children.Add(lista);
            var cta = Boton("Descargar Torvix", true, TorvixLocal.AbrirWeb);
            cta.HorizontalAlignment = HorizontalAlignment.Center;
            _tvCont.Children.Add(cta);
            var ocultar = new TextBlock { Text = "Ocultar este hueco", FontSize = 11, Foreground = Tema.Suave, TextDecorations = TextDecorations.Underline, Cursor = Cursors.Hand, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 10, 0, 2) };
            ocultar.MouseLeftButtonDown += (_, e) =>
            {
                e.Handled = true;
                _c.Config.TorvixOculto = true; _c.Config.Pestana = "cpu";
                _c.AplicarConfig();
            };
            _tvCont.Children.Add(ocultar);
            _tvCont.Children.Add(T("Se puede volver a mostrar desde Ajustes.", 10, Tema.Suave, false, 2, HorizontalAlignment.Center));
            return;
        }

        bool activo = tv.Estado == EstadoTorvix.Activo;
        _tvCont.Children.Add(T("TORVIX", 10, Tema.Suave, true));
        if (!activo)
        {
            var av = new Border { CornerRadius = new CornerRadius(9), Padding = new Thickness(10, 7, 10, 7), Margin = new Thickness(0, 6, 0, 0), BorderThickness = new Thickness(1), Background = Tema.Alfa(Tema.Coral, 34), BorderBrush = Tema.Alfa(Tema.Coral, 100) };
            var sp = new StackPanel();
            sp.Children.Add(T("▲ La protección de Torvix está parada", 12, Tema.Coral, true));
            sp.Children.Add(T("No se vigilan archivos, web ni memorias USB. Ábrelo y reactívala.", 11.5, Tema.Texto, false, 3));
            av.Child = sp;
            _tvCont.Children.Add(av);
        }
        var hechos = new UniformGrid { Columns = 4, Margin = new Thickness(0, 10, 0, 0) };
        string Fecha(DateTime? d) => d is DateTime x ? (x.Date == DateTime.Today ? "hoy " + x.ToString("HH:mm") : x.Date == DateTime.Today.AddDays(-1) ? "ayer " + x.ToString("HH:mm") : x.ToString("d MMM", new System.Globalization.CultureInfo("es-ES"))) : "—";
        foreach (var (n, v, ok) in new (string, string, bool)[] { ("Protección", activo ? "Activa" : "Parada", activo), ("Versión", tv.Version ?? "—", true), ("Servicio", activo ? "En marcha" : "Detenido", activo), ("Firmas", Fecha(tv.Firmas), true) })
        {
            var sp = new StackPanel { Margin = new Thickness(0, 0, 8, 0) };
            sp.Children.Add(new TextBlock { Text = n, FontSize = 10, Foreground = Tema.Suave });
            sp.Children.Add(new TextBlock { Text = v, FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = ok ? Tema.Texto : Tema.Coral, TextTrimming = TextTrimming.CharacterEllipsis });
            hechos.Children.Add(sp);
        }
        _tvCont.Children.Add(hechos);
        var botones = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0) };
        var abrir = Boton("Abrir Torvix", false, () => TorvixLocal.Abrir(_c.Motor.Ultima?.Torvix ?? tv));
        botones.Children.Add(abrir);
        _tvCont.Children.Add(botones);
        _tvCont.Children.Add(T("El widget solo lee el estado de Torvix en este equipo.", 10, Tema.Suave, false, 10));
    }

    void Franja(bool ampliado)
    {
        var x = _hallazgos.FirstOrDefault();
        var s = _c.Motor.Ultima;
        _franjaSensores = x == null && s is { NivelSensores: < 3 };
        bool ver = (x != null || _franjaSensores) && !ampliado;
        _franja.Visibility = ver ? Visibility.Visible : Visibility.Collapsed;
        if (!ver) return;
        if (_franjaSensores)
        {
            var am = Tema.Ambar;
            _franja.Background = Tema.Alfa(am, 26); _franja.BorderBrush = Tema.Alfa(am, 80);
            _frTitulo.Foreground = am; _frIr.Foreground = am;
            bool admin = s!.NivelSensores == 1;
            _frTitulo.Text = admin ? "Sin administrador" : "Falta el controlador de sensores";
            _frDatos.Text = admin ? "no se leen las temperaturas" : "sin temperatura de CPU";
            _frIr.Text = admin ? "Activar ›" : "";
            return;
        }
        _frIr.Text = "Qué hacer ›";
        var col = Tema.De(x!.Nivel);
        _franja.Background = Tema.Alfa(col, 34); _franja.BorderBrush = Tema.Alfa(col, 100);
        _frTitulo.Text = "▲ " + x.Corto; _frTitulo.Foreground = col; _frIr.Foreground = col;
        _frDatos.Text = string.Join(" · ", x.Datos.Take(2)) + (_hallazgos.Count > 1 ? $"  (+{_hallazgos.Count - 1})" : "");
    }

    static double Maximo(double[] d) { double m = 0; foreach (var v in d) if (!double.IsNaN(v) && v > m) m = v; return m; }

    static string Limpio(string cpu) =>
        System.Text.RegularExpressions.Regex.Replace(cpu.Replace("(R)", "").Replace("(TM)", "").Replace(" CPU", ""), @"\s+", " ").Trim();

    /// <summary>Diagnóstico completo dentro del widget: qué pasa, datos, qué hacer y avisos recientes.</summary>
    void PintarDiag(Instantanea s)
    {
        var al = _c.Vigilante.Recientes();
        string firma = string.Join("|", _hallazgos.Select(h => h.Titulo + h.Nivel + string.Join(",", h.Datos))) + "#" + al.Count + "#" + s.NivelSensores;
        if (firma == _diagFirma) return;
        _diagFirma = firma;
        _diag.Children.Clear();
        TextBlock T(string texto, double tam, Brush color, bool negrita = false, double arriba = 0) => new()
        {
            Text = texto, FontSize = tam, Foreground = color, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, arriba, 0, 0),
            FontWeight = negrita ? FontWeights.SemiBold : FontWeights.Normal,
        };

        var cab = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
        var volver = new TextBlock { Text = "‹ Volver", FontSize = 11, Foreground = Tema.Cian, Cursor = Cursors.Hand };
        volver.MouseLeftButtonDown += (_, e) => { e.Handled = true; _verDiag = false; _c.AplicarConfig(); };
        DockPanel.SetDock(volver, Dock.Right);
        cab.Children.Add(volver);
        cab.Children.Add(T("DIAGNÓSTICO", 10, Tema.Suave, true));
        _diag.Children.Add(cab);

        if (_hallazgos.Count == 0)
        {
            _diag.Children.Add(T("✓  Todo en orden", 13, Tema.Cian, true));
            _diag.Children.Add(T("No se ha detectado ningún problema con los datos disponibles.", 11.5, Tema.Suave, false, 2));
        }
        for (int i = 0; i < _hallazgos.Count; i++)
        {
            var h = _hallazgos[i];
            var col = Tema.De(h.Nivel);
            if (i > 0) _diag.Children.Add(new Border { Height = 1, Background = Tema.Borde, Margin = new Thickness(0, 10, 0, 8) });
            _diag.Children.Add(T((h.Nivel == Nivel.Critico ? "▲ Crítico · " : "▲ Aviso · ") + h.Titulo, 12.5, col, true));
            _diag.Children.Add(T(h.Que, 11.5, Tema.Texto, false, 4));
            _diag.Children.Add(T(string.Join("  ·  ", h.Datos), 11, Tema.Suave, false, 5));
            _diag.Children.Add(T("QUÉ HACER", 10, Tema.Suave, true, 8));
            for (int k = 0; k < h.Hacer.Count; k++) _diag.Children.Add(T($"{k + 1}.  {h.Hacer[k]}", 11.5, Tema.Texto, false, 2));
        }
        if (s.NivelSensores < 3)
            _diag.Children.Add(T(s.NivelSensores == 1
                ? "Sin administrador no se leen las temperaturas de la CPU ni de algunos discos: el diagnóstico es parcial."
                : "Falta el controlador de sensores: no se vigila la temperatura de la CPU.", 11, Tema.Suave, false, 10));

        _diag.Children.Add(T("AVISOS RECIENTES", 10, Tema.Suave, true, 12));
        if (al.Count == 0) _diag.Children.Add(T("Ninguno.", 11.5, Tema.Suave, false, 3));
        foreach (var a in al.Take(5))
        {
            var fila = new DockPanel { Margin = new Thickness(0, 3, 0, 0) };
            var hora = T(a.Hora.ToString("HH:mm"), 11, Tema.Suave);
            DockPanel.SetDock(hora, Dock.Right);
            fila.Children.Add(hora);
            var tx = T(a.Titulo + " — " + a.Detalle, 11.5, Tema.De(a.Nivel));
            tx.TextWrapping = TextWrapping.NoWrap; tx.TextTrimming = TextTrimming.CharacterEllipsis; tx.ToolTip = a.Titulo + " — " + a.Detalle;
            fila.Children.Add(tx);
            _diag.Children.Add(fila);
        }
    }

    static string Leyenda(TextBlock t, string a, Brush ca, string b, Brush cb)
    {
        t.Inlines.Clear();
        t.Inlines.Add(new System.Windows.Documents.Run("━ ") { Foreground = ca });
        t.Inlines.Add(new System.Windows.Documents.Run(a + "     "));
        t.Inlines.Add(new System.Windows.Documents.Run("━ ") { Foreground = cb });
        t.Inlines.Add(new System.Windows.Documents.Run(b));
        return a;
    }

    void Detalle(Instantanea s, string tab, Nivel n)
    {
        var m = _c.Motor;
        var cfg = _c.Config;
        const double GiB = 1073741824;
        (string, string?)[] hechos;
        var filas = new List<(string Nombre, double Porc, string Valor, Proceso? P)>();
        _graf.Serie2 = null; _graf.Fijo100 = true; _graf.Trazo = Tema.De(n); _graf.Trazo2 = Tema.Ambar;
        bool leyenda = false, hilos = false, discos = false, semana = false;
        string? equipo = null, ayuda = null;
        void Procesos(IReadOnlyList<Proceso> l, Func<Proceso, double> v, Func<Proceso, string> texto, string vacio)
        {
            double max = Math.Max(0.001, l.Count > 0 ? l.Max(v) : 1);
            foreach (var p in l.Take(5)) filas.Add((p.Nombre, 100 * v(p) / max, texto(p), p));
            if (filas.Count == 0) filas.Add((vacio, 0, "", null));
        }
        switch (tab)
        {
            case "ram":
                hechos = [("En uso", Util.Tam(s.RamUsada)), ("Disponible", Util.Tam(s.RamTotal - s.RamUsada)),
                    ("En caché", s.RamCache is double ca ? Util.Tam(ca) : null), ("Comprometida", s.RamComprometida is double co ? Util.Tam(co) : null)];
                _graf.Serie = m.SRam; _subtitulo.Text = "PROGRAMAS CON MÁS MEMORIA";
                equipo = m.Equipo.RamModulos.Length > 0 ? $"{Util.Tam(s.RamTotal)} · {m.Equipo.RamModulos}" : null;
                Procesos(s.TopRam, p => p.Ram, p => Util.Tam(p.Ram), "Calculando…");
                break;
            case "gpu":
                var g = s.Gpu;
                hechos = [("Temperatura", g?.Temp is double t ? $"{t:0} °C" : null),
                    ("VRAM", g is { VramUsada: double vu, VramTotal: double vt } ? $"{vu / GiB:0.0} / {vt / GiB:0.0} GB" : null),
                    ("Consumo", g?.Vatios is double w ? $"{w:0} W" : null), ("FPS", s.Fps is { } f ? $"{f.Fps:0} · {f.App}" : null)];
                _graf.Serie = m.SGpu; _graf.Serie2 = m.STempGpu; _graf.Trazo = Tema.Cian;
                _graf.Trazo2 = Tema.De(Util.NivelDe(g?.Temp, 80, 90));
                Leyenda(_leyenda, "uso", Tema.Cian, "temperatura (°C)", _graf.Trazo2); leyenda = true;
                _subtitulo.Text = "PROGRAMAS QUE MÁS USAN LA GRÁFICA";
                equipo = g?.Nombre;
                if (g != null)
                    ayuda = string.Join("\n", new[]
                    {
                        g.RelojNucleo is double rn ? $"Frecuencia: núcleo {rn:0} MHz" + (g.RelojMemoria is double rm ? $" · memoria {rm:0} MHz" : "") : null,
                        g.VentiladorRpm is double vr ? (vr < 1 ? "Ventilador: parado" : $"Ventilador: {vr:0} rpm") : null,
                        g.Compartida is double cm ? $"Memoria compartida: {Util.Tam(cm)}" : null,
                        s.Fps is { } fp ? $"FPS: {fp.Fps:0} en {fp.App}" : null,
                    }.Where(x => x != null));
                Procesos(s.TopGpu, p => p.Cpu, p => $"{p.Cpu:0} %", "Ningún programa la usa ahora");
                break;
            case "disco":
                var d = s.DiscoSistema;
                hechos = [($"Libre en {s.VolumenSistema?.Letra}", s.VolumenSistema is { } v ? Util.Tam(v.Libre) : null), ("Temperatura", d?.Temp is double td ? $"{td:0} °C" : null),
                    ("Lectura", d?.Lectura is double le ? Util.Velocidad(le) : null), ("Escritura", d?.Escritura is double es ? Util.Velocidad(es) : null)];
                _graf.Serie = m.SLectura; _graf.Serie2 = m.SEscritura; _graf.Fijo100 = false; _graf.MinEscala = 2 * 1048576; _graf.Trazo = Tema.Cian;
                Leyenda(_leyenda, "lectura", Tema.Cian, "escritura", Tema.Ambar); leyenda = true;
                _subtitulo.Text = "DISCOS"; discos = true;
                _discos.Fijar(s, cfg);
                break;
            case "red":
                hechos = [("Descarga", s.RedBajada is double b ? Util.Velocidad(b) : null), ("Subida", s.RedSubida is double su ? Util.Velocidad(su) : null),
                    ("Enlace", s.RedEnlaceMbps is long e ? (e >= 1000 ? $"{e / 1000.0:0.#} Gb/s" : $"{e} Mb/s") : null), ("IP local", Programa.Limpia ? "192.168.0.10" : s.RedIp)];
                _graf.Serie = m.SBajada; _graf.Serie2 = m.SSubida; _graf.Fijo100 = false; _graf.MinEscala = 100 * 1024; _graf.Trazo = Tema.Cian;
                Leyenda(_leyenda, "descarga", Tema.Cian, "subida", Tema.Ambar); leyenda = true;
                _subtitulo.Text = "ESTA SESIÓN";
                equipo = s.RedAdaptador;
                double ms = Math.Max(1, Math.Max(s.RedSesionBajada, s.RedSesionSubida));
                filas.Add(("Recibido", 100 * s.RedSesionBajada / ms, Util.Tam(s.RedSesionBajada), null));
                filas.Add(("Enviado", 100 * s.RedSesionSubida / ms, Util.Tam(s.RedSesionSubida), null));
                semana = _c.Historial != null;
                if (semana && (DateTime.Now - _semanaLeida).TotalSeconds >= 15)
                {
                    _semanaLeida = DateTime.Now;
                    try { _semana.Fijar(_c.Historial!.RedPorDia(7), _c.Historial.Ritmo(60)); } catch (Exception ex) { Programa.Registrar(ex); }
                }
                break;
            default:
                var ven = s.Ventiladores.FirstOrDefault(x => x.Rpm > 0);
                hechos = [("Temperatura", s.CpuTemp is double tc ? $"{tc:0} °C" : null), ("Consumo", s.CpuVatios is double wc ? $"{wc:0} W" : null),
                    ("Frecuencia", s.CpuGhz is double gh ? $"{gh:0.0} GHz" : null), ("Ventilador", ven != null ? $"{ven.Rpm:0} rpm" : null)];
                // Uso y temperatura juntos: deja ver si el calor viene de la carga o de la refrigeración.
                _graf.Serie = m.SCpu; _graf.Serie2 = m.STempCpu; _graf.Trazo = Tema.Cian;
                _graf.Trazo2 = Tema.De(Util.NivelDe(s.CpuTemp, cfg.TempAdv, cfg.TempCrit));
                Leyenda(_leyenda, "uso", Tema.Cian, "temperatura (°C)", _graf.Trazo2); leyenda = true;
                hilos = s.CpuHilos.Count > 0;
                _hilos.Fijar(s.CpuHilos);
                _subtitulo.Text = "PROGRAMAS CON MÁS CPU";
                equipo = $"{Limpio(m.Equipo.Cpu)} · {m.Equipo.Hilos} hilos";
                if (s.Ventiladores.Count > 0) ayuda = "Ventiladores:\n" + string.Join("\n", s.Ventiladores.Select(x => x.Rpm < 1 ? $"{x.Nombre}: parado" : $"{x.Nombre}: {x.Rpm:0} rpm"));
                Procesos(s.TopCpu, p => p.Cpu, p => $"{p.Cpu:0.0} %", "Calculando…");
                break;
        }
        for (int i = 0; i < 4; i++)
        {
            _hNombre[i].Text = hechos[i].Item1;
            _hValor[i].Text = hechos[i].Item2 ?? "—";
            _hValor[i].Foreground = hechos[i].Item2 == null ? Tema.Suave : Tema.Texto;
        }
        _hechos.ToolTip = string.IsNullOrEmpty(ayuda) ? null : ayuda;
        _equipo.Text = equipo ?? "";
        _equipo.ToolTip = equipo;
        _equipo.Visibility = equipo != null ? Visibility.Visible : Visibility.Collapsed;
        _graf.Refrescar();
        _leyenda.Visibility = leyenda ? Visibility.Visible : Visibility.Collapsed;
        _hilosCaja.Visibility = hilos ? Visibility.Visible : Visibility.Collapsed;
        _discos.Visibility = discos ? Visibility.Visible : Visibility.Collapsed;
        _semanaCaja.Visibility = semana ? Visibility.Visible : Visibility.Collapsed;
        for (int i = 0; i < _filas.Length; i++)
        {
            _filas[i].Visibility = i < filas.Count ? Visibility.Visible : Visibility.Collapsed;
            if (i < filas.Count) _filas[i].Poner(filas[i].Nombre, filas[i].Porc, filas[i].Valor, filas[i].P);
        }
        var x1 = _hallazgos.FirstOrDefault(h => h.Modulo == tab || (tab == "disco" && h.Modulo == "disco2"));
        _aviso.Visibility = x1 != null ? Visibility.Visible : Visibility.Collapsed;
        if (x1 == null) return;
        var col = Tema.De(x1.Nivel);
        _aviso.Background = Tema.Alfa(col, 34); _aviso.BorderBrush = Tema.Alfa(col, 100);
        _avTitulo.Text = "▲ " + x1.Corto; _avTitulo.Foreground = col; _avIr.Foreground = col;
        _avDatos.Text = string.Join(" · ", x1.Datos.Take(2));
    }

    void LlenarMenu()
    {
        var cfg = _c.Config;
        var menu = ContextMenu!;
        menu.Items.Clear();
        MenuItem Item(string texto, Action accion, bool? marcado = null)
        {
            var i = new MenuItem { Header = texto, IsCheckable = marcado != null, IsChecked = marcado == true };
            i.Click += (_, _) => accion();
            return i;
        }
        menu.Items.Add(Item(cfg.Ampliado ? "Reducir" : "Ampliar", () => Ampliar(!cfg.Ampliado)));
        menu.Items.Add(Item("Diagnóstico", Diagnostico));
        menu.Items.Add(Item("Torvix", () => Pestana("tv")));
        menu.Items.Add(Item("Historial…", () => _c.AbrirPanel("Historial")));
        menu.Items.Add(new Separator());
        menu.Items.Add(Item("Siempre visible", () => { cfg.SiempreVisible = !cfg.SiempreVisible; if (cfg.SiempreVisible) cfg.Anclado = false; _c.AplicarConfig(); }, cfg.SiempreVisible));
        menu.Items.Add(Item("Anclar al escritorio", () => { cfg.Anclado = !cfg.Anclado; if (cfg.Anclado) cfg.SiempreVisible = false; _c.AplicarConfig(); }, cfg.Anclado));
        menu.Items.Add(Item("Bloquear posición", () => { cfg.Bloqueado = !cfg.Bloqueado; _c.AplicarConfig(); }, cfg.Bloqueado));
        var op = new MenuItem { Header = "Opacidad" };
        foreach (int p in new[] { 100, 90, 75, 60, 45 })
            op.Items.Add(Item(p + " %", () => { cfg.Opacidad = p / 100.0; _c.AplicarConfig(); }, Math.Abs(cfg.Opacidad * 100 - p) < 3));
        menu.Items.Add(op);
        menu.Items.Add(new Separator());
        menu.Items.Add(Item("Ajustes…", () => _c.AbrirPanel("Ajustes")));
        menu.Items.Add(Item("Ocultar widget", Hide));
        menu.Items.Add(new MenuItem { Header = $"Monitor PC {typeof(Widget).Assembly.GetName().Version?.ToString(3)} · Luis López Sánchez", IsEnabled = false, FontSize = 11 });
        menu.Items.Add(Item("Salir", _c.Salir));
    }
}
