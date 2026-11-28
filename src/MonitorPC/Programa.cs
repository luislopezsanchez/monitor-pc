using System.Diagnostics;
using System.IO;
using System.Windows.Threading;
using SD = System.Drawing;
using WF = System.Windows.Forms;

namespace MonitorPC;

/// <summary>Piezas compartidas: un solo motor para el widget y el panel.</summary>
sealed class Contexto
{
    public readonly Application App;
    public readonly Config Config;
    public readonly Motor Motor = new();
    public readonly Vigilante Vigilante;
    public readonly Historial? Historial;
    public readonly Widget Widget;
    public readonly WF.NotifyIcon Bandeja;
    public PanelVentana? Panel;
    readonly bool _temporal;
    int _errHist, _muestras;

    public Contexto(Application app, string? carpetaConfig)
    {
        App = app;
        _temporal = carpetaConfig != null;
        Config.Error = Programa.Registrar;
        Motor.Traza = Programa.Anotar;
        Config = Config.Cargar(carpetaConfig);
        Vigilante = new Vigilante(Config);
        try { Historial = new Historial(Historial.RutaPorDefecto); } catch (Exception e) { Programa.Registrar(e); }

        Widget = new Widget(this);
        Bandeja = CrearBandeja();

        Motor.Muestra += s =>
        {
            if (++_muestras is 5 or 75) Programa.Anotar($"muestra {_muestras}: historial={(Historial != null)} activo={Config.Historial}");
            Vigilante.Evaluar(s);
            if (Config.Historial)
                try { Historial?.Agregar(s); }
                catch (Exception e) { if (_errHist++ < 3) Programa.Registrar(e); }
            App.Dispatcher.BeginInvoke(DispatcherPriority.Background, () => { Widget.Actualizar(s); Panel?.Actualizar(s); });
        };
        Vigilante.Nueva += a => App.Dispatcher.BeginInvoke(() =>
        {
            if (Config.Avisos) Bandeja.ShowBalloonTip(6000, a.Titulo, a.Detalle, a.Nivel == Nivel.Critico ? WF.ToolTipIcon.Error : WF.ToolTipIcon.Warning);
        });
        Motor.Iniciar();
        Widget.Show();
    }

    WF.NotifyIcon CrearBandeja()
    {
        using var bmp = new SD.Bitmap(32, 32);
        using (var g = SD.Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SD.Drawing2D.SmoothingMode.AntiAlias;
            using var pista = new SD.Pen(SD.Color.FromArgb(70, 80, 95), 5);
            using var pen = new SD.Pen(SD.Color.FromArgb(61, 214, 198), 5) { StartCap = SD.Drawing2D.LineCap.Round, EndCap = SD.Drawing2D.LineCap.Round };
            g.DrawEllipse(pista, 4, 4, 24, 24);
            g.DrawArc(pen, 4, 4, 24, 24, -90, 250);
        }
        var menu = new WF.ContextMenuStrip();
        menu.Items.Add("Mostrar u ocultar el widget", null, (_, _) => { if (Widget.IsVisible) Widget.Hide(); else Widget.Show(); });
        menu.Items.Add("Abrir panel", null, (_, _) => AbrirPanel("Resumen"));
        menu.Items.Add(new WF.ToolStripSeparator());
        menu.Items.Add("Salir", null, (_, _) => Salir());
        var n = new WF.NotifyIcon { Icon = SD.Icon.FromHandle(bmp.GetHicon()), Text = "Monitor PC", Visible = true, ContextMenuStrip = menu };
        n.MouseClick += (_, e) => { if (e.Button == WF.MouseButtons.Left) AbrirPanel("Resumen"); };
        return n;
    }

    /// <summary>Abre el panel en una sección. Acepta el nombre de la sección o la clave de un módulo del widget.</summary>
    public void AbrirPanel(string seccion)
    {
        seccion = seccion switch { "cpu" => "CPU", "ram" => "Memoria", "gpu" => "GPU", "disco" => "Almacenamiento", "red" => "Red", "bat" => "Resumen", "diag" => "Diagnóstico", _ => seccion };
        if (Panel == null) { Panel = new PanelVentana(this); Panel.Show(); }
        if (Panel.WindowState == WindowState.Minimized) Panel.WindowState = WindowState.Normal;
        Panel.Ir(seccion);
        Panel.Activate();
    }

    /// <summary>Diagnóstico de una muestra. La temperatura de CPU se promedia 10 s para no avisar por un pico.</summary>
    public List<Hallazgo> Diagnosticar(Instantanea s)
    {
        var t = Motor.STempCpu.Copia();
        double suma = 0; int n = 0;
        for (int i = Math.Max(0, t.Length - 10); i < t.Length; i++) if (!double.IsNaN(t[i])) { suma += t[i]; n++; }
        return Reglas.Evaluar(s, Config, n > 0 ? suma / n : null);
    }

    public void AplicarConfig()
    {
        if (!_temporal) Config.Guardar();
        Widget.AplicarConfig();
    }

    public void ReiniciarComoAdmin()
    {
        try
        {
            Process.Start(new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = true, Verb = "runas", Arguments = "--relevo" });
            Salir();
        }
        catch { } // el usuario canceló la confirmación de Windows
    }

    public void Salir()
    {
        Bandeja.Visible = false;
        Bandeja.Dispose();
        Motor.Dispose();
        Historial?.Dispose();
        App.Shutdown();
    }
}

static class Programa
{
    [STAThread]
    static void Main(string[] args)
    {
        using var mutex = new Mutex(false, "MonitorPC.Instancia.Unica");
        bool admin = new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent())
            .IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
        // Órdenes sueltas (instalador y pruebas): hacen su tarea y salen sin abrir el widget.
        if (args.Contains("--quitar-tarea")) { Inicio.QuitarTarea(admin); return; }
        int io = Array.IndexOf(args, "--inicio");
        if (io >= 0 && io + 1 < args.Length) { Inicio.Poner(args[io + 1] == "si", admin); return; }
        if (args.Contains("--salir"))
        {
            // Lo usa el instalador: pide a la instancia abierta que se cierre y espera a que lo haga.
            try
            {
                if (EventWaitHandle.TryOpenExisting(Senal, out var ev)) { ev.Set(); ev.Dispose(); }
                try { if (mutex.WaitOne(8000)) mutex.ReleaseMutex(); } catch (AbandonedMutexException) { mutex.ReleaseMutex(); }
                if (args.Contains("--quitar-inicio")) Inicio.Poner(false, admin);
            }
            catch (Exception e) { Registrar(e); }
            return;
        }
        bool mio;
        try { mio = mutex.WaitOne(args.Contains("--relevo") ? 8000 : 0); }
        catch (AbandonedMutexException) { mio = true; }
        if (!mio) return; // ya hay una instancia
        using var salir = CrearSenal();

        try
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
#pragma warning disable WPF0001
            app.ThemeMode = ThemeMode.Dark;
#pragma warning restore WPF0001
            app.DispatcherUnhandledException += (_, e) => { Registrar(e.Exception); e.Handled = true; };

            int ic = Array.IndexOf(args, "--captura");
            string? dirCaptura = ic >= 0 && ic + 1 < args.Length ? args[ic + 1] : null;
            string? temporal = null;
            if (dirCaptura != null)
            {
                temporal = Path.Combine(Path.GetTempPath(), "monitorpc-captura");
                if (Directory.Exists(temporal)) Directory.Delete(temporal, true);
            }
            Anotar($"inicio v{typeof(Programa).Assembly.GetName().Version} admin={admin} args={string.Join(" ", args)} datos={Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)}");
            var ctx = new Contexto(app, temporal);
            if (salir != null)
                ThreadPool.RegisterWaitForSingleObject(salir, (_, _) => app.Dispatcher.BeginInvoke(ctx.Salir), null, -1, true);
            if (dirCaptura != null) _ = Capturar(ctx, dirCaptura);
            else if (args.Contains("--panel")) ctx.AbrirPanel("Resumen");
            app.Run();
        }
        catch (Exception e) { Registrar(e); }
        finally { mutex.ReleaseMutex(); }
    }

    const string Senal = "MonitorPC.Salir";

    /// <summary>Señal de cierre. Se permite al propio usuario aunque esta instancia corra como administrador.</summary>
    static EventWaitHandle? CrearSenal()
    {
        try
        {
            var seg = new System.Security.AccessControl.EventWaitHandleSecurity();
            seg.AddAccessRule(new(System.Security.Principal.WindowsIdentity.GetCurrent().User!,
                System.Security.AccessControl.EventWaitHandleRights.FullControl, System.Security.AccessControl.AccessControlType.Allow));
            return EventWaitHandleAcl.Create(false, EventResetMode.AutoReset, Senal, out _, seg);
        }
        catch (Exception e) { Registrar(e); return null; }
    }

    public static void Anotar(string linea)
    {
        try
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MonitorPC");
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, "errores.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {linea}\n");
        }
        catch { }
    }

    public static void Registrar(Exception e)
    {
        try
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MonitorPC");
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, "errores.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {e}\n\n");
        }
        catch { }
    }

    /// <summary>Modo de verificación: fotografía el widget y cada sección del panel con datos reales y sale.</summary>
    static async Task Capturar(Contexto ctx, string dir)
    {
        try
        {
            Directory.CreateDirectory(dir);
            // Espera a la primera muestra (como administrador los sensores tardan más en abrirse).
            for (int i = 0; i < 40 && ctx.Motor.Ultima == null; i++) await Task.Delay(500);
            await Task.Delay(3000);
            Foto(ctx.Widget, Path.Combine(dir, "widget.png"));
            foreach (var s in PanelVentana.Secciones)
            {
                ctx.AbrirPanel(s);
                await Task.Delay(s is "CPU" or "Memoria" ? 4500 : 2200);
                Foto(ctx.Panel!, Path.Combine(dir, $"panel-{s}.png"));
            }
            ctx.Panel!.Close();
            foreach (var k in new[] { "cpu", "ram", "gpu", "disco", "red" })
            {
                ctx.Widget.Pestana(k);
                await Task.Delay(k is "cpu" or "ram" ? 4500 : 1500);
                Foto(ctx.Widget, Path.Combine(dir, $"widget-{k}.png"));
            }
        }
        catch (Exception e) { Registrar(e); }
        ctx.Salir();
    }

    static void Foto(Window w, string ruta)
    {
        var p = w.PointToScreen(new Point(0, 0));
        var dpi = VisualTreeHelper.GetDpi(w);
        var fe = (FrameworkElement)w.Content;
        int an = (int)(fe.ActualWidth * dpi.DpiScaleX), al = (int)(fe.ActualHeight * dpi.DpiScaleY);
        using var bmp = new SD.Bitmap(an, al);
        using (var g = SD.Graphics.FromImage(bmp)) g.CopyFromScreen((int)p.X, (int)p.Y, 0, 0, new SD.Size(an, al));
        bmp.Save(ruta, SD.Imaging.ImageFormat.Png);
    }
}
