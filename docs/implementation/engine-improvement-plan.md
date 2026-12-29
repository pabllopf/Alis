# Engine-Wide Improvement Plan and Execution Log

Date: 29/12/2026. Baseline: `832695008` (`feat(sidebar): toggle tool windows with active button highlight`).

This document records the analysis of the whole `Alis.App.Engine` surface (editor shell,
Engine2D runtime/renderers, asset pipeline, diagnostics, agent/export/packages and Hub) and the
phased plan executed against it. Each phase ships with code, regression tests and English
documentation. Phases are ordered by visible user impact first, then reliability, then engine
capabilities and performance.

## Scope and constraints

- No new modules or assemblies: improvements stay inside the existing
  `Alis.App.Engine`, `Alis.Core.Graphic`, `Alis.Core.Aspect.*` and existing test projects.
- Preserve the layered dependency direction enforced by `.config/Config.props`.
- Preserve existing behavior unless a bug is being fixed; keep public contracts and persisted
  file formats backward compatible.
- Every phase must build the full solution with zero warnings/errors and keep the Engine test
  suite green.
- Do not stage the untracked sample artifacts under
  `1_Presentation/Engine/sample/alis.app.engine.sample/Settings/`.

## Phase 1 — Compact top chrome and deterministic fullscreen menu row (done, `3a0ccd411`)

Problem observed in the editor and in macOS fullscreen:

- The application menu row (`36 px`) plus the control toolbar (`56 px`) consumed `92 px` of
  vertical space, making the top chrome feel oversized compared with the rest of the compact
  workspace.
- The application menu row relied on `ImGui.BeginMainMenuBar`, which always targets the ImGui
  main viewport; during native macOS fullscreen transitions and multi-viewport setups it could
  drift from or duplicate the toolbar row, and the measured height could disagree with the
  actual window.

Changes:

- `TopMenu.Render` now draws the application menu row in its own fixed, viewport-aware window
  (`##EditorTopMenuBar`) at the viewport work origin, using `EditorChromeLayout` for position
  and width, with `WindowPadding (0, 0)`, `WindowMinSize (1, 1)` and compact
  `FramePadding (7, 3)`. It exposes `LastMenuBarPos`, `LastMenuBarSize` and
  `MenuBarRenderedLastFrame` for geometry verification.
- `DockSpaceMenu.ControlBarHeight` is now `28 px` (was `56 px`), with `4 px` vertical window
  padding, `28 × 20 px` playback buttons, `18 × 20 px` toolbar icons and compact combo widths.
  The menu row is about `20 px`, so total top chrome shrank from about `92 px` to `48 px`.
- The menu row and control bar always derive from the same viewport work area and are rendered
  before the DockSpace host, so the host background starts below both rows and workspace content
  fills the remaining viewport in fullscreen as well as windowed mode.
- Regression tests assert compact heights, exact non-overlapping bounds, one draw list per top
  row and the existing mode-switch behavior. Documentation updated in
  `docs/implementation/engine-ui-style.md`.

## Analysis findings that drove Phases 2–5

Three read-only audits covered Engine2D runtime/render code, the editor windows/state/IO,
and the remaining engine services (Core, Agent, Packages, Export, Browser, Hub, Shortcuts).
The highest-impact issues were grouped into correctness/robustness, performance/allocation,
and editor/core reliability phases below. Recommendations that require new modules, external
runners or large deferred features were explicitly left out to keep the plan finishable inside
the existing assemblies.

## Phase 2 — Engine2D correctness and validation hardening (done)

- **Animation player:** explicit `Play(objectId, clipId)` states now keep advancing even when
  the clip differs from the object's assigned `AnimationClipId`, including objects with no
  assigned clip. Removed objects are pruned from the state dictionary in `Step`, and
  `PlayingCount` ignores stale entries.
- **Asset path containment:** new `AssetPathSafety` in `Alis.Core.Graphic` rejects traversal,
  rooted, drive-prefixed and empty-segment paths and verifies resolved candidates stay under
  the project root. `SoftwareSceneRenderer` and `TextureLibrary` now use it for every project
  texture lookup, so `../outside.bmp` and absolute paths cannot escape the project.
- **Scene UI runtime:** `Add` rejects hierarchy cycles, `Remove` disposes the removed subtree's
  bindings, layout-affecting properties (`Visible`, `ClipChildren`, anchors, pivot, position,
  size, min/max size, layout mode, padding, spacing, grid columns, alignment, right-to-left,
  scroll offset) invalidate layout automatically, and nested modals are tracked on a modal
  stack so closing an inner modal restores the previous modal.
- **Tilemap codec and editor:** JSON strings escape control characters and escaped strings are
  split correctly; decoding bounds layer/chunk/cell counts and detects coordinate overflow;
  `PaintRectangle` uses overflow-safe dimensions and `ApplyPaints` validates the active layer
  and only records successful cell writes.
- **Render graph:** disabled passes no longer participate in hazard ordering or the cycle
  check, so they cannot impose dependencies or break an otherwise valid plan.
- **Defensive validation:** `SceneMaterial2D.Validate` rejects NaN/infinite tint/opacity/
  cutoff and non-finite float properties; timeline validation and `EffectiveDuration` handle
  null tracks/keys/events and non-finite times; `SceneValidator` reports null lists and
  infinite world sizes without throwing; invalid physics joints emit a diagnostic instead of
  being swallowed silently.
- **Tests:** `EngineHardeningTests` added and an existing nested-modal expectation updated.

## Phase 3 — Engine2D runtime performance (done)

- **O(1) scene object lookup:** `SceneDocument.FindObject` now uses a lazy
  identifier→object index validated against the live list reference, count and cached slot
  reference. In-place list mutations and list reassignment are detected and rebuild the index,
  while repeated lookups across hierarchy resolution, ECS sync, culling, gameplay, validation
  and physics avoid linear scans.
- **Allocation-free hierarchy resolution:** `SceneHierarchy.Resolve` no longer allocates a
  `HashSet<int>` per call; the existing depth guard bounds corrupt cyclic links, and ancestor
  checks also use the bounded walk without allocating.
- **Allocation-free render sorting:** `SceneRenderUtility.FillSortedForRendering` reuses a
  thread-local comparer with a cached comparison delegate and captures sorting-layer orders
  once per sort pass instead of scanning layers per comparison and allocating a closure.
- **Single transform resolution per object:** `SceneGeometry` exposes transform overloads for
  world polygons, bounds, corners and line endpoints; the software renderer, GL renderer,
  culling system and physics synchronization resolve each parented object once instead of
  3–5 times per frame.
- **Navigation hardening:** grid cells are bounded and overflow-checked in the constructor and
  tilemap adapter; A* score/closed buffers, heap and reconstruction list are reused per grid;
  the heuristic scales by the lowest cell cost so costs below `1` remain admissible.
- **VFX runtime:** `Update` iterates a count snapshot instead of copying the effect list every
  frame, and `DrawToSoftware` uses a reusable thread-local sorted draw list honoring effect and
  particle depth with stable insertion order.
- **Tilemap bounds queries:** `GetCellsInBounds` rejects chunks whose conservative world bounds
  cannot intersect the query rectangle before iterating their cells.
- **Tests:** `EngineRuntimePerformanceTests` covers index invalidation, allocation budgets after
  warm-up, geometry overload parity, navigation overflow/low-cost paths and VFX depth ordering.

## Phase 4 — Editor and core reliability (done)

- **Atomic persistence:** new `Core/AtomicFile` writes temp siblings, flushes them and moves
  them over the destination, removing temp files on failure. Applied to scenes, project
  layout, project extension settings, agent project settings, tag/layer settings, language
  preference, MCP file writes and asset-package file commits. `ScriptStorage.SaveScript`
  now preserves an existing file's BOM and CRLF line-ending style.
- **Editor state correctness:** locked objects and descendants can no longer be deleted,
  renamed, reordered, aligned or moved to view, and no undo snapshot is created when nothing
  is eligible. `NewScene`/`LoadSampleScene` clear `LastSavedSceneName`, successful `LoadScene`
  updates it, and loading no longer silently falls back to a different previously saved scene.
- **Asset containment:** `AssetDragDrop.NormalizePath` rejects traversal, rooted and
  drive-prefixed paths; asset placement, preview reads, image dimension probing and
  `AssetsWindow.RevealAsset` resolve through `AssetPathSafety` under the project root.
- **Editor UI safety:** Inspector object/scene editing is disabled during Play mode while the
  Frame action remains available; scene gravity edits now create an undo snapshot; UTF-8 text
  buffers truncate on code-point boundaries and `EditorUi.Ellipsize` never splits surrogate
  pairs; `ProjectWindow` caches saved-scene/script scans (invalidated on save/delete/new
  script or every 120 frames instead of rescanning every frame); Settings saves synchronize
  live shortcut overrides and language and apply language on reset/cancel.
- **Shortcuts:** multi-key chords are rejected; `ImportAll` validates every entry, rejects
  empty/unknown/invalid presets and conflicting overrides without mutating existing state,
  while still round-tripping exported defaults; parsed shortcut matching is cached and rebuilt
  only after changes; capture only runs while the Shortcuts window is focused.
- **Background automation and MCP security:** `EditorAutomationController` queues calls from
  background threads once a live ImGui context/UI loop exists, cancels timed-out queued
  commands so they never execute later, and releases waiting callers on dispose. MCP file
  paths reject symlinked ancestors escaping the project, recursive listing skips reparse
  points/depth bombs, and writes are atomic. `AgentRuntime.OnProjectChanged` dispatches UI
  refreshes through automation and forces extension-state cache refresh.
- **Lifecycle and packages:** startup project config loading falls back cleanly on corrupt
  files and writes atomically; tag/layer caches update only after a successful save; engine
  frame loop cleanup runs in `finally`, each cleanup step is isolated, and Aspect/Hub
  resources are disposed. Asset package export and inspection enforce cumulative package
  size limits and package file commits are atomic.
- **Tests:** `EngineReliabilityTests` added (8 tests); full suite remains green.

## Phase 5 — Editor asset import integration (done)

- **Service:** new `Editor/EditorAssetImportService.cs` wraps `AssetImportPipeline` for
  desktop projects. It deterministically walks `Assets/` (skipping dot-directories, symlinked
  directories, `.meta`, `.tmp`, generated outputs and hidden files), supports the built-in
  texture/data/audio source extensions, preserves each asset's existing `SettingsJson` and
  target from its `.meta` sidecar, imports with the pipeline's cache/transaction semantics
  and aggregates imported/up-to-date/failed/unsupported counts.
- **Assets window:** automatically imports a desktop project's assets once per project root
  when the window first renders; exposes `ReimportAssets()` for explicit reimports, clears
  preview/search/texture caches when assets change, reports the summary in the status bar,
  and displays the selected asset's persistent GUID prefix and importer in the footer. A
  toolbar **Reimport** button is added beside refresh, and the existing **Reimport** /
  **Reimport All** menu actions now drive the real pipeline.
- **Correct ignore patterns:** the Assets browser now matches `*.meta` / `*.tmp` globs
  correctly, so generated sidecars no longer appear as draggable assets or shift grid tile
  hit-testing after auto-import.
- **Tests:** `EditorAssetImportTests` covers first import, cache hits, source-change
  reimports, settings preservation, generated/unsupported skips, automatic window import,
  per-frame stability and explicit reimport; `AssetPlacementTests` remains green with
  sidecars present.

## Verification log

- Phase 1: `dotnet build alis.slnx -c Debug` — 0 warnings, 0 errors;
  `Alis.App.Engine.Test` — 2484 passed, 0 failed.
- Phase 2: `dotnet build alis.slnx -c Debug` — 0 warnings, 0 errors;
  `Alis.App.Engine.Test` — 2489 passed, 0 failed.
- Phase 3: `dotnet build alis.slnx -c Debug` — 0 warnings, 0 errors;
  `Alis.App.Engine.Test` — 2493 passed, 0 failed.
- Phase 4: `dotnet build alis.slnx -c Debug` — 0 warnings, 0 errors;
  `Alis.App.Engine.Test` — 2500 passed, 0 failed.
- Phase 5: `dotnet build alis.slnx -c Debug` — 0 warnings, 0 errors;
  `Alis.App.Engine.Test` — 2502 passed, 0 failed.
