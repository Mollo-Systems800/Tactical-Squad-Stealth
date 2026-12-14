# Día 17 · Protocolo de playtest

El cierre humano requiere de 3 a 5 sesiones con al menos 3 personas. Una sesión comienza con **INICIAR PLAYTEST** y conserva su identificador al reintentar. Cada intento genera un identificador distinto. Programar dos intentos como mínimo por persona, con entradas diferentes. Tres sesiones con dos intentos cada una satisfacen el mínimo de personas y permiten contrastar rutas.

Para una ronda nueva usar `Release/BlackoutProtocol-v0.1-MVP-rc3-Win64.zip`, identificada por su SHA-256 en `Docs/Day17Sessions.md`. No mezclarla con otras candidatas ni con el paquete de benchmark QA. **INICIAR MISIÓN** y el sandbox son práctica sin registro. Elegir **NORMAL**, escribir un código anónimo como P01 y pulsar **INICIAR PLAYTEST**. Mantener el mismo código para la misma persona. Pulsar de nuevo ese botón comienza otra sesión. **REINTENTAR** conserva la sesión. Las pruebas automáticas se marcan Automated y se excluyen del análisis humano.

## Sesión de 25–40 minutos

1. Entregar los controles del menú. Explicar P1 en oficinas D, P2 en almacén C y reunión de supervivientes en extracción F durante 5 segundos. Dejar que el jugador descubra rutas y órdenes.
2. Observar el primer intento completo. Registrar dudas e incidencias sin dirigir cada movimiento. Las ayudas contextuales cubren selección, planificación, sigilo, interacción y exposición.
3. En resultados, pedir una valoración opcional de justicia de la detección entre 1 y 5. Una respuesta omitida queda sin dato. Los abandonos, derrotas e interrupciones cuentan en el denominador de finalización.
4. Reintentar usando otra entrada. E1 es la valla sudoeste, E2 el acceso de servicio este y E3 el portón sudeste. La primera entrada cruzada por el escuadrón clasifica la ruta principal del intento. El CSV conserva todas las entradas y las posiciones a 1 Hz para examinar rutas divididas.
5. Formular las preguntas de cierre. ¿Entendiste por qué te detectaron? ¿Qué órdenes costó ejecutar? ¿Qué ruta elegiste y por qué? ¿Cuál fue el momento más tenso? ¿Reintentarías con otro estilo?
6. Anotar por intento si hubo un bloqueo que impidiera continuar. No confundir un fallo de misión con un fallo del juego. Guardar las notas en una copia de `Docs/Day17Qualitative.template.csv` con el identificador real del intento.

## Archivos y análisis

Los CSV permanecen en `%USERPROFILE%/AppData/LocalLow/DefaultCompany/Blackout Protocol/Playtests`, bajo `Application.persistentDataPath`. Cada intento produce `.started.csv`, `.events.csv`, `.summary.csv` y, si se responde, `.feedback.csv`. El resumen se publica después de cerrar el archivo de eventos. Un archivo `.tmp` indica una escritura incompleta y no cuenta como resumen confirmado. Cerrar la aplicación normalmente y esperar el mensaje de guardado antes de copiar los archivos. Los errores de escritura se muestran en resultados.

Conservar las carpetas de todos los participantes y ejecutar desde la raíz del proyecto.

```powershell
python Tools/Analyze-Playtests.py "C:/ruta/CSV" --qualitative "C:/ruta/notas.csv" --report Logs/Day17/HumanReport.json
```

Usar `--session ID` varias veces para seleccionar de 3 a 5 sesiones. `--revision gdd-v1` filtra una revisión. No mezclar perfiles con valores distintos dentro de una comparación. El informe comprueba también la huella de los valores para detectar cambios sin incremento de revisión.

El criterio de duración se calcula sobre el tiempo simulado de todos los intentos confirmados, incluidos los fallidos. El informe ofrece además la media de los intentos exitosos. Las pausas no suman tiempo simulado y sí suman tiempo real. La media de justicia pondera a cada persona por igual para que quien reintenta más no domine la valoración.

## Cierre del Día 17

| Criterio | Umbral |
| --- | --- |
| Sesiones humanas Normal | De 3 a 5, al menos 3 personas |
| Variación de ruta | Al menos 2 entradas distintas por persona |
| Finalización Normal | Al menos 50 % de todos los intentos |
| Duración media simulada | De 480 a 900 segundos |
| Justicia de detección | Media por persona de al menos 4/5, con respuesta de todas las personas |
| Bloqueos | Cero bloqueos reportados y notas de todos los intentos |
| Integridad | Sin eventos perdidos, resúmenes incompletos ni mezclas de balance |
| Rendimiento de referencia | Medición separada a 1080p, GTX 1060 / 16 GB, al menos 60 FPS |

`PENDING` indica evidencia incompleta, `NO_GO` un umbral incumplido con evidencia suficiente y `INVALID` CSV inválidos. `GO` del analizador cubre los registros humanos. La certificación de rendimiento exige su propia captura y hardware documentado.

Los perfiles SO en `Assets/_Project/Data/Difficulty` concentran visión, detección, reacción, oído, decaimiento de alerta y daño recibido que afecta al TTK. Normal mantiene las métricas del GDD. Hard aplica respectivamente 1.15, 1.25, 0.4 s, 1.2, 0.7 y 1.2. Los modificadores de estado de guardia se multiplican por la dificultad y no la sustituyen. La pérdida del medidor sigue siendo 15 puntos/s después de 1 segundo, pues el 0.7 corresponde al decaimiento de alerta global. Los refuerzos son Should y continúan fuera del alcance congelado de este MVP.

Cambiar valores solo tras revisar los CSV y las observaciones. Incrementar la revisión antes de otra ronda y repetir las pruebas A–D de detección y TTK. Este protocolo y las sesiones automatizadas no sustituyen a participantes reales.
