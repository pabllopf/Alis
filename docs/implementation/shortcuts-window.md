# Editor Shortcuts Window and Configurable Key Bindings

The editor includes a standalone **Shortcuts** configuration window, opened from **Alis →
Shortcuts...**, from **Settings → Shortcuts & Input → Open Shortcuts Window**, or with its
default shortcut (`Cmd+Alt+K` on macOS / `Ctrl+Alt+K` elsewhere).

## Window layout

The window follows the Unity Shortcuts panel structure:

- Header legend: **Unassigned Key**, **Assigned Key**, **Global Key** and **Mixed Key** colour
  keys shown in the keyboard visualization.
- Preset toolbar: **Default** / **Custom** preset selector, **Import**, **Export** and **Reset
  defaults** buttons with an inline status message.
- Keyboard visualization: key rows (Esc, F1–F12, number row, QWERTY rows, modifiers, arrows)
  recoloured from the active bindings, plus a mouse silhouette with M0/M1/M2/M3/M4 caps.
- Left category browser: **All Editor Commands**, **Binding Conflicts** and every command
  category (`Main Menu`, `File`, `Edit`, `Scene View`, `GameObject`, `Component`, `Playback`,
  `Assets`, `Window`, `Layout`, `Git`, `Help`).
- Right command table: searchable by command, category, context or shortcut with columns
  **Command**, **Context**, **Type** and **Shortcut**. Click a shortcut cell (or double-click /
  right-click a row) to capture a new chord or clear/reset it.

## Key binding model

`Shortcut/ShortcutManager.cs` defines:

- `ShortcutDefinition` (`Id`, `ActionId`, `LabelKey`, `Category`, `Context`, `Type` =
  Action/Clutch/Global, platform default shortcut).
- `ShortcutBinding` parsing/formatting/matching for `Cmd`/`Ctrl`/`Alt`/`Shift` + letters,
  digits, F1–F12, arrows, Delete/Backspace, Enter, Esc, Space, Tab, Home/End, PageUp/PageDown,
  Insert and punctuation keys.
- A catalog of 151 editor commands covering every editor menu action plus scene tools
  (Select/Move/Rotate/Scale), nudge directions, layout presets, panels, Git and Help commands
  with conflict-free defaults.
- Conflict detection (`FindConflict`, `HasConflicts`), per-entry overrides, `ResetDefaults`,
  `ResetShortcut`, JSON import/export presets and preference persistence through
  `ScenePreferences.ShortcutOverridesJson`.
- `ProcessInput(SpaceWork)` dispatches the first matching configured shortcut to
  `TopMenuAction.ExecuteMenuAction` once per editor frame when no text input/item is active and
  not while capturing a new chord. Menus and context menus read effective shortcuts dynamically
  from the manager.

The Shortcuts window itself sets `ShortcutManager.IsCapturing` while capturing a chord, rejects
conflicting assignments with inline feedback, updates preferences immediately, and supports
copy/export/import of the complete binding JSON through modal dialogs. `Shortcuts` legacy
properties now delegate to `ShortcutManager`, keeping existing menu call sites compatible.

## Tests

`EditorShortcutsTests` covers catalog coverage against registered menu actions, parsing and
formatting chords, overrides/conflict rejection, preference JSON round-trip, export/import
validation, conflict detection, dynamic menu labels, actual ImGui key dispatch and native
rendering of the Shortcuts window opened from the Alis menu.
