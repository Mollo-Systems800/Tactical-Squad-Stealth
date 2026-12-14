# Día 17 · Sesiones preparadas

Preparación solicitada el 22 de noviembre de 2026. No hay resultados humanos registrados. Los códigos de esta agenda identifican plazas previstas y no representan personas que ya hayan jugado.

## Agenda de la ronda Normal

Reservar tres bloques de 40 minutos, uno por persona. Si una sesión se alarga, permitir terminar el intento y anotar la duración real. Cada participante tiene dos intentos con entradas distintas. La práctica previa se hace con **INICIAR MISIÓN**, y la sesión registrada se abre después con **INICIAR PLAYTEST**.

| Plaza | Código anónimo | Primer intento | Segundo intento | Tiempo reservado |
| --- | --- | --- | --- | --- |
| Participante 1 | P01 | E1 · Valla sudoeste | E2 · Servicio este | 40 min |
| Participante 2 | P02 | E2 · Servicio este | E3 · Portón sudeste | 40 min |
| Participante 3 | P03 | E3 · Portón sudeste | E1 · Valla sudoeste | 40 min |

Las rutas propuestas equilibran el orden de aprendizaje. Si alguien elige otra entrada, registrar la decisión y conservar la ruta real del CSV. Si los dos intentos terminan usando la misma entrada, añadir otro intento para contrastar una entrada distinta. Mantener la misma sesión mediante **REINTENTAR**.

Cada bloque reserva cinco minutos de práctica y controles, unos treinta minutos para ambos intentos y cinco minutos para preguntas y recogida de archivos. Hay margen para una cuarta o quinta sesión si faltan observaciones o se necesita comprobar un problema. Evitar mezclar versiones de balance en una ronda.

## Preparación de la build

El proyecto tiene los perfiles, escenas, tutorial, registrador y encuesta integrados. Para una ronda nueva usa rc3: `Builds/Day22/BlackoutProtocol.exe`, compilada con cero errores y cero advertencias. Distribuye `Release/BlackoutProtocol-v0.1-MVP-rc3-Win64.zip`, SHA-256 `dafa26e0da3d1604eed007cdb21dbf755b6a189974afefc339e44c9c8aabe5a3`. Conserva esa candidata durante toda la ronda. Si ya empezó una ronda con otra versión, conservarla separada e identificar sus archivos; no mezclar candidatas. rc3 conserva el balance y corrige la suscripción de daño al abatir un operador.

Para regenerar la candidata, detener Play Mode y ejecutar desde la raíz del proyecto:

```powershell
unity command --project-path . script run --file Tools/Unity/Day22Commands.cs --entry Day22Commands.BuildGame --timeout 600
python Tools/Package-Release.py --build Builds/Day22 --kit Release/Day22Kit --label BlackoutProtocol-v0.1-MVP-rc3-Win64
```

El resultado real queda en `Logs/Day22/BuildGame.json`. Para reproducir una ronda ya entregada, conservar el ZIP exacto y su hash; una recompilación debe identificarse de nuevo antes de repartirla. No iniciar sesiones con el paquete de benchmark: ese arnés es Automated/Practice y no representa una sesión humana.

Antes de entregar la build a las personas, comprobar la entrada de texto del código, el selector Normal/Hard y la valoración en resultados. La prueba nativa de rc3 verificó menú, M01, movimiento, pausa por botón, abandono, reintento y regreso al menú: `Logs/Day22/NativeSmoke.json`. Las pruebas de registrador, dificultad y feedback están en la regresión del Día 22. Estas comprobaciones no cuentan como sesión humana ni certificación en otra máquina. Usar `Docs/Day23SessionHandoff.template.md` para identificar el ZIP y los intentos entregados.

## Material por sesión

- Candidata rc3 del Día 22, su hash y controles accesibles desde el menú.
- `Docs/Day17Playtest.md` como protocolo del moderador.
- Una copia de `Docs/Day17Qualitative.template.csv` para las respuestas de cierre y los bloqueos por intento.
- Carpeta local de recogida de CSV, conservando los identificadores originales de los archivos.

No registrar nombres ni correos. No subir archivos automáticamente. Tras cada intento, esperar el mensaje de guardado en resultados. La valoración de justicia es opcional y no debe rellenarla el moderador en nombre del participante.

Al reunir las tres sesiones, ejecutar el analizador con las notas y revisar el informe. El umbral exige al menos 50 % de finalización Normal, duración media de 8–15 minutos, justicia media de al menos 4/5 y cero bloqueos reportados. La evidencia incompleta conserva el estado PENDING.
