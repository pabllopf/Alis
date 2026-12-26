# ALIS 2D — Avance de implementación sobre el plan maestro

Fecha: 26/12/2026. Base auditada: H0 + implementación incremental y reorganización por módulos.
No se crearon módulos, assemblies ni proyectos nuevos; todo el código nuevo C# vive en
`2_Application/Alis/src/Engine2D`, `4_Operation/Graphic/src` y sus tests unitarios (`2_Application/Alis/test/Engine2D` y `4_Operation/Graphic/test`).
Los requisitos D/X del plan (multijugador de red, secuenciador cinematográfico, VFX graph, recarga
dinámica, retarget externo, IA de gameplay, etc.) permanecen fuera de alcance o diferidos.

## Incrementos entregados (cada uno con commit y tests)

| Incremento | Implementación principal | Evidencia de tests |
|---|---|---|
|---|---|---|
| H0 auditoría | `docs/implementation/alis2d-audit.md`, ADR, manifiesto 17 TFM / 12 RID, tracker | `CompatibilityManifestTests` |
| Input / acciones | `SceneInputActions.cs`: actions digital/eje/vector, contextos y prioridad, edges entre ticks, deadzones radial/axial, rebinding reservado/conflictos, overrides JSON, viewport/DPI/letterbox | `SceneInputActionsTests` |
| Prefabs | `ScenePrefabs.cs`: IDs locales, instanciación con remap de referencias, overrides tipados, variantes/base, anidado con detección de ciclos, huérfanos preservados, reaplicación estructural, pooling, diff | `ScenePrefabsTests` |
| Tilemaps | `SceneTilemaps.cs`: TileSet/TileDefinition/TileData, chunks sparse con coordenadas negativas, capas, dirty/version, autotile, orientaciones ortho/iso/hex, animación/variantes deterministas, editor pincel/rect/línea/flood acotado/portapapeles/undo, codec, colisión fusionada | `SceneTilemapsTests` |
| Save / snapshot | `SceneSaveSystem.cs`: save tipado con participantes, checksum SHA-256, backends archivo/browser/memoria, temp+validación+commit, backups y recuperación, migraciones de schema, versiones futuras rechazadas | `SceneSaveSystemTests` |
| Scripting C# | `SceneScripting.cs`: registro estático, campos tipados, lifecycle ordenado, Destroy diferido en barrera, políticas de error con atribución entidad/fase, EventBus tipado sync/deferred, scheduler owner-scoped, servicios por runtime, codec en escena | `SceneScriptingTests` |
| Software 2D | `SoftwareFramebuffer.cs` (Core.Graphic) y `SoftwareSceneRenderer.cs`: clear, clipping, alpha source-over, rect/círculo/línea rotada, sprites texturizados/tinte/flip/rotación, culling y cámara; capabilities con fallbacks honestos | `SoftwareSceneRendererTests`, `PlatformCapabilitiesTests` |
| Compatibilidad | `PlatformCapabilities.cs`; Core.Graphic compila en Release `netstandard2.0`; se corrigieron guards macOS/AOT y lectura UTF-8 portable | build `netstandard2.0`, `PlatformCapabilitiesTests` |
| Animación | `SceneAnimationTimeline.cs` y `SceneAnimatorStateMachine.cs`: property tracks step/linear/cubic, eventos por intervalo/loop/pingpong/reverse, mezcla ponderada, retarget, protección de física; flipbook duraciones variables; state machine con parámetros/trigger/exit/prioridad/guard; blend spaces 1D/2D | `SceneAnimationTimelineTests`, `SceneAnimatorStateMachineTests` |
| Navegación | `SceneNavigation.cs`: A* 4/8 determinista con costes, corner cutting, heurística admisible, budget/parcial; adapter de tilemap por revisión/radio; agente desired-velocity/replan; LOS/radius/nearest; steering | `SceneNavigationTests` |
| VFX CPU | `SceneVfx.cs`: rate fraccional, bursts, delay/loop/prewarm, presupuesto global, subemisores con profundidad máxima, trails con reset por teleport, render software | `SceneVfxTests` |
| Geometría vectorial | `SceneVectorGeometry.cs`: paths líneas/Bézier adaptativos, teselado ear-clipping con huecos y diagnóstico, strokes miter-limitado/bevel/round/caps/dash, sampler y follower por arclength | `SceneVectorGeometryTests` |
| CLI / profiler | `EngineCli.cs`: `validate`, `export`, `run` headless, `render` BMP, `info`; `SceneValidator`; `FrameProfiler` con ring buffer, P50/P95/P99 y JSON | `EngineCliTests` |
| Preferencias / replay | `ScenePreferences.cs` y `SceneReplay.cs`: preferencias tipadas/selectivas/validación/almacén; replay con snapshot inicial, inputs, checkpoints, checksum y detección de divergencia | `ScenePreferencesReplayTests` |
| UI / texto | `SceneUi.cs` y `SceneTextLayout.cs`: anchors/stretch, layouts vertical/horizontal/grid, clipping, hit testing, foco Tab/direccional/restore, modales, bindings con dispose, tema/override, texto wrap/ellipsis/UTF-16/fallback | `SceneUiRuntimeTests` |
| Esqueletos | `SceneSkeleton.cs`: jerarquía/ciclos, bind pose, FK, IK de dos huesos acotado, skinning LBS normalizado con límite de influencias y diagnósticos, slots cutout | `SceneSkeletonTests` |

## Estado por hitos

- **H0:** completado en auditoría/ADR/manifiesto/tracker. Queda certificación real multi-RID/TFM.
- **H1:** vertical software 2D real y headless (framebuffer, escena, save, input, CLI, profiler) con tests;
  backends GPU y hardware nativo requieren runners/verificación externa.
- **H2:** editor existente + CLI validate/export/run/render y validación; falta integración visual completa de
  todos los activos nuevos en ventanas del editor.
- **H3:** prefabs, tilemaps, snapshots/save, animación, scripting/eventos y navegación grid implementados;
  faltan piezas de editor/streaming/navmesh y migradores CLI avanzados.
- **H4:** VFX CPU, UI runtime/layout/foco/bindings, texto y geometría vectorial implementados en su base;
  faltan render de glifos, controles avanzados, UI mundo, materiales/luces GPU y editor visual completo.
- **H5:** state machine/blend spaces, esqueleto CPU/IK/skinning y grid/nav steering base; faltan navmesh,
  constraints avanzados, retarget/import, VFX GPU (bloqueado por capability) y herramientas de autoría.
- **H6:** pendiente de ejecución nativa en los 17 TFM / 12 RID reales; `compatibility/results.json` mantiene
  estados honestos (solo `netstandard2.0` añade `COMPILED` para `Alis.Core.Graphic` y `Alis` con Engine2D;
  `osx-arm64`/`browser-wasm` conservan evidencia de publicación/pruebas en host).

## Deuda / pendientes priorizados

1. Integrar modelos nuevos (prefabs, tilemaps, timelines, VFX, UI, esqueletos) en Inspector/Assets/menús del editor.
2. Navmesh de polígonos, streaming/cache de chunks y herramientas procedurales de tilemaps.
3. Rasterizado de glifos/atlas, controles UI avanzados con virtualización, i18n RTL validada.
4. Serialización/codec de assets independiente para prefabs, timelines y esqueletos (hoy modelos + tests runtime).
5. Certificación real por RID/TFM (Windows/Linux/musl/ARM32/32-bit, macOS Intel, browser real).


## Reorganización por módulos (26/12/2026)

- **`2_Application/Alis/src/Engine2D` (`Alis.Core.Engine2D`)**: escena/documento/objetos, runtime, cámara/culling/ECS,
  geometría, física de escena, animación/timeline/state machine, audio de escena, input actions, scripting/eventos,
  nodos visuales, prefabs, tilemaps, guardado/checksums/migraciones, replay, preferencias, navegación grid,
  VFX CPU/trails, UI runtime/layout/foco, texto, paths/teselado/strokes, esqueletos/IK/skinning, render software/GL,
  validación de escenas y CLI headless.
- **`4_Operation/Graphic/src` (`Alis.Core.Graphic`)**: cargadores de imagen/textura (`JpegDecoder`, `TextureImageLoader`,
  `TextureLibrary`), framebuffer software, capacidades de plataforma, `GraphicsBackendSelector`,
  `ImageLoader` y `PlatformLauncher`.
- **`4_Operation/Graphic/src/Backends`**: `PlatformCapabilities`, `SoftwareFramebuffer`, backends gráficos.
- **Editor (`1_Presentation/Engine`)**: queda la app de autoría: shell/ventanas ImGui, estado de edición
  (`EditorState`), render overlay de editor, iconos/temas/UI ImGui, previews de assets/video/audio, menús/atajos,
  localización de la app, composición de backends y arranque.
- **Hub (`1_Presentation/Hub`)**: queda la app Hub: secciones/ventanas, modelos de proyecto/release/galería,
  menús, localización del Hub, bucle de host y bootstrap; `ImageLoader`/`PlatformLauncher` se movieron a Graphic.
- Tests genéricos movidos a `2_Application/Alis/test/Engine2D` (namespace `Alis.Test.Engine2D`); los tests de
  integración con `EditorState` permanecen en `1_Presentation/Engine/test`. El módulo `Alis` compila además en
  Release `netstandard2.0` mediante helpers internos de compatibilidad (`Engine2DCompat.cs`).
- **Selector de backend**: `GraphicsBackendSelector` en `Alis.Core.Graphic.Backends` (preferencia/fallback y
  selección de sesión); `GraphicsBackendSettings` del editor solo registra los módulos opcionales compilados.


## Diagnóstico, trazas y robustez (26/12/2026)

- **`EngineDiagnostics`** (`Alis.Core.Engine2D`): logs estructurados con código/categoría/contexto, niveles
  Off/Critical/Error/Warning/Info/Debug/Trace, filtro configurable, buffer circular con contadores de descartes,
  consola y archivo opcionales, exportación de texto y sinks a prueba de fallos.
- **`EngineGuard`**: validaciones reutilizables (null, finito, positivo, rango, índice) con política por
  criticidad y build: Critical/Fatal siempre lanzan; Error falla rápido en Debug estricto y degrada con log
  controlado en Release; Debug-only checks se omiten en Release o si se desactivan en opciones.
- **Opciones**: `Settings → Diagnostics and traces` permite elegir nivel de traza, validaciones Debug, modo
  estricto, logs a consola/archivo y muestra contadores; se persisten en `ScenePreferences`.
- **Integración**: Runtime/Physics/Audio/Scripting/EventBus/Save/NodeGraph/VFX/Storage validan entradas y
  aíslan errores con trazabilidad; consola/profiler/CLI informan build y estado.
- **Build Debug**: `EngineBuildInfo` marca título de ventana, watermark visual, CLI (`info`), banner de logs y
  `EngineBuildInfo.EnsurePublishAllowed()`. Los proyectos Engine y Hub bloquean `publish/pack` en Debug con el
  error MSBuild `ALIS001` (se puede omitir sólo con `-p:AllowDebugPublish=true` para diagnóstico local).
