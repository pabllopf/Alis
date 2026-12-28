# 2D Render Pipeline Foundation

This increment starts the 2D engine completion roadmap with the foundation layer and the first
runtime/editor authoring pieces from the Unity URP 2D, Unreal render-graph, and Godot
`CanvasItem`/TileMapLayer references.

## Render graph

`SceneRenderGraph2D` (`1_Presentation/Engine/src/Engine2D/SceneRenderGraph2D.cs`) provides:

- Explicit render resources (`ColorTarget`, `Texture`, `Buffer`) with dimensions, format and
  transient flags.
- Pass descriptors (`Background`, `Scene`, `Lighting`, `PostProcess`, `Ui`, `Present`,
  `Clear`, `Tilemap`, `Custom`) declaring read/write resources, order hints, enabled state and
  descriptions.
- Validation for positive dimensions, duplicate resource/pass names, duplicate reads/writes and
  unknown resource references.
- Deterministic execution plans built from read/write hazards with `Order` and declaration order
  as tie-breakers; disabled passes are omitted.
- `CreateDefaultPipeline(width, height, postProcessing, lighting, ui)` for the canonical 2D
  pipeline.

`SoftwareSceneRenderer` builds and reuses a thread-local render graph/execution plan and exposes
`LastRenderGraph` and `LastExecutionPlan` for frame debugging and tests. Existing software output
behavior is unchanged.

## Named sorting layers

- `SceneSortingLayer` and `SceneSortingLayerUtility` define named layers with stable ids and an
  `Order` value, normalized deterministically (default layer id `0`, unique ids, default first).
- `SceneDocument.SortingLayers` stores layers; `AddSortingLayer`, `RemoveSortingLayer`,
  `FindSortingLayer` and `GetSortingLayerOrder` provide authoring helpers. Removing a layer moves
  its objects to `Default`.
- `SceneObject.SortingLayerId` is used by `SceneRenderUtility.FillSortedForRendering` before the
  legacy `Layer`, `Order` and `Id` keys, so existing scenes without custom layers keep their exact
  order.
- Sorting layers participate in scene cloning, scene JSON codec, prefab field overrides and
  editor Inspector combos.

## 2D material foundation

- `SceneMaterial2D` models serializable materials with id, name, shader id (`unlit`,
  `sprite-lit`, `outline`, `dissolve` or custom), blend mode (`Opaque`, `Alpha`, `Additive`,
  `Multiply`), tint, opacity, alpha cutoff, texture override and named scalar properties.
- `SceneMaterialLibrary` provides lookup, add/update/remove, validation (duplicate ids/names,
  ranges) and built-in materials (`Unlit Default`, `Sprite Lit`, `Additive`, `Multiply`).
- `SceneMaterialLibraryCodec` provides deterministic AOT-safe JSON serialization/deserialization.
- `SceneDocument.MaterialLibrary` and `SceneObject.MaterialId` persist materials with scenes;
  prefab field overrides and the Inspector expose material selection.
- Software and GL renderers resolve the selected material for tint, opacity, alpha cutoff and
  texture override. Blend modes are stored and validated now; GPU blend/shader programs remain a
  follow-up increment.

## Tests

`SceneRenderPipeline2DTests` covers render graph default planning and validation, hazard
ordering, sorting layer ordering/codec/cloning, material library validation/codec and software
renderer material tint/opacity/cutoff integration. The full engine test suite remains green.

## Still pending from the roadmap

- Atlas packing, masks/stencil clipping, camera stacks and tilemap render passes.
- GPU shader compilation/material variants and blend mode execution.
- `Light2D`/`ShadowCaster2D` lighting pass and post-process volumes/effects.
- Font glyph atlas/MSDF text rendering and GPU VFX.
- Editor frame debugger/Scene preview controls and asset watcher/background import queue.
