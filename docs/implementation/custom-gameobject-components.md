# Custom GameObject Components

Every scene `GameObject` (`SceneObject`) already supports optional built-in capabilities
(`SceneComponentKind`: Renderer, Physics 2D, Animator, Audio Source, Gameplay Behaviors and
Node Script). Those built-ins are attached on demand instead of being enabled on every object.

To avoid limiting components to the fixed built-in catalog, scene objects also support
user-defined custom components:

- `SceneCustomComponent` stores a stable `LocalId`, a user-defined `Name` (type name), an
  `Enabled` flag and an ordered list of editable string properties (`SceneCustomComponentProperty`).
- `SceneObject.CustomComponents` holds attached custom component instances with helpers to add,
  find, test and remove them by case-insensitive name or instance.
- `EditorState.AddCustomComponent`, `RemoveCustomComponent`, `RenameCustomComponent`,
  `AddCustomComponentProperty`, `SetCustomComponentProperty` and `RemoveCustomComponentProperty`
  validate names, keep component names unique per object, block edits while playing and record
  undo snapshots. Custom component names are trimmed and limited to 64 characters; property names
  to 64 characters.

## Inspector UI

The Inspector **Components** section lists built-in capabilities with per-component Remove
buttons and the existing **Add Component** picker for unattached built-ins. Below it, **Custom
Components** provides:

- A name field and **Add Custom Component** button (Enter also submits) for creating arbitrary
  components on the selected object.
- Per component: Enabled checkbox, editable name, Remove button, editable property name/value
  rows with per-property remove buttons, and **Add Property**.
- Name edits are validated against duplicates and empty names; duplicate or reserved names snap
  back to the previous valid name. Errors and results appear in the editor status line.

## Persistence and runtime

- `SceneDocument` JSON serialization writes `CustomComponents` with nested `Properties`, and
  deserialization sanitizes empty/duplicate names and local ids while remaining backwards
  compatible with scenes that have no custom components.
- `SceneObject.Clone` deep-copies custom components, so Play mode snapshots, undo/redo, clipboard
  duplication and prefabs preserve custom component state independently.
- Custom components are data-driven metadata; they do not require code generation and can be
  created with any name and properties that a project/game sample can inspect at runtime.

## Tests

- `GameObjectComponentTests` covers add/remove/rename/property operations, undo, play-mode
  blocking, JSON round-trip with escaped values, legacy compatibility, deep clone and corrupt
  name sanitization.
- `InspectorWindowTest` renders the Inspector with a selected object and custom components.
