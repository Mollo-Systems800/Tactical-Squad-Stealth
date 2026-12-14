# Blackout Protocol · v0.1-MVP-rc1

Candidata de release del MVP de 18 días. El ejecutable usa versión de producto 0.1.0. La etiqueta rc1 identifica este paquete de distribución.

## Contenido

- Operación Muelle Frío, misión de 90 × 70 m con tres accesos, dos objetivos primarios, cuatro secundarios y extracción.
- Tres operadores con roles, salud, armadura, sigilo e interacciones propias.
- Planificación en pausa, colas con Shift, selección de grupo, cámara táctica y menú radial.
- Detección por cabeza, torso y pies; luz, ruido, postura, distancia y cobertura parcial.
- Diez guardias, cuatro cámaras, FSM Patrol/Suspicion/Search/Combat y neutralización terminal.
- Puertas, ganzúa, brecha, tarjeta, terminal, alarma, neutralización silenciosa y armas hitscan.
- Resultados y rangos, rutas Ghost y Asalto, reintentos, opciones, controles, créditos, audio y VFX.
- Perfiles Normal/Hard, cinco ayudas contextuales, registro CSV local y valoración opcional de justicia.
- Sandbox opcional para entrenar las órdenes.

## Preparación del Día 18

Se retiraron AI Assistant e Inference tras verificar que el proyecto no los utiliza. Se corrigieron los solapamientos del tutorial y la planificación, los rótulos de luz, el tamaño de los símbolos de detección y la posición de la ayuda de columna.

Build Windows x64 del 22 de noviembre de 2026: Succeeded, cero errores, cero advertencias, 122.138.142 bytes y ocho escenas. Sin flags Development, depurador o conexión automática del Profiler. Empaquetado del runtime completo, manifiesto, comprobación PE AMD64, CRC del ZIP y hashes SHA-256. Formulario local de feedback, protocolo para máquina limpia y material de publicación separado.

## Evidencia y límites

La línea base del Día 17 pasó 36 pruebas Edit Mode y 73 Play Mode. Sus capturas de Editor midieron cero asignaciones en los ticks de registro, visión, detección, luz y oído durante los tramos muestreados. También observaron asignaciones en transiciones de muerte y textos del Editor. Esto no certifica cero GC global ni 60 FPS sostenidos en el Player.

Siguen pendientes las sesiones humanas del Día 17, la prueba en una máquina sin Unity y la medición de referencia GTX 1060 / 16 GB a 1080p. Esta candidata no declara completado el hito M5 mientras falten esas evidencias y la publicación.

El arte de personajes es el rig Generic original de desarrollo. No incluye animaciones Mixamo. Las partidas no tienen guardado de progreso. No incluye multijugador, gamepad, campaña, metaprogresión, refuerzos ni física avanzada. El alcance congelado del MVP mantiene estas funciones en el backlog.
