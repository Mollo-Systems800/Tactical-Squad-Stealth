# Día 23 · Entrega externa de QA vinculada a rc3

Extensión de estabilización y preparación de los criterios pendientes de M5. Referencias: GDD 3.5.4 y D17–D18. El GDD original termina en D18; esta entrega no añade mecánicas ni modifica código C#, escenas, balance, detección, contratos, eventos, FSM o asignaciones del runtime.

## Problema y cambio

El único ZIP portátil de benchmark era `BlackoutProtocol-D19-QA-1080p.zip`. La agenda humana apuntaba a rc2 y el protocolo a una build del Día 17. Esas referencias podían llevar a probar candidatas diferentes de rc3.

Se preparó `Release/BlackoutProtocol-rc3-QA-1080p.zip` a partir de la build QA Release del Día 22, sin recompilarla. `REFERENCE_RELEASE.json` identifica la build realmente incluida y el hash del ZIP público rc3. La asociación verifica integridad, versión, plataforma y presentación; no convierte los distintos hashes del QA y del juego público en una prueba de equivalencia de fuentes.

`Prepare-ReferenceQA.py` copia el runtime a una carpeta nueva y conserva el manifiesto original. Rechaza destinos existentes o solapados y enlaces antes de copiar. El empaquetador ahora admite etiquetas y referencia explícitas; conserva el modo histórico por defecto. Solo empaqueta raíces de runtime, binarios nativos y soporte definido. Excluye capturas conocidas, logs, símbolos y notas sueltas de la raíz. Mantiene D3D12, dstorage y Mono completos.

El empaquetador rechaza una referencia alterada, una versión/configuración gráfica distinta y un intento de sobrescribir el ZIP público, su identidad o su etiqueta. Verifica CRC y SHA-256 antes de confirmar el archivo. Se comparte la validación de etiquetas con el empaquetador público, conservando sus reglas.

## Artefactos

| Uso | Archivo | SHA-256 |
| --- | --- | --- |
| Juego para sesiones humanas y máquina limpia | `BlackoutProtocol-v0.1-MVP-rc3-Win64.zip` | `dafa26e0da3d1604eed007cdb21dbf755b6a189974afefc339e44c9c8aabe5a3` |
| Benchmark automático para otro equipo | `BlackoutProtocol-rc3-QA-1080p.zip` | `0176dcc8393dec529431e81111fca0fc8277c823c992fec58f92edf068e3b4ce` |

El kit QA ocupa 46.574.852 bytes y verifica 245 archivos, incluida la identidad generada. La extracción en una ruta con espacios volvió a comprobar todos los hashes. Las nueve DLL de gameplay y Game.Diagnostics son idénticas a sus originales de `Builds/Day22QA`. El juego público rc3 conserva su hash; no se genera rc4 por cambios exclusivos de herramientas y documentación.

## Pruebas ejecutadas

Pasan **16 pruebas de empaquetado**: ocho QA y ocho del empaquetador público. Cubren etiquetas, build incompleta/Development, licencias, referencia alterada, configuración divergente, protección de la candidata y exclusión de capturas conservando soporte nativo. Los fixtures sintéticos no son evidencia de rendimiento.

El `Start-Benchmark.cmd` del ZIP extraído se ejecutó directamente, sin lanzar el Player mediante Unity o Python. Abrió M01, completó las tres fases, cerró el Player y devolvió código 0. Los resultados quedaron junto al runtime en `BenchmarkResults`; el analizador confirmó los intervalos terminales, el foco y la población. La ruta contenía espacios.

Captura local: `20261123T130058997-c29a97a6`, 1920 × 1080 real, Normal, sin VSync ni límite de FPS, 30/30/4 s. RTX 4050 Laptop / Ryzen 7 7435HS / 16.068 MB.

| Escenario | Frames | FPS medios | p95 / máximo (ms) | Foco | Frames >16,67 ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| Patrol | 12.821 | 427,4 | 2,843 / 33,968 | 100 % | 2 |
| Cones | 12.559 | 418,6 | 2,822 / 7,241 | 100 % | 0 |
| Contact | 1.773 | 442,9 | 2,679 / 35,549 | 100 % | 1 |

Se conservan las **27.153 muestras**, incluidos los tres frames fuera de presupuesto. No se interpreta p95 aprobado como ausencia de tirones. Draw calls sigue N/D en Release y el contador Gen0 no certifica duración de GC. La causa de los tirones continúa abierta. Esta prueba local con el Editor instalado no certifica máquina limpia, GTX 1060 ni la misión completa.

Evidencia en `Logs/Day23`: `Staging.json`, `Packaging.json`, `ExtractionAudit.json`, `QAPackagingTests.txt`, `ReleasePackagingTests.txt` y `PortableBenchmarkAnalysis.json`. Los resultados originales permanecen bajo `Release/Day23Smoke/BlackoutProtocol-rc3-QA-1080p/BenchmarkResults`. Los datos de esa ejecución no forman parte del ZIP distribuido.

No se repite ni se presenta como nueva la regresión de 36 EditMode + 77 PlayMode del Día 22: no cambiaron código C# ni binarios. Tampoco se afirma una compilación nueva en Unity.

## Entrega a personas y otro equipo

`Day17Sessions.md` y `Day17Playtest.md` quedan vinculados a rc3 para una ronda nueva. `Day23SessionHandoff.template.md` permite anotar ZIP/hash, código anónimo, SessionId, AttemptId y archivos reales, sin inventar participantes o resultados. Una ronda ya iniciada con otra candidata debe mantenerse separada.

`Day23ReferenceQA.md`, incluido en el kit, explica ejecución sin dependencias de herramientas, recogida local y límites. La certificación de máquina limpia debe realizarse con el ZIP público y su checklist; el kit QA aporta la medición automática por separado. No se enviaron invitaciones, no se subieron resultados y no se modificó itch.io durante D23. Las sesiones, la certificación externa y la publicación siguen pendientes.

## Reproducir la preparación

Usar una carpeta de staging nueva; las existentes se rechazan para preservar capturas:

```powershell
python Tools/Prepare-ReferenceQA.py --destination Builds/QA-rc3-nueva
python Tools/Package-Benchmark.py --build Builds/QA-rc3-nueva --label BlackoutProtocol-rc3-QA-1080p --reference-release Release/BlackoutProtocol-v0.1-MVP-rc3-Win64.zip
python Tools/Test-BenchmarkPackaging.py
python Tools/Test-ReleasePackaging.py
```

Extraer el ZIP completo y abrir su `Start-Benchmark.cmd`. Mantener el juego enfocado y sin interacción; conservar también los resultados incompletos. El launcher espera al Player y propaga su código de salida. No necesita cambios de política de ejecución ni conexión al Editor.
