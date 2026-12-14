# Validación del Día 5

El sandbox integra un guardia con rig Generic y ruta en bucle de tres puntos en el lado oeste. Pulsa **V** para ver el cono foveal y las franjas periféricas, incluso durante la pausa táctica. En la vista Scene, selecciona el guardia para ver los gizmos de visión.

| Comprobación | Resultado en Unity 6000.5.6f1 |
| --- | --- |
| Compilación y pruebas | Compilación sin errores. 20 pruebas Edit Mode y 30 Play Mode aprobadas |
| Assets | Prefab Guard y los tres tramos del NavMesh validados. Atajo V y capas comprobados |
| Patrulla | El agente tiene velocidad de 1,5 m/s. Recorre los tres puntos, gira durante la espera y vuelve al primero |
| Pausa y cadencia | Se congelan el giro y las muestras en pausa. En marcha se verifican 10 Hz y seis fases separadas 1/60 s. Los intervalos perdidos se omiten |
| Exposición | 1,0 a cielo abierto. Con el operador agachado detrás de la cobertura baja, solo queda visible la cabeza y la exposición es 0,4. La cobertura alta y el muro bloquean los tres puntos |
| Overlay | Se alterna en pausa. El rayo central del cono se recorta en la cara de la cobertura alta |
| Memoria del sensor | 0 bytes administrados en el hilo de la prueba durante 1 000 capturas con tres operadores, tras el calentamiento |
| Dependencias | 11 asmdefs, sin ciclos ni dependencias de gameplay en Core |

La capa Operators delimita los candidatos y Environment e Interactables aportan los obstáculos. La zona de presencia tiene prioridad, seguida de la foveal y la periférica. El overlay proyecta el alcance horizontal a la altura de los ojos. La exposición de cada operador se decide mediante sus tres rayos ponderados. Los marcadores del Profiler permiten medir por separado las capturas y el coste opcional del overlay.

La primera pasada de Play Mode detectó que la prueba de cámara en pausa dependía del foco del editor para recibir el teclado simulado. La prueba ahora inyecta la orden de cámara después de la lectura de dispositivos y sigue comprobando el movimiento de la cámara renderizada con el reloj de juego detenido.

Los informes de Unity se guardan en `Logs/Day5`. La medición de memoria cubre el sensor, y quedan por perfilar el Player completo y el coste con el número máximo de guardias. El medidor acumulado y la calibración de iluminación corresponden al Día 6.
