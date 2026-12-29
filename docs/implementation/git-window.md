# Rider-style Git tool window

The editor's source-control UI (`ChangesWindow` and `HistoryWindow`) follows JetBrains Rider's
Git tool window layout. Both windows share the primitives in
`1_Presentation/Engine/src/Editor/GitUi.cs` and render through `SpaceWork.OnRender`.

## Inner navigation rail

Each Git window has a dark left rail (`EditorTheme.Background`, `GitSection`) with icon rows:

- **Local Changes** — opens `ChangesWindow` with the change count badge.
- **Branches** — switches `HistoryWindow` to the branch management section.
- **Log** — switches `HistoryWindow` to the commit log.
- **Console** — reveals the editor Console window.

The active item uses the blue `Selection` fill and `SelectionBorder` outline.

## Log section

- **Toolbar:** branch selector pill (`CodeBranch` icon, branch name, ahead/behind counts and a
  popup with local/remote branches that checkouts on selection), refresh, Fetch, Pull, Push,
  Open on GitHub and Create Pull Request.
- **Filter bar:** `All branches` checkbox, `Branch or tag` scope combo, `User` text filter,
  `Date` range combo (`All time`, `Today`, `Yesterday`, `Last 7 days`, `Last 30 days`) and
  `Text or hash` search field. Layout wraps into two or three rows for narrow dock sizes and
  filters commits live.
- **Commit table:** custom header (`Subject`, `Author`, `Date`) and a scrollable log grouped by
  date (`Today`, `Yesterday`, then `MMM d, yyyy`). Each row draws a colored graph lane and dot,
  subject with rounded branch/tag ref badges (`FormatRefLabel`/`RefColor`), author and short or
  relative date. Selected rows use `Selection` plus `SelectionBorder`; rows show a hand cursor
  and tooltip metadata on hover.
- **Details panel:** placed to the right on wide windows (>= 760 px) or beneath the list on
  narrow ones. Shows the full subject, author/date/hash metadata, ref badges, `Copy Hash`,
  `Open on GitHub` and the changed files from `GitService.GetCommitFiles` with colored status
  letters.

## Branches section

- Refresh, Checkout, Merge and Delete Branch toolbar actions enabled from the selected branch.
- Padded `New branch name` card with a primary `Create Branch` action.
- Scrollable branch card with `Local branches` and `Remote branches` headers, current-branch
  badge, upstream/subject metadata and single-click selection/double-click checkout.

## Local Changes section

- **Toolbar:** branch selector pill, refresh, Fetch, Pull, Push, Sync, Open on GitHub and Create
  Pull Request.
- **Commit composer:** dark bordered input with `Commit message` hint and primary `Commit` plus
  `Commit All` buttons.
- **Changed-file card:** header with change count and icon actions for Stage, Unstage, Discard,
  Stage All and Unstage All. Files are grouped into `Staged Changes` and `Unstaged Changes`,
  each row showing a colored status letter (`M`, `A`, `D`, `R`, `U`, `!`), file name and muted
  directory. Selecting a row loads the appropriate staged or worktree diff.
- **Diff card:** file/staging header and horizontally scrollable unified diff with full-width
  green `+`, red `-` and blue `@@` row tints. Untracked files are rendered as added lines.
- **Discard confirmation:** the existing modal remains available before destructive discards.

## Data additions

`GitService` adds a revision-aware `GetHistory(..., string revision, out string error)` overload
for branch-scoped logs and `GetCommitFiles(repositoryRoot, hash, out error)` backed by
`git show --name-status --format=`. All commands still use `ProcessStartInfo.ArgumentList` and a
bounded timeout, preserving AOT and cross-platform support.
