# Día 14 · Arte e iluminación de M01

El pase de arte viste Operación Muelle Frío con contenedores acanalados, paneles industriales, vallas, señalización, torres de luz y el vehículo de extracción. El kit modular propio se combina con una furgoneta, una caja, un escáner y un panel de control de Kenney. Los colliders del blockout, los umbrales y los dos NavMesh siguen siendo las referencias de juego. [Créditos y licencias](../Assets/ThirdParty/ASSET_CREDITS.md)

Las dos farolas de 2200 K usan Mixed con Shadowmask. Cuatro focos locales usan lightmaps baked. La luz de luna da lectura a los operadores en sombra, y la zona de seguridad tiene iluminación blanco-verdosa. El perfil URP aporta bloom, viñeta, corrección de color y tonemapping. La escena activa aporta el skybox y la niebla de distancia. El muestreo táctico de luz conserva radios, ángulos, oclusión y factores del Día 13.

## Bake e integración

- 195 superficies receptoras, 4 lightmaps, 139 Light Probes y 2 sondas de reflexión horneadas.
- Las cinco escenas aditivas referencian el mismo asset de oclusión de 183.818 bytes. La cámara de misión usa oclusión y postprocesado. El SRP Batcher del perfil PC está habilitado.
- Dos luces aptas para proyectar sombras dinámicas, frente al límite de tres del GDD. Las sombras de los focos baked se calculan durante el horneado.

Para regenerar el pase en Unity, ejecuta **Tools → Blackout Protocol → Day 14 → Integrate Art and Lighting**. A continuación ejecuta **Bake Lightmaps and Occlusion** y **Validate Art and Bakes**. Para una regeneración completa desde el blockout, genera los Días 12, 13 y 14 en ese orden antes del bake.

## Regresión de misión

Pasaron las 27 pruebas de Edit Mode y la prueba de travesía de las tres entradas. Unity verificó la carga y descarga aditiva de la iluminación al reintentar y regresar al menú. Ghost completó M01 en 390,4 s de simulación, con alerta máxima 1 y rango S. Asalto completó M01 en 199,6 s, con alerta máxima 3 y rango B. En Asalto, el test atraviesa la puerta de oficina con la apertura por proximidad y mantiene las brechas del acceso SE, del almacén y del despacho.

## Medición local

En el Editor de Unity 6000.5.6f1, con una RTX 4050 Laptop, Ryzen 7 7435HS y 16 GB, la cámara del patio renderizó a 1920 × 1080. En 240 fotogramas, la mediana fue de 10,51 ms y el p95 de 11,30 ms. Se registraron 841 draw calls de mediana y 844 de máximo. La medición cubre la vista del patio en Play Mode. La validación de 60 FPS en una GTX 1060 queda pendiente.

En otra captura de 189 fotogramas, con los 14 observadores activos y los conos visibles, visión, conos, detección, luz y actualización de misión registraron cero muestras descendientes de GC.Alloc. El marcador de guardias registró una asignación de 34 bytes bajo Mono.JIT al entrar en TickCombat. La captura del Editor no certifica el presupuesto de GC del ejecutable Windows.

Las capturas y los informes del editor se guardan en `Logs/Day14`.
