using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace MonitorPC;

/// <summary>Un bloque del widget: anillo + título + dato + minigráfico.</summary>
sealed class Modulo : Border
{
    public readonly Anillo Anillo = new() { Width = 44, Height = 44, VerticalAlignment = VerticalAlignment.Center };
    public readonly TextBlock Titulo, Dato, Pie;
    public readonly MiniGrafico Mini = new() { Height = 18, Margin = new Thickness(0, 4, 0, 0) };
    public readonly Barra Barra = new() { Margin = new Thickness(0, 6, 0, 0), Visibility = Visibility.Collapsed };
    readonly string _nombre;

    public Modulo(string nombre, Serie? serie)
    {
        _nombre = nombre;
        CornerRadius = new CornerRadius(11); Padding = new Thickness(8, 7, 10, 7); Margin = new Thickness(2);
        Background = Brushes.Transparent; Width = 214; Cursor = Cursors.Hand;
        Titulo = new TextBlock { Text = nombre, FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = Tema.Suave };
        Dato = new TextBlock { FontSize = 12.5, Foreground = Tema.Texto, HorizontalAlignment = HorizontalAlignment.Right };
        Pie = new TextBlock { FontSize = 11, Foreground = Tema.Suave, Margin = new Thickness(0, 3, 0, 0), Visibility = Visibility.Collapsed };
        var cab = new DockPanel();
        DockPanel.SetDock(Dato, Dock.Right);
        cab.Children.Add(Dato); cab.Children.Add(Titulo);
        var der = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
        der.Children.Add(cab);
        if (serie != null) { Mini.Serie = serie; der.Children.Add(Mini); }
        der.Children.Add(Barra); der.Children.Add(Pie);
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition());
        Grid.SetColumn(der, 1);
        g.Children.Add(Anillo); g.Children.Add(der);
        Child = g;
        MouseEnter += (_, _) => Background = Tema.Resalte;
        MouseLeave += (_, _) => Background = Brushes.Transparent;
    }

    /// <summary>El estado no depende solo del color: también se marca en el título.</summary>
    public void Estado(Nivel n)
    {
        Titulo.Text = n switch { Nivel.Critico => _nombre + "  ▲ crítico", Nivel.Advertencia => _nombre + "  ▲", _ => _nombre };
        Titulo.Foreground = n == Nivel.Normal ? Tema.Suave : Tema.De(n);
    }
}

sealed class Widget : Window
{
    readonly Contexto _c;
    readonly StackPanel _pila = new();
    readonly Border _marco;
    readonly Modulo _cpu, _ram, _gpu, _disco, _red, _bat;
    readonly Dictionary<string, Modulo> _mods;
    readonly Dictionary<string, bool> _hay = new() { ["cpu"] = true, ["ram"] = true, ["gpu"] = false, ["disco"] = true, ["red"] = true, ["bat"] = false };

    public Widget(Contexto c)
    {
        _c = c;
        Title = "Monitor PC"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ShowInTaskbar = false; ResizeMode = ResizeMode.NoResize; SizeToContent = SizeToContent.WidthAndHeight;
        FontFamily = Tema.Fuente; UseLayoutRounding = true; ShowActivated = false;

        var m = c.Motor;
        _cpu = new Modulo("CPU", m.SCpu);
        _ram = new Modulo("RAM", m.SRam);
        _gpu = new Modulo("GPU", m.SGpu);
        _disco = new Modulo("DISCO", m.SLectura);
        _disco.Mini.Serie2 = m.SEscritura; _disco.Mini.Fijo100 = false; _disco.Mini.MinEscala = 2 * 1048576;
        _red = new Modulo("RED", m.SBajada);
        _red.Mini.Serie2 = m.SSubida; _red.Mini.Fijo100 = false; _red.Mini.MinEscala = 100 * 1024;
        _red.Anillo.SinPista = true; _red.Pie.Visibility = Visibility.Visible;
        _bat = new Modulo("BATERÍA", null);
        _mods = new() { ["cpu"] = _cpu, ["ram"] = _ram, ["gpu"] = _gpu, ["disco"] = _disco, ["red"] = _red, ["bat"] = _bat };
        foreach (var (clave, mod) in _mods)
        {
            _pila.Children.Add(mod);
            mod.MouseLeftButtonDown += (_, _) => ArrastrarOClic(clave);
        }

        _marco = new Border { CornerRadius = new CornerRadius(17), Padding = new Thickness(5), BorderThickness = new Thickness(1), BorderBrush = Tema.Borde, Child = _pila };
        Content = _marco;
        ContextMenu = new ContextMenu();
        ContextMenuOpening += (_, _) => LlenarMenu();
        AplicarConfig();
        Loaded += (_, _) => { Colocar(); Encajar(); };
        SizeChanged += (_, _) => Encajar();
    }

    /// <summary>Mantiene el widget dentro del monitor en el que está (al cambiar de disposición o de tamaño).</summary>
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

    void ArrastrarOClic(string clave)
    {
        double x = Left, y = Top;
        if (!_c.Config.Bloqueado) { try { DragMove(); } catch { } }
        if (Math.Abs(Left - x) < 3 && Math.Abs(Top - y) < 3) _c.AbrirPanel(clave);
        else { Encajar(); _c.Config.X = Left; _c.Config.Y = Top; _c.Config.Guardar(); }
    }

    public void AplicarConfig()
    {
        var cfg = _c.Config;
        Topmost = cfg.SiempreVisible && !cfg.Anclado;
        if (cfg.Anclado) AlFondo();
        _pila.Orientation = cfg.Horizontal ? Orientation.Horizontal : Orientation.Vertical;
        var f = Tema.ColorFondo;
        var fondo = new SolidColorBrush(Color.FromArgb((byte)(cfg.Opacidad * 255), f.R, f.G, f.B));
        fondo.Freeze();
        _marco.Background = fondo;
        Visibilidad();
    }

    void Visibilidad()
    {
        foreach (var (clave, mod) in _mods)
            mod.Visibility = _hay[clave] && !_c.Config.Ocultos.Contains(clave) ? Visibility.Visible : Visibility.Collapsed;
    }

    public void Actualizar(Instantanea s)
    {
        if (!IsVisible) return;
        var cfg = _c.Config;
        bool cambio = false;
        void Hay(string k, bool v) { if (_hay[k] != v) { _hay[k] = v; cambio = true; } }
        Hay("gpu", s.Gpu != null);
        Hay("disco", s.VolumenSistema != null);
        Hay("red", s.RedAdaptador != null);
        Hay("bat", s.Bateria != null);
        if (cambio) Visibilidad();

        // CPU: uso en el anillo; al lado la temperatura si existe y, si no, la frecuencia.
        var nCpu = Util.Max(Util.NivelDe(s.CpuUso, cfg.CargaAdv, cfg.CargaCrit), Util.NivelDe(s.CpuTemp, cfg.TempAdv, cfg.TempCrit));
        _cpu.Anillo.Fijar(s.CpuUso, nCpu);
        _cpu.Dato.Text = s.CpuTemp is double tc ? $"{tc:0} °C" : s.CpuGhz is double ghz ? $"{ghz:0.0} GHz" : "";
        _cpu.Estado(nCpu); _cpu.Mini.Trazo = Tema.De(nCpu); _cpu.Mini.Refrescar();

        var nRam = Util.NivelDe(s.RamPorc, 80, 92);
        _ram.Anillo.Fijar(s.RamTotal > 0 ? s.RamPorc : null, nRam);
        _ram.Dato.Text = $"{s.RamUsada / 1073741824:0.0} / {s.RamTotal / 1073741824:0.0} GB";
        _ram.Estado(nRam); _ram.Mini.Trazo = Tema.De(nRam); _ram.Mini.Refrescar();

        if (s.Gpu is { } g)
        {
            var nGpu = Util.Max(Util.NivelDe(g.Uso, cfg.CargaAdv + 15, 101), Util.NivelDe(g.Temp, cfg.TempAdv, cfg.TempCrit));
            _gpu.Anillo.Fijar(g.Uso, nGpu);
            string fps = s.Fps is { PantallaCompleta: true } f ? $"{f.Fps:0} FPS" : "";
            _gpu.Dato.Text = (fps.Length > 0 && g.Temp != null ? fps + " · " : fps) + (g.Temp is double tg ? $"{tg:0} °C" : "");
            _gpu.Estado(nGpu); _gpu.Mini.Trazo = Tema.De(nGpu); _gpu.Mini.Refrescar();
            bool vram = g is { VramTotal: > 0, VramUsada: not null };
            _gpu.Barra.Visibility = _gpu.Pie.Visibility = vram ? Visibility.Visible : Visibility.Collapsed;
            if (vram)
            {
                double pv = 100 * g.VramUsada!.Value / g.VramTotal!.Value;
                _gpu.Barra.Fijar(pv, Util.NivelDe(pv, 85, 95));
                _gpu.Pie.Text = $"VRAM {g.VramUsada / 1073741824:0.0} / {g.VramTotal / 1073741824:0.0} GB";
            }
        }

        if (s.VolumenSistema is { } v)
        {
            var nDis = Util.Max(Util.NivelBajo(v.PorcLibre, cfg.DiscoLibreAdv, cfg.DiscoLibreCrit),
                Util.NivelDe(s.DiscoSistema?.Temp, cfg.DiscoTempAdv, cfg.DiscoTempCrit));
            _disco.Anillo.Fijar(v.PorcUsado, nDis);
            _disco.Titulo.Text = "DISCO " + v.Letra;
            _disco.Dato.Text = Util.Tam(v.Libre) + " libres";
            if (nDis != Nivel.Normal) _disco.Titulo.Text += "  ▲";
            _disco.Titulo.Foreground = nDis == Nivel.Normal ? Tema.Suave : Tema.De(nDis);
            _disco.Mini.Refrescar();
        }

        _red.Anillo.Fijar(null, Nivel.Normal, "⇅");
        _red.Dato.Text = "↓ " + (s.RedBajada is double rb ? Util.Velocidad(rb) : "–");
        _red.Pie.Text = "↑ " + (s.RedSubida is double rs ? Util.Velocidad(rs) : "–");
        _red.Mini.Refrescar();

        if (s.Bateria is int b)
        {
            var nBat = s.Enchufado == true ? Nivel.Normal : Util.NivelBajo(b, 20, 10);
            _bat.Anillo.Fijar(b, nBat);
            _bat.Dato.Text = s.Enchufado == true ? "Enchufado" : "Con batería";
            _bat.Estado(nBat);
        }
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
        menu.Items.Add(Item("Abrir panel", () => _c.AbrirPanel("Resumen")));
        menu.Items.Add(new Separator());
        menu.Items.Add(Item("Siempre visible", () => { cfg.SiempreVisible = !cfg.SiempreVisible; if (cfg.SiempreVisible) cfg.Anclado = false; _c.AplicarConfig(); }, cfg.SiempreVisible));
        menu.Items.Add(Item("Anclar al escritorio", () => { cfg.Anclado = !cfg.Anclado; if (cfg.Anclado) cfg.SiempreVisible = false; _c.AplicarConfig(); }, cfg.Anclado));
        menu.Items.Add(Item("Disposición horizontal", () => { cfg.Horizontal = !cfg.Horizontal; _c.AplicarConfig(); }, cfg.Horizontal));
        menu.Items.Add(Item("Bloquear posición", () => { cfg.Bloqueado = !cfg.Bloqueado; _c.AplicarConfig(); }, cfg.Bloqueado));
        var op = new MenuItem { Header = "Opacidad" };
        foreach (int p in new[] { 100, 90, 75, 60, 45 })
            op.Items.Add(Item(p + " %", () => { cfg.Opacidad = p / 100.0; _c.AplicarConfig(); }, Math.Abs(cfg.Opacidad * 100 - p) < 3));
        menu.Items.Add(op);
        menu.Items.Add(new Separator());
        menu.Items.Add(Item("Ajustes…", () => _c.AbrirPanel("Ajustes")));
        menu.Items.Add(Item("Ocultar widget", Hide));
        menu.Items.Add(Item("Salir", _c.Salir));
    }
}
