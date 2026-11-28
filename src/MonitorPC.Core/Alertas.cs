namespace MonitorPC.Core;

public sealed record Alerta(DateTime Hora, Nivel Nivel, string Clave, string Titulo, string Detalle);

/// <summary>
/// Reglas de aviso. Una alerta salta cuando la condición se mantiene un tiempo, y no se repite
/// hasta que el valor vuelve a la normalidad durante 5 minutos (o empeora de advertencia a crítico).
/// </summary>
public sealed class Vigilante(Config cfg)
{
    sealed class Est { public Nivel Actual, Avisado; public DateTime Desde; }

    readonly Dictionary<string, Est> _est = [];
    readonly List<Alerta> _recientes = [];
    static readonly TimeSpan Calma = TimeSpan.FromMinutes(5);

    public event Action<Alerta>? Nueva;

    public List<Alerta> Recientes() { lock (_recientes) return [.. _recientes]; }

    public void Evaluar(Instantanea s) => Evaluar(s, s.Hora);

    public void Evaluar(Instantanea s, DateTime ahora)
    {
        Regla("cpu.temp", Util.NivelDe(s.CpuTemp, cfg.TempAdv, cfg.TempCrit), 30, ahora,
            "Temperatura de CPU alta", () => $"{s.CpuTemp:0} °C");
        Regla("gpu.temp", Util.NivelDe(s.Gpu?.Temp, cfg.TempAdv, cfg.TempCrit), 30, ahora,
            "Temperatura de GPU alta", () => $"{s.Gpu?.Temp:0} °C");
        Regla("cpu.uso", s.CpuUso >= 95 ? Nivel.Advertencia : Nivel.Normal, 120, ahora,
            "CPU al límite de forma sostenida", () => $"{s.CpuUso:0} % durante más de 2 minutos");
        Regla("ram", Util.NivelDe(s.RamTotal > 0 ? s.RamPorc : null, 90, 96), 60, ahora,
            "Memoria casi agotada", () => $"{s.RamPorc:0} % en uso");
        Regla("disco.libre", Util.NivelBajo(s.VolumenSistema?.PorcLibre, cfg.DiscoLibreAdv, cfg.DiscoLibreCrit), 10, ahora,
            "Poco espacio en el disco del sistema", () => $"Quedan {Util.Tam(s.VolumenSistema!.Libre)} en {s.VolumenSistema.Letra}");
        foreach (var d in s.Discos)
            Regla("disco.temp." + d.Numero, Util.NivelDe(d.Temp, cfg.DiscoTempAdv, cfg.DiscoTempCrit), 60, ahora,
                "Temperatura de disco alta", () => $"{d.Nombre}: {d.Temp:0} °C");
    }

    void Regla(string clave, Nivel nivel, int sostenidoSeg, DateTime ahora, string titulo, Func<string> detalle)
    {
        if (!_est.TryGetValue(clave, out var e)) _est[clave] = e = new Est { Desde = ahora };
        if (nivel != e.Actual) { e.Actual = nivel; e.Desde = ahora; }
        if (nivel == Nivel.Normal)
        {
            if (ahora - e.Desde >= Calma) e.Avisado = Nivel.Normal;
            return;
        }
        if (nivel <= e.Avisado || (ahora - e.Desde).TotalSeconds < sostenidoSeg) return;
        e.Avisado = nivel;
        var a = new Alerta(ahora, nivel, clave, titulo, detalle());
        lock (_recientes)
        {
            _recientes.Insert(0, a);
            if (_recientes.Count > 50) _recientes.RemoveAt(_recientes.Count - 1);
        }
        try { Nueva?.Invoke(a); } catch { }
    }
}
