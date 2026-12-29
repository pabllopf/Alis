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

## Dragging behavior

- Dropping a button before/after a target button moves it into the target button's sidebar and
  top/bottom section at that position.
- The existing sidebar drop zone and `DrawSidebarDropZone` helper still append dropped buttons to
  the bottom section.
- Clicking still opens/focuses a tool window; Shift+click or the button context-menu **Hide**
  hides the window and removes its sidebar button immediately. Hidden windows are reopened from
  the top **Window** menu, which lists every tool window including Changes, History and Export.
- **Reset tool window layout** restores default sides, ordering and top/bottom section membership.
- `EditorToolWindowManager` exposes `GetSidebarSection`, `GetSidebarItems(side, section)` and
  `MoveToolWindowToSection(..., prepend)` alongside the existing flat move/reorder APIs.

## Tests

- `EditorUiWorkflowTests` covers default top/bottom membership, moving between sections and
  restoring defaults on reset.
- `SidebarDragDropTests` performs real ImGui drags between sidebars, within a sidebar, into the
  bottom section and onto the drop zone, rejecting invalid payloads.
