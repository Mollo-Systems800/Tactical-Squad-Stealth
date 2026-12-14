# Día 17 · Validación técnica y playtest

Revisión del 22 de noviembre de 2026. Unity 6000.5.6f1, Windows x64.

## Implementación

- Perfiles Normal y Hard mediante ScriptableObjects con los seis parámetros del GDD. El modificador de daño recibido ajusta el TTK conservando armas, armaduras y salud por rol.
- Aplicación antes de activar la población y los sistemas de M01. Los alcances de percepción, consulta física y visualización usan la misma dificultad y conservan los modificadores de estado de la FSM.
- Sesiones locales explícitas con identidad anónima, intentos distintos al reintentar y separación de Human, Automated y Practice.
- CSV de tiempo, alertas, KIA, rutas, entradas y objetivos. Registro acotado, saturación explícita, escritura asíncrona y resumen publicado como commit final.
- Cinco ayudas contextuales, controles ampliados y valoración opcional de justicia entre 1 y 5.
- Protocolo, plantilla de notas y analizador con umbrales del GDD, cobertura de participantes, rutas, integridad y bloqueos reportados.

## Auditoría de arquitectura

Los contratos `IDetectable`, `IInteractable` y `NoiseEvent` permanecen intactos. Se conserva la exposición de cabeza 0.4, torso 0.4 y pies 0.2, los cuatro estados de guardia, la visión a 10 Hz con seis desfases y el muestreo de luz a 5 Hz. El medidor mantiene su gracia de un segundo y decaimiento de 15 puntos/s. Hard ralentiza el decaimiento de la alerta global mediante duración dividida por 0.7.

El grafo conserva 12 ensamblados y no tiene ciclos. Core sigue aislado de los módulos de gameplay. Los eventos de telemetría usan suscripciones tipadas con limpieza al desactivar o descargar. La configuración y la reserva de buffers ocurren al cargar la misión. Las tareas CSV reciben valores inmutables y no llaman a APIs de Unity.

El alcance conserva el feature freeze y añade únicamente el trabajo previsto para el Día 17. Los refuerzos son Should y no forman parte de esta entrega. Normal mantiene sus valores originales hasta disponer de resultados humanos para justificar otro balance.

## Evidencia disponible

| Verificación | Resultado |
| --- | --- |
| Compilación de scripts en Unity | Sin errores C# |
| Validación de escenas y perfiles D17 | Pasa |
| Edit Mode | 36/36 |
| Integración D17 | 4/4 |
| Regresión completa de Play Mode | 73/73 |
| Integración tras regenerar dos veces la interfaz | 4/4 |
| Validadores acumulados D1–D16 | Pasan |
| Analizador Python | 6/6 |
| Dependencias de ensamblados | 12, sin ciclos |
| Muestreo de rutas tras calentamiento | 0 bytes en 1.000 llamadas / 3.000 muestras, hilo llamador |
| Profiler con telemetría activa | Tres escenarios, 176 frames analizados por escenario |
| GC en ticks de registro, visión, detección, luz y oído | 0 bytes en los descendientes muestreados |
| Pausa máxima de GC en esas capturas | 0.0033 ms; cero frames por encima de 2 ms |
| Carga MainMenu a M01 en Editor | 2.700 s en esta captura |
| Build Windows D17 | Pendiente de ejecución |
| Comprobación visual del Player D17 | Pendiente |

La integración comprueba Hard en sensores, reacción, daño y decaimiento de alerta, pausas sin avanzar tiempo ni posiciones, CSV al terminar y descargar, reintentos con nueva identidad, saturación visible, bajas finales incluyendo el golpe de derrota y bloqueo de controles detrás de modales. La prueba de CSV usa cultura francesa para comprobar los decimales invariantes y simula un destino inválido para verificar que una escritura fallida no publica un resumen exitoso.

Los resultados están en `Logs/Day17`. La medición directa de asignaciones cubre `SampleRoute` después de 64 llamadas de calentamiento. Excluye inicialización, transiciones de UI y las tareas de escritura. No certifica cero asignaciones en todo el Player.

Las capturas del Profiler cubren infiltración, conos visibles y contacto. Se observaron asignaciones en los descendientes de `Guard.Tick` durante la muerte de un operador, limpieza de delegates y actualización de textos. Parte de las cadenas de TextMesh Pro procede de `InternalTextBackingArrayToString`, llamado dentro de `#if UNITY_EDITOR` en el paquete instalado. Se observaron 1.210 bytes bajo Guard.Tick y 2.628 bytes bajo Presentation.Feedback en contacto. Estos datos no permiten afirmar cero GC global. La telemetría y los sensores registraron cero asignaciones en los tramos muestreados.

La captura se realizó en un portátil RTX 4050, Ryzen 7 7435HS y 16.068 MB de RAM, con target de cámara 1920×1080 y contadores del Editor. Los frames completos incluyen pausas largas del Editor. La mediana fue 15.011 ms en infiltración y 19.449 ms en contacto, con p95 de 180.990 ms y 114.328 ms respectivamente. No se certifican 60 FPS sostenidos. Los draw calls máximos de infiltración fueron 849. Las métricas por marcador y las capturas originales están en `InfiltrationCpuGc.txt`, `ConesCpuGc.txt`, `ContactCpuGc.txt` y sus archivos `.raw`.

Se revisaron las cuatro capturas de menú, controles, tutorial y resultados del Editor. Los textos propios del Día 17 no dispararon el detector de desbordamiento. El diagnóstico también señaló 14 símbolos de indicadores de detección anteriores al Día 17, cuyos objetos permanecen activos con visibilidad por CanvasGroup. Esto no equivale a una validación visual del ejecutable Windows.

## Límite de ejecución encontrado

La revisión automática bloqueó `editor.playmode stop` por un límite de uso. El mensaje especifica que la revisión no pudo completarse por cuota y que no es una determinación de inseguridad. El comando no se ejecutó. El Editor quedó en Play Mode tras la captura de resultados automatizada. La build del Día 17 y su prueba nativa no se ejecutaron, y no se afirma que existan.

El paso de compilación está preparado en `Tools/Unity/Day17Commands.cs`, con entrada `Day17Commands.Build`. La agenda y el procedimiento para continuar están en `Docs/Day17Sessions.md`.

## Cierre humano pendiente

El usuario solicitó preparar las sesiones y no ha proporcionado resultados de jugadores. La agenda prevé tres personas con dos rutas por persona en `Docs/Day17Sessions.md`. Los intentos automatizados están identificados como Automated y no cuentan para finalización, duración ni justicia. `HumanReadiness.json` muestra PENDING al analizar esos registros.

Para cerrar el Día 17 deben realizarse entre 3 y 5 sesiones con al menos 3 personas, al menos dos rutas por persona y notas de cada intento. Se requieren finalización Normal de al menos 50 %, duración media de 8 a 15 minutos y justicia de detección de al menos 4/5. Debe verificarse además ausencia de bloqueos reportados. El procedimiento está en `Docs/Day17Playtest.md`.

La medición a 60 FPS en GTX 1060 / 16 GB y la prueba en máquina limpia requieren ese hardware y entorno. Las sesiones de prueba automatizada y la validación en el equipo de desarrollo no sustituyen esas verificaciones.
