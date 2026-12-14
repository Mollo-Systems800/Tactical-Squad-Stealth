# Hito M3 en el sandbox

La build interna #3 se genera en `Builds/Day11/BlackoutProtocol.exe`. Ejecuta el archivo con sus datos en la misma carpeta y elige **Entrar al sandbox**.

- Pulsa **Q** sobre un objeto o mantén **clic derecho** para abrir el radial. Selecciona con el ratón o con **1–8**. Si lo abriste manteniendo el botón, también puedes soltar sobre un sector. Mantén **Shift** al abrir para encolar las órdenes que lo admiten. La cámara orbita con el botón central.
- La tarjeta de cada operador muestra identidad, HP, postura y actividad. El HUD añade munición, reglas de fuego, alerta global con temporizador y objetivos plegables con **O**. Los botones inferiores abren la pausa, los conos y los objetivos.
- Sobre el operador aparecen el nivel de luz, el daño y la barra de interacción. **X** en esa barra ejecuta Mantener posición y cancela las órdenes de ese operador. Los pasos y las acciones ruidosas dibujan el radio del último evento bajo su emisor durante 0,75 s de simulación.
- **V** alterna los conos de guardias y cámara. Los guardias usan colores de Patrulla, Sospecha, Búsqueda y Combate. Una flecha de borde indica amenazas activas fuera del encuadre.

El radial muestra entre seis y siete sectores según el contexto. Las opciones que el operador principal no puede ejecutar aparecen deshabilitadas. La variante no letal usa la misma distancia, ángulo, duración y ruido del Día 9. Conserva los HP del guardia y lo deja inconsciente, sin percepción ni combate, con el cuerpo en BodyRegistry. La marca manual identifica a un guardia y se borra al neutralizarlo.

## Objetivos de práctica

**P1 Manifiesto** requiere 5 s, o 3 s con Charlie. **P2 Baliza** requiere 4 s. El panel muestra un resultado de entrenamiento cuando ambos quedan completados. **S1 Alarma** y **S3 Tarjeta** reflejan los dispositivos del sandbox. La extracción y la calificación de la misión se implementan en el Día 13. Las fichas de identidad usan iniciales de operador.

## Verificación

Unity 6000.5.6f1 compiló el código y validó una escena con un radial, dos objetivos, tres conjuntos de feedback y cuatro conos. Las tres pruebas específicas de Play Mode pasaron. Cubren pausa y órdenes desde el radial, cancelación desde la barra, los dos objetivos, marcado y neutralización no letal, conos y feedback de ruido y daño.

La build final de desarrollo Windows x64 se generó con 0 errores. El informe de la compilación incremental registra 212 064 667 bytes y 0 avisos. El ejecutable permaneció abierto durante 12 s fuera del editor sin excepciones de arranque detectadas. La verificación de las interacciones y la vuelta al menú se hizo en Play Mode. La primera regresión detectó una referencia destruida al limpiar un anillo. Se corrigió la limpieza del HUD durante la descarga y se regeneró la build. Pasaron 27 de 27 pruebas de Edit Mode y 58 de 58 de Play Mode en la regresión completa. La comprobación visual posterior detectó un CanvasRenderer ausente en los sectores. Tras corregirlo, pasaron las tres pruebas de UI, incluida la selección de un sector mediante el raycast real de uGUI. La regresión cubrió las cuatro calibraciones de detección, 30 ciclos de guardia con 90 transiciones, los seis TTK ideales y el regreso al menú.

Se verificó que los 11 ensamblados forman un grafo acíclico y que Game.Core carece de dependencias de gameplay. El Profiler de Play Mode capturó 221 frames con los conos visibles. Las 158 muestras de visión promediaron 0,019 ms, las 158 del dibujo de conos 0,034 ms y las 884 del medidor 0,0013 ms. Los tres marcadores registraron 0 muestras `GC.Alloc` descendientes. El hilo principal del editor registró asignaciones fuera de esos marcadores. El frame completo del Player queda por perfilar. Los informes se guardan en `Logs/Day11`.
