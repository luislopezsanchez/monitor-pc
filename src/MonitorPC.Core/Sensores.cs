using LibreHardwareMonitor.Hardware;

namespace MonitorPC.Core;

/// <summary>
/// Sensores de hardware (LibreHardwareMonitor). Sin administrador solo se usa la GPU;
/// con administrador se añaden discos y, si existe el controlador, CPU y placa base.
/// Todo valor pasa por validación de rango antes de publicarse.
/// </summary>
public sealed class Sensores : IDisposable
{
    Computer? _pc;
    IHardware? _gpu, _cpu;
    readonly List<IHardware> _placa = [], _discos = [];
    int _cpuVacio, _placaVacia;

    public double? GpuTemp, GpuVatios, GpuRelojNucleo, GpuRelojMemoria, GpuVentilador, GpuCarga, CpuTemp, CpuVatios;
    public List<Ventilador> Ventiladores = [];
    public List<(string Nombre, double? TamGb, double? Temp, double? Vida)> Discos = [];
    public bool CpuConSensores { get; private set; }

    public void Abrir(bool admin, string? nombreGpu)
    {
        if (!admin && nombreGpu == null) return;
        _pc = new Computer
        {
            IsGpuEnabled = nombreGpu != null,
            IsCpuEnabled = admin,
            IsMotherboardEnabled = admin,
            IsStorageEnabled = admin,
        };
        _pc.Open();
        foreach (var h in _pc.Hardware)
        {
            switch (h.HardwareType)
            {
                case HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel:
                    if (_gpu == null && nombreGpu != null && Util.NombresCoinciden(h.Name, nombreGpu)) _gpu = h;
                    break;
                case HardwareType.Cpu: _cpu ??= h; break;
                case HardwareType.Motherboard: _placa.Add(h); break;
                case HardwareType.Storage: _discos.Add(h); break;
            }
        }
    }

    static double? Elegir(IHardware h, SensorType tipo, string? preferido, Func<double?, double?> validar)
    {
        double? primero = null;
        foreach (var s in h.Sensors)
        {
            if (s.SensorType != tipo) continue;
            var v = validar(s.Value);
            if (v == null) continue;
            if (preferido != null && s.Name == preferido) return v;
            primero ??= v;
        }
        return primero;
    }

    /// <summary>GPU, CPU y ventiladores. Barato: se llama cada 2 s.</summary>
    public void Rapido()
    {
        if (_gpu != null)
        {
            _gpu.Update();
            GpuTemp = Elegir(_gpu, SensorType.Temperature, "GPU Core", Util.Temp);
            GpuVatios = Elegir(_gpu, SensorType.Power, "GPU Package", Util.Vatios);
            GpuRelojNucleo = Elegir(_gpu, SensorType.Clock, "GPU Core", Util.Positivo);
            GpuRelojMemoria = Elegir(_gpu, SensorType.Clock, "GPU Memory", Util.Positivo);
            GpuVentilador = Elegir(_gpu, SensorType.Fan, null, Util.Rpm);
            GpuCarga = Elegir(_gpu, SensorType.Load, "GPU Core", Util.Porc);
        }
        if (_cpu != null)
        {
            _cpu.Update();
            CpuTemp = Elegir(_cpu, SensorType.Temperature, "CPU Package", Util.Temp);
            CpuVatios = Elegir(_cpu, SensorType.Power, "CPU Package", Util.Vatios);
            if (CpuTemp != null || CpuVatios != null) { CpuConSensores = true; _cpuVacio = 0; }
            else if (!CpuConSensores && ++_cpuVacio >= 5) _cpu = null; // sin controlador: no insistir
        }
        if (_placa.Count > 0)
        {
            var l = new List<Ventilador>();
            foreach (var p in _placa)
            {
                p.Update();
                foreach (var sub in p.SubHardware)
                {
                    sub.Update();
                    foreach (var s in sub.Sensors)
                        if (s.SensorType == SensorType.Fan && s.Value is > 0 and < 30000) l.Add(new(s.Name, s.Value.Value));
                }
            }
            Ventiladores = l;
            if (l.Count == 0 && ++_placaVacia >= 5) _placa.Clear();
        }
    }

    /// <summary>Temperatura y vida de los discos (SMART). Solo con administrador y con poca frecuencia.</summary>
    public void LeerDiscos()
    {
        var l = new List<(string, double?, double?, double?)>();
        foreach (var h in _discos)
        {
            try
            {
                h.Update();
                double? vida = null, tam = null;
                foreach (var s in h.Sensors)
                {
                    if (s.SensorType == SensorType.Level && s.Name == "Life") vida = Util.Porc(s.Value);
                    if (s.SensorType == SensorType.Data && s.Name == "Total Space") tam = Util.Positivo(s.Value);
                }
                l.Add((h.Name, tam, Elegir(h, SensorType.Temperature, null, Util.Temp), vida));
            }
            catch { }
        }
        Discos = l;
    }

    public bool HayDiscos => _discos.Count > 0;

    public void Dispose()
    {
        try { _pc?.Close(); } catch { }
    }
}
