# Validación del hito M1

El Día 4 cierra el hito Squad Walks en Unity 6000.5.6f1. El ejecutable de desarrollo para Windows x64 está en `Builds/Day4/BlackoutProtocol.exe` y requiere los archivos de su carpeta. Desde el menú, entra al sandbox para controlar el escuadrón y probar la consola con clic derecho.

| Comprobación | Resultado |
| --- | --- |
| Compilación y validación de assets | Correctas. Se conservaron los dos NavMesh horneados y la distancia de parada de 0,15 m |
| Edit Mode | 20 aprobadas, 0 fallidas. FIFO, capacidad, cancelación, reemplazo, pausa, orden del plan y memoria de la cola |
| Play Mode | 25 aprobadas, 0 fallidas |
| Pasillo de 2 m | 10 de 10 recorridos completos con los tres operadores. Se probaron ambos sentidos, marcha, carrera, grupo y columna |
| Puerta de 1,1 m | Pasaron los recorridos individual y en columna. La regresión de muro comprobó que el operador lo rodea |
| Recuperación de ruta | Una ruta eliminada se recalculó y llegó al destino. Un bloqueo persistente agotó tres reintentos y cerró la orden |
| Interacción | El clic y Shift planifican la aproximación. La pausa congela el progreso, el segundo operador recibe aviso de ocupación y Hold libera la reserva. Destruir el objetivo permite que siga el waypoint siguiente |
| Build interna #1 | Windows x64 Development con Mono. 211 646 332 bytes según BuildReport, 0 errores y 489 avisos |
| Arranque fuera del editor | El Player se mantuvo activo 12 segundos en modo batch con Direct3D 12, sin excepciones de arranque detectadas |

La consola da un resultado visible al completar una interacción. Se usó para entregar el ciclo completo de Interact del Día 4, incluidos acercamiento, reserva y cancelación. El componente de consola depende de Game.Squad, que contiene el contrato IInteractable y el comando. Se revisaron los 11 asmdefs sin encontrar ciclos ni dependencias de gameplay en Core.

Se volvieron a medir 0 bytes administrados en el hilo de las pruebas después del calentamiento para 10 000 operaciones de cola y 200 pares de reemplazo y encolado de waypoints. Queda pendiente perfilar el GC del Player completo y comprobar el objetivo de 60 FPS en el equipo de referencia.

Los informes de Unity quedan en `Logs/Day4`. El registro de la build incluye avisos de shaders del paquete Sentis y de módulos reservados sin scripts. El arranque en batch y las pruebas Play Mode son comprobaciones separadas.
