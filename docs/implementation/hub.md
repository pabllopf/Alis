# Alis Hub

The Hub is the launcher shell shown before entering the editor. It provides four sections
(`Projects`, `Installs`, `Learn`, `Community`), a persistent global notification area, keyboard
navigation and `About`/`Preferences` modals. The Hub shares the in-window menu policy with the
editor, including the macOS native-fullscreen fallback documented in
[engine-ui-style.md](engine-ui-style.md).

## Projects

`ProjectsSection` is backed by `HubProjectCatalog`, a JSON recent-project store with atomic writes
and corrupt-file backup recovery. On desktop the catalog lives under the local application data
folder (`Alis/Hub/recent-projects.json`); browser hosts use `Engine2DPlatform` localStorage keys.

Supported flows:

- **Create** (`HubProjectService.Create`): validates the project name, scaffolds
  `project.alis.json`, `Assets/Scenes/Main.scene.json`, the starter `PlayerController.cs` script,
  default extension settings and `.gitignore`. The default selection is AI-free; supplying an
  optional game prompt opts the new project into the `ai.agent` extension, writes its agent
  settings and passes the prompt to `GamePromptScaffolder` when compiled.
- **Import**: validates an existing folder (manifest optional, with warnings) and adds it to the
  recent-project list.
- **Clone** (`HubProjectService.CloneRepository`): validates the repository URL/source, runs
  `git clone --depth 1` with argument lists and a timeout, and opens/clones projects asynchronously
  without blocking the UI.
- **Open**, **open folder**, **open terminal**, **pin/unpin**, **copy path** and **remove** actions
  are available from the list, selected-project panel and row context menu.
- Search, sort (`Recent`, `Name`, `Version`, `Path`) and pinned-first ordering apply to the
  displayed list. Browser local folders continue to work through `BrowserLocalFileSystem`.

All shell and URL actions go through `HubShellLauncher`, which validates paths and only permits
`http`/`https` URLs. Cross-platform folder and terminal launch commands are built as argument
lists rather than shell strings.

## Installs

`EditorInstallationSection` uses `HubEditorInstallationManager` for installed builds under the
editor root and `HubReleaseService` for GitHub release metadata. Release requests are asynchronous
and cancellable, expose loading/error/status text, support retry and never block a render frame.
Installed builds are scanned on initialization, explicit refresh and after deletion rather than
every frame. Deletion requires confirmation and is refused for paths outside the editor root.
Installer launches use a validated version token and argument list.

## Learn and Community

`HubContentCatalog` provides curated, deterministic local resources for tutorials, documentation,
videos, tips and community links. Neither section contains placeholder result text or dead
`example.com` links. Both sections support live search, category filtering, preview panels and
structured feedback when a URL cannot be launched. The legacy `Gallery` entity remains available
for compatibility.

## Hub shell

- **Keyboard shortcuts:** `Ctrl/Cmd + 1..4` switch sections, `Ctrl/Cmd + R` or `F5` refreshes the
  active section, `Ctrl/Cmd + ,` opens Preferences and `F1` opens Learn. Shortcuts are ignored while
  a text field is active.
- **Notifications:** `HubWindow.Notify(message, isError)` displays a dismissible banner in the
  sidebar.
- **Preferences:** language selection, shortcut reference and a safe clear-recent-projects action
  (project files are never deleted).
- **About:** version information and safe links to the website and documentation.

## Tests

`HubImprovementTests` covers catalog persistence/recovery/filtering, project scaffolding and
validation, release parsing and fetch failures/retry, installation scanning/deletion guards,
curated content and safe URL handling, plus native ImGui render tests for all sections, popups and
modals. The ImGui modal binding is covered by the UI extension execution test suite.
