# Día 19 · Estabilización y medición del Player

Registro histórico del Día 19. La instrumentación vigente amplía ventanas, buffers y trazas según [Día 21](Day21Validation.md); la candidata pública vigente se identifica en README.md.

El cronograma original del GDD termina en D18. D19 es una extensión de validación técnica del backlog P1, sin nuevas mecánicas ni cambios en balance. Referencias: GDD 3.5.4, D16/D18 y Apéndice A.

## Qué se ejecuta

Build separada `Builds/Day19QA`, con BuildOptions.None y un único define adicional, `BLACKOUT_BENCHMARK`. `Game.Diagnostics` es un ensamblado hoja que solo existe con ese define; ningún sistema de gameplay depende de él. El ZIP del Día 18 permanece como candidata de distribución.

El Player arranca desde Bootstrap, llega al menú y usa SceneLoader para cargar la M01 real. Se exige backbuffer 1920 × 1080, Normal, diez guardias, catorce sensores y tres operadores. No se cambia velocidad de simulación, salud, daño, exposición, NavMesh ni métricas de percepción.

Tres ventanas reproducibles:

1. **Patrol**: cinco segundos de calentamiento y veinte de observación desde la vista general.
2. **Cones**: recarga completa, cinco segundos de calentamiento y veinte de observación con overlays visibles.
3. **Contact**: recarga, coloca a los operadores en el NavMesh frente al centinela de E, espera combate y captura hasta cuatro segundos o fin natural de misión. Esta colocación es propia del harness, sin representar una ruta humana. Los disparos y bajas conservan sus reglas reales.

El tiempo de carga inicial mide menú → M01 activada. Las recargas de los otros escenarios incluyen el paso por el menú. No mide el arranque en frío del proceso ni un recorrido completo de misión. El registro de playtest queda en Practice para evitar escritura CSV de sesión durante el muestreo; el reporte del benchmark se etiqueta Automated y nunca entra en los KPI humanos.

## Reproducir

Con el Editor detenido en Edit Mode, desde la raíz del proyecto:

```powershell
unity command --project-path . script run --file Tools/Unity/Day19Commands.cs --entry Day19Commands.Build --timeout 600
./Tools/Run-Benchmark.ps1
python Tools/Analyze-Benchmark.py 'Logs/Day19/Captures/ID-DE-LA-CAPTURA'
python Tools/Package-Benchmark.py
```

Mantener la ventana del juego enfocada y no interactuar. El Player cierra al terminar; el watchdog interrumpe a los 180 s. Una salida prematura conserva un reporte Interrupted; un buffer lleno falla explícitamente. El analizador rechaza resultados incompletos. Se puede copiar **toda** la carpeta Day19QA a otro equipo y pasar su ruta con `-BuildDirectory` y una carpeta local con permisos con `-OutputDirectory`.

En otro Windows también se puede ejecutar `Start-Benchmark.cmd` junto al ejecutable, sin Python ni Unity. Guarda los resultados en `BenchmarkResults` al lado del juego. Python solo se utiliza después, en el equipo de análisis; no cambiar la política de ejecución del equipo para lanzar la medición. Descomprimir/copiar primero toda la carpeta a una ubicación con permisos de escritura. El log conserva un nombre aleatorio por ejecución y los reportes usan un identificador UTC único.

`Release/BlackoutProtocol-D19-QA-1080p.zip` contiene el runtime completo, launcher, protocolo y licencias. Está identificado como QA; no sustituye al ZIP del MVP. El empaquetador excluye BenchmarkResults, logs y símbolos para evitar redistribuir capturas recogidas en ese directorio. Verifica arquitectura AMD64, manifiesto de QA, CRC y SHA-256 de cada archivo antes de confirmar el paquete.

La captura exporta después del muestreo. Usa tres buffers de 16.384 frames y tres ProfilerRecorders con capacidad fija. No forma cadenas, crea órdenes ni escribe a disco por frame. Cada recorder se libera al cambiar de escenario y al cerrar. El formulario de medición y los tests sintéticos no representan evidencia humana.

## Interpretación

`report.json` es el marcador de commit y contiene escenario, hardware, resolución y unidades. `frames.csv` conserva cada observación. `analysis.json` y `analysis.md` contienen media, percentiles por nearest rank, máximos, foco, censo y gates locales. Se incluyen hashes de los dos archivos fuente para asociar el informe a la captura.

Los contadores no disponibles se conservan como null/N/D. Una media elevada no garantiza 60 FPS estables: revisar p95, p99 y máximo. El porcentaje de foco y el censo impiden confundir una escena descargada o una ventana en segundo plano con una medición válida. El contador GC Allocated In Frame pertenece al Player completo; CollectionCount(0) no mide duración de pausas de GC ni identifica qué subsistema asignó memoria.

La referencia de 60 FPS en GTX 1060 / 16 GB requiere ejecutar en ese hardware y observar la misión completa. También siguen pendientes el ensayo sin Unity, las pausas de GC <2 ms, el playtest humano y la publicación de itch.io. El informe local no declara esos criterios cumplidos.

## Fuentes de API

[ProfilerRecorder](https://docs.unity.com/en-us/engine/6000.0/script-reference/unity/profiling/profilerrecorder) permite consultar métricas también en Release Players y requiere Dispose para liberar recursos. [BuildPlayerOptions.extraScriptingDefines](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityeditor/buildplayeroptions/extrascriptingdefines) permite activar la instrumentación en la compilación de QA sin alterar los símbolos persistentes del proyecto.
