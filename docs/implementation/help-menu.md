# Help menu and indexed documentation search

The editor **Help** menu follows the desktop IDE layout: a search field at the top, a grouped
list of help destinations, a **Licenses** submenu and a bug-report action. The search field
searches a live index of every Markdown document in the repository.

## Menu items

- `Documentation` — API reference website.
- `Tutorials` — implementation documentation and tutorial index.
- `Support` — issue tracker support page.
- `Discussions` — community discussions.
- `Release Notes` — GitHub releases and release notes.
- `Roadmap` — ALIS 2D implementation progress document.
- `Download Beta...` — beta release downloads.
- `Licenses >` — `Alis License`, `Third-Party Licenses`, `Code of Conduct`.
- `Report a Bug...` — bug report form.
- `Search Documentation...` — opens the searchable documentation browser modal; this entry is
  used by the native macOS menu bar and is replaced by the embedded search field in the
  in-window menu bar.

## Indexed documentation

`DocumentationIndex` (`1_Presentation/Engine/src/Menus/DocumentationIndex.cs`) walks the detected
repository root (from the project path or application base directory), skips build/VCS folders
and indexes every `.md` file up to 500 documents / 1 MB each. Each entry stores its title (first
level-1 heading or heading/filename fallback), summary, relative path, headings, lines and full
text. Search is case-insensitive, requires every query token, ranks title/path/heading/content
matches (exact and prefix title bonuses) and returns the best matching line as a snippet with
its line number.

The index is cached per repository root and can be reset with `ResetCacheForTests`. The
documentation modal uses `TryReadDocument` with path traversal protection.

## In-window Help menu

`TopMenu.RenderHelpMenu` draws the Help popup with a dark bordered search input and magnifier
placeholder (`Search`). With an empty query it lists the standard Help items and the
`Licenses` submenu. Typing filters both indexed documentation (title results with path/snippet
tooltip; clicking opens the documentation viewer) and matching Help commands. Enter is not
required because results update live. `HubWindow` shares the same catalog and supports nested
submenus.

## Native macOS menu

`NativeAppMenu` now supports nested `AppMenuItem.Children`, so the `Licenses` submenu appears
natively as well. The native Help menu includes `Search Documentation...`, which opens the
same in-app documentation modal through `TopMenuAction`.

## Documentation viewer modal

`HelpDocumentationPopup` renders the searchable `Documentation` modal from
`TopMenuAction.RenderModals`. It shows live results (`N matches`, `Title`, relative path,
snippet and line number), opens any selected document inline with headings muted/accented,
handles Escape/Close/Back, and reports the total number of indexed documents in the footer.

## Tests

`HelpMenuTests` verify the Help catalog entries and Licenses children, repository indexing and
content search, path traversal rejection, and native ImGui rendering of both the search results
and inline document viewer.
