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
