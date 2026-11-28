using Microsoft.Data.Sqlite;

namespace MonitorPC.Core;

/// <summary>Historial local: un punto por minuto (promedio), 30 días. Nada sale del equipo.</summary>
public sealed class Historial : IDisposable
{
    public static readonly string[] Columnas = ["cpu", "ram", "gpu", "vram", "tcpu", "tgpu", "tdisco", "bajada", "subida"];

    readonly SqliteConnection _c;
    readonly object _l = new();
    readonly double[] _suma = new double[Columnas.Length];
    readonly int[] _cnt = new int[Columnas.Length];
    long _minuto = -1;

    public static string RutaPorDefecto => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MonitorPC", "historial.db");

    public Historial(string ruta)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        _c = new SqliteConnection($"Data Source={ruta}");
        _c.Open();
        Ejecutar($"create table if not exists minuto (t integer primary key, {string.Join(", ", Columnas.Select(c => c + " real"))})");
        Ejecutar($"delete from minuto where t < {DateTimeOffset.Now.AddDays(-30).ToUnixTimeSeconds()}");
    }

    void Ejecutar(string sql) { using var k = _c.CreateCommand(); k.CommandText = sql; k.ExecuteNonQuery(); }

    public void Agregar(Instantanea s)
    {
        lock (_l)
        {
            long m = s.Hora.Ticks / TimeSpan.TicksPerMinute;
            if (m != _minuto) { Volcar(); _minuto = m; }
            var g = s.Gpu;
            double?[] v =
            [
                s.CpuUso, s.RamTotal > 0 ? s.RamPorc : null, g?.Uso,
                g is { VramTotal: > 0, VramUsada: not null } ? 100 * g.VramUsada / g.VramTotal : null,
                s.CpuTemp, g?.Temp, s.DiscoSistema?.Temp, s.RedBajada, s.RedSubida,
            ];
            for (int i = 0; i < v.Length; i++)
                if (v[i] is double d && !double.IsNaN(d)) { _suma[i] += d; _cnt[i]++; }
        }
    }

    void Volcar()
    {
        if (_minuto < 0 || _cnt.All(c => c == 0)) return;
        using var k = _c.CreateCommand();
        k.CommandText = $"insert or replace into minuto values ($t, {string.Join(", ", Columnas.Select((_, i) => "$v" + i))})";
        var hora = new DateTime(_minuto * TimeSpan.TicksPerMinute, DateTimeKind.Local);
        k.Parameters.AddWithValue("$t", new DateTimeOffset(hora).ToUnixTimeSeconds());
        for (int i = 0; i < Columnas.Length; i++)
            k.Parameters.AddWithValue("$v" + i, _cnt[i] > 0 ? _suma[i] / _cnt[i] : DBNull.Value);
        k.ExecuteNonQuery();
        Array.Clear(_suma); Array.Clear(_cnt);
    }

    public List<(DateTime Hora, double?[] V)> Leer(DateTime desde)
    {
        var r = new List<(DateTime, double?[])>();
        lock (_l)
        {
            using var k = _c.CreateCommand();
            k.CommandText = "select * from minuto where t >= $d order by t";
            k.Parameters.AddWithValue("$d", new DateTimeOffset(desde).ToUnixTimeSeconds());
            using var rd = k.ExecuteReader();
            while (rd.Read())
            {
                var v = new double?[Columnas.Length];
                for (int i = 0; i < v.Length; i++) v[i] = rd.IsDBNull(i + 1) ? null : rd.GetDouble(i + 1);
                r.Add((DateTimeOffset.FromUnixTimeSeconds(rd.GetInt64(0)).LocalDateTime, v));
            }
        }
        return r;
    }

    public void Dispose()
    {
        lock (_l) { try { Volcar(); } catch { } _c.Dispose(); }
    }
}
