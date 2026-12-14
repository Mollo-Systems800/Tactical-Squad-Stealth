# Retrospectiva · Blackout Protocol v0.1-MVP

## Qué funcionó

La separación por ensamblados y los contratos de eventos permitieron integrar navegación, sigilo, combate, objetivos y UI sin ciclos entre módulos. Las pruebas de colas, detección, pausa y reintento evitaron depender únicamente de una comprobación visual. La población y los sistemas aditivos se activan después de resolver sus referencias. Los buffers fijos y el calentamiento de referencias físicas hicieron medibles las asignaciones de sensores.

La misión tiene rutas Ghost y Asalto verificables mediante escenarios automatizados. Los perfiles Normal y Hard concentran los parámetros de balance y el registro distingue práctica, automatización y sesiones humanas.

## Problemas encontrados y correcciones

La plantilla incluía AI Assistant e Inference sin uso en el juego. Generaban fallos de suscripción del Editor y cientos de avisos de shaders. Una auditoría de dependencias de 303 assets precedió a su retirada y a la limpieza de su configuración de build. AI Navigation se conserva.

Una compilación quedó esperando un aviso de poco espacio. El paso de release ahora comprueba el espacio libre antes de empezar. Los errores de herramientas que se registran durante una compilación pueden contaminar el contador del BuildReport. Se inspeccionó el informe anterior y se corrigió la aceptación del Día 17 para exigir cero errores además de resultado Succeeded.

La prueba de Escape dependía del foco de Game View. Se ajustó la configuración de input solo durante la prueba y se restauran sus valores al terminar. Un primer ajuste que clonaba los settings perdió la referencia original al descargar escenas; se sustituyó por restauración de los valores del objeto conservado por InputSystem. El comportamiento de input del producto no se modifica para hacer pasar la prueba.

La regeneración de UI necesitaba reconstruir las referencias de los bloqueos de modales. Se centralizó ese trabajo en ModalScopeAuthoring y se verificaron dos regeneraciones consecutivas. El empaquetador comprueba runtime, licencias, arquitectura AMD64, colisiones de nombres, CRC y SHA-256 antes de publicar un ZIP final.

Se preparó además la corrección del tamaño de los símbolos de detección para que quepan en el canvas de mundo. El generador y la reparación de escenas utilizan el mismo tamaño. Una build fallida elimina el marcador de éxito anterior para impedir que el empaquetador confunda archivos de dos compilaciones.

El validador de release utilizaba CanStreamedLevelBeLoaded fuera de Play Mode y rechazaba falsamente los SceneSets. Ahora comprueba la lista habilitada de EditorBuildSettings, el modo de carga, el número de escenas y los duplicados. La validación de runtime de SceneSet se conserva para el ejecutable. Se eliminó también la referencia de configuración de App UI que la resolución de paquetes había vuelto a registrar antes de retirarlo.

## Qué cambiar en la siguiente iteración

Automatizar desde el principio la build no Development, la comprobación de disco y un informe de errores del BuildReport. Mantener un proyecto con los paquetes necesarios. Guardar la evidencia de pruebas en cada candidata y separar los checks automáticos de las observaciones humanas.

Reservar testers y un equipo de referencia antes del cierre. Una regresión automatizada no responde si la detección parece justa ni sustituye una máquina sin Unity. La release candidate debe declarar esos pendientes y conservar su checklist hasta obtener las mediciones.

No se atribuyen resultados a participantes inexistentes. La priorización post-MVP usa los problemas técnicos observados y el alcance aplazado. Se revisará al recibir los CSV y las respuestas reales de la ronda preparada.
