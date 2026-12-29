# Workspace Layouts and Per-Project Layout Persistence

The editor toolbar includes a **Layout** button (grid icon) that opens a Unity-style layout menu
with these options, in order:

1. **2 by 3** — six panes arranged as a two-row by three-column grid (Hierarchy/Project,
   Scene/Game/Preview/Player, Inspector/Settings/Extensions/Agents/Notifications on top;
   Assets/Console, Node Graph/Script Editor, Audio/Metrics/Git tools on the bottom).
2. **4 Split** — four equal quadrants (Hierarchy/Project/Assets, Scene/Game/tools,
   Console/Git outputs, Inspector/Settings/Agents/Audio/Metrics).
3. **Default** — the standard workspace (Hierarchy + Project left, Inspector + tools right,
   Scene/Game/Preview/Player/Node Graph/Script Editor centre, Assets/Console/Git bottom).
4. **Tall** — narrow 30% left column with Hierarchy/Project/Assets above output tools and a
   tall 70% right area with Scene/Game on top and Inspector/tools below.
5. **Wide** — wide 68% top row emphasizing the centre Scene area with Hierarchy left and
   Inspector right, plus a bottom row for Assets/Console and output/mixers.

Selecting an option rebuilds the dock layout immediately and marks all tool windows visible so
the chosen panes are populated. After choosing a layout the user can freely drag, dock, tab or
float any window; those manual changes are not reverted. The active preset remains highlighted
until another preset is selected. Moving a tool window to another dock quadrant also moves its
sidebar button to the matching sidebar/section so the sidebars reflect the tools available in
each region.

## Per-project persistence

Every project stores its last layout in `Settings/editor-layout.json` (root project folder;
browser hosts use the Engine2D storage bridge):

- `activeLayout` — last selected named preset (`Default`, `TwoByThree`, `FourSplit`, `Tall`,
  `Wide`).
- `imguiSettings` — full ImGui ini snapshot containing the dock tree, tab groups, window
  dock/floating positions and window sizes.
- `toolWindows` — sidebar ordering and top/bottom sections, hidden-tool-window list,
  `sidebarHidden` removed-button list and `ShowToolWindowNames`.

Changes are captured automatically every 30 frames (~0.5 s at 60 FPS) when the serialized
layout differs from the last saved snapshot, and again before switching projects or exiting the
engine. Opening another project saves the previous project's layout first, loads the new
project's `Settings/editor-layout.json` before the next ImGui frame (`LoadIniSettingsFromMemory`),
and applies its sidebar state. If a project has no saved layout, startup defaults are rebuilt.
`Reset Layout` still rebuilds the default layout and sidebar order; layout presets preserve the
current sidebar ordering.

## Implementation and tests

- `Editor/EditorWorkspaceLayout.cs`: preset enum, menu ordering, labels and tolerant parsing.
- `Editor/ProjectLayoutSettings.cs`: layout/sidebar state models, deterministic JSON codec and
  `ProjectLayoutStore` (`Settings/editor-layout.json`).
- `Editor/EditorToolWindowManager.cs`: `RequestLayout` / `ConsumeLayoutRequest`, active layout
  tracking, `CaptureLayoutState` / `ApplyLayoutState` and `ResetToStartupDefaults`.
- `Engine.cs`: `RenderEditorDockHost` viewport-aware top-row/dockspace ordering,
  `BuildWorkspaceLayout` dock-builder definitions for all five presets,
  `EnsureProjectLayoutLoaded`, periodic `UpdateLayoutPersistence` and exit save.
- `Editor/EditorChromeLayout.cs`: shared work-area rectangles for the full-width top chrome,
  DockSpace host, both sidebar strips and bottom status bar across native macOS windowed mode
  and in-window fullscreen. Sidebar strips and the DockSpace host share the same top edge below
  the toolbar so their buttons align with the docked windows' tab rows.
- `Menus/DockSpaceMenu.cs`: toolbar Layout button, two-row top chrome and popup menu.

`WorkspaceLayoutTests` covers menu ordering/parsing, codec/store round-trips and project
isolation, sidebar/visibility capture and restore, distinct dock trees for all five presets,
and reopening a project restores the saved docked window layout from disk. The ImGui
`SaveIniSettingsToMemory` interop was fixed to marshal the native UTF-8 pointer/size correctly.
`EditorFullscreenLayoutTests` verifies the shared chrome geometry with offset viewports and
renders real frames in native macOS windowed and in-window fullscreen modes to ensure the
DockSpace host background never covers the control toolbar and switching modes rebuilds the
chrome layout.
