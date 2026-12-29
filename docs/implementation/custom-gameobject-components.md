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

The Inspector renders the selected object with a Unity-style header and a stack of collapsible
component cards (Transform, built-ins and custom components). Each built-in card exposes its
remove action through the three-dot component menu; the centered **Add Component** button opens
a Unity-style searchable picker popup. The popup auto-focuses a search field with a magnifier
icon; with an empty query it shows category rows with submenus (`Rendering`, `Physics`,
`Animation`, `Audio`, `Scripts`) containing only unattached components, and typing filters a
flat list across component names and categories (multi-token, case-insensitive; Enter adds an
exact or single match). The popup also keeps a **Custom Component** name field with **Add
Custom Component** (Enter also submits).

- Each custom component renders as a collapsible card with an Enabled checkbox in its header,
  a **Name** row, editable property name/value rows with per-property remove buttons, and
  **Add Property**.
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
- `InspectorWindowTest` renders the Inspector with a selected object and custom components,
  covers category/search filtering and attached-component exclusion, and renders the picker
  popup in category, search-result and empty-result states.
