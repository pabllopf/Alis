# GameObject context menu

Right-clicking a GameObject in the Scene viewport or in the Hierarchy opens a shared Unity-style
context menu implemented in `1_Presentation/Engine/src/Windows/GameObjectContextMenu.cs`.
Left-clicking a GameObject in either window selects it and shows its components in the
Inspector (revealing the Inspector when hidden).

## Menu sections

- **Clipboard/editing:** `Cut`, `Copy`, `Paste` (disabled when the clipboard is empty),
  `Paste Special` submenu (`Paste at View Center`, `Paste at Object Position`), `Rename`
  (opens the rename modal), `Duplicate` and `Delete`. Object-specific actions select the
  right-clicked target first.
- **Selection:** `Select All`, `Deselect All`, `Invert Selection`, `Select Same Layer` and
  `Select Same Tag`.
- **References:** `Find References In Scene` selects objects linked to the target through camera
  follow, physics joints, behavior/action targets or shared texture, material, animation clip or
  audio clip references and reports the count in the status bar.
- **Creation:** `Create Empty`, `Create Empty Child`, and submenus for `2D Object` (Rectangle,
  Circle, Triangle, Capsule, Line, Polygon, Text, UI Text), `Audio` (Audio Source, Add Audio
  Clip) and `UI` (UI Text). New objects use the unique-name and undo rules of `EditorState`.
- **Components:** `Rendering` (Add Renderer, Add Animation Clip, Add Node Script), `Gameplay`
  (Player Controller, Patrol, Rotator, Follow Target, Oscillator, Trigger Actions) and
  `Physics 2D` (Add/Remove Physics 2D). Items are disabled while Play mode is active or when
  the component is already in the requested state.
- **Transform/view:** `Move To View`, `Align With View`, `Align View to Selected`,
  `Toggle Active State` (undoable) and `Properties...` (selects the object and focuses the
  Inspector).

Shortcuts are shown for Cut/Copy/Paste/Duplicate/Delete and common commands, matching
`Shortcuts` on macOS (`Cmd+...`) and other platforms (`Ctrl+...`). The existing
`SceneWindow.DuplicateContextObject`, `DeleteContextObject` and `FrameContextObject` helpers are
kept for automation/tests and target the clicked object id.

The menu intentionally omits 3D/lighting/volume/UI Toolkit/prefab-parent options that have no
2D-engine equivalent, while keeping the same visual grouping, separators and submenu style as
desktop engine editors.
