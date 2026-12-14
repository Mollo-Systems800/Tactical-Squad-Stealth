# Validación de M01 en Unity 6000.5.6f1

## Día 12

- El blockout de Operación Muelle Frío mide 90 × 70 m. Tiene rejilla de 2 m, 17 umbrales de 1,1 × 2,2 m y pasillos medidos de 2,50 m en D y 2,40 m en E.
- El perímetro separa las tres entradas de la salida norte. El volumen de carretera usa el área Restricted y los umbrales usan Door. Los NavMesh de Operator y Guard están horneados y guardados como assets.
- Los 36 CoverPoint corresponden a 12 coberturas de 1 m y 24 de 2 m. La mayor separación medida entre bordes de coberturas exteriores vecinas fue de 5,80 m. En siete transectos de navegación, la mayor distancia a una cobertura física fue de 5,57 m.
- Pasaron 15 trazas de visión representativas y cinco anchos de patrulla. Los máximos en las trazas fueron 7,48 m en interiores y 20,35 m en exteriores. Cada cámara tiene dos posiciones transitables dentro de su barrido con cabeza, torso y pies ocluidos. El overlay V muestra las ocho posiciones.
- La prueba de Play Mode cruzó las tres entradas con agentes y llegó a F. También confirmó que se retiran ambos NavMesh al descargar la geometría.

## Día 13

M01 carga sus cinco escenas aditivas desde el menú. Sistemas y población se activan al terminar la transición. La escena contiene cinco patrullas, cuatro centinelas, un pesado, cuatro cámaras, dos focos de patio de 2200 K y luces locales. La sala E contiene el hackeo de cámaras, el sabotaje de alarma y la tarjeta. La patrulla norte recorre el lado interior del portón y hace una pausa de 5,5 s en su punto intermedio.

P1 exige 5 s o 3 s con Charlie. P2 exige 4 s. S1 exige 6 s y S3 exige 0,5 s. Ghost y escuadrón completo se evalúan al extraer. Con ambos primarios se revela el anillo de 4 m. La cuenta de 5 s usa tiempo de simulación y se reinicia si un superviviente sale. Los KIA dejan de contar para la ocupación.

El rango C está implementado en el evaluador para una extracción con un primario. El flujo de M01 exige ambos primarios para abrir la extracción, por lo que el rango C queda fuera de la partida normal. Reintentar reconstruye la misión y restaura salud, objetivos, alerta y reloj.

## Pruebas de misión

| Partida de Play Mode | Tiempo de simulación | Alerta máxima | Rango |
| --- | ---: | ---: | --- |
| Ghost por la valla SO | 390,5 s | 1 | S |
| Asalto por el portón SE | 206,1 s | 3 | B |

Ambas partidas ejecutaron órdenes de los operadores con la IA y las cámaras activas. Ghost extrajo a los tres operadores. Asalto confirmó contacto visual después de brechar el portón SE. Las pruebas de seguridad y resultados verificaron el acceso Este, el hackeo, el sabotaje, la tarjeta, el reloj de extracción, los KIA, el abandono y la recarga desde Reintentar. Pasaron las 27 pruebas de Edit Mode, la prueba de navegación aditiva del Día 12, las seis pruebas de detección y luz, la prueba de recuperación tras perder una ruta y los 30 ciclos de guardia con 90 transiciones.

## Perfil de Editor

El primer uso de un indicador activaba TextMesh Pro dentro del avance de detección. En la captura que reprodujo el pico hubo 212 asignaciones y 35.520 bytes en ese fotograma. Los indicadores ahora se inicializan durante la carga y cambian su visibilidad con CanvasGroup. TacticalLight guarda su Transform al inicializarse, tras localizar una asignación de 40 bytes al consultar esa propiedad durante el muestreo.

La captura final registró 199 fotogramas en el patio este, con 14 observadores activos y el overlay habilitado. Los marcadores de visión, dibujo de conos, medidores, iluminación y actualización de misión registraron cero `GC.Alloc` descendientes. La captura recoge el perfil de esos marcadores en el Editor. El perfil del Player Windows y el presupuesto de 60 FPS en el hardware de referencia quedan pendientes.

Los informes de ejecución local quedan en `Logs/Day12` y `Logs/Day13`.
