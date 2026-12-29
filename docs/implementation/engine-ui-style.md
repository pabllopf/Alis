# Engine UI visual style

The editor uses a compact dark workstation style designed for long sessions: low-contrast
surfaces keep scene and asset content prominent, a single blue interaction accent marks focus
and selection, and status colours are reserved for runtime and source-control state. The visual
system lives in `EditorTheme` and is shared by every editor window, toolbar, status bar and
vector icon. The palette tokens are the defaults for the **Dark** preset; **Midnight**, **Nord**,
**Light**, **High contrast**, **Dracula**, **Monokai**, **Solarized dark**, **Solarized light**,
**Gruvbox**, **One Dark**, **Classic** and **Custom** palettes, per-token color pickers, corner
radius, compact density and every ImGui style variable/color are configured in Settings and
applied live through `EditorTheme.Revision`. Named custom styles are saved to the cross-project
user style library (`EditorStylePreset` / `EditorStyleLibraryStore`) and can be reloaded in any
project.

## Design principles

1. **Compact and quiet chrome** — tool strips, toolbars and status bars use dense spacing and
   square window corners; secondary panels never compete with the scene viewport or assets.
2. **One interaction accent** — blue marks selection, focus, active tabs, sliders and drag/drop
   targets. Everything else is neutral grey.
3. **Semantic colour only** — green, amber and red mean success, warning and error; asset families
   use a small, repeatable icon palette instead of arbitrary per-window colours.
4. **Game-engine first** — surfaces support both code-like panels (hierarchy, inspector, console,
   node graph) and visual content (scene viewport, asset tiles, media previews). Viewports and
   media backdrops use the darkest canvas tone.
5. **Crisp vector iconography** — asset and action icons are drawn from ImDrawList primitives at a
   24-unit grid, so they stay sharp on desktop and WebGL2 without an external atlas. Concave
   silhouettes such as folders and documents use ear-clipped, non-overlapping fill triangles and
   joined polylines so icons are never clipped, holed or covered by stray fill wedges.

## Palette

| Token | Hex | Use |
|---|---|---|
| `Background` | `#1E1F22` | App chrome, sidebars, status bar, inputs |
| `Panel` | `#2B2D30` | Tool windows and standard panels |
| `PanelAlt` | `#313338` | Raised panels, active tabs, table headers |
| `Surface` | `#313338` | Buttons and resting controls |
| `SurfaceHover` | `#393B40` | Hovered rows, buttons and tiles |
| `SurfacePressed` | `#43454A` | Pressed controls |
| `Border` | `#393B40` | Subtle separators and card borders |
| `BorderStrong` | `#4E5157` | Inputs and emphasized borders |
| `TextPrimary` | `#DFE1E5` | Primary labels and values |
| `TextSecondary` | `#B4B8BF` | Secondary labels and inactive icons |
| `TextMuted` | `#868A91` | Metadata and hints |
| `TextDisabled` | `#6F737A` | Disabled controls |
| `Accent` | `#3574F0` | Focus, selection, sliders, drag targets |
| `AccentHover` | `#4A85FF` | Hovered accent and links |
| `Selection` | `#2E436E` | Selected rows, tiles and sidebar buttons |
| `SelectionBorder` | `#5A8DF5` | Selected card outline |
| `Success` | `#57965C` | Playing, connected, info and run status |
| `Warning` | `#E5A13A` | Paused, warnings and pending changes |
| `Error` | `#F75464` | Errors, conflicts and destructive actions |
| `Info` | `#6BA6FF` | Informational highlights and branches |
| `Canvas` | `#191A1C` | Scene viewport, node graph and media backdrops |

Asset icon accents: folders use cool grey `#A7B1C2`; images use cyan `#4CB8C4`; sprites use pink
`#D5759B`; audio uses green `#57965C`; video/archive use orange `#D9824C`; code uses purple
`#9876CF`; fonts use gold `#D6B45C`; shaders and config use blue `#3574F0`.

Theme presets replace the shared palette tokens rather than only tinting a single surface, and
custom color pickers write `#RRGGBB` values to the persisted preferences. Syntax token colors are
part of the same theme and are consumed by the built-in C# script editor. See
[editor-settings.md](editor-settings.md) for the complete Settings categories and persistence
details.

## Desktop startup window

On macOS, Windows and Linux the application starts in normal windowed mode even when
saved preferences contain a fullscreen mode. During startup the stored window mode is
normalized to windowed and the native window is sized to fill the available desktop work
area (keeping the title bar and the menu bar/Dock/taskbar visible). `Toggle Fullscreen` in
the View menu still switches to fullscreen at runtime.

The application icon uses the macOS rounded-square (squircle) silhouette with transparent outer
margins, a subtle drop shadow and the Alis cream/charcoal emblem inside; the same artwork is
exported as PNG, ICNS, ICO and BMP assets for every host platform.

## macOS fullscreen menu bar

On windowed macOS the editor and Hub use the native global AppKit menu bar and hide the
duplicate in-window menus. When the window enters native macOS fullscreen the native menu bar
is hidden by AppKit, so `TopMenuMac` automatically switches to the same in-window top menu used
on Windows/Linux; the DockSpace and sidebar offsets also switch to the standard non-Mac layout.
Exiting fullscreen restores the native macOS menu bar behavior.

When in-window menus are active (macOS fullscreen, Windows, Linux and web), the top chrome is
rendered as **two separate compact rows**: row one is the application menu row (Alis, File, Edit,
View, Assets, GameObject, Component, Tools, Window, Git, Help, Language) and row two is the fixed
play/stop/reset and build/target/run/debug/search/settings toolbar. They are never combined into
one row. Both rows are fixed, viewport-aware full-width windows rendered before the DockSpace
host: the menu row is drawn directly at the viewport work origin and the toolbar directly below
it. Rendering the menu row in its own window keeps it aligned with the toolbar during native
macOS fullscreen transitions and prevents duplicate or offset main menu bars. The compact menu
row is about `20 px` tall (font size plus `3 px` vertical padding) and the toolbar is `28 px`
tall, so together they occupy roughly half of the previous `92 px` chrome. The measured heights
shift the DockSpace host, sidebar strips and bottom status bar offsets through the shared
`EditorChromeLayout`, so panels always begin below both rows and end above the status bar. The
host window's bounds are set with `SetNextWindowPos`/`SetNextWindowSize` before `Begin`, so its
background cannot paint over the toolbar during a fullscreen transition or after a UI-scale
change. Native macOS windowed mode keeps only the toolbar row inside the window because the
application menus live in the system menu bar, but that row still spans the full window width
and the dockspace host and sidebar strips both begin directly below it, removing the corner gaps
above the sidebars and aligning the sidebar tool buttons with the docked window tab rows.

## Hub surface

The Hub shell follows the same panel, sidebar and card palette as the editor. It adds a fixed
navigation sidebar with live section counts, a contextual page header, rounded action tiles, card
lists with status badges, compact pill tabs and dismissible accent notification banners. The
Preferences section is a full workspace with live-applied, persisted settings instead of a modal;
the About modal uses the corrected native ImGui modal binding. See [hub.md](hub.md) for the
complete Hub behavior, shortcuts, preferences, project lifecycle, installation manager and curated
Learn/Community catalog.

## Typography

- **Family:** JetBrains Mono (regular for body text and controls, bold for headings and display
  titles), with Font Awesome 5 solid/light glyphs merged for tool icons.
- **Body:** 14 px regular — panel labels, hierarchy rows, inspector fields, console output.
- **Caption:** 12 px regular — metadata, breadcrumbs, dense toolbar labels.
- **Heading:** 28 px bold — hub section headings and large panel titles.
- **Display:** 40 px bold — welcome/launcher hero titles.
- **Icon glyphs:** 13 px with 18 px advance (20 px advance for the light icon set).
- **Immediate-mode sample UI:** the embedded bitmap font uses a crisp 8 px monospace
  advance and includes bullet, dash, ellipsis, multiplication, heart, star, check and diamond
  glyphs. `UiRenderer` snaps text origins to whole pixels, draws a subtle 1–2 px drop shadow at
  35% alpha, and menu labels use a crisp 2x scale. Game samples should use integer text scales
  and disable shadows on light backgrounds for maximum legibility; the Egg sample follows this
  convention across its menus, cards, HUD and result screens.

## Default dock layout

The default workspace docks the **Hierarchy** (with Project) in the left column and the
**Inspector** in the right column together with Settings, Extensions, Agents and Notifications.
Scene, Game, Preview, Video Player, Node Graph and Script Editor share the centre area; Assets,
Console, Changes, History and Export share the bottom dock. The toolbar **Layout** button opens
a Unity-style menu with **2 by 3**, **4 Split**, **Default**, **Tall** and **Wide** workspace
presets; users can freely move/floating-dock windows afterwards and each project persists its
last layout, sidebar order and hidden windows in `Settings/editor-layout.json`; see
[editor-layouts.md](editor-layouts.md). The left/right sidebar tool groups
match the default layout (Hierarchy on the left, Inspector on the right), and the `play`
automation preset also keeps Hierarchy on the left and Inspector on the right. Optional ImGui
sample demos start closed, are not docked with production windows and open only from
**Window → Demos**; see [demo-windows.md](demo-windows.md). Right-clicking a sidebar tool window
button opens a context menu with **Hide**, **Move to** (Left/Right/Top/Bottom) and **Show Tool
Window Names**; see [sidebar-context-menu.md](sidebar-context-menu.md).

## Metrics and geometry

- Sidebar tool strip width: `40 px`; tool button: `32 × 32 px`.
- Top application menu row height: `20 px`; top playback/build control bar height: `28 px`
  with `28 × 20 px` playback buttons and `18 × 20 px` toolbar icon buttons.
- Dock/tool tab rows derive their height from the standard frame padding so tabs have breathing
  room (`26 px` tall tabs in standard density).
- Bottom tool window/status bar height: `26 px`.
- Window rounding: `0`; child/frame/tab rounding: `4 px` by default (configurable `0–12 px`, popup
  rounding adds `2 px` capped at `12 px`).
- `FramePadding (8, 6)`, `ItemSpacing (8, 5)`, `WindowPadding (8, 6)` in standard density; compact
  density reduces horizontal spacing/padding to `6 px` and vertical spacing/padding to `4 px`.
- Top menu row uses `FramePadding (7, 3)` and the control bar uses `FramePadding (6, 3)` with
  `(0, 4)` window padding so the compact rows fit 14 px labels, combos and icons without
  overlapping adjacent panels.
- Borders: `1 px` for windows, children, popups and frames; no tab border.
- Disabled opacity: `0.5`.
- Interface scale (`UiScale`) is applied live to both ImGui style sizes and font scale; scaling is
  refreshed whenever the window metrics, UI scale or theme revision changes.

## Components

- **Tool strips:** inactive buttons are transparent on `Background` with secondary/muted icons;
  only the focused/active tool window displays a rounded `Accent` blue button with a light
  outline and white icon, while other visible but unfocused windows stay dark. Clicking a
  button opens/focuses its window or closes it when already focused (releasing the docked space);
  the context-menu Hide action removes the button and the window reopens from the top **Window**
  menu.
- **Tool windows:** `Panel` background, `PanelAlt` active title, `Background` inactive title and
  menu bar; tabs use `Background` for the strip and `PanelAlt` for the active tab.
- **Top playback bar:** keeps the menu bar `Background` and shows three centered rounded
  `Surface` buttons — Play, Stop and Reset — with semantic hover states and localized
  tooltips. **Play** starts or resumes play mode. **Stop** draws the same square vector stop
  glyph used by the audio/video transport and freezes the running scene at its current frame,
  keeping that runtime snapshot visible; pressing Play resumes from the frozen frame. **Reset**
  immediately stops play mode, resets the scene to its editor snapshot and returns to edit mode
  ready for the next Play without starting it automatically. Starting Play or resetting the
  scene focuses the Game window. Like Rider, playback buttons are semantically state-coloured:
  Play is solid green with a white icon while playing, Stop is solid red while running and solid
  amber while paused/frozen with a white stop glyph, Reset is solid accent-blue during active
  play, and all three use neutral `Surface` buttons with coloured icons when stopped (Play green,
  Stop red, Reset blue). The bar uses compact 20 px controls inside a 28 px row so it stays
  readable without stealing workspace height. In in-window menu layouts the playback/tool
  bar is a dedicated second row below the application menu row; in native macOS windowed mode
  it is the only in-window top row. On the right at the same height sits the IDE-style work toolbar: a build button, the
  selected build target (`Platform | architecture`, defaulting to the host target), the run
  configuration label (the rocket icon followed by the project name only, for example `My Game`),
  green run and debug buttons, an overflow
  menu, search and Settings. The green run button builds the target selected in the target
  selector to its left (for example `macOS | arm64` / `macos-arm64` on an Apple Silicon Mac) and
  launches the published executable when that target matches the host, reporting progress in the
  background process widget. It deliberately omits the IDE's "New Session" selector. Hamburger,
  history arrows, solution selector and the old editor shortcut buttons are no longer rendered in
  this strip; menus remain in the native macOS menu bar or in-window menu groups on other hosts.
- **Asset browser:** selected tiles use `Selection` with `SelectionBorder`; hovered tiles use
  `SurfaceHover`; resting tiles use `PanelAlt` with a `Border` outline. Folder rows and list rows
  follow the same selected/hover colours. The search field recursively searches every folder
  under `Assets/`, shows matching folders/files with full paths and navigates to the folder and
  selected file when a result is clicked; see
  [asset-browser-search.md](asset-browser-search.md). **Import Package...** and **Export Package...** open
  modal dialogs for portable `.alispkg` asset packages with selection lists, conflict policies,
  SHA-256 verification and metadata sidecar preservation; see
  [asset-packages.md](asset-packages.md).
- **Console:** trace muted, info green, standard output primary, warnings amber, errors red;
  command prompt uses the informational blue.
- **Inspector:** keeps the standard `Panel` window background. The selected object header shows
  a clickable GameObject icon glyph (opens an icon picker grid), active checkbox, name field,
  static toggle, tag/layer selectors and visibility/lock flags. The Tag and Layer dropdowns also
  include inline controls to add new project tags and layers; see
  [gameobject-appearance.md](gameobject-appearance.md). Transform and attached components render as collapsible `PanelAlt` header cards with
  foldout arrows, semantic icons, header checkboxes and three-dot component menus. Property rows
  align a left label column with right-side controls, use colored X/Y/Z axis labels for vector
  fields, and end with a centered **Add Component** button that opens a Unity-style searchable
  category/submenu component picker; see [custom-gameobject-components.md](custom-gameobject-components.md).
- **Scene and node graph:** canvas `#191A1C`, subtle grid based on `TextPrimary` at 7–14% alpha,
  selection and gizmos use `AccentHover`; node cards are tinted with status/semantic accents.
  Scene toolbar buttons keep the current engine style while idle, switch to the accent pressed
  color while held (`Accent` for action buttons, `AccentPressed` for active tool toggles), and
  only keep the `Selection` highlight for toggled-on tools.
  The Hierarchy window renders a Unity-style scene root row (foldout arrow, scene cube glyph and
  scene name) with nested parent/child scene objects indented beneath it under a `Name` header,
  plus expand arrows, drag-and-drop parenting and context-menu Set Parent / Create Empty Child
  actions; see [scene-hierarchy.md](scene-hierarchy.md).
  In the Scene viewport, left-clicking an object selects it and reveals the Inspector when it was
  hidden; right-clicking an object opens the shared Unity-style GameObject context menu
  (clipboard, selection, references, creation submenus, components, view actions, toggle active
  and Properties...) without
  changing the current selection until an option is chosen.
- **Media previews:** canvas `#191A1C`, checkerboard built from `PanelAlt`/`SurfaceHover`, amber
  selection frame and blue zoom/transport actions.
- **Background processes:** active background tasks render in the bottom status bar directly
  left of the red error counter as a muted title, thin rounded progress track with accent blue
  fill (animated when indeterminate, amber
  when paused) and a circular pause/play button. Clicking the widget opens a rounded dark
  `Background` **Processes** popup anchored above the bar with centered title, minimize dash,
  scrollable process rows, progress bars, pause buttons and two muted detail lines. See
  [background-processes.md](background-processes.md).
- **Help menu:** the in-window Help popup has a dark bordered search field with magnifier
  placeholder, the full help destination list, a nested `Licenses` submenu and matching indexed
  documentation results. The `Documentation` modal uses the same dark modal style with result
  cards, an inline markdown viewer, Esc/Close/Back controls and an indexed-document counter. See
  [help-menu.md](help-menu.md).
- **Shortcuts window:** Alis → **Shortcuts...** opens a Unity-style configuration window with a
  key-state legend, keyboard/mouse visualization, category browser, searchable Command / Context
  / Type / Shortcut table, Default/Custom preset selector and Import/Export/Reset actions;
  shortcuts are configurable for 151 editor commands and persisted in preferences. See
  [shortcuts-window.md](shortcuts-window.md).
- **Search Everywhere:** the toolbar magnifier opens a large rounded `Panel` modal with a tab
  strip (All, Classes, Files, Symbols, Actions, Text, Assets, Scene), a blue-bordered focused
  search field, a `Background` results list with two-line rows, kind badges, selection accents
  and semantic type icons, a `Canvas` preview pane with metadata/syntax lines and media cards,
  and a footer with the result path plus a contextual accent action link. Double-click or Enter
  opens scripts, reveals assets, selects and frames scene objects in Scene/Hierarchy/Inspector,
  or plays audio/video in their editor windows. See
  [search-everywhere.md](search-everywhere.md).
- **Notifications:** the Notifications tool window uses a dark `Background` surface with a bold
  header, more/minimize icon buttons, `Timeline` caption with a blue `Clear all` link and rounded
  `PanelAlt` cards containing circular severity icons, messages and `HH:mm` timestamps. The right
  sidebar bell button uses the blue `Selection` tile with a red unread dot. See
  [notifications-window.md](notifications-window.md).
- **Git windows:** the Changes and History windows follow Rider's Git tool window: a dark inner
  navigation rail (`Local Changes`, `Branches`, `Log`, `Console`), flat toolbar icon/text buttons,
  a branch selector pill, Rider-style filter bar and commit table with colored graph lanes, ref
  badges and date groups, a commit details card with changed files, and a Local Changes view with
  grouped staged/unstaged rows, commit composer and tinted unified diff card. See
  [git-window.md](git-window.md).
- **Settings and Preferences:** both the editor Settings window and the Hub Preferences section
  share `Editor/PreferencesUi.cs`. They use a `Background` category sidebar with live search,
  icon rows and blue `Selection` highlights, a `Panel` content pane with a large heading and
  subtle accent divider, two-column property rows (label column plus sliders, drags, combos,
  color pickers, toggle switches or action buttons), Rider-style extension cards with enable
  toggles, and a footer with status text and Reset defaults / Cancel / OK or Save actions.
  The editor Settings window exposes ten categories: General (language and interface scale
  presets), Appearance (built-in and saved theme presets, style library, corner radius, compact
  density plus the complete ImGui Style editor with all 40 ImGui style variables and all 55 ImGui
  colors), Colors (interface and syntax `#RRGGBB` pickers), 2D Scene View (grid, snap, gizmos,
  gravity, view actions), Code Editor (line numbers, syntax highlighting, auto-closing pairs),
  Shortcuts & Input (zoom/pan, shortcut reference, input overrides), Graphics, Audio, Extensions
  and Diagnostics. All options persist through `ScenePreferences` or the global user style library
  and apply live; see [editor-settings.md](editor-settings.md).
