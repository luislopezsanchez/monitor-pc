// Comprueba la lectura de FPS (exige administrador). Uso: PruebaFps.exe <archivo-de-salida>
using System.Diagnostics;
using MonitorPC.Core;

var sal = new List<string>();
using var fps = new Fps();
bool ok = fps.Abrir();
sal.Add($"Sesión abierta: {ok}");
for (int i = 0; ok && i < 6; i++)
{
    Thread.Sleep(1000);
    var l = fps.Leer();
    sal.Add($"{i}: elegido = {(l == null ? "ninguno" : $"{l.App} {l.Fps:0.0} FPS, pantalla completa {l.PantallaCompleta}")}");
    foreach (var (pid, n) in fps.Cuentas.OrderByDescending(k => k.Value).Take(5))
    {
        string nom = "?";
        try { using var p = Process.GetProcessById(pid); nom = p.ProcessName; } catch { }
        sal.Add($"     {nom} ({pid}): {n}");
    }
}
File.WriteAllLines(args.Length > 0 ? args[0] : "fps.txt", sal);
