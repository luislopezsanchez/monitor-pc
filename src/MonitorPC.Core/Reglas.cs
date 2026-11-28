namespace MonitorPC.Core;

/// <summary>Un problema detectado, explicado para alguien que no es técnico: qué pasa, con qué datos y qué hacer.</summary>
public sealed record Hallazgo(Nivel Nivel, string Modulo, string Titulo, string Corto, string Que,
    IReadOnlyList<string> Datos, IReadOnlyList<string> Hacer);

/// <summary>Diagnóstico: cruza las lecturas para dar una causa probable, no solo un número.</summary>
/// <summary>Medias de los últimos segundos: los problemas se juzgan por lo que se mantiene, no por un pico.</summary>
/// <param name="Uso">Uso de CPU (20 s).</param>
/// <param name="Ghz">Frecuencia de CPU (20 s).</param>
/// <param name="ActividadDisco">Actividad del disco del sistema (60 s).</param>
public sealed record Medias(double? Uso, double? Ghz, double? ActividadDisco);

public static class Reglas
{
    /// <summary>Lo que el diagnóstico sabe revisar. Se muestra cuando no encuentra nada, para no prometer más de lo que mira.</summary>
    public static readonly string[] Revisa =
    [
        "Refrigeración de la CPU", "Ventiladores parados", "Procesador frenado", "Programas que acaparan la CPU",
        "Memoria casi llena", "Fugas de memoria", "Calor y memoria de la gráfica", "Espacio y calor de los discos",
        "Desgaste y saturación de discos", "Apagados inesperados", "Batería", "Protección de Torvix",
    ];

    /// <param name="tempCpuMedia">Media de los últimos segundos: evita avisar por un pico de un instante.</param>
    public static List<Hallazgo> Evaluar(Instantanea s, Config cfg, double? tempCpuMedia, Medias? m = null)
    {
        var h = new List<Hallazgo>();
        double? tempCpu = tempCpuMedia ?? s.CpuTemp;

        // Ventiladores: CPU caliente y ningún ventilador de la placa gira. Es más grave y más concreto que «refrigeración».
        bool ventParado = tempCpu is double tv && tv >= cfg.TempAdv && s.Ventiladores.Count > 0 && s.Ventiladores.Max(v => v.Rpm) < 200;
        if (ventParado)
            h.Add(new(Nivel.Critico, "cpu", "Los ventiladores no giran y la CPU está caliente", "Ventilador parado",
                $"La CPU está a {tempCpu:0} °C y ningún ventilador de la placa marca vueltas. Puede estar averiado, desconectado o con un perfil de ventilación en silencio.",
                [$"{tempCpu:0} °C", "Ventiladores a 0 rpm"],
                ["Comprueba que el ventilador del procesador gira.", "Revisa el perfil de ventiladores en la BIOS.", "Si está roto, cámbialo cuanto antes."]));

        // CPU: la temperatura se juzga junto con el consumo. Caliente con poco consumo = no disipa bien.
        if (!ventParado && tempCpu is double t && t >= cfg.TempAdv)
        {
            var n = t >= cfg.TempCrit ? Nivel.Critico : Nivel.Advertencia;
            var datos = new List<string> { $"{t:0} °C" };
            if (s.CpuVatios is double w) datos.Add($"{w:0} W");
            if (s.Ventiladores.FirstOrDefault(v => v.Rpm > 0) is { } ven) datos.Add($"Ventilador {ven.Rpm:0} rpm");
            if (s.CpuUso is double u) datos.Add($"Uso {u:0} %");
            bool pocoConsumo = s.CpuVatios is double w2 ? w2 < 90 : s.CpuUso is < 60;
            if (pocoConsumo)
                h.Add(new(n, "cpu", "Refrigeración de la CPU insuficiente", "Refrigeración insuficiente",
                    $"El procesador está a {t:0} °C" + (s.CpuVatios is double w3 ? $" consumiendo solo {w3:0} W" : " con poca carga") +
                    ". Con ese esfuerzo, un equipo sano ronda los 45–60 °C. Cerca de 100 °C el procesador se frena solo y el equipo va más lento.",
                    datos, ["Limpia el polvo del disipador y del ventilador.", "Comprueba que el disipador está bien sujeto a la placa.",
                        "Si tiene más de 3 o 4 años, cambia la pasta térmica."]));
            else
                h.Add(new(n, "cpu", "La CPU está muy caliente bajo carga", "CPU muy caliente",
                    $"El procesador está a {t:0} °C mientras trabaja a fondo. Si se mantiene, se frenará solo para protegerse.",
                    datos, ["Mira qué proceso consume más CPU y ciérralo si no lo necesitas.", "Mejora la ventilación de la caja.",
                        "Si pasa a menudo, el disipador se queda corto para este procesador."]));
        }

        if (s.Gpu is { Temp: double tg } g && tg >= 85)
            h.Add(new(tg >= 92 ? Nivel.Critico : Nivel.Advertencia, "gpu", "La tarjeta gráfica está muy caliente", "GPU muy caliente",
                $"La gráfica está a {tg:0} °C. Por encima de 90 °C baja su rendimiento para protegerse.",
                [$"{tg:0} °C", .. g.VentiladorRpm is double r ? new[] { $"Ventilador {r:0} rpm" } : []],
                ["Limpia el polvo de la gráfica.", "Comprueba que sus ventiladores giran.", "Mejora la entrada de aire de la caja."]));

        if (s.Gpu is { VramUsada: double vu, VramTotal: double vt } && vt > 0 && vu / vt >= 0.95)
            h.Add(new(Nivel.Advertencia, "gpu", "Memoria de la gráfica casi llena", "VRAM casi llena",
                $"Se usa el {100 * vu / vt:0} % de la memoria de la gráfica. Al llenarse, juegos y programas dan tirones.",
                [$"{Util.Tam(vu)} de {Util.Tam(vt)}"], ["Baja la calidad de texturas o la resolución.", "Cierra otros programas que usen la gráfica."]));

        if (s.RamTotal > 0 && s.RamPorc >= 90)
        {
            var top = s.TopRam.FirstOrDefault();
            h.Add(new(s.RamPorc >= 95 ? Nivel.Critico : Nivel.Advertencia, "ram", "Queda poca memoria libre", "Memoria casi llena",
                $"Hay un {s.RamPorc:0} % de memoria en uso. Cuando se llena, Windows usa el disco como memoria y todo va lento.",
                [$"{Util.Tam(s.RamUsada)} de {Util.Tam(s.RamTotal)}", .. top != null ? new[] { $"{top.Nombre}: {Util.Tam(top.Ram)}" } : []],
                ["Cierra los programas o pestañas que no uses.", "Si es habitual, conviene ampliar la memoria."]));
        }

        if (s.VolumenSistema is { } v && v.PorcLibre < cfg.DiscoLibreAdv)
            h.Add(new(v.PorcLibre < cfg.DiscoLibreCrit ? Nivel.Critico : Nivel.Advertencia, "disco", "El disco del sistema se está llenando", "Poco espacio libre",
                $"Quedan {Util.Tam(v.Libre)} en {v.Letra}. Con tan poco espacio Windows no puede actualizarse bien y el disco rinde menos.",
                [$"{Util.Tam(v.Libre)} libres", $"{v.PorcUsado:0} % usado"],
                ["Abre «Liberar espacio» en la configuración de Windows.", "Mueve descargas, vídeos o juegos a otro disco."]));

        foreach (var d in s.Discos)
        {
            string mod = d.EsSistema ? "disco" : "disco2";
            if (d.Temp is double td && td >= cfg.DiscoTempAdv)
                h.Add(new(td >= cfg.DiscoTempCrit ? Nivel.Critico : Nivel.Advertencia, mod, $"Disco caliente: {d.Nombre}", "Disco caliente",
                    $"El disco marca {td:0} °C. A partir de unos 70 °C reduce su velocidad para protegerse y se desgasta antes.",
                    [$"{td:0} °C", d.Bus], ["Mejora el flujo de aire de la caja.", "En discos M.2, valora ponerle un disipador."]));
            if (d.Vida is double vida && vida <= 20)
                h.Add(new(vida <= 5 ? Nivel.Critico : Nivel.Advertencia, mod, $"Disco desgastado: {d.Nombre}", "Disco desgastado",
                    vida <= 5 ? $"Al disco le queda un {vida:0} % de vida útil estimada. Puede fallar sin avisar."
                              : $"Al disco le queda un {vida:0} % de vida útil estimada. Todavía funciona, pero conviene preparar el cambio.",
                    [$"Vida restante {vida:0} %"],
                    vida <= 5 ? ["Haz ya una copia de seguridad de lo importante.", "Sustituye el disco cuanto antes."]
                              : ["Asegúrate de tener copia de seguridad de lo importante.", "Planifica sustituir el disco."]));
        }

        // Disco del sistema saturado: más de un minuto trabajando casi al 100 %.
        if (m?.ActividadDisco is double ad && ad >= 90)
            h.Add(new(Nivel.Advertencia, "disco", "El disco del sistema está saturado", "Disco al 100 %",
                $"El disco {s.VolumenSistema?.Letra ?? "del sistema"} lleva un minuto trabajando al {ad:0} %. Mientras dure, el equipo irá lento al abrir programas y archivos.",
                [$"Actividad {ad:0} %", s.DiscoSistema?.Bus ?? ""],
                ["Mira qué programa lo usa en el Administrador de tareas (pestaña Procesos, columna Disco).",
                 "Espera a que terminen actualizaciones o análisis en curso.", "Si pasa a menudo y el disco es mecánico, un SSD lo soluciona."]));

        // Procesador frenado: con carga trabaja muy por debajo de su velocidad base.
        if (m is { Uso: >= 50, Ghz: double ghz } && s.CpuBaseGhz is double bg && ghz < bg * 0.7)
        {
            bool calor = tempCpu is double tc2 && tc2 >= cfg.TempAdv;
            h.Add(new(calor && tempCpu >= cfg.TempCrit ? Nivel.Critico : Nivel.Advertencia, "cpu", "El procesador se está frenando", "CPU frenada",
                $"Con un {m.Uso:0} % de uso trabaja a {ghz:0.0} GHz, muy por debajo de su velocidad base ({bg:0.0} GHz)." +
                (calor ? " Es por temperatura: se frena para no dañarse." : " Suele deberse al calor, a un plan de energía de ahorro o a un límite de consumo."),
                [$"{ghz:0.0} GHz de {bg:0.0}", $"Uso {m.Uso:0} %", .. tempCpu is double tc3 ? new[] { $"{tc3:0} °C" } : []],
                calor ? ["Limpia el polvo del disipador y del ventilador.", "Revisa la pasta térmica si el equipo tiene años."]
                      : ["Revisa el plan de energía (Configuración → Sistema → Energía) y elige «Equilibrado» o «Máximo rendimiento».",
                         "En portátiles, conecta el cargador.", "Abre el monitor como administrador para ver la temperatura."]));
        }

        // Un programa acapara la CPU durante minutos.
        if (s.CpuSostenida is { } cs)
            h.Add(new(Nivel.Advertencia, "cpu", $"{cs.Nombre} usa mucha CPU sin parar", $"{cs.Nombre} acapara la CPU",
                $"{cs.Nombre} lleva {cs.Minutos} minutos usando alrededor del {cs.Valor:0} % de la CPU. Si no lo estás usando, está gastando energía y frenando el resto.",
                [$"{cs.Valor:0} % de CPU", $"{cs.Minutos} min"],
                ["Si no lo necesitas, ciérralo desde la pestaña CPU (✕).", "Si no sabes qué es, analízalo con tu antivirus."]));

        // Un programa no para de crecer en memoria (posible fuga).
        if (s.MemoriaCreciente is { } mc)
            h.Add(new(Nivel.Advertencia, "ram", $"{mc.Nombre} no para de ocupar memoria", $"{mc.Nombre} crece en memoria",
                $"{mc.Nombre} ha pasado de {Util.Tam(mc.Desde)} a {Util.Tam(mc.Valor)} en {mc.Minutos} minutos. Puede ser normal mientras carga algo grande, pero si sigue creciendo acabará llenando la memoria.",
                [$"{Util.Tam(mc.Desde)} → {Util.Tam(mc.Valor)}", $"{mc.Minutos} min"],
                ["Si no lo necesitas, ciérralo y vuelve a abrirlo.", "Si pasa siempre con el mismo programa, actualízalo."]));

        // Apagados de golpe: uno puede ser un corte de luz; dos o más en una semana ya es un patrón.
        if (s.ApagadosInesperados is int ap && ap >= 2)
            h.Add(new(ap >= 4 ? Nivel.Critico : Nivel.Advertencia, "sis", $"El equipo se apagó de golpe {ap} veces esta semana", "Apagados inesperados",
                $"Windows registró {ap} apagados sin cerrar bien en los últimos 7 días. Suelen deberse a cortes de luz, a la fuente de alimentación o a que el equipo se calienta demasiado.",
                [$"{ap} en 7 días"],
                ["Si coincide con cortes de luz, valora un SAI.", "Revisa la temperatura de la CPU y de la gráfica.", "Si pasa sin motivo claro, que revisen la fuente de alimentación."]));

        if (s.Bateria is int b && s.Enchufado == false && b <= 15)
            h.Add(new(b <= 7 ? Nivel.Critico : Nivel.Advertencia, "bat", "Batería baja", "Batería baja",
                $"Queda un {b} % de batería y el equipo no está enchufado.", [$"{b} %"], ["Conecta el cargador."]));

        if (s.Torvix.Estado == EstadoTorvix.Parado)
            h.Add(new(Nivel.Critico, "tv", "La protección de Torvix está parada", "Torvix parado",
                "Torvix está instalado pero su servicio no está en marcha, así que no se vigilan archivos, web ni memorias USB.",
                ["Servicio detenido", s.Torvix.Version is string tver ? "Versión " + tver : "Instalado"],
                ["Abre Torvix desde la pestaña del escudo y reactiva la protección.", "Si se vuelve a parar sola, reinicia el equipo."]));

        h.Sort((x, y) => y.Nivel.CompareTo(x.Nivel));
        return h;
    }

    public static Nivel Peor(IEnumerable<Hallazgo> h, string? modulo = null)
    {
        var n = Nivel.Normal;
        foreach (var x in h) if ((modulo == null || x.Modulo == modulo) && x.Nivel > n) n = x.Nivel;
        return n;
    }
}
