# Monitor de recursos para Windows

Widget de escritorio + panel ampliado. C# / .NET 10 / WPF. Responder siempre en español.

## Premisas (propietario, 28/11/2026)
- El PC del propietario es la base de desarrollo, pero **debe funcionar en cualquier PC** con otro hardware.
  - Nada fijo en el código: ni número de núcleos, ni marca de GPU, ni letras de disco, ni nombres de adaptador.
  - Cada métrica se detecta al arrancar. Si no existe (sin GPU dedicada, sin sensor, portátil, etc.) el widget la
    oculta y el panel explica el motivo. Nunca se muestra un dato desconocido como 0.
  - Cada fuente de datos va aislada: si una falla, el resto sigue.
- Funciona sin administrador. Los sensores que lo exigen son un modo opcional; no instalar controladores sin permiso.
- Windows 10 y 11, x64.
- El consumo del propio monitor se mide en cada fase (objetivo: < 1 % CPU).
- El propietario delegó las decisiones técnicas (28/11/2026): decidir y explicar, no preguntar cada detalle.

## Estructura
- `src/MonitorPC.Core`: motor (una muestra por segundo), fuentes de datos, alertas, configuración, historial SQLite.
- `src/MonitorPC`: aplicación WPF. `Widget.cs` (ventana flotante), `Panel.cs` (vistas), `Controles.cs` (anillo,
  barra, gráficos dibujados a mano), `Programa.cs` (arranque, bandeja, modo `--captura`).
- `src/Diagnostico`: consola que lista qué métricas se pueden leer en un equipo. Informes en `docs/`.
- `tests/MonitorPC.Pruebas`: pruebas automáticas (xunit). `tests/Coste`: mide CPU/RAM del motor por fuente.

## Órdenes
- Compilar: `dotnet build src\MonitorPC -c Release`
- Probar: `dotnet test tests\MonitorPC.Pruebas -c Release`
- Verificar en pantalla: `MonitorPC.exe --captura <carpeta>` fotografía el widget y cada sección y sale.
- Publicar (un solo .exe, sin instalar .NET): `dotnet publish src\MonitorPC -c Release -r win-x64 --self-contained true
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publicado`
  (sin compresión: comprimido ocupa 70 MB en vez de 155, pero gasta 80 MB más de memoria)

## Niveles de sensores
1. Normal: todo salvo temperatura/vatios de CPU, ventiladores de placa y temperatura de NVMe/SSD.
2. Administrador: añade temperatura y vida útil de los discos.
3. Administrador + controlador PawnIO (2.2.0 instalado con permiso el 28/11/2026): temperatura y vatios de CPU, ventiladores.

## Instalador
- `instalador\compilar.ps1` publica y arma `publicado\MonitorPC-<versión>.msi` (WiX 5.0.2, por usuario, sin administrador).
  La versión sale de `MonitorPC.csproj`. Instala en `%LocalAppData%\Programs\MonitorPC`.
- El instalador cierra la instancia abierta con `MonitorPC.exe --salir` (señal `MonitorPC.Salir`); al desinstalar añade
  `--quitar-inicio`. `NOABRIR=1` evita que abra la app al terminar.
- Probado (28/11/2026): instalar, abrir, desinstalar sin restos, reinstalar.

## FPS y anclado
- FPS: `Fps.cs` cuenta eventos «Present» por ETW (DxgKrnl, DXGI, D3D9). Solo con administrador. El widget lo muestra
  cuando la aplicación en primer plano está a pantalla completa; el panel (GPU), siempre que algo dibuje.
  **Sin verificar con administrador**: el propietario no aceptó la confirmación de Windows. Probar con
  `tests\PruebaFps` elevado. Los desplazamientos de EVENT_TRACE_LOGFILEW están escritos a mano (x64).
- Anclado al escritorio: la ventana se fuerza al fondo del orden (WM_WINDOWPOSCHANGING). Comprobado.
  «Mostrar escritorio» (Win+D) lo oculta, igual que a cualquier ventana.

## Widget y diagnóstico (0.3.0, 28/11/2026)
- Widget: barra horizontal compacta (estado general + CPU, RAM, GPU, Disco, Red) y vista ampliada con pestañas.
  Diseño acordado con el propietario sobre la maqueta `maqueta\index.html` (vista previa `monitor-maqueta`, puerto 5195).
- `Reglas.cs`: diagnóstico que cruza datos (p. ej. CPU caliente con poco consumo = refrigeración). Lo usan el widget y la
  sección Diagnóstico del panel. La temperatura de CPU se promedia 10 s.
- 0.4.0: ancho fijo (suma de los valores visibles), 5 programas agrupados por nombre con ✕ para cerrarlos (con confirmación;
  procesos de Windows protegidos), GPU por proceso, discos por unidad física con temperatura y vida, red por día (tabla
  `red_dia`; los días anteriores se estiman del historial por minuto).
- 0.5.0: el panel grande se sustituye por una ventana pequeña «Historial y ajustes»; el diagnóstico completo, los avisos
  recientes, los datos del equipo y el aviso de sensores están en el widget.
- 0.6.0: el círculo de la izquierda es el escudo de Torvix (instalado/parado/no instalado, ocultable); la temperatura de CPU va
  junto a su uso. Detección local (registro, servicio, `update-status.json`), sin red; `--sin-torvix` fotografía el hueco.
  URL de descarga provisional: `TorvixLocal.Web`.
- 0.7.0: 6 reglas nuevas (ventiladores, CPU frenada, programa que acapara CPU, fuga de memoria, disco saturado, apagados
  inesperados por el evento 41). Procesos se muestrean cada 10 s aunque no se miren. «Sin problemas detectados» lista lo que se revisa.
- El diseño se itera primero en la maqueta y luego se lleva al programa. El panel aún tiene el estilo antiguo.

## Pruebas desde Claude
- Lo que se lanza desde la sesión de Claude escribe AppData en una copia virtual (`%LOCALAPPDATA%\Packages\Claude_*\LocalCache`).
  La instancia real (tarea de administrador) usa el AppData real: no comparar sus datos leyendo desde la sesión.
- `errores.log` anota cada arranque (versión, administrador) y los pasos lentos del motor.
- Discos y topología se leen en segundo plano (pueden tardar 7–37 s si un disco está dormido).

## Pendiente
- En el PC del propietario el inicio va por la tarea programada «MonitorPC» (administrador, sin límite de tiempo), creada el 28/11/2026.
  La app la crea con XML (sin límite de tiempo); sin administrador, borrarla pide permiso (`--quitar-tarea`).
  Órdenes sueltas: `--inicio si|no`, `--quitar-tarea`. Probado el 28/11/2026.
- Firma del ejecutable y del MSI: hace falta un certificado de firma de código (no hay).
- Nivel 3 leído con el diagnóstico (docs\diagnostico-con-controlador.md); falta verlo dentro de la app como administrador.
- Hallazgo: CPU a 85 °C con solo 32 W y ventilador a 3170 rpm: refrigeración deficiente, avisado al propietario.
- Mejoras visuales: el propietario las pedirá después (incluye el desenfoque real del fondo).
- Sin probar: FPS con administrador, nivel 3, portátiles, GPU AMD/Intel como principal, Windows 10, ratón real.
- La fuente más cara es LibreHardwareMonitor (~2 % de un núcleo): se consulta cada 3 s.