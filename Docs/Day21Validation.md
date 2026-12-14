# Día 21 · Integridad de captura y diagnóstico de tirones

Extensión de estabilización tras el MVP de 18 días; referencia GDD 3.5.4 y D16. El objetivo es investigar el outlier de 124,12 ms del Día 20 y hacer verificable la relación entre CSV y Profiler. No se amplía el alcance de gameplay ni se modifican contratos, pesos, factores de exposición, comandos, eventos, FSM, cadencias o balance.

## Cambios técnicos

- `PlayerBenchmark` emite metadatos de identidad con un array reutilizado de tres enteros: versión, fase e identificador `Time.frameCount`. GUID `a6304651-4841-453f-b08e-e5550f7941bb`, tag 0. Solo se emiten durante profiling; `Game.Diagnostics` sigue condicionado a `BLACKOUT_BENCHMARK`.
- Se permiten ventanas de 20–120 s para Patrol/Cones, límite opcional de 60 FPS y presupuesto de 30–8.192 frames de profiling. Contact mantiene hasta 4 s con daño real. Los buffers tienen 32.768 entradas por fase; la saturación falla explícitamente. El watchdog aumenta con la duración solicitada y la configuración se restaura al terminar.
- Se corrige la omisión del intervalo que cruza el límite de tiempo o el final de misión. Ahora se registra y se cierra la traza en el siguiente Update, antes de descargar la escena. `terminalIntervalIncluded` permite verificar esa promesa.
- Las trazas se dividen en archivos de hasta 1.200 identidades. La primera captura larga reveló que la importación del Editor retenía solo 1.999 de las 3.599 identidades por escenario largo. Se conserva y se rechaza en `Logs/Day21/InitialCaptureRejected.json`; no se usa para declarar cobertura completa.
- `Day21ReadProfile` extrae identidades y tiempos del hilo principal. `Analyze-Profile.py` exige cobertura exacta del 100 %, verifica orden, fase, commit, resolución, censo, duración e intervalo terminal, y registra hashes de las fuentes. No aproxima identidades por el índice interno de Unity ni por la latencia de FrameTimingManager.

`frameMs` representa el intervalo entre comienzos de frames que termina en el Update de la muestra. La identidad del Profiler corresponde al frame actual. Para tirones por encima de 33,33 ms se conservan explícitamente los contextos CPU anterior, actual y siguiente. Los tiempos nativos de CPU/GPU continúan siendo asíncronos. Los subárboles de asignaciones pueden solaparse; no se suman como memoria global. La captura y sus rotaciones introducen instrumentación y no certifican el rendimiento Release.

## Reproducir

Con Unity en Edit Mode y sin compilación pendiente:

```powershell
unity command --project-path . script run --file Tools/Unity/Day21Commands.cs --entry Day21Commands.BuildProfile --timeout 600
./Tools/Run-Benchmark.ps1 -BuildDirectory Builds/Day21Profile -OutputDirectory Logs/Day21/ProfileCaptures -Profile -PhaseSeconds 60 -FrameRate 60 -ProfileFrames 4096
unity command --project-path . script run --file Tools/Unity/Day21ReadProfile.cs --entry Day21ReadProfile.ReadLatest --timeout 180
python Tools/Analyze-Profile.py Logs/Day21/ProfileCaptures/ID
```

Esperar al cierre del Player y a `report.json` antes de leer la traza. Mantener la ventana enfocada sin interactuar. El modo de captura queda en Practice/Automated y no genera evidencia Human. El lector trabaja sobre la última captura completada y confirma `ProfileExport.txt` solo al terminar las tres fases.

Para medir sin el coste de la traza Development:

```powershell
unity command --project-path . script run --file Tools/Unity/Day21Commands.cs --entry Day21Commands.BuildBenchmark --timeout 600
./Tools/Run-Benchmark.ps1 -BuildDirectory Builds/Day21QA -OutputDirectory Logs/Day21/ReleaseCaptures -PhaseSeconds 30
python Tools/Analyze-Benchmark.py Logs/Day21/ReleaseCaptures/ID
```

`Analyze-Benchmark.py` conserva la exigencia de Release sin límite de FPS y rechaza capturas Development o limitadas. Verifica también la ventana solicitada y, en las builds nuevas, el intervalo terminal. Si Refresh inicia compilación, esperar a que `editor status` informe ready y repetir el build. Ningún comando D21 sobrescribe la candidata pública rc2.

## Alcance de la entrega

La candidata distribuible sigue siendo `Release/BlackoutProtocol-v0.1-MVP-rc2-Win64.zip`. La validación de gameplay 36/36 EditMode y 73/73 PlayMode pertenece al Día 20; esta entrega modifica instrumentación y herramientas de QA.

## Resultado del diagnóstico D21

Equipo local: RTX 4050 Laptop, Ryzen 7 7435HS y 16.068 MB. Builds QA Release y Development compiladas con Unity 6000.5.6f1: **cero errores y cero advertencias** en ambas. Los nueve ensamblados de gameplay de cada modo QA son idénticos a los del mismo modo del Día 20. Los defines y flags de QA hacen que esos hashes difieran de los del Player público; no se comparan modos distintos como si fueran equivalentes.

Captura final Development: `Logs/Day21/ProfileCaptures/20261123T052307864-1ba99f6f`. Ventanas de 60/60/4 s, 1920 × 1080, Normal, límite de 60 FPS, foco del 100 % y censo válido. Las **7.441 identidades se recuperaron completas**, incluidos los intervalos terminales. El log final no contiene excepciones, frames de profiling descartados ni la advertencia de render textures de la prueba intermedia.

| Escenario | Frames | p95 / máximo del intervalo (ms) | Pausa GC máxima (ms) |
| --- | ---: | ---: | ---: |
| Patrol | 3.600 | 16,671 / 17,082 | 0,0246 |
| Cones | 3.600 | 16,671 / 17,061 | 0,1053 |
| Contact | 241 | 16,671 / 16,983 | 0,0024 |

Ningún frame de esta traza superó 33,33 ms ni tuvo más de 2 ms bajo marcadores de colección. Los marcadores de visión, detección e iluminación acumularon cero bytes en las tres fases. Se observaron 48 bytes bajo el marcador de muestreo de QA en Patrol y 570 bajo Guard.Tick en Contact; también hubo asignaciones en otras partes del Player. No se declara cero asignaciones ni cero GC global.

El primer ensayo largo se rechaza por importación truncada. El segundo recuperó el 100 % de identidades, pero tuvo foco del 94,33 % en Patrol, un intervalo de 50,04 ms y advertencias al reactivar el Profiler durante la rotación. Sus datos permanecen en `RotationTrial.json` y su carpeta de captura; no se usan para aprobar rendimiento. La captura final usa rotación en vivo de logFile.

La repetición limitada a 60 FPS no reprodujo el pico de 124,12 ms del Día 20. Esto no demuestra que su causa esté corregida: el P2 permanece abierto. Las capturas Development y Release se evalúan por separado.

Las 20 pruebas de analizadores pasan: diez para identidades, vecinos, cobertura completa, commit, ventanas e integridad de chunks; diez para el benchmark Release y sus rechazos. Los fixtures sintéticos no son evidencia de rendimiento ni de sesiones humanas.

## Repetición Release sin traza

Captura `Logs/Day21/ReleaseCaptures/20261123T052713842-bf163337`, 30/30/4 s, 1080p real, Normal, VSync desactivado y sin límite de FPS. Configuración D3D11/BitBlt guardada, sin overrides. Foco del 100 %, censo aprobado e intervalos terminales presentes en las tres fases.

| Escenario | Frames | FPS medios | p95 (ms) | Máximo (ms) | Frames >16,67 ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| Patrol | 12.629 | 421,0 | 2,843 | 4,394 | 0 |
| Cones | 12.021 | 400,7 | 2,959 | 14,175 | 0 |
| Contact | 1.699 | 424,2 | 2,790 | 10,374 | 0 |

Son **26.349 frames**, medidos en ventanas controladas sobre este portátil. La carga observada fue de 0,336 / 0,100 / 0,097 s; las recargas incluyen paso por menú y no representan arranque en frío. Draw calls sigue N/D en Release. No se extrapola la ausencia de picos de estas ventanas a la misión completa, a otro hardware ni a futuras ejecuciones.

`Day21Commands.ValidateIsolation` pasa: nueve ensamblados normales de gameplay, sin Game.Diagnostics en el grafo normal ni dependencias Core → gameplay. Unity expone también el ensamblado opcional de tests PlayMode en su consulta de compilación; el validador lo distingue de los nueve módulos distribuidos. Frame Timing quedó desactivado en ProjectSettings después de los builds. No fue necesario repetir los 73 PlayMode de D20 porque los ensamblados de gameplay QA permanecen idénticos y no se cambiaron escenas ni sistemas.

El ZIP rc2 conserva SHA-256 `f1c4a0cf2037b67d7e2e690e63f7d3a7bfe929d77056a1e58675bca1f778f8fc`. No se genera una nueva candidata por cambios exclusivos de QA. Evidencia: `Logs/Day21/GameplayBinaryAudit.json`, `ReleaseArchiveAudit.json`, los manifiestos de build y los informes de los analizadores.

La ronda humana, la misión completa en GTX 1060 / 16 GB, Windows sin Unity y la publicación de itch.io siguen requiriendo evidencia propia. No se declara M5 cerrado ni ausencia universal de tirones.

API consultada: [metadatos de frame](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/profiling/profiler/emitframemetadata) y [lectura de metadatos de Unity](https://github.com/Unity-Technologies/UnityCsReference/blob/6000.2/Modules/ProfilerEditor/Public/FrameDataView.bindings.cs). Las firmas usadas se compilan además contra el Editor 6000.5.6f1 instalado.
