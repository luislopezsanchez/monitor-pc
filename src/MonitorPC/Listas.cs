using System.Diagnostics;
using System.Globalization;
using System.Windows.Threading;

namespace MonitorPC;

/// <summary>
/// Fila de lista del widget: nombre, barra y valor. Si es un programa, al pasar el ratón aparece ✕ para cerrarlo;
/// el primer clic pide confirmar y el segundo lo cierra (primero con educación, luego a la fuerza).
/// </summary>
sealed class FilaLista : Grid
{
    // Procesos de Windows que no se deben cerrar: el sistema se colgaría o reiniciaría.
    static readonly HashSet<string> Protegidos = new(StringComparer.OrdinalIgnoreCase)
    {
        "System", "Idle", "Registry", "smss", "csrss", "wininit", "winlogon", "services", "lsass", "LsaIso", "svchost", "dwm",
        "fontdrvhost", "Memory Compression", "Secure System", "sihost", "ctfmon", "explorer", "audiodg", "spoolsv", "WmiPrvSE",
        "MsMpEng", "SecurityHealthService", "MonitorPC", "conhost", "taskhostw", "RuntimeBroker", "StartMenuExperienceHost",
    };

    readonly TextBlock _nombre = new() { FontSize = 12, Foreground = Tema.Texto, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
    readonly TextBlock _valor = new() { FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = Tema.Texto, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
    readonly Barra _barra = new() { Height = 4, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
    readonly TextBlock _cerrarTxt = new() { Text = "✕", FontSize = 10, Foreground = Tema.Suave, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    readonly Border _cerrar;
    readonly DispatcherTimer _reloj = new() { Interval = TimeSpan.FromSeconds(4) };
    Proceso? _p;
    string? _confirmando, _mensaje;

    public FilaLista()
    {
        Margin = new Thickness(0, 1, 0, 1); Background = Brushes.Transparent; Height = 22;
        ColumnDefinitions.Add(new ColumnDefinition());
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(62) });
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
        _cerrar = new Border
        {
            MinWidth = 18, Height = 18, CornerRadius = new CornerRadius(9), Cursor = Cursors.Hand, Child = _cerrarTxt, Visibility = Visibility.Hidden,
            HorizontalAlignment = HorizontalAlignment.Right, Padding = new Thickness(4, 0, 4, 0), ToolTip = "Cerrar este programa",
        };
        SetColumn(_barra, 1); SetColumn(_valor, 2); SetColumn(_cerrar, 3);
        Children.Add(_nombre); Children.Add(_barra); Children.Add(_valor); Children.Add(_cerrar);
        MouseEnter += (_, _) => { if (Cerrable) _cerrar.Visibility = Visibility.Visible; };
        MouseLeave += (_, _) => { if (_confirmando == null) _cerrar.Visibility = Visibility.Hidden; };
        _cerrar.MouseEnter += (_, _) => { if (_confirmando == null) _cerrar.Background = Tema.Pista; };
        _cerrar.MouseLeave += (_, _) => { if (_confirmando == null) _cerrar.Background = Brushes.Transparent; };
        _cerrar.MouseLeftButtonDown += (_, e) => { e.Handled = true; Clic(); };
        _reloj.Tick += (_, _) => { _reloj.Stop(); Normal(); };
    }

    bool Cerrable => _p != null && !Protegidos.Contains(_p.Nombre);

    public void Poner(string nombre, double porc, string valor, Proceso? p = null)
    {
        // Si la lista se reordena mientras se pide confirmar, se cancela: no se cierra otro programa por error.
        if (_confirmando != null && p?.Nombre != _confirmando) Normal();
        _p = p;
        _nombre.Text = p is { Copias: > 1 } ? $"{nombre} ×{p.Copias}" : nombre;
        _barra.Fijar(porc, Nivel.Normal);
        _barra.Visibility = valor.Length > 0 && _confirmando == null ? Visibility.Visible : Visibility.Hidden;
        _valor.Text = _mensaje ?? valor;
        if (!Cerrable && _confirmando == null) _cerrar.Visibility = Visibility.Hidden;
        else if (IsMouseOver) _cerrar.Visibility = Visibility.Visible;
    }

    void Clic()
    {
        if (_p == null || !Cerrable) return;
        if (_confirmando == null)
        {
            _confirmando = _p.Nombre;
            _cerrarTxt.Text = "¿Cerrar?"; _cerrarTxt.Foreground = Tema.Texto; _cerrarTxt.FontWeight = FontWeights.SemiBold;
            _cerrar.Background = Tema.Coral;
            SetColumn(_cerrar, 1); SetColumnSpan(_cerrar, 3);
            _barra.Visibility = Visibility.Hidden; _valor.Visibility = Visibility.Hidden;
            _reloj.Start();
            return;
        }
        var ids = _p.Ids.Length > 0 ? _p.Ids : [_p.Id];
        Normal();
        _mensaje = "Cerrando…"; _valor.Text = _mensaje;
        Task.Run(() => Cerrar(ids)).ContinueWith(t => Dispatcher.BeginInvoke(() =>
        {
            _mensaje = t.Result ? "Cerrado" : "No se pudo";
            _valor.Text = _mensaje;
            var fin = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            fin.Tick += (_, _) => { fin.Stop(); _mensaje = null; };
            fin.Start();
        }));
    }

    void Normal()
    {
        _reloj.Stop();
        _confirmando = null;
        _cerrarTxt.Text = "✕"; _cerrarTxt.Foreground = Tema.Suave; _cerrarTxt.FontWeight = FontWeights.Normal;
        _cerrar.Background = Brushes.Transparent;
        SetColumn(_cerrar, 3); SetColumnSpan(_cerrar, 1);
        _valor.Visibility = Visibility.Visible;
        _cerrar.Visibility = IsMouseOver && Cerrable ? Visibility.Visible : Visibility.Hidden;
    }

    /// <summary>Pide a cada copia que se cierre (como pulsar la X de su ventana); si no responde en 2,5 s, la fuerza.</summary>
    static bool Cerrar(int[] ids)
    {
        bool ok = true;
        foreach (var id in ids)
        {
            try
            {
                using var p = Process.GetProcessById(id);
                if (p.MainWindowHandle != 0 && p.CloseMainWindow() && p.WaitForExit(2500)) continue;
                p.Kill();
                p.WaitForExit(2000);
            }
            catch (ArgumentException) { } // ya no existe
            catch (Exception e) { ok = false; Programa.Registrar(e); }
        }
        return ok;
    }
}

/// <summary>Carga de cada hilo del procesador como barritas verticales.</summary>
sealed class Hilos : FrameworkElement
{
    IReadOnlyList<double> _v = [];
    public Hilos() { Height = 22; }
    public void Fijar(IReadOnlyList<double> v) { _v = v; InvalidateVisual(); }

    protected override void OnRender(DrawingContext dc)
    {
        int n = _v.Count;
        if (n == 0) return;
        const double hueco = 2;
        double w = (ActualWidth - hueco * (n - 1)) / n, h = ActualHeight;
        if (w <= 0) return;
        for (int i = 0; i < n; i++)
        {
            double x = i * (w + hueco), v = Math.Clamp(_v[i], 0, 100);
            dc.DrawRoundedRectangle(Tema.Pista, null, new Rect(x, 0, w, h), 1.5, 1.5);
            double alto = Math.Max(1.5, h * v / 100);
            dc.DrawRoundedRectangle(Tema.De(v >= 90 ? Nivel.Critico : v >= 70 ? Nivel.Advertencia : Nivel.Normal), null, new Rect(x, h - alto, w, alto), 1.5, 1.5);
        }
    }
}

/// <summary>Discos físicos con su temperatura y vida útil, y debajo sus unidades con el espacio ocupado.</summary>
sealed class ListaDiscos : StackPanel
{
    string _firma = "";

    public void Fijar(Instantanea s, Config cfg)
    {
        string firma = string.Join("|", s.Discos.Select(d => $"{d.Numero}:{d.Temp:0}:{d.Vida:0}:" + string.Join(",", d.Volumenes.Select(v => $"{v.Letra}{v.PorcUsado:0}"))));
        if (firma == _firma) return;
        _firma = firma;
        Children.Clear();
        foreach (var d in s.Discos)
        {
            var cab = new DockPanel { Margin = new Thickness(0, Children.Count == 0 ? 2 : 10, 0, 3) };
            var der = new StackPanel { Orientation = Orientation.Horizontal };
            if (d.Vida is double vida)
                der.Children.Add(new TextBlock { Text = $"vida {vida:0} %", FontSize = 10.5, Foreground = vida <= 10 ? Tema.Coral : Tema.Suave, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            der.Children.Add(Chip(d.Temp, cfg, s.MotivoTempDisco));
            DockPanel.SetDock(der, Dock.Right);
            cab.Children.Add(der);
            var nombre = new TextBlock { FontSize = 11.5, FontWeight = FontWeights.SemiBold, Foreground = Tema.Texto, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
            nombre.Inlines.Add(new System.Windows.Documents.Run(d.Nombre));
            nombre.Inlines.Add(new System.Windows.Documents.Run("  " + d.Bus) { Foreground = Tema.Suave, FontWeight = FontWeights.Normal, FontSize = 10 });
            cab.Children.Add(nombre);
            Children.Add(cab);
            foreach (var v in d.Volumenes.OrderBy(v => v.Letra))
            {
                var g = new Grid { Margin = new Thickness(10, 1, 0, 1), ToolTip = $"{Util.Tam(v.Libre)} libres de {Util.Tam(v.Total)}" };
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(96) });
                g.ColumnDefinitions.Add(new ColumnDefinition());
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });
                var et = new TextBlock { Text = $"{v.Letra} {v.Etiqueta}".Trim(), FontSize = 11.5, Foreground = Tema.Texto, TextTrimming = TextTrimming.CharacterEllipsis };
                var b = new Barra { Height = 4, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 8, 0) };
                b.Fijar(v.PorcUsado, Util.NivelBajo(v.PorcLibre, cfg.DiscoLibreAdv, cfg.DiscoLibreCrit));
                var val = new TextBlock { Text = $"{Util.Tam(v.Libre)} libres", FontSize = 11, Foreground = Tema.Suave, HorizontalAlignment = HorizontalAlignment.Right };
                Grid.SetColumn(b, 1); Grid.SetColumn(val, 2);
                g.Children.Add(et); g.Children.Add(b); g.Children.Add(val);
                Children.Add(g);
            }
        }
    }

    static Border Chip(double? temp, Config cfg, string motivo)
    {
        var n = Util.NivelDe(temp, cfg.DiscoTempAdv, cfg.DiscoTempCrit);
        var col = temp == null ? Tema.Suave : Tema.De(n);
        var tx = new TextBlock { FontSize = 10.5, FontWeight = FontWeights.SemiBold, Foreground = col, VerticalAlignment = VerticalAlignment.Center };
        // Termómetro pequeño dibujado: no depende de que la fuente tenga el emoji.
        var termo = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse("M3,1 A1.5,1.5 0 0 1 6,1 L6,6.5 A3,3 0 1 1 3,6.5 Z"), Stroke = col, StrokeThickness = 1.1,
            Width = 9, Height = 11, Stretch = Stretch.Uniform, Margin = new Thickness(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center,
        };
        tx.Text = temp is double t ? $"{t:0} °C" : "— °C";
        var sp = new StackPanel { Orientation = Orientation.Horizontal };
        sp.Children.Add(termo); sp.Children.Add(tx);
        return new Border
        {
            Child = sp, CornerRadius = new CornerRadius(9), Padding = new Thickness(7, 1, 8, 1),
            Background = temp == null ? Tema.Pista : Tema.Alfa(col, 40), ToolTip = temp == null ? motivo : "Temperatura del disco",
        };
    }
}

/// <summary>
/// Tráfico de red de los últimos 7 días: por día, una barra de descarga y otra de subida, en escala logarítmica
/// (un día de 20 GB no aplasta a uno de 50 MB). Hoy se dibuja lo medido y, más tenue, la estimación hasta el final del día.
/// </summary>
sealed class Semana : StackPanel
{
    readonly TextBlock _hoy = new() { FontSize = 11, Foreground = Tema.Texto, Margin = new Thickness(0, 0, 0, 6), TextTrimming = TextTrimming.CharacterEllipsis };
    readonly Barras _barras = new();

    public Semana()
    {
        Children.Add(_hoy);
        Children.Add(_barras);
    }

    /// <param name="ritmo">Ritmo de la última hora (bytes/s): la estimación supone que sigue igual hasta medianoche.</param>
    public void Fijar(List<(DateTime Dia, double? Bajada, double? Subida)> d, (double Bajada, double Subida)? ritmo)
    {
        var hoy = d.LastOrDefault(x => x.Dia == DateTime.Today);
        double? estB = null, estS = null;
        if (hoy.Bajada is double b && ritmo is { } r)
        {
            double resto = Math.Max(0, (DateTime.Today.AddDays(1) - DateTime.Now).TotalSeconds);
            estB = b + r.Bajada * resto;
            estS = (hoy.Subida ?? 0) + r.Subida * resto;
        }
        _hoy.Inlines.Clear();
        if (hoy.Bajada is double hb)
        {
            _hoy.Inlines.Add(new System.Windows.Documents.Run("Hoy  "));
            _hoy.Inlines.Add(new System.Windows.Documents.Run("↓ " + Util.Tam(hb)) { Foreground = Tema.Cian, FontWeight = FontWeights.SemiBold });
            _hoy.Inlines.Add(new System.Windows.Documents.Run("  ↑ " + Util.Tam(hoy.Subida ?? 0)) { Foreground = Tema.Ambar, FontWeight = FontWeights.SemiBold });
            if (estB is double eb)
                _hoy.Inlines.Add(new System.Windows.Documents.Run($"   ·  a este ritmo, al final del día ≈ {Util.Tam(eb)} / {Util.Tam(estS ?? 0)}") { Foreground = Tema.Suave });
        }
        else _hoy.Inlines.Add(new System.Windows.Documents.Run("Calculando el consumo de hoy…") { Foreground = Tema.Suave });

        var es = new System.Globalization.CultureInfo("es-ES");
        ToolTip = string.Join("\n", d.AsEnumerable().Reverse().Select(x => $"{(x.Dia == DateTime.Today ? "Hoy" : x.Dia.ToString("dddd d", es))}: " +
            (x.Bajada is double xb ? $"↓ {Util.Tam(xb)}  ↑ {Util.Tam(x.Subida ?? 0)}" : "sin datos")));
        _barras.Fijar(d, estB, estS);
    }

    sealed class Barras : FrameworkElement
    {
        static readonly string[] Letras = ["D", "L", "M", "X", "J", "V", "S"];
        List<(DateTime Dia, double? Bajada, double? Subida)> _d = [];
        double? _estB, _estS;

        public Barras() { Height = 66; }

        public void Fijar(List<(DateTime, double?, double?)> d, double? estB, double? estS)
        {
            _d = d; _estB = estB; _estS = estS;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            int n = _d.Count;
            if (n == 0) return;
            double w = ActualWidth, alto = ActualHeight - 16, slot = w / n;
            const double barra = 8, hueco = 3;
            // Escala logarítmica en MB: log(1 + v).
            double Log(double v) => Math.Log10(1 + v / 1048576);
            double max = 0;
            foreach (var (_, b, s) in _d) max = Math.Max(max, Math.Max(Log(b ?? 0), Log(s ?? 0)));
            max = Math.Max(max, Math.Max(Log(_estB ?? 0), Log(_estS ?? 0)));
            if (max <= 0) max = 1;
            double ppd = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            var tipo = new Typeface(Tema.Fuente, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

            for (int i = 0; i < n; i++)
            {
                var (dia, b, s) = _d[i];
                bool esHoy = dia == DateTime.Today;
                double cx = slot * i + slot / 2, x1 = cx - barra - hueco / 2, x2 = cx + hueco / 2;
                void Columna(double x, double? v, double? est, Brush color)
                {
                    if (v == null) // sin datos: un trazo gris corto, como base vacía
                    {
                        dc.DrawRoundedRectangle(Tema.Pista, null, new Rect(x, alto - 4, barra, 4), 2, 2);
                        return;
                    }
                    if (est is double e && e > v)
                    {
                        double he = Math.Max(4, alto * Log(e) / max);
                        dc.DrawRoundedRectangle(Tema.Alfa(color, 60), null, new Rect(x, alto - he, barra, he), 2, 2);
                    }
                    double h = Math.Max(4, alto * Log(v.Value) / max);
                    dc.DrawRoundedRectangle(color, null, new Rect(x, alto - h, barra, h), 2, 2);
                }
                Columna(x1, b, esHoy ? _estB : null, Tema.Cian);
                Columna(x2, b == null ? null : s ?? 0, esHoy ? _estS : null, Tema.Ambar);
                var ft = new FormattedText(Letras[(int)dia.DayOfWeek], CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, tipo,
                    10.5, esHoy ? Tema.Texto : Tema.Suave, ppd);
                if (esHoy) dc.DrawRoundedRectangle(Tema.Resalte, null, new Rect(cx - 10, alto + 2, 20, 14), 4, 4);
                dc.DrawText(ft, new Point(cx - ft.Width / 2, alto + 2.5));
            }
        }
    }
}