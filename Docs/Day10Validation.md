# Validación del Día 10

Abre `02_Sandbox_Dev` en Unity y pulsa Play. **F + clic izquierdo** ordena fuego focalizado a los operadores seleccionados y **Shift** lo encola. **Y** alterna alto el fuego y fuego libre. **R** inicia una recarga manual. El HUD indica cargador, reserva y estado de recarga. La recarga también se inicia al vaciar el cargador si queda munición.

Los marcadores **BAJA** y **ALTA** admiten clic derecho y Shift para encolar. El operador principal reserva el punto al empezar el desplazamiento. La cobertura baja aplica postura agachada. La alta usa el lado de asomo indicado en el punto. El asomo dura 0,6 s desde el último disparo.

La cámara usa un cono horizontal de 60°, un alcance de 18 m, un ciclo de barrido de 6 s y una amplitud de ±45°. Su tasa base es 35 puntos por segundo y usa los tres puntos de exposición, con pesos de 0,4 / 0,4 / 0,2. Una confirmación registra la posición y eleva la alerta al menos a 2. **RED DE CÁMARAS** apaga la red permanentemente en 4 s con Charlie u 8 s con los demás operadores. **ALARMA** requiere 6 s para sabotear el panel. Un guardia que alcance el panel en combate puede fijar la alerta en 3.

El GDD define los multiplicadores de dispersión y deja abierto el ángulo base. Se eligieron 0,55° para la pistola, 0,70° para la SMG y 0,45° para la carabina. El guardia considera la alarma tras 1,5 s en combate. El escuadrón empieza en alto el fuego y la respuesta defensiva recuerda a quien le disparó durante 8 s. El guardia pesado de prueba usa 100 HP, carabina, chaleco del 35 % y casco de multiplicador ×1,5.

## Verificación

Unity 6000.5.6f1 compiló la entrega sin errores. Pasaron 27 de 27 pruebas de Edit Mode y 55 de 55 de Play Mode, incluidas las cinco del Día 10. La regresión volvió a completar las cuatro calibraciones de detección y 30 ciclos de la FSM con 90 transiciones.

Las pruebas nuevas comprobaron línea de tiro bloqueada por un muro, caída de daño por distancia, fuego focalizado encolado durante pausa, reserva y liberación de coberturas, alto el fuego con defensa propia, fuego libre, recarga manual y automática, detección y apagado de cámara, llegada del guardia al panel y sabotaje.

La validación de escena de Unity comprueba seis armas asignadas, los puntos de cobertura en el NavMesh, la cámara, las dos consolas y el HUD de munición. La auditoría estática verificó que los 11 ensamblados forman un grafo acíclico y que Game.Core carece de dependencias de gameplay. Los informes se guardan en `Logs/Day10`.

| Arma | Estándar medido | Pesado medido |
| --- | --- | --- |
| Pistola suprimida | 0,4542 s y 4 impactos | 0,7500 s y 6 impactos |
| SMG | 0,3000 s y 5 impactos | 0,4500 s y 7 impactos |
| Carabina | 0,1875 s y 3 impactos | 0,3708 s y 5 impactos |

Los seis casos usaron hitscan con dispersión desactivada para medir el TTK ideal. Cumplieron la tolerancia de ±15 %. Se midieron 0 bytes administrados en 1.000 comprobaciones consecutivas de línea de tiro tras el calentamiento. El frame completo del Player queda por medir.
