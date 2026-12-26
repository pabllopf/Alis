# ADRs for ALIS 2D (H0)

## ADR-01 — Language and toolchain
- **Decision:** all proprietary engine, editor, runtime, data and tooling code remains in **C#** on top of the existing projects (`Alis.Core.*`, `Alis.App.Engine` with integrated Hub, extensions).
- **Audited local Toolchain:** .NET SDK 10.0.203 (global.json 10.0.0 latestMajor), with SDK 8.0.420/8.0.421/9.0.313/7.0.410/6.0.428/3.0.103/2.2.207 installed. Application projects target `net8.0`; shared libraries use the `.config/Config.props` matrix (Debug `net8.0;net10.0`, Release historical matrix).
- **Consequence:** no proprietary scripting languages (Lua/GDScript/JS) are added and no external engine is linked. The only non-C# components are platform dependencies already present: `cimgui` (immediate UI), web bridge `alis_web.c`/Emscripten/OpenAL/libEGL, and per-OS window/GPU bindings.

## ADR-02 — Coordinate and render conventions
- **Decision:** the existing editor convention is preserved: 2D world with **X to the right and Y down** (consistent with the screen), rotation in degrees with the `SceneGeometry.RotateVector` matrix, local scale and pivot at the object center; linear RGBA colors in `Vector4F`; sprite UVs: row 0 at top, column 0 at left, no premultiplication.
- **Rationale:** migrating to Y-up would break existing scenes, physics, editor and serialization without immediate benefit. Any future back-end must adapt its projection in the host, not change the model.
- **No architecture change** in transforms/serialization.

## ADR-03 — Scene model, ECS and data
- **Decision:** `SceneDocument`/`SceneObject` remain the canonical authoring document, serialized with `SceneDocumentCodec` (custom AOT-safe JSON). `SceneRuntime` clones the scene for Play and synchronizes `Alis.Core.Ecs` entities; it never modifies the authoring document until Stop.
- **Extensions:** new data is added to existing DTOs/models (no new assemblies/modules without approval). Object IDs are stable integers within the scene; the runtime uses snapshots/clones.
- **Persistence:** writes through a temporary file + safe replacement in `SceneStorage`; `BinaryFormatter` and code deserialization are not used.

## ADR-04 — Graphics and backends
- **Decision:** existing neutral contract in `Alis.Core.Graphic.Backends` (`IGraphicsBackend`, `IGraphicsSession`, `IGraphicsDevice`) with per-module registration for optional modules. OpenGL/WebGL2 is the verified real backend; 2D software/immediate rendering (`SceneRenderer`/`SceneGlRenderer` with `ImDrawList` and FBO) covers the editor and fallback; Vulkan/Direct3D/Metal are detection/registration shims and report an unavailable state with fallback.
- **Consequence:** no fifth backend or gameplay shaders are added; 2D rendering remains C# + device commands.

## ADR-05 — Platform and capabilities
- **Decision:** existing platform interfaces (`INativePlatform`, `NativeAppMenu`, `Localization`, `SceneStorage`) centralize per-host interop. On web, logic remains in C# and the bootstrap/event loop uses the WASM runtime + existing bridge.
- **Security/limits:** path and URL validation in tools/menus, without dynamic assembly loading or external code in the portable runtime.

## ADR-06 — Optional modules and no new modules
- **Decision:** H0 creates no new projects or modules. Gaps are implemented inside existing projects (`Engine` with integrated Hub, `Alis.Core.*` libraries) until the owner approves a new module. Any new module proposal must be asked first and explain goal, dependencies and isolation.

## ADR-07 — Localization and accessibility
- **Decision:** `Loc` system in `Alis.Core.Aspect.Data` with flat JSON catalogs embedded/externally overridable; keys = English source text; cascading fallback; 6 languages (`en`, `es`, `fr`, `de`, `pt`, `it`). Provides the basis for LOC-* in the plan.
