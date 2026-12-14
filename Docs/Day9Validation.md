# Validación del Día 9

Abre `02_Sandbox_Dev` y pulsa Play. Selecciona un operador y usa clic derecho para interactuar. **Shift** añade la orden a la cola, **Espacio** congela su progreso y **H** la cancela.

| Acción | Tiempo | Ruido | Resultado |
| --- | --- | --- | --- |
| Apertura silenciosa | 1,5 s | 3 m | Abre una puerta cerrada. Una ruta que cruza el umbral ejecuta esta apertura |
| Apertura rápida | 0,6 s | 8 m | Abre una puerta cerrada con Ctrl y clic derecho |
| Brecha | 0,8 s | 25 m | B y clic derecho. Abre una puerta cerrada o bloqueada y eleva la alerta al menos a 2 |
| Ganzúa | 2,5 s con Bravo, 5 s con los demás | 2 m | L y clic derecho. Desbloquea sin abrir |
| Tarjeta | 0,6 s | 0 m | K y clic derecho. El portador desbloquea sin abrir |
| Neutralización | 0,8 s con Bravo, 1,2 s con los demás | 3 m y 6 m | Requiere al menos 120° respecto al frente del guardia, distancia de hasta 1,5 m y línea directa. Registra un cuerpo |

La tarjeta de práctica tarda 0,35 s en recogerse. Los modificadores de puerta son controles de desarrollo del Día 9. El GDD permite usar tarjeta y deja sin fijar sus duraciones. La tarjeta queda con el operador que la recogió y se conserva al usarla. El clic derecho sin modificador abre en silencio si la puerta está cerrada y usa ganzúa si está bloqueada.

Alpha aturde hasta 4 m durante 2 s. Bravo y Charlie aturden hasta 3 m durante 1,5 s. El alcance se mide desde el umbral y exige que el guardia esté al otro lado y tenga línea directa con la brecha. El reloj del aturdimiento usa tiempo de simulación.

## Pruebas en Unity 6000.5.6f1

- El acceso bloqueado se situó al noroeste para conservar las rutas de la prueba del pasillo. La validación de escena comprobó los puntos de aproximación desde ambos lados para Operator y Guard, los tres objetivos de neutralización y las barras de progreso.
- Pasaron las 27 pruebas de Edit Mode y las cinco pruebas específicas del Día 9.
- La última pasada completa de Play Mode aprobó 49 de 50 casos, incluidos los diez cruces del pasillo y 30 ciclos de guardia con 90 transiciones. La calibración D excedió el límite de tiempo real del ensayo. En una repetición aislada con límite de simulación y las mismas tolerancias, registró sospecha en 4,058 s, confirmación en 16,234 s y exposición de 0,40. El ajuste cambió solo el ensayo.
- Play Mode verificó la apertura silenciosa al cruzar, el clic de apertura rápida, el progreso durante pausa, la cancelación, la reserva exclusiva, la activación y retirada del carve en ambos NavMesh, la tarjeta, el aturdimiento de Alpha y Bravo, y la neutralización con registro de un solo cuerpo.
- El ensayo de neutralización comprobó el borde de 120° y 1,5 m, el rechazo frontal y la interrupción si el guardia gira antes de completarse. Midió 0 bytes administrados en el hilo de prueba durante 1 000 validaciones de alcance, tras calentar esa ruta. El GC del frame completo del Player queda por medir.
- La regresión distingue la espera legítima ante una puerta de un atasco que debe consumir los tres reintentos. La prueba del pasillo comprueba el cruce entre posiciones consecutivas para conservar la validación cuando un frame abarca todo el tramo central.
- Los 11 ensamblados del proyecto conservan un grafo acíclico. Game.Core sigue independiente de los módulos de gameplay.

Los resultados de Unity quedan en `Logs/Day9`.
