# Editor Settings

The editor **Settings** window is a searchable, category-based preferences workspace with a
persistent sidebar, a scrollable content pane and Reset defaults / Cancel / OK footer actions.
Every control is backed by `ScenePreferences`, stored in the platform user-data preferences file
through `ScenePreferencesStore` and applied immediately to the running editor.

## Categories

- **General:** language selection, interface scale slider plus Compact / Default / Large presets,
  external translation reload and **Reset Tool Window Layout**.
- **Appearance:** theme presets (**Dark**, **Midnight**, **Nord**, **Light**, **High contrast** and
  **Custom**), corner radius and compact density. Theme and layout changes are applied live to the
  ImGui style and every editor panel.
- **Colors:** individual `#RRGGBB` pickers for interface chrome (accent, background, panels, canvas,
  primary text, selection, success, warning and error) and C# syntax tokens (keyword, type name,
  method, string, number, comment and preprocessor). Editing any color switches the preset to
  **Custom**; **Reset colors** restores the default palette.
- **2D Scene View:** grid visibility, grid size, snap-to-grid, snap step, selection gizmo visibility,
  scene gravity and Reset View / Frame Scene actions.
- **Code Editor:** line numbers, syntax highlighting and auto-closing pairs for the built-in C#
  script editor.
- **Shortcuts & Input:** mouse wheel zoom, inverted zoom direction, zoom step, pan speed, the
  live shortcut reference (reflecting custom bindings), **Open Shortcuts Window**, shortcut
  defaults reset and the persisted input-overrides JSON; see
  [shortcuts-window.md](shortcuts-window.md).
- **Graphics:** quality preset, VSync, target FPS, render scale, window mode, resolution, texture
  filtering, culling, batching, pixel-perfect mode and post-processing controls.
- **Audio:** master, music, ambience, effects and voices mixers with per-bus mute toggles, spatial
  audio, maximum voice count and **Reset audio**.
- **Extensions:** per-project extension enable cards from the extension catalog.
- **Diagnostics:** trace level, debug validation, strict validation, console/file logging, optional
  log file path, log buffer capacity, live log counters and status actions.

## Persistence and live application

`ScenePreferences` normalizes all new values before use: theme presets are constrained to the
supported set, color strings are validated and canonicalized to uppercase `#RRGGBB`, rounding and
density stay in range, and scene/editor numeric ranges are clamped. Missing fields in older
preference files fall back to their defaults, keeping the schema backward compatible.

`ScenePreferencesCodec` serializes every appearance, color, scene-view, code-editor and diagnostics
option, and `ScenePreferences.Clone`, `ResetAll`, `ResetInput`, `ResetAppearance`,
`ResetDiagnostics` and the store keep them consistent. `EngineRuntimeSettings.Apply` forwards the
preferences to `EditorTheme`, `CodeEditorView`, `EngineDiagnostics`, graphics and audio services.

`EditorTheme.ApplyPreferences` updates the mutable palette, recomputes derived surfaces and
increments `EditorTheme.Revision`. `Engine.UpdateWindowMetrics` watches that revision and the active
UI scale, reapplies the ImGui style and scales its sizes and font scale so theme, rounding, density
and interface-scale changes take effect without restarting the editor. Scene-view and editor
shortcuts read the live `EditorState` values: grid/snap settings, selection gizmo rendering and
hit-testing, zoom step, inverted zoom and pan speed.

## Theme presets

| Preset | Character |
|---|---|
| `Dark` | Default low-contrast workstation palette (`#3574F0` accent) |
| `Midnight` | Deeper navy surfaces with brighter blue accent |
| `Nord` | Cool arctic grey surfaces with a muted cyan accent |
| `Light` | Light chrome with dark text and a blue accent |
| `HighContrast` | Black surfaces, white text and a yellow accent |
| `Custom` | User-edited palette stored field by field in preferences |

Selecting a preset copies its complete palette into the preference color fields so that moving to
**Custom** starts from the currently visible colors. Preset selection also updates derived tokens
such as hover/pressed surfaces, borders, secondary text and syntax defaults.
