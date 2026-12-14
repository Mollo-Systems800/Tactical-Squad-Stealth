# Día 15 · M4 y cierre de contenido

M01 incorpora pasos espaciales por superficie, puertas, brechas, tres perfiles de disparo, tres ambientes localizados, una capa musical y tres señales de escalada de alerta. Los 25 clips son originales. El banco incluye variantes para hormigón, hierba y metal. El banco se puede volver a generar con `python Tools/GenerateMissionAudio.py`. El AudioMixer expone control general, efectos y ambiente, música e interfaz y alertas. El generador de Editor utiliza la vista de buses del controlador de Unity para mostrar los cuatro canales. [Referencia de Unity](https://github.com/Unity-Technologies/UnityCsReference/blob/master/Editor/Mono/Audio/Mixer/Bindings/AudioMixerController.cs)

El combate emite fogonazos, partículas de impacto y marcas URP en superficies sólidas a partir del contacto del raycast. La misión reutiliza hasta 18 proyectores de impacto y 20 fuentes espaciales para efectos. Diez haces de linterna se recortan contra el escenario. Cuatro emisores añaden partículas ambientales. El HUD muestra pings de sospecha o confirmación, aciertos y una radio de cuatro mensajes.

**Esc** abre el menú de pausa de M01. **Espacio** mantiene la pausa de planificación. Opciones, controles y créditos están disponibles en el menú principal y durante la misión. Los volúmenes y la sensibilidad de órbita y zoom se guardan entre sesiones.

## Build y validación

- Windows x64 · build interna #4 · Unity 6000.5.6f1.
- El Player ocupa 147.810.037 bytes según el informe de Unity. La carpeta generada completa ocupa 148.416.736 bytes, por debajo del límite de 1 GB.
- Unity completó la build con cero errores y 485 advertencias de compilación de shaders del paquete `com.unity.ai.inference`. El ejecutable inicializó Direct3D 12 en el equipo local.
- Pasaron las 27 pruebas de Edit Mode y las 5 pruebas de regresión de combate, cobertura y seguridad en Play Mode.
- La validación de escenas comprobó buses, fuentes, proyectores, haces, radio, opciones, créditos y pausa. La prueba de Play Mode comprobó el daño de un disparo real, la reutilización de decals, el sonido por superficie, la radio, los ajustes entre escenas y la descarga de los efectos al reintentar y al salir.

Ejecuta `Builds/Day15/BlackoutProtocol.exe` desde su carpeta. En Unity se puede reproducir desde **Tools → Blackout Protocol → Day 15 → Build Windows x64 M4**. El menú **Integrate M4** vuelve a generar la integración del Día 15 sobre las escenas existentes. Los informes locales se guardan en `Logs/Day15`.

Una muestra en Play Mode despachó 256 impactos contra pared después de calentar las fuentes y los proyectores. Registró 0 bytes de asignación administrada en el hilo principal dentro del despacho. Se reprodujeron 256 efectos de audio y se mantuvo el límite de 18 proyectores. La muestra cubre las llamadas sincrónicas del evento.

M4 cierra el contenido y las funcionalidades del MVP. El Día 16 comienza el pase de QA, correcciones y balance. La medición de rendimiento sostenido y GC por fotograma en el ejecutable, incluido el objetivo de 60 FPS en el hardware de referencia, queda para esa verificación.
