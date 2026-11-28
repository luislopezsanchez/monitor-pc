# Monitor PC

Widget de escritorio para Windows que vigila tu equipo en tiempo real y **te explica qué pasa** cuando algo va mal:
CPU, memoria, tarjeta gráfica, discos y red en una barra pequeña que se despliega cuando quieres más detalle.

Hecho por **Luis López Sánchez**. Licencia MIT.

![Barra con un aviso de refrigeración](docs/img/barra.png)

- Windows 10 y 11 (64 bits). Funciona en cualquier equipo: lo que no existe (batería, GPU dedicada, sensores…) se oculta solo.
- Escrito en C# / .NET 10 con WPF. Una sola ventana, sin servicios y sin enviar datos a ningún sitio.
- Consume alrededor del 0,3–0,5 % de CPU.

---

## Instalar

1. Descarga `MonitorPC-<versión>.msi` desde la sección **Releases** del repositorio, o genéralo tú mismo (ver [Compilar](#compilar)).
2. Haz doble clic. Se instala **solo para tu usuario**: no pide permisos de administrador.
3. Se abre al terminar. Para desinstalar: Configuración de Windows → Aplicaciones → Monitor PC.

> El instalador no está firmado, así que Windows puede avisar de «editor desconocido». Pulsa «Más información» → «Ejecutar de todas formas».

---

## Cómo se usa

### La barra (lo que ves siempre)

| Elemento | Qué es | Al hacer clic |
| :--- | :--- | :--- |
| **Escudo de la izquierda** | El estado de [Torvix](#el-escudo-de-torvix) en este equipo. | Abre la pestaña de **Torvix** |
| **CPU / RAM / GPU / DISCO / RED** | Uso actual de cada recurso, con una línea fina animada debajo. En CPU y GPU, junto al uso va la temperatura (en ámbar o rojo si es alta); el disco es el uso del disco del sistema; la red es la velocidad de descarga. | Despliega esa pestaña |
| **⌄** (botón de la derecha) | Despliega o recoge el detalle. | — |
| **BATERÍA** | Solo aparece en portátiles. | — |

En la imagen de arriba la CPU está caliente: su valor se pone en ámbar y la franja inferior lo avisa.

Puedes **arrastrar** el widget desde cualquier punto. Se queda dentro de la pantalla en la que lo sueltas y recuerda su posición.

### La franja de aviso

Cuando hay un problema, aparece una franja bajo la barra con el más grave: `▲ Refrigeración insuficiente · 93 °C · 36 W · Qué hacer ›`.
Ámbar es un aviso y rojo es crítico. **Pulsa la franja** para abrir el Diagnóstico. Desaparece sola cuando el problema se resuelve.

Si el programa corre sin administrador, la franja avisa de que no se leen las temperaturas: `Sin administrador · Activar ›`.
Pulsa **Activar** para reiniciarlo con permisos.

### El widget desplegado

Pulsa **⌄** o cualquier valor de la barra. El ancho no cambia: lo que no cabe se recorta con «…».

Arriba hay cinco pestañas (CPU, RAM, GPU, DISCO, RED). Todas tienen la misma estructura: una línea con el modelo del
componente, cuatro datos clave, un gráfico de los últimos 2 minutos y una lista.

| Pestaña | Datos clave | Gráfico | Lista |
| :--- | :--- | :--- | :--- |
| **CPU** | Temperatura, consumo (W), frecuencia, ventilador | Uso y temperatura | Carga de cada hilo (barritas) y los 5 programas que más CPU usan |
| **RAM** | En uso, disponible, en caché, comprometida | Uso | Los 5 programas que más memoria usan |
| **GPU** | Temperatura, VRAM, consumo, FPS | Uso y temperatura | Los 5 programas que más usan la gráfica |
| **DISCO** | Espacio libre, temperatura, lectura, escritura | Lectura y escritura | Cada disco físico con su temperatura, vida útil y sus unidades con el espacio ocupado |
| **RED** | Descarga, subida, enlace, IP local | Descarga y subida | Total de la sesión y **consumo de los últimos 7 días** |

<table>
<tr>
<td><img src="docs/img/cpu.png" alt="Pestaña CPU" width="330"></td>
<td><img src="docs/img/ram.png" alt="Pestaña RAM" width="330"></td>
</tr>
<tr>
<td><img src="docs/img/gpu.png" alt="Pestaña GPU" width="330"></td>
<td><img src="docs/img/disco.png" alt="Pestaña DISCO" width="330"></td>
</tr>
<tr>
<td colspan="2" align="center"><img src="docs/img/red.png" alt="Pestaña RED con los últimos 7 días" width="330"></td>
</tr>
</table>

**Detalles que no se ven a simple vista**

- **Pasa el ratón** por los datos clave de CPU para ver todos los ventiladores, y por los de GPU para ver sus
  frecuencias, el ventilador, la memoria compartida y los FPS con el nombre del programa.
- **Programas agrupados:** si un programa tiene varias copias (por ejemplo «claude ×25»), se suman en una sola fila.
- **Cerrar un programa:** pasa el ratón por su fila y pulsa la **✕**. El primer clic pide confirmación («¿Cerrar?», se
  cancela solo a los 4 s); el segundo lo cierra. Primero le pide que se cierre como si pulsaras su ventana y, si no
  responde, lo fuerza. Los procesos de Windows (`svchost`, `System`, `dwm`…) y el propio monitor están protegidos y no
  tienen ✕.
- **Gráfico de 7 días (pestaña RED):** una columna por día con una barra de descarga (cian) y otra de subida (ámbar),
  en escala logarítmica para que un día enorme no aplaste a los demás. Los días sin datos muestran un trazo gris. En
  hoy, la barra tenue es una estimación hasta medianoche con el ritmo de la última hora. Pasa el ratón para ver los
  totales exactos.
- **Temperatura del disco:** cada disco tiene una etiqueta de color con sus grados (verde, ámbar o rojo según lo caliente que esté).

### Diagnóstico

Se abre dentro del widget con **la franja de aviso, «Diagnóstico» del menú del botón derecho o un clic en el icono de la bandeja**.
Cuando hay problemas, cada uno muestra:

1. **Qué pasa**, en lenguaje llano.
2. **Los datos** que lo prueban (grados, vatios, rpm…).
3. **Qué hacer**, paso a paso.

Debajo aparecen los **avisos recientes** con su hora. «‹ Volver» (o pulsar cualquier pestaña) regresa a la vista normal.

![Diagnóstico dentro del widget](docs/img/diagnostico.png)

El diagnóstico no está escrito para un equipo concreto: son reglas generales que cruzan los datos de cada PC, y los textos
se rellenan con sus cifras. Lo que detecta ahora mismo:

| Problema | Cuándo |
| :--- | :--- |
| Refrigeración de la CPU insuficiente | Temperatura alta con poco consumo (señal de disipador sucio o pasta térmica seca) |
| CPU muy caliente bajo carga | Temperatura alta mientras trabaja a fondo |
| Ventiladores parados | CPU caliente y ningún ventilador de la placa gira |
| Procesador frenado | Con más del 50 % de uso trabaja por debajo del 70 % de su velocidad base (calor, plan de energía o límite de consumo) |
| Un programa acapara la CPU | Un mismo programa usa más del 25 % de la CPU durante 3 minutos o más |
| Gráfica muy caliente | A partir de 85 °C |
| Memoria de la gráfica casi llena | A partir del 95 % |
| Poca memoria libre | A partir del 90 % |
| Un programa no para de crecer en memoria | Gana más de 1,5 GB y duplica su tamaño en menos de 20 minutos, sin bajar |
| Disco del sistema llenándose | Menos del 10 % libre |
| Disco del sistema saturado | Ocupado al 90 % o más durante un minuto |
| Disco caliente | A partir de 65 °C |
| Disco desgastado | Vida útil de 20 % o menos (crítico a partir del 5 %) |
| Apagados inesperados | Dos o más apagados sin cerrar bien en 7 días, según el registro de Windows |
| Batería baja | 15 % o menos sin cargador |
| Torvix parado | Torvix está instalado pero su servicio no está en marcha |

Los problemas se juzgan por lo que se mantiene, no por un pico: la temperatura de la CPU se promedia 10 segundos, la
carga y la frecuencia 20 y la actividad del disco un minuto. Además, Windows muestra una notificación cuando un problema
se mantiene (se puede desactivar en Ajustes).

**Cuando no encuentra nada**, dice «Sin problemas detectados» y muestra la lista de lo que revisó. No significa que el
equipo esté perfecto: significa que nada de esa lista está fuera de lo normal. Lo que no está en la lista, el monitor
todavía no sabe detectarlo.

### El escudo de Torvix

El círculo de la izquierda es del antivirus [Torvix](https://torvix.innovanet.uy), del mismo autor. Es una sección **opcional**:
el widget funciona igual sin él y se puede ocultar (ver más abajo).

**Si Torvix está instalado**, el escudo muestra su estado y un clic abre su pestaña, que incluye:

- **Datos clave:** protección (activa o parada), versión, fecha de las firmas y último análisis.
- **Escudos:** archivos, web (activo si la extensión del navegador está conectada), memorias USB y red, cada uno con una
  etiqueta de estado: «Activo» en cian, «Parado» en rojo y gris si falta algo (por ejemplo, la extensión del navegador).
- **Hoy:** amenazas aisladas, memorias USB revisadas y elementos en cuarentena.
- Un botón **Abrir Torvix**.

Pasa el ratón para ver más: sobre «Firmas», la versión y el total de firmas; sobre «Protección», desde cuándo está en
marcha; sobre «Amenazas aisladas», la actividad reciente; sobre «En cuarentena», el total de la semana.

Si la protección se detiene, el escudo se pone rojo y late, y aparece un aviso en la franja y en el diagnóstico.

![Pestaña de Torvix con Torvix instalado](docs/img/torvix.png)

**Si no está instalado**, el escudo es un hueco con contorno discontinuo y un «+» que respira despacio. Un clic abre una
tarjeta que explica qué aporta Torvix y el botón **Descargar Torvix** (abre la web en tu navegador).

<table>
<tr>
<td><img src="docs/img/sin-torvix-barra.png" alt="Barra sin Torvix instalado" width="330"></td>
<td><img src="docs/img/sin-torvix.png" alt="Tarjeta para instalar Torvix" width="330"></td>
</tr>
</table>

**Ocultar el hueco:** pulsa «Ocultar este hueco» en la tarjeta. Para volver a mostrarlo: Ajustes → Módulos del widget →
«Mostrar el hueco de Torvix mientras no esté instalado». Si Torvix está instalado, el escudo siempre se muestra.

**Privacidad:** el widget solo **lee** lo que Torvix deja escrito en este equipo (el registro de instalación, su servicio,
y los archivos de estado y actividad de `C:\ProgramData\Torvix`); no modifica nada de Torvix ni contacta con ningún
servidor. Solo abre la web si pulsas «Descargar Torvix». Estos archivos son internos de Torvix: si cambian de formato en
una versión futura, el dato afectado aparecerá como «—» sin afectar al resto.

### Menú del botón derecho

Clic derecho sobre el widget:

| Opción | Qué hace |
| :--- | :--- |
| Ampliar / Reducir | Despliega o recoge el detalle |
| Diagnóstico | Abre el diagnóstico |
| Torvix | Abre la pestaña de Torvix |
| Historial… | Abre la ventana de historial y ajustes |
| Siempre visible | Por encima de todas las ventanas |
| Anclar al escritorio | Siempre **detrás** de las demás ventanas, pegado al escritorio (incompatible con la anterior) |
| Bloquear posición | Impide arrastrarlo |
| Opacidad | Del 100 % al 45 % |
| Ajustes… | Abre la ventana de ajustes |
| Ocultar widget / Salir | Lo oculta o lo cierra |

En el icono de la **bandeja del sistema** (junto al reloj): clic izquierdo abre el diagnóstico; clic derecho, un menú
para mostrar u ocultar el widget, abrir Historial y ajustes o salir.

### Historial y ajustes

Ventana pequeña. Se abre con el botón **Historial y ajustes** del pie del widget desplegado, desde el menú del botón
derecho o desde la bandeja.

![Historial](docs/img/historial.png)

![Ajustes](docs/img/ajustes.png)

- **Historial:** gráficos de CPU y memoria, GPU y temperaturas de **1 hora, 24 horas, 7 días o 30 días**. Se guarda un punto por minuto.
- **Ajustes:**
  - Siempre visible, anclado, widget ampliado, bloquear posición y opacidad del fondo.
  - Qué módulos se muestran en la barra (CPU, memoria, GPU, disco, red, batería) y si se muestra el hueco de Torvix.
  - Avisos de Windows y umbrales de carga y temperatura.
  - **Iniciar con Windows** y guardar o no el historial.
  - Estado de los sensores y el botón **Reiniciar como administrador**.

---

## Sensores y administrador

Sin administrador se ve todo menos las temperaturas y los vatios. Hay tres niveles:

| Nivel | Qué añade |
| :--- | :--- |
| 1. Normal | Uso de CPU, RAM, GPU, discos y red |
| 2. Administrador | Temperatura y vida útil de los discos, y FPS de la aplicación en primer plano |
| 3. Administrador + controlador | Temperatura y consumo de la CPU, y ventiladores de la placa |

El nivel 3 necesita el controlador [PawnIO](https://pawnio.eu/) (no se incluye ni se instala solo):

```powershell
winget install --id namazso.PawnIO -e
```

Con «Iniciar con Windows» activado desde un monitor con permisos de administrador, el arranque se hace por una tarea
programada que **no pide confirmación en cada inicio**.

---

## Dónde se guardan los datos

Nada sale de tu equipo.

| Qué | Dónde |
| :--- | :--- |
| Configuración | `%AppData%\MonitorPC\config.json` |
| Historial (30 días) | `%LocalAppData%\MonitorPC\historial.db` |
| Registro de errores | `%LocalAppData%\MonitorPC\errores.log` |
| Programa | `%LocalAppData%\Programs\MonitorPC\MonitorPC.exe` |

---

## Preguntas frecuentes

- **La CPU no muestra temperatura.** No se puede leer: el programa corre sin administrador o falta el controlador. La franja de aviso lo indica.
- **Aparece un aviso de refrigeración y mi PC va bien.** La regla es «mucho calor con poco consumo». Si tu procesador está a
  más de 85 °C con carga baja, suele ser polvo en el disipador o la pasta térmica seca.
- **No me deja cerrar un programa.** Los procesos de Windows y el propio monitor están protegidos a propósito.
- **«Sin datos» en la red de días anteriores.** El consumo se guarda desde que se instala; cada día se rellena solo.
- **¿Cómo lo cierro?** Clic derecho en el widget → Salir.

---

## Compilar

Requisitos: SDK de .NET 10 y, para el instalador, WiX 5 (`dotnet tool install --global wix --version 5.0.2`).

```powershell
dotnet build src\MonitorPC -c Release                 # compilar
dotnet test tests\MonitorPC.Pruebas -c Release        # pruebas automáticas
powershell -File instalador\compilar.ps1              # publica y genera publicado\MonitorPC-<versión>.msi
```

Órdenes útiles de `MonitorPC.exe`:

| Argumento | Qué hace |
| :--- | :--- |
| `--captura <carpeta>` | Fotografía el widget en cada pestaña y sale |
| `--captura <carpeta> --limpia` | Lo mismo sobre un fondo liso y con la IP ocultada: son las imágenes de este manual (`docs/img`) |
| `--captura <carpeta> --limpia --sin-torvix` | Solo las dos imágenes del aspecto sin Torvix instalado |
| `--panel` | Abre la ventana de historial y ajustes |
| `--salir` | Pide a la instancia abierta que se cierre (lo usa el instalador) |
| `--inicio si\|no` | Activa o desactiva el inicio con Windows |

### Estructura

```
src/MonitorPC.Core   motor de datos (una muestra por segundo), diagnóstico, historial SQLite, configuración
src/MonitorPC        aplicación WPF: widget, listas, historial y ajustes
src/Diagnostico      consola que lista qué métricas se pueden leer en un equipo
tests/               pruebas automáticas, medidor de coste y prueba de FPS
instalador/          instalador MSI (WiX)
maqueta/index.html   maqueta del diseño, abrible en el navegador
docs/                informes de diagnóstico de ejemplo
```

Diseño y decisiones de desarrollo: [`CLAUDE.md`](CLAUDE.md).

## Créditos

- [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) (MPL-2.0): lectura de sensores.
- [PawnIO](https://pawnio.eu/): controlador opcional para leer sensores de la CPU.
- [Microsoft.Data.Sqlite](https://learn.microsoft.com/dotnet/standard/data/sqlite/): historial local.

© 2026 Luis López Sánchez · [Licencia MIT](LICENSE)
