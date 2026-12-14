# Backlog post-MVP

Priorización inicial por evidencia técnica y alcance del GDD. Aún no hay resultados de las sesiones humanas preparadas, por lo que no se presentan estas prioridades como conclusiones de jugadores.

| Prioridad | Trabajo | Motivo y aceptación |
| --- | --- | --- |
| P1 | Cerrar validación en máquina limpia y hardware GTX 1060 / 16 GB | D23 deja el kit QA vinculado a rc3 y probado localmente; falta ejecutar fuera del equipo de desarrollo. Registrar también arranque, carga y loop completo con el ZIP público y su hash. Ver Docs/Day23Validation.md |
| P1 | Completar la ronda humana Normal | De 3 a 5 sesiones, al menos 3 personas y dos entradas por persona. D23 actualiza agenda/protocolo a rc3 y añade una hoja de entrega con hash e identificadores; faltan resultados reales de finalización, duración, justicia y bloqueos |
| P1 | Certificar la corrección de presentación D20 en el hardware de referencia y misión completa | La espera persistente se corrigió localmente con D3D11/BitBlt: p95 de 63–66 ms a 3,17–3,43 ms en la comparación local. No equivale a certificación GTX 1060 ni a un recorrido humano. Ver Docs/Day20Validation.md |
| P2 | Investigar el outlier residual de presentación | D20: un frame de 124,12 ms entre 15.681 muestras. D21 no lo reprodujo. D22 conserva cuatro frames >16,67 ms entre 26.033 muestras Release, máximo 21,21 ms; el pico original y la causa no quedan cerrados. Hay trazas segmentadas, identidad exacta y exportación del contexto CPU. No atribuirlo a GC, sensores o GPU solo por correlación; FrameTiming sigue siendo asíncrono. Ver Docs/Day22Validation.md |
| P2 | Mejorar arte y animación de personajes | Sustituir el rig de desarrollo con assets cuya licencia y compatibilidad estén verificadas; preservar métricas de los SamplePoints |
| P2 | Ajustar dificultad con telemetría real | Incrementar revisión del perfil y repetir A–D y TTK antes de comparar rondas |
| P2 | Refinar tutorial y órdenes difíciles | Usar respuestas de cierre y eventos de rechazo de comandos para elegir mejoras |
| P2 | Estado Herido y refuerzos de alarma | Funciones Should aplazadas; definir ciclo de vida, pooling y presupuesto de IA antes de implementar |
| P3 | Flashbang, ocultar cuerpos y munición recogible | Extensiones aplazadas; requieren reglas legibles, UI y pruebas propias |
| P3 | Gamepad y localización completa | Fuera del MVP; diseñar selección, navegación de UI y remapeo |
| P3 | Guardado, campaña y metaprogresión | Fuera del MVP; especificar persistencia y migraciones antes de ampliar |
| P4 | Multijugador, procedural, destrucción y física avanzada | Won't del MVP; evaluar como proyectos independientes según objetivos futuros |

P1 de esta lista incluye verificaciones de release que deben cerrarse antes de declarar M5 completo. No implica que se haya encontrado un bug bloqueante de gameplay en cada punto.
