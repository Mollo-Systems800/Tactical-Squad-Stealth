# Blackout Protocol · Benchmark portátil de rc3

Este paquete ejecuta una prueba automática de rendimiento. Para las sesiones humanas usa el juego público `BlackoutProtocol-v0.1-MVP-rc3-Win64.zip`; conserva la misma candidata durante la ronda.

Candidata de referencia: **v0.1-MVP-rc3**, producto 0.1.0.

SHA-256 del ZIP público: `dafa26e0da3d1604eed007cdb21dbf755b6a189974afefc339e44c9c8aabe5a3`.

`REFERENCE_RELEASE.json` identifica la candidata y la build QA realmente incluida. El QA contiene instrumentación y tiene otro hash; no sustituye al juego público. No compartir resultados ni logs dentro del ZIP de distribución.

## Ejecutar en otro Windows x64

1. Extraer **todo** el ZIP en una carpeta local con permisos de escritura. Conservar el runtime completo. No ejecutarlo desde la vista comprimida del Explorador.
2. Cerrar otras aplicaciones que carguen CPU/GPU. Registrar si hay Unity instalado y si el equipo es el de referencia GTX 1060 / 16 GB. No cambiar ajustes del driver para obtener un aprobado.
3. Abrir `Start-Benchmark.cmd`. No hace falta Unity Editor, Python ni PowerShell para ejecutar el Player. No cambiar la política de ejecución de Windows.
4. Mantener el juego enfocado y no pulsar teclas ni botones durante la prueba. El backbuffer debe ser 1920 × 1080 real. El arnés fija Normal, desactiva VSync y mide sin límite de FPS, conservando la calidad gráfica y las reglas de gameplay.
5. Esperar al cierre automático, normalmente en unos 90 segundos. El watchdog de esta configuración termina la captura si supera unos 200 segundos. El terminal muestra un código de error si el Player no termina correctamente; conservar el log.
6. Conservar la carpeta `BenchmarkResults` completa. Un resultado válido tiene `report.json` con status `Completed` y `frames.csv`. Un archivo Running.txt aislado, un error o status Failed/Interrupted no aprueban la prueba.

Hay tres escenarios: Patrol durante 30 s, Cones durante 30 s y Contact hasta 4 s, con carga y calentamiento entre ellos. Contact usa daño y bajas reales. M01 comienza con diez guardias, catorce sensores y tres operadores. El arnés recarga las escenas entre escenarios; no representa una ruta humana por la misión completa.

## Datos y entrega de resultados

Los resultados permanecen en esa carpeta, sin subida automática. El reporte incluye fecha UTC, modelo de CPU/GPU, RAM, Windows, API gráfica, resolución y métricas. El log puede contener rutas locales. Revisarlos antes de compartirlos con quien coordina QA; no añadir nombres, correos o credenciales.

Anotar junto a la captura: código anónimo del equipo, versión del controlador, alimentación/batería, otras aplicaciones activas, modo de ventana y si hubo pérdida de foco o intervención. No borrar frames lentos ni mezclar archivos de ejecuciones distintas. Los contadores ausentes deben quedar N/D.

La lectura del informe se hace después en el equipo de desarrollo:

```powershell
python Tools/Analyze-Benchmark.py C:/ruta/BenchmarkResults/ID
```

## Criterios pendientes

Este benchmark no certifica por sí solo la misión completa a 60 FPS, pausas de GC, draw calls no disponibles ni justicia de detección. Conserva el máximo y todos los frames por encima de 16,67 ms además de p95/p99. Una ejecución en el portátil de desarrollo es una prueba local; no cuenta como máquina limpia ni hardware de referencia.

La prueba de instalación sin Unity y el recorrido completo deben hacerse también con el ZIP **público** rc3 y su checklist `QA_MAQUINA_LIMPIA.md`. Las sesiones humanas requieren de 3 a 5 sesiones con al menos tres personas y dos entradas por persona. Los datos de este arnés son Automated/Practice y no entran en esos KPI.
