# Día 20 · Corrección de presentación de Windows

23 de noviembre de 2026. Extensión de estabilización del MVP original de 18 días, aplicando tactical-gdd-compliance. Referencias: GDD 3.5.4, QA D16 y Apéndice A. Entregable: corrección del bloqueo dominante detectado en D19, comparación reproducible, candidata rc2 y regresión completa.

## Resultado

Windows x64 utiliza **D3D11 con BitBlt**, con D3D12 disponible como fallback. La API automática queda desactivada. Se conservan resolución, calidad, población, iluminación y reglas. No se tocaron ajustes del driver ni del sistema operativo. La modificación persistente de ProjectSettings respecto al backup contiene solamente el flag del swapchain y la lista/orden de APIs de Windows.

La build **v0.1-MVP-rc2**, producto 0.1.0, compila con **cero errores y cero advertencias**, BuildOptions.None, ocho escenas, Mono y 122.115.400 bytes. Excluye Game.Diagnostics y Frame Timing de QA. Los **nueve ensamblados de gameplay son idénticos byte por byte a D18**, comprobados en `Logs/Day20/GameplayBinaryAudit.json`.

**109/109 pruebas Unity aprobadas**: 36 Edit Mode y 73 Play Mode, estas últimas en 587,91 s. También pasan nueve pruebas del analizador, ocho del empaquetador de release, tres del empaquetador QA y la exportación del formulario rc2 en VM aislada de Node. Evidencia en `Logs/Day20`.

## Diagnóstico y comparación

Equipo: RTX 4050 Laptop, Ryzen 7 7435HS, 16.068 MB, Windows 11. Backbuffer real 1920 × 1080, Normal, VSync desactivado y FPS sin límite durante el benchmark. Los tres escenarios conservan diez guardias, catorce sensores y tres operadores al comenzar. Los escenarios de patrulla y conos duran veinte segundos después del calentamiento; contacto dura hasta cuatro segundos tras combate, con daño real.

La traza Development acotada identificó **DXGI.WaitOnSwapChain** como coste dominante: media de 19,21 ms/frame en conos y 21,51 ms/frame en contacto. En esos mismos tramos, visión consumió aproximadamente 0,027/0,053 ms por frame y Guard.Tick 0,031/0,118 ms por frame. Los tiempos inclusivos de padres e hijos se solapan; no se suman entre sí ni entre hilos.

Se ensayó primero el mismo ejecutable de QA con overrides de arranque; después se reconstruyó con la configuración guardada y se arrancó sin overrides. La opción D3D12 sin bordes se comprobó para evitar atribuir el problema solo al tamaño o decoración de la ventana.

| Configuración | Patrol FPS / p95 ms | Cones FPS / p95 ms | Contact FPS / p95 ms |
| --- | ---: | ---: | ---: |
| D3D12, ventana | 38,9 / 63,42 | 36,7 / 65,72 | 38,2 / 64,39 |
| D3D11, Flip | 31,1 / 72,69 | 30,9 / 71,68 | 30,1 / 74,40 |
| D3D12, sin bordes | 38,0 / 65,09 | 36,0 / 68,41 | 36,0 / 66,74 |
| D3D11, BitBlt por argumento | 431,1 / 3,28 | 280,5 / 4,27 | 293,7 / 4,02 |
| Configuración guardada, captura final | **365,9 / 3,226** | **343,3 / 3,429** | **374,1 / 3,166** |

Los cuatro ensayos con overrides y la captura final registran foco 100 %. Una primera repetición de la configuración guardada tuvo solo 87,6 % de foco en Patrol; se conserva como `DefaultFixed` y no se usa para aprobar esa ventana. Se corrigió el harness para esperar calentamiento continuo con foco antes de empezar. La repetición `DefaultFixedFinal` pasó foco y censo en los tres escenarios. El analizador nunca elimina los frames que pierden foco durante una ventana ya iniciada.

En la captura final, la espera nativa media de presentación fue 0,512 / 0,599 / 0,444 ms. Las cargas medidas fueron 0,357 / 0,116 / 0,115 s; las recargas incluyen paso por el menú y no equivalen a arranque en frío.

## Outlier conservado y límites

La captura final contiene **15.681 frames**. Patrol tiene máximo 4,16 ms y Contact 12,13 ms. Cones conserva **un frame de 124,12 ms**, pese a p99 de 3,85 ms. El informe y el CSV mantienen ese outlier: p95 aprobado no significa que todos los frames cumplan 16,67 ms. Se registra seguimiento P2.

En muestras nativas entregadas unos frames después se observa espera de presentación de 121,64 ms y tiempo GPU de 123,01 ms, con trabajo principal cercano a 2–4 ms y sin aumento de CollectionCount(0) en la ventana. Los datos nativos son asíncronos; esto orienta la investigación y no prueba una correspondencia exacta ni permite atribuir el pico a GC. No se declara ausencia universal de tirones.

La traza CPU usa Development y solo hasta 180 frames por escenario; se excluyen los primeros cinco al leerla. En 507 frames analizados la pausa máxima atribuida a marcadores de GC fue aproximadamente 0,0032 ms, sin frames de GC por encima de 2 ms. Visión, detección y luz tuvieron cero bytes bajo sus marcadores en los tramos muestreados. Contacto observó asignaciones bajo armas, guardias y oído, cuyos árboles se solapan. No se certifica cero GC global. Draw Calls Count y GC Allocated In Frame no estuvieron disponibles en los Release Players y siguen N/D.

[Unity recomienda normalmente Flip](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityeditor/playersettings/useflipmodelswapchain) por sus ventajas generales; aquí se selecciona BitBlt como corrección de compatibilidad sustentada por el caso reproducido. Debe revisarse en otros drivers y equipos. Esto no certifica GTX 1060 / 16 GB, la misión completa a 60 FPS, Windows sin Unity ni los KPI humanos. Esos criterios de M5 siguen pendientes, al igual que la publicación de itch.io.

## Prueba del paquete

`Release/BlackoutProtocol-v0.1-MVP-rc2-Win64.zip`: 46.571.427 bytes, 246 archivos fuente, CRC y SHA-256 de todos los archivos correctos. La extracción se verificó contra SHA256SUMS.txt.

SHA-256 del ZIP: `f1c4a0cf2037b67d7e2e690e63f7d3a7bfe929d77056a1e58675bca1f778f8fc`.

El ejecutable extraído arrancó con Direct3D 11 en la RTX 4050. Se comprobaron menú, M01, pausa por botón, preservación de pausa al abrir/cerrar opciones, abandono confirmado, resultado F, reintento limpio, movimiento por clic derecho, regreso al menú y salida normal. No se observaron excepciones de runtime ni fallos de carga en el log. No se inició una sesión Human.

La comprobación funcional de interfaz se hizo en ventana de 1024 × 576 para que cupiera completa con el escalado DPI del escritorio. Las capturas del benchmark sí son 1920 × 1080 reales. La inyección de Espacio no produjo un banner fiable en la ventana grande; no se presenta como una confirmación física nueva. La confirmación física previa de Espacio/Esc es la del D16, y las pruebas automatizadas de Input System y modales pasan en D20. Evidencia: `NativeSmoke.json`, `NativePlayer.log`, `NativePause.jpg`, `NativeResults.jpg` y `NativeMenu.jpg`.

## Reproducir y restaurar

Con Unity en Edit Mode y compilación finalizada:

```powershell
unity command --project-path . script run --file Tools/Unity/Day20Commands.cs --entry Day20Commands.ApplyPresentationFix --timeout 30
unity command --project-path . script run --file Tools/Unity/Day20Commands.cs --entry Day20Commands.BuildGame --timeout 600
python Tools/Package-Release.py --build Builds/Day20 --kit Release/Day20Kit --label BlackoutProtocol-v0.1-MVP-rc2-Win64
```

Para QA, `BuildBenchmark` genera `Builds/Day20QA`; `BuildProfile` genera `Builds/Day20Profile`. `Run-Benchmark.ps1` acepta `-GraphicsApi D3D11/D3D12`, `-Swapchain Flip/BitBlt`, `-WindowMode Windowed/Borderless` y `-Profile` únicamente con la build Development correspondiente. El modo Release no graba traza binaria. Los contadores nativos usan un array reutilizado y timestamps únicos; el CSV conserva su naturaleza asíncrona. Los flags temporales de Frame Timing se restauran en finally; `ProjectSettings` quedó con Frame Timing desactivado.

Los backups son `Logs/Day20/RenderingBefore.json` y `RenderingBefore.asset`. `Day20Commands.RestorePresentationSettings` restaura únicamente la configuración de APIs/swapchain previa. El build de juego valida de nuevo las escenas y excluye la instrumentación. Si Refresh inicia compilación, esperar a `editor status` ready antes de repetir el build. El Editor abierto puede conservar D3D12 hasta reiniciarse; el Player distribuido ya utiliza la configuración nueva.

Fuentes de API: [FrameTiming](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/frametiming), [enableFrameTimingStats](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityeditor/playersettings/enableframetimingstats), [swapchain de Windows](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityeditor/playersettings/useflipmodelswapchain).
