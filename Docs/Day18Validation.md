# Día 18 · Auditoría y candidata de release

22 de noviembre de 2026. GDD v1.0, secciones 3.2, 3.3, 3.5, cronograma D18 y Apéndice A; skill persistente tactical-gdd-compliance aplicada. Candidata **v0.1-MVP-rc1**, versión de producto 0.1.0. El cierre técnico local se distingue del Go de M5, que sigue pendiente de evidencia externa.

## Correcciones

- Retirados AI Assistant e Inference tras comprobar dependencias de 303 assets propios; eliminada la configuración App UI residual. Se conserva AI Navigation. Desaparecen los fallos de suscripción y las advertencias de shaders de esos paquetes en la build final.
- El informe anterior del Día 17 decía Succeeded con un error: el mensaje procedía de un comando de diagnóstico no admitido ejecutado durante la build. Su puerta de aceptación ahora exige también cero errores. La candidata del Día 18 se compiló sin ese fallo.
- El validador de release ya no consulta CanStreamedLevelBeLoaded en Edit Mode. Comprueba habilitación, orden, duplicados, cantidades y modos Single/Additive desde los datos de autoría. El runtime conserva sus propias validaciones.
- La prueba de Escape aísla el comportamiento de foco del input y restaura los valores del objeto InputSettings conservado por el manager. No cambia el input del producto. La primera solución de clonar settings se descartó porque la descarga de escenas liberaba la referencia original; el fallo y su corrección se conservan en los logs.
- Reparados 18 símbolos de detección y seis HUD de operadores, incluidos los de raíces inactivas de M01. Tutorial bajo el banner de planificación, rótulos de luz separados de nombres y ayuda de columna por encima de los botones. Los generadores incorporan los mismos cambios.
- Build con preflight de disco y marcador de éxito escrito únicamente después de validar el informe. Empaquetado con comprobaciones de manifiesto, runtime, arquitectura, licencias, nombres de Windows, CRC y SHA-256.

## Evidencia ejecutada

| Comprobación | Resultado y archivo |
| --- | --- |
| Build Unity 6000.5.6f1 / Windows x64 | Succeeded, **0 errores y 0 advertencias**, 61,64 s; `Logs/Day18/Build.json` |
| Configuración | Mono, BuildOptions.None, ocho escenas; Bootstrap índice 0; 122.138.142 bytes |
| Edit Mode | **36/36**, cero fallos; `Logs/Day18/EditModeResults.json` |
| Play Mode final | **73/73**, cero fallos, omitidas o inconclusas; 625,83 s; `Logs/Day18/PlayModeResults.json` |
| Escape y modales tras corrección | 2/2; `Logs/Day18/ModalAfterFix.json` |
| Referencias serializadas | 84 assets, 222 GUID y ocho escenas / 2.273 objetos: cero referencias ausentes; `AssetAudit.txt` |
| Ensamblados | 12 sin ciclos; Core aislado; `Assemblies.txt` |
| Empaquetador | 6/6 pruebas, incluida negativa para build fallida/Development, arquitectura, licencias y rutas; `PackagingTests.txt` |
| Feedback local | Script ejecutado en VM aislada de Node: exportación UTF-8, ausencia de valoración conservada como null y formulario inválido rechazado; `FeedbackExportTests.txt`. La vista del HTML local en navegador no se comprobó: la herramienta rechazó file:// y no se eludió esa restricción |
| Layout | Sin textos TMP activos desbordados en las capturas M01/planificación; `Layout.txt`, revisión visual a 1920 × 1080 |
| ZIP | 46.584.731 bytes, 246 archivos fuente, CRC y todos los SHA-256 correctos; manifiesto externo en Release |
| Extracción | Los 246 archivos extraídos coinciden con SHA256SUMS.txt |
| Player extraído | Menú, carga aditiva M01, movimiento, pausa, opciones, controles, créditos, abandono, resultados F, reintento limpio, regreso al menú y salida normal; `NativeSmoke.json` y capturas |
| Log del Player | Sin excepciones de runtime ni fallos de carga coincidentes con los patrones registrados; `NativePlayer.log`. Diagnóstico D3D12 de interfaz de depuración no disponible, con render e interacción correctos |

La prueba nativa se realizó en esta laptop con RTX 4050 y Unity instalado, a la resolución de ventana actual de 1024 × 576. No es una prueba de máquina limpia ni una medición de 1080p/60 FPS. Espacio y Esc fueron confirmados físicamente por el usuario durante D16; esta ronda nativa utilizó botones en pantalla. No se inventa una nueva confirmación de teclado.

Regresión consolidada: **109/109 pruebas Unity**. Las rutas automatizadas de esta ronda completaron Asalto en 199,4 s de simulación con alerta 3/rango B y Ghost en 390,5 s con alerta 1/rango S. Estos tiempos corresponden al harness, no a la duración media humana de 8–15 minutos del Día 17. Las primeras ejecuciones fallidas se conservan como diagnóstico; el resultado vigente es PlayModeResults.json. No se cambiaron scripts ni escenas durante esta ejecución final.

Los contratos IDetectable, IInteractable y NoiseEvent, exposición 0,4/0,4/0,2, factores de detección, EventBus, FSM de cuatro estados, visión 10 Hz/seis fases y luz 5 Hz se conservan. No se añadieron funciones fuera del freeze del Día 15 ni placeholders de gameplay. Las asignaciones de sensores medidas en D17 siguen documentadas allí: cero en los ticks muestreados, con asignaciones observadas en otras transiciones/UI. No se certifica cero GC global por esta build.

## Entrega

- `Builds/Day18/BlackoutProtocol.exe`, con su carpeta completa.
- `Release/BlackoutProtocol-v0.1-MVP-rc1-Win64.zip`, README, controles, licencias, notas, formulario Feedback.html y protocolo de máquina limpia.
- SHA-256 del ZIP: `e3aa5a5c7df7db6f3ef707cf14736ea884c915081884bb27aaaf3bcaf976a1c3`.
- `Release/Media`: portada real 630 × 500, cuatro capturas reales 1920 × 1080 y GIF de 16 frames de práctica automatizada.
- `Docs/Retrospective-MVP.md`, `Docs/Post-MVP-Backlog.md` y `Docs/ReleaseChecklist.md`.

## Pendientes que impiden declarar M5 completo

1. Ejecutar 3–5 sesiones con al menos tres personas y dos entradas por persona. Medir finalización Normal ≥50 %, duración media 8–15 minutos, justicia ≥4/5 y bloqueos reales. La agenda está preparada; no hay resultados humanos.
2. Probar el ZIP exacto en Windows sin Unity instalado y completar `QA_MAQUINA_LIMPIA.md`.
3. Medir en GTX 1060 / 16 GB a 1080p: 60 FPS, carga <15 s, draw calls, luces visibles y picos de GC del Player. Las mediciones de Editor y esta RTX 4050 no certifican ese equipo.
4. Completar la carga de archivos e imágenes y publicar en itch.io. La ficha está guardada como **Draft** en https://itch.io/game/edit/5423478. Dos transferencias del selector de archivos quedaron bloqueadas por la herramienta de navegador; no hay ZIP ni imágenes cargadas y no se publicó una página vacía. Pasos y archivos exactos en `Release/PUBLICACION.md`.

Reproducción local: detener Play Mode; ejecutar `Day18Commands.Build` mediante Unity Pipeline, después `python Tools/Package-Release.py`. La regeneración sustituye la candidata existente; conservar el ZIP y hash usados por los testers antes de cambiar versión.
