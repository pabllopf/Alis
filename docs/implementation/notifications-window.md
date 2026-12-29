# Notifications tool window

The editor includes a Rider-style **Notifications** tool window backed by a shared
`NotificationCenter` timeline on every `SpaceWork`.

## Layout

`NotificationsWindow` (`1_Presentation/Engine/src/Windows/NotificationsWindow.cs`) renders on
`EditorTheme.Background` with `EditorTheme.PanelAlt` notification cards:

- **Header**: bold `Notifications` title on the left; `more` (`EllipsisV`) and minimize (`Minus`)
  icon buttons on the right. The minimize button hides the tool window. The more menu offers
  `Mark all as read`, `Clear all`, `Open Console` and `Hide notifications`.
- **Timeline header**: muted `Timeline` caption on the left and a blue `Clear all` link on the
  right, disabled when the timeline is empty.
- **Timeline cards**: newest entries first. Each rounded card shows a circular severity icon
  (red exclamation for errors, amber exclamation for warnings, green check for success, blue info
  for information), the message, and a right-aligned `HH:mm` timestamp from the entry's local
  time. Hover shows the full message, source/severity and `yyyy-MM-dd HH:mm` timestamp.
- **Empty state**: muted bell icon, `No notifications` title and a short hint that build, Git and
  script events appear there.
- **Click behavior**: clicking a card marks it as read and opens its target tool window (Console,
  Export, Script Editor, Git Changes or Git History).

## Sidebar integration

`EditorToolWindowId.Notifications` lives first in the right tool window sidebar with a bell icon
(`FontAwesome5.Bell`). When the window is open the button uses the blue `Selection` tile matching
Rider, and a red dot indicator appears while unread notifications exist. The window is docked in
the right-top tool window group and can also be opened through **Window → Notifications** or the
`Notifications` editor action.

## Notification center

`NotificationCenter` (`1_Presentation/Engine/src/Editor/NotificationCenter.cs`) is thread-safe,
keeps up to `MaxItems` entries (200 by default), inserts newest entries first and exposes
`Add`, `Snapshot`, `Count`, `UnreadCount`, `MarkRead`, `MarkAllRead`, `Remove` and `ClearAll`.
Each `EditorNotification` stores severity, message, source, target window, timestamp and read
state.

### Produced notifications

- **Builds/exports** (`ExportWindow`): `Build failed at HH:mm:ss` (error, opens Export) or
  `Build completed at HH:mm:ss` (success, opens Export).
- **Git operations** (`TopMenuAction`, `ChangesWindow`, `HistoryWindow`): failed operations and
  unavailable repository/GitHub URLs create error entries that open the Git History or Console.
- **Scripts** (`ScriptEditorWindow`): load/create/save failures create error entries that open
  the Script Editor.
- **Menu actions** (`TopMenuAction.ExecuteMenuAction`): unexpected exceptions create error
  entries that open the Console.

## Tests

`NotificationsWindowTests` covers timeline ordering/bounds/unread state, native ImGui rendering
of empty and populated timelines, the menu action, sidebar bell icon and build notifications.
Git integration tests also verify failed Git actions produce notification entries.
