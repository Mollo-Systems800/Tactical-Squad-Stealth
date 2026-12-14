# Día 16 · QA, triage y profiling

El pase comenzó el 20 de noviembre de 2026 y se revisó el 22 de noviembre después de los fallos del Editor. El contenido de M4 está congelado. Los cambios corrigen la interacción con diálogos y preparan recursos que el primer contacto creaba durante la simulación.

## Checklist de QA

| Área | Verificación | Evidencia local |
| --- | --- | --- |
| Movimiento | Selección, rutas, columna, planificación en pausa, cancelación y navegación de las tres entradas | PlayModeBaseline.json, Day2–4 y Day12 |
| Sigilo | Exposición ponderada, oclusión, luz, escenarios A–D, decaimiento y ruido con paredes | EditMode.json, Day5–7 |
| FSM | Patrol, Suspicion, Search y Combat, regreso a patrulla, neutralización y alarma | Day7, Day8 y Day10 |
| Puertas | Apertura automática y manual, reserva exclusiva, cancelación, ganzúa, tarjeta y brecha | Day9 y Day13 |
| Combate | TTK, reacción, armadura, cobertura, recarga, ROE, bajas y derrota | Day8 y Day10 |
| UI | Radial, HUD, opciones, créditos, pausa y bloqueo del teclado por el diálogo activo | Day11, Day15 y Day16ModalTests |
| Objetivos | P1/P2, secundarios, extracción, rangos, Reintentar y vuelta al menú | Day13 |
| Arquitectura | Grafo de 12 ensamblados sin ciclos, Core sin dependencias del gameplay, contratos y ausencia de placeholders core | StaticAudit.json y EditMode.json |

La regresión del 22 de noviembre completó 68/68 pruebas de Play Mode y 27/27 de Edit Mode. Después del ajuste final de preparación de física, las seis pruebas de misión y las 27 de Edit Mode volvieron a pasar. Ghost terminó con tres extraídos, alerta máxima 1 y rango S en 390,4 s de simulación. Asalto terminó con alerta máxima 3 y rango B en 199,5 s en esa última pasada. El test específico de foco falló antes de la corrección y pasó después. También pasaron las dos pruebas finales de diálogos, incluida una nueva que envía Escape por Input System y comprueba opciones anidadas y conservación de la pausa táctica. La auditoría de assets comprobó 82 archivos serializados, 213 GUIDs externos, las 8 escenas de build y 2247 objetos sin scripts ni referencias faltantes. Los informes quedan en `Logs/Day16`.

## Triage

Se considera P0 un fallo que impide arrancar o ejecutar el proyecto. P1 bloquea la misión o rompe una función central. P2 degrada el comportamiento o rendimiento con una forma de continuar. P3 afecta a presentación o diagnósticos de menor impacto.

| ID | Prioridad | Reproducción y corrección | Estado |
| --- | --- | --- | --- |
| QA16-001 | P1 | Pulsar Pausa en el HUD, abrir el menú con Esc y enviar Submit al botón que conserva el foco reanudaba la simulación detrás del menú. ModalInputScope limita la interacción al diálogo activo y restaura foco y controles al cerrarlo. Cubre opciones anidadas, abandono y resultados. | Corregido y probado |
| QA16-002 | P2 | El primer raycast de audición creaba wrappers administrados de Collider, Transform, GameObject y Rigidbody. MissionBootstrap prepara y retiene esas referencias después de activar y sincronizar la física de M01. | Corregido, cero GC.Alloc bajo audición en el perfil final |
| QA16-003 | P2 | El primer mensaje de radio ampliaba los buffers de TextMesh Pro. MissionFeedbackHud prepara capacidad para 160 caracteres por línea durante Awake. | Corregido, sin ampliaciones de buffers en el perfil posterior |
| QA16-004 | P2 | Cada aviso de daño activaba de nuevo el GameObject del texto y registraba callbacks de TMP. OperatorFeedback prepara el texto y cambia su transparencia para mostrarlo u ocultarlo. | Corregido y probado, sin reactivaciones en el perfil posterior |
| QA16-005 | P3 | Las pistas de cámara y el nombre de misión del menú se superponían con los botones. Day16Commands.Apply recoloca ambos bloques de texto. | Corregido en la escena de menú |

## Recuperación del Editor

El registro anterior contiene un cierre fatal al guardar un archivo temporal porque el disco estaba lleno. El registro de importación también contiene dos fallos de memoria en trabajadores que procesaban el índice `UnityEditor.Search:ASIAI0B`. Se retiraron 12 capturas de profiling derivadas y antiguas, que ocupaban 1.447.946.173 bytes. Se conservaron los informes y las tres capturas más recientes del Día 16.

Se desactivaron el índice predeterminado de propiedades de Unity Search y la indexación al iniciar el Editor. La configuración anterior está respaldada en `Logs/Day16/EditorRecovery`. La opción corresponde al índice de búsqueda del Editor. [Implementación de Unity Search](https://github.com/Unity-Technologies/UnityCsReference/blob/master/Modules/QuickSearch/Editor/Indexing/SearchDatabase.cs)

La reparación se puede volver a aplicar con Play Mode detenido mediante `Day16EditorRecovery.Apply` desde `Tools/Unity/Day16EditorRecovery.cs`. Estos ajustes locales se guardan en UserSettings, que Git ignora.

## Perfil final

Las capturas de infiltración y conos contienen 360 fotogramas cada una. La captura final de contacto del 22 de noviembre empieza después de confirmar alerta 3 y contiene otros 360 fotogramas. El análisis utiliza 356 fotogramas del hilo principal por captura, tras descartar el inicio. En el contacto hubo bajas reales y terminó con nueve guardias, trece sensores y un operador disponible.

| Marcador durante contacto | Media por fotograma | GC.Alloc descendientes |
| --- | --- | --- |
| Visión | 0,0681 ms | 0 |
| Detección | 0,0225 ms | 0 |
| Luz | 0,0059 ms | 0 |
| Audición | 0,0020 ms | 0 |
| Conos visibles | 0,1453 ms | 0 |

La recogida incremental de memoria alcanzó 0,003 ms por fotograma en el contacto final. Ninguna de las capturas analizadas superó 2 ms de GC. Los máximos de draw calls fueron 860 en infiltración, 871 con conos y 530 en contacto. La carga local de MainMenu a M01 fue de 0,947 s.

El marcador de guardias conserva 2056 bytes de asignaciones descendientes en el contacto, asociados a la limpieza por bajas y a la presentación de TMP en el Editor. La radio conserva 5674 bytes de asignaciones descendientes de TMP en el Editor. Las rutas de ampliación de buffers y reactivación del texto de daño desaparecieron. Estas medidas describen las capturas y sus rutas de eventos. La captura final del Editor tuvo una mediana de 20,035 ms y p95 de 22,086 ms por fotograma, por lo que la comprobación de rendimiento sostenido del Player y del hardware de referencia sigue abierta.

## Build Windows y comprobación nativa

La build final está en `Builds/Day16/BlackoutProtocol.exe`. Su informe registra 147.821.135 bytes, cero errores y 485 advertencias de shaders de `com.unity.ai.inference`. La carpeta completa ocupa aproximadamente 148,4 MB. Se distribuye con todos sus archivos.

El Player arrancó con Direct3D 12 en la RTX 4050 Laptop. Se comprobaron visualmente el menú corregido, la carga de M01, una orden real de movimiento con animación y anillo de ruido, pausa desde el HUD, opciones durante la misión, confirmación de abandono, resultados y Reintentar. El registro copiado a `Logs/Day16/WindowsPlayer.txt` no contiene excepciones del juego. Incluye el aviso del driver `failed to query info queue interface (0x80004002)` durante la inicialización D3D12. La captura de la misión está en `Logs/Day16/WindowsM01.png`.

La automatización de teclas del escritorio no proporcionó una confirmación visual fiable de Espacio y Escape en el Player. Escape se comprobó por eventos de Input System en las dos pruebas de diálogos del Editor. El 22 de noviembre de 2026, el usuario confirmó físicamente en la build final que Espacio pausa la simulación y Escape abre el menú. La comprobación de teclado en el ejecutable queda aprobada por esa prueba del usuario.

El Editor quedó abierto en `00_Bootstrap`, con las escenas guardadas. El índice de búsqueda se encuentra desactivado y `indexOnEditorStartup` está en false. Las validaciones acumuladas D1–D15 y los nueve ámbitos de interacción modal pasaron. Al cerrar la revisión había aproximadamente 4,4 GB libres en C, después de finalizar la limpieza temporal de la build. El espacio disponible sigue siendo reducido para nuevas importaciones o builds grandes.

## Reproducción

Después de regenerar las escenas con las herramientas de los días anteriores, aplica la corrección de UI del Día 16. Guarda primero las escenas que estés editando.

```powershell
unity command --project-path . script run --file Tools/Unity/Day16Commands.cs --entry Day16Commands.Apply --timeout 90
unity command --project-path . script run --file Tools/Unity/Day16Commands.cs --entry Day16Commands.Validate --timeout 120
unity command --project-path . script run --file Tools/Unity/Day16AssetAudit.cs --entry Day16AssetAudit.Run --timeout 120
unity command --project-path . test run --mode editor --filter Game.EditModeTests --filter_type assembly --async_tests true
unity command --project-path . test status
unity command --project-path . test run --mode playmode --filter Game.PlayModeTests --filter_type assembly --async_tests true
unity command --project-path . test status
```

Para capturar el perfil local, inicia Play Mode y ejecuta `Day16Profile.Capture` desde `Tools/Unity/Day16Profile.cs`. Espera a que `Logs/Day16/ProfileStatus.txt` indique `Completed`, detén Play Mode y ejecuta `Day16ReadProfile.Read` desde `Tools/Unity/Day16ReadProfile.cs`. El análisis descarta los cinco primeros fotogramas de cada captura. Los scripts de QA están fuera de Assets.

La captura utiliza un target de cámara de 1920 × 1080 y el hardware local RTX 4050 Laptop, Ryzen 7 7435HS y 16 GB. Los contadores incluyen trabajo del Editor. La comprobación de 60 FPS sostenidos en una GTX 1060 y la prueba en una máquina limpia siguen pendientes para la validación de release.
