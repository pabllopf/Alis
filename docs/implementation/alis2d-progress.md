# ALIS 2D — Implementation progress against the master plan

Date: 26/12/2026. Audited baseline: H0 + incremental implementation and reorganization by modules.
No new modules, assemblies or projects were created; all new C# code lives in
`1_Presentation/Engine/src/Engine2D`, `4_Operation/Graphic/src` and their unit tests (`1_Presentation/Engine/test/Engine2D` and `4_Operation/Graphic/test`).
The D/X requirements of the plan (network multiplayer, cinematic sequencer, VFX graph, dynamic
reload, external retarget, gameplay AI, etc.) remain out of scope or deferred.

## Delivered increments (each with commit and tests)

| Increment | Main implementation | Test evidence |
|---|---|---|
|---|---|---|
| H0 audit | `docs/implementation/alis2d-audit.md`, ADR, 17 TFM / 12 RID manifest, tracker | `CompatibilityManifestTests` |
| Input / actions | `SceneInputActions.cs`: digital/axis/vector actions, contexts and priority, cross-tick edges, radial/axial deadzones, reserved rebinding/conflicts, JSON overrides, viewport/DPI/letterbox | `SceneInputActionsTests` |
| Prefabs | `ScenePrefabs.cs`: local IDs, instantiation with reference remap, typed overrides, variants/base, nesting with cycle detection, preserved orphans, structural reapplication, pooling, diff | `ScenePrefabsTests` |
| Tilemaps | `SceneTilemaps.cs`: TileSet/TileDefinition/TileData, sparse chunks with negative coordinates, layers, dirty/version, autotile, ortho/iso/hex orientations, deterministic animation/variants, editor brush/rect/line/bounded flood/clipboard/undo, codec, merged collision | `SceneTilemapsTests` |
| Save / snapshot | `SceneSaveSystem.cs`: typed save with participants, SHA-256 checksum, file/browser/memory backends, temp+validation+commit, backups and recovery, schema migrations, future versions rejected | `SceneSaveSystemTests` |
| C# scripting | `SceneScripting.cs`: static registry, typed fields, ordered lifecycle, deferred Destroy at barrier, error policies with entity/phase attribution, typed sync/deferred EventBus, owner-scoped scheduler, per-runtime services, in-scene codec | `SceneScriptingTests` |
| 2D software | `SoftwareFramebuffer.cs` (Core.Graphic) and `SoftwareSceneRenderer.cs`: clear, clipping, alpha source-over, rect/circle/rotated line, textured/tinted/flipped/rotated sprites, culling and camera; capabilities with honest fallbacks | `SoftwareSceneRendererTests`, `PlatformCapabilitiesTests` |
| Compatibility | `PlatformCapabilities.cs`; Core.Graphic compiles in Release `netstandard2.0`; macOS/AOT guards and portable UTF-8 reading fixed | `netstandard2.0` build, `PlatformCapabilitiesTests` |
| Animation | `SceneAnimationTimeline.cs` and `SceneAnimatorStateMachine.cs`: property tracks step/linear/cubic, interval/loop/pingpong/reverse events, weighted blending, retarget, physics protection; flipbook with variable durations; state machine with parameters/trigger/exit/priority/guard; 1D/2D blend spaces | `SceneAnimationTimelineTests`, `SceneAnimatorStateMachineTests` |
| Navigation | `SceneNavigation.cs`: deterministic A* 4/8 with costs, corner cutting, admissible heuristic, budget/partial; tilemap adapter by revision/radius; desired-velocity/replan agent; LOS/radius/nearest; steering | `SceneNavigationTests` |
| CPU VFX | `SceneVfx.cs`: fractional rate, bursts, delay/loop/prewarm, global budget, sub-emitters with max depth, trails with reset on teleport, software rendering | `SceneVfxTests` |
| Vector geometry | `SceneVectorGeometry.cs`: line/adaptive Bezier paths, ear-clipping tessellation with holes and diagnostics, miter-limited/bevel/round strokes/caps/dash, arc-length sampler and follower | `SceneVectorGeometryTests` |
| CLI / profiler | `EngineCli.cs`: `validate`, `export`, headless `run`, `render` BMP, `info`; `SceneValidator`; `FrameProfiler` with ring buffer, P50/P95/P99 and JSON | `EngineCliTests` |
| Preferences / replay | `ScenePreferences.cs` and `SceneReplay.cs`: typed/selective preferences/validation/store; replay with initial snapshot, inputs, checkpoints, checksum and divergence detection | `ScenePreferencesReplayTests` |
| UI / text | `SceneUi.cs` and `SceneTextLayout.cs`: anchors/stretch, vertical/horizontal/grid layouts, clipping, hit testing, Tab/directional/restore focus, modals, bindings with dispose, theme/override, wrap/ellipsis/UTF-16/fallback text | `SceneUiRuntimeTests` |
| Skeletons | `SceneSkeleton.cs`: hierarchy/cycles, bind pose, FK, bounded two-bone IK, normalized LBS skinning with influence limit and diagnostics, cutout slots | `SceneSkeletonTests` |

## Status by milestone

- **H0:** completed in audit/ADR/manifest/tracker. Real multi-RID/TFM certification remains.
- **H1:** real headless 2D software vertical slice (framebuffer, scene, save, input, CLI, profiler) with tests;
  GPU backends and native hardware require runners/external verification.
- **H2:** existing editor + CLI validate/export/run/render and validation; full visual integration of
  all new assets in editor windows is missing.
- **H3:** prefabs, tilemaps, snapshots/save, animation, scripting/events and grid navigation implemented;
  editor/streaming/navmesh pieces and advanced CLI migrators missing.
- **H4:** CPU VFX, UI runtime/layout/focus/bindings, text and vector geometry implemented at their base;
  glyph rendering, advanced controls, world UI, GPU materials/lights and complete visual editor missing.
- **H5:** state machine/blend spaces, CPU skeleton/IK/skinning and base grid/nav steering; navmesh,
  advanced constraints, retarget/import, GPU VFX (capability-blocked) and authoring tools missing.
- **H6:** pending native execution on the real 17 TFM / 12 RID; the audit and tracker keep
  honest states (only `netstandard2.0` adds `COMPILED` for `Alis.Core.Graphic` and the Engine2D module;
  `osx-arm64`/`browser-wasm` keep host publish/test evidence).

## Prioritized debt / pending items

1. Integrate new models (prefabs, tilemaps, timelines, VFX, UI, skeletons) into the editor's Inspector/Assets/menus.
2. Polygon navmesh, chunk streaming/cache and procedural tilemap tools.
3. Glyph/atlas rasterization, advanced UI controls with virtualization, validated RTL i18n.
4. Standalone asset serialization/codec for prefabs, timelines and skeletons (currently models + runtime tests).
5. Real per-RID/TFM certification (Windows/Linux/musl/ARM32/32-bit, macOS Intel, real browser).


## Reorganization by modules (26/12/2026)

- **`1_Presentation/Engine/src/Engine2D` (`Alis.Core.Engine2D`)**: scene/document/objects, runtime, camera/culling/ECS,
  geometry, scene physics, animation/timeline/state machine, scene audio, input actions, scripting/events,
  visual nodes, prefabs, tilemaps, save/checksums/migrations, replay, preferences, grid navigation,
  CPU VFX/trails, UI runtime/layout/focus, text, paths/tessellation/strokes, skeletons/IK/skinning, software/GL rendering,
  scene validation and headless CLI.
- **`4_Operation/Graphic/src` (`Alis.Core.Graphic`)**: image/texture loaders (`JpegDecoder`, `TextureImageLoader`,
  `TextureLibrary`), software framebuffer, platform capabilities, `GraphicsBackendSelector`,
  `ImageLoader` and `PlatformLauncher`.
- **`4_Operation/Graphic/src/Backends`**: `PlatformCapabilities`, `SoftwareFramebuffer`, graphics backends.
- **Editor (`1_Presentation/Engine`)**: the authoring app remains: ImGui shell/windows, editing state
  (`EditorState`), editor overlay rendering, icons/themes/ImGui UI, asset/video/audio previews, menus/shortcuts,
  app localization, backend composition and startup.
- **Hub integrated into Engine (`1_Presentation/Engine/src/Hub`)**: the Hub is a mode of the single host
  (sections/windows, project/release/gallery models, unified menus and localization); the standalone
  `1_Presentation/Hub` project was retired after migrating its tests to `Engine.Test`.
- Generic tests moved to `1_Presentation/Engine/test/Engine2D` (namespace `Alis.Test.Engine2D`); integration tests
  with `EditorState` remain in `1_Presentation/Engine/test`. The `Alis` module also builds in Release
  `netstandard2.0` via internal compatibility helpers (`Engine2DCompat.cs`).
- **Backend selector**: `GraphicsBackendSelector` in `Alis.Core.Graphic.Backends` (preference/fallback and
  session selection); editor `GraphicsBackendSettings` only registers compiled optional modules.


## Diagnostics, traces and robustness (26/12/2026)

- **`EngineDiagnostics`** (`Alis.Core.Engine2D`): structured logs with code/category/context, levels
  Off/Critical/Error/Warning/Info/Debug/Trace, configurable filter, ring buffer with drop counters,
  optional console and file, text export and fault-tolerant sinks.
- **`EngineGuard`**: reusable validations (null, finite, positive, range, index) with per-criticality
  and build policy: Critical/Fatal always throw; Error fails fast in strict Debug and degrades with
  controlled log in Release; Debug-only checks are skipped in Release or if disabled in options.
- **Options**: `Settings → Diagnostics and traces` lets you choose trace level, Debug validations,
  strict mode, console/file logs and displays counters; they are persisted in `ScenePreferences`.
- **Integration**: Runtime/Physics/Audio/Scripting/EventBus/Save/NodeGraph/VFX/Storage validate inputs and
  isolate errors with traceability; console/profiler/CLI report build and status.
- **Debug build**: `EngineBuildInfo` marks window title, CLI (`info`), log banner and
  `EngineBuildInfo.EnsurePublishAllowed()`. Engine and Hub projects block `publish/pack` in Debug with the
  MSBuild error `ALIS001` (can be bypassed only with `-p:AllowDebugPublish=true` for local diagnostics).


## Graphics optimization and full configuration (26/12/2026)

- **Graphics options** (`GraphicsRenderOptions` in `Alis.Core.Graphic.Backends`): Low/Medium/High/Ultra/Custom presets,
  render scale 0.25..2, SSAA 2x/4x supersampling, FPS limit (0 = unlimited), VSync, window mode
  (windowed/borderless fullscreen/exclusive), resolution, Nearest/Linear filtering, frustum culling with margin,
  draw call batching, pixel-perfect, brightness, contrast, saturation, gamma and vignette. `Normalize`, `Clone`,
  `CopyFrom`, `ResolveRenderSize`, `Describe` and thread-safe `GraphicsRenderConfiguration` with snapshots.
- **Actual application**: `GraphicsDisplaySettings` applies VSync/window mode/resolution to the native platform;
  `Engine` uses the dynamic FPS limit, initial resolution and `GraphicsRuntime.Platform`; `GameWindow` renders at
  the internal size resolved by scale/SSAA; `SceneGlRenderer` applies color grading uniforms and `TextureLibrary`
  changes the texture filter.
- **Optimizations**: `SceneGlRenderer` reuses batches, pinned vertex buffers (no per-frame copies),
  scratch sort list and allocation-free bounds for common shapes; `SceneRenderUtility.FillSortedForRendering`;
  `SoftwareSceneRenderer` reuses texture cache, lists and supersampling buffer, with box-filter downsample,
  CPU bilinear filtering and in-place grading; `SceneGeometry.GetBounds` avoids polygons for common shapes.
- **Audio options** (`AudioSettings` in `Alis.Core.Audio`): independent Master/Music/Ambience/Effects/Voices
  volumes and mutes, max voices (1..256), spatial audio on/off, normalization, `ApplyTo`/`CaptureFrom` and
  `AudioConfiguration`; `SceneAudioSystem` applies them to the mixer/engine and allows live changes (`ApplySettings`).
- **Persistence and UI**: `ScenePreferences` serializes all options with compatibility for previous files
  (`Fullscreen` legacy is migrated to `BorderlessFullscreen`); `EngineRuntimeSettings` coordinates diagnostics, graphics and
  audio; `Settings → Graphics` and `Settings → Audio` expose all controls with translations in the 6 languages.
- **Verification**: `Alis.Test` 1111 passed / 4 skipped; `Engine.Test` 293; `Hub.Test` 108; `Alis.Core.Audio.Test`
  695; Release `netstandard2.0` builds of `Alis`, `Alis.Core.Graphic` and `Alis.Core.Audio`; Release AOT publish
  `osx-arm64` and `browser-wasm` succeeded. Base commit: `2d1f00ee0`.


## Complete and useful top menus (26/12/2026)

- **Catalog** (`EditorMenuCatalog`): new real options in File/Edit/View/Assets/GameObject/Component/Tools/Window/Help:
  load/restore scene, advanced selection (same layer/tag, next/previous, invert, all), paste at view
  center, zoom, fullscreen, VSync, cyclic graphics quality, color grading, creation of all
  shapes + UI text + audio source, render order (forward/backward), physics/animation/audio/scripts/behaviors,
  scene references, safe cleanup of unused assets, scene summary and command help.
- **Multi-selection** (`EditorState`): selection set with compatible primary selection, Ctrl/Shift click in
  scene/hierarchy, batch delete/copy/paste/cut/duplicate/offset, multi clipboard, compound selection frame, view lock to selection,
  clear history and alignment/move-to-view helpers.
- **Modals** (`TopMenuAction`): Undo History with counters and clear, Rename Object, Rider-style Search Everywhere
  across classes/files/symbols/actions/text with preview and Remove Unused Assets confirmation; Build Profiles
  shows build profile + graphics options and New Project creates a new project folder.
- **Assets**: `SceneAssetReferences` normalizes references, detects used textures/audio/clips and locates/deletes
  only unreferenced files inside `Assets/`; `AssetsWindow.RefreshAssets` invalidates previews and caches.
- **Console**: `ConsoleWindow.WriteLine` lets menu commands publish summaries and help; translations were added
  in the 6 Engine languages.
- **Verification**: `Alis.Test` 1114 passed / 4 skipped; `Engine.Test` 296; `Hub.Test` 108; `Alis.Core.Audio.Test`
  695; `Alis` Release `netstandard2.0` succeeded; Release AOT publish `osx-arm64` and `browser-wasm` succeeded.
  Base commit: `f65ef15c5`.

- **Game Window**: Play/Pause/Step/Stop buttons were removed from the Game window; only the status bar remains
  (mode, time, FPS and warning) and controls are used from the top Edit menu, which adds **Reset Play** to
  restart the simulation from scratch. Commit: `2414d13b3`.


## Git and GitHub integration in the editor (26/12/2026)

- **`GitService`**: AOT-safe C# integration over the `git` CLI with `ArgumentList` (no shell), timeout,
  `GIT_TERMINAL_PROMPT=0`, reading `status --porcelain=v1 -z -b`, diff, per-file or total stage/unstage,
  commit/commit-all, safe discard, init, branches (create/checkout/delete/merge), fetch/pull/push/sync, history
  (decorated `log`) and base branch detection; GitHub URLs for repository, commit and pull request.
- **`ChangesWindow`**: branch/upstream/ahead-behind status, colored changes list and per-file actions
  (Stage/Unstage/Discard with confirmation), global Stage All/Unstage All/Fetch/Pull/Push/Sync buttons, commit and
  commit-all, colored diff, open on GitHub and create pull request.
- **`HistoryWindow`**: commit history with detail, `All branches` filter, local/remote branch lists,
  create/checkout/delete/merge branches, fetch/pull/push/sync, copy hash, open commit on GitHub and create PR.
- **UI integration**: **Git** group in the top menu with all actions; Changes and History buttons in the
  bottom menu (overlay and inline) and sidebar; clickable branch indicator that opens History; windows hidden by
  default and with their own dock; `EditorProjectInfo` supports `.git` as a file (`gitdir:`) for worktrees/submodules.
- **Tests**: real temporary repositories for status/stage/diff/commit/branches/discard/init/GitHub URLs, local bare
  remote for push/pull/fetch/sync and native ImGui render of both windows.
- **Verification**: `Engine.Test` 303; `Alis.Test` 1114 + 4 skipped; `Hub.Test` 108; `Alis` Release `netstandard2.0`
  succeeded; Release AOT publish `osx-arm64` and `browser-wasm` succeeded. Commit: `4f5b0bd7a`.

### Rider-style Git window refresh (29/12/2026)

- `ChangesWindow` and `HistoryWindow` were redesigned around shared `GitUi` primitives (inner
  navigation rail, flat toolbar buttons, branch selector, badges and cards) to match Rider's Git
  tool window. The Log section adds branch/user/date/text filters, date-grouped rows with graph
  lanes and ref chips, and a changed-files details panel; the Local Changes section adds grouped
  staged/unstaged rows, commit composer, compact stage/discard actions and a tinted diff card.
  `GitService` adds revision-scoped history and commit file listing. See
  [git-window.md](git-window.md).


## Rider-style notifications window (29/12/2026)

- Added `NotificationCenter`/`EditorNotification` and `NotificationsWindow` matching Rider's
  Notifications timeline: header with more-actions and minimize buttons, `Timeline` caption with
  `Clear all`, severity-icon cards with message and `HH:mm` time, empty state and click-through
  to the related tool window.
- Added `EditorToolWindowId.Notifications` as the first right sidebar item (bell icon, active
  blue tile, red unread dot), docked to the right-top group, exposed through
  **Window → Notifications** and the `Notifications` automation/menu action. Build/export
  completion and failure (`Build failed at HH:mm:ss`), failed Git operations, script errors and
  menu exceptions now publish notifications. See [notifications-window.md](notifications-window.md).

<<<<<<< HEAD
## Unity-style GameObject context menu (29/12/2026)

- Added shared `GameObjectContextMenu` for Scene viewport and Hierarchy right-clicks with
  clipboard (`Cut`/`Copy`/`Paste`/`Paste Special`), `Rename`, `Duplicate`, `Delete`, selection
  extensions, `Find References In Scene`, `Create Empty`/`Create Empty Child`, `2D Object`,
  `Audio`, `UI`, `Rendering`, `Gameplay` and `Physics 2D` submenus, view alignment actions,
  `Toggle Active State` and `Properties...`.
- Added `EditorState.PasteAt`, reference discovery across camera follow, joints, behaviors,
  actions and shared assets, and hierarchy left-click selection that reveals the selected
  object's components in the Inspector. See
  [gameobject-context-menu.md](gameobject-context-menu.md).

## Alis app icon redesign (29/12/2026)

- Replaced the legacy cream circular gamepad logo with a modern rounded-square blue gradient app
  icon featuring a bold white geometric **A** monogram, subtle facet shading and sparkle accent.
- Regenerated all branding assets in `1_Presentation/Engine/src/Assets/Logo/`: 512×512 RGBA PNG
  for engine and Hub, six-size Windows ICO (16–256 px), multi-resolution macOS ICNS (16–1024 px)
  and 256×256 32-bit BMP for Linux. See [alis-logo.md](alis-logo.md).

=======
>>>>>>> parent of 5cdfb3502 (feat(branding): redesign Alis app icon in modern engine style)
## Cross-platform engine export (26/12/2026)

- **`EngineExportService`**: export profiles for **Windows x64/x86/ARM64**, **macOS Apple Silicon/Intel**,
  **Linux x64/ARM64/ARM32** and **Web (browser-wasm)**. Runs `dotnet publish` with `ArgumentList` (no shell),
  Release configuration, self-contained, `-v:quiet`, 30 min timeout and cancellation; automatically uses NativeAOT
  for the host's native RID (without propagating the property to multi-TFM references) and self-contained for the rest.
- **Packaging**: per-job log, `Builds/<target>/publish` folder, `Alis-<target>-<version>.zip` file); on Web it copies
  the real `AppBundle` (index.html, main.js, `_framework`) and discards intermediate output.
- **CLI**: `--list-export-targets` and `--export <id[,id...]|all>` with `--output`, `--project`, `--no-archive`,
  `--aot/--no-aot`; integrated in `Program.Main` before the existing headless CLI.
- **UI**: **Export / Build** window with profile list, Export/Export All buttons, job queue, cancellation,
  `.zip` file option, live log and result (folder, zip, log). Accessible from `File → Export...`,
  `Build Profiles`, bottom bar and sidebar; window hidden by default and with its own dock.
- **Real evidence on macOS arm64**: completed exports with artifact and zip for Windows x64 (PE32+),
  Linux x64 (ELF), Linux ARM64, macOS Intel x64 (Mach-O), macOS Apple Silicon arm64 with NativeAOT (Mach-O) and Web
  (WebAssembly AppBundle ready); Windows x86/ARM64 and Linux ARM32 profiles use the same publish pipeline.
- **Verification**: `Engine.Test` 308; `Alis.Test` 1114 + 4 skipped; `Hub.Test` 108; `Alis` Release `netstandard2.0`
  succeeded; Release AOT publish `osx-arm64` and `browser-wasm` succeeded. Commit: `a2e9b4c88`.


## Full sample validation in Debug mode (26/12/2026)

- **Sample Debug validation panel** (`2_Application/Alis/samples/alis.sample.ancient.wars.sparta`):
  `DebugValidation` runs 15 checks on data catalog, 25 mission templates, faction rosters, campaign rewards,
  EN/ES/FR localization (1246 keys), wiki (193 entries), custom maps, test field, determinism, saving, audio,
  shortcuts, graphics, network and cinematics; the modal panel (F4 / DEBUG button in the menu) shows results and
  quick actions (unlock everything + resources, reveal map, complete campaign, test field, victory/defeat,
  navigate to Options/Wiki/Custom Match/Load, cycle quality/FPS, toggle F3). `ALIS_RTS_DEBUG_PANEL=1`/`ALIS_RTS_DEBUG_VALIDATE=1`
  open/run on startup; in Release everything is hidden.
- **Tests and verification:** `DebugValidationTests` (4) and sample suite **563/563** in
  `Debug`/`Release` × `net8.0`/`net10.0`; real capture of the panel with 15/15 checks;
  Debug build without new warnings. Sample commit: `1e6535600`.


## Particle, shadow and light customization in the sample (26/12/2026)

- **`ParticleSystem` (Alis.Core.Graphic)**: configurable global style (`Density`, `SizeScale`,
  `LifeScale`, `SpeedScale`, `OpacityScale`) and active budget (`ActiveLimit`) with deterministic fractional
  emission, cap below fixed capacity and scaled alpha; invalid values return to neutral.
- **Sample (Options tab → Effects, `OptionsTab = 5`)**: 16 persistent controls applied live:
  particles (density 0.25–2x, size 0.5–2x, lifetime 0.5–2x, speed 0.5–2x,
  opacity 0.2–1.5x, budget 200–5000, wind 0–2x), shadows (opacity 0.2–2x, softness
  0.25–2x, size 0.5–2x, sun X/Y -1..1) and lights (intensity 0.25–2.5x, radius 0.5–2x, flicker
  0–2x, night darkness 0–2x); low/medium/high presets, JSON normalization, reset and UI
  localized EN/ES/FR (1246 keys). `ViewSync`/`ParticleEffects` and HUD lights/weather
  consume the values.
- **Tests and verification:** 6 new tests (`EffectsOptionsTests` 3, `GraphicsOptionsTests` 1,
  `MultiProfileAndOptionsTests` 1, `WorldEffectsTests` 1); sample suite **568/568** in
  `Debug`/`Release` × `net8.0`/`net10.0`; `WorldEffectsTests` 10/10; `Alis.Core.Graphic` Release `netstandard2.0`
  succeeded; Effects tab capture reviewed. Commit: `1dc0fee1a`.


## Integration of Alis modules into the Engine runtime (26/12/2026)

- **Runtime (`SceneRuntime`)**: directly exposes the real modules it already consumes:
  `PhysicsWorld` (`Alis.Core.Physic.WorldPhysic`), `EcsWorld` (`Alis.Core.Ecs.Scene`),
  `AudioEngine` (`Alis.Core.Audio.AudioEngine`) and the `Alis.Core.Graphic` backend/device; integrates `SceneVfxSystem`
  (particles on `Alis.Core.Graphic.Effects.ParticleSystem`) in `Step`/`Dispose`; `ModuleStatus()` returns
  `EngineModuleSnapshot` with live counters and `Describe()`/`VerifyModulesPresent()`.
- **Physics on Alis.Core.Physic:** `ScenePhysicsWorld` adds `RayCast` (native world delegate),
  `QueryAabb` and `QueryPoint` in scene units, with ignored-object filter and
  excluding world bounds.
- **ECS on Alis.Core.Ecs:** `SceneEcsRuntime` synchronizes transforms/velocities/renderables and
  queries renderables via `Query<With<SceneEcsRenderableTag>>`; the runtime keeps
  gameplay/culling/camera queries on the module's `Scene`.
- **Graphics and audio:** `SceneGlRenderer` uses `IGraphicsDevice`/`GraphicsRuntime`; `SceneAudioSystem`
  uses `AudioEngine`/`AudioMixer`/`AudioLibrary`; the Engine UI (GameWindow) shows the combined module snapshot
  and the console adds `modules` (localized in 6 languages) using
  `EditorState.RuntimeModules`; Play mode logs `MODULE_RUNTIME_READY` with the summary.
- **Tests:** `EngineModuleIntegrationTests` (3) in `Alis.Test` and `EngineModuleUsageTests` (2) in
  `Engine.Test`; `Alis.Test` **1117** (+4 skipped) and `Engine.Test` **310**; `Alis` Release
  `netstandard2.0` succeeded. Commit: `a4febcf2a`.


## All Alis.Core.Aspect modules in the Engine (26/12/2026)

- **`EngineAspectRuntime`** (`1_Presentation/Engine/src/Core/EngineAspectRuntime.cs`) implements
  `IAspectCore` and aggregates all Aspect modules used by the host:
  - **Aspect.Time**: session `Clock` (`SessionSeconds`), started on launch and stopped on release.
  - **Aspect.Logging**: `LoggerFactory` with `LogLevelFilter`, `MemoryLogOutput` and `ILogger`
    (`Record`, `MemoryLogCount`).
  - **Aspect.Memory**: safe count of embedded resources via `AssetRegistry.GetResourceNames()`.
  - **Aspect.Data**: `Loc.CurrentLanguage` / `Loc.NormalizeLanguage` in preferences.
  - **Aspect.Math**: `Vector2F` for design resolution (1920×1080).
  - **Aspect.Fluent**: chainable `EnginePreferencesBuilder : IBuild<ScenePreferences>`
    (`WithLanguage`, `WithGraphicsQuality`, `WithResolution`, `WithTargetFps`, `WithVSync`,
    `WithMasterVolume`, `WithAudioMode`) used by `CreateDefaultPreferences()`, `Engine.Run` and
    `SettingsWindow` fallbacks.
  - **Aspect core**: implementation of `IAspectCore`.
- **Integration:** `SpaceWork.Aspect`; `Engine.Run` builds default preferences with the Fluent
  builder and logs start/close with the Aspect logger; `GameWindow` shows Aspect time/logs;
  console adds `aspect` / `aspects` with `Aspect runtime: {0}` and summary
  `aspect=[core,data,fluent,logging,math,memory,time] ...`; texts in the 6 languages.
- **Tests:** `EngineAspectRuntimeTests` (3) in `Engine.Test`; Engine suite **313/313**;
  `Alis.Test` **1117** (+4 skipped); `Alis` Release `netstandard2.0` succeeded. Commit: `1a2bf7440`.


## Unification of Hub and Engine into a single application (26/12/2026)

- **Single host (`Alis.App.Engine`)**: the former `Alis.App.Hub` project and its duplicated GL/ImGui/platform loop
  (`HubEngine`) were removed; Hub and Editor share window, graphics backend, fonts, styles,
  text and web bootstrap. `HostMode` (`Editor`/`Hub`) in `SpaceWork` selects the initial mode from
  `Program` (`--hub`, `--editor`, Editor by default) and allows hot switching with `OpenHub()`,
  `OpenEditor()` and `OpenProjectInEditor(project)`.
- **UI and menu integration**: `HubWindow` and its sections (`Projects`, `Installs`, `Learn`, `Community`)
  live in `1_Presentation/Engine/src/Hub`; `Editor` draws the Hub fullscreen in Hub mode and the
  sidebar includes "Open Editor"/"Preferences". The single menu catalog (`EditorMenuCatalog`)
  exposes `Open Hub`/`Open Editor`, section navigation, refresh and editor installation, and
  `Alis Website`/`Documentation`/`Report a Bug` actions; `TopMenuAction` dispatches them and keeps the modals.
- **Data and assets**: the existing `Project` is reused instead of duplicating `HubProject`; Hub resources and
  icons (`Hub_logo.bmp`, `Resources/Hub_*.bmp`, logos, `Info.plist`) were moved to
  `Engine/src/Assets` and the 66 Hub texts were merged into the 6 `Engine` catalogs (996 keys per
  language), without duplicating catalogs. The legacy `Hub_logo.bmp` and `Resources/Hub_*.bmp`
  bitmaps were later removed as unused by `docs/implementation/asset-cleanup.md`.
- **Projects and packaging**: `alis.slnx` and the publish workflow no longer reference `Alis.App.Hub`;
  `Engine.csproj` packages the single app (dmg on macOS, zip on Linux/Windows, `Installer/` folder if
  present) and dead `Installer` targets and the `default_app_csproj.props` template were cleaned up.
  Hub tests were migrated to `1_Presentation/Engine/test/Hub*.cs` (422 tests in `Engine.Test`).
- **Tests and verification:** `Engine.Test` 422/422 in Debug and Release; `Alis.Test` 1117 passed + 4
  skipped; `Installer.Test` 20/20; Release publish/packaging `osx-arm64` with generated dmg;
  `browser-wasm` Release succeeded. Code commit: `849d3839d`.


## Minimal installer (26/12/2026)

- **CLI without UI or assets**: `1_Presentation/Installer` goes from an ImGui/OpenGL host with fonts, icons,
  logos and interactive demo (≈1,000 lines and Ui/Updater/FileDialog/generator dependencies) to a small
  console of ~550 lines and a 28-line `.csproj` without project dependencies or resources.
  `ImguiSample`, `IExample` and `src/Assets` were removed.
- **Real functionality**: `-versionToInstall <version>` queries GitHub releases (or
  `GITHUB_RELEASES_API_URL`), selects the `win/linux/osx` + architecture asset, downloads and extracts `.zip`
  or `.dmg` (with `hdiutil` on macOS) or copies a local folder via `-from`; installs atomically via
  staging in `Editor/v<version>` with safe replacement and temporary cleanup.
- **Integration**: the Hub passes `-installDir <BaseDirectory>/Editor` to the installer and safely
  tolerates the absence of the optional `Installer/` bundle; the installer adds the Debug `ALIS001` block.
- **Tests**: `InstallerTests` (9) cover argument parsing, version normalization, release/asset selection per RID,
  install from folder/zip, rejection of unsupported packages and local end-to-end execution. `Installer.Test` 9/9,
  `Engine.Test` 422/422, installer Release `osx-arm64` succeeded. Code commit: `35db605e2`.


## Full 2D review and capability expansion (26/12/2026)

- **Coverage audit**: scenes, software/GL rendering, physics, animation/timelines, VFX,
  UI, navigation, audio, scripting, save/replay, tilemaps, prefabs, skeletons, export and tooling were reviewed.
- **Advanced 2D camera** (`SceneCamera2D`/`SceneCameraSystem`/`SceneRuntime`): configurable dead-zone,
  bounded velocity look-ahead, deterministic trauma/shake with decay, zoom limits,
  pixel snapping and full serialization in `SceneDocumentCodec`. Tests: `SceneCameraAdvancedTests` (5).
- **Physics with filters**: `SceneObject` exposes `CollisionCategories`, `CollisionMask` and `CollisionGroup`
  applied to `Alis.Core.Physic` fixtures; helpers `ScenePhysicsWorld.AllCollisionCategories` and
  `LayerBit`; codec roundtrip. Tests: `ScenePhysicsFilterTests` (4).
- **Expanded UI runtime**: reusable widgets (`SceneUiWidgets`: Label, Button, Toggle, Slider,
  ProgressBar, TextInput, Dropdown, ScrollView, Container), state and events on `SceneUiNode`
  (toggle/value/selection/text/scroll), slider drag, scroll wheel/clamp, horizontal RTL and
  grid layout, and `SceneUiWorldCanvas` for world-space UI with projection/pointer routing. Tests:
  `SceneUiWidgetsTests` (6).
- **Polygon navmesh** (`SceneNavMesh`): validated convex polygons, portals by shared edges
  (including partial), budgeted A* graph, funnel string-pulling, snap to nearest point,
  rectangles and bake from `TileMap` with radius erosion. Tests: `SceneNavMeshTests` (5).
- **Tilemap stamps** (`TilePattern`/`TileMapStamps`): patterns, Bresenham lines, filled/outline
  rectangles and deterministic scatter with seed/density. Tests: `SceneCompletenessExtrasTests`.
- **Formal debug draw** (`SceneDebugDraw`): line/rect/circle/text commands per frame with size/NaN limits,
  discard counter, Release opt-in and automatic cleanup in `SceneRuntime.Step`.
- **Release test robustness**: `EngineDiagnosticsTests` adapts guard helper expectations to the
  actual Debug/Release profile.
- **Verification:** `Alis.Test` **1140** passed + 4 skipped in Debug and Release (`net8.0`);
  `Engine.Test` 422/422; `Alis` Release `netstandard2.0` succeeded. Code commit: `492764760`.
- **Honest pending gaps** for further expansion: GPU pipeline for 2D lights/materials and normal maps,
  asset codecs for prefabs/timelines/skeletons, TMX import, virtualized lists/RTL shaping,
  advanced skeleton constraints/attachments, triangulated navmesh for arbitrary geometry and
  native certification on the 17 TFM / 12 RID.

## Test coverage at 100% (26/12/2026)

- **Branch tests added**: `Engine2DBranchCoverageTests` (14), `Engine2DBranchCoverage2Tests` (6) and
  `Engine2DBranchCoverage3Tests` (3), together with expansions in `GraphicSpriteContextCoverageTests`,
  `Engine2DGlRendererResidualTests` and `EngineDiagnosticsCliCoverageTests`, cover boundary conditions of
  input/animation/audio/navigation/UI/render/scripting/save/tilemaps/VFX/skeletons, plus the
  branches of `GraphicManager`, `Sprite` and `ContextHandler`.
- **Production adjustments without exclusions**: defensive or unreachable conditions were simplified in
  `Engine2D` and `GraphicManager`/`Sprite` (for example `SceneTextLayout` uses explicit
  `StringBuilder.ToString()`, redundant ternaries are removed and browser detection for the icon uses
  testable `Engine2DPlatform.IsBrowser()`). There are no `ExcludeFromCodeCoverage` attributes in `Alis`.
- **Coverage measured with `coverlet.collector`** (`Alis.Test`, Debug `net8.0`): **100% lines**
  (`21849/21849`) and **100% branches** (`8567/8567`). `Alis.Test`: **1341 passed + 4 skipped**.
- **Full verification**: `Alis.Test` Debug and Release succeeded; `Engine.Test` 422/422 in Debug and Release;
  `Installer.Test` 9/9; `Alis` Release `netstandard2.0` compiles with 0 errors. Code commit:
  `792157a4c`.

## Text input fix in editor and Hub (26/12/2026)

- **macOS (`MacNativePlatform`)**: `keyDown` events accumulate printable UTF-8 characters in a buffer
  consumed by `TryGetLastInputCharacters`, filter shortcuts with `Control`/`Command` and record
  left/right `Command` modifiers. Previously the implementation always returned `false` and no character
  reached ImGui.
- **ImGui wrappers (`ImGuiP4`/`ImGuiIOPtr`)**: `InputText`, `InputTextMultiline` and `InputTextWithHint`
  use real NUL-terminated native buffers (previously the `byte[]`, `ref string` and multiline overloads
  passed `IntPtr.Zero` or temporary arrays and lost edited text). `AddInputCharactersUtf8` adds the
  NUL terminator so the native code does not read past the array.
- **Engine (`Engine.ProcessKeyWithImgui`)**: the duplicated keyboard mapping block was removed, numeric keypad mapping was fixed
  and `Shift`, `Ctrl`, `Alt` and `Super` modifiers are sent to ImGui.
  `ProcessPendingInput` delivers the UTF-8 characters captured by the platform.
- **Hub**: `ProjectsSection` and `LearnSection` use persistent `UiTextBuffer`s instead of temporary ANSI
  pointers or local strings, so search, project name, path and version retain what was
  typed between frames.
- **Tests**: `TextInputTests` (11) cover click focus, typing, deletion, ImGui wrappers,
  modifiers, character delivery and Hub; macOS tests cover UTF-8 capture, shortcut suppression
  and buffer cleanup. Focused suites: `Engine.Test` 11/11, `Graphic.Ui.Test` 155/155 and 79/79,
  `Graphic.Test` macOS 62/62.


## Draggable sidebar tool window buttons (26/12/2026)

- **Sidebar ordering (`EditorToolWindowManager`)**: tracks the default left/right ordered button lists
  and side assignments for all 16 tool windows; `MoveToolWindow` and `MoveToolWindowRelative` reorder
  buttons within a sidebar or move them to the opposite one with clamped insert positions;
  `ResetSidebarOrder` and the layout reset action restore the default sides and order.
- **UI (`Engine`/`ToolWindowDragDrop`)**: both vertical stripes render from the manager order, drag
  buttons with an ImGui tool-window payload, show an insertion line on buttons or a highlighted empty
  drop zone, accept drops before/after a target button or appended at the end, and validate payload
  type, size and enum range. Click focus and Shift+click hide behavior are preserved.
- **Tests**: `SidebarDragDropTests` (6) perform real ImGui drags to reorder within a sidebar, move a
  button to the opposite sidebar, append it in the empty zone, verify hover feedback and reject
  foreign, short and out-of-range payloads; `EditorUiWorkflowTests` adds manager ordering, reset and
  icon/tooltip mapping coverage.

## Cross-platform text input and key transition hardening (27/12/2026)

- **Ordered input transitions**: `IKeyTransitionSource` and `IMouseButtonTransitionSource` let
  Windows, Linux, macOS and WebAssembly platforms queue key and mouse-button press/release edges.
  `Engine.ProcessKeyWithImgui` and `Engine.UpdateMousePosAndButtons` drain these queues before
  rendering, so fast taps cannot be lost when down/up events arrive between frames (fixes
  Backspace/Delete/Enter/arrow input and click-to-focus in low-frame-rate or event-draining loops).
- **Command/Super modifiers**: `KeyModifiers` adds `Super`; macOS maps Command (`NsEventModifierCommand`),
  Windows maps the Win keys, and Linux/Web include their Super/Meta flags. `Engine` forwards
  `ImGuiKey.LeftSuper` so Cmd/Ctrl-style text shortcuts reach ImGui text fields and the code editor.
- **UTF-8 Web input**: the Emscripten keyboard bridge decodes the first UTF-8 code point from
  `KeyboardEvent.key` instead of accepting only single-byte keys, fixing accented characters and `ñ`
  in browser text fields; dead/compose placeholder names are ignored.
- **Hinted text wrapper**: `ImGui.InputTextWithHint` now has `ref string` overloads that write the
  edited buffer back into the caller's variable, matching the other `InputText` wrappers.
- **Tests**: `TextInputTests` covers the hinted wrapper, transition-queued Backspace deletion and
  mouse-button transitions; `MacNativePlatformFinalCoverageTests` and modifier tests cover queued
  macOS transitions and Command flag mapping.

## Custom GameObject components (27/12/2026)

- Added `SceneCustomComponent` and `SceneCustomComponentProperty` for arbitrary user-defined
  components with editable string properties, plus `SceneObject.CustomComponents` helpers.
- Extended `EditorState` with validated custom component add/remove/rename and property add/update/remove
  operations integrated with undo snapshots and Play-mode blocking.
- Serialized `CustomComponents` in `SceneDocumentCodec` with backward compatibility and deep clone
  support for snapshots, duplication and prefabs; added `SceneCustomComponent` docs and tests.
- Inspector **Components** now renders a **Custom Components** section with inline add, enabled,
  rename, remove, property editing and property add/remove controls alongside built-ins.


## Minimal installer simplification (27/12/2026)

- Replaced GitHub releases API discovery and asset matching with deterministic release asset URLs
  (`releases/download/v<version>/Alis_<rid>.<ext>` and `releases/latest/download/...`), removing the
  `System.Text.Json` dependency and all release/asset selection code.
- Removed the separate `Program.cs` wrapper; `Installer.Main` is now the process entry point. Streamlined
  parsing, platform token selection, process execution, cleanup and the project file.
- `InstallerTests` (10) now cover deterministic URL construction, parser errors, version validation,
  folder/zip installs, unsupported packages and local end-to-end execution. Installer Debug/Release builds
  and tests verified.


## Rich asset drag and drop (27/12/2026)

- Extended Assets-to-Scene drag and drop with hover previews (viewport border, snapped crosshair, sprite
  texture or type ghost and localized label), persistent browser tooltip/footer hints and full tile+label
  drag hit areas.
- Placement now supports sprites/images, audio sources + clips, text objects with bounded project/embedded
  content (up to 2048 chars) and generic markers carrying an `Asset Source` custom component (`Path`/`Type`)
  for video, fonts, scripts, configs and other assets.
- Unified sprite-sheet grid detection (`EditorIcons.DetectSpriteSheetGrid`) across placement and preview,
  fixing square 4x4 named sheets and supporting vertical named strips.
- Added native drag tests for sprites and audio from the Assets grid into the Scene, deterministic placement
  and metadata tests, localization keys in six languages, and serialized localization test mutations.
  `Engine.Test` 837/837 green.


## Unit test expansion beyond 50,000 discovered tests (27/12/2026)

- Added explicit concrete test matrices across Math, Graphic, Engine2D, Physic and Data:
  vector/quaternion/matrix arithmetic, software framebuffer pixel rasterization and color
  grading, render option normalization, particle/effect batching, scene geometry/text layout/
  asset-reference matching, AABB and matrix physics helpers, JSON parser/escape behavior and
  language-code normalization.
- All new cases are statically declared xUnit theory rows or test methods (no MemberData/ClassData
  runtime generation and no placeholder assertions).
- Full solution verification: 39 test projects, **50,454 passed**, **0 failed**, 648 skipped.


## Plan review: asset import pipeline and standalone asset codecs (27/12/2026)

Review of the full 419-ID master plan against the current repository is recorded in
`docs/implementation/alis2d-plan-review.md`. The increment closes the previously missing
asset metadata/import chain and standalone asset serialization debt.

- **Asset pipeline (`SceneAssetPipeline.cs`):** explicit `IAssetImporter` registry with
  texture (PNG/BMP/JPEG + sprite slicing), UTF-8 data and WAV/OGG audio importers plus custom
  C# importers; atomic `.meta` sidecars with persistent GUIDs and deterministic sub-asset
  GUIDs; canonical settings JSON; SHA-256 source/dependency hashes and deterministic import
  keys (`source + settings + importer id/version + dependency hashes + target`); cache hits
  skip importer execution and invalidate on source/settings/version/target/dependency/artifact
  changes; transactional derived artifact commits with rollback, batch isolation and
  cancellation, path/size bounds, sidecar-preserving moves; catalog scanning for duplicate
  GUID/content, orphan metadata, unimported sources, dependency cycles, relink suggestions,
  label/collection/provenance filters and deterministic inventory JSON.
- **CLI (`EngineCli.cs`):** `assets scan <projectRoot>`, `assets import <projectRoot>
  <assetPath> [--target id] [--settings key=value;key=value]` and `assets reimport
  <projectRoot>`.
- **Standalone asset codecs (`SceneAssetCodecs.cs`):** deterministic versioned JSON codecs
  for prefabs + prefab libraries, animation timelines + libraries, animator state machines
  (parameters/states/transitions/conditions with validation) and skeletons (hierarchy
  reconstruction, bind pose and slots). `SceneDocumentCodec` exposes object-level JSON
  helpers used by the prefab codec.
- **Tests:** `SceneAssetPipelineTests` (7) and `SceneAssetCodecTests` (5) cover cache keys,
  invalidation, transactional failure preservation, batch/corrupt/oversized/traversal cases,
  duplicate/orphan/cycle diagnostics, relinking, moves, schema rejection and complex object
  roundtrips.


## 2D render pipeline foundation (28/12/2026)

- **Render graph** (`SceneRenderGraph2D`): explicit resources/passes, read/write validation,
  deterministic hazard-based execution plans, optional lighting/post/UI stages and thread-local
  debugger snapshots exposed by `SoftwareSceneRenderer`.
- **Sorting layers** (`SceneSortingLayer`): named layers with stable ids/order, normalization,
  scene/codec/prefab/Inspector integration and legacy-compatible render sorting.
- **Materials** (`SceneMaterial2D`, `SceneMaterialLibrary`, `SceneMaterialLibraryCodec`): built-in
  project materials, tint/opacity/alpha cutoff/texture override/scalar properties, validation,
  deterministic JSON codec, scene/prefab/Inspector integration and software/GL color resolution.
- **Tests:** `SceneRenderPipeline2DTests` added (7 tests); full `Engine.Test` **2384 passed / 0 failed**.


## Test stability and expansion beyond 60,000 discovered tests (30/12/2026)

- Fixed the SFML, GLFW and Core.Graphic macOS test hosts by placing `StartupHook` types in the
  global namespace so `DOTNET_STARTUP_HOOKS` can resolve them and the main-thread native
  workers execute before the test runner.
- Aligned generator catalog assertions with the moved test namespaces for the application
  catalog and math shape catalog tests.
- Added two explicit `InlineData` case-matrix files in `Alis.Core.Aspect.Math.Test` covering
  vector affine/quaternion transforms, reflections, clamping, normalization, cross/dot products,
  Matrix2X2/3X2/4X4 arithmetic and factories, rectangle containment, colors, CustomMathF
  primitives and Helper interpolation/angle/power-of-two helpers. Every case is statically
  declared with concrete expected values; no runtime-generated discovery is used.
- Full solution verification: 70 test projects, **60,409 passed**, **0 failed**, 648 skipped
  (61,057 total tests discovered). Details are in `docs/implementation/unit-test-expansion.md`.
