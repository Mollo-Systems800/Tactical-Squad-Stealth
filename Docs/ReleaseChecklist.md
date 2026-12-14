# Blackout Protocol · Checklist de release

Basado en el Apéndice A del GDD. El hito M5 solo está completo cuando se cierran también las verificaciones externas.

| Criterio | Evidencia requerida |
| --- | --- |
| Arranque Bootstrap → menú → M01 | Build Windows final, prueba local del paquete y Player.log |
| Tres entradas, dos primarios y extracción | Regresión de misión y prueba cronometrada de máquina limpia |
| Ghost y Asalto con rango correcto | Escenarios automatizados y ronda humana |
| Detección A–D y TTK | Pruebas de fórmula y combate con tolerancias del GDD |
| Pausa, opciones, controles y créditos | Pruebas de modales, persistencia y comprobación del ejecutable |
| Navegación, puertas, FSM e interacciones | Regresión completa sin fallos y cero bloqueos reportados por testers |
| Rendimiento y carga | Captura documentada a 1080p en GTX 1060 / 16 GB, carga menor de 15 s y revisión de GC |
| Máquina sin Unity y ZIP | Informe de otra máquina, CRC y SHA-256 del paquete exacto |
| Página de itch.io y feedback | URL guardada, ZIP Windows, capturas, GIF, requisitos, formulario y notas de versión |
| Backlog priorizado | Retrospectiva y revisión de prioridades con telemetría y respuestas reales |

Los resultados técnicos y los estados pendientes se registran en `Docs/Day18Validation.md` y `Logs/Day18`. La guía para el equipo externo está en `Release/Kit/QA_MAQUINA_LIMPIA.md`. Las sesiones humanas están preparadas en `Docs/Day17Sessions.md`.
