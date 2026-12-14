# Blackout Protocol · v0.1-MVP-rc3

Candidata de release con la corrección de memoria del Día 22 y la compatibilidad de presentación del Día 20. El ejecutable usa versión de producto 0.1.0; rc3 identifica este paquete de distribución.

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

## Corrección del Día 22

Desactivar un operador abatido conserva y bloquea su callback de daño hasta destruir el objeto. Esto evita reconstruir la lista de suscriptores durante un disparo. La suscripción se libera al descargar la escena. Se conservan cancelación de órdenes, cobertura, recarga, animación de baja, daño y dificultad.

## Corrección del Día 20

Windows x64 utiliza Direct3D 11 con swapchain BitBlt como ruta de compatibilidad; Direct3D 12 permanece disponible como fallback. La traza del Player identificó esperas DXGI dominantes en esta laptop. Cambiar únicamente a Direct3D 11 o usar Direct3D 12 sin bordes no resolvió el problema; el modo BitBlt sí redujo esas esperas en las capturas locales.

Se conservan resolución, calidad, iluminación, población y métricas de gameplay. La candidata distribuida excluye el ensamblado de diagnóstico y los flags Development, depurador y conexión automática del Profiler. BuildManifest.json identifica la compilación real; SHA256SUMS.txt permite verificar sus archivos. Se incluyen controles, licencias, formulario local de feedback y protocolo para máquina limpia.

## Evidencia y límites

Los informes técnicos del proyecto conservan la evidencia de los Días 20–22. La regresión del Día 22 pasa 36 pruebas EditMode y 77 PlayMode, incluidas muerte, reactivación y descarga de operadores. Las capturas locales son escenarios controlados en RTX 4050 Laptop; no son una misión humana completa ni certifican el equipo GTX 1060. Los contadores no disponibles permanecen sin certificar. Se distinguen asignaciones de JIT y de gameplay; no se declara cero GC global.

Siguen pendientes las sesiones humanas del Día 17, la prueba en una máquina sin Unity y la medición de referencia GTX 1060 / 16 GB a 1080p. Esta candidata no declara completado el hito M5 mientras falten esas evidencias y la publicación.

El arte de personajes es el rig Generic original de desarrollo. No incluye animaciones Mixamo. Las partidas no tienen guardado de progreso. No incluye multijugador, gamepad, campaña, metaprogresión, refuerzos ni física avanzada. El alcance congelado del MVP mantiene estas funciones en el backlog.
