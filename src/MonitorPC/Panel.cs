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

sealed class VistaResumen : Vista
{
    readonly Contexto _c;
    readonly Anillo _aCpu = Gran(), _aRam = Gran(), _aGpu = Gran(), _aDisco = Gran();
    readonly TextBlock _tCpu = Sub(), _tRam = Sub(), _tGpu = Sub(), _tDisco = Sub();
    readonly TextBlock _red, _sens, _equipo;
    readonly StackPanel _alertas = new();
    int _nAlertas = -1;

    static Anillo Gran() => new() { Width = 96, Height = 96, Grosor = 9, TamTexto = 22, HorizontalAlignment = HorizontalAlignment.Center };
    static TextBlock Sub() => new() { FontSize = 12, Foreground = Tema.Suave, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0), TextAlignment = TextAlignment.Center };

    public VistaResumen(Contexto c)
    {
        _c = c;
        var fila = new UniformGrid { Columns = 4 };
        foreach (var (titulo, anillo, sub) in new[] { ("CPU", _aCpu, _tCpu), ("Memoria", _aRam, _tRam), ("GPU", _aGpu, _tGpu), ("Disco del sistema", _aDisco, _tDisco) })
        {
            var sp = new StackPanel { Margin = new Thickness(4) };
            sp.Children.Add(anillo);
            var t = UI.T(titulo, 13, null, true); t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 10, 0, 0);
            sp.Children.Add(t); sp.Children.Add(sub);
            fila.Children.Add(sp);
        }
        Children.Add(UI.Tarjeta(null, fila));
        var t2 = new Tabla();
        _equipo = t2.Fila("Equipo"); _red = t2.Fila("Red"); _sens = t2.Fila("Nivel de sensores");
        Children.Add(UI.Tarjeta("Estado", t2));
        Children.Add(UI.Tarjeta("Avisos recientes", _alertas));
    }

    public override void Actualizar(Instantanea s)
    {
        var cfg = _c.Config;
        _aCpu.Fijar(s.CpuUso, Util.NivelDe(s.CpuUso, cfg.CargaAdv, cfg.CargaCrit), s.CpuUso is double u ? $"{u:0}%" : "–");
        _tCpu.Text = s.CpuTemp is double t ? $"{t:0} °C" : s.CpuGhz is double g ? $"{g:0.00} GHz" : "";
        _aRam.Fijar(s.RamPorc, Util.NivelDe(s.RamPorc, 80, 92), $"{s.RamPorc:0}%");
        _tRam.Text = $"{Util.Tam(s.RamUsada)} de {Util.Tam(s.RamTotal)}";
        if (s.Gpu is { } gp)
        {
            _aGpu.Fijar(gp.Uso, Util.NivelDe(gp.Temp, cfg.TempAdv, cfg.TempCrit), gp.Uso is double gu ? $"{gu:0}%" : "–");
            _tGpu.Text = gp.Temp is double tg ? $"{tg:0} °C" : gp.Nombre;
        }
        else { _aGpu.Fijar(null); _tGpu.Text = "No detectada"; }
        if (s.VolumenSistema is { } v)
        {
            _aDisco.Fijar(v.PorcUsado, Util.NivelBajo(v.PorcLibre, cfg.DiscoLibreAdv, cfg.DiscoLibreCrit), $"{v.PorcUsado:0}%");
            _tDisco.Text = $"{Util.Tam(v.Libre)} libres en {v.Letra}";
        }
        Tabla.Poner(_equipo, $"{_c.Motor.Equipo.Cpu} · {Util.Tam(s.RamTotal)} de RAM" + (s.Bateria is int b ? $" · batería {b} %" : ""));
        Tabla.Poner(_red, s.RedAdaptador == null ? null : $"↓ {Util.Velocidad(s.RedBajada ?? 0)}   ↑ {Util.Velocidad(s.RedSubida ?? 0)}", "Sin conexión de red");
        Tabla.Poner(_sens, s.NivelSensores switch
        {
            1 => "Normal (sin administrador). Faltan: temperatura de CPU y de algunos discos.",
            2 => "Administrador. Falta el controlador de sensores para la temperatura de CPU.",
            _ => "Completo.",
        });
        var al = _c.Vigilante.Recientes();
        if (al.Count == _nAlertas) return;
        _nAlertas = al.Count;
        _alertas.Children.Clear();
        if (al.Count == 0) _alertas.Children.Add(UI.T("Ninguno. Todo en orden.", 13, Tema.Suave));
        foreach (var a in al.Take(8))
        {
            var d = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
            var h = UI.T(a.Hora.ToString("HH:mm"), 12, Tema.Suave); DockPanel.SetDock(h, Dock.Right);
            d.Children.Add(h);
            d.Children.Add(UI.T((a.Nivel == Nivel.Critico ? "▲ Crítico · " : "▲ ") + a.Titulo + " — " + a.Detalle, 13, Tema.De(a.Nivel)));
            _alertas.Children.Add(d);
        }
    }
}

sealed class VistaCpu : Vista
{
    readonly Contexto _c;
    readonly Grafico _g = new() { Fijo100 = true, Formato = v => $"{v:0} %" };
    readonly TextBlock _modelo, _uso, _frec, _temp, _vatios, _vent;
    readonly UniformGrid _hilos = new();
    readonly List<Barra> _barras = [];
    readonly Lista _procs = new();
    public override bool Procesos => true;

    public VistaCpu(Contexto c)
    {
        _c = c;
        Children.Add(UI.Tarjeta("Uso de CPU · últimos 5 minutos", _g));
        var t = new Tabla();
        _modelo = t.Fila("Procesador"); _uso = t.Fila("Uso"); _frec = t.Fila("Frecuencia");
        _temp = t.Fila("Temperatura"); _vatios = t.Fila("Consumo"); _vent = t.Fila("Ventiladores");
        Children.Add(UI.Tarjeta("Detalle", t));
        Children.Add(UI.Tarjeta("Carga por hilo", _hilos));
        Children.Add(UI.Tarjeta("Procesos con más uso de CPU", _procs));
    }

    public override void Actualizar(Instantanea s)
    {
        var cfg = _c.Config;
        _g.Fijar(_c.Motor.SCpu.Copia());
        Tabla.Poner(_modelo, $"{_c.Motor.Equipo.Cpu} ({s.CpuHilos.Count} hilos)");
        Tabla.Poner(_uso, s.CpuUso is double u ? $"{u:0.0} %" : null);
        Tabla.Poner(_frec, s.CpuGhz is double g ? $"{g:0.00} GHz (base {_c.Motor.Equipo.BaseMhz / 1000.0:0.00} GHz)" : null);
        Tabla.Poner(_temp, s.CpuTemp is double t ? $"{t:0} °C" : null, s.MotivoSensorCpu);
        Tabla.Poner(_vatios, s.CpuVatios is double w ? $"{w:0.0} W" : null, s.MotivoSensorCpu);
        Tabla.Poner(_vent, s.Ventiladores.Count > 0 ? string.Join(" · ", s.Ventiladores.Select(v => $"{v.Nombre} {v.Rpm:0} rpm")) : null, s.MotivoSensorCpu);
        if (_barras.Count != s.CpuHilos.Count)
        {
            _hilos.Children.Clear(); _barras.Clear();
            _hilos.Columns = Math.Min(8, Math.Max(1, s.CpuHilos.Count));
            for (int i = 0; i < s.CpuHilos.Count; i++)
            {
                var b = new Barra { Height = 6 };
                var sp = new StackPanel { Margin = new Thickness(0, 0, 10, 10) };
                sp.Children.Add(UI.T((i + 1).ToString(), 11, Tema.Suave));
                sp.Children.Add(b);
                _barras.Add(b); _hilos.Children.Add(sp);
            }
        }
        for (int i = 0; i < _barras.Count; i++) _barras[i].Fijar(s.CpuHilos[i], Util.NivelDe(s.CpuHilos[i], cfg.CargaAdv, cfg.CargaCrit));
        if (s.TopCpu.Count > 0) _procs.Fijar(s.TopCpu.Select(p => (p.Nombre, $"{p.Cpu:0.0} %")));
        else _procs.Fijar([("Calculando…", "")]);
    }
}

sealed class VistaMemoria : Vista
{
    readonly Contexto _c;
    readonly Grafico _g = new() { Fijo100 = true, Formato = v => $"{v:0} %" };
    readonly TextBlock _uso, _disp, _cache, _comp, _mod;
    readonly Lista _procs = new();
    public override bool Procesos => true;

    public VistaMemoria(Contexto c)
    {
        _c = c;
        Children.Add(UI.Tarjeta("Memoria en uso · últimos 5 minutos", _g));
        var t = new Tabla();
        _uso = t.Fila("En uso"); _disp = t.Fila("Disponible"); _cache = t.Fila("En caché");
        _comp = t.Fila("Comprometida"); _mod = t.Fila("Módulos");
        Children.Add(UI.Tarjeta("Detalle", t));
        Children.Add(UI.Tarjeta("Procesos con más memoria", _procs));
    }

    public override void Actualizar(Instantanea s)
    {
        _g.Fijar(_c.Motor.SRam.Copia());
        Tabla.Poner(_uso, $"{Util.Tam(s.RamUsada)} de {Util.Tam(s.RamTotal)} ({s.RamPorc:0} %)");
        Tabla.Poner(_disp, Util.Tam(s.RamTotal - s.RamUsada));
        Tabla.Poner(_cache, s.RamCache is double ca ? Util.Tam(ca) : null);
        Tabla.Poner(_comp, s.RamComprometida is double co && s.RamLimite is double li ? $"{Util.Tam(co)} de {Util.Tam(li)}" : null);
        Tabla.Poner(_mod, _c.Motor.Equipo.RamModulos.Length > 0 ? _c.Motor.Equipo.RamModulos : null);
        if (s.TopRam.Count > 0) _procs.Fijar(s.TopRam.Select(p => (p.Nombre, Util.Tam(p.Ram))));
        else _procs.Fijar([("Calculando…", "")]);
    }
}

sealed class VistaGpu : Vista
{
    readonly Contexto _c;
    readonly Grafico _g = new() { Fijo100 = true, Formato = v => $"{v:0} %", LeyendaA = "Uso", LeyendaB = "VRAM" };
    readonly TextBlock _nombre, _uso, _vram, _comp, _temp, _vatios, _reloj, _vent, _fps;
    readonly Lista _motores = new();
    readonly TextBlock _sin = UI.T("Este equipo no tiene una GPU que Windows pueda medir.", 13, Tema.Suave);
    readonly StackPanel _todo = new();

    public VistaGpu(Contexto c)
    {
        _c = c;
        _todo.Children.Add(UI.Tarjeta("GPU · últimos 5 minutos", _g));
        var t = new Tabla();
        _nombre = t.Fila("Adaptador"); _uso = t.Fila("Uso"); _vram = t.Fila("Memoria dedicada (VRAM)"); _comp = t.Fila("Memoria compartida");
        _temp = t.Fila("Temperatura"); _vatios = t.Fila("Consumo"); _reloj = t.Fila("Frecuencias"); _vent = t.Fila("Ventilador"); _fps = t.Fila("Fotogramas por segundo");
        _todo.Children.Add(UI.Tarjeta("Detalle", t));
        _todo.Children.Add(UI.Tarjeta("Uso por motor", _motores));
        Children.Add(_todo); Children.Add(_sin);
    }

    public override void Actualizar(Instantanea s)
    {
        var g = s.Gpu;
        _todo.Visibility = g != null ? Visibility.Visible : Visibility.Collapsed;
        _sin.Visibility = g == null ? Visibility.Visible : Visibility.Collapsed;
        if (g == null) return;
        const string motivo = "El controlador de esta GPU no expone el dato";
        _g.Fijar(_c.Motor.SGpu.Copia(), g.VramTotal != null ? _c.Motor.SVram.Copia() : null);
        Tabla.Poner(_nombre, g.Nombre + (g.Dedicada ? "" : " (integrada)"));
        Tabla.Poner(_uso, g.Uso is double u ? $"{u:0} %" : null, motivo);
        Tabla.Poner(_vram, g is { VramUsada: double vu, VramTotal: double vt } ? $"{Util.Tam(vu)} de {Util.Tam(vt)} ({100 * vu / vt:0} %)" : null,
            "No aplica: la GPU integrada usa memoria compartida");
        Tabla.Poner(_comp, g.Compartida is double co ? Util.Tam(co) : null, motivo);
        Tabla.Poner(_temp, g.Temp is double t ? $"{t:0} °C" : null, motivo);
        Tabla.Poner(_vatios, g.Vatios is double w ? $"{w:0.0} W" : null, motivo);
        Tabla.Poner(_reloj, g.RelojNucleo is double rn ? $"Núcleo {rn:0} MHz" + (g.RelojMemoria is double rm ? $" · Memoria {rm:0} MHz" : "") : null, motivo);
        Tabla.Poner(_vent, g.VentiladorRpm is double r ? (r < 1 ? "Parado (0 rpm)" : $"{r:0} rpm") : null, motivo);
        Tabla.Poner(_fps, s.Fps is { } f ? $"{f.Fps:0} FPS · {f.App}" : null, s.MotivoFps);
        _motores.Fijar(g.Motores.Count > 0 ? g.Motores.Select(m => (m.Key, $"{m.Value:0} %")) : [("En reposo", "")]);
    }
}

sealed class VistaDiscos : Vista
{
    readonly Contexto _c;
    readonly Grafico _g = new() { MinEscala = 5 * 1048576, Formato = Util.Velocidad, LeyendaA = "Lectura", LeyendaB = "Escritura" };
    readonly StackPanel _tarjetas = new();
    readonly List<Action<Instantanea>> _refrescos = [];
    string _firma = "";

    public VistaDiscos(Contexto c)
    {
        _c = c;
        Children.Add(UI.Tarjeta("Actividad del disco del sistema · últimos 5 minutos", _g));
        Children.Add(_tarjetas);
    }

    public override void Actualizar(Instantanea s)
    {
        _g.Fijar(_c.Motor.SLectura.Copia(), _c.Motor.SEscritura.Copia());
        string firma = string.Join("|", s.Discos.Select(d => d.Numero + ":" + string.Join(",", d.Volumenes.Select(v => v.Letra))));
        if (firma != _firma)
        {
            _firma = firma;
            _tarjetas.Children.Clear(); _refrescos.Clear();
            foreach (var d in s.Discos) Crear(d);
        }
        foreach (var r in _refrescos) r(s);
    }

    void Crear(Disco d0)
    {
        var cfg = _c.Config;
        int num = d0.Numero;
        var sp = new StackPanel();
        var t = new Tabla();
        var tipo = t.Fila("Tipo"); var temp = t.Fila("Temperatura"); var vida = t.Fila("Vida útil restante"); var act = t.Fila("Lectura / escritura");
        sp.Children.Add(t);
        var vols = new List<(string Letra, TextBlock Texto, Barra Barra)>();
        foreach (var v in d0.Volumenes)
        {
            var tx = UI.T("", 13); tx.Margin = new Thickness(0, 10, 0, 5);
            var b = new Barra { Height = 6 };
            sp.Children.Add(tx); sp.Children.Add(b);
            vols.Add((v.Letra, tx, b));
        }
        _tarjetas.Children.Add(UI.Tarjeta(d0.Nombre + (d0.EsSistema ? " · sistema" : ""), sp));
        _refrescos.Add(s =>
        {
            var d = s.Discos.FirstOrDefault(x => x.Numero == num);
            if (d == null) return;
            Tabla.Poner(tipo, d.Bus);
            Tabla.Poner(temp, d.Temp is double tt ? $"{tt:0} °C" : null, s.MotivoTempDisco);
            temp.Foreground = d.Temp != null && Util.NivelDe(d.Temp, cfg.DiscoTempAdv, cfg.DiscoTempCrit) != Nivel.Normal
                ? Tema.De(Util.NivelDe(d.Temp, cfg.DiscoTempAdv, cfg.DiscoTempCrit)) : temp.Foreground;
            Tabla.Poner(vida, d.Vida is double vi ? $"{vi:0} %" : null, s.NivelSensores == 1 ? "Requiere ejecutar como administrador" : "La unidad no expone el dato");
            Tabla.Poner(act, d.Lectura is double l && d.Escritura is double e ? $"{Util.Velocidad(l)} / {Util.Velocidad(e)}" : null);
            foreach (var (letra, tx, barra) in vols)
            {
                var v = d.Volumenes.FirstOrDefault(x => x.Letra == letra);
                if (v == null) continue;
                tx.Text = $"{v.Letra} {v.Etiqueta}  —  {Util.Tam(v.Total - v.Libre)} de {Util.Tam(v.Total)} · {Util.Tam(v.Libre)} libres";
                barra.Fijar(v.PorcUsado, Util.NivelBajo(v.PorcLibre, cfg.DiscoLibreAdv, cfg.DiscoLibreCrit));
            }
        });
    }
}

sealed class VistaRed : Vista
{
    readonly Contexto _c;
    readonly Grafico _g = new() { MinEscala = 200 * 1024, Formato = Util.Velocidad, LeyendaA = "Descarga", LeyendaB = "Subida" };
    readonly TextBlock _ad, _ip, _enlace, _baj, _sub, _sesB, _sesS;

    public VistaRed(Contexto c)
    {
        _c = c;
        Children.Add(UI.Tarjeta("Tráfico · últimos 5 minutos", _g));
        var t = new Tabla();
        _ad = t.Fila("Adaptador activo"); _ip = t.Fila("IP local"); _enlace = t.Fila("Velocidad del enlace");
        _baj = t.Fila("Descarga"); _sub = t.Fila("Subida"); _sesB = t.Fila("Recibido en esta sesión"); _sesS = t.Fila("Enviado en esta sesión");
        Children.Add(UI.Tarjeta("Detalle", t));
    }

    public override void Actualizar(Instantanea s)
    {
        const string sin = "Sin conexión de red";
        _g.Fijar(_c.Motor.SBajada.Copia(), _c.Motor.SSubida.Copia());
        Tabla.Poner(_ad, s.RedAdaptador, sin);
        Tabla.Poner(_ip, s.RedIp, sin);
        Tabla.Poner(_enlace, s.RedEnlaceMbps is long m ? (m >= 1000 ? $"{m / 1000.0:0.#} Gb/s" : $"{m} Mb/s") : null, sin);
        Tabla.Poner(_baj, s.RedBajada is double b ? Util.Velocidad(b) : null, sin);
        Tabla.Poner(_sub, s.RedSubida is double u ? Util.Velocidad(u) : null, sin);
        Tabla.Poner(_sesB, Util.Tam(s.RedSesionBajada));
        Tabla.Poner(_sesS, Util.Tam(s.RedSesionSubida));
    }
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
        Children.Add(UI.T($"Monitor PC {typeof(VistaAjustes).Assembly.GetName().Version?.ToString(3)} · los datos no salen de este equipo.", 12, Tema.Suave));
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

/// <summary>Diagnóstico: qué pasa, con qué datos y qué hacer, en lenguaje llano.</summary>
sealed class VistaDiagnostico : Vista
{
    readonly Contexto _c;
    string _firma = "?";

    public VistaDiagnostico(Contexto c) { _c = c; }

    public override void Actualizar(Instantanea s)
    {
        var h = _c.Diagnosticar(s);
        // Solo se redibuja cuando cambia el conjunto de hallazgos, no cada segundo.
        string firma = string.Join("|", h.Select(x => x.Titulo + x.Nivel)) + "#" + s.NivelSensores;
        if (firma == _firma) return;
        _firma = firma;
        Children.Clear();
        var peor = Reglas.Peor(h);
        var color = Tema.De(peor);
        var cab = new StackPanel();
        cab.Children.Add(UI.T(peor switch { Nivel.Critico => "▲  Tu equipo requiere atención", Nivel.Advertencia => "▲  Hay algo que conviene revisar", _ => "✓  Tu equipo está en buen estado" }, 21, color, true));
        cab.Children.Add(UI.T(h.Count == 0 ? "No se ha detectado ningún problema con los datos disponibles." : $"{h.Count} {(h.Count == 1 ? "hallazgo" : "hallazgos")}. Se revisa de forma continua.", 13, Tema.Suave));
        var tc = UI.Tarjeta(null, cab);
        tc.Background = Tema.Alfa(color, 26); tc.BorderBrush = Tema.Alfa(color, 90); tc.BorderThickness = new Thickness(1);
        Children.Add(tc);

        foreach (var x in h)
        {
            var col = Tema.De(x.Nivel);
            var sp = new StackPanel();
            sp.Children.Add(UI.T((x.Nivel == Nivel.Critico ? "Crítico · " : "Aviso · ") + x.Titulo, 15, col, true));
            var que = UI.T(x.Que); que.Margin = new Thickness(0, 7, 0, 0);
            sp.Children.Add(que);
            var datos = UI.T(string.Join("   ·   ", x.Datos), 12.5, Tema.Suave); datos.Margin = new Thickness(0, 8, 0, 0);
            sp.Children.Add(datos);
            var q = UI.T("QUÉ HACER", 11, Tema.Suave, true); q.Margin = new Thickness(0, 11, 0, 3);
            sp.Children.Add(q);
            for (int i = 0; i < x.Hacer.Count; i++) sp.Children.Add(UI.T($"{i + 1}.  {x.Hacer[i]}"));
            var t = UI.Tarjeta(null, sp);
            t.BorderBrush = col; t.BorderThickness = new Thickness(3, 0, 0, 0);
            Children.Add(t);
        }
        if (s.NivelSensores < 3)
            Children.Add(UI.T(s.NivelSensores == 1
                ? "Sin administrador no se lee la temperatura del procesador ni la de algunos discos: el diagnóstico es parcial. Ábrelo como administrador desde Ajustes."
                : "Falta el controlador de sensores: no se puede vigilar la temperatura del procesador.", 12, Tema.Suave));
    }
}

sealed class PanelVentana : Window
{
    public static readonly string[] Secciones = ["Diagnóstico", "Resumen", "CPU", "Memoria", "GPU", "Almacenamiento", "Red", "Historial", "Ajustes"];
    readonly Contexto _c;
    readonly ListBox _nav = new();
    readonly ScrollViewer _zona = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(22, 20, 22, 8) };
    Vista? _vista;

    public PanelVentana(Contexto c)
    {
        _c = c;
        Title = "Monitor PC"; Width = 960; Height = 680; MinWidth = 760; MinHeight = 480;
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
        _vista = Secciones[_nav.SelectedIndex] switch
        {
            "Diagnóstico" => new VistaDiagnostico(_c),
            "CPU" => new VistaCpu(_c),
            "Memoria" => new VistaMemoria(_c),
            "GPU" => new VistaGpu(_c),
            "Almacenamiento" => new VistaDiscos(_c),
            "Red" => new VistaRed(_c),
            "Historial" => new VistaHistorial(_c),
            "Ajustes" => new VistaAjustes(_c),
            _ => new VistaResumen(_c),
        };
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