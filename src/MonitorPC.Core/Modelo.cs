namespace MonitorPC.Core;

public enum Nivel { Normal, Advertencia, Critico }

/// <summary>Búfer circular de muestras (5 minutos a 1 muestra por segundo). Sin dato = NaN.</summary>
public sealed class Serie(int capacidad = 300)
{
    readonly double[] _d = new double[capacidad];
    readonly object _l = new();
    int _n, _i;

    public int Capacidad => _d.Length;

    public void Add(double? v)
    {
        lock (_l)
        {
            _d[_i] = v ?? double.NaN;
            _i = (_i + 1) % _d.Length;
            if (_n < _d.Length) _n++;
        }
    }

    /// <summary>Copia en orden cronológico (la última muestra al final).</summary>
    public double[] Copia()
    {
        lock (_l)
        {
            var r = new double[_n];
            int ini = (_i - _n + _d.Length) % _d.Length;
            for (int k = 0; k < _n; k++) r[k] = _d[(ini + k) % _d.Length];
            return r;
        }
    }
}

public sealed record Equipo(string Cpu, int Hilos, int BaseMhz, string RamModulos, bool Admin);

public sealed record Volumen(string Letra, string Etiqueta, long Total, long Libre)
{
    public double PorcUsado => Total > 0 ? 100.0 * (Total - Libre) / Total : 0;
    public double PorcLibre => 100 - PorcUsado;
}

public sealed record Disco(int Numero, string Nombre, string Bus, bool EsSistema, IReadOnlyList<Volumen> Volumenes,
    double? Lectura, double? Escritura, double? Temp, double? Vida);

public sealed record Gpu(string Nombre, bool Dedicada, double? Uso, double? VramUsada, double? VramTotal, double? Compartida,
    double? Temp, double? Vatios, double? RelojNucleo, double? RelojMemoria, double? VentiladorRpm,
    IReadOnlyList<KeyValuePair<string, double>> Motores);

/// <summary>Un programa: si tiene varias copias abiertas (p. ej. tres «link») se suman y <see cref="Ids"/> las lista todas.</summary>
public sealed record Proceso(string Nombre, int Id, double Cpu, long Ram)
{
    public int[] Ids { get; init; } = [];
    public int Copias => Math.Max(1, Ids.Length);
}

public sealed record Ventilador(string Nombre, double Rpm);

/// <summary>Algo que se mantiene en el tiempo: un programa, su valor actual, el de partida y cuántos minutos lleva.</summary>
public sealed record Tendencia(string Nombre, double Valor, double Desde, int Minutos);

/// <summary>Estado del equipo en un instante. Todo lo que no se pudo leer es null: nunca 0.</summary>
public sealed class Instantanea
{
    public DateTime Hora { get; init; }
    /// <summary>1 = normal, 2 = administrador, 3 = administrador con controlador de sensores.</summary>
    public int NivelSensores { get; init; } = 1;

    public double? CpuUso { get; init; }
    public IReadOnlyList<double> CpuHilos { get; init; } = [];
    public double? CpuGhz { get; init; }
    public double? CpuTemp { get; init; }
    public double? CpuVatios { get; init; }

    public double RamTotal { get; init; }
    public double RamUsada { get; init; }
    public double? RamCache { get; init; }
    public double? RamComprometida { get; init; }
    public double? RamLimite { get; init; }
    public double RamPorc => RamTotal > 0 ? 100 * RamUsada / RamTotal : 0;

    public Gpu? Gpu { get; init; }
    /// <summary>Fotogramas por segundo de la aplicación en uso. Null si no hay administrador o nada dibuja.</summary>
    public LecturaFps? Fps { get; init; }
    public string MotivoFps => NivelSensores == 1 ? "Requiere ejecutar como administrador" : "Ninguna aplicación está dibujando ahora";
    public IReadOnlyList<Disco> Discos { get; init; } = [];
    public Disco? DiscoSistema => Discos.FirstOrDefault(d => d.EsSistema);
    public Volumen? VolumenSistema { get; init; }

    public double? RedBajada { get; init; }
    public double? RedSubida { get; init; }
    public long RedSesionBajada { get; init; }
    public long RedSesionSubida { get; init; }
    public string? RedAdaptador { get; init; }
    public string? RedIp { get; init; }
    public long? RedEnlaceMbps { get; init; }

    public int? Bateria { get; init; }
    public bool? Enchufado { get; init; }

    public double? CpuBaseGhz { get; init; }
    /// <summary>% del tiempo que el disco del sistema está ocupado.</summary>
    public double? DiscoActividad { get; init; }
    /// <summary>Programa que lleva varios minutos usando mucha CPU (Valor = % medio).</summary>
    public Tendencia? CpuSostenida { get; init; }
    /// <summary>Programa cuya memoria no para de crecer (Desde → Valor, en bytes).</summary>
    public Tendencia? MemoriaCreciente { get; init; }
    /// <summary>Apagados sin cerrar bien en los últimos 7 días. Null si no se pudo leer.</summary>
    public int? ApagadosInesperados { get; init; }

    // Estado de Torvix en este equipo (instalado, en marcha o parado).
    public InfoTorvix Torvix { get; init; } = InfoTorvix.Ninguno;

    public IReadOnlyList<Ventilador> Ventiladores { get; init; } = [];
    public IReadOnlyList<Proceso> TopCpu { get; init; } = [];
    public IReadOnlyList<Proceso> TopRam { get; init; } = [];
    /// <summary>Procesos que más usan la GPU principal (en <see cref="Proceso.Cpu"/> va el % de GPU).</summary>
    public IReadOnlyList<Proceso> TopGpu { get; init; } = [];

    public string MotivoSensorCpu => NivelSensores switch
    {
        1 => "Requiere administrador y controlador de sensores",
        2 => "Requiere el controlador de sensores (no instalado)",
        _ => "Este procesador no expone el dato",
    };
    public string MotivoTempDisco => NivelSensores == 1 ? "Requiere ejecutar como administrador" : "La unidad no expone el dato";
}
