# Sidebar Tool Window Context Menu

Right-clicking a tool window button on the left or right editor sidebar opens a Rider-style
context menu for that window, without changing its normal left-click or drag-and-drop behavior.

## Options

- **Hide** — closes that tool window (disabled when already hidden).
- **Move to** — submenu with **Left**, **Right**, **Top** and **Bottom**. Moving between sides
  preserves the current top/bottom section; moving within a side changes the section. The current
  side and section are shown as selected and disabled.
- **Show Tool Window Names** — toggled check item. When enabled, the sidebars expand and show a
  compact name pill next to every tool window icon (for example `Hierarchy`, `Inspector`,
  `Git Changes`). The dock space and right sidebar reflow around the wider strips. Long names
  are ellipsized, and disabled/hidden windows still show their name so the user can identify and
  reopen them.

The context popup uses the editor theme popup background, rounded popup corners and standard
ImGui menu items.

## Implementation

- `Engine.DrawSidebarToolButton` detects right-click release over the hovered button and opens
  `##sidebarContext<id>` with `ImGui.OpenPopup`/`ImGui.BeginPopup` rather than calling a context
  helper after drag-and-drop handling; this keeps tool window dragging reliable.
- `Engine.HideSidebarToolWindow`, `MoveSidebarToolWindow` and `ToggleSidebarToolWindowNames`
  perform the menu actions through `EditorToolWindowManager`.
- `EditorToolWindowManager.ShowToolWindowNames` stores the runtime display toggle. Sidebar
  geometry uses `Engine.GetSidebarStripWidth` (`40 px` normal, `184 px` with names), and
  `Engine.GetSidebarDisplayName` derives the label from the localized tooltip title.
- Names are drawn with the sidebar window draw list inside the expanded strip, so the context
  popup is not covered by foreground labels.

## Tests

`SidebarContextMenuTests` verifies native right-click rendering opens the context popup, hide and
move actions update tool window visibility/sidebar side/section, name toggling works, display
names are stripped from tooltip suffixes, and sidebars with names enabled render inside a framed
ImGui context. Existing `SidebarDragDropTests` continue to cover drag-and-drop ordering.
