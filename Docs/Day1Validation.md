# Validación del Día 1

Verificación realizada el 4 de noviembre de 2026 con Unity 6000.5.6f1 sobre el proyecto local.

| Comprobación | Resultado |
| --- | --- |
| Compilación de scripts en Unity | Aprobada, sin errores de C# |
| Grafo de ensamblados | 11 asmdefs, incluidas herramientas y tests; sin ciclos ni referencias de proyecto ausentes; Core sin dependencias de gameplay |
| Pruebas Edit Mode | 7 aprobadas, 0 fallidas, 0 omitidas |
| Prueba Play Mode | 1 aprobada; tres ciclos menú/sandbox/menú con un único GameManager y un único rig de cámara |
| Memoria del cálculo de cámara | 0 bytes administrados en 10 000 pasos después del calentamiento |
| NavMesh de Operator y Guard | Cuatro rutas completas por agente, puerta transitada en línea recta, muro bloqueante y 51 muestras de suelo por agente |
| Áreas de NavMesh | Door horneada en el paso; costes Door 2 y Restricted 3 verificados |
| Configuración de agentes | Radio 0.35 m, altura 1.8 m, escalón 0.4 m, pendiente máxima 40 grados |
| Escenas y referencias | Sin componentes con script ausente; Bootstrap en índice 0; perfil de cámara válido |
| Build Windows x64 Development / Mono | Correcta, 0 errores; tamaño informado por BuildReport: 211 349 977 bytes |
| Arranque del Player fuera del editor | Ejecutado durante 15 segundos en RTX 4050 Laptop; sin excepciones administradas detectadas en el registro; instancia de prueba cerrada al terminar |
| Inspección visual | Captura del sandbox en Play Mode revisada; HUD, geometría y cámara presentes |

La build informa 490 avisos: 485 variantes de shaders de Unity Inference/Sentis, paquete que ya existía en el proyecto, y 5 ensamblados de módulos futuros que todavía no contienen scripts. Los avisos de shaders aparecen en ConvGeneric y en shaders Hidden/Sentis. Los módulos reservados son AI, Stealth, Interaction, Combat y Mission. No se eliminaron paquetes existentes para silenciar estos avisos.

La captura y los informes completos se guardan localmente en `Logs/Day1`: `Sandbox.png`, `EditModeTests.json`, `PlayModeTests.json`, `Generation.txt`, `Validation.txt`, `Build.txt` y `PlayerStartup.log`. La carpeta está excluida de Git. El ejecutable y sus archivos asociados están en `Builds/Day1`, también excluida de Git.

La medición de memoria cubre el cálculo de TacticalCameraState, no el frame completo ni futuras consultas de IA. El arranque del ejecutable no sustituye una sesión interactiva de playtest. No se ha acreditado todavía el objetivo de 60 FPS a 1080p en la GTX 1060 de referencia ni el presupuesto completo de GC de la misión final; requieren profiling específico cuando exista esa carga de gameplay.
