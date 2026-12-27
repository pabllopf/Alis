# H0 Audit — ALIS 2D on the existing repository

Audit date: 25/12/2026. Audited base commit: `7d549bcc2` (plus H0).
Goal: map the modular C# master plan onto the actual code, without assuming proposed names or removing existing capabilities.

## 1. Actual environment and toolchain
- Audit OS: macOS 27.3 arm64 (`osx-arm64`).
- .NET SDK: 10.0.203 active; 2.2.207, 3.0.103, 6.0.428, 7.0.410, 8.0.420/421, 9.0.313, 10.0.203 and preview 11 installed.
- Available runtimes: 2.2.8, 3.0.3, 6.0.36, 7.0.20, 8.0.26/27, 9.0.15, 10.0.7. There are no native .NET Framework runtimes on this host (only Windows could run them).
- Solution: `alis.slnx`; verified Debug build; `Alis.App.Engine` (with Hub integrated as a host mode) targets `net8.0`; shared libraries use the `.config/Config.props` matrix. NativeAOT `osx-arm64` and Release `browser-wasm` publishing verified in the previous session.
- Non-C# dependencies already present (no new ones added): native `cimgui` (ImGui UI; per-RID runtime), `alis_web.c`/Emscripten/OpenAL/libEGL bridge on web, Win32/X11/AppKit/OpenGL P/Invoke bindings in `Alis.Core.Graphic`, native OpenAL/GL used by audio/video. All proprietary engine/editor/runtime/DTO/serialization logic is C#.

## 2. Actual subsystem map

| Plan (concept) | Actual existing implementation | Status | Tests |
|---|---|---|---|
| Core/Math/IDs/time | `Alis.Core`, `Alis.Core.Aspect.Math`, `Alis.Core.Aspect.Time` | EXISTING/PARTIAL | Core/Math suites in the repo |
| Localization | `Alis.Core.Aspect.Data.Localization.Loc` + `Alis.App.Engine` catalogs (en, es, fr, de, pt, it) | EXISTING (partial: no advanced pseudolocale/plural/ICU) | `LocalizationTests`, `HubLocalizationTests` |
| Scenes/entities/hierarchy | `SceneDocument`, `SceneObject`, `SceneDocumentCodec`, `SolutionWindow` | EXISTING (flat model, no GUID/subID or prefabs) | `EditorStateTests`, `SceneNodeGraphTests` |
| Inspector/undo/redo | `EditorState` JSON snapshots, `InspectorWindow` | EXISTING | `EditorStateTests`, `EditorUiWorkflowTests` |
| 2D canvas/gizmos/selection | `SceneWindow`, `SceneView`, `SceneGeometry`, `SceneRenderer` | EXISTING | `SceneWindowTest`, `EngineCoordinateTests` |
| Simulation/Play/Pause/Step/Stop | `EditorState`, `SceneRuntime` | EXISTING (delta clamp 50 ms, no configurable fixed-step) | `EditorStateTests`, `SceneGameplayEcsTests` |
| Assets/catalog/import | `AssetsWindow`, `AssetRegistry`, `TextureImageLoader`, `JpegDecoder`, `TextureLibrary`, previews | EXISTING (no `.meta`/persistent GUID or reimport keys) | `AssetsWindowTest`, `EditorStateTests` |
| 2D render/sprites/atlas | `SceneRenderer`, `SceneGlRenderer`, embedded GL/WebGL shaders | EXISTING | render tests/partial Goldens |
| Cameras/culling/layers | `SceneCamera2D`, `SceneCameraSystem`, `SceneCullingSystem`, order/layer | EXISTING (no parallax/rigs) | `SceneGameplayEcsTests` |
| Materials/lights/post | no 2D material/light pipeline | MISSING / H4 | — |
| TileSets/TileMaps | only textual references; no tilemap model | MISSING / H3 | — |
| Frame/clip animation | `SceneAnimationClip`, `SceneAnimationPlayer` | EXISTING (no timeline/curves/state machine) | `SceneAnimationAudioTests` |
| Skeleton/Rig/IK | does not exist | MISSING / H5 | — |
| Particles/trails | does not exist | MISSING / H4 | — |
| 2D physics/collisions/triggers/joints | `ScenePhysicsWorld` on top of `Alis.Core.Physic` | EXISTING | `ScenePhysicsTests` |
| Movement/controller | PlayerController/Patrol/Rotator/Follow/Oscillator behaviors | EXISTING/PARTIAL | `SceneGameplayEcsTests` |
| Input | `SceneInputSystem` (key polling), `SpaceWork` fixed WASD/Space/E/F mapping | PARTIAL (no remappable ActionMap) | input ECS tests |
| 2D audio/mixer | `SceneAudioSystem`, `SceneAudioClip`, `AudioPlayerWindow` | EXISTING | `SceneAnimationAudioTests`, `AudioPlayerWindowTest` |
| Game UI/controls | no 2D runtime UI; ImGui is the editor | MISSING / H4 | — |
| C# scripting/events | static C# behaviors/actions + visual graph (`SceneNodeGraph`, `SceneNodeScriptSystem`) | PARTIAL (no registrable C# script API) | `SceneNodeGraphTests` |
| Visual programming | `NodeGraphWindow` with ImNodes, Event/Action/Branch/Delay/Log | EXISTING | `NodeGraphWindowTest` |
| Navigation/AI | does not exist | MISSING / H5 | — |
| Runtime data/save | `SceneDocumentCodec`/`SceneStorage` (full scene); no dedicated runtime snapshot | PARTIAL | `EditorStateTests`, `SceneNodeGraphTests` |
| Network/multiplayer | `Alis.Extension.Network` exists as an extension; local runtime without network | X / DO NOT IMPLEMENT per plan | — |
| Procedural tools/kits | out of scope X | X | — |
| Console/diagnostics | `ConsoleWindow` with filters/metrics/commands; `ConsoleDiagnostics` | EXISTING/PARTIAL | `ConsoleWindowTest` |
| Profiler/memory | FPS/HUD/counters; no formal profiler | PARTIAL / MISSING H4 | — |
| Export/build/CLI | SDK build and csproj bundles; no project/headless CLI | PARTIAL / H2 | manual build tests |
| Testing/QA | Engine/Installer/extension test projects; no 17 TFM/12 RID CI matrix | PARTIAL | — |
| Plugins/packages/SDK | existing extension/backend registry; no packages/lockfile | PARTIAL | `GraphicsBackendTests` |
| VCS/collaboration | host Git only; out of engine | T/limited | — |
| Security/recovery | ad hoc path/URL validation; no general safe mode/recovery | PARTIAL | — |
| Documentation/onboarding | `.docs/2d-engine-plan.md`, readme; no generated API reference | PARTIAL | — |
| Core/jobs/platform | `INativePlatform`, `GraphicsBackendSettings`, `NativeAppMenu`, web/desktop capability | EXISTING/PARTIAL | `GraphicsBackendTests`, Web tests |
| Vector geometry/curves/text | `SceneGeometry`, simple scene text; no curves/vector paths | PARTIAL | `SceneGeometry` tests |
| Editor search/productivity | hierarchy/assets/console search | PARTIAL | UI tests |

## 3. Prioritized gaps (plan review)

### H0 (this delivery)
- [x] Actual audit (`docs/implementation/alis2d-audit.md`).
- [x] ADRs for conventions/toolchain/architecture (`docs/implementation/alis2d-adr.md`).
- [x] Required 17 TFM + 12 RID matrix and mobile entries PLANNED tracked in the audit, tracker and engine tests without false certifications.
- [x] Tracker `docs/implementation/alis2d-tracker.json`.
- [x] Validation tests for the manifest and for the H0 documentation.
- [ ] Close evidence for more RIDs/TFMs (requires real Windows/Linux/ARM32/musl runners; not available on this host).

### H1/H2/H3 next suggested increments (without creating new modules)
1. **Static C# scripting API** (SCR-02/04/05): runtime script interface, AOT-safe static registry, object association, Start/Tick/Trigger events, serialization and tests.
2. **Prefabs** (PFB-01/02/03/05/06): serializable templates, instantiation with new IDs, linking/variants and roundtrip/undo tests.
3. **TileSets/TileMaps** (TIL-01/03/04): tile model, cells with negative coordinates, layers, dirty/chunks, basic rendering and tests.
4. **Runtime snapshots/save-game** (DAT-03/04/05): capture/restore of dynamic runtime state, version/corruption validation and tests.
5. **Input ActionMap** (INP-03/04): named actions, keyboard bindings, snapshots and tests.
6. **Portable profile and TFM/RID harness** (CMP-02..23): consumer projects and evidence matrix; do not create new runtime modules without approval.
7. **CLI/headless client** (BLD/OPS): validation/export from the command line on the existing host, without mandatory UI.
8. **Deferred/do not do:** 3D, multiplayer networking, genre frameworks, image editors/DAW, marketplace, embedded VCS, complex semantic merge analysis, gameplay AI; Android/iOS only planned contracts.

## 4. CMP-01..24 — initial status
- CMP-01: audited in this document (native dependencies inventoried).
- CMP-02..05: partial; multi-TFM matrix exists in `.config/Config.props`; per-TFM harness and Windows evidence still missing.
- CMP-06..23: per-row status tracked in the audit and tracker; `CERTIFIED` is not claimed without a real device/runner.
- CMP-24: `PLANNED`; no SDK/mobile device, only existing platform extension points.

## 5. Decisions requiring owner approval before creating new modules
Any extraction into new assemblies (`Alis.Graphics2D`, `Alis.Modules.*`, `Alis.Tools.*`, `Alis.Editor.*` as separate projects) requires an explicit question. In the meantime, features are implemented in `Alis.App.Engine`/existing libraries so as not to break the solution or multiply assemblies.

## Plan review update — 27/12/2026

- Assets/catalog/import is no longer metadata-free: `SceneAssetPipeline.cs` adds persistent
  `.meta` GUIDs, deterministic sub-assets, importer registry, canonical settings, dependency
  hashes/import keys, cache skip/invalidation, transactional derived commits, moves/catalog
  diagnostics and CLI `assets` commands. Editor metadata/reimport UI and background watcher
  remain partial (`AST-01/06/07`).
- New `SceneAssetCodecs.cs` adds standalone deterministic codecs for prefab libraries,
  timelines, animator state machines and skeletons, closing the earlier serialization debt.
- Remaining largest gaps identified: unified 2D materials/lighting/post-processing
  (`MAT-01..12`), glyph rasterization/atlas text rendering, editor integration of new models,
  advanced audio/VFX/rigging and real multi-RID/TFM compatibility certification.
- Full gap review: `docs/implementation/alis2d-plan-review.md`.
