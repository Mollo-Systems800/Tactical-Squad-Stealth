# Blackout Protocol

Ampliación autorizada: [campaña de diez niveles](Docs/Campaign.md), con Muelle Frío como nivel 1 y nueve mapas nuevos de dificultad progresiva. Los niveles 2–10 usan blockouts jugables; el acabado artístico y el balance con personas siguen pendientes. La candidata local más reciente es la fase 5 alpha2 (`Builds/Phase5/BlackoutProtocol.exe`, ZIP en `Release`); alpha1 y la publicación pública rc3 se conservan. Ver [validación de fase 5](Docs/Phase5Validation.md).

MVP RTwP original de 18 días hábiles, con estabilización y preparación de QA hasta el Día 23. Proyecto Unity 6000.5.6f1, URP y Windows x64. Candidata del MVP **v0.1-MVP-rc3**. El cierre del hito M5 sigue requiriendo las verificaciones externas descritas en `Docs/Day23Validation.md`.

El Día 19 incorporó el [benchmark del Player a 1080p](Docs/Day19Benchmark.md) y detectó el problema de rendimiento. El [Día 20](Docs/Day20Validation.md) corrige la espera dominante de presentación en Windows con D3D11/BitBlt. La captura final local tiene p95 de 3,17–3,43 ms; conserva un pico aislado de 124 ms que se registra para seguimiento. No certifica 60 FPS en GTX 1060 ni una misión completa.

El [Día 21](Docs/Day21Validation.md) corrige la pérdida del intervalo terminal del benchmark y permite trazas largas con identidad exacta por frame. La repetición Release registra 26.349 frames, p95 de 2,79–2,96 ms y máximo de 14,18 ms. Una traza Development separada recupera 7.441 identidades completas y no registra pausas de GC mayores de 2 ms. El pico previo no se reprodujo y su seguimiento permanece abierto. Estas mediciones locales no sustituyen las verificaciones externas de M5; el ZIP rc2 conserva su hash.

El [Día 22](Docs/Day22Validation.md) elimina 352 bytes de asignación al desactivar un operador abatido. Bajo Guard.Tick quedan 218 bytes marcados Mono.JIT en la captura de contacto, sin asignaciones de OnDisable. Pasan 36 EditMode y 77 PlayMode. La candidata rc3 conserva las métricas y la presentación D3D11/BitBlt; solo cambia Game.Squad.dll. El benchmark Release mantiene sus cuatro frames por encima de 16,67 ms, con máximo de 21,21 ms; no se declara ausencia de tirones ni cierre de M5.

El [Día 23](Docs/Day23Validation.md) prepara `Release/BlackoutProtocol-rc3-QA-1080p.zip`, vinculado por hash a rc3 y probado desde su lanzador portátil. El juego público conserva su hash. Para medir en otro equipo, extraer todo el kit QA y abrir `Start-Benchmark.cmd`; para sesiones humanas, usar el ZIP público rc3. El [protocolo portátil](Docs/Day23ReferenceQA.md) y la [hoja de entrega por sesión](Docs/Day23SessionHandoff.template.md) identifican candidatas y datos sin mezclar pruebas automáticas con personas.

La candidata rc3 se publicó en [itch.io](https://vimolviblaz-ops.itch.io/blackout-protocol) después de verificar el correo. Se observó la ficha Published y el archivo descargable; sigue pendiente comprobar el hash de una descarga remota. Esta publicación es independiente de la ampliación de campaña descrita a continuación.

En el menú principal, **TUTORIAL COMPLETO** abre Muelle Frío (nivel 1) con una guía interactiva de diez pasos. Explica controles, cámara, pausa y cola de órdenes, sigilo, detección, brechas, interacciones, combate y extracción; al final inicia la operación real. Para jugar M01 directamente, elige **INICIAR NIVEL**. Para probar el sandbox técnico de desarrollo desde Unity, abre `Assets/_Project/Scenes/02_Sandbox_Dev.unity` y pulsa Play. En M01, Alpha brecha el acceso marcado, Bravo neutraliza en silencio y recupera el manifiesto en D, y Charlie desactiva las cámaras y activa la baliza en C. Después reúne a los operadores vivos dentro del anillo F durante 5 segundos. Desde resultados puedes reintentar o volver al menú.

El menú permite elegir Normal o Hard. Para registrar una sesión local, escribe un código anónimo como P01 y pulsa **INICIAR PLAYTEST**. **REINTENTAR** conserva la sesión y crea un nuevo intento. La justicia de detección se valora opcionalmente en resultados. Los CSV se guardan en `%USERPROFILE%/AppData/LocalLow/DefaultCompany/Blackout Protocol/Playtests`. Las partidas iniciadas con **INICIAR MISIÓN** y el sandbox son práctica sin registro. Hay cinco ayudas contextuales y controles completos accesibles desde el menú y durante la pausa.

Al desplegarte aparece un briefing animado específico del nivel con el plan, los objetivos y las órdenes individuales. **OMITIR ANIMACIÓN** muestra toda la información y **INICIAR OPERACIÓN** comienza la simulación.

La build del MVP publicado está en `Builds/Day22/BlackoutProtocol.exe`: Windows x64 Release, ocho escenas, cero errores y cero advertencias, sin diagnóstico de QA. Distribuye `Release/BlackoutProtocol-v0.1-MVP-rc3-Win64.zip`, que incluye runtime, controles, licencias y formulario local de feedback. rc2 se conserva como versión anterior. La agenda de tres sesiones está en `Docs/Day17Sessions.md`; el protocolo, las notas y el analizador están en `Docs/Day17Playtest.md`, `Docs/Day17Qualitative.template.csv` y `Tools/Analyze-Playtests.py`. Las pruebas automatizadas se excluyen de los criterios humanos de finalización, duración y justicia.

| Control | Acción |
| --- | --- |
| 1 / 2 / 3 | Seleccionar Alpha / Bravo / Charlie |
| Q o clic derecho sostenido | Abrir el menú radial sobre suelo, cobertura, puerta, guardia u objeto |
| Clic o 1–8 con el radial abierto | Ejecutar el sector. Shift al abrir el menú encola las órdenes compatibles |
| O | Plegar o desplegar objetivos |
| Tab | Ciclar el operador seleccionado |
| Ctrl+A | Seleccionar todos; no desplaza la cámara |
| Clic izquierdo | Seleccionar un operador o limpiar la selección al pulsar suelo vacío |
| Arrastrar con botón izquierdo | Selección rectangular, en cualquier dirección |
| Shift + clic / arrastre | Añadir o alternar miembros de la selección |
| Clic derecho en suelo | Sustituir la orden de movimiento de los seleccionados |
| Shift + clic derecho | Añadir un waypoint y ver la ruta encadenada |
| Clic derecho sobre un objeto o guardia | Interactuar con el operador principal. Shift añade la orden al plan |
| Ctrl + clic derecho sobre una puerta | Abrir rápido |
| B / L / K + clic derecho sobre una puerta | Brechar / forzar la cerradura / usar la tarjeta |
| Ctrl + clic derecho | Correr a ese destino; combinar con Shift para encolarlo |
| C | Alternar entre marcha y sigilo agachado |
| F + clic izquierdo en un guardia | Fuego focalizado con los operadores seleccionados. Shift encola la orden |
| Y | Alternar alto el fuego y fuego libre para los seleccionados |
| R | Recargar las armas seleccionadas |
| Clic derecho en un marcador BAJA o ALTA | Tomar cobertura con el operador principal. Shift encola la orden |
| H | Cancelar las órdenes y mantener posición con un arco defensivo visible |
| G | Activar o desactivar la columna; la siguiente orden de grupo usa al operador principal como líder |
| Espacio | Pausar o reanudar la simulación; la cámara, la selección y la planificación siguen activas |
| Esc | Abrir el menú de pausa de M01 o cerrar la pantalla abierta |
| V | Mostrar u ocultar los conos y los puntos ciegos de las cámaras |
| F1 | Abrir o cerrar el panel de diagnóstico de guardias y alerta |
| WASD o flechas | Desplazar la cámara sobre el plano del escenario |
| Botón central y arrastrar | Orbitar e inclinar entre 45 y 70 grados |
| Rueda | Zoom con distancia limitada |
| Shift izquierdo | Desplazamiento rápido |
| Home | Restablecer posición, orientación y zoom |

El botón central orbita la cámara. Q queda asignada al radial. En el Día 9, el clic derecho en una puerta cerrada abre en silencio y en una bloqueada fuerza la cerradura. Recoge la tarjeta de práctica con el operador que vaya a usarla. Para neutralizar a un guardia, ordena la interacción desde su espalda. H cancela una interacción activa y Espacio congela su progreso. Para probar la pausa, pulsa Espacio, marca un destino y añade otros dos con Shift. El banner numera las órdenes por operador. Pulsa Espacio para ejecutar la ruta. Activa **Gizmos** en la vista Scene o Game para ver el radio de cada paso.

Los destinos inválidos se rechazan con feedback y conservan la orden anterior. Cada operador valida su propia ruta completa y las órdenes grupales separan las posiciones de llegada 1.1 m. La velocidad de caminar es 2.2 m/s para Bravo y Charlie; Alpha aplica su penalización de 8% y camina a 2.024 m/s. Los perfiles también conservan HP, armadura y ruido del GDD como datos para los sistemas posteriores.

El usuario eligió un rig de desarrollo animado. El prefab `Operator.prefab` y sus variantes por rol tienen NavMeshAgent, CapsuleCollider, Animator, contorno, anillo de selección, nombre y tres puntos de muestreo a 1,7 / 1,2 / 0,3 m en reposo de pie. El modelo usa un Avatar Generic y cinco clips propios. El blend tree utiliza `Speed` en m/s y `Stance` entre 0 y 1. Las velocidades base son 1,4 m/s agachado, 2,2 caminando y 4,8 corriendo. Alpha conserva su penalización de 8 % en las tres.

M01 mide 90 × 70 m y contiene las zonas A–F, tres entradas y 36 puntos de cobertura. Bravo corta la valla SO en 3 s y fuerza la puerta de servicio E en 2,5 s. El portón SE admite apertura rápida o brecha, ambas con 25 m de ruido. La sala E contiene el terminal de cámaras, el panel de alarma y la tarjeta. Los círculos violetas del overlay V marcan los puntos ciegos de las cámaras.

El sandbox mide 40 × 40 m, tiene una rejilla de 2 m, puerta de 1.1 × 2.2 m, pasillo de 2 m, rampa de 18.4 grados y coberturas de 1 y 2 m. Los NavMesh de Operator y Guard están horneados como assets; no se generan durante la ejecución. Ambos agentes usan radio 0.35 m, altura 1.8 m, escalón 0.4 m y pendiente máxima 40 grados. Las áreas Door y Restricted cuestan 2 y 3 respectivamente.

Desde el menú de Unity `Tools > Blackout Protocol > Day 1` puedes generar assets, validar el sandbox y crear la build Windows. La salida es `Builds/Day1/BlackoutProtocol.exe`; se distribuye con toda su carpeta. La generación sustituye las escenas de desarrollo que administra y los assets correspondientes; guarda o cierra primero cualquier edición de esas escenas. Conserva las escenas de misión existentes y no sustituye el asset de input ya creado.

La integración del Día 3 se puede volver a aplicar y validar desde `Tools > Blackout Protocol > Day 3`. Se apoya en el sandbox del Día 2 y conserva el bake. Si regeneras la base del Día 1, ejecuta la integración del Día 2 para restablecer el escuadrón, que incorpora también los controles y el HUD actuales. La build local histórica del Día 2, si existe, queda en `Builds/Day2/BlackoutProtocol.exe`. Una build nueva desde ese menú usa el código y los assets del checkout actual.

La build interna #1 del hito M1 se genera en `Builds/Day4/BlackoutProtocol.exe` desde `Tools > Blackout Protocol > Day 4 > Build Windows x64 M1`. Ejecuta el archivo con el resto de su carpeta. Si regeneras el sandbox desde el Día 1, después del escuadrón aplica `Day 4 > Integrate training console`.

En el Día 5 el guardia con casco naranja patrulla el lado oeste del sandbox. Pulsa **V** para ver el cono foveal y las franjas periféricas. La geometría alta corta el overlay a la altura de los ojos; el sensor mide por separado qué puntos del operador quedan visibles. Puedes regenerar la patrulla con `Tools > Blackout Protocol > Day 5 > Integrate guard patrol`.

En el Día 6 el guardia muestra **?** con una barra que se llena mientras ve al operador, y **!** al confirmar al 100 %. Prueba cruzar su cono cerca del foco cálido al oeste, luego vuelve a sombra o a cobertura. Tras un segundo sin visión empieza el decaimiento. El menú `Tools > Blackout Protocol > Day 6 > Integrate detection and light` vuelve a aplicar las zonas y el foco del sandbox.

El sandbox actual tiene dos accesos de 1,1 m. El acceso oeste empieza cerrado y se abre en silencio al cruzar con una ruta. El acceso de servicio al noroeste empieza bloqueado y recorta ambos NavMesh hasta desbloquearlo. La tarjeta está al sureste de la inserción, junto al rótulo **TARJETA**. El HUD muestra una barra de progreso por operador.

El Día 10 añade cargador y reserva visibles, coberturas bajas y altas, una cámara al norte y dos consolas. Interactúa con **RED DE CÁMARAS** para apagar la cámara o con **ALARMA** para sabotear el panel antes de que un guardia lo active.

M3 incorpora los objetivos de práctica **P1 Manifiesto** y **P2 Baliza**. El panel los marca al completar cada interacción y muestra el resultado cuando terminas ambos. La build interna #3 se genera en `Builds/Day11/BlackoutProtocol.exe` desde `Tools > Blackout Protocol > Day 11 > Build Windows x64 M3`.

En M2 patrullan tres guardias. Los pasos pueden provocar una investigación. Cuando un guardia confirma un objetivo, avisa a los aliados cercanos y abre fuego si tiene línea de tiro. El HUD muestra la alerta y la salud de cada operador. Para reproducir la build de Windows usa `Tools > Blackout Protocol > Day 8 > Build Windows x64 M2`. El ejecutable queda en `Builds/Day8/BlackoutProtocol.exe`.

M4 incorpora audio espacial, efectos de combate y feedback visual de la misión. Desde el menú principal o la pausa puedes abrir **Opciones**, **Controles** y **Créditos**. Los volúmenes y la sensibilidad se guardan entre sesiones. La build interna #4 para Windows x64 queda en `Builds/Day15/BlackoutProtocol.exe`. Distribuye la carpeta completa. Consulta la [validación de M4](Docs/Day15Validation.md).

El Día 16 corrige el foco del teclado y bloquea los controles del fondo mientras un diálogo está abierto. La carga de M01 prepara las referencias de física y los buffers de radio. La build de QA corregida se genera en `Builds/Day16/BlackoutProtocol.exe`. El [informe del Día 16](Docs/Day16Validation.md) contiene el checklist, el triage y las mediciones. Después de regenerar las escenas con los días anteriores, ejecuta `Day16Commands.Apply` para restablecer la corrección de UI.

También se puede usar la CLI local de Unity, con el editor y Pipeline activos:

```powershell
unity command --project-path . script recompile
unity command --project-path . script recompile_status
# Continuar cuando el estado sea completed, sin errores.
unity command --project-path . script run --file Tools/Unity/Day1Commands.cs --entry Day1Commands.Generate --timeout 120
unity command --project-path . script run --file Tools/Unity/Day1Commands.cs --entry Day1Commands.Validate
unity command --project-path . script run --file Tools/Unity/Day1Commands.cs --entry Day1Commands.Build --timeout 600
# Regenerar el escuadrón y validar la integración actual:
unity command --project-path . script run --file Tools/Unity/Day2Commands.cs --entry Day2Commands.Generate --timeout 120
unity command --project-path . script run --file Tools/Unity/Day4Commands.cs --entry Day4Commands.Generate
unity command --project-path . script run --file Tools/Unity/Day4Commands.cs --entry Day4Commands.Build --timeout 600
unity command --project-path . script run --file Tools/Unity/Day5Commands.cs --entry Day5Commands.Generate
unity command --project-path . script run --file Tools/Unity/Day5Commands.cs --entry Day5Commands.Validate
unity command --project-path . script run --file Tools/Unity/Day6Commands.cs --entry Day6Commands.Generate
unity command --project-path . script run --file Tools/Unity/Day6Commands.cs --entry Day6Commands.Validate
unity command --project-path . script run --file Tools/Unity/Day8Commands.cs --entry Day8Commands.Generate --timeout 120
unity command --project-path . script run --file Tools/Unity/Day8Commands.cs --entry Day8Commands.Build --timeout 600
unity command --project-path . script run --file Tools/Unity/Day9Commands.cs --entry Day9Commands.Generate --timeout 180
unity command --project-path . script run --file Tools/Unity/Day9Commands.cs --entry Day9Commands.Validate
unity command --project-path . script run --file Tools/Unity/Day10Commands.cs --entry Day10Commands.Generate --timeout 150
unity command --project-path . script run --file Tools/Unity/Day10Commands.cs --entry Day10Commands.Validate
unity command --project-path . script run --file Tools/Unity/Day11Commands.cs --entry Day11Commands.Generate --timeout 150
unity command --project-path . script run --file Tools/Unity/Day11Commands.cs --entry Day11Commands.Build --timeout 600
unity command --project-path . script run --file Tools/Unity/Day12Commands.cs --entry Day12Commands.Validate
unity command --project-path . script run --file Tools/Unity/Day13Commands.cs --entry Day13Commands.Validate
unity command --project-path . script run --file Tools/Unity/Day14Commands.cs --entry Day14Commands.Validate
unity command --project-path . script run --file Tools/Unity/Day15Commands.cs --entry Day15Commands.Validate
unity command --project-path . script run --file Tools/Unity/Day15Commands.cs --entry Day15Commands.Build --timeout 600
unity command --project-path . script run --file Tools/Unity/Day16Commands.cs --entry Day16Commands.Apply --timeout 90
unity command --project-path . script run --file Tools/Unity/Day16Commands.cs --entry Day16Commands.Validate --timeout 120
unity command --project-path . script run --file Tools/Unity/Day16Commands.cs --entry Day16Commands.Build --timeout 600
unity command --project-path . script run --file Tools/Unity/Day18Commands.cs --entry Day18Commands.Validate --timeout 120
unity command --project-path . script run --file Tools/Unity/Day18Commands.cs --entry Day18Commands.Build --timeout 600
python Tools/Package-Release.py
unity command --project-path . script run --file Tools/Unity/Day20Commands.cs --entry Day20Commands.ApplyPresentationFix --timeout 30
unity command --project-path . script run --file Tools/Unity/Day20Commands.cs --entry Day20Commands.BuildGame --timeout 600
python Tools/Package-Release.py --build Builds/Day20 --kit Release/Day20Kit --label BlackoutProtocol-v0.1-MVP-rc2-Win64
```

Las pruebas se ejecutan desde Unity Test Runner o mediante:

```powershell
unity command --project-path . test run --mode editor --filter Game.EditModeTests --filter_type assembly --async_tests true
unity command --project-path . test status
unity command --project-path . test run --mode playmode --filter Game.PlayModeTests --filter_type assembly --async_tests true
unity command --project-path . test status
```

Edit Mode cubre cámara, contratos, controles, cola de comandos y fórmula de detección. Play Mode verifica el escuadrón, la navegación, la patrulla, la oclusión, las luces y los tiempos de detección A–D. Las pruebas de interacción cubren los accesos, la tarjeta y la neutralización. Las pruebas del Día 10 cubren TTK, cobertura, ROE, recarga y seguridad. Los resultados quedan en `Logs/Day10`.

La medición de 0 bytes en el cálculo de cámara no acredita ausencia de asignaciones del frame completo. El criterio de 60 FPS a 1080p requiere profiling en el hardware de referencia del GDD. Esta entrega no acredita todavía ese presupuesto para la misión final.

Consulta el [pase de arte e iluminación de M01](Docs/Day14Validation.md), la [validación de M01](Docs/Day13Validation.md), la [validación de M3](Docs/Day11Validation.md), la [validación del Día 10](Docs/Day10Validation.md), la [validación del Día 9](Docs/Day9Validation.md), la [validación del hito M2](Docs/Day8Validation.md) y la [arquitectura](Docs/Architecture.md). Los créditos de recursos externos están en `Assets/ThirdParty/ASSET_CREDITS.md`.

Para configurar Git LFS y Unity SmartMerge en otro checkout, ejecuta `Tools/Initialize-Repository.ps1`. El script no crea commits ni envía cambios al remoto.

| Paquete requerido | Versión instalada |
| --- | --- |
| URP | 17.5.0 |
| AI Navigation | 2.0.14 |
| Input System | 1.20.0 |
| Cinemachine | 3.1.7 |
| ProBuilder | 6.1.4 |
| uGUI / TextMesh Pro | 2.5.0 |

Las versiones añadidas se contrastaron con las listas oficiales para Unity 6000.5: [Cinemachine](https://docs.unity.com/en-us/engine/6000.5/manual/packages-list/packages-all/pack-safe/com-unity-cinemachine) y [ProBuilder](https://docs.unity.com/en-us/engine/6000.5/manual/packages-list/packages-all/pack-safe/com-unity-probuilder). Se conserva la versión de editor existente; esta entrega no migra el proyecto a otra rama de Unity.

