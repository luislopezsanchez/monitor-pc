using MonitorPC.Core;
using Xunit;

public class PruebasReglas
{
    static Instantanea Sana() => new()
    {
        CpuUso = 20, CpuTemp = 48, CpuVatios = 30, RamTotal = 32e9, RamUsada = 14e9,
        VolumenSistema = new Volumen("C:", "", 500_000_000_000, 200_000_000_000),
    };

    [Fact]
    public void EquipoSanoNoDaHallazgos() => Assert.Empty(Reglas.Evaluar(Sana(), new Config(), 48));

    [Fact]
    public void CalienteConPocoConsumoEsRefrigeracion()
    {
        var s = new Instantanea { CpuUso = 22, CpuTemp = 95, CpuVatios = 57, RamTotal = 32e9, RamUsada = 14e9 };
        var h = Assert.Single(Reglas.Evaluar(s, new Config(), 95));
        Assert.Equal(Nivel.Critico, h.Nivel);
        Assert.Equal("cpu", h.Modulo);
        Assert.Contains("Refrigeración", h.Titulo);
    }

    [Fact]
    public void CalienteAFondoNoCulpaALaRefrigeracion()
    {
        var s = new Instantanea { CpuUso = 100, CpuTemp = 88, CpuVatios = 180, RamTotal = 32e9, RamUsada = 14e9 };
        var h = Assert.Single(Reglas.Evaluar(s, new Config(), 88));
        Assert.DoesNotContain("Refrigeración", h.Titulo);
    }

    [Fact]
    public void UnPicoNoAvisaSiLaMediaEsBaja()
    {
        var s = new Instantanea { CpuUso = 40, CpuTemp = 92, CpuVatios = 60, RamTotal = 32e9, RamUsada = 14e9 };
        Assert.Empty(Reglas.Evaluar(s, new Config(), 61));
    }

    [Fact]
    public void SinSensorDeCpuNoInventaAviso()
    {
        var s = new Instantanea { CpuUso = 99, RamTotal = 32e9, RamUsada = 14e9 };
        Assert.Empty(Reglas.Evaluar(s, new Config(), null));
    }

    static Instantanea Con(Func<Instantanea, Instantanea> f) => f(Sana());

    [Fact]
    public void VentiladorParadoSustituyeAlAvisoDeRefrigeracion()
    {
        var s = new Instantanea { CpuUso = 20, CpuTemp = 90, CpuVatios = 40, RamTotal = 32e9, RamUsada = 14e9, Ventiladores = [new("Fan #1", 0), new("Fan #2", 0)] };
        var h = Assert.Single(Reglas.Evaluar(s, new Config(), 90));
        Assert.Equal("Ventilador parado", h.Corto);
        var conVueltas = new Instantanea { CpuUso = 20, CpuTemp = 90, CpuVatios = 40, RamTotal = 32e9, RamUsada = 14e9, Ventiladores = [new("Fan #1", 1500)] };
        Assert.DoesNotContain(Reglas.Evaluar(conVueltas, new Config(), 90), x => x.Corto == "Ventilador parado");
    }

    [Fact]
    public void ProcesadorFrenadoSoloConCarga()
    {
        var s = new Instantanea { CpuUso = 80, CpuBaseGhz = 2.9, RamTotal = 32e9, RamUsada = 14e9 };
        Assert.Contains(Reglas.Evaluar(s, new Config(), null, new Medias(80, 1.2, null)), x => x.Corto == "CPU frenada");
        Assert.Empty(Reglas.Evaluar(s, new Config(), null, new Medias(10, 1.2, null)));   // en reposo es normal bajar de frecuencia
        Assert.Empty(Reglas.Evaluar(s, new Config(), null, new Medias(80, 4.1, null)));
    }

    [Fact]
    public void DiscoSaturadoSoloSiSeMantiene()
    {
        Assert.Contains(Reglas.Evaluar(Sana(), new Config(), 48, new Medias(20, null, 97)), x => x.Corto == "Disco al 100 %");
        Assert.Empty(Reglas.Evaluar(Sana(), new Config(), 48, new Medias(20, null, 60)));
    }

    [Fact]
    public void ProgramasQueAcaparanOCrecen()
    {
        var s = new Instantanea
        {
            CpuUso = 40, CpuTemp = 48, RamTotal = 32e9, RamUsada = 14e9,
            CpuSostenida = new("minero", 45, 0, 6), MemoriaCreciente = new("navegador", 5e9, 1.2e9, 12),
        };
        var h = Reglas.Evaluar(s, new Config(), 48);
        Assert.Contains(h, x => x.Modulo == "cpu" && x.Titulo.Contains("minero"));
        Assert.Contains(h, x => x.Modulo == "ram" && x.Titulo.Contains("navegador"));
    }

    [Fact]
    public void UnApagadoSueltoNoAvisaPeroVariosSi()
    {
        Assert.Empty(Reglas.Evaluar(new Instantanea { RamTotal = 32e9, RamUsada = 14e9, ApagadosInesperados = 1 }, new Config(), null));
        Assert.Contains(Reglas.Evaluar(new Instantanea { RamTotal = 32e9, RamUsada = 14e9, ApagadosInesperados = 3 }, new Config(), null), x => x.Corto == "Apagados inesperados");
    }

    [Fact]
    public void DiscoDesgastadoAvisaAntesDeQueSeaTarde()
    {
        var d = new Disco(0, "SSD", "NVMe", true, [], null, null, 40, 18);
        var h = Assert.Single(Reglas.Evaluar(new Instantanea { RamTotal = 32e9, RamUsada = 14e9, Discos = [d] }, new Config(), null));
        Assert.Equal(Nivel.Advertencia, h.Nivel);
    }

    [Fact]
    public void TorvixParadoEsUnAvisoPeroNoInstaladoNo()
    {
        var parado = new Instantanea { RamTotal = 32e9, RamUsada = 14e9, Torvix = new(EstadoTorvix.Parado, "0.1.88", null, null) };
        Assert.Equal(Nivel.Critico, Reglas.Peor(Reglas.Evaluar(parado, new Config(), null), "tv"));
        var sin = new Instantanea { RamTotal = 32e9, RamUsada = 14e9 };
        Assert.Empty(Reglas.Evaluar(sin, new Config(), null));
        var activo = new Instantanea { RamTotal = 32e9, RamUsada = 14e9, Torvix = new(EstadoTorvix.Activo, "0.1.88", null, null) };
        Assert.Empty(Reglas.Evaluar(activo, new Config(), null));
    }

    [Fact]
    public void DiscoCasiLlenoYMemoriaLlena()
    {
        var s = new Instantanea
        {
            RamTotal = 32e9, RamUsada = 31e9,
            VolumenSistema = new Volumen("C:", "", 500_000_000_000, 15_000_000_000),
        };
        var h = Reglas.Evaluar(s, new Config(), null);
        Assert.Equal(Nivel.Critico, Reglas.Peor(h, "ram"));
        Assert.Equal(Nivel.Critico, Reglas.Peor(h, "disco"));
        Assert.Equal(Nivel.Normal, Reglas.Peor(h, "cpu"));
    }
}
