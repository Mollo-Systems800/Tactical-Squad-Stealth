# Día 19 · Validación y rendimiento observado

22 de noviembre de 2026. Extensión de estabilización después del cronograma original D1–D18. Se aplica tactical-gdd-compliance y se consultaron GDD 3.5.4, D16/D18 y Apéndice A. El entregable del día es un benchmark reproducible del Player y un informe de sus límites. **El objetivo de rendimiento no está aprobado.**

## Implementado y comprobado

- Game.Diagnostics es un ensamblado hoja, activado únicamente con BLACKOUT_BENCHMARK. El build de QA utiliza extraScriptingDefines y BuildOptions.None; no cambia los símbolos persistentes. ValidateIsolation comprobó que el Player normal lo excluye.
- Bootstrap → menú → M01 usa SceneLoader real. Recarga entre patrulla, conos y contacto; población inicial de diez guardias, catorce sensores y tres operadores. Resolución real 1920 × 1080, Normal, VSync desactivado y frame rate sin límite. No modifica salud, daño, NavMesh, velocidad de simulación ni percepción.
- El harness usa buffers fijos y escribe al terminar. Hay watchdog, rechazo de saturación, restauración de preferencias, limpieza de recorders, estado Interrupted/Failed y marcador de commit posterior al CSV.
- Analizador con tiempos por frame, media, percentiles, máximos, censo, foco, hashes y gates locales. Contadores no disponibles como null, sin completar métricas con ceros.
- Build final: **Succeeded, cero errores y cero advertencias**, 122.131.789 bytes. Evidencia `Logs/Day19/Build.json`.
- **36/36 Edit Mode**, `Logs/Day19/EditModeResults.json`. La regresión completa de gameplay vigente sigue siendo 73/73 del Día 18; no se presenta como reejecutada hoy. Esta entrega no modifica scripts de gameplay.
- **7/7 pruebas del analizador** y **3/3 de empaquetado QA**: negativos de integridad, estado incompleto, resolución, origen humano, unidades, frames duplicados, contadores desconocidos, censos y exclusión de resultados/logs. Los fixtures son sintéticos y no cuentan como mediciones.
- ZIP portátil de QA: runtime, launcher, protocolo, doce archivos de licencias, CRC y hashes de todos los archivos verificados. Manifiesto en `Release/BlackoutProtocol-D19-QA-1080p.manifest.json`.
- El ZIP público del Día 18 conserva SHA-256 `e3aa5a5c7df7db6f3ef707cf14736ea884c915081884bb27aaaf3bcaf976a1c3`.

## Capturas reales

Hardware: RTX 4050 Laptop, Ryzen 7 7435HS, 16.068 MB de RAM, Windows 11, Direct3D12. Sin Deep Profiling ni conexión automática del Profiler. Cada escenario no combate calienta cinco segundos y observa veinte; contacto observa cuatro segundos tras alerta 3, con bajas reales. Foco registrado: 100 % en los tres escenarios de ambas capturas.

| Captura / escenario | Frames | FPS medios | p95 (ms) | Máximo (ms) | Carga (s) |
| --- | ---: | ---: | ---: | ---: | ---: |
| A · Patrol | 1.084 | 54,23 | 51,579 | 105,037 | 0,538 |
| A · Cones | 1.117 | 55,93 | 52,615 | 71,883 | 0,403 |
| A · Contact | 225 | 56,28 | 34,626 | 76,495 | 0,317 |
| B · Patrol | 711 | 35,61 | 72,429 | 126,773 | 0,532 |
| B · Cones | 689 | 34,52 | 73,805 | 130,221 | 0,437 |
| B · Contact | 139 | 34,71 | 60,609 | 124,784 | 0,388 |

A: `Logs/Day19/Captures/20261122T232306492-c1ddebda`.

B: `Logs/Day19/Captures/20261122T232654048-d6b9f1c6`, con Editor minimizado. B corresponde a la build final sin advertencias. No se atribuye causalidad a minimizar el Editor: la variación requiere replicación y desglose CPU/GPU antes de seleccionar una optimización. Ambas capturas y sus analysis.json/md se conservan; no se seleccionó solo la mejor.

Patrulla y conos mantuvieron diez guardias, catorce sensores y tres supervivientes durante las ventanas registradas. Contacto llegó a seis guardias en Combat y terminó con dos operadores vivos, manteniendo las reglas de daño. La colocación de contacto es automática, no una ruta humana.

La carga inicial mide menú → M01 activada. Las recargas incluyen el paso por el menú; no miden arranque frío del proceso. Las seis cargas observadas cumplen <15 s en esta laptop, sin certificar otra máquina.

## Resultado y siguiente prioridad

**P1 abierto: frame budget de 16,67 ms incumplido.** Los percentiles no permiten declarar 60 FPS estables. Obtener trazas CPU/GPU que separen render, espera de presentación, física, navegación, sensores y UI; repetir la captura en condiciones controladas. No cambiar los 10 Hz, pesos de exposición, dificultad ni cantidad de guardias para ocultar el problema. No se afirma que la instrumentación elimine el cuello de botella.

Main Thread estuvo disponible. Draw Calls Count y GC Allocated In Frame no estuvieron disponibles en este Release Player; permanecen N/D y sus gates PENDING. CollectionCount(0) no aumentó en las ventanas medidas. Eso no certifica cero asignaciones ni pausas de GC menores de 2 ms. Main Thread incluye el ciclo del hilo y no atribuye todo ese tiempo a código de IA.

Persisten las verificaciones de GTX 1060 / 16 GB, misión completa, Windows sin Unity, sesiones humanas y publicación de itch.io. M5 sigue pendiente. Las métricas automáticas no se incorporan a los KPI de jugadores.

## Incidencias del harness y herramientas

La primera ejecución rechazó correctamente el escenario antes de capturar porque el SceneSet MainMenu de Bootstrap ya podía haberse descargado. Se obtiene ahora del HUD una vez cargada M01 y se conserva en el componente persistente para las recargas. Se corrigieron seis avisos de API obsoleta usando los overloads vigentes de FindObjectsByType. Una reconstrucción previa avisó de cambios aún sin importar; tras comprobar recompilación se generó la build final con cero advertencias. Los reportes fallidos se conservan y el analizador los rechaza.

Al terminar, la herramienta de Windows no pudo restaurar el Editor minimizado: `failed to activate captured window`, también después de renovar la selección de ventana. No se usó otra vía de automatización para forzarla. Unity continuó accesible por CLI; la ventana se puede restaurar manualmente desde la barra de tareas.

Protocolo y comandos: `Docs/Day19Benchmark.md`. Los límites y decisiones se reflejan en el backlog, sin nuevas mecánicas del post-MVP.
