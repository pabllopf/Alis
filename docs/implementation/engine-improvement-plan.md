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

## Phase 4 — Editor and core reliability (pending)

## Phase 5 — Editor asset import integration (pending)

## Verification log

- Phase 1: `dotnet build alis.slnx -c Debug` — 0 warnings, 0 errors;
  `Alis.App.Engine.Test` — 2484 passed, 0 failed.
- Phase 2: `dotnet build alis.slnx -c Debug` — 0 warnings, 0 errors;
  `Alis.App.Engine.Test` — 2489 passed, 0 failed.
- Phase 3: `dotnet build alis.slnx -c Debug` — 0 warnings, 0 errors;
  `Alis.App.Engine.Test` — 2493 passed, 0 failed.
