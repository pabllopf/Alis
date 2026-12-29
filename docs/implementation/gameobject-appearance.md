# GameObject Icon, Tags and Layers

The Inspector object header lets you customize the selected **GameObject** identity beyond its
name and active/static flags.

## GameObject icon picker

- Click the icon button at the left of the Inspector object header (next to the active checkbox)
  to open a grid of selectable GameObject icons.
- Available icons: **Auto** (shape-based Hierarchy icon and cube Inspector glyph), Cube, Circle,
  Triangle, Capsule, Sprite, Image, Audio, Video, Text, Script, Config, Scene, Camera, Player,
  Enemy, Item, Light, Heart, Star and Flag.
- Selecting an icon records an undoable change (`EditorState.BeforeChange`) and updates both the
  Inspector header and the Hierarchy row icon. `Auto` restores the previous shape-derived
  Hierarchy glyph.
- Icons are stored as `SceneObject.Icon` (`SceneObjectIcon`) and serialized in scene JSON as
  `"Icon":"<Name>"`. Cloning, prefab field overrides (`PrefabFieldAccess` field `Icon`) and scene
  save/load preserve the selection. Legacy scenes without an `Icon` field default to `Auto`.

## Custom project tags

- The **Tag** dropdown lists the built-in Unity-style tags (`Untagged`, `Respawn`, `Finish`,
  `EditorOnly`, `MainCamera`, `Player`, `GameController`) followed by project custom tags.
- At the bottom of the dropdown, enter a name in **New tag name** and press Enter or **Add** to
  create and assign it immediately to the selected object (maximum 32 characters).
- Tags are matched case-insensitively: entering an existing tag selects it instead of creating a
  duplicate. Empty and overlong names show validation feedback.

## Custom project layers

- The **Layer** dropdown lists all 32 logical layer slots (`0-31`) with built-in names
  (`Default`, `TransparentFX`, `Ignore Raycast`, `Water`, `UI`) and project custom layers.
- At the bottom of the dropdown, enter a name in **New layer name** and press Enter or **Add** to
  create and assign it from the first available custom slot (`Layer 6`, then `7`, ... with slot
  `3` available as a final gap slot). Duplicate names select the existing layer.
- All 32 slots can be defined; adding beyond the limit reports
  `All 32 layers are already defined.` Names are limited to 32 characters.

## Persistence and implementation

Project tags and layers are persisted by `ProjectTagLayerStore` in
`project.tags-layers.json` at the project root (or the Engine2D browser storage bridge on web).
`ProjectTagLayerSettings` owns built-ins, validation, normalization and the AOT-safe
`ProjectTagLayerCodec`; `SpaceWork.TagLayerSettings` lazily loads/caches the active project's
settings and exposes `TryAddTag` / `TryAddLayer` which save immediately. Built-in layer names are
always available even without a project file, and malformed/unknown entries are normalized on
load.

UI code lives in `Windows/InspectorWindow.cs` (`RenderObjectHeader`, `RenderTagAndLayerRow`,
`RenderObjectIconPicker`, `RenderAddTagControls`, `RenderAddLayerControls`) and the shared icon
metadata/drawing in `Editor/GameObjectIcons.cs`. `SolutionWindow` reads the custom icon for
Hierarchy rows.

`GameObjectAppearanceTests` covers tag/layer creation and validation, the 32-layer limit,
codec/store round-trips and project isolation, scene/prefab/clone icon persistence, and native
Inspector/Hierarchy rendering with custom values.
