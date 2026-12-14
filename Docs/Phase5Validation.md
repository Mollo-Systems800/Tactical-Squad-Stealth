# Fase 5 · Integración final y QA

## Cambios cerrados

- El briefing táctico de cada nivel vive bajo la raíz `Systems` que permanece inactiva durante la carga aditiva. `MissionBootstrap` enlaza escuadrón, cámara e input y activa esa raíz cuando la misión ya está lista; así el briefing no se desactiva por intentar pausar antes de que exista `SquadManager`.
- `CampaignValidation` comprueba que cada uno de los diez briefings tiene su `SceneSet`, referencias de HUD/input/cámara, seis grupos de revelado animado y navegación modal enlazados. También conserva sus comprobaciones previas de escenas, NavMesh, objetivos, patrullas, roles y presupuestos.
- `MissionPauseMenu` ignora Esc mientras hay un modal activo, de modo que el briefing y otros diálogos no abran la pausa en segundo plano.
- Se añadieron y ajustaron pruebas PlayMode de campaña/briefing y los montajes de interacción del Día 13 para verificar roles y duraciones en los puntos de uso.
- Se sincronizaron los nueve `L02–L10_Systems.unity` reautorizados desde la copia validada; cada escena principal coincide por SHA-256 con la que pasó QA.

## Evidencia local

- Unity 6000.5.6f1: **81/81 pruebas PlayMode pasadas**, 0 fallidas y 0 omitidas. Incluye 3 pruebas de campaña, 6 del Día 13 y la prueba de briefing animado/pausa. Ghost M01 completó con rango S; Asalto completó con rango B.
- `CampaignBuilder.Validate`: **PASS** para 10 niveles y 53 escenas habilitadas; comprueba las capas aditivas, navegación de operadores y guardias, objetivos, rutas, patrullas, roles obligatorios, briefings, presupuesto de observadores y máximo de tres luces dinámicas con sombras.
- Build Windows x64 Release `0.2.0-alpha.2`: **Succeeded**, 0 errores, 0 warnings, `BuildOptions.None`, 53 escenas, 129.824.106 bytes.
- Empaquetado verificado: 346 archivos, 129.854.958 bytes sin comprimir, ZIP de 47.651.998 bytes. CRC, SHA-256 de todos los miembros y arquitectura Windows AMD64 comprobados. SHA-256 del ZIP: `044887a20f1ef8c7763d526433bee652fe1333e916e64793a6511118ce76e052`.

## Entrega

- Ejecutable: `Builds/Phase5/BlackoutProtocol.exe`.
- Manifiesto: `Builds/Phase5/BuildManifest.json`.
- Paquete local: `Release/BlackoutProtocol-v0.2.0-campaign-alpha2-Win64.zip`.
- Reportes: `Logs/Phase5/PlayModeTests.xml`, `CampaignLevels.csv`, `Build.json` y `BuildMessages.txt`.

Alpha1 y la publicación rc3 en itch.io se conservaron; alpha2 no se publicó. La evidencia es automatizada y local: aún no certifica 60 FPS en GTX 1060, una máquina limpia, una partida humana completa de los diez niveles ni equilibrio de dificultad con testers externos. No se declara ausencia global de GC sin una captura específica.
