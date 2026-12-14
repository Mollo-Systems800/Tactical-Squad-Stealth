# Entrega y recogida de una sesión · plantilla sin resultados

Completar una copia por participante. No introducir nombres, correos ni datos de acceso. Los campos vacíos son pendientes, no evidencia de una sesión ejecutada.

| Campo | Dato real |
| --- | --- |
| Código anónimo de participante | |
| Fecha y moderador anónimo | |
| ZIP entregado | BlackoutProtocol-v0.1-MVP-rc3-Win64.zip |
| SHA-256 esperado | dafa26e0da3d1604eed007cdb21dbf755b6a189974afefc339e44c9c8aabe5a3 |
| SHA-256 verificado por quien coordina | |
| Código anónimo del equipo | |
| Unity instalado: sí/no | |
| Perfil de dificultad | Normal |
| SessionId real del registrador | |
| AttemptId del primer intento y entrada real | |
| AttemptId del segundo intento y entrada real | |
| Carpeta de CSV recogida | |
| Notas cualitativas con los mismos AttemptId | |
| Bloqueos observados y pasos para reproducir | |
| Valoración de justicia aportada por el participante u omitida | |

Antes de empezar, seguir `Day17Sessions.md` y `Day17Playtest.md`. La versión de producto 0.1.0 no distingue por sí sola rc1/rc2/rc3: conservar la etiqueta de candidata y el hash del ZIP en esta hoja. No cambiar la candidata a mitad de ronda.

Recoger `.started.csv`, `.events.csv`, `.summary.csv` y, si existe, `.feedback.csv`, conservando nombres e identificadores. Esperar el mensaje de guardado y cerrar normalmente. Mantener también intentos fallidos, abandonados e interrumpidos; no borrar datos para mejorar los KPI. Un `.tmp` no es un resumen confirmado.

El moderador no responde la valoración en nombre de la persona. Una práctica automática, una prueba del coordinador o `Start-Benchmark.cmd` no cuenta como participante humano. Analizar los CSV reales con `Tools/Analyze-Playtests.py` y las notas cualitativas; mantener PENDING mientras falte evidencia.
