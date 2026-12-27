# ALIS 2D Plan Review — 27/12/2026

Review of `ALIS_2D_PLAN_IMPLEMENTACION_CSHARP.md` against the current repository
(`master` at `56d491448` plus the asset-codec/asset-pipeline increment). The plan is a
backlog of 419 historical IDs plus 24 CMP contracts; this review records what is already
covered, what is still missing, and what was added in this increment.

## Already covered (evidence in tracker/progress)

- **Core/runtime:** math/IDs/time/Aspect integration, scene documents and JSON codecs,
  Play/Pause/Step/Stop, deterministic replay, typed save/snapshots with checksums, backups,
  migrations and memory/file/browser backends.
- **Authoring/editor:** unified Hub+Engine host, Rider-style tool windows/sidebar,
  multi-selection, undo/redo, menus, scene/assets/script/console/export/Git windows.
- **Gameplay modules:** input ActionMap with contexts/rebinding/deadzones, prefabs/variants,
  sparse chunked tilemaps with orientations/stamps/tools, physics filters/queries,
  C# scripting/event bus/scheduler/services, animation timelines and animator state
  machines/blend spaces, skeletons/FK/IK/skinning, grid navigation and polygon navmesh.
- **Visual/runtime:** CPU software renderer and framebuffer, GPU/rendering settings,
  graphics/audio option presets, CPU VFX/particles/trails, UI layout/focus/widgets/text
  wrapping, vector paths/tessellation/strokes, debug draw, diagnostics and frame profiler.
- **Tooling:** headless CLI (`validate`, `export`, `run`, `render`, `info`, and now `assets`),
  multi-platform export profiles, manifest and honest compatibility tracker.

## Added in this increment

- **AST-02/03/04/05/08/09/10 — Asset import pipeline** (`SceneAssetPipeline.cs`):
  - explicit C# importer registry (texture PNG/BMP/JPEG, UTF-8 data, WAV/OGG audio,
    custom importers with settings schema, version and `Inspect`/`Import`/`CanImport`);
  - atomic `.meta` sidecars with persistent asset GUIDs, stable deterministic sub-asset
    GUIDs, labels/collections/provenance and configurable artifact records;
  - canonical settings JSON, SHA-256 source/dependency hashes, deterministic import key
    (`sourceHash + settings + importer id/version + dependency hashes + target`);
  - reimport cache that skips `Import` when inputs are unchanged and invalidates on source,
    settings, importer version, target, dependency or artifact changes;
  - transactional derived-artifact commits with backup/restore, batch isolation of corrupt
    items, cancellation, size/path validation, sidecar-preserving moves/renames;
  - catalog scan with duplicate GUID/content, orphan metadata, unimported source, dependency
    cycles, relink suggestions, provenance/tag/collection filters and inventory JSON;
  - CLI `assets scan|import|reimport`.
- **Standalone asset codecs** (`SceneAssetCodecs.cs`): deterministic versioned JSON
  roundtrip codecs for prefabs/libraries, reusable animation timelines/libraries, animator
  state machines (parameters/states/transitions/conditions + validation) and skeleton
  definitions (hierarchy rebuild, bind pose, slots), using canonical scene object JSON.
- **Tests:** `SceneAssetPipelineTests.cs` and `SceneAssetCodecTests.cs` cover cache keys,
  dependency/version invalidation, transactional failure preservation, corrupt/oversized/
  traversal cases, duplicate diagnostics, cycles, relinking, moves, schema rejection and
  complex object roundtrips.

## Still missing or partial (next increments)

1. **AST-01/06/07 editor/import tooling:** asset browser metadata/reimport/preview UI,
   debounced file watcher, background/cooperative worker queue and memory budget controls.
   The core/tooling pipeline and CLI exist, but the editor does not yet surface metadata or
   trigger reimports automatically.
2. **Materials, lighting and post-processing (MAT-01..12):** no unified 2D material asset/
   library, CPU/GPU lighting pass, normal-map/lit materials, shadows/occluders, masks,
   post-process profiles or shader graph. Current rendering is flat colors/sprites with
   global grading options; this is the largest remaining visual-engine gap.
3. **Text glyph rendering (GEO-05/UI text):** layout/wrapping/fallback exists, but glyph
   rasterization/atlas and runtime text drawing to pixels are not implemented.
4. **Editor integration of new engine models:** prefabs, timelines, state machines,
   skeletons, tilemap chunk/collision tools, UI widgets and asset metadata still need
   Inspector/Assets/menu authoring workflows (PFB-04/08/10, ANI-02/05, TIL-09..12).
5. **Audio depth and higher-level VFX:** advanced DSP/streaming/variations/snapshots
   (AUD-05/06/07/08) and GPU VFX remain partial/capability-blocked; CPU paths exist.
6. **Advanced rigging/animation:** constraints, runtime attachments, LOD and advanced
   retarget/import remain partial (RIG-07/08/10); deferred items stay deferred.
7. **Compatibility certification (CMP-02..23):** local macOS arm64, net8/net10 and
   netstandard2.0 builds are verified; real Windows/Linux/musl/ARM32/32-bit/Intel/browser
   runners and exact TFM consumer harnesses are still required before marking those rows
   `LOADED`/`RAN_*`/`CERTIFIED`. Android/iOS remain `PLANNED` with contracts only.
8. **Package/lockfile tooling and plugin packaging (EXT/package manager):** extension
   registry exists but not a package manifest/lock/install/update flow.
