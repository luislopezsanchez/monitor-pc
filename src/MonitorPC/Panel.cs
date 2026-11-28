using System.Diagnostics;

namespace MonitorPC;

static class UI
{
    public static TextBlock T(string s, double tam = 13, Brush? b = null, bool negrita = false) => new()
    {
        Text = s, FontSize = tam, Foreground = b ?? Tema.Texto, TextWrapping = TextWrapping.Wrap,
        FontWeight = negrita ? FontWeights.SemiBold : FontWeights.Normal,
    };

    public static Border Tarjeta(string? titulo, UIElement contenido)
    {
        var sp = new StackPanel();
        if (titulo != null) sp.Children.Add(new TextBlock { Text = titulo.ToUpper(), FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = Tema.Suave, Margin = new Thickness(0, 0, 0, 10) });
        sp.Children.Add(contenido);
        return new Border { Background = Tema.Tarjeta, CornerRadius = new CornerRadius(10), Padding = new Thickness(16, 14, 16, 14), Margin = new Thickness(0, 0, 0, 12), Child = sp };
    }
}

/// <summary>Filas «nombre: valor». Un dato ausente muestra el motivo, nunca un cero.</summary>
sealed class Tabla : Grid
{
    public Tabla()
    {
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
        ColumnDefinitions.Add(new ColumnDefinition());
    }

    public TextBlock Fila(string nombre)
    {
        int r = RowDefinitions.Count;
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var a = UI.T(nombre, 13, Tema.Suave); a.Margin = new Thickness(0, 3, 0, 3);
        var b = UI.T("–"); b.Margin = new Thickness(0, 3, 0, 3);
        SetRow(a, r); SetRow(b, r); SetColumn(b, 1);
        Children.Add(a); Children.Add(b);
        return b;
    }

    public static void Poner(TextBlock t, string? valor, string? motivo = null)
    {
        bool hay = valor != null;
        t.Text = valor ?? motivo ?? "No disponible en este equipo";
        t.Foreground = hay ? Tema.Texto : Tema.Suave;
        t.FontStyle = hay ? FontStyles.Normal : FontStyles.Italic;
    }
}

sealed class Lista : StackPanel
{
    public void Fijar(IEnumerable<(string Nombre, string Valor)> filas)
    {
        int i = 0;
        foreach (var (n, v) in filas)
        {
            if (i >= Children.Count)
            {
                var d = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
                var val = UI.T("", 13, Tema.Suave);
                DockPanel.SetDock(val, Dock.Right);
                d.Children.Add(val); d.Children.Add(UI.T(""));
                Children.Add(d);
            }
            var fila = (DockPanel)Children[i++];
            ((TextBlock)fila.Children[0]).Text = v;
            ((TextBlock)fila.Children[1]).Text = n;
            fila.Visibility = Visibility.Visible;
        }
        for (; i < Children.Count; i++) Children[i].Visibility = Visibility.Collapsed;
    }
}

abstract class Vista : StackPanel
{
    public virtual bool Procesos => false;
    public abstract void Actualizar(Instantanea s);
}
sealed class VistaHistorial : Vista
{
    readonly Contexto _c;
    readonly StackPanel _cuerpo = new();
    int _horas = 1;
    DateTime _leido;

    public VistaHistorial(Contexto c)
    {
        _c = c;
        var bot = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        foreach (var (texto, horas) in new[] { ("1 hora", 1), ("24 horas", 24), ("7 días", 168), ("30 días", 720) })
        {
            var b = new Button { Content = texto, Margin = new Thickness(0, 0, 8, 0), Padding = new Thickness(14, 5, 14, 5) };
            b.Click += (_, _) => { _horas = horas; Cargar(); };
            bot.Children.Add(b);
        }
        Children.Add(bot); Children.Add(_cuerpo);
        Cargar();
    }

    public override void Actualizar(Instantanea s)
    {
        if ((DateTime.Now - _leido).TotalSeconds >= 60) Cargar();
    }

    void Cargar()
    {
        _leido = DateTime.Now;
        _cuerpo.Children.Clear();
        if (_c.Historial == null) { _cuerpo.Children.Add(UI.T("El historial está desactivado en Ajustes.", 13, Tema.Suave)); return; }
        var filas = _c.Historial.Leer(DateTime.Now.AddHours(-_horas));
        if (filas.Count < 2)
        {
            _cuerpo.Children.Add(UI.Tarjeta(null, UI.T("Aún no hay datos suficientes. El historial guarda un punto por minuto y conserva 30 días.", 13, Tema.Suave)));
            return;
        }
        double[] Col(int i) => filas.Select(f => f.V[i] ?? double.NaN).ToArray();
        bool Hay(int i) => filas.Any(f => f.V[i] != null);
        string rango = $" · {filas[0].Hora:dd/MM HH:mm} a {filas[^1].Hora:dd/MM HH:mm}";
        void Add(string titulo, int a, int b, string la, string lb, bool cien, Func<double, string> fmt, double min = 1)
        {
            if (!Hay(a) && !Hay(b)) return;
            var g = new Grafico { Fijo100 = cien, Formato = fmt, LeyendaA = la, LeyendaB = Hay(b) ? lb : null, MinEscala = min };
            g.Fijar(Col(a), Hay(b) ? Col(b) : null, filas.Count);
            _cuerpo.Children.Add(UI.Tarjeta(titulo + rango, g));
        }
        Add("CPU y memoria", 0, 1, "CPU", "Memoria", true, v => $"{v:0} %");
        Add("GPU", 2, 3, "Uso", "VRAM", true, v => $"{v:0} %");
        Add("Temperaturas", 5, 4, "GPU", "CPU", false, v => $"{v:0} °C", 60);
        Add("Temperatura del disco del sistema", 6, 6, "Disco", "", false, v => $"{v:0} °C", 60);
        Add("Red", 7, 8, "Descarga", "Subida", false, Util.Velocidad, 200 * 1024);
    }
}

sealed class VistaAjustes : Vista
{
    readonly Contexto _c;
    readonly TextBlock _sens = UI.T("", 13, Tema.Suave);

    public VistaAjustes(Contexto c)
    {
        _c = c;
        var cfg = c.Config;

        var w = new StackPanel();
        CheckBox visible = null!, anclado = null!;
        visible = Casilla("Siempre visible por encima de las demás ventanas", cfg.SiempreVisible, v => { cfg.SiempreVisible = v; if (v) { cfg.Anclado = false; anclado.IsChecked = false; } });
        anclado = Casilla("Anclar al escritorio (detrás de las demás ventanas)", cfg.Anclado, v => { cfg.Anclado = v; if (v) { cfg.SiempreVisible = false; visible.IsChecked = false; } });
        w.Children.Add(visible); w.Children.Add(anclado);
        w.Children.Add(Casilla("Mostrar el widget ampliado", cfg.Ampliado, v => cfg.Ampliado = v));
        w.Children.Add(Casilla("Bloquear posición", cfg.Bloqueado, v => cfg.Bloqueado = v));
        w.Children.Add(Deslizador("Opacidad del fondo", 30, 100, cfg.Opacidad * 100, "%", v => cfg.Opacidad = v / 100));
        Children.Add(UI.Tarjeta("Widget", w));

        var m = new WrapPanel();
        foreach (var (clave, nombre) in new[] { ("cpu", "CPU"), ("ram", "Memoria"), ("gpu", "GPU"), ("disco", "Disco"), ("red", "Red"), ("bat", "Batería") })
        {
            var cb = Casilla(nombre, !cfg.Ocultos.Contains(clave), v => { cfg.Ocultos.Remove(clave); if (!v) cfg.Ocultos.Add(clave); });
            cb.Margin = new Thickness(0, 0, 22, 4);
            m.Children.Add(cb);
        }
        var mm = new StackPanel();
        mm.Children.Add(m);
        mm.Children.Add(Casilla("Mostrar el hueco de Torvix mientras no esté instalado", !cfg.TorvixOculto, v => cfg.TorvixOculto = !v));
        mm.Children.Add(UI.T("Los módulos sin datos en este equipo (por ejemplo, batería en un PC de escritorio) se ocultan solos.", 12, Tema.Suave));
        Children.Add(UI.Tarjeta("Módulos del widget", mm));

        var a = new StackPanel();
        a.Children.Add(Casilla("Mostrar avisos de Windows cuando algo requiera atención", cfg.Avisos, v => cfg.Avisos = v));
        a.Children.Add(Deslizador("Carga: advertencia", 40, 95, cfg.CargaAdv, "%", v => cfg.CargaAdv = Math.Min(v, cfg.CargaCrit - 1)));
        a.Children.Add(Deslizador("Carga: crítico", 50, 100, cfg.CargaCrit, "%", v => cfg.CargaCrit = Math.Max(v, cfg.CargaAdv + 1)));
        a.Children.Add(Deslizador("Temperatura: advertencia", 50, 100, cfg.TempAdv, "°C", v => cfg.TempAdv = Math.Min(v, cfg.TempCrit - 1)));
        a.Children.Add(Deslizador("Temperatura: crítico", 60, 110, cfg.TempCrit, "°C", v => cfg.TempCrit = Math.Max(v, cfg.TempAdv + 1)));
        Children.Add(UI.Tarjeta("Avisos y umbrales", a));

        var s = new StackPanel();
        var ini = new CheckBox { Content = "Iniciar con Windows", IsChecked = Inicio.Activo, Foreground = Tema.Texto, Margin = new Thickness(0, 2, 0, 6) };
        ini.Click += (_, _) => { Inicio.Poner(ini.IsChecked == true, c.Motor.Equipo.Admin); ini.IsChecked = Inicio.Activo; };
        s.Children.Add(ini);
        s.Children.Add(Casilla("Guardar historial local (un punto por minuto, 30 días)", cfg.Historial, v => cfg.Historial = v));
        Children.Add(UI.Tarjeta("Sistema", s));

        var se = new StackPanel();
        se.Children.Add(_sens);
        if (!c.Motor.Equipo.Admin)
        {
            var b = new Button { Content = "Reiniciar como administrador", Margin = new Thickness(0, 10, 0, 0), Padding = new Thickness(14, 6, 14, 6), HorizontalAlignment = HorizontalAlignment.Left };
            b.Click += (_, _) => c.ReiniciarComoAdmin();
            se.Children.Add(b);
        }
        Children.Add(UI.Tarjeta("Sensores", se));
        Children.Add(UI.T($"Monitor PC {typeof(VistaAjustes).Assembly.GetName().Version?.ToString(3)} · Luis López Sánchez · los datos no salen de este equipo.", 12, Tema.Suave));
    }

    CheckBox Casilla(string texto, bool valor, Action<bool> poner)
    {
        var cb = new CheckBox { Content = texto, IsChecked = valor, Foreground = Tema.Texto, Margin = new Thickness(0, 2, 0, 6) };
        cb.Click += (_, _) => { poner(cb.IsChecked == true); _c.AplicarConfig(); };
        return cb;
    }

    FrameworkElement Deslizador(string texto, double min, double max, double valor, string unidad, Action<double> poner)
    {
        var g = new Grid { Margin = new Thickness(0, 4, 0, 4) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
        g.ColumnDefinitions.Add(new ColumnDefinition());
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64) });
        var t = UI.T(texto, 13, Tema.Suave); t.VerticalAlignment = VerticalAlignment.Center;
        var v = UI.T($"{valor:0} {unidad}"); v.VerticalAlignment = VerticalAlignment.Center; v.HorizontalAlignment = HorizontalAlignment.Right;
        var s = new Slider { Minimum = min, Maximum = max, Value = valor, VerticalAlignment = VerticalAlignment.Center, IsSnapToTickEnabled = true, TickFrequency = 1 };
        s.ValueChanged += (_, e) => { poner(e.NewValue); v.Text = $"{e.NewValue:0} {unidad}"; _c.AplicarConfig(); };
        Grid.SetColumn(s, 1); Grid.SetColumn(v, 2);
        g.Children.Add(t); g.Children.Add(s); g.Children.Add(v);
        return g;
    }

    public override void Actualizar(Instantanea s) => _sens.Text = s.NivelSensores switch
    {
        1 => "Nivel 1 (normal). Como administrador se añaden la temperatura y la vida útil de todos los discos. La temperatura de la CPU necesita, además, un controlador de sensores que esta versión no instala.",
        2 => "Nivel 2 (administrador). Se leen la temperatura y la vida útil de los discos. La temperatura de la CPU necesita un controlador de sensores que esta versión no instala.",
        _ => "Nivel 3 (completo). Todos los sensores disponibles en este equipo están activos.",
    };
}

sealed class PanelVentana : Window
{
    public static readonly string[] Secciones = ["Historial", "Ajustes"];
    readonly Contexto _c;
    readonly ListBox _nav = new();
    readonly ScrollViewer _zona = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(22, 20, 22, 8) };
    Vista? _vista;

    public PanelVentana(Contexto c)
    {
        _c = c;
        Title = "Monitor PC · Historial y ajustes"; Width = 820; Height = 620; MinWidth = 640; MinHeight = 420;
        Background = Tema.FondoPanel; FontFamily = Tema.Fuente; UseLayoutRounding = true;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        _nav.BorderThickness = new Thickness(0); _nav.Background = Brushes.Transparent; _nav.Margin = new Thickness(10, 16, 6, 10);
        foreach (var s in Secciones)
            _nav.Items.Add(new ListBoxItem { Content = s, FontSize = 14, Padding = new Thickness(14, 9, 14, 9), Foreground = Tema.Texto });
        _nav.SelectionChanged += (_, _) => Mostrar();

        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(196) });
        g.ColumnDefinitions.Add(new ColumnDefinition());
        var lado = new Border { Background = Tema.Tarjeta2, Child = _nav };
        Grid.SetColumn(_zona, 1);
        g.Children.Add(lado); g.Children.Add(_zona);
        Content = g;
        Closed += (_, _) => { _c.Motor.ConProcesos = false; _c.Panel = null; };
    }

    public void Ir(string seccion)
    {
        int i = Array.IndexOf(Secciones, seccion);
        _nav.SelectedIndex = i < 0 ? 0 : i;
    }

    void Mostrar()
    {
        if (_nav.SelectedIndex < 0) return;
        _vista = Secciones[_nav.SelectedIndex] == "Ajustes" ? new VistaAjustes(_c) : new VistaHistorial(_c);
        _c.Motor.ConProcesos = _vista.Procesos;
        _zona.Content = _vista;
        _zona.ScrollToTop();
        if (_c.Motor.Ultima is { } s) _vista.Actualizar(s);
    }

    public void Actualizar(Instantanea s)
    {
        if (WindowState != WindowState.Minimized) _vista?.Actualizar(s);
    }
}

/// <summary>Inicio con Windows: clave Run del usuario o, si la app corre como administrador, tarea programada elevada.</summary>
static class Inicio
{
    const string Clave = @"Software\Microsoft\Windows\CurrentVersion\Run", Nombre = "MonitorPC";

    static int Schtasks(string args)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo("schtasks.exe", args) { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true });
            p!.WaitForExit(8000);
            return p.ExitCode;
        }
        catch { return -1; }
    }

    static bool HayTarea => Schtasks($"/Query /TN {Nombre}") == 0;

    public static bool Activo
    {
        get
        {
            using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Clave);
            return k?.GetValue(Nombre) != null || HayTarea;
        }
    }

    /// <summary>Borra la tarea de inicio. Fue creada como administrador: sin serlo, Windows no deja borrarla y se pide permiso.</summary>
    public static bool QuitarTarea(bool admin)
    {
        if (!HayTarea) return true;
        if (Schtasks($"/Delete /TN {Nombre} /F") == 0) return true;
        if (admin) return false;
        try
        {
            using var p = Process.Start(new ProcessStartInfo(Environment.ProcessPath!, "--quitar-tarea") { UseShellExecute = true, Verb = "runas" });
            p!.WaitForExit(30000);
        }
        catch { } // el usuario canceló la confirmación de Windows
        return !HayTarea;
    }

    public static void Poner(bool activo, bool admin)
    {
        string exe = Environment.ProcessPath ?? "";
        using var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Clave);
        k.DeleteValue(Nombre, false);
        QuitarTarea(admin);
        if (!activo || exe.Length == 0) return;
        if (!admin) { k.SetValue(Nombre, $"\"{exe}\""); return; }
        // Con XML para fijar lo que schtasks no deja en la línea de órdenes: sin límite de tiempo (por defecto la corta a las 72 h)
        // y sin pararse al pasar a batería.
        string xml = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "monitorpc-tarea.xml");
        System.IO.File.WriteAllText(xml, XmlTarea(exe, System.Security.Principal.WindowsIdentity.GetCurrent().Name), System.Text.Encoding.Unicode);
        Schtasks($"/Create /TN {Nombre} /XML \"{xml}\" /F");
        try { System.IO.File.Delete(xml); } catch { }
    }

    public static string XmlTarea(string exe, string usuario)
    {
        string e = System.Security.SecurityElement.Escape(exe), u = System.Security.SecurityElement.Escape(usuario);
        return $"""
            <?xml version="1.0" encoding="UTF-16"?>
            <Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
              <RegistrationInfo><Description>Monitor PC: inicia el widget al entrar en Windows.</Description></RegistrationInfo>
              <Triggers><LogonTrigger><Enabled>true</Enabled><UserId>{u}</UserId></LogonTrigger></Triggers>
              <Principals><Principal id="Autor"><UserId>{u}</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>
              <Settings>
                <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
                <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
                <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
                <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
                <Enabled>true</Enabled>
              </Settings>
              <Actions Context="Autor"><Exec><Command>{e}</Command></Exec></Actions>
            </Task>
            """;
    }
}