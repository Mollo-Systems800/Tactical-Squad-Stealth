# Blackout Protocol · Prueba en máquina limpia

Estado inicial **PENDIENTE**. Completar en otro equipo o una VM Windows 10/11 x64 que no tenga Unity instalado. Extraer el ZIP final; anotar su SHA-256. Una ejecución en el equipo de desarrollo debe identificarse como prueba local del paquete.

| Dato | Resultado del tester |
| --- | --- |
| Fecha y código anónimo | |
| Etiqueta y SHA-256 del ZIP | |
| Windows y arquitectura | |
| CPU, GPU, RAM y controlador | |
| Unity Editor instalado | Debe ser No para certificar máquina limpia |
| Resolución y modo de pantalla | |
| Tiempo de Bootstrap a menú | |
| Tiempo de menú a cada nivel | |
| FPS y método de medición | |

1. Extraer todo el paquete en una carpeta con espacios y abrir el EXE como usuario normal. Registrar errores de DLL o arranque sin cambiar ajustes de seguridad del sistema.
2. Comprobar menú, Normal/Hard, controles, créditos y opciones. Cambiar volumen y sensibilidad, salir y volver a abrir para verificar preferencias.
3. Iniciar M01. Elegir cada operador, arrastrar una selección y ordenar movimiento. Pausar, encolar tres destinos, mover la cámara y reanudar. Comprobar Esc, vuelta al mapa y cámara orbital.
4. Probar E1 con corte de valla, E2 con ganzúa y E3 con apertura rápida o brecha. Repartir las entradas entre intentos. Completar P1 y P2 y extraer a los supervivientes.
5. Completar un intento Ghost con alerta hasta 1 y otro Asalto con alerta 3. Anotar rango, bajas y bloqueos. Comprobar también derrota, abandono y reintento.
6. Hacer un intento con INICIAR PLAYTEST y código anónimo. Comprobar CSV en la carpeta de usuario y valoración opcional en resultados. No simular respuestas de otros participantes.
7. Medir la carga de M01, objetivo menor de 15 s. Para certificar 60 FPS usar GTX 1060 / 16 GB, 1080p y una medición documentada. Registrar caídas, percentiles y duración de la captura.
8. Cerrar desde el menú y revisar `Player.log` y los CSV. Adjuntar Feedback.html exportado y notas de cada incidencia a la persona que coordina la prueba.

## Resultado

- Máquina limpia comprobada · pendiente / pasa / falla
- Arranque y carga · pendiente / pasa / falla
- Loop completo y tres entradas · pendiente / pasa / falla
- Ghost y Asalto · pendiente / pasa / falla
- Input, opciones y reintento · pendiente / pasa / falla
- CSV y feedback · pendiente / pasa / falla
- Rendimiento de referencia · pendiente / pasa / falla
- Bloqueos encontrados y pasos de reproducción

No marcar un punto como aprobado sin ejecutarlo. Si un paso impide continuar, registrar el bloqueo y conservar los archivos de diagnóstico.

## Campaña

Registrar por nivel el tiempo de carga, P1/P2, extracción, desbloqueo y reintento. Comprobar que perder no desbloquea y que el progreso sigue disponible después de cerrar y volver a abrir el Player. Validar también arte, claridad de rutas y dificultad con personas; la prueba automática de transiciones no certifica estos criterios.
