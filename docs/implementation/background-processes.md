# Background processes UI

Long-running editor tasks are registered in `BackgroundProcessCenter`
(`1_Presentation/Engine/src/Editor/BackgroundProcessCenter.cs`, exposed as
`SpaceWork.BackgroundProcesses`). Active processes appear in a compact status-bar widget; the
full Processes panel is opened only by clicking that widget.

## Status bar widget

`BottomMenu.DrawOverlayProcessWidget` draws the compact entry on the bottom status bar,
right-aligned immediately beside the red error and amber warning counters so build/background
failures and progress are visible without scanning the middle of the bar:

- Process title (single line, ellipsized) followed by a thin rounded progress track (`4 px`)
  with a blue accent fill. Indeterminate running processes show an animated short blue segment;
  paused processes show an amber fill/icon.
- Circular pause/play button at the right of the widget when the process can be paused.
- Clicking the title/progress area opens the Processes popup; clicking the circular button
  pauses or resumes without opening the popup.
- When no active process exists the widget is hidden. While the popup is open the status bar
  slot shows `Hide processes (N)` and clicking it closes the popup.

## Processes popup

`BottomMenu.RenderProcessPopup` renders a rounded dark `Background` panel anchored above the
status bar (`940 px` max width, `60%` viewport max height) with:

- Centered `Processes` title in the title font and a minimize `—` button on the top right.
- A scrollable vertical list of every active process. Each row shows the title in the title
  font, a thin progress track (same indeterminate/paused/success/error styling as the widget),
  a circular `||` / `▶` pause-resume button with tooltip, and up to two muted detail lines
  (`Status` and `Detail`, ellipsized).
- Escape closes the popup; it also closes automatically when the last active process finishes.
- Completed/failed/cancelled entries leave the active list; outcomes are still reported through
  the Notifications timeline (for builds) and agent session state.

## Process center API

`BackgroundProcessCenter` is thread-safe and keeps up to `MaxEntries` (40) entries ordered newest
first. `Begin(title, status, detail, indeterminate, canPause, pauseHandler)` returns a live
`BackgroundProcess` handle with `Id`, `Title`, `Status`, `Detail`, `Progress`, `Indeterminate`,
`State`, `StartedAt`, `CanPause`, `IsActive` and `IsPaused`.

Other operations: `Update(id, progress, status, detail, indeterminate)`, `TogglePause(id)`,
`Complete(id, status)`, `Fail(id, status)`, `Cancel(id, status)`, `Remove(id)`,
`ClearFinished()`, `ClearAll()`, `Snapshot()`, `GetActive()`, `CurrentActive` and `Find(id)`.
Pause handlers run outside the center lock and exceptions are ignored so UI cannot crash.

## Built-in integrations

- **Build/export** (`ExportWindow`): queued exports register a pausable process titled
  `Building <target>` with the project/target detail line. Dotnet publish output lines update
  the detail and advance progress; completion/failure/cancellation finalizes the process.
  `EngineExportService.TrySetProcessPaused` sends OS suspend/resume signals to the running
  `dotnet publish` process (Unix `kill` `SIGSTOP`/`SIGCONT`; Windows `NtSuspendProcess`/
  `NtResumeProcess`) and reports whether the operation succeeded.
- **AI agent** (`AgentRuntime.RunTask`): registers a non-pausable `AI agent task` entry with
  the prompt preview while the runner works in the background and marks it completed, failed or
  cancelled from the session state.

## Tests

`BackgroundProcessTests` verifies progress/pause/complete behavior and renders the compact
status-bar widget and Processes popup in native ImGui.
