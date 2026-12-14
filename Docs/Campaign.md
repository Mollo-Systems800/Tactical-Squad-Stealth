# Campaña de diez niveles

Ampliación de alcance solicitada por el usuario el 30 de noviembre de 2026.
Autoriza campaña y progresión fuera del MVP original de una misión. Se mantienen
los contratos y las métricas de sigilo, combate, comandos y extracción del GDD.

M01 conserva su geometría, iluminación, población y objetivos. Se añaden
la persistencia de progreso y el avance desde resultados. Los nueve mapas nuevos son **blockouts jugables** con
geometría propia y materiales de desarrollo; no representan arte final.

| Nivel | Entorno | Guardias | Pesados | Cámaras | Ruta P1 → P2 → extracción* |
| --- | --- | ---: | ---: | ---: | ---: |
| 1 | Muelle frío | 10 | 1 | 4 | 142.9 m |
| 2 | Puerto de aduanas | 10 | 1 | 4 | 180.3 m |
| 3 | Almacenes del distrito | 10 | 1 | 4 | 191.3 m |
| 4 | Terminal ferroviaria | 11 | 1 | 4 | 216.8 m |
| 5 | Prisión del norte | 11 | 1 | 5 | 228.0 m |
| 6 | Centro de comunicaciones | 11 | 2 | 5 | 291.8 m |
| 7 | Búnker de mando | 12 | 2 | 5 | 255.2 m |
| 8 | Laboratorio Helix | 12 | 2 | 6 | 262.7 m |
| 9 | Planta química | 12 | 3 | 6 | 271.3 m |
| 10 | Base Blackout | 12 | 3 | 6 | 289.9 m |

*Distancia desde inserción, pasando por P1/P2 hasta extracción, calculada sobre el
NavMesh de autoría. No es duración de misión. Los accesos bloqueados exigen sus
interacciones durante juego. La dificultad incorpora disposición de obstáculos,
corredores iluminados, patrullas que cubren ambos flancos, cámaras y de uno
a tres guardias pesados;
la distancia no aumenta estrictamente en todas las transiciones. El balance
real de dificultad sigue pendiente de sesiones humanas.

El puerto usa filas de contenedores y grúas; los almacenes usan estanterías;
el ferrocarril, vagones alternados; la prisión, dos alas de celdas; comunicaciones,
casetas de relés; el búnker, muros alternados; el laboratorio, cámaras y mesas;
la planta química, tanques y tuberías; la base final, tres cinturones defensivos.
Ferrocarril y planta química usan el multiplicador de ruido de metal/grava.

## Progresión y composición

`CampaignCatalog` en Resources contiene las diez operaciones y sus descripciones.
`CampaignSession` guarda únicamente el número de niveles desbloqueados en
`Blackout.Campaign.Unlocked.v1`. El nivel 1 está disponible al comenzar.
Solo P1 y P2, las cinco acciones de escuadra asignadas y una extracción exitosa
desbloquean la siguiente operación.
La derrota, el abandono y completar una misión bloqueada no saltan la progresión.
MissionManager persiste el desbloqueo antes de notificar resultados, incluso si
el presentador está deshabilitado. El último nivel muestra el cierre de campaña. No existe metaeconomía ni cambio
silencioso de armas o detección entre niveles.

El menú permite previsualizar las operaciones bloqueadas y explica cómo
habilitarlas. Resultados permite reintentar, volver al menú o avanzar. El avance
usa la recarga a través del menú para reconstruir todos los sistemas de misión.

## Briefings tácticos y asignaciones · Fase 2

El selector presenta para cada nivel su contexto, una ruta táctica sugerida, los
dos objetivos primarios y la extracción, además de una orden individual para cada
operador. Las mismas asignaciones se validan durante la partida: Alpha debe
brechar el acceso rotulado, Bravo debe completar un takedown y recuperar P1,
y Charlie debe desactivar la red de cámaras y activar P2.

| Nivel | P1 de la operación | Enfoque táctico | Alpha · Breacher | Bravo · Infiltrator | Charlie · Tech |
| --- | --- | --- | --- | --- | --- |
| 1 · Muelle frío | Manifiesto de carga | Avanzar entre contenedores y cruzar el muelle con ventanas de patrulla | Brechar la puerta rotulada ALPHA y cubrir el cruce | Neutralizar en silencio a un guardia y recuperar P1 | Desactivar cámaras y activar P2 |
| 2 · Puerto de aduanas | Registro aduanero | Rodear contenedores y esperar el barrido de cámaras | Brechar la puerta rotulada ALPHA y cubrir la recuperación | Entrar por el pasillo lateral, neutralizar en silencio a un guardia y recuperar P1 | Hackear cámaras y activar P2 |
| 3 · Almacenes | Manifiesto del almacén | Cambiar de fila usando estanterías como cobertura | Brechar la puerta rotulada ALPHA y proteger el avance | Usar estanterías para separar a un guardia, neutralizarlo en silencio y recuperar P1 | Apagar la vigilancia y activar P2 |
| 4 · Terminal ferroviaria | Hoja de carga | Usar vagones como cobertura y cruzar las vías en diagonal | Brechar la puerta rotulada ALPHA y cubrir el cruce desde el andén | Neutralizar en silencio a un guardia de carga y recuperar P1 | Hackear cámaras antes del cruce final y activar P2 |
| 5 · Prisión del norte | Registro de traslados | Flanquear por un ala y evitar la espina central vigilada | Brechar la puerta rotulada ALPHA y sostener el cruce | Entrar por el ala con menor vigilancia, neutralizar en silencio a un guardia y recuperar P1 | Apagar la vigilancia central y activar P2 |
| 6 · Centro de comunicaciones | Plan de comunicaciones | Avanzar entre casetas y controlar los cruces del patio norte | Brechar la puerta rotulada ALPHA y cubrir el patio | Infiltrarse entre casetas, neutralizar en silencio a un guardia y recuperar P1 | Hackear la red de cámaras y activar P2 |
| 7 · Búnker de mando | Órdenes del búnker | Alternar cobertura entre muros y usar la tarjeta si conviene | Brechar la puerta rotulada ALPHA y cubrir a Charlie | Neutralizar en silencio a un guardia del archivo y recuperar P1 | Desactivar la red y activar P2 |
| 8 · Laboratorio Helix | Expediente Helix | Evitar el eje de cámaras y aproximarse por módulos laterales | Brechar la puerta rotulada ALPHA y cubrir el corredor | Neutralizar en silencio a un guardia y recuperar P1 | Apagar las cámaras y activar P2 |
| 9 · Planta química | Informe de producción | Rodear tanques, cruzar barreras y reducir ruido sobre metal | Brechar la puerta rotulada ALPHA y cubrir el cruce | Avanzar agachado, neutralizar en silencio a un guardia y recuperar P1 | Desactivar cámaras y activar P2 |
| 10 · Base Blackout | Protocolo Blackout | Superar perímetro, ala de servicio y mando por sectores | Brechar la puerta rotulada ALPHA y sostener la entrada al mando | Infiltrarse entre cinturones, neutralizar en silencio a un guardia y recuperar P1 | Hackear la red de mando y activar P2 |

P2 es activar la baliza en los diez niveles. El anillo F permanece cerrado hasta
completar P1, P2 y todos los encargos. El HUD muestra el progreso por operador.
Si un operador requerido muere antes de terminar sus acciones, la operación falla
para evitar una extracción imposible; reintenta desde resultados. Una vez
desbloqueada la zona, los operadores vivos deben reunirse en F durante cinco
segundos. Completar una acción con el operador equivocado no consume el objetivo:
P1 pertenece a Bravo, la red de cámaras y P2 a Charlie, y la puerta rotulada a
Alpha. Las acciones obligatorias se registran mediante eventos tipados y quedan
fuera de los ticks de IA y detección.

## Despliegue animado · Fase 4

Al cargar cualquiera de los diez niveles aparece una tarjeta de briefing antes
de que empiece la simulación. Resume la inteligencia del nivel, el plan sugerido,
P1, P2, el punto F y la orden concreta de Alpha, Bravo y Charlie. Las secciones
se revelan con un fundido y un desplazamiento breve. **OMITIR ANIMACIÓN** termina
la secuencia visual; **INICIAR OPERACIÓN** cierra el briefing y reanuda el juego.
El tiempo permanece pausado durante la lectura. La cámara y las órdenes tácticas
están desactivadas y la tecla Esc no abre el menú de pausa detrás del briefing.

Cada Systems resuelve su propio `SceneSet` en `CampaignCatalog`, así que los
briefings usan los mismos datos validados que el selector. El editor permite
recrear estas interfaces desde `Tools > Blackout Protocol > Campaign > Refresh
Tactical Briefings`. La tarjeta se presenta al reintentar una operación y al
avanzar al siguiente nivel.

Hay 53 escenas habilitadas: Bootstrap, MainMenu, Sandbox y diez conjuntos de cinco
capas aditivas. Cada mapa tiene dos NavMesh persistidos para Operator y Guard.
Systems enlaza gameplay y audio con su SceneSet propio. Los mapas nuevos no
reutilizan la oclusión ni los lightmaps de M01. Usan dos focos con sombra y luz
ambiental; no tienen todavía bake de GI/probes y arte final específicos.

Las patrullas y posiciones de interacción se aceptan únicamente si existe
suelo conectado a inserción y espacio físico libre. `SamplePosition` por sí solo
puede elegir polígonos aislados bajo un obstáculo sólido. El generador comprueba
altura, cápsula y `PathComplete`. La validación recorre todos los waypoints y
objetivos. Los indicadores del HUD están preasignados para hasta 18 observadores.

La detección conserva pesos 0,4/0,4/0,2, fórmula del GDD, visión a 10 Hz con seis
fases y luz a 5 Hz. La FSM conserva cuatro estados activos. La progresión no
incorpora asignaciones a esos ticks; su coste y GC global deben medirse antes
de certificar rendimiento para los mapas nuevos.

El playtest CSV y sus planos de entrada continúan limitados a M01. El selector
de campaña inicia práctica. En niveles nuevos se deshabilita ese recorder para
evitar registrar coordenadas de otra misión bajo el protocolo original.

## Herramientas y evidencia

- `Tools/Blackout Protocol/Campaign/Create Ten Levels`: regenera mapas de desarrollo.
  Exige editor detenido y escenas guardadas. Reemplaza las escenas generadas 2–10;
  no debe ejecutarse sobre cambios manuales sin conservarlos previamente.
- `Tools/Blackout Protocol/Campaign/Validate All Levels`: navegación, referencias,
  composición, poblaciones y presupuestos de focos e indicadores.
- `Tools/Blackout Protocol/Campaign/Refresh Tactical Briefings`: reconstruye las
  tarjetas animadas de briefing en las diez escenas Systems.
- `Tools/Unity/CampaignCommands.cs`: Generate, Validate y Build desde Pipeline.
- `Logs/Campaign/Levels.csv`: validación de navegación de las diez operaciones.
- `Logs/Campaign/Layouts`: planos ortográficos para revisar topología; no son
  capturas de gameplay ni prueba del acabado visual.

Las pruebas de campaña ejecutan las interacciones reales cerca de sus puntos de
aproximación y comprueban caminos completos, extracción, desbloqueo, avance,
derrota y reintento. Desactivan las amenazas para aislar ese flujo y usan Warp;
no sustituyen una partida completa caminando ni validan dificultad con personas.
Las pruebas Ghost/Asalto previas de M01 son evidencia separada.

No se certifican aquí 60 FPS en GTX 1060, ausencia global de GC, máquina limpia,
ni balance humano de los diez niveles. La candidata pública rc3 conserva su ZIP
y hash; esta ampliación se empaqueta como campaña alpha independiente.

## Verificación de esta entrega

Compilación en Unity 6000.5.6f1 y validación de las diez operaciones ejecutadas.
Pasaron 39 pruebas EditMode y 80 PlayMode (647,17 s), incluidas las rutas Ghost
(rango S) y Asalto (rango B) de M01 y las tres pruebas de campaña. Después se
reforzó únicamente la población de los niveles nuevos y se repitió su validación.
Los hashes de las cinco escenas de M01 y del sandbox permanecieron idénticos
a los de esa regresión; se conservan en `Logs/Campaign/OriginalScenePreservation.json`.
La repetición final de pruebas de campaña y el manifiesto de build se registran
por separado en `Logs/Campaign/CampaignTests.json` y `Logs/Campaign/Build.json`.

Se revisaron los diez planos ortográficos y la interfaz del selector; se corrigió
el solapamiento con Opciones. El desbloqueo está cubierto también con el HUD de
resultados deshabilitado. Las capturas de Game View documentan disposición de UI;
el nombre 1080 identifica el tamaño de salida y no certifica resolución nativa
de render ni rendimiento.

Repetición final: 3/3 pruebas de campaña superadas en 34.99 s, después de la distribución de guardias y de ajustar las colisiones de cilindros a sus mallas.

## Build y paquete local

`Builds/Campaign/BlackoutProtocol.exe`: Windows x64 Release 0.2.0-alpha.1,
53 escenas, cero errores y cero advertencias, 129.288.530 bytes.
El ZIP `Release/BlackoutProtocol-v0.2.0-campaign-alpha1-Win64.zip` contiene
345 archivos, ocupa 47.586.451 bytes y pasó la verificación AMD64, runtime Mono,
CRC y SHA-256 de todos sus archivos. SHA-256 del ZIP:
`c1173922604756fbc957889f814f82f7d52e2ce997443da4ff4cace1f901f492`.

Se abrió el Player local y se observaron el menú, el nivel 2 bloqueado, el rechazo
de su inicio, la carga de M01 y la pausa por botón. No se encontraron errores ni
excepciones al revisar su Player.log. La ventana quedó abierta en M01, pausada.
Esta prueba no certifica máquina limpia ni una partida nativa completa de las
diez operaciones. La publicación pública sigue en rc3; esta campaña alpha se
entrega localmente con su propio ejecutable y ZIP. El ZIP público rc3 conserva
su SHA-256 anterior.

## Fase 5 · Integración final y QA

La integración final corrigió el ciclo de activación del briefing bajo la raíz aditiva Systems, bloqueó Esc detrás de modales y verificó los diez niveles. Pasaron 81/81 pruebas PlayMode. El nuevo Player Windows x64 0.2.0-alpha.2 obtuvo 0 errores y 0 warnings; su build, ZIP local y pendientes de QA externa están registrados en [Phase5Validation.md](Phase5Validation.md). Alpha1 y la publicación rc3 no fueron sobrescritas.
