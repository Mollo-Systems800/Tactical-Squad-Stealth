# Validación del Día 6

El sandbox del Día 6 añade detección gradual, zonas ambientales y un foco táctico al oeste. Pulsa **V** para identificar el cono del guardia. Al ver un operador, la barra sobre el guardia empieza a llenarse. **?** cambia a ámbar al 25 % y **!** aparece al 100 %. La barra baja 15 puntos por segundo tras un segundo sin línea de visión. La pausa táctica congela la detección y el muestreo de luz.

Las pruebas de calibración sitúan un objetivo a 10 m del guardia y fijan los factores de movimiento y luz de la tabla del GDD para medir el tiempo de reacción sin que cambie la distancia. La visión y el medidor son los de la escena. Para D se utiliza la cobertura baja del sandbox y el factor de agachado en movimiento (0,60), que reproduce los tiempos publicados. El factor de agachado quieto sigue siendo 0,40 y se verifica por separado.

La primera pasada, con frames de duración variable, registró el aviso de sospecha de C a los 0,389 s. El evento ahora incluye el instante interpolado del cruce del umbral, separado del frame que muestra el indicador. La calibración final comprueba ambos valores con un paso de simulación de 1/60 s.

| Caso | Sospecha / confirmación en el GDD | Cruce del medidor | Aparición del aviso |
| --- | --- | --- | --- |
| A | 0,55 / 2,2 s | 0,545 / 2,182 s | 0,550 / 2,183 s |
| B | 3,2 / 13,0 s | 3,247 / 12,987 s | 3,250 / 13,000 s |
| C | 0,34 / 1,4 s | 0,341 / 1,364 s | 0,350 / 1,367 s |
| D | 4,1 / 16,2 s | 4,058 / 16,234 s | 4,067 / 16,250 s |

Los cuatro casos cumplen la tolerancia del 10 %. D conserva exposición 0,40 con solo la cabeza visible.

El nivel ambiental es el máximo de las zonas solapadas y se usa 0,12 fuera de ellas. El valor táctico combina ese ambiente y los focos tomando el máximo. Un foco directo requiere línea de visión y una contribución mínima de 0,60. Los valores 0,25 y 0,60 son el inicio de penumbra e iluminación respectivamente. El estado de luz directa viaja por un contrato opcional y conserva la interfaz IDetectable.

En Unity 6000.5.6f1 pasaron la compilación, la validación de assets, 27 pruebas de Edit Mode y 36 de Play Mode. Las pruebas de escena comprobaron el máximo de luz en zonas solapadas, la caída del haz por distancia y apertura, la oclusión del foco por un muro y el decaimiento independiente por objetivo.

Se midieron 0 bytes administrados en el hilo de la prueba en 1 000 muestras de iluminación y 1 000 avances del medidor con dos objetivos, después del calentamiento. Queda por perfilar el Player completo. Los 11 asmdefs se revisaron sin encontrar ciclos ni referencias de gameplay en Core. Los informes y la captura del indicador confirmado están en `Logs/Day6`.
