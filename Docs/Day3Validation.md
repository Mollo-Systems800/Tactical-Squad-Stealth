# Validación del Día 3

La integración se probó en Unity 6000.5.6f1, en el sandbox de 40 × 40 m. Se revisaron el estado existente de los Días 1 y 2 y sus pruebas de regresión. La generación del Día 3 conserva el bake, los perfiles y el rig Generic autorizado.

| Comprobación ejecutada | Resultado |
| --- | --- |
| Compilación C# | Correcta, sin errores |
| Validación del sandbox y los prefabs | Correcta; conserva ambos NavMesh y detecta reloj, HUD, input, emisor y arco de Hold |
| Edit Mode | 19 aprobadas, 0 fallidas, 0 omitidas |
| Play Mode | 12 aprobadas, 0 fallidas, 0 omitidas |
| Pausa y waypoints | Tres destinos emitidos por la ruta de input, unidos y numerados antes de reanudar. Los tres se alcanzan en orden. Un destino inválido no borra el plan |
| Cámara y ciclo de escena | La cámara renderizada se desplaza con el reloj detenido. Salir del sandbox en pausa restaura timeScale. Tres ciclos menú/sandbox/menú conservan un único servicio persistente |
| Postura y ruido | Se comprobaron las velocidades de Alpha agachado y corriendo, el descenso de la cabeza, los factores de postura, los radios de pasos de ambas marchas y el silencio en reposo y en pausa |
| Hold | Cancela el movimiento activo y el waypoint pendiente, conserva posición al reanudar y permite salir de Hold con una orden nueva |
| Columna | Bravo lidera a Alpha y Charlie a través de la puerta de 1,1 m. Los seguidores conservan su orden. Hold sobre el líder detiene al grupo |
| Memoria de la planificación | 0 bytes administrados en el hilo medido durante 200 pares de reemplazo y encolado con previsualización, tras calentamiento |
| Inspección visual | Se revisó la captura con banner de pausa, cola numerada y ruta continua visible |

El cronograma del Día 3 enumera los modos en un orden que no coincide con sus velocidades. Se aplicó la tabla detallada 2.2.4 del GDD: agachado 1,4 m/s, caminar 2,2 m/s y correr 4,8 m/s. Se mantienen los modificadores por operador. Los radios base son 2, 6 y 14 m; se escalan por rol y superficie. La rampa de entrenamiento usa la categoría metal o grava. El gizmo en Play muestra el radio del último paso.

La auditoría corrigió la cancelación de órdenes pendientes, que podían detener al agente sin haber comenzado, y separó en el HUD un destino nuevo rechazado de una ruta activa que falla. Play Mode también detectó velocidad residual al reanudar después de Hold; el anclaje del agente corrigió ese desplazamiento.

Los informes locales están en `Logs/Day3/EditModeTests.json` y `Logs/Day3/PlayModeTests.json`, con la captura `Logs/Day3/Plan.png`. La medición de memoria cubre la planificación en el editor. Quedan por medir el presupuesto de GC y los 60 FPS del Player completo en el hardware de referencia. La build interna #1 corresponde al Día 4.
