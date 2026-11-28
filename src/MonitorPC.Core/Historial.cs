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
    // Tráfico de red por día: se acumula en memoria y se vuelca cada minuto.
    double _redB, _redS;
    string? _redDia;

    public static string RutaPorDefecto => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MonitorPC", "historial.db");

    public Historial(string ruta)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        _c = new SqliteConnection($"Data Source={ruta}");
        _c.Open();
        Ejecutar($"create table if not exists minuto (t integer primary key, {string.Join(", ", Columnas.Select(c => c + " real"))})");
        Ejecutar($"delete from minuto where t < {DateTimeOffset.Now.AddDays(-30).ToUnixTimeSeconds()}");
        Ejecutar("create table if not exists red_dia (dia text primary key, bajada real, subida real)");
        // Días anteriores a esta tabla: se estiman con el historial por minuto (media por segundo × 60).
        Ejecutar("insert or ignore into red_dia select date(t, 'unixepoch', 'localtime'), sum(bajada) * 60, sum(subida) * 60 from minuto where bajada is not null group by 1");
        Ejecutar($"delete from red_dia where dia < '{DateTime.Now.AddDays(-60):yyyy-MM-dd}'");
    }

    void Ejecutar(string sql) { using var k = _c.CreateCommand(); k.CommandText = sql; k.ExecuteNonQuery(); }

    public void Agregar(Instantanea s)
    {
        lock (_l)
        {
            long m = s.Hora.Ticks / TimeSpan.TicksPerMinute;
            if (m != _minuto) { Volcar(); _minuto = m; }
            string dia = s.Hora.ToString("yyyy-MM-dd");
            if (_redDia != dia) { VolcarRed(); _redDia = dia; }
            _redB += s.RedBajada ?? 0; _redS += s.RedSubida ?? 0;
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

    void VolcarRed()
    {
        if (_redDia == null || (_redB == 0 && _redS == 0)) return;
        using var k = _c.CreateCommand();
        k.CommandText = "insert into red_dia values ($d, $b, $s) on conflict(dia) do update set bajada = bajada + excluded.bajada, subida = subida + excluded.subida";
        k.Parameters.AddWithValue("$d", _redDia); k.Parameters.AddWithValue("$b", _redB); k.Parameters.AddWithValue("$s", _redS);
        k.ExecuteNonQuery();
        _redB = _redS = 0;
    }

    /// <summary>Bytes recibidos y enviados por día en los últimos <paramref name="dias"/> días (hoy incluido). Null = sin datos ese día.</summary>
    public List<(DateTime Dia, double? Bajada, double? Subida)> RedPorDia(int dias)
    {
        var datos = new Dictionary<string, (double, double)>();
        lock (_l)
        {
            using var k = _c.CreateCommand();
            k.CommandText = "select dia, bajada, subida from red_dia where dia >= $d";
            k.Parameters.AddWithValue("$d", DateTime.Today.AddDays(1 - dias).ToString("yyyy-MM-dd"));
            using var rd = k.ExecuteReader();
            while (rd.Read()) datos[rd.GetString(0)] = (rd.GetDouble(1), rd.GetDouble(2));
            if (_redDia != null && (_redB > 0 || _redS > 0))
            {
                datos.TryGetValue(_redDia, out var p);
                datos[_redDia] = (p.Item1 + _redB, p.Item2 + _redS);
            }
        }
        var r = new List<(DateTime, double?, double?)>();
        for (int i = dias - 1; i >= 0; i--)
        {
            var d = DateTime.Today.AddDays(-i);
            r.Add(datos.TryGetValue(d.ToString("yyyy-MM-dd"), out var v) ? (d, v.Item1, v.Item2) : (d, null, null));
        }
        return r;
    }

    /// <summary>Ritmo medio (bytes/s) de descarga y subida en los últimos <paramref name="minutos"/> minutos guardados.</summary>
    public (double Bajada, double Subida)? Ritmo(int minutos)
    {
        lock (_l)
        {
            using var k = _c.CreateCommand();
            k.CommandText = "select avg(bajada), avg(subida), count(*) from minuto where t >= $d and bajada is not null";
            k.Parameters.AddWithValue("$d", DateTimeOffset.Now.AddMinutes(-minutos).ToUnixTimeSeconds());
            using var rd = k.ExecuteReader();
            if (!rd.Read() || rd.GetInt32(2) < Math.Min(15, minutos)) return null;
            return (rd.GetDouble(0), rd.IsDBNull(1) ? 0 : rd.GetDouble(1));
        }
    }
    void Volcar()
    {
        VolcarRed();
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
