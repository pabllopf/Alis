# Alis Project Memory

Persistent working memory for future agent sessions. Last updated: 02/01/2027.
This document is written in English and complements `AGENTS.md` and
`.github/copilot-instructions.md`; those files remain the source of truth for
mandatory repository rules.

## 1. Repository Snapshot

- Repository: `Alis`, a fully managed C# multimedia, application, tooling and game
  development ecosystem.
- Solution: `alis.slnx` (also `alis.sln` for IDEs and `.config/default.sln`).
- SDK: .NET 10 (`global.json` requests `10.0.0`, `rollForward=latestMajor`).
- Branch: `master`, clean working tree at `5285c7bdd`
  (`fix(build): keep Rider mobile run configs responsive`).
- Scale: ~194 `.csproj` files and ~5,900 `.cs` files (including tests, samples,
  generators and extensions). The checkout is large (~32 GB with `bin`/`obj`).
- Assembly version in `Directory.Build.props`: `1.5.6`.
- License: GNU GPL v3.0.

## 2. Layered Architecture

Dependency direction is strictly downward; reverse or cross-layer violations are
forbidden:

```text
1_Presentation -> 2_Application -> 3_Structuration -> 4_Operation -> 5_Declaration -> 6_Ideation
```

| Layer | Main contents |
| --- | --- |
| `1_Presentation` | `Engine` (`Alis.App.Engine`), `Installer` (`Alis.App.Installer`), `Benchmark`, `Extension/*` (UI, graphics backends, audio/video, network, AI, cloud, payment, etc.) |
| `2_Application` | `Alis` facade/runtime (`Alis.csproj`, `Alis.Generator`) and all samples under `2_Application/Alis/samples` |
| `3_Structuration` | `Alis.Core` abstractions and `Alis.Core.Generator` |
| `4_Operation` | `Alis.Core.Audio`, `Alis.Core.Ecs`, `Alis.Core.Graphic`, `Alis.Core.Physic` plus their generators/samples/tests |
| `5_Declaration` | `Alis.Core.Aspect` contracts and tests/samples |
| `6_Ideation` | `Alis.Core.Aspect.Data`, `Fluent`, `Logging`, `Math`, `Memory`, `Time` plus generators/samples/tests |

Module layout convention: `module/src` (library), `module/test`, `module/sample`
and often `module/generator` for Roslyn source generators.

### Main modules

- **Alis (`2_Application/Alis/src`)**: facade and runtime composition, ECS
  gameplay types, `Builder`, `VideoGame` entry point, generated application
  catalog. `Alis.Generator` emits concrete `IBuild<T>`/`IGame` discovery.
- **Engine (`1_Presentation/Engine/src`)**: the editor/authoring application and
  integrated Hub host. Main folders:
  - `Engine2D/`: canonical 2D scene model (`SceneDocument`, `SceneObject`),
    runtime (`SceneRuntime`), ECS/camera/culling, physics, audio, input actions,
    prefabs, tilemaps, timeline animation, state machines, skeletons, scripting,
    save/snapshots, replay, navigation, VFX, UI runtime/layout, text, vector
    geometry, software/GL renderers, validation and headless CLI (`EngineCli`).
  - `Editor/`: editor state/undo, ImGui windows, tool window management, styles,
    asset import/preview, Git integration, notifications, preferences, syntax
    highlighting, background processes.
  - `Hub/`: integrated project hub sections/models (standalone Hub project was
    retired; tests live in Engine tests).
  - Other folders: `Agent` (AI assistant/MCP), `Export` (desktop/mobile/web export
    profiles), `Browser`, `Shortcut`, `Configuration`, `Menus`, `Windows`,
    `Core`, `Demos`, `Localization` (Catalogs for en/es/fr/de/pt/it).
  - `Alis.App.Engine` keeps `RunAnalyzersDuringBuild`, `EnableAotAnalyzer` and
    `EnableTrimAnalyzer` enabled; Release RID builds default to `PublishAot=true`
    except `browser-wasm`.
- **Engine2D / ALIS 2D**: implemented inside existing projects (no new modules
  without owner approval). Verified features: software/GL rendering, prefabs,
  tilemaps, save/checksum/migrations, C# scripting/events, timeline/state-machine
  animation, grid navigation, CPU VFX, vector geometry, UI runtime/text,
  skeletons/skinning/IK, CLI (`validate`, `export`, `run`, `render`, `info`),
  diagnostics (`EngineDiagnostics`/`EngineGuard`), graphics/audio settings.
- **Graphics (`4_Operation/Graphic/src`)**: `IGraphicsBackend` abstraction,
  OpenGL/WebGL rendering, platform integrations (`Platforms/{Win,Osx,Linux,Web,
  Android,Ios,Mobile}`), software framebuffer/renderer, `PlatformCapabilities`,
  2D effects, UI renderer/batch/bitmap font, texture/image loaders, backend
  selector. Optional graphic backend extensions: OpenGL, Vulkan, Direct3D, Metal,
  Glfw, Sdl2, Sfml, plus `Graphic/Ui` (cimgui/ImGui/ImPlot/ImNodes/Guizmo).
- **ECS (`4_Operation/Ecs`)**: archetype-based ECS, queries, systems, runners,
  events, marshalling; `Alis.Core.Ecs.Generator` emits component/archetype code
  and diagnostics for invalid partial component declarations.
- **Physic (`4_Operation/Physic`)**: Box2D-style 2D physics (dynamics, contacts,
  joints, collisions, shape decomposition, controllers, path manager).
- **Audio (`4_Operation/Audio`)**: audio engine/players (Windows WASAPI,
  Android `MediaPlayer`, iOS/AVFoundation, OpenAL/web), buses, settings.
- **Aspect libraries (`6_Ideation`)**: `Data` (AOT-safe JSON + localization `Loc`),
  `Fluent` (builders + `AotReflectionAnalyzer`), `Logging` (logger factory,
  formatters, filters, outputs), `Math` (vectors/matrices/shapes/collections),
  `Memory` (asset/resource access generators with `ALIS0011`–`ALIS0013`
  diagnostics), `Time` (clock/time units).
- **Extensions (`1_Presentation/Extension`)**: Ads/GoogleAds, Ai/Agent, Cloud
  (DropBox, GoogleDrive), Graphic backends + UI, Io/FileDialog, Language
  (Dialogue, Translator), Math (HighSpeedPriorityQueue, ProceduralDungeon),
  Media/FFmpeg, Network, Payment/Stripe, Profile, Security, Thread, Updater.
- **Samples**: 31 sample folders under `2_Application/Alis/samples` including
  Breakout, Circuit_Master, Farming_Simulator, Grandmaster_Chess,
  Mechanic_Empire, Minesweeper, PacMan, Pool_Legends, Project_Z, Spherical,
  Tetris and lower-case `alis.sample.*` games (Egg, Asteroid, Space Simulator,
  Sparta, Rogue, Dino, Pong, Snake, Flappy Bird, etc.). Most have `src` + `test`;
  many also have desktop/web heads and mobile metadata.
- **Benchmark (`1_Presentation/Benchmark/src`)**: BenchmarkDotNet ECS/UI/memory
  benchmarks; quick `AlisPerformanceBenchmarks` suite documented in
  `docs/implementation/performance-benchmark.md`.
- **Installer (`1_Presentation/Installer/src`)**: minimal installer app; Release
  Engine bundle targets copy its output into the Engine `Installer/` folder.

## 3. Shared Build System

All projects import shared MSBuild configuration. Read the files before editing
build behavior:

- `.config/Config.props` (imported first in every `.csproj`):
  - Resolves configuration/platform pair to target OS, RID and TFMs.
  - Configurations: `Debug;Release;Android;Browser;Ios;Linux;Osx;Win`.
  - Platforms: `AnyCPU;x64;x86;arm;arm64;simulator_arm64;simulator_x64;wasm`.
  - Sets `AlisLibraryMode`, `AlisGeneratorMode`, `AlisTestMode`,
    `_AlisDesktopOnly`, mobile flags, define constants (`OSX`, `WIN`, `LINUX`,
    `ANDROID`, `IOS`, RID-derived symbols, `ALIS_*` feature constants).
  - Imports `.config/Library.props` for source libraries (`Alis`, `Alis.Core*`,
    `Alis.Extension.*`).
- `.config/Config.targets` (imported last): collapses multi-target executables
  to one runnable TFM for platform selection; mobile sample app profile
  (`net10.0-android`/`net10.0-ios`, shared hosts and manifests); shared browser
  profile and `.config/web` host; iOS simulator launch override.
- `.config/Library.props`: packaging metadata, warning-as-error policy, analyzer
  and project-reference matrix (explicit references per layer, generators as
  analyzers with `OutputType=Analyzer`, `netstandard2.0`), TFM matrix:
  - Debug: `net8.0;net10.0` unless `-p:AlisFullTargetFrameworks=true`.
  - Release: historical matrix `netcoreapp2.0`–`3.1`, `net5.0`–`net10.0`,
    `netstandard2.0;2.1`, `net461`–`net481`.
  - Platform-selected library builds trim to `net8.0;net10.0` or mobile TFMs.
  - Extension-specific NuGet references exist for Stripe/GoogleAds/GoogleDrive/
    DropBox; benchmark has its own comparison packages.
- `.config/default/*.props`: templates for libraries, tests, generators, samples
  (desktop/web/android/ios), apps and benchmark. Most projects are tiny and only
  import `Config.props`/`Config.targets` with a few properties.
- `Directory.Build.props` / `Directory.Build.targets`:
  - Per-configuration NuGet assets path `obj/$(Configuration)/`.
  - Shared version and test TRX output under `.test/$(TargetFramework)/`.
  - Desktop-only projects (tests, Engine, Installer, Benchmark) become empty
    desktop shells under `Android`/`Ios` solution configurations to avoid
    `NU1201` and Rider reload loops.
- Asset pipeline (in shared templates and several project files): hashes
  `Assets/**` into an incremental manifest, zips to `assets.zip` and embeds it as
  `Alis.Assets.assets.zip`; `Alis.Core.Aspect.Memory` generator emits resource
  accessors and validates inputs.
- `.config/target/alis.targets`: packaged MSBuild targets template.
- `.config/coverlet.runsettings`, `.config/xunit.runner.json`.

## 4. Build, Run and Test Workflows

Standard commands from repository root:

```bash
dotnet restore alis.slnx
dotnet build alis.slnx -c Debug
dotnet test alis.slnx
```

Recommended focused test gate: `dotnet test <test-project> -f net10.0`
(`docs/testing-conventions.md`). Test results go to
`.test/<TargetFramework>/`. Test projects target `net8.0;net10.0` by default
(platform tests may skip via attributes).

Legacy `netstandard2.0` library test mode is opt-in with
`-p:AlisTestLibraryTargetFramework=netstandard2.0`. The xUnit host remains on
`net10.0`, the module source library (and transitive framework libraries) is
restored/built for `netstandard2.0`, and the test compilation defines
`NETSTANDARD2_0` so conditional branches and test guards match the legacy
build. Assets, outputs and TRX files are isolated under
`obj/<Configuration>-netstandard2.0/`,
`bin/<Configuration>/<RuntimeIdentifier>/lib/<TargetFramework>/netstandard2.0/`
and `.test/<TargetFramework>/netstandard2.0/`. All 33 non-sample module test
projects pass in this mode; sample tests, Engine, Installer, Benchmark and the
net8-only Direct3D/Metal/OpenGL/Vulkan backend tests stay on modern TFMs.
The ECS generator emits a file-local `ModuleInitializerAttribute` polyfill in
its generated registry so `netstandard2.0` libraries and modern test hosts
never collide on `System.Runtime.CompilerServices.ModuleInitializerAttribute`.

Platform/sample commands:

```bash
# Browser sample (shared WasmAppHost and web host profile)
dotnet run --project 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj \
  -c Debug -p:Platform=wasm

# Android sample (requires Android SDK/JDK; see mobile-platforms.md)
dotnet build 2_Application/Alis/samples/alis.sample.egg/src/Alis.Sample.Egg.csproj \
  -c Android -p:Platform=arm64 \
  -p:AndroidSdkDirectory="$HOME/Library/Android/sdk" \
  -p:JavaSdkDirectory="$HOME/Library/Android/jdk"

# iOS simulator
dotnet build 2_Application/Alis/samples/alis.sample.egg/src/Alis.Sample.Egg.csproj \
  -c Ios -p:Platform=simulator_arm64

# Engine desktop Release publish / NativeAOT
dotnet publish 1_Presentation/Engine/src/Alis.App.Engine.csproj \
  -c Release -r osx-arm64 --self-contained true
```

Important constraints:

- Debug builds cannot be published/packed: Engine and Hub projects emit
  `ALIS001`; bypass only with `-p:AllowDebugPublish=true` for local diagnostics.
- Engine Release macOS builds create `Alis.app` + DMG; Linux/Windows create zip
  bundles and copy the installer output.
- Repository scripts live in `docs/scripts/{macos,linux,windows}`:
  `run_tests.sh`/`run_tests.bat` test every non-template csproj in Debug and
  Release; `build_all.sh` and `pack_all.sh` handle production projects.
- Platform runtimes/libraries: SDL2/OpenAL/GL native libraries under per-module
  `runtimes/`; web bridge in `.config/web` and Engine `web/`.
- Mobile profiles are documented in `docs/implementation/mobile-platforms.md`
  (SDK/workload requirements, emulator/AVD setup, signing, simulator launch
  fallback `.config/mobile/ios/launch_ios_simulator.sh`). Android host lives in
  `.config/mobile/android/AlisMainActivity.cs`; iOS host in
  `.config/mobile/ios/AlisMobileMain.cs` + `Info.plist`.
- Engine export targets include desktop RIDs plus `android-arm64`, `android-x64`,
  `ios-arm64`, `ios-simulator-arm64`, `ios-simulator-x64`. iOS device publish
  needs Apple signing.

## 5. Mandatory Repository Rules (Quick Reference)

Full rules: `.github/copilot-instructions.md` (903 lines) and `AGENTS.md`.

- **English only** for source, identifiers, XML docs, documentation, commits,
  PR descriptions and persistent memory files, even when the user writes in
  Spanish or another language.
- **Do not create new projects/solutions or change dependency direction**.
  Do not edit `.csproj` unless explicitly requested; avoid modifying shared build
  infrastructure without necessity.
- **No third-party dependencies** for framework code (standard .NET/native APIs
  and internal modules only; existing project-bound NuGet packages are
  pre-existing exceptions). Existing framework code is fully managed C#; native
  interop is only platform/UI/audio bridge code already present.
- **XML documentation comments only** in C# (`/// <summary>` etc.); do not use
  `//` or `/* */` comments. All public/protected/internal APIs need docs.
- **AOT safety**: no runtime reflection metadata, `System.Reflection.Emit`,
  dynamic code generation, or reflection-based JSON serialization. Use
  `JsonSerializerContext`/source-generated metadata, generated catalogs and
  AOT-safe helpers. `AotReflectionAnalyzer` (`ALIS001`–`ALIS010`) enforces this;
  module generators emit `ALIS0011`–`ALIS0021` diagnostics for missing metadata.
- **Performance first**: avoid LINQ/boxing/hidden allocations in hot paths; use
  spans, reuse buffers, deterministic code; keep old TFM compatibility through
  `#if` guards.
- **Coding style**: UTF-8, LF, 4 spaces, explicit types (`var` avoided per
  `.editorconfig`), block-scoped namespaces, expression-bodied members where
  preferred, accessible modifiers required, max line length 392; see
  `.editorconfig` and `AGENTS.md` for exact naming/formatting.
- **TDD and tests**: every behavior change needs tests; follow
  `docs/testing-conventions.md` (xUnit, Moq, boundary `[Theory]`, no sleeps or
  wall-clock time in new tests, restore process-wide config/state in `finally`,
  isolate preferences/storage, platform skips via existing attributes).
- **Outputs/files**: do not commit build artifacts, temporary reports or generated
  outputs; only create documentation when explicitly requested or required for a
  behavior/workflow change. Keep all docs English.

## 6. Source Generators and Diagnostics

Catalog: `docs/implementation/generator-catalog.md`.

- `Alis.Generator`: application catalog (`IBuild<T>`, `IGame`).
- `Alis.Core.Generator`: core module manifest/assembly identities.
- `Alis.Core.Audio.Generator`: audio players/buses catalog.
- `Alis.Core.Graphic.Generator`: graphics backends catalog.
- `Alis.Core.Physic.Generator`: shapes/joints/controllers catalog.
- `Alis.Core.Aspect.Logging.Generator`: logging components/log levels.
- `Alis.Core.Aspect.Math.Generator`: math shapes catalog.
- `Alis.Core.Aspect.Time.Generator`: time units/conversions.
- `Ecs.Generator`: ECS component/archetype generation + validation.
- `Data.Generator`: serialization/JSON generation.
- `Fluent.Generator`: fluent builders + `AotReflectionAnalyzer`.
- `Memory.Generator`: asset archive accessors, `ResourceAnchor`, input
  validation (`ALIS0011`–`ALIS0013`).
- Generated output must be deterministic, reflection-free, AOT-safe, XML
  documented and diagnostics must fail early on invalid inputs.
- Generators are attached as Roslyn analyzers via `OutputItemType="Analyzer"` and
  `TargetFramework=netstandard2.0`.
- Generator test projects also reference their generator project directly with
  `Microsoft.CodeAnalysis.CSharp` 4.3.0 so Roslyn driver tests and analyzer
  diagnostics run in-process; `docs/implementation/generator-catalog.md` documents
  the covered use cases.

## 7. Documentation Map

- `readme.md`: package overview, platforms, framework matrix.
- `.github/copilot-instructions.md` / `AGENTS.md`: full rules.
- `docs/testing-conventions.md`: test framework/naming/quality/isolation rules.
- `docs/implementation/build-configurations.md`: configuration/RID matrix and
  build selection.
- `docs/implementation/mobile-platforms.md`: Android/iOS architecture, toolchain
  setup, run/export commands.
- `docs/implementation/aot-compatibility.md`: AOT/trimming work, analyzer
  precision, verification evidence.
- `docs/implementation/generator-catalog.md`: generators/diagnostics.
- `docs/implementation/engine-improvement-plan.md`: phases 1–5 of Engine
  improvements (top chrome, Engine2D hardening, runtime performance, editor/core
  reliability, asset import integration) with verification logs.
- `docs/implementation/alis2d-progress.md`, `alis2d-audit.md`, `alis2d-adr.md`,
  `alis2d-plan-review.md`, `alis2d-tracker.json`: 2D engine status, audit, ADR,
  debt/gaps and item tracker.
- `docs/implementation/unit-test-expansion.md`: 60,000+ test expansion summary.
- `docs/implementation/performance-benchmark.md`: quick benchmark setup/results.
- Feature/design notes in `docs/implementation/*.md`: engine UI, Git window,
  notifications, Hub, editor settings/layouts, asset packages, game samples,
  generator catalog, export window, script/node-graph editors, MCP/agent,
  browser projects, web graphics, mobile, etc.

## 8. Current State and Recent Work

- **Default Alis launch splash (Jan 2027)**: every game using the `Alis` runtime
  presents a pre-game full-screen splash before any scene, audio or gameplay
  component starts (`GraphicManager.OnInit` creates the window, then
  `ContextHandler` drives `PresentSplashFrame` until the configured duration
  elapses before running `internalRuntime.OnInit/OnAwake/OnStart`). The splash
  fills the screen with a configurable background color (default opaque black)
  and centers the embedded white Alis logo silhouette plus an anti-aliased
  `Alis` wordmark tinted with a configurable foreground color (default opaque
  white). The logo and wordmark masks are embedded as C# data in
  `AlisBannerLogo.cs`/`AlisBannerWordmark.cs`; `UiBatch.Image(..., smooth: true)`
  uses OpenGL linear filtering so the marks stay crisp instead of pixel-art.
  `GeneralSetting.ShowAlisBanner` defaults to `true`,
  `AlisBannerDuration` defaults to `3f` seconds, and all three options persist
  through `GeneralSetting` JSON. Configure with
  `.Settings(settings => settings.General(general => general
  .ShowAlisBanner(true).AlisBannerDuration(3f)
  .AlisBannerBackgroundColor(Color.Black)
  .AlisBannerForegroundColor(Color.White)))` or the matching
  `GeneralSetting` properties; the builder implements `IShowAlisBanner`,
  `IAlisBannerDuration`, `IAlisBannerBackgroundColor` and
  `IAlisBannerForegroundColor`. `Alis.Test` covers splash rendering, centering,
  custom durations/colors, opt-out, pre-game ordering, serialization and
  defaults.

Recent commits (Dec 2026) focused on:

1. **Mobile/build stabilization**: per-configuration NuGet asset paths, desktop
   tools/tests excluded from mobile builds, Android generated source/serialization
   fixes, manifest templates, Rider mobile run configuration responsiveness.
2. **Coverage test expansion**: explicit case-matrix tests across Math, Graphic,
   Engine2D, Physic, Data, etc.; report in
   `docs/implementation/unit-test-expansion.md` records 70 test projects,
   60,409 passed, 0 failed, 648 skipped at that time.
3. **AOT/trim cleanup**: Engine analyzers enabled, reflection-free exception
   naming, generated JSON contexts, URI cleanup, native pointer reads, mobile
   generator compatibility.
4. **Engine improvements**: phases 1–5 complete (compact chrome, Engine2D
   hardening/performance, editor reliability/atomic persistence, asset import
   service); Engine test suite was ~2,502 passing at phase 5.
5. **ALIS 2D**: many increments complete (see progress doc); remaining debt is
   editor integration of new models, navmesh/streaming, glyph/atlas rendering,
   advanced UI controls, real multi-RID/TFM certification.

## 9. Known Caveats / Landmines

- **Legacy netstandard tests are opt-in**: run module tests with
  `-p:AlisTestLibraryTargetFramework=netstandard2.0`; do not add `netstandard2.0`
  directly to test project `TargetFrameworks` because netstandard is not a
  runnable test-host target. Some APIs used by tests only exist on modern TFMs
  (for example `Vertices.AsSpan`, `McpHttpServer`, `Marshal.PtrToStringUTF8`)
  and are guarded in tests or use compatibility fallbacks in source libraries.
- **Unresolved merge markers in docs**: `docs/implementation/alis2d-progress.md`
  lines ~192–214 contain `<<<<<<< HEAD` / `=======` / `>>>>>>>` conflict markers
  around the GameObject context menu vs. app icon redesign sections. Do not
  assume the file is merge-clean; resolve overlapping content carefully if asked
  to edit it (keep both feature notes and remove markers).
- **Stale doc references**: older docs mention `Hub.Test` and counts from past
  milestones; Hub was merged into Engine (`Engine.Test`). `docs/testing-conventions.md`
  is the current test guidance (`net8.0;net10.0`, `net10.0` quality gate).
  `docs/implementation/alis2d-progress.md`/audit are dated snapshots; use the
  tracker and code for current truth.
- **`.memory/system` was intentionally removed from tracking** in commit
  `7a98b1f19` (`chore: remove tracked project memory files`). Do not recreate
  that coverage-run scratch format as tracked files unless asked.
- **Stale GlfwPreloadHook test assets**: an earlier local session injected a
  `GlfwPreloadHook.dll` startup hook into the NuGet testhost package/cache and
  test bin folders. Stale `obj/*/project.assets.json` files then referenced the
  missing DLL and produced `MSB3106` warnings across test projects. Fix locally
  by deleting affected test `obj` folders (and leftover `bin/**/GlfwPreloadHook.dll`)
  and running `dotnet restore alis.slnx`; never commit these generated paths.
- **Generated/untracked sample artifacts**: previous sessions noted untracked
  sample artifacts under `1_Presentation/Engine/sample/.../Settings/`; check
  `git status` before staging/committing and never commit bin/obj/assets output.
- **Build cost**: full solution builds are very large (multi-TFM, samples,
  generators); prefer focused project builds/tests with `-f net10.0` while
  developing, then run the required full validation when the task demands it.
- **Warning policy**: source libraries treat warnings as errors; many `NoWarn`
  entries suppress analyzer noise, but new warnings/diagnostics should be fixed
  rather than suppressed unless justified. Engine enables AOT/trim analyzers and
  `ALIS` analyzers, so reflection/serialization changes can fail the build.
- **Generators are analyzers**: after changing generator code, build the
  generator project first and rebuild consuming projects; generator diagnostics
  run during compilation.
- **Mobile/desktop split**: under `Android`/`Ios` configurations tests and
  desktop tools are empty shells by design; do not "fix" this as a missing
  reference bug unless changing the documented Rider behavior.
- **Platform selection**: explicit `-f`/`TargetFramework` wins over platform
  selection. Without an explicit `-f`, platform-selected libraries trim to
  `net8.0;net10.0`; Debug library builds skip legacy TFMs unless
  `AlisFullTargetFrameworks=true`.
- **Asset embedding**: projects with `Assets/` embed `assets.zip` as
  `Alis.Assets.assets.zip`; `Alis.Core.Aspect.Memory` generator expects valid
  output kind/archive inputs and emits diagnostics if missing. Keep incremental
  manifest/zip outputs out of commits.
- **Native/test constraints**: unit tests must not create real native windows or
  initialize OS graphics sessions; clear/restore `GraphicsBackendRegistry`,
  `GraphicsRenderConfiguration`, `AudioConfiguration`, `EngineRuntimeSettings`
  and localization state. Use existing skip attributes for platform/native
  tests. Startup hooks must declare `StartupHook` in the global namespace.
  GLFW native tests must guard every access to `GlfwNative` or `Window.Opacity`
  with `GlfwTestBootstrap.Ready`: headless CI sets it to false, and an unguarded
  access triggers the static constructor and runs `glfwInit` on an xUnit worker
  thread, which hangs macOS runners instead of failing.
- **Mobile environment on this machine** (from `mobile-platforms.md`): macOS
  arm64, .NET SDK 10, Android SDK at `~/Library/Android/sdk`, JDK 17 at
  `~/Library/Android/jdk`, Xcode with iOS simulator runtimes. iOS simulator
  launcher uses `xcrun simctl` fallback when `Simulator.app` is unavailable.
- **No new modules**: ALIS 2D and engine work must stay inside existing
  projects/assemblies unless the owner explicitly approves a new module.

## 10. Suggested Next-Session Checklist

1. Read `AGENTS.md`, `.github/copilot-instructions.md` and this memory file.
2. Check `git status` and `git log --oneline -10`; do not assume uncommitted
   artifacts are yours.
3. Locate the layer/module and relevant `docs/implementation/*.md` note before
   editing; read shared build files if touching project/metadata behavior.
4. Follow TDD with English names/tests and XML docs only.
5. Build focused project with `-c Debug` (and `-f net10.0` for tests) while
   iterating; run full solution build/test validation when required by the task.
6. Update the relevant English documentation for behavior/architecture/workflow
   changes and report validation evidence (build/test results, diagnostics).
