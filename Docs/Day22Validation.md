# Día 22 · Ciclo de vida del operador durante combate

Extensión de estabilización del MVP de 18 días. Referencias: GDD 3.5.4, cero asignaciones en IA/sensores, y D16, sin picos de GC mayores de 2 ms. Se conservan contratos, detección ponderada, luz, ruido, FSM, comandos, métricas de armas y dificultad.

## Causa verificada

El Día 21 observó 570 bytes bajo `Blackout.Guard.Tick` durante Contact. `Day22AllocationAudit.ReadBaseline` leyó la traza existente, sin ejecutar ni alterar el juego. Los ocho eventos `GC.Alloc` se separan en:

- 218 bytes bajo `Mono.JIT`, incluidos descendientes de `Blackout.Weapon.Fire`.
- 352 bytes, en tres asignaciones de 128/128/96 bytes, bajo `Operator.OnDisable` al abatir un operador.

Evidencia: `Logs/Day22/BaselineAllocationPaths.json`; fuente `Logs/Day21/ProfileCaptures/20261123T052307864-1ba99f6f/Contact-000.raw`. Estas categorías son descendientes del marcador de guardia; no se suman además a otros padres como memoria independiente. No se atribuye el pico de 124 ms de D20 a estas asignaciones.

## Corrección

Operator conserva un delegado de daño por instancia. La suscripción acompaña la vida del objeto: desactivar o abatir al operador no reconstruye la lista multicast durante el disparo. `RememberAttacker` ignora eventos cuando el componente está desactivado o muerto. `OnDestroy` retira la suscripción, también si el objeto estaba desactivado antes de descargar la escena.

`OnEnable` retira y añade el delegado conservado para impedir duplicados y reponerlo si el bus se ha reiniciado. Esa operación ocurre al habilitar, fuera del tick de combate. Los hasta tres operadores desactivados de la misión conservan callbacks que retornan de inmediato; no se conservan después de destruirse. No se modifica EventBus ni se introduce polling o dependencia entre Core y Squad.

Se conserva la limpieza de órdenes, cobertura, recarga, movimiento, selección y feedback en OnDisable. Health sigue desactivando al operador antes de publicar el evento de daño fatal. No se adelanta ni retrasa la baja, el daño o la decisión de la IA.

## Verificación

Cuatro pruebas PlayMode nuevas pasan: desactivación del operador inactivo sin asignaciones en el hilo llamante tras calentamiento; daño ignorado mientras está desactivado y reactivación sin callbacks duplicados; cancelación del plan y detención ante daño letal; y liberación de las suscripciones al descargar la escena con operadores desactivados. Evidencia: `Logs/Day22/LifecycleTests.json`.

La regresión completa del código corregido pasa: **77/77 PlayMode** (incluidas las cuatro nuevas) en 586,47 s y **36/36 EditMode**, sin fallos, omitidas o inconclusas. Son 113 pruebas distintas; la ejecución inicial de las cuatro pruebas de ciclo de vida no se suma de nuevo. Evidencia: `Logs/Day22/PlayModeResults.json` y `EditModeResults.json`. El reporte de D21 no se presenta como una medición del código corregido.

## Resultado del Player Development

Captura `20261123T110307959-18bbfc80`: M01 real a 1920 × 1080, Normal, diez guardias y catorce sensores, tres operadores al comenzar y una baja real durante Contact (tres supervivientes → dos). Foco del 100 % en las tres ventanas. El CSV contiene 2.641 muestras; la traza acotada recupera el 100 % de las 1.265 identidades emitidas: 512 Patrol, 512 Cones y 241 Contact.

| Asignaciones bajo Guard.Tick en Contact | D21 (bytes) | D22 (bytes) |
| --- | ---: | ---: |
| Mono.JIT | 218 | 218 |
| Operator.OnDisable | 352 | **0** |
| Total del marcador | 570 | 218 |

Los cinco eventos restantes de asignación están bajo Mono.JIT. La ausencia de los 352 bytes no procede de una captura sin combate o sin bajas. Evidencia: `AllocationPaths.json`, `AllocationComparison.json` y `profile-analysis.json`, con hashes de sus fuentes. El máximo bajo marcadores de GC fue 0,0141 ms; no hubo frames de colección mayores de 2 ms en los tramos grabados. Visión, detección e iluminación registraron cero bytes bajo sus marcadores. El muestreo de QA tuvo 48 bytes en Patrol y hubo asignaciones en otras partes del Player; no se declara cero GC global.

## Candidata de distribución

`Builds/Day22/BlackoutProtocol.exe`: Windows x64, ocho escenas, Mono, BuildOptions.None, cero errores y cero advertencias. Frame Timing desactivado y sin Game.Diagnostics ni ensamblados de tests. La build Development de diagnóstico también compiló sin errores ni advertencias.

Solo cambió `Game.Squad.dll`: los otros ocho ensamblados de gameplay son idénticos byte por byte a rc2. Se conservaron Core, eventos, combate, sensores, UI, presentación y misión. Evidencia: `Logs/Day22/GameplayBinaryAudit.json` y `Isolation.txt`.

`Release/BlackoutProtocol-v0.1-MVP-rc3-Win64.zip`: 46.571.785 bytes, 246 archivos fuente, 122.149.083 bytes sin comprimir. CRC, arquitectura AMD64 y SHA-256 de todos los archivos verificados. La extracción local volvió a verificar las 246 entradas de SHA256SUMS.txt. Hash del ZIP: `dafa26e0da3d1604eed007cdb21dbf755b6a189974afefc339e44c9c8aabe5a3`. rc2 se conserva como candidata anterior.

El formulario del paquete exporta la etiqueta rc3; pasan los casos de formulario completo, valoración opcional omitida y formulario inválido, sin red. Las licencias de terceros se conservan.

## Medición Release y prueba del ZIP

Captura `20261123T110703472-e8ec2075`: 1080p real, Normal, sin VSync ni límite de FPS, 30/30/4 s y sin traza Development.

| Escenario | Frames | FPS medios | p95 / máximo (ms) | Foco | Frames >16,67 ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| Patrol | 12.458 | 415,3 | 2,886 / 7,823 | 99,904 % | 0 |
| Cones | 11.934 | 397,8 | 2,921 / 21,207 | 100 % | 4 |
| Contact | 1.641 | 409,7 | 3,026 / 13,649 | 100 % | 0 |

Las 26.033 muestras se conservan completas, incluidos los intervalos terminales, los doce frames sin foco de Patrol y los cuatro outliers de Cones. Pasan los criterios del analizador para foco (al menos 99 %), población, p95 y carga. La carga medida fue 0,335 / 0,094 / 0,087 s; las recargas pasan por menú y no miden arranque en frío. Draw calls sigue N/D en Release. Esto no certifica 60 FPS en todos los frames, la misión completa ni el hardware GTX 1060. El pico previo de 124 ms no se reprodujo y su P2 continúa abierto; no se cambia la presentación o el driver para ocultar estos datos.

El ejecutable extraído del ZIP rc3 arrancó con Direct3D 11. Se comprobaron menú, carga de M01, pausa táctica por botón, abandono con confirmación, resultado F, reintento limpio, movimiento de Alpha hasta su destino, segundo abandono, regreso al menú y salida normal. No se observaron excepciones ni errores de carga en el log. La comprobación funcional se hizo a 1024 × 576 para que la ventana cupiera con el escalado DPI; los benchmarks son 1920 × 1080 reales. No se inició una sesión Human ni se presenta esta prueba como una nueva confirmación física de Espacio/Esc.

Evidencia: `NativePlayer.log`, `NativePause.jpg`, `NativeResults.jpg`, `NativeRetry.jpg`, `NativeMenu.jpg`, `ExtractionAudit.json` y `NativeSmoke.json` en `Logs/Day22`.

## Reproducción

Con Unity en Edit Mode y compilación terminada:

```powershell
unity command --project-path . script run --file Tools/Unity/Day22AllocationAudit.cs --entry Day22AllocationAudit.ReadBaseline --timeout 90
unity command --project-path . script run --file Tools/Unity/Day22Commands.cs --entry Day22Commands.BuildProfile --timeout 600
./Tools/Run-Benchmark.ps1 -BuildDirectory Builds/Day22Profile -OutputDirectory Logs/Day22/ProfileCaptures -Profile -PhaseSeconds 20 -FrameRate 60 -ProfileFrames 512
unity command --project-path . script run --file Tools/Unity/Day21ReadProfile.cs --entry Day21ReadProfile.ReadDay22 --timeout 180
unity command --project-path . script run --file Tools/Unity/Day22AllocationAudit.cs --entry Day22AllocationAudit.ReadLatest --timeout 90
python Tools/Analyze-Profile.py Logs/Day22/ProfileCaptures/ID
```

El lector compartido conserva la identidad exacta y el commit de las tres fases. El presupuesto de 512 frames limita la traza a la ventana inicial de cada fase; el CSV mantiene la ventana completa. Contact conserva hasta cuatro segundos con bajas y daño reales. Se registran por separado las asignaciones de JIT y de gameplay. No se declara cero GC global ni se excluyen outliers para aprobar una captura.

El pico residual de 124 ms, la ronda humana, la máquina sin Unity, el hardware GTX 1060 / 16 GB y la publicación de itch.io mantienen sus propios criterios pendientes.
