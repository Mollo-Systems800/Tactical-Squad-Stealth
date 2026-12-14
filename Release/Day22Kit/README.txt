BLACKOUT PROTOCOL
v0.1-MVP-rc3 · Windows x64 · Release candidate

INICIAR
Extrae todo el ZIP en una carpeta local. Abre BlackoutProtocol.exe.
Conserva junto al ejecutable UnityPlayer.dll, BlackoutProtocol_Data y
MonoBleedingEdge. El ejecutable necesita esos archivos. Unity Editor no
forma parte del paquete y no se utiliza para iniciar el juego.

Una misión de infiltración y combate en tiempo real con pausa táctica.
Dirige a Alpha, Bravo y Charlie en Operación Muelle Frío. Copia el
manifiesto en las oficinas D, instala la baliza en el almacén C y reúne
a los supervivientes en la extracción F durante cinco segundos.

El menú ofrece Normal y Hard, controles, opciones y créditos. El sandbox
se conserva como entorno opcional de entrenamiento. El arte de personajes
utiliza el rig de desarrollo original del proyecto.

Esta candidata rc3 incorpora una corrección de compatibilidad de
presentación en Windows. Usa Direct3D 11 / BitBlt por defecto. Conserva
la calidad gráfica y las reglas de juego. Las mediciones locales no
certifican todavía el rendimiento del hardware de referencia.

La actualización del Día 22 corrige asignaciones de memoria al abatir
operadores. Conserva las reglas de daño, la dificultad y los controles.

CONTROLES RÁPIDOS
1 / 2 / 3 o Tab para elegir operador. Ctrl+A selecciona el escuadrón.
Clic derecho para mover o interactuar. Shift añade órdenes al plan.
Espacio pausa y reanuda la simulación. Esc abre el menú de pausa.
C cambia la postura. V muestra los conos. H cancela y mantiene posición.
WASD / flechas desplazan la cámara; botón central orbita; rueda hace zoom.
La lista completa está en CONTROLES.md y en el menú del juego.

PLAYTEST
Para una partida sin registro usa INICIAR MISIÓN. Para recoger datos
locales elige NORMAL, escribe un código anónimo como P01 y pulsa
INICIAR PLAYTEST. REINTENTAR conserva la sesión y abre otro intento.
La valoración de justicia es opcional en resultados.

Los CSV se guardan en:
%USERPROFILE%\AppData\LocalLow\DefaultCompany\Blackout Protocol\Playtests
No se envían automáticamente. Espera al mensaje de guardado antes de
copiarlos. El formulario Feedback.html exporta las observaciones a un
archivo local para compartir con la persona que coordina la prueba.

REQUISITOS OBJETIVO DEL GDD
Windows 10/11 de 64 bits. Mínimo de diseño: i5-4590 / Ryzen 5 1400,
8 GB RAM, GTX 960 / RX 470 y 2 GB libres. Recomendado de diseño:
i5-8400 / Ryzen 5 2600, 16 GB RAM, GTX 1060 6 GB / RX 580.
Estos perfiles son objetivos del proyecto; su rendimiento está pendiente
de certificación. Consulta QA_MAQUINA_LIMPIA.md para registrar la prueba.

ESTADO DE ESTA CANDIDATA
La publicación y la certificación final dependen de la prueba en una
máquina limpia, del rendimiento en el hardware de referencia y de las
sesiones humanas del Día 17. Consulta RELEASE_NOTES.md.
Reintentar empieza una misión nueva; no hay checkpoints de guardado.

ARCHIVOS
BuildManifest.json identifica la compilación y sus opciones.
SHA256SUMS.txt permite comprobar los archivos incluidos en el ZIP.
THIRD_PARTY_NOTICES.md y LICENSES contienen atribuciones y licencias.

Para salir usa SALIR en el menú principal o cierra la ventana.
