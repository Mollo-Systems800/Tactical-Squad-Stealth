# Validación del Día 2

La entrega integra el escuadrón en el sandbox del Día 1 y mantiene el flujo Bootstrap → menú → sandbox → menú. El modelo Generic de desarrollo y sus animaciones propias fueron autorizados por el usuario en sustitución de assets Mixamo externos para esta entrega.

| Comprobación ejecutada | Resultado |
| --- | --- |
| Compilación C# con Unity 6000.5.6f1 | Sin errores |
| Edit Mode | 19 pruebas aprobadas, 0 fallidas, 0 omitidas |
| Play Mode | 6 pruebas aprobadas, 0 fallidas, 0 omitidas |
| Bindings | Todas las rutas de controles resuelven contra dispositivos Keyboard/Mouse; Ctrl+A admite ambos Ctrl |
| Selección | 1/2/3, ciclo, todos, clic, arrastre inverso, selección aditiva y bloqueo de gestos iniciados sobre UI |
| Perfiles | Alpha 100 HP / velocidad ×0.92 / ruido ×1.2; Bravo 80 HP / ruido ×0.7; Charlie 90 HP; valores de armadura conservados |
| Velocidad | Caminar 2.2 m/s; Alpha 2.024 m/s |
| Animación | El parámetro Speed responde a la velocidad real y los huesos del rig cambian de orientación durante el movimiento |
| Movimiento grupal | Los tres operadores llegan a posiciones separadas; no compiten por un único punto de parada |
| Puerta y muro | Paso real por puerta de 1.1 m; la ruta rodea el muro en vez de cruzarlo |
| Orden inválida | Rechaza el nuevo destino y mantiene el movimiento previo |
| Dos destinos consecutivos | La segunda orden recalcula desde la llegada anterior, sin regresar al origen de la primera ruta |
| Cola | FIFO, capacidad, duplicados, reemplazo, cancelación reentrante y liberación comprobados |
| Memoria de la cola | 0 bytes administrados en 10 000 ciclos tras calentamiento |
| Solicitudes de navegación | 0 bytes administrados en 200 solicitudes y reemplazos tras calentamiento |
| Regresión de escenas | Tres ciclos menú/sandbox/menú conservan un solo servicio persistente y un solo rig de cámara |
| Grafo de módulos | 11 asmdefs, sin ciclos ni referencias de proyecto ausentes; Core sin dependencias de gameplay |
| Build Windows x64 Development / Mono | Correcta, 0 errores; BuildReport informa 211 571 360 bytes |
| Arranque fuera del editor | Player ejecutado 15 segundos sobre RTX 4050 Laptop; sin excepciones ni errores de carga detectados; instancia de prueba cerrada |
| Inspección visual | Captura del sandbox revisada: operadores, nombres, selección y tarjetas presentes |

La build conserva 490 avisos: variantes de shaders de Unity Inference/Sentis, paquete preexistente, y los cinco módulos previstos que aún no tienen scripts (AI, Stealth, Interaction, Combat y Mission). No hay errores de compilación ni avisos de C# del código de esta entrega. No se retiraron paquetes existentes para ocultar los avisos.

El ejecutable está en `Builds/Day2/BlackoutProtocol.exe` y necesita los archivos asociados de esa carpeta. Los informes locales se guardan en `Logs/Day2`: `EditModeTests.json`, `PlayModeTests.json`, `Generation.txt`, `Validation.txt`, `Build.txt`, `PlayerStartup.log` y `Squad.png`. Builds y Logs están excluidos de Git.

Los resultados de memoria corresponden a las operaciones indicadas, no al frame completo del Player. Sigue pendiente acreditar 60 FPS a 1080p en la GTX 1060 de referencia y medir el presupuesto de GC de toda la misión. El arranque fuera del editor tampoco sustituye un playtest interactivo completo en una máquina limpia.

La cola y sus comandos de movimiento ya funcionan por API. Los controles de pausa táctica, posturas, correr, Hold y waypoints con Shift se integrarán en D3. InteractCommand y las interacciones pertenecen a su fase posterior; se conserva el contrato IInteractable exacto, sin métodos vacíos que simulen esas funcionalidades.
