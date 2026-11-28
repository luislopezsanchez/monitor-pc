using System.Globalization;
using MonitorPC.Core;

namespace MonitorPC.Pruebas;

public class SerieTests
{
    [Fact]
    public void Conserva_orden_y_descarta_lo_antiguo()
    {
        var s = new Serie(3);
        foreach (var v in new double[] { 1, 2, 3, 4, 5 }) s.Add(v);
        Assert.Equal([3, 4, 5], s.Copia());
    }

    [Fact]
    public void Sin_dato_es_NaN_no_cero()
    {
        var s = new Serie(3);
        s.Add(null);
        Assert.True(double.IsNaN(s.Copia()[0]));
    }
}

public class UtilTests
{
    [Theory]
    [InlineData(0.0, false)]     // el cero falso de un sensor sin acceso
    [InlineData(-5.0, false)]
    [InlineData(48.0, true)]
    [InlineData(300.0, false)]
    public void Temperatura_fuera_de_rango_es_sin_dato(double v, bool valido) =>
        Assert.Equal(valido, Util.Temp(v) != null);

    [Fact]
    public void Vatios_cero_es_sin_dato() => Assert.Null(Util.Vatios(0));

    [Fact]
    public void Porcentaje_se_topa_a_100() => Assert.Equal(100, Util.Porc(113.8));

    [Theory]
    [InlineData("2 C:", 2)]
    [InlineData("1 E: F:", 1)]
    [InlineData("12", 12)]
    public void Numero_de_disco(string instancia, int esperado) => Assert.Equal(esperado, Util.NumeroDisco(instancia));

    [Fact]
    public void Total_no_es_un_disco() => Assert.Null(Util.NumeroDisco("_Total"));

    [Fact]
    public void Orden_de_hilos_numerico() => Assert.True(Util.OrdenHilo("0,2") < Util.OrdenHilo("0,10"));

    [Fact]
    public void Niveles()
    {
        Assert.Equal(Nivel.Normal, Util.NivelDe(69, 70, 90));
        Assert.Equal(Nivel.Advertencia, Util.NivelDe(70, 70, 90));
        Assert.Equal(Nivel.Critico, Util.NivelDe(95, 70, 90));
        Assert.Equal(Nivel.Normal, Util.NivelDe(null, 70, 90));
        Assert.Equal(Nivel.Critico, Util.NivelBajo(4, 10, 5));
    }

    [Fact]
    public void Nombres_de_disco_coinciden_aunque_cambie_el_formato()
    {
        Assert.True(Util.NombresCoinciden("KINGSTON SNV2S500G", "Kingston  SNV2S500G"));
        Assert.False(Util.NombresCoinciden("TOSHIBA MQ04ABB400", "ADATA HD710 PRO"));
    }

    [Fact]
    public void Formatos()
    {
        CultureInfo.CurrentCulture = new CultureInfo("es-ES");
        Assert.Equal("23,1 GB", Util.Tam(23.1 * 1073741824));
        Assert.Equal("1,5 MB/s", Util.Velocidad(1.5 * 1048576));
        Assert.Equal("0 KB/s", Util.Velocidad(10));
    }
}

public class VigilanteTests
{
    static Instantanea Con(double? tempCpu, DateTime h) => new() { Hora = h, CpuTemp = tempCpu, RamTotal = 100, RamUsada = 10 };

    [Fact]
    public void No_avisa_por_un_pico_corto()
    {
        var v = new Vigilante(new Config());
        var t = new DateTime(2026, 1, 1, 10, 0, 0);
        v.Evaluar(Con(90, t));
        v.Evaluar(Con(90, t.AddSeconds(10)));
        v.Evaluar(Con(50, t.AddSeconds(11)));
        Assert.Empty(v.Recientes());
    }

    [Fact]
    public void Avisa_una_vez_si_se_mantiene_y_no_repite()
    {
        var v = new Vigilante(new Config());
        var t = new DateTime(2026, 1, 1, 10, 0, 0);
        for (int i = 0; i <= 600; i++) v.Evaluar(Con(80, t.AddSeconds(i)));
        var a = Assert.Single(v.Recientes());
        Assert.Equal(Nivel.Advertencia, a.Nivel);
    }

    [Fact]
    public void Escala_de_advertencia_a_critico()
    {
        var v = new Vigilante(new Config());
        var t = new DateTime(2026, 1, 1, 10, 0, 0);
        for (int i = 0; i <= 40; i++) v.Evaluar(Con(80, t.AddSeconds(i)));
        for (int i = 41; i <= 80; i++) v.Evaluar(Con(92, t.AddSeconds(i)));
        Assert.Equal([Nivel.Critico, Nivel.Advertencia], v.Recientes().Select(a => a.Nivel));
    }

    [Fact]
    public void Vuelve_a_avisar_solo_tras_cinco_minutos_de_calma()
    {
        var v = new Vigilante(new Config());
        var t = new DateTime(2026, 1, 1, 10, 0, 0);
        int s = 0;
        for (; s <= 40; s++) v.Evaluar(Con(80, t.AddSeconds(s)));
        for (; s <= 100; s++) v.Evaluar(Con(50, t.AddSeconds(s)));   // calma corta
        for (; s <= 140; s++) v.Evaluar(Con(80, t.AddSeconds(s)));
        Assert.Single(v.Recientes());
        for (; s <= 500; s++) v.Evaluar(Con(50, t.AddSeconds(s)));   // calma larga
        for (; s <= 540; s++) v.Evaluar(Con(80, t.AddSeconds(s)));
        Assert.Equal(2, v.Recientes().Count);
    }

    [Fact]
    public void Sensor_ausente_nunca_avisa()
    {
        var v = new Vigilante(new Config());
        var t = new DateTime(2026, 1, 1, 10, 0, 0);
        for (int i = 0; i <= 600; i++) v.Evaluar(Con(null, t.AddSeconds(i)));
        Assert.Empty(v.Recientes());
    }
}

public class ConfigTests
{
    [Fact]
    public void Guarda_y_recupera()
    {
        string dir = Path.Combine(Path.GetTempPath(), "monitorpc-" + Guid.NewGuid().ToString("N"));
        try
        {
            var c = Config.Cargar(dir);
            c.X = 123; c.Horizontal = true; c.Ocultos.Add("gpu");
            c.Guardar();
            var d = Config.Cargar(dir);
            Assert.Equal(123, d.X);
            Assert.True(d.Horizontal);
            Assert.Contains("gpu", d.Ocultos);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void Archivo_danado_no_impide_arrancar()
    {
        string dir = Path.Combine(Path.GetTempPath(), "monitorpc-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            File.WriteAllText(Path.Combine(dir, "config.json"), "{ esto no es json");
            Assert.Equal(0.9, Config.Cargar(dir).Opacidad);
        }
        finally { Directory.Delete(dir, true); }
    }
}

public class HistorialTests
{
    [Fact]
    public void Guarda_un_promedio_por_minuto()
    {
        string ruta = Path.Combine(Path.GetTempPath(), "monitorpc-" + Guid.NewGuid().ToString("N"), "h.db");
        var t = DateTime.Now.Date.AddHours(1);
        try
        {
            using (var h = new Historial(ruta))
            {
                h.Agregar(new Instantanea { Hora = t, CpuUso = 10, RamTotal = 100, RamUsada = 50 });
                h.Agregar(new Instantanea { Hora = t.AddSeconds(1), CpuUso = 30, RamTotal = 100, RamUsada = 50 });
                h.Agregar(new Instantanea { Hora = t.AddMinutes(1), CpuUso = 80, RamTotal = 100, RamUsada = 50 });
                var filas = h.Leer(t.AddMinutes(-1));
                var f = Assert.Single(filas);            // el segundo minuto aún está abierto
                Assert.Equal(20, f.V[0]);                // promedio de CPU
                Assert.Null(f.V[4]);                     // sin temperatura de CPU: nulo, no cero
            }
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        }
        finally { try { Directory.Delete(Path.GetDirectoryName(ruta)!, true); } catch { } }
    }
}

/// <summary>Prueba real contra este equipo: el motor arranca y entrega datos coherentes.</summary>
public class MotorTests
{
    [Fact]
    public void Entrega_muestras_coherentes()
    {
        using var m = new Motor();
        var muestras = new List<Instantanea>();
        using var listo = new ManualResetEventSlim();
        m.Muestra += s => { lock (muestras) { muestras.Add(s); if (muestras.Count >= 3) listo.Set(); } };
        m.Iniciar();
        Assert.True(listo.Wait(TimeSpan.FromSeconds(15)), "El motor no entregó 3 muestras");

        Instantanea u;
        lock (muestras) u = muestras[^1];
        Assert.InRange(u.CpuUso ?? -1, 0, 100);
        Assert.Equal(Environment.ProcessorCount, u.CpuHilos.Count);
        Assert.All(u.CpuHilos, h => Assert.InRange(h, 0, 100));
        Assert.True(u.RamTotal > 0 && u.RamUsada > 0 && u.RamUsada <= u.RamTotal);
        Assert.NotNull(u.VolumenSistema);
        Assert.Contains(u.Discos, d => d.EsSistema);
        Assert.True(u.RedBajada is null or >= 0);
        if (u.Gpu is { } g)
        {
            Assert.InRange(g.Uso ?? 0, 0, 100);
            if (g.VramTotal != null) Assert.True(g.VramUsada <= g.VramTotal);
            if (g.Temp != null) Assert.InRange(g.Temp.Value, 1, 125);
        }
        if (u.CpuTemp != null) Assert.InRange(u.CpuTemp.Value, 1, 125);
        Assert.NotEqual(0, u.CpuVatios);   // nunca un cero falso
    }
}
