# Rider-Style Sidebar Tool Window Sections

The editor sidebars behave like Rider tool window bars: every tool window button can be dragged
between the left and right sidebars, reordered inside a sidebar, and moved between the top and
bottom sections of a sidebar.

## Layout

- Each sidebar has two sections: **Top** (pinned to the top of the sidebar) and **Bottom**
  (pinned to the bottom, above the right sidebar's layout reset button).
- Default left Top section: Hierarchy, Project, Inspector, Node Graph, Script Editor, Assets,
  Preview and Video Player.
- Default left Bottom section: Console, Changes, History and Export.
- Default right Top section: Settings, Extensions, Agents and Audio Player.
- Default right Bottom section: Game, Metrics and Scene.
- A flexible gap separates the two sections. Dragging a button into the upper half of the gap
  appends it to the Top section; dragging into the lower half prepends it to the Bottom section.
  The appropriate drop line is highlighted while dragging.

## Automatic placement from docked windows

Sidebar buttons also follow where tool windows are actually docked. Every tool window reports its
rect and docked state while it renders (`EditorUi.ObserveToolWindowBounds`), and
`EditorToolWindowManager.ObserveWindowBounds` classifies the center of that rect against the
DockSpace work area:

- left half / top half -> **Left Top**
- left half / bottom half -> **Left Bottom**
- right half / top half -> **Right Top**
- right half / bottom half -> **Right Bottom**

Top-docked windows therefore keep their sidebar buttons pinned at the top of the matching sidebar
beside them (for example Hierarchy/Project in Left Top), while bottom-docked windows place their
buttons in the Bottom section. When a window is dragged/docked into another quadrant (for example
Audio Player or Preview moved to the bottom-right area), its sidebar button moves automatically
to the matching sidebar and section so the available tools are obvious. A manual sidebar
drag/reorder is preserved while the window stays in the same dock quadrant; moving the window to
another quadrant updates it again. Floating windows and hidden/unavailable windows do not rewrite
sidebar placement.

## Dragging behavior

- Dropping a button before/after a target button moves it into the target button's sidebar and
  top/bottom section at that position.
- The existing sidebar drop zone and `DrawSidebarDropZone` helper still append dropped buttons to
  the bottom section.
- Only the tool window that currently owns focus is highlighted with the blue accent active
  style. Other visible but unfocused tool windows keep the normal dark button style. Clicking a
  closed or visible-but-unfocused tool window button opens/focuses the window and marks its button
  blue; clicking the focused window's button again closes the window, releases its docked space
  and returns the button to the normal dark style while keeping it available. Clicking inside a
  docked tool window tab moves the blue highlight to that window via the observed ImGui focus.
- Shift+click or the button context-menu **Hide** hides the window and removes its sidebar button
  immediately. Removed windows are reopened from the top **Window** menu, which lists every tool
  window including Changes, History and Export and restores the sidebar button when opened.
- **Reset tool window layout** restores default sides, ordering and top/bottom section membership.
- `EditorToolWindowManager` exposes `GetSidebarSection`, `GetSidebarItems(side, section)` and
  `MoveToolWindowToSection(..., prepend)` alongside the existing flat move/reorder APIs.

## Tests

- `EditorUiWorkflowTests` covers default top/bottom membership, moving between sections and
  restoring defaults on reset.
- `SidebarDragDropTests` performs real ImGui drags between sidebars, within a sidebar, into the
  bottom section and onto the drop zone, rejecting invalid payloads.
- `SidebarPlacementSyncTests` verifies quadrant mapping, preservation of manual placement while a
  window stays in its quadrant, and real docked Preview/Audio Player windows updating their
  sidebar buttons from the 4 Split layout regions.
