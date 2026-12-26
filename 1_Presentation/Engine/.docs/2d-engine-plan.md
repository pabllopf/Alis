# Evolution plan for the Engine toward a complete 2D engine

## Constraints
- Only modules and libraries already present in the repository are used (`Alis.Core.*`, `Alis.Extension.Graphic.Ui`, `Alis.Core.Aspect.Data`, etc.).
- No NuGet packages or external dependencies are added.
- All new code must compile for Windows, macOS, Linux, `browser-wasm` and AOT publishes.
- No dynamic reflection or runtime code generation is used for editor data.

## Target architecture
1. **2D scene model** (`Alis.App.Engine.Editor`):
   - `SceneDocument`, `SceneObject`, 2D transform, shapes, color, draw order, basic physics and metadata.
2. **Editor state**:
   - Selection, active tool, scene view (pan/zoom), grid, snapping, clipboard, undo/redo and playback.
3. **Editor 2D rendering**:
   - Immediate rendering with `ImDrawList` (compatible with desktop and WebGL2/WASM): grid, axes, world, shapes, selection and gizmos.
   - BMP/PNG sprites/textures, lines, polygons and text with culling and layer ordering.
   - OpenGL batching and Game View rendering to a framebuffer (`SceneGlRenderer`), with fallback to `ImDrawList`.
4. **Visual editors**:
   - Scene View with selection, move, rotate and scale.
   - Hierarchy with visibility, locking, creation, duplication and deletion.
   - Inspector with scene, transform, shape, color and physics.
   - Project with scene and project management.
   - Game View with Play/Pause/Step/Stop simulation.
5. **Persistence and assets**:
   - Scenes in custom JSON on `JsonNativeAot` (no reflection).
   - Desktop: project file system.
   - Web: `localStorage` bridge already existing in `alis_web.c`.
6. **2D animation and audio**:
   - Clip/frame animator (`SceneAnimationClip`), playback, events and optional link to audio clips.
   - 2D and spatial audio via `Alis.Core.Audio` (`SceneAudioSystem` on `AudioEngine`, `AudioMixer` and `AudioLibrary`).
   - Physics on `Alis.Core.Physic` already integrated in M3; audio via `Alis.Core.Audio`.
7. **Game flow and build**:
   - Integration with Alis ECS/runtime scene, gameplay components, project saving and build profiles.

## Milestones
- **M0. Cross-platform base** (completed before this plan): desktop host + `browser-wasm`, ImGui, docking, OpenGL/WebGL2 and WASM P/Invoke fix.
- **M1. 2D editor core (completed)**:
  - AOT-serializable scene model.
  - Scene View with grid, pan/zoom, selection and move/rotate/scale gizmos.
  - Hierarchy, Inspector, Project, Settings and basic Game View.
  - Undo/redo, clipboard, scene save/load and simple gravity/collision simulation.
- **M2. Advanced 2D rendering (completed)**:
  - Sprites with texture (embedded BMP/PNG or from the project), sprite sheet clipping, layer ordering, culling, lines, text and polygons.
  - OpenGL batching and final Game View rendering to a texture or framebuffer.
- **M3. 2D physics (completed)**:
  - Rigid bodies, AABB/circle/polygon colliders, triggers, friction, bounces, basic joints.
  - Integration with existing `Alis.Core.Physic`.
- **M4. 2D animation and audio (completed)**:
  - Clip/frame animator, playback, events and 2D/spatial audio via `Alis.Core.Audio`.
- **M5. Gameplay and ECS (completed)**:
  - Behavior components, built-in scripts/actions, runtime scenes linked to `Alis.Core.Ecs`.
  - Camera, input and culling systems.
- **M6. Authoring tools**:
  - Tilemap, sprite editor, timeline, prefabs, expanded change history and profiles.
- **M7. Build and publishing**:
  - Scene/project export, desktop/web profiles and AOT publish tests per platform.

## M1 milestone status
Implemented in this iteration:
- `EditorState`, `SceneDocument`, `SceneObject`, `SceneGeometry`, `SceneDocumentCodec`, `SceneStorage`.
- AOT-safe JSON save/load and web storage in `localStorage`.
- Scene View with pan/zoom, grid, snapping, selection, move, rotate, scale and shape creation.
- Hierarchy, Inspector, Project, Settings and Game View with Play/Pause/Step/Stop simulation.
- Undo/redo and clipboard.
- NativeAOT publish verified on macOS (`dotnet publish -c Release -f net8.0 -r osx-arm64`).

## M2 milestone status
Implemented in this iteration:
- `SceneShapeKind` with `Line`, `Polygon` and `Text`; `SceneObject` model with texture, sprite sheet (`SpriteColumns`, `SpriteRows`, `SpriteFrame`, `FlipX`, `FlipY`), line thickness, polygon sides and text with font size.
- `SceneGeometry` with regular polygons, endpoints and line hit test, text bounds and `PointInPolygon`.
- `TextureImageLoader` (BMP with `Alis.Core.Graphic.Image` + custom PNG decoder with `ZLibStream`) and `TextureLibrary` (cache and loading from project or embedded assets).
- `SceneRenderer` with ordering `Layer -> Order -> Id`, viewport culling, statistics (`LastDrawnObjects`, `LastCulledObjects`), sprites with sprite sheet UVs, lines, text, polygons and selection.
- `SceneGlRenderer`: OpenGL batching (`VAO`/`VBO`, shader with color/UV, 1x1 white texture) and reusable offscreen framebuffer with resize; WebGL2 adaptation via `Gl.ShaderSource`.
- Game View rendered to the OpenGL framebuffer with text overlay and fallback to `ImDrawList`; Scene View and Inspector extended for the new shapes, textures and sprites.
- Embedded and project example assets: `Assets/Sprites/Engine_hero_sheet.png` (4 frames 32x32) and `Engine_platform.bmp`.
- AOT-safe JSON serialization of all new fields and updated sample scene.
- Tests: Engine 232/232 and Hub 103/103; Debug solution without errors; web Release (`browser-wasm`) verified in headless Chrome (BMP/PNG sprites, sprite sheet, text, polygon, line and Game View with FBO, without exceptions); NativeAOT `osx-arm64` publish verified and Hub Release desktop/web compiled.

## M3 milestone status
Implemented in this iteration:
- `SceneJoint` (`Distance`, `Revolute`, `Weld`) with local anchors, frequency/damping, revolute motor, `Enabled` and `CollideConnected`; AOT-safe JSON serialization, cloning and Inspector editing.
- `SceneObject` extended with `IsTrigger`, `Density` and `FixedRotation`.
- `ScenePhysicsWorld` on `Alis.Core.Physic.Dynamics.WorldPhysic` with physics scale `100 px = 1 m`, substeps of `1/60 s`, per-body gravity (`GravityScale`), static world bounds, static/dynamic rigid bodies and position/rotation/velocity synchronization back to the scene.
- Colliders: box/AABB for rectangle, capsule, line, text and empty; circle for circle; convex polygon for triangle and regular polygon.
- Triggers/sensors with enter and exit events (`ScenePhysicsTriggerEvent`) without physical blocking.
- Friction and restitution applied to fixtures; `Distance`, `Revolute` and `Weld` joints with motors and editable properties.
- `SceneSimulation` keeps a persistent physics world per scene and `EditorState` exposes `RuntimePhysics`, reproducing the Play snapshot with a new world and cleaning it up on Stop.
- Scene view with joint visualization, differentiated triggers and HUD with bodies/joints/contacts; Inspector with new physics properties and joints section; Game View with simulation statistics.
- Sample scene extended with pendulum (Distance), crank (Revolute), trigger and 15 objects / 2 joints.
- Tests: Engine 239/239 and Hub 103/103; Debug solution without errors; web Release (`browser-wasm`) verified in headless Chrome with Play (falling bodies, joints, contacts and triggers without exceptions); NativeAOT `osx-arm64` publish verified.

## M4 milestone status
Implemented in this iteration:
- `SceneAnimationClip` with sprite sheet frames, FPS, loop and per-frame events; `SceneAnimationEvent` with name and optional audio; catalog in `SceneDocument.AnimationClips`.
- Serializable `SceneAudioClip` (WAV resource, bus, loop, base volume, cooldown, instances and priority) and audio source fields in `SceneObject`: `AudioClipId`, `AudioEnabled`, `AudioSpatial`, `AudioPlayOnStart`, `AudioVolume`, `AudioMaxDistance`.
- `SceneAnimationPlayer`: automatic playback (`AnimationAutoPlay`), `Play`/`Stop` control, speed (`AnimationSpeed`), `SpriteFrame` update, loop and events fired once per frame crossing (`SceneAnimationEventInstance`).
- `SceneAudioSystem` on `Alis.Core.Audio.AudioEngine`: `AudioLibrary` catalog, `AudioMixer`, 2D playback (`Play`), spatial with distance attenuation (`PlayAt`), loop sources (`StartLoop`), cooldown, voice limits and per-object stop.
- `SceneRuntime` composes physics + animation + audio; animation events can trigger 2D or spatial audio clips.
- `EditorState` exposes `Runtime`, `RuntimePhysics`, `RuntimeAnimation` and `RuntimeAudio`; `Play` creates the runtime and `Stop` releases it.
- Inspector with Animator and 2D/Spatial Audio sections: clip selection/creation/deletion, frame editing, FPS, loop, events, WAV resources, buses, volume, max distance, listener and source Play/Stop buttons during Play.
- Scene view with audio listener marker and HUD with clips/audio; Game View with animation event counters and audio voices/loops.
- Sample scene extended: `Hero Walk` clip (4 frames, Footstep events), catalog of 3 audio clips and sources assigned to Hero Sprite and Coin; WAV assets embedded in `Assets/Audio` and copied to the sample project.
- AOT-safe JSON serialization of animation clips, events, audio clips, listener and object fields; tests: Engine 245/245 and Hub 103/103; Debug solution without errors; web Release verified in headless Chrome with Play (active animation and events without exceptions); NativeAOT `osx-arm64` publish verified.

## M5 milestone status
Implemented in this iteration:
- Serializable `SceneBehavior` and `SceneAction`: `PlayerController`, `Patrol`, `Rotator`, `FollowTarget`, `Oscillator` and `TriggerActions` behaviors; `PlayAudio`, `PlayAnimation`, `SetVelocity`, `ApplyImpulse`, `SetActive` and `Destroy` actions.
- `SceneEcsRuntime` links each `SceneObject` to an `Alis.Core.Ecs.Scene` entity via `SceneEcsLink`, `SceneEcsTransform`, `SceneEcsVelocity`, `SceneEcsRenderable` components and behavior tags; it also keeps a `SceneEcsCamera` entity and ECS queries for the systems.
- `SceneInputSystem` / `SceneInputState` with movement axes and press detection (`Jump`, `Action`, `Fire`); `SpaceWork` reads WASD/arrows, Space, E and F from ImGui and feeds `EditorState`.
- `SceneGameplaySystem` runs behaviors before physics, applies velocity/impulses/transforms via `ScenePhysicsWorld` and processes trigger events to launch built-in action scripts.
- `SceneCamera2D` and `SceneCameraSystem`: target following with offset, exponential smoothing, zoom and world clamping; Game View uses the runtime camera and shows a marker in Scene View.
- `SceneCullingSystem`: updates `SceneEcsRenderable.Culled/Visible` via ECS query and exposes visible/culled statistics used in the HUD.
- Inspector with camera settings, behavior and action editor (types, targets, clips, values, enable/destroy) and editing controls; Game View HUD with camera/culling statistics and control help.
- Sample scene extended to 16 objects: controller for Player, drone with Patrol, trigger with audio/animation/velocity/destroy actions and camera following the Player.
- Tests: Engine 253/253 and Hub 103/103; Debug solution without errors; web Release verified in headless Chrome with Play and movement input (without exceptions); NativeAOT `osx-arm64` publish verified.

## Tool interface status (Rider-style)
- `EditorToolWindowManager` manages visibility, focus and dock restoration of tool windows (`Hierarchy`, `Project`, `Inspector`, `NodeGraph`, `Assets`, `Console`, `AudioPlayer`, `Preview`, `VideoPlayer`, `Settings`, `Scene`, `Game`).
- Functional sidebars with buttons that open/focus windows (Shift+click hides) and layout reset button; the default layout registers dock IDs to restore hidden windows.
- Rider-style bottom bar with access to Console/Assets/Audio, Edit/Play/Pause state, scene, objects, joints, clickable error/warning/log counters (open filtered Console), FPS and real Git branch (`EditorProjectInfo`).
- `ConsoleWindow` with search, severity filters, copy, auto-scroll, clear, metrics and command console (`help`, `play`, `pause`, `stop`, `step`, `save`, `load`, `sample`, `new`, `scene`, `spawn`, `select`, `delete`, `duplicate`, `copy`, `paste`, `frame`, `reset layout`, `graphics`, `nodes`, `node ...`).
- `AssetsWindow` with project tree/navigation and embedded pack (`AssetRegistry.GetResourceNames`), search, refresh, upload folder, grid/list view, folder/scene/clip creation and explicit texture/audio assignment to the selected object.
- `AudioPlayerWindow` with real per-bus mixer, mute, global stop, clip preview and object audio sources in Play.
- `ProjectWindow` with saved scene deletion (`SceneStorage.Delete`) and `SettingsWindow` with layout reset.

## Assets status: icons, previews and integrated player
- `EditorIcons` / `EditorIconKind`: own vector suite drawn with `ImDrawList` (folders, sprite sheets, images, photos, audio, video, code, settings, fonts, files, scene, shader, binary and playback/zoom/transport controls), with no atlas or external fonts.
- `AssetsWindow` in two columns: folder tree and asset grid/list with real image thumbnails. On web it lists and reads the embedded pack; on desktop it uses the project file system.
- Previews are shown outside Assets in dedicated tool windows: `PreviewWindow` (`Preview`) for images/sprites, `VideoPlayerWindow` (`Video Player`) for video and `AudioPlayerWindow` (`Audio Player`) for audio (shares the window with the runtime mixer). They open/focus automatically when selecting or double-clicking an asset, are registered in `EditorToolWindowManager`, have sidebar buttons and default layout docks.
- Image/sprite preview: PNG decoding (including 1/2/4-bit palettes), BMP and custom baseline JPEG (`JpegDecoder`), transparency background, zoom, fit and sprite sheet grid with editable columns/rows/frame.
- Audio preview: integrated player with visualizer, Play/Pause/Stop, loop, mute, volume, time, progress/seek and assignment to the selected object. Double-click starts playback.
- Video preview: integrated player with frames in an OpenGL texture. On web it uses a hidden video element + canvas bridged from `alis_web.c`; on desktop it decodes frames with the existing optional module `Alis.Extension.Media.FFmpeg` (`FfMpegWrapper` / `NativeVideoSource`). Play/Pause/Stop controls, seek (web), loop, mute, volume and time, without opening external players.
- New example assets: `Photos/Engine_photo.jpg` and `Video/Engine_trailer.mp4`, also copied to the sample project.
- Tests: Engine 264/264 and Hub 103/103; Debug solution without errors; web Release verified in headless Chrome with Preview/Audio Player/Video Player windows, embedded assets, photo, sprite sheet, audio and video playing frames in real time without exceptions; NativeAOT `osx-arm64` publish verified.

## Graphics backends and optional modules status
- Neutral graphics contract in `4_Operation/Graphic/src/Backends/GraphicsBackends.cs`: `IGraphicsBackend`, `IGraphicsSession`, `IGraphicsDevice`, `GraphicsBackendRegistry` and `GraphicsRuntime`. The engine (`Engine`, `SceneGlRenderer`, `TextureLibrary`) no longer calls `Gl` directly; it consumes the active device and compiles even if no graphics module exists.
- Optional modules in `1_Presentation/Extension/Graphic`:
  - `OpenGL` (`Alis.Extension.Graphic.OpenGL`, id `opengl`, priority 100): functional backend with native platform session, OpenGL/WebGL2 context and OpenGL device (shaders, VAO/VBO/EBO, textures, FBO, states, blend, uniforms and draw calls).
  - `Vulkan` (`Alis.Extension.Graphic.Vulkan`, id `vulkan`), `Direct3D` (`Alis.Extension.Graphic.Direct3D`, id `direct3d11`) and `Metal` (`Alis.Extension.Graphic.Metal`, id `metal`): independent modules that register their descriptor and detect the available native runtime; they are listed in Settings with their status and the engine safely falls back to another available backend.
- Enable/disable via MSBuild properties: `AlisGraphicsOpenGL`, `AlisGraphicsVulkan`, `AlisGraphicsDirect3D`, `AlisGraphicsMetal`; if the module `.csproj` is missing it is skipped automatically via `Exists(...)` without touching engine code. `AlisExtensionMediaFFmpeg`, `AlisExtensionUpdater` and `AlisExtensionFileDialog` are also optional.
- API selection in `GraphicsBackendSettings`: priority order, persisted preference (localStorage on web, temporary file on desktop), override via `ALIS_GRAPHICS_BACKEND` variable and active backend/fallback logs on startup. `SettingsWindow` shows the **Graphics API** section and `ConsoleWindow` adds the `graphics [id]` command.
- Desktop video decoding is isolated in `NativeVideoSource` (`ALIS_EXTENSION_MEDIA_FFMPEG`): if the FFmpeg module is excluded, the engine compiles and shows a controlled error in the video preview.
- Verification: Engine 268/268, Hub 103/103, Debug solution without errors/warnings, Engine build with all optional modules disabled (`AlisGraphics*=false`, `AlisExtension*=false`) succeeded, web Release `browser-wasm` verified in headless Chrome, NativeAOT `osx-arm64` publish succeeded and native FFmpeg video decoding verified by test.


## Visual node scripting status (Blueprints-style)
Implemented in this iteration:
- Serializable and cloneable model in `SceneNodeGraph.cs`: `SceneNodeGraph` (name, `Enabled`, nodes, links, `NextNodeId`/`NextLinkId`), `SceneGraphNode` (position, `Enabled`, title, actor, event, condition, delay and message) and `SceneGraphLink` with deterministic execution pins (`SceneNodePins`).
- Node types: `EventStart`, `EventTick`, `EventInput` (`Action`, `Jump`, `Fire`), `EventTrigger`, `Action`, `Branch` (`InputAction`, `InputJump`, `InputFire`, `TargetActive`, `AlwaysTrue`, `AlwaysFalse`), `Delay` and `Log`. Actions reuse M5 `SceneActionKind`: `PlayAudio`, `PlayAnimation`, `SetVelocity`, `ApplyImpulse`, `SetActive` and `Destroy`.
- Pin validation and execution: `CanConnect` rejects nonexistent nodes, self-connections, incompatible pins and cycles; `Validate` checks unique IDs, orphan links and cycles; `FindFreeNodePosition` places new nodes without overlapping.
- AOT-safe persistence in `SceneDocumentCodec`: per-object `NodeGraph` (`Nodes`, `Links`, all fields and enums), deep cloning in `SceneObject`/`SceneNodeGraph` and compatibility with scenes without a graph. `EditorState` exposes `EnsureNodeGraph`, `DeleteNodeGraph`, `AddGraphNode`, `RemoveGraphNode`, `ConnectGraphNodes` and `RemoveGraphLink` with undo/redo and Play blocking; a new graph starts with `Event Start -> Action: Play Audio`.
- `SceneNodeScriptSystem` runtime integrated into `SceneRuntime`: `EventStart` once, `EventTick` every frame, `EventInput` on press edge, `EventTrigger` when a body enters a trigger (target `-1` resolves to the entering body); output fan-out, `Branch` True/False routes, non-reentrant `Delay` with timer and `Log` to Logger/Console. Actions are executed via `SceneGameplaySystem.ExecuteAction`; target `0` = owner, `-1` = entering object, `>0` = specific ID. Depth limit 64, disabled graphs/nodes ignored and timer state reset on runtime release.
- `NodeGraphWindow` window (`Node Graph`) registered in `EditorToolWindowManager` (`EditorToolWindowId.NodeGraph`), left sidebar, default dock and `SpaceWork`; uses `ImNodes` with per-node-type styling, pan/zoom, selection, dragging, `Arrange`, node creation (`+ Start`, `+ Tick`, `+ Input`, `+ Trigger`, `+ Action`, `+ Branch`, `+ Delay`, `+ Log`), graph/node/link deletion (button or Delete key), tooltip and connection error feedback. In Play it shows script system counters and is read-only.
- Window side inspector: graph name, node title/Enabled, `InputEvent`, `ActionKind`, target (self/entering/scene objects), audio/animation clip, velocity/impulse vector, Active boolean, `Condition`, `DelaySeconds`, Log message and node/link deletion; general Inspector adds a **Node Script** section with graph opening/creation/deletion.
- Sample scene: `Goal Blueprint` on `Goal Trigger` (7 nodes, 5 links): `Event Start -> Log "Goal trigger armed"` and `On Trigger Enter -> Branch (Target Active: Player) -> Log "Goal reached!" -> Action Play Animation (Hero Sprite, Hero Walk)` with false branch `Log "Goal triggered"`.
- Console: `nodes` opens/focuses the window and summarizes the selected object's graph; `node new|delete|add <kind>|remove <id>|link <from> <to>|link <fromNodeId> <fromPin> <toNodeId> <toPin>|info` creates and edits graphs with real validation (same cycle/pin rules as the UI).
- Base ImGui/ImNodes fixes required for the editor: correct native signatures for APIs with pointers (`IsLinkCreated`, `IsLinkDestroyed`, `IsLinkDropped`, `IsNodeHovered`, `IsLinkHovered`, `IsLinkStarted`, `IsPinHovered`, selection and `IsAnyAttributeActive`) and `ImGui.TextUnformatted` fixes the `text_end` pointer (previously text width was 0 and nodes/measurements collapsed); `EditorToolWindowManager.ShowAndFocus` selects the real dock tab with `SetWindowFocus(name)`.
- New tests: `SceneNodeGraphTests` (model/validation/cloning, JSON round-trip, sample graph, runtime start/tick/input/branch/fanout/delay/timers/trigger/target `-1`/disabled graphs and nodes, editing/undo/Play blocking) and `NodeGraphWindowTest` (tool window registration, native render of the states without selection/no graph/sample graph/Play with node dimensions, text measurement and console commands).
- Verification: Engine 279/279, Hub 103/103, node tests in `Alis.Extension.Graphic.Ui.Test` 275/275, Debug solution and web Release `browser-wasm` without errors; headless Chrome verification of the node editor on web (sample graph visible with nodes, pins, links, inspector and Play) without exceptions; NativeAOT `osx-arm64` publish verified.


## Application icons and top menus status
- Cross-platform visible icons: native resources `Engine_app.ico`, `Engine_app.icns` and `Engine_app_256.bmp` for Engine and `logo.ico`, `logo.icns` and `logo_256.bmp` for Hub were generated from the official logo. The `.csproj` files declare `ApplicationIcon` and copy the icons to output/publish; Engine and Hub apply the window icon on startup (`PNG` on macOS, `ICO` on Windows, `BMP` on Linux and `app.png`/favicon on web). Linux publishes the ARGB icon via `_NET_WM_ICON`; the Hub macOS bundle uses `logo.icns` in `Info.plist`/`Resources`; web `index.html` declares favicon and `apple-touch-icon`.
- Unified menus: `EditorMenuCatalog` (Engine) and `HubMenuCatalog` (Hub) define `Alis`, `File`, `Edit`, `View`, `Assets`, `GameObject`, `Component`, `Tools`, `Window` and `Help` groups with actions and shortcuts; `TopMenuAction` implements real operations (scene, undo/redo, clipboard, play/pause/step/stop, views, tool windows, layout, help, quit) without throwing `NotImplementedException` from the UI. `NativeAppMenu` installs the native macOS menu via AppKit/NSMenu with an AOT-safe managed callback and shortcuts; on Windows/Linux/web the same menus are drawn inside the window (below the title bar): Engine integrates them in the upper DockSpace bar and Hub in its main window. If the native macOS menu is unavailable, the internal menu is used automatically as fallback.
- Verification: Engine tests (menu/icon campaign added) and Hub tests (menu catalog/actions added), web compilation and headless Chrome captures of Engine and Hub showing functional icons/favicon and dropdown menus without exceptions.

## Multi-language system status (Engine and Hub)
- Shared core `Alis.Core.Aspect.Data.Localization` (`Loc`, `LanguageInfo`): flat UTF-8 JSON catalogs (`source text => translation`), code normalization (`es-ES`, `es_ES`, `ES` → `es`), startup detection (`ALIS_LANGUAGE` → saved preference → system culture → English), fallback to English and to the source text itself, cultural formatting (`Loc.F` with placeholders), `LanguageChanged` event, catalog loading/merging and registration of external entries. It is 100% AOT-safe (no reflection or generators at runtime) and uses `JsonNativeAot.ParseStringDictionary`.
- Embedded catalogs copied to `Localization/Locales/<code>.json` in `1_Presentation/Engine/src/Localization/Locales` (698 keys) and `1_Presentation/Hub/src/Localization/Locales` (86 keys) for `en`, `es`, `fr`, `de`, `pt` and `it`. External files next to the executable (`Localization/Locales/<code>.json`) are automatically merged over the embedded ones to update translations without recompiling; Engine and Hub expose `Reload()`/`ReloadExternalCatalogs()` and a reload button in Settings.
- `EngineLocalization` and `HubLocalization` register the languages, resolve the initial language and persist the preference (`localStorage` on web with `engine.language`/`hub.language` keys, temporary file on desktop). Engine offers a language selector in Settings and Hub in Preferences; both menus include a **Language** group with all native languages (also in the native macOS menu, which is rebuilt when the language changes).
- UI translation: menus and actions (`EditorMenuCatalog`, `TopMenuAction`, `HubMenuCatalog`, `HubMenuAction`), sidebars/bottom bars, tool windows and stable titles with `###ID` (Engine), Inspector, Assets, Console, Node Graph, Settings, Scene/Game/Project/Hierarchy, Preview/Audio/Video, modals and states; Hub (Projects, Installs, Learn, Community, Preferences, About and menus). Data texts (scene/object/project names, paths or resources) are kept as-is.
- Added tests: `LocalizationTests` (Engine) and `HubLocalizationTests` (Hub) verify registration of the 6 languages, complete catalogs without missing keys, translation and formatting in Spanish/French/German/Portuguese/Italian, entry overrides, fallback, native render of Settings in Spanish and localized Hub menu labels.

## Explicit integration of Alis modules in the runtime (2026-12-26)
- `SceneRuntime` exposes `PhysicsWorld` (`Alis.Core.Physic.WorldPhysic`), `EcsWorld` (`Alis.Core.Ecs.Scene`), `AudioEngine` (`Alis.Core.Audio.AudioEngine`) and the `Alis.Core.Graphic` backend; integrates `SceneVfxSystem` (particles on `Alis.Core.Graphic.Effects`) in step and dispose.
- `ScenePhysicsWorld` adds `RayCast`, `QueryAabb` and `QueryPoint` backed by `Alis.Core.Physic` broadphase and raycast.
- `EngineModuleSnapshot`/`EngineModuleStatus` summarize active modules; `GameWindow` shows the snapshot and the console supports `modules`; `EditorState` logs `MODULE_RUNTIME_READY`.
- Verification: `EngineModuleIntegrationTests` (3) in `Alis.Test`, `EngineModuleUsageTests` (2) in `Engine.Test`; `Alis.Test` 1117 (+4 skipped), `Engine.Test` 310; `Alis` Release `netstandard2.0` succeeded.

## All Alis.Core.Aspect modules in the Engine (2026-12-26)
- `EngineAspectRuntime : IAspectCore` aggregates `Aspect.Time.Clock`, `Aspect.Logging` (LoggerFactory/ILogger/MemoryLogOutput/LogLevelFilter), `Aspect.Memory.AssetRegistry`, `Aspect.Data.Localization.Loc`, `Aspect.Math.Vector2F` and `Aspect.Fluent.IBuild<ScenePreferences>` (`EnginePreferencesBuilder`).
- `SpaceWork.Aspect`, `Engine.Run` (default Fluent preferences and session traces), `SettingsWindow`, `GameWindow` and the new `aspect` console command consume the Aspect runtime.
- Verification: `EngineAspectRuntimeTests` (3), `Engine.Test` 313/313, `Alis.Test` 1117 (+4 skipped), `Alis` Release `netstandard2.0` succeeded. Commit: `1a2bf7440`.
