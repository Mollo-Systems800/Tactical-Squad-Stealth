# Validación del hito M2

El sandbox contiene tres guardias con rutas propias y fases de visión distintas. El HUD muestra salud y alerta. **F1** abre el panel de estado y medidor de cada guardia. Cuando caen los tres operadores, se muestra la derrota y se pausa la simulación. El menú del sandbox permite volver a empezar.

El combate de este hito usa la SMG estándar del guardia. Dispara a 800 RPM tras el retardo de reacción y aplica 22 puntos de daño a corta distancia. Se verifica línea de tiro antes de aplicar daño. Los guardias pueden reservar una cobertura alcanzable y disparar por encima. El grito transmite contacto confirmado hasta 25 m. Los guardias situados a más de 25 m y hasta 30 m acuden al lugar para buscar.

La alerta global desciende de 3 a 2 tras 45 s sin contacto, de 2 a 1 tras 60 s y de 1 a 0 tras 30 s. El evento de alarma fija el nivel 3. M2 valida el evento directamente. El sandbox aún carece de un panel de alarma interactuable y los guardias que convergen ejecutan su búsqueda de forma individual.

## Pruebas en Unity

- **Edit Mode**. Pasaron las 27 pruebas.
- **Play Mode**. Pasaron las cuatro pruebas nuevas de M2 y las calibraciones A–D del Día 6. La pasada inicial registró 43 de 45 aprobadas. Las dos pruebas heredadas que fallaron tenían márgenes de temporización sensibles al tamaño de frame con el reloj acelerado.
- **Repetición del Día 7**. Pasaron las cinco pruebas, con 30 ciclos sobre NavMesh y 90 transiciones. Los ensayos comprueban el último frame anterior al plazo y el primero que lo alcanza. El ciclo usa pasos de simulación de 0,2 s. La prueba de un solo estímulo aísla el primer paso audible de Bravo.
- **Combate**. La prueba atraviesa el flujo real de confirmación y disparo. Comprueba el retardo Normal de 0,6 s, cinco impactos contra 100 HP sin blindaje y un tiempo del primer impacto a la baja de 0,30 s dentro de la tolerancia del 15 %. También verifica que el muro bloquee el daño, que una cobertura válida se libere al desactivar al guardia y que la derrota requiera los tres KIA.
- **Memoria**. Se midieron 0 bytes administrados en el hilo de prueba durante 1 000 eventos de oído y 1 000 ticks de búsqueda del Día 7 después del calentamiento. Los casos de visión y detección de los días 5 y 6 también conservaron sus verificaciones de memoria.

Los informes de las pruebas se guardan en `Logs/Day8/EditModeTests.json`, `Logs/Day8/PlayModeFirstRun.json` y `Logs/Day8/Day7Retest.json`.

## Profiler

Se capturaron 434 frames del hilo principal en Play Mode con el sandbox activo, tres guardias y el overlay de visión cerrado. Las 236 muestras de visión promediaron 0,023 ms, las 117 de iluminación 0,005 ms y las 1 302 del medidor 0,003 ms. No se registraron muestras `GC.Alloc` dentro de esos tres marcadores. El hilo principal completo sí registró asignaciones en el editor. El resumen está en `Logs/Day8/SandboxProfilerSummary.txt`.

En una segunda captura, un guardia disparó en un encuentro controlado. Las pilas del Profiler atribuyen las asignaciones del marcador de disparo a la conversión de texto de TextMeshPro exclusiva del editor, a la primera consulta de oído con JIT y acceso al collider, y al acceso a `Transform` al caer el operador. También se observó acceso a `Transform` en el muestreo de la linterna al entrar en combate. El detalle se guarda en `Logs/Day8/CombatStacksSummary.txt`. Las mediciones se realizaron en el editor. El comportamiento de memoria del Player durante un encuentro queda por medir.

## Build de Windows

La build M2 de desarrollo para Windows x64 se generó en Unity 6000.5.6f1 con 0 errores y 487 avisos. El informe de build registra 211 880 177 bytes. El ejecutable permaneció abierto durante 12 segundos fuera del editor sin excepciones de arranque detectadas. La partida se abre con **Entrar al sandbox** desde el menú principal. Está en `Builds/Day8/BlackoutProtocol.exe` y requiere los archivos de esa carpeta. Quedan por medir el comportamiento de la misión bajo carga y los 60 FPS a 1080p en la GTX 1060 de referencia.
