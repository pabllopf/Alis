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
- **Hub integrado en Engine (`1_Presentation/Engine/src/Hub`)**: el Hub es un modo del host único
  (secciones/ventanas, modelos de proyecto/release/galería, menús y localización unificados); el proyecto
  independiente `1_Presentation/Hub` se retiró tras migrar sus tests a `Engine.Test`.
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


## Optimización gráfica y configuración completa (26/12/2026)

- **Opciones gráficas** (`GraphicsRenderOptions` en `Alis.Core.Graphic.Backends`): presets Low/Medium/High/Ultra/Custom,
  escala de render 0.25..2, supersampling SSAA 2x/4x, límite de FPS (0 = ilimitado), VSync, modo de ventana
  (ventana/pantalla completa sin bordes/exclusiva), resolución, filtrado Nearest/Linear, frustum culling con margen,
  batching de draw calls, pixel-perfect, brillo, contraste, saturación, gamma y viñeta. `Normalize`, `Clone`,
  `CopyFrom`, `ResolveRenderSize`, `Describe` y `GraphicsRenderConfiguration` thread-safe con snapshots.
- **Aplicación real**: `GraphicsDisplaySettings` aplica VSync/modo de ventana/resolución a la plataforma nativa;
  `Engine` usa el límite de FPS dinámico, resolución inicial y `GraphicsRuntime.Platform`; `GameWindow` renderiza al
  tamaño interno resuelto por escala/SSAA; `SceneGlRenderer` aplica uniforms de color grading y `TextureLibrary`
  cambia el filtro de texturas.
- **Optimizaciones**: `SceneGlRenderer` reutiliza batches, buffers de vértices fijados (sin copias por frame),
  lista de ordenación scratch y bounds sin allocación para formas comunes; `SceneRenderUtility.FillSortedForRendering`;
  `SoftwareSceneRenderer` reutiliza caché de texturas, listas y buffer de supersampling, con downsample box-filter,
  filtrado bilineal CPU y grading in-place; `SceneGeometry.GetBounds` evita polígonos para formas comunes.
- **Opciones de audio** (`AudioSettings` en `Alis.Core.Audio`): volúmenes y mutes independientes de Master/Music/
  Ambience/Effects/Voices, máximo de voces (1..256), audio espacial on/off, normalización, `ApplyTo`/`CaptureFrom` y
  `AudioConfiguration`; `SceneAudioSystem` las aplica al mixer/engine y permite cambios en vivo (`ApplySettings`).
- **Persistencia y UI**: `ScenePreferences` serializa todas las opciones con compatibilidad con ficheros previos
  (`Fullscreen` heredado se migra a `BorderlessFullscreen`); `EngineRuntimeSettings` coordina diagnóstico, gráficos y
  audio; `Settings → Graphics` y `Settings → Audio` exponen todos los controles con traducciones en los 6 idiomas.
- **Verificación**: `Alis.Test` 1111 superados / 4 omitidos; `Engine.Test` 293; `Hub.Test` 108; `Alis.Core.Audio.Test`
  695; builds Release `netstandard2.0` de `Alis`, `Alis.Core.Graphic` y `Alis.Core.Audio`; publicación Release AOT
  `osx-arm64` y `browser-wasm` correctas. Commit base: `2d1f00ee0`.


## Menús superiores completos y útiles (26/12/2026)

- **Catálogo** (`EditorMenuCatalog`): nuevas opciones reales en File/Edit/View/Assets/GameObject/Component/Tools/Window/Help:
  cargar/restaurar escena, selección avanzada (misma capa/etiqueta, siguiente/anterior, invertir, todo), pegar en el
  centro de la vista, zoom, pantalla completa, VSync, calidad gráfica cíclica, color grading, creación de todas las
  formas + texto UI + fuente de audio, orden render (adelante/atrás), física/animación/audio/scripts/behaviors,
  referencias en escena, limpieza segura de assets sin usar, resumen de escena y ayuda de comandos.
- **Multiselección** (`EditorState`): conjunto de seleccionados con selección primaria compatible, Ctrl/Shift clic en
  escena/jerarquía, borrado/copia/pegado/corte/duplicado/desplazamiento por lotes, portapapeles múltiple, marco de
  selección compuesta, bloqueo de vista al seleccionado, historial clear y helpers de alineado/movimiento a la vista.
- **Modales** (`TopMenuAction`): Undo History con contadores y limpieza, Rename Object, Search Scene por nombre y
  confirmación de Remove Unused Assets; Build Profiles muestra perfil de build + opciones gráficas y New Project crea
  una carpeta de proyecto nueva.
- **Assets**: `SceneAssetReferences` normaliza referencias, detecta texturas/audio/clips usados y localiza/elimina
  únicamente archivos no referenciados dentro de `Assets/`; `AssetsWindow.RefreshAssets` invalida previews y cachés.
- **Consola**: `ConsoleWindow.WriteLine` permite que los comandos de menú publiquen resúmenes y ayuda; se añadieron
  traducciones en los 6 idiomas del Engine.
- **Verificación**: `Alis.Test` 1114 superados / 4 omitidos; `Engine.Test` 296; `Hub.Test` 108; `Alis.Core.Audio.Test`
  695; Release `netstandard2.0` de `Alis` correcta; publicación Release AOT `osx-arm64` y `browser-wasm` correctas.
  Commit base: `f65ef15c5`.

- **Game Window**: se retiraron los botones Play/Pause/Step/Stop de la ventana Game; queda solo la barra de estado
  (modo, tiempo, FPS y aviso) y los controles se usan desde el menú superior Edit, que añade **Reset Play** para
  reiniciar la simulación desde cero. Commit: `2414d13b3`.


## Integración Git y GitHub en el editor (26/12/2026)

- **`GitService`**: integración C# AOT-safe sobre el CLI `git` con `ArgumentList` (sin shell), timeout,
  `GIT_TERMINAL_PROMPT=0`, lectura de `status --porcelain=v1 -z -b`, diff, stage/unstage por archivo o total,
  commit/commit-all, descarte seguro, init, ramas (crear/checkout/borrar/merge), fetch/pull/push/sync, historial
  (`log` decorado) y detección de rama base; URLs de GitHub para repositorio, commit y pull request.
- **`ChangesWindow`**: estado de rama/upstream/ahead-behind, lista de cambios con colores y acciones por archivo
  (Stage/Unstage/Discard con confirmación), botones globales Stage All/Unstage All/Fetch/Pull/Push/Sync, commit y
  commit-all, diff con colores, abrir en GitHub y crear pull request.
- **`HistoryWindow`**: historial de commits con detalle, filtro `All branches`, listas de ramas locales/remotas,
  crear/checkout/borrar/merge de ramas, fetch/pull/push/sync, copiar hash, abrir commit en GitHub y crear PR.
- **Integración UI**: grupo **Git** en el menú superior con todas las acciones; botones de Changes y History en el
  menú inferior (overlay e inline) y sidebar; indicador de rama clicable que abre History; ventanas ocultas por
  defecto y con dock propio; `EditorProjectInfo` soporta `.git` como archivo (`gitdir:`) para worktrees/submódulos.
- **Pruebas**: repositorios temporales reales para status/stage/diff/commit/ramas/discard/init/URLs GitHub, remoto
  bare local para push/pull/fetch/sync y render nativo ImGui de ambas ventanas.
- **Verificación**: `Engine.Test` 303; `Alis.Test` 1114 + 4 omitidos; `Hub.Test` 108; Release `netstandard2.0`
  de `Alis` correcta; publicación Release AOT `osx-arm64` y `browser-wasm` correctas. Commit: `4f5b0bd7a`.


## Exportación multiplataforma del motor (26/12/2026)

- **`EngineExportService`**: perfiles de exportación para **Windows x64/x86/ARM64**, **macOS Apple Silicon/Intel**,
  **Linux x64/ARM64/ARM32** y **Web (browser-wasm)**. Ejecuta `dotnet publish` con `ArgumentList` (sin shell),
  configuración Release, self-contained, `-v:quiet`, timeout de 30 min y cancelación; usa NativeAOT automáticamente
  para el RID nativo del host (sin propagar la propiedad a las referencias multi-TFM) y self-contained para el resto.
- **Empaquetado**: log por trabajo, carpeta `Builds/<target>/publish`, archivo `Alis-<target>-<version>.zip`);
  en Web copia el `AppBundle` real (index.html, main.js, `_framework`) y descarta la salida intermedia.
- **CLI**: `--list-export-targets` y `--export <id[,id...]|all>` con `--output`, `--project`, `--no-archive`,
  `--aot/--no-aot`; integrado en `Program.Main` antes del CLI headless existente.
- **UI**: ventana **Export / Build** con lista de perfiles, botones Export/Export All, cola de trabajos, cancelación,
  opción de archivo `.zip`, log en vivo y resultado (carpeta, zip, log). Accesible desde `File → Export...`,
  `Build Profiles`, barra inferior y sidebar; ventana oculta por defecto y con dock propio.
- **Evidencia real en macOS arm64**: exportaciones completadas con artefacto y zip para Windows x64 (PE32+),
  Linux x64 (ELF), Linux ARM64, macOS Intel x64 (Mach-O), macOS Apple Silicon arm64 con NativeAOT (Mach-O) y Web
  (AppBundle WebAssembly listo); los perfiles Windows x86/ARM64 y Linux ARM32 usan el mismo pipeline de publish.
- **Verificación**: `Engine.Test` 308; `Alis.Test` 1114 + 4 omitidos; `Hub.Test` 108; Release `netstandard2.0`
  de `Alis` correcta; publicación Release AOT `osx-arm64` y `browser-wasm` correctas. Commit: `a2e9b4c88`.


## Validación integral del sample en modo Debug (26/12/2026)

- **Panel de validación Debug del sample** (`2_Application/Alis/samples/alis.sample.ancient.wars.sparta`):
  `DebugValidation` ejecuta 15 comprobaciones sobre catálogo de datos, 25 plantillas de misión,
  rosters de facciones, recompensas de campaña, localización EN/ES/FR (1246 claves), wiki (193
  entradas), mapas personalizados, campo de pruebas, determinismo, guardado, audio, atajos,
  gráficos, red y cinemáticas; el panel modal (F4 / botón DEBUG del menú) muestra los resultados y
  acciones rápidas (desbloquear todo + recursos, revelar mapa, completar campaña, campo de pruebas,
  victoria/derrota, navegar a Opciones/Wiki/Partida personalizada/Cargar, ciclar calidad/FPS,
  alternar F3). `ALIS_RTS_DEBUG_PANEL=1`/`ALIS_RTS_DEBUG_VALIDATE=1` abren/ejecutan al arrancar;
  en Release todo queda oculto.
- **Pruebas y verificación:** `DebugValidationTests` (4) y suite del sample **563/563** en
  `Debug`/`Release` × `net8.0`/`net10.0`; captura real del panel con 15/15 comprobaciones;
  build Debug sin advertencias nuevas. Commit del sample: `1e6535600`.


## Personalización de partículas, sombras y luces en el sample (26/12/2026)

- **`ParticleSystem` (Alis.Core.Graphic)**: estilo global configurable (`Density`, `SizeScale`,
  `LifeScale`, `SpeedScale`, `OpacityScale`) y presupuesto activo (`ActiveLimit`) con emisión
  fraccional determinista, tope por debajo de la capacidad fija y alfa escalada; valores inválidos
  vuelven al neutro.
- **Sample (pestaña Opciones → Efectos, `OptionsTab = 5`)**: 16 controles persistentes aplicados
  en vivo: partículas (densidad 0.25–2x, tamaño 0.5–2x, duración 0.5–2x, velocidad 0.5–2x,
  opacidad 0.2–1.5x, presupuesto 200–5000, viento 0–2x), sombras (opacidad 0.2–2x, suavidad
  0.25–2x, tamaño 0.5–2x, sol X/Y -1..1) y luces (intensidad 0.25–2.5x, radio 0.5–2x, parpadeo
  0–2x, oscuridad nocturna 0–2x); presets low/medium/high, normalización JSON, reset y UI
  localizada EN/ES/FR (1246 claves). `ViewSync`/`ParticleEffects` y las luces/clima del HUD
  consumen los valores.
- **Pruebas y verificación:** 6 pruebas nuevas (`EffectsOptionsTests` 3, `GraphicsOptionsTests` 1,
  `MultiProfileAndOptionsTests` 1, `WorldEffectsTests` 1); suite del sample **568/568** en
  `Debug`/`Release` × `net8.0`/`net10.0`; `WorldEffectsTests` 10/10; Release `netstandard2.0` de
  `Alis.Core.Graphic` correcta; captura de la pestaña Efectos revisada. Commit: `1dc0fee1a`.


## Integración de módulos Alis en el runtime del Engine (26/12/2026)

- **Runtime (`SceneRuntime`)**: expone directamente los módulos reales que ya consume:
  `PhysicsWorld` (`Alis.Core.Physic.WorldPhysic`), `EcsWorld` (`Alis.Core.Ecs.Scene`),
  `AudioEngine` (`Alis.Core.Audio.AudioEngine`) y el backend/dispositivo de
  `Alis.Core.Graphic`; integra `SceneVfxSystem` (partículas sobre
  `Alis.Core.Graphic.Effects.ParticleSystem`) en `Step`/`Dispose`; `ModuleStatus()` devuelve
  `EngineModuleSnapshot` con contadores vivos y `Describe()`/`VerifyModulesPresent()`.
- **Física sobre Alis.Core.Physic:** `ScenePhysicsWorld` añade `RayCast` (delegado nativo del
  mundo), `QueryAabb` y `QueryPoint` en unidades de escena, con filtro de objeto ignorado y
  excluyendo los límites del mundo.
- **ECS sobre Alis.Core.Ecs:** `SceneEcsRuntime` sincroniza transforms/velocidades/renderables y
  consulta renderables mediante `Query<With<SceneEcsRenderableTag>>`; el runtime mantiene las
  consultas de gameplay/culling/cámara sobre el `Scene` del módulo.
- **Gráficos y audio:** `SceneGlRenderer` usa `IGraphicsDevice`/`GraphicsRuntime`; `SceneAudioSystem`
  usa `AudioEngine`/`AudioMixer`/`AudioLibrary`; la UI del Engine (GameWindow) muestra el snapshot
  combinado de módulos y la consola añade `modules` (localizado en 6 idiomas) usando
  `EditorState.RuntimeModules`; el modo Play registra `MODULE_RUNTIME_READY` con el resumen.
- **Pruebas:** `EngineModuleIntegrationTests` (3) en `Alis.Test` y `EngineModuleUsageTests` (2) en
  `Engine.Test`; `Alis.Test` **1117** (+4 omitidos) y `Engine.Test` **310**; Release
  `netstandard2.0` de `Alis` correcta. Commit: `a4febcf2a`.


## Todos los módulos Alis.Core.Aspect en el Engine (26/12/2026)

- **`EngineAspectRuntime`** (`1_Presentation/Engine/src/Core/EngineAspectRuntime.cs`) implementa
  `IAspectCore` y agrega todos los módulos Aspect usados por el host:
  - **Aspect.Time**: `Clock` de sesión (`SessionSeconds`), iniciado al arrancar y detenido al liberar.
  - **Aspect.Logging**: `LoggerFactory` con `LogLevelFilter`, `MemoryLogOutput` e `ILogger`
    (`Record`, `MemoryLogCount`).
  - **Aspect.Memory**: conteo seguro de recursos embebidos vía `AssetRegistry.GetResourceNames()`.
  - **Aspect.Data**: `Loc.CurrentLanguage` / `Loc.NormalizeLanguage` en preferencias.
  - **Aspect.Math**: `Vector2F` de resolución de diseño (1920×1080).
  - **Aspect.Fluent**: `EnginePreferencesBuilder : IBuild<ScenePreferences>` encadenable
    (`WithLanguage`, `WithGraphicsQuality`, `WithResolution`, `WithTargetFps`, `WithVSync`,
    `WithMasterVolume`, `WithAudioMode`) usado por `CreateDefaultPreferences()`, `Engine.Run` y
    los fallbacks de `SettingsWindow`.
  - **Aspect core**: implementación de `IAspectCore`.
- **Integración:** `SpaceWork.Aspect`; `Engine.Run` construye las preferencias por defecto con el
  builder Fluent y registra inicio/cierre con el logger Aspect; `GameWindow` muestra tiempo/logs
  Aspect; la consola incorpora `aspect` / `aspects` con `Aspect runtime: {0}` y el resumen
  `aspect=[core,data,fluent,logging,math,memory,time] ...`; textos en los 6 idiomas.
- **Pruebas:** `EngineAspectRuntimeTests` (3) en `Engine.Test`; suite del Engine **313/313**;
  `Alis.Test` **1117** (+4 omitidos); `Alis` Release `netstandard2.0` correcta. Commit: `1a2bf7440`.


## Unificación de Hub y Engine en una única aplicación (26/12/2026)

- **Host único (`Alis.App.Engine`)**: el antiguo proyecto `Alis.App.Hub` y su bucle GL/ImGui/plataforma
  duplicado (`HubEngine`) se eliminaron; Hub y Editor comparten ventana, backend gráfico, fuentes, estilos,
  texto y bootstrap web. `HostMode` (`Editor`/`Hub`) en `SpaceWork` selecciona el modo inicial desde
  `Program` (`--hub`, `--editor`, por defecto Editor) y permite cambiar en caliente con `OpenHub()`,
  `OpenEditor()` y `OpenProjectInEditor(project)`.
- **Integración de UI y menús**: `HubWindow` y sus secciones (`Projects`, `Installs`, `Learn`, `Community`)
  viven en `1_Presentation/Engine/src/Hub`; `Editor` dibuja el Hub a pantalla completa en modo Hub y la
  barra lateral incluye «Open Editor»/«Preferences». El catálogo de menús único (`EditorMenuCatalog`)
  expone `Open Hub`/`Open Editor`, navegación a secciones, refresco e instalación de editor, y acciones
  `Alis Website`/`Documentation`/`Report a Bug`; `TopMenuAction` las despacha y conserva los modales.
- **Datos y assets**: se reutiliza el `Project` existente en lugar de duplicar `HubProject`; los recursos e
  iconos del Hub (`Hub_logo.bmp`, `Resources/Hub_*.bmp`, logos, `Info.plist`) se movieron a
  `Engine/src/Assets` y los 66 textos del Hub se fusionaron en los 6 catálogos de `Engine` (996 claves por
  idioma), sin duplicar catálogos.
- **Proyectos y empaquetado**: `alis.slnx` y el workflow de publicación ya no referencian `Alis.App.Hub`;
  `Engine.csproj` empaqueta la app única (dmg en macOS, zip en Linux/Windows, carpeta `Installer/` si está
  presente) y se limpiaron los targets muertos de `Installer` y de la plantilla `default_app_csproj.props`.
  Los tests del Hub se migraron a `1_Presentation/Engine/test/Hub*.cs` (422 tests en `Engine.Test`).
- **Pruebas y verificación:** `Engine.Test` 422/422 en Debug y Release; `Alis.Test` 1117 superados + 4
  omitidos; `Installer.Test` 20/20; publicación/empaquetado Release `osx-arm64` con dmg generado;
  `browser-wasm` Release correcto. Commit del código: `849d3839d`.


## Instalador mínimo (26/12/2026)

- **CLI sin UI ni assets**: `1_Presentation/Installer` pasa de un host ImGui/OpenGL con fuentes, iconos,
  logos y demo interactiva (≈1.000 líneas y dependencias de Ui/Updater/FileDialog/generadores) a una
  consola pequeña de ~550 líneas y un `.csproj` de 28 líneas sin dependencias de proyecto ni recursos.
  Se eliminaron `ImguiSample`, `IExample` y `src/Assets`.
- **Funcionalidad real**: `-versionToInstall <version>` consulta las releases de GitHub (o
  `GITHUB_RELEASES_API_URL`), elige el asset `win/linux/osx` + arquitectura, descarga y extrae `.zip`
  o `.dmg` (con `hdiutil` en macOS) o copia una carpeta local mediante `-from`; instala de forma
  atómica vía staging en `Editor/v<version>` con reemplazo seguro y limpieza de temporales.
- **Integración**: el Hub pasa `-installDir <BaseDirectory>/Editor` al installer y tolera de forma segura
  la ausencia del bundle opcional `Installer/`; el instalador añade el bloqueo Debug `ALIS001`.
- **Pruebas**: `InstallerTests` (9) cubren parseo de argumentos, normalización de versión, selección de
  release/asset por RID, instalación desde carpeta/zip, rechazo de paquetes no soportados y ejecución
  local end-to-end. `Installer.Test` 9/9, `Engine.Test` 422/422, Release `osx-arm64` del instalador
  correcta. Commit del código: `35db605e2`.


## Revisión integral 2D y ampliación de capacidades (26/12/2026)

- **Auditoría de cobertura**: se revisaron escenas, render software/GL, física, animación/timelines, VFX,
  UI, navegación, audio, scripting, save/replay, tilemaps, prefabs, esqueletos, exportación y tooling.
- **Cámara 2D avanzada** (`SceneCamera2D`/`SceneCameraSystem`/`SceneRuntime`): dead-zone configurable,
  look-ahead por velocidad con límite, trauma/shake determinista con decaimiento, límites de zoom,
  pixel snapping y serialización completa en `SceneDocumentCodec`. Tests: `SceneCameraAdvancedTests` (5).
- **Física con filtros**: `SceneObject` expone `CollisionCategories`, `CollisionMask` y `CollisionGroup`
  aplicados a los fixtures de `Alis.Core.Physic`; helpers `ScenePhysicsWorld.AllCollisionCategories` y
  `LayerBit`; roundtrip en codec. Tests: `ScenePhysicsFilterTests` (4).
- **UI runtime ampliada**: widgets reutilizables (`SceneUiWidgets`: Label, Button, Toggle, Slider,
  ProgressBar, TextInput, Dropdown, ScrollView, Container), estado y eventos en `SceneUiNode`
  (toggle/valor/selección/texto/scroll), drag de sliders, rueda/clamp de scroll, layout RTL horizontal y
  grid, y `SceneUiWorldCanvas` para UI en espacio de mundo con proyección/pointer routing. Tests:
  `SceneUiWidgetsTests` (6).
- **Navmesh de polígonos** (`SceneNavMesh`): polígonos convexos validados, portales por aristas
  compartidas (incluidas parciales), grafo A* con presupuesto, funnel string-pulling, snap a punto más
  cercano, rectángulos y bake desde `TileMap` con erosión de radio. Tests: `SceneNavMeshTests` (5).
- **Stamps de tilemap** (`TilePattern`/`TileMapStamps`): patrones, líneas Bresenham, rectángulos
  relleno/contorno y scatter determinista con semilla/densidad. Tests: `SceneCompletenessExtrasTests`.
- **Debug draw formal** (`SceneDebugDraw`): comandos línea/rect/círculo/texto por frame con límites de
  tamaño/NaN, contador de descartes, opt-in de Release y limpieza automática en `SceneRuntime.Step`.
- **Robustez de tests Release**: `EngineDiagnosticsTests` adapta las expectativas de helpers de guarda al
  perfil Debug/Release real.
- **Verificación:** `Alis.Test` **1140** superados + 4 omitidos en Debug y Release (`net8.0`);
  `Engine.Test` 422/422; `Alis` Release `netstandard2.0` correcta. Commit del código: `492764760`.
- **Brechas pendientes honestas** para seguir ampliando: pipeline GPU de luces/materiales 2D y normal maps,
  codecs de assets para prefabs/timelines/esqueletos, import TMX, listas virtualizadas/shaping RTL,
  constraints/attachments avanzados de esqueleto, navmesh triangulado de geometría arbitraria y
  certificación nativa en los 17 TFM / 12 RID.

## Cobertura de pruebas al 100% (26/12/2026)

- **Pruebas de ramas añadidas**: `Engine2DBranchCoverageTests` (14), `Engine2DBranchCoverage2Tests` (6) y
  `Engine2DBranchCoverage3Tests` (3), junto con ampliaciones en `GraphicSpriteContextCoverageTests`,
  `Engine2DGlRendererResidualTests` y `EngineDiagnosticsCliCoverageTests`, cubren las condiciones limite de
  entrada/animacion/audio/navegacion/UI/render/scripting/guardado/tilemaps/VFX/esqueletos, ademas de las
  ramas de `GraphicManager`, `Sprite` y `ContextHandler`.
- **Ajustes de produccion sin exclusiones**: se simplificaron condiciones defensivas o inalcanzables en
  `Engine2D` y `GraphicManager`/`Sprite` (por ejemplo `SceneTextLayout` usa `StringBuilder.ToString()`
  explicito, se eliminan ternarios redundantes y la deteccion de navegador del icono usa
  `Engine2DPlatform.IsBrowser()` testeable). No hay atributos `ExcludeFromCodeCoverage` en `Alis`.
- **Cobertura medida con `coverlet.collector`** (`Alis.Test`, Debug `net8.0`): **100% de lineas**
  (`21849/21849`) y **100% de ramas** (`8567/8567`). `Alis.Test`: **1341 superadas + 4 omitidas**.
- **Verificacion completa**: `Alis.Test` Debug y Release correctas; `Engine.Test` 422/422 en Debug y Release;
  `Installer.Test` 9/9; `Alis` Release `netstandard2.0` compila con 0 errores. Commit del codigo:
  `792157a4c`.

## Corrección de entrada de texto en el editor y Hub (26/12/2026)

- **macOS (`MacNativePlatform`)**: los eventos `keyDown` acumulan caracteres UTF-8 imprimibles en un buffer
  consumido por `TryGetLastInputCharacters`, filtran atajos con `Control`/`Command` y registran los
  modificadores de `Command` izquierdo/derecho. Antes la implementación devolvía siempre `false` y no
  llegaba ningún carácter a ImGui.
- **Wrappers ImGui (`ImGuiP4`/`ImGuiIOPtr`)**: `InputText`, `InputTextMultiline` e `InputTextWithHint`
  usan buffers nativos reales terminados en NUL (antes las sobrecargas `byte[]`, `ref string` y multilínea
  pasaban `IntPtr.Zero` o arrays temporales y perdían el texto editado). `AddInputCharactersUtf8` añade el
  terminador NUL para que el nativo no lea fuera del array.
- **Motor (`Engine.ProcessKeyWithImgui`)**: se eliminó el bloque duplicado de mapeo de teclado, se corrigió
  el mapeo de teclado numérico y se envían a ImGui los modificadores `Shift`, `Ctrl`, `Alt` y `Super`.
  `ProcessPendingInput` entrega los caracteres UTF-8 capturados por la plataforma.
- **Hub**: `ProjectsSection` y `LearnSection` usan `UiTextBuffer` persistentes en lugar de punteros ANSI
  temporales o strings locales, de modo que búsqueda, nombre de proyecto, ruta y versión conservan lo
  escrito entre frames.
- **Pruebas**: `TextInputTests` (11) cubren foco por clic, escritura, borrado, wrappers de ImGui,
  modificadores, entrega de caracteres y Hub; las pruebas de macOS cubren captura UTF-8, supresión de
  atajos y limpieza del buffer. Suites focalizadas: `Engine.Test` 11/11, `Graphic.Ui.Test` 155/155 y 79/79,
  `Graphic.Test` macOS 62/62.
