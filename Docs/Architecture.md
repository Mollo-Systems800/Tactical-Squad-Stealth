# Arquitectura hasta el Día 20

El sandbox de M2 reúne navegación horneada, cámara, escuadrón, planificación en pausa, consola de entrenamiento, puertas dinámicas y tres patrullas con visión, oído y combate. Las escenas 10 a 14 forman el conjunto aditivo de M01.

El Día 17 incorpora `DifficultyProfile` y `PlaytestContext` en Core, `PlaytestRecorder` y `PlaytestCsv` en Mission, y los presentadores de sesión, tutorial y valoración en UI. Se conserva el grafo de módulos. Core sigue sin depender del gameplay.

`MissionBootstrap` selecciona el perfil una vez antes de activar población y sistemas aditivos. Configura visión, detección, oído, reacción, alerta y salud de los operadores. Los multiplicadores de visión y oído de la FSM se componen con la dificultad mediante propiedades efectivas. Los conos usan el mismo alcance efectivo que la consulta física. Los consumidores sin perfil conservan los valores anteriores, incluido el sandbox. La dificultad no modifica la exposición ponderada, los umbrales de detección ni sus frecuencias de 10 Hz y 5 Hz.

La fase 3 de campaña mantiene cinco bits de acciones obligatorias en `SandboxObjectives`: Alpha brecha la puerta de misión marcada; Bravo realiza un takedown y recupera P1; Charlie desactiva el terminal de cámaras y activa P2. `OperatorMissionActionEvent` está en Core y llega a `MissionManager` por `EventBus`; los emisores solo publican tras completar con éxito la interacción. `MissionGameplayBindings` inyecta el estado de misión en las puertas, terminales y objetivos antes de activar la población. Los objetivos rechazan al operador incorrecto, así ninguna acción prematura consume una tarea asignada a otro.

La Fase 4 añade `MissionBriefingOverlay` bajo la raíz Systems inactiva de cada escena. `MissionBootstrap` primero enlaza la población y luego activa esa raíz; así el briefing encuentra un `SquadManager` inicializado y no aparece antes de que la transición aditiva esté lista. Resuelve el `SceneSet` contra `CampaignCatalog` y presenta contexto, plan táctico, P1/P2, extracción y las tres órdenes por rol. Las seis secciones entran con un deslizamiento y fundido de tiempo no escalado; el usuario puede omitir la animación y confirma el inicio explícitamente. Mientras el briefing está activo, `TacticalPause` congela la simulación y se desactivan entrada táctica y cámara. `ModalInputScope` bloquea la navegación del fondo. Al iniciar o descargar la escena, se restauran los estados previos; el controlador no modifica los ticks de detección ni de IA.

`MissionManager` desbloquea F solo si se completaron P1, P2 y los cinco encargos. Si un operador requerido muere antes de completar su parte, cierra la operación como fallida para evitar un bloqueo sin salida. El HUD actualiza un panel precreado al cambiar el estado; los eventos de tareas ocurren al interactuar, fuera de los ticks de IA y detección. El sandbox mantiene el comportamiento de objetivos anterior porque no tiene `campaignMission`.

La sesión de playtest se inicia expresamente en el menú y sobrevive a los reintentos. El recorder de cada misión toma una identidad inmutable de intento, escucha eventos tipados y reserva 16.384 filas al iniciar. Muestrea posiciones a 1 Hz de simulación y comprueba cada frame la intersección de los segmentos de movimiento con los tres planos de entrada. La saturación incrementa un contador y se refleja en el resumen. Los eventos y las posiciones no crean cadenas ni amplían buffers durante el muestreo. Al terminar o descargar la escena se cuentan las bajas desde el estado real de salud, incluyendo el daño que disparó la derrota.

La escritura CSV ocurre en tareas de fondo sobre valores capturados y sin acceso a Unity. Cada intento escribe archivos temporales, cierra y vacía el stream, y publica mediante renombrado. El resumen se publica después de los eventos y funciona como marcador de commit. Una salida ordenada espera hasta dos segundos; un cierre forzado puede dejar solo el marcador inicial. El analizador considera esos intentos fallidos e incompletos. La valoración opcional usa un archivo separado que espera al commit principal. No se envían datos fuera del equipo.

`MissionTutorial` usa cinco mensajes predefinidos, una máscara de pendientes y tiempo no escalado. Suspende su presentación mientras hay un modal y no captura raycasts. El control de modales del Día 16 también bloquea los controles nuevos de playtest y dificultad. El analizador distingue Human, Automated y Practice, detecta revisiones de balance mezcladas y exige notas para declarar ausencia de bloqueos reportados. Las métricas de rendimiento del hardware de referencia se verifican por separado.

| Ensamblado | Dependencias del proyecto | Responsabilidad |
| --- | --- | --- |
| Game.Core | Ninguna | GameManager, SceneLoader, SceneSet, TacticalPause, EventBus, IDetectable y NoiseEvent |
| Game.Squad | Core, Combat | Cámara, Operator, comandos, selección, columna y derrota del escuadrón |
| Game.UI | Core, Combat, Squad, Stealth, Interaction, Mission | Menú, tarjetas, planificación, alerta, detección y panel de guardias |
| Game.AI | Core, Combat, Stealth | Estados, rutas, coordinación de guardias y registro de cuerpos |
| Game.Stealth | Core | Visión, oído, detección, iluminación y alerta global |
| Game.Interaction | Core, Squad, AI, Stealth, Mission | Consolas, puertas, tarjeta y neutralización silenciosa |
| Game.Combat | Core | Salud, armas hitscan, cargadores y reserva de cobertura |
| Game.Mission | Core, Squad, Combat, Stealth | Objetivos, condiciones de extracción y resultados |
| Game.Presentation | Core, Squad | Audio espacial, efectos de combate, decals y haces de linterna |
| Game.Editor | Core, Combat, Squad, Interaction, AI, Stealth, UI, Mission, Presentation | Generación, bake, validación y build del Player |

Las dependencias de paquetes están declaradas de forma explícita en los módulos que las utilizan. Core no referencia Squad, UI ni Cinemachine.

GameServicesEntry instancia el prefab de servicios si falta. GameManager mantiene una única instancia con DontDestroyOnLoad. Así funcionan tanto el arranque por Bootstrap como la apertura directa del sandbox. El bus limpia sus eventos al iniciar una sesión, incluido cuando se desactiva Domain Reload.

SceneLoader valida el conjunto y la lista de build antes de cargar y rechaza transiciones simultáneas. Menú y sandbox se cargan Single; los servicios sobreviven. Una transición de misión carga todos sus componentes Additive, activa Systems y después descarga las escenas anteriores. Si falla una carga aditiva, descarga solo lo añadido por esa transición. Las asignaciones de coroutines se limitan a transiciones, fuera de los bucles de simulación.

| Escena | Modo | Contenido de esta entrega |
| --- | --- | --- |
| 00_Bootstrap | Single, índice 0 | Entrada y carga de menú |
| 01_MainMenu | Single | Acceso a M01 y al sandbox |
| 02_Sandbox_Dev | Single, desarrollo | Greybox, dos NavMesh, tres operadores, patrullas, consola y accesos de práctica |
| 10_M01_Systems | Additive | Escuadrón, cámara, entrada, HUD, alerta y MissionManager |
| 11_M01_Geometry | Additive | Geometría ProBuilder A–F, arte modular y dos NavMesh horneados |
| 12_M01_Lighting | Additive | Iluminación Mixed y baked, Light Probe Group, sondas de reflexión y Volume global |
| 13_M01_Gameplay | Additive | Población, rutas, cámaras, accesos, seguridad y objetivos |
| 14_M01_Audio | Additive | Fuentes espaciales, ambientes, música, señales de alerta, partículas y decal pool |

El prefab TacticalCameraRig contiene la cámara Unity, CinemachineBrain, CinemachineCamera y TacticalCameraController. El controlador calcula la pose usando un estado por valor y suavizado exponencial; Cinemachine aplica la cámara virtual mediante su Brain en LateUpdate con IgnoreTimeScale. El modo de posición/rotación de la cámara virtual es directo: el controlador es el único propietario de su pose. No hay dos sistemas de suavizado compitiendo.

TacticalCameraProfile contiene los límites, velocidades, inclinación y zoom. El controlador posee una copia de sus acciones, las activa/desactiva junto con su ciclo de vida y libera esa copia al destruirse. El mapa UI utiliza referencias persistentes del mismo asset importado. No se crea input ni geometría en Update.

IDetectable conserva Transform[] SamplePoints, float[] SampleWeights, PostureMotionFactor y CurrentLightLevel. NoiseEvent conserva exactamente los cuatro campos readonly del GDD y añade un constructor validado. EventBus publica ambos tipos de eventos disponibles mediante delegates tipados: no convierte NoiseEvent a object.

IInteractable está definido en Game.Squad y conserva el tipo concreto Operator y sus cinco métodos exactos. InteractionTarget añade el punto de aproximación y la reserva que adquiere el comando al empezar. Game.Interaction implementa la consola mediante ese contrato. El operador principal procesa el clic sobre el objetivo y Shift lo añade al plan. El progreso avanza en tiempo de simulación y se publica al HUD con eventos tipados. La reserva se libera al completar, cancelar o perder el objetivo.

Operator es propietario de una CommandQueue de capacidad 16, con pools de Move e Interact, NavMeshPath y buffers de 128 esquinas. Una solicitud usa SamplePosition con radio 2 m y comprueba PathComplete antes de sustituir la orden previa. Al encolar, el cálculo parte del último punto planificado. Los tramos de movimiento y aproximación se concatenan en un buffer fijo para dibujar la ruta con LineRenderer. Un buffer saturado rechaza la orden y conserva el plan anterior.

CommandQueue conserva FIFO, rechaza duplicados y exceso de capacidad, y libera cada orden aceptada. Tick procesa un comando por frame con delta positivo. Hold y Stance son órdenes instantáneas de planificación. Hold interrumpe y vacía la cola, mientras que Stance cambia la postura base conservando la ruta. Las solicitudes reentrantes de encolado o reemplazo se rechazan y la cancelación solicitada durante un callback se difiere hasta el final del comando.

Move valida un camino completo desde la posición actual y envía el destino al NavMeshAgent para que Unity resuelva la trayectoria. Si la ruta desaparece o deja de progresar, vuelve a consultar el NavMesh hasta tres veces y comunica el resultado por el bus. Los operadores usan evitación Medium y paran a 0,15 m. El operador principal tiene prioridad dentro de la selección. En columna se prioriza al líder aunque cambie la selección, y un seguidor que no logra avanzar tras los reintentos deja de perseguir su plaza.

SquadInputController posee sus acciones Gameplay y entrega un SquadInputFrame por valor a la lógica de selección. El gesto iniciado sobre UI no selecciona el mundo y un clic derecho sobre UI no mueve operadores. SquadManager mantiene una máscara de tres bits, valida los miembros activos y publica cambios de selección. Los eventos de Core transportan IDs y datos por valor; no dependen del tipo Operator.

TacticalPause pertenece a la escena de juego y restaura el valor previo de timeScale al salir de ella. Mientras timeScale es cero, entrada, HUD y cámara siguen activos. Las órdenes de movimiento se planifican sin hacer avanzar la cola. Hold cancela el plan inmediatamente y conserva el frente del operador para el arco defensivo. La columna sigue las posiciones anteriores del líder por NavMesh, con 1,65 m entre plazas y hasta cinco consultas por segundo por seguidor mientras cambia su destino. Hold sobre el líder detiene el grupo.

El rig Generic autorizado conserva sus cinco clips y consume la velocidad real del agente con root motion desactivado. C cambia la postura base y Ctrl aplica carrera a la orden correspondiente. Operator implementa IDetectable con pesos 0,4 / 0,4 / 0,2 y los factores de postura del GDD. Cabeza y torso se desplazan con el rig. CurrentLightLevel expone el último muestreo normalizado y un contrato opcional informa si el operador recibe luz directa.

NoiseEmitter mide distancia recorrida durante la simulación y publica NoiseEvent tipados en el EventBus. Aplica el radio de la postura, el perfil del operador y la superficie bajo el paso. La rampa de entrenamiento está configurada como metal. No emite mientras el operador está quieto o el juego en pausa. El gizmo representa el último paso emitido; la audición, las paredes y los niveles de alerta se integran en su propia fase.

GuardController patrulla por el NavMesh de tipo Guard a 1,5 m/s. Cada waypoint define su orientación, espera y barrido. Si un tramo deja de ser viable, el controlador reintenta y, si sigue bloqueado, continúa con el siguiente punto de la ruta. El prefab reutiliza el rig Generic de desarrollo con armadura naranja.

VisionSensor usa un solapamiento no asignante en la capa Operators y raycasts de oclusión a los tres puntos de IDetectable. Cada observación conserva el objetivo, zona, distancia, máscara de puntos y exposición ponderada. La presencia de 1,5 m tiene prioridad, seguida del cono foveal de 70° y 20 m y el periférico de 140° y 10 m. Los muros y las coberturas bloquean los rayos a los puntos incluso en presencia. La cadencia usa tiempo de simulación, 10 Hz y seis fases por ID. Si un frame largo salta varios intervalos, toma una sola muestra de la pose actual. El buffer admite 32 colliders y expone una bandera si se llena.

El router publica la pulsación de V en EventBus. VisionOverlayController activa las mallas de la escena, que se actualizan con el sensor y se recortan mediante rayos horizontales a la altura de los ojos. La exposición sigue calculándose por punto. Los marcadores del Profiler son `Blackout.Vision.Sample` y `Blackout.Vision.Overlay`.

Cada DetectionMeter conserva un acumulador por objetivo observado. Los barridos de VisionSensor actualizan distancia, zona, exposición, postura y luz. Entre barridos el medidor usa la última tasa con tiempo de simulación. Aplica sospecha al 25 % y confirmación al 100 %, con el instante exacto del cruce en el evento. Si pierde al objetivo, espera un segundo y resta 15 puntos por segundo. Publica evidencia y cambios por par, y envía al indicador el valor más alto. Las entradas sin visión se liberan al caer a cero. Desactivar el sensor limpia el medidor y oculta el indicador.

LightingSampler toma cinco muestras por segundo. Lee los triggers LightZone activos en la posición del operador y los focos TacticalLight en su torso. Conserva el máximo de zonas y focos, con nivel ambiental de 0,12 fuera de las zonas del sandbox. Las luces puntuales aplican falloff por distancia y un raycast contra la geometría. Los focos Spot también aplican falloff angular. Un haz marcado como directo aporta ese estado si su contribución llega a 0,60. La oscuridad termina en 0,25 y la penumbra en 0,60. Los marcadores del Profiler son `Blackout.Lighting.Sample` y `Blackout.Detection.Advance`.

GuardProfile fija velocidades, tiempos y sentidos. GuardController ejecuta Patrol, Suspicion, Search y Combat mediante transiciones por valor. NoiseSystem distribuye el ruido por eventos. HearingSensor deduplica colliders por obstáculo y aplica hasta dos paredes. El registro de cuerpos mantiene la neutralización como condición terminal y permite descubrir cuerpos desde la visión del guardia.

AlertManager recibe estímulos tipados y separa su reloj del estado individual de los guardias. El contacto confirmado activa alerta 3. El grito se oye hasta 25 m y los guardias entre 25 y 30 m convergen buscando el punto comunicado. La alerta decae en 45, 60 y 30 segundos según el nivel. Una alarma la fija en 3.

GuardHitscan aplica la reacción de 0,6 s en Normal y 0,4 s en Hard antes de delegar el disparo al arma equipada. Los colliders bloquean los disparos y la armadura de torso reduce el daño. Un guardia reserva cobertura alcanzable si le protege por debajo y tiene línea de tiro por encima. Health publica el daño. SquadManager detecta la derrota y pausa la simulación cuando caen los tres operadores.

El modo de interacción viaja como valor en el comando rentado. El comando conserva el punto de aproximación y lo actualiza a 4 Hz si el objetivo se desplaza. Vuelve a validar la reserva, el estado y el alcance durante la ejecución. Cada operador tiene una barra de progreso. Hold, pérdida de objetivo y descarga de escena liberan la reserva.

Door separa el collider de la hoja del obstáculo tallado en el NavMesh. Closed permite planificar por el área Door. Los agentes que van a atravesar el umbral esperan allí mientras se ejecuta una apertura silenciosa. Un registro de capacidad fija identifica esas esperas ante puertas, de modo que los bloqueos de navegación conserven su política de reintentos. Locked activa el carve y admite ganzúa, tarjeta o brecha. Ganzúa y tarjeta dejan la puerta cerrada y desbloqueada. Breach publica un evento tipado con dirección, alcance y duración. GuardController suspende movimiento, visión y combate durante el aturdimiento sin añadir un estado activo a la FSM.

TakedownTarget usa la aproximación trasera del guardia y revalida cono trasero, alcance, línea directa y estado durante la acción. Al completar, actualiza la salud, registra el cuerpo a través del controlador de guardia y emite dos ruidos tipados. La tarjeta pertenece al operador que la recoge y permite desbloquear otros accesos compatibles.

WeaponData contiene los parámetros de arma. WeaponController aplica cadencia, dispersión, atenuación, munición y recarga en tiempo de simulación. Health clasifica la zona del impacto. El escuadrón empieza en alto el fuego y responde a quien le dispare. La orden de fuego focalizado ocupa una entrada de la cola. La orden de cobertura reserva el punto durante el desplazamiento y transfiere la reserva al operador al llegar.

SecurityCamera usa VisionSensor y DetectionMeter con su propio rango y tasa base. Al confirmar un objetivo emite un estímulo de nivel 2 con su posición. SecurityTerminal puede apagar toda una red o desactivar un panel de alarma. Un guardia en combate reserva el panel alcanzable de menor recorrido. Si llega, activa la alerta 3 permanente. La reserva se libera si el guardia cambia de estado, queda aturdido o cae.

SquadInputController diferencia pulsación breve y sostenida con el reloj no escalado. TacticalRadial resuelve el contexto por raycast y traduce la selección de sector a las mismas operaciones de SquadManager. El menú mantiene ocho sectores reutilizables. Puede recibir clics o números y reserva Q, mientras la cámara orbita con el botón central.

SandboxObjectives guarda P1 y P2 de práctica y avisa al panel al completar cada interacción. OperatorFeedback recibe ruido, daño y progreso por eventos. Los conos reutilizan la malla de visión y cambian el color según la FSM o el medidor de cámara. Una neutralización no letal conserva HP, bloquea combate y percepción, y añade al guardia a BodyRegistry.

M01 activa la población y los sistemas al completar la carga aditiva. MissionBootstrap enlaza las referencias entre escenas antes de habilitar ambos grupos. Las cámaras reutilizan VisionSensor y DetectionMeter. Cada cono de cámara controla también sus dos marcadores fijos de oclusión en el suelo. Reintentar recarga a través del menú para reconstruir los objetivos, los agentes, la seguridad y el reloj. MissionManager registra el pico de alerta por eventos. ExtractionZone habilita el anillo de 4 m tras P1 y P2 y reinicia la cuenta de 5 s si sale un superviviente. La cuenta usa tiempo de simulación. El rango C está contemplado en la evaluación, mientras que el desbloqueo de extracción exige los dos objetivos primarios según el GDD.

M01 usa colecciones de mallas decorativas sin colliders. Geometry conserva las superficies físicas y el NavMesh del blockout. Lighting aporta dos focos Mixed y cuatro focos baked. Systems conserva el skybox, la niebla de URP y el perfil de bake porque es la escena activa. El bake conjunto guarda la oclusión compartida por las cinco escenas. Al terminar la carga aditiva, MissionBootstrap tetraedriza los Light Probes una vez, antes de activar el escuadrón. TacticalLight sigue muestreando los mismos focos y conservando los parámetros de sigilo.

MissionMediaEntry activa la raíz de presentación cuando termina la transición aditiva. NoiseEmitter conserva el NoiseEvent que consumen los guardias y publica StepSoundEvent con la superficie del mismo sondeo. WeaponController y GuardHitscan publican ShotFeedbackEvent con el origen y el contacto del disparo. Los consumidores de presentación reutilizan 20 voces espaciales y 18 proyectores URP. El AudioListener sigue al pivote táctico para que el zoom no desplace la escucha.

GamePreferences persiste volumen y sensibilidad en PlayerPrefs. AudioPreferences aplica su atenuación al mixer de M01. El menú de pausa restaura el estado táctico previo y la habilitación de los controles al cerrar. La radio, los pings de detección y los marcadores de acierto reutilizan elementos de UI ya presentes en Systems.

Las instrucciones persistentes están en AGENTS.md y en la skill tactical-gdd-compliance instalada para el usuario. Los cambios de alcance posteriores expresamente autorizados prevalecen sobre el documento congelado.

ModalInputScope administra el foco y la interacción de los diálogos de UI. Solo el diálogo activo bloquea sus ramas de fondo mediante CanvasGroups preparados en escena. Al anidar opciones, libera el bloqueo anterior y aplica el del nuevo diálogo. Al cerrar o descargar, restaura los valores previos y el foco válido. La pila se limpia al registrar un nuevo subsistema, incluido con Domain Reload desactivado.

MissionBootstrap prepara y conserva los wrappers de física de M01 tras activar y sincronizar los colliders, durante la finalización de la carga aditiva y antes del primer tick de simulación. Su array pertenece a la instancia de misión y se libera al descargar esa escena. MissionFeedbackHud prepara buffers de 160 caracteres por línea de radio en Awake. OperatorFeedback mantiene activo el texto de daño y cambia su transparencia para reutilizar sus buffers y callbacks. Los scripts de QA y profiling del Día 16 están en Tools/Unity y se ejecutan a través de Pipeline.

El Día 18 conserva los contratos, eventos, cadencias y parámetros de gameplay. Retira los paquetes AI Assistant, Inference y su configuración App UI tras auditar las dependencias del contenido; AI Navigation permanece. Los generadores y la reparación de escenas comparten las posiciones de HUD y el tamaño de los símbolos corregidos, incluidos los operadores de raíces inactivas de M01.

El Día 19 añade un ensamblado hoja Game.Diagnostics, condicionado a BLACKOUT_BENCHMARK y sin consumidores desde gameplay. Day19Commands pasa ese símbolo solo mediante extraScriptingDefines del build de QA. El grafo normal de Player no incluye la instrumentación. El harness carga M01 con SceneLoader, mide ventanas de patrulla, overlays y contacto, y conserva la población y las métricas del juego. Sus buffers y recorders son de capacidad fija; la escritura se difiere hasta después del muestreo. Los escenarios recargan el conjunto completo y los recorders se liberan en cada transición y salida. El CSV de benchmark se etiqueta Automated; PlaytestContext queda en Practice para evitar escritura de sesiones durante las ventanas medidas. El analizador distingue observación local, contadores desconocidos y certificaciones externas pendientes.

El Día 20 modifica únicamente la configuración de presentación del Player Windows x64: API automática desactivada, orden D3D11/D3D12 y swapchain BitBlt para D3D11. La ruta se eligió después de comparar el mismo QA Player con D3D12, D3D11/Flip y D3D11/BitBlt. Los nueve ensamblados de gameplay de rc2 son idénticos byte por byte a D18. La configuración anterior y el método de restauración quedan en Logs/Day20 y Day20Commands; no se modifican ajustes del sistema operativo o del driver.

La instrumentación de QA añade FrameTimingManager con array reutilizado, timestamps para rechazar muestras duplicadas y exportación de tiempos nativos asíncronos. El modo Development graba como máximo 180 frames binarios por escenario; el modo Release se mide sin esa traza. El calentamiento espera foco continuo y el reporte conserva todos los frames de la ventana, incluidos outliers y pérdidas de foco. Los flags de Frame Timing del build se restauran mediante finally. BuildGame excluye Game.Diagnostics y exige la configuración validada; no activa profiling en el ejecutable distribuido.

Day18Commands valida las escenas habilitadas desde EditorBuildSettings y los SceneSets desde sus datos de autoría; CanStreamedLevelBeLoaded sigue siendo una comprobación de runtime. Build exige espacio libre, BuildOptions.None, resultado Succeeded, cero errores y tamaño inferior a 1 GB. Solo después escribe BuildManifest.json, que actúa como marcador de compilación aceptada. El empaquetador externo Tools/Package-Release.py valida ese manifiesto, los binarios AMD64, los documentos y las licencias; verifica CRC y SHA-256 antes de confirmar el ZIP. Los harness de media y QA viven fuera de Assets y no se incluyen en el Player.

El Día 21 conserva el ensamblado de diagnóstico condicionado y extiende únicamente su protocolo de captura. Los metadatos del Profiler enlazan versión, fase y Time.frameCount mediante un array reutilizado. Los archivos raw se rotan cada 1.200 identidades cambiando logFile con el Profiler habilitado, para evitar el límite de historial al importar y la recreación de recursos al alternar enabled. El lector exige identidades únicas; el analizador externo comprueba cobertura del 100 % y calcula hashes de CSV, exportaciones y trazas. Los tiempos nativos de FrameTimingManager permanecen asíncronos.

La máquina de captura guarda también el intervalo que cruza el límite temporal o termina la misión. La descarga y el cierre del stream se difieren al siguiente Update. Los buffers tienen 32.768 frames por fase y la saturación falla; la duración y el presupuesto de profiling tienen límites explícitos. La configuración de FPS, VSync, dificultad y ejecución en segundo plano se restaura al salir. El marcador Blackout.Benchmark.Sample separa el coste de muestreo del gameplay; las rotaciones y la grabación Development no representan una medición Release. Day21Commands genera QA en carpetas propias y deja la candidata rc2 fuera de sus destinos.

El Día 22 ajusta la suscripción de Operator a DamageApplied. El delegado se conserva por instancia y acompaña la vida del objeto; OnDisable limpia órdenes, cobertura y recarga sin retirar el callback durante un disparo fatal. El callback retorna de inmediato para componentes desactivados o muertos. OnEnable retira y añade el mismo delegado para evitar duplicados y reponer la suscripción tras reiniciar el bus. OnDestroy lo retira, incluso si la instancia estaba desactivada al descargar la escena. Los hasta tres operadores desactivados de la misión permanecen registrados hasta destruirse; el grafo de ensamblados y la semántica de EventBus no cambian. El perfil distingue asignaciones del JIT de la retirada de suscripciones; no convierte esa distinción en una declaración de cero GC global.

El Día 23 no cambia ensamblados ni escenas. Las herramientas preparan una copia aislada del QA Release validado y generan un paquete con referencia verificable a la candidata pública. El empaquetador conserva los destinos históricos por defecto, admite etiquetas explícitas y protege el ZIP público y sus sidecars. El launcher portátil espera la salida del Player y mantiene reportes locales. El juego humano y el arnés Automated siguen siendo distribuciones distintas; la identidad de producto 0.1.0 se complementa con etiqueta y SHA-256 para organizar las sesiones.


## Ampliación de campaña autorizada

La [campaña de diez niveles](Campaign.md) amplía expresamente el alcance original.
Game.Core contiene CampaignCatalog y CampaignSession, sin dependencias de gameplay.
Game.UI contiene CampaignMenu y las extensiones de navegación/resultados. MissionManager
persiste el progreso antes de publicar el resultado de una extracción exitosa; los
sensores, la FSM y las colas conservan sus contratos y cadencias. Cada misión usa
cinco escenas aditivas y su propio SceneSet. El cambio de nivel pasa por MainMenu
para liberar agentes, reservas, suscripciones y tiempo de la misión anterior.
El generador mantiene el catálogo en una referencia estática durante la autoría:
abrir escenas puede descargar assets mantenidos solo en variables locales y
provocar referencias nulas al serializar. La validación exige referencias no nulas
y coincidentes en Bootstrap, resultados y audio. Los mapas nuevos son blockouts;
el protocolo CSV original continúa limitado a M01.
