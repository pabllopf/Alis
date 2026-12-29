# Alis Hub

The Hub is the launcher workspace shown before entering the editor. Its shell uses a compact
card-based layout inspired by Unity Hub, Unreal Launcher and JetBrains Toolbox: a fixed left
sidebar for navigation, a contextual page header, action tiles, searchable card lists and
short inline status feedback instead of long paragraphs.

## Shell and navigation

- Sections: **Projects**, **Installs**, **Learn**, **Community** and **Preferences**.
- `Ctrl/Cmd + 1..5` switches sections, `Ctrl/Cmd + R` or `F5` refreshes the active section,
  `Ctrl/Cmd + ,` opens Preferences and `F1` opens Learn. Shortcuts are ignored while typing.
- The sidebar shows live counts for each section, an editor status card with the primary
  **Open Editor** action, and an **About** entry. Notifications are dismissible accent banners in
  the main content area.
- The Hub shares the in-window menu policy with the editor, including the macOS
  native-fullscreen fallback documented in [engine-ui-style.md](engine-ui-style.md).

## Projects

`ProjectsSection` is backed by `HubProjectCatalog`, a JSON recent-project store with atomic writes
and corrupt-file backup recovery. On desktop the catalog lives under the local application data
folder (`Alis/Hub/recent-projects.json`); browser hosts use `Engine2DPlatform` localStorage keys.

- Three action tiles launch **New Project**, **Import Project** and **Clone Repository** flows.
- A compact toolbar provides live search, sorting (`Recent`, `Name`, `Version`, `Path`) and refresh.
- Projects are shown as interactive cards with status badges, pin markers, editor version and
  double-click/context-menu opening. Selecting a project fills the detail pane with scene/script/
  asset counts, Git status and quick actions (Open, Open Folder, Open Terminal, Pin, Remove).
- **Create** validates the project name and scaffolds `project.alis.json`, a starter scene, script,
  folders, extension settings and `.gitignore`. Supplying a prompt opts into the `ai.agent`
  extension and runs `GamePromptScaffolder` when compiled.
- **Import** validates existing folders; **Clone** validates safe Git sources and runs
  `git clone --depth 1` asynchronously with a timeout.
- Browser local folders continue to work through `BrowserLocalFileSystem`.

All shell and URL actions go through `HubShellLauncher`, which validates paths and only permits
`http`/`https` URLs. Cross-platform folder and terminal launch commands use argument lists.

## Installs

`EditorInstallationSection` uses `HubEditorInstallationManager` for installed builds under the
editor root and `HubReleaseService` for GitHub release metadata. Release requests are asynchronous,
cancellable and non-blocking.

- Summary cards show installed count, latest installed version and latest available version.
- Installed editors are rendered as cards with latest/installed badges and an **Actions** menu
  (Reveal in Finder, Open in Terminal, Delete with confirmation and path containment guards).
- The **Install New Version** modal lists releases as selectable rows with compact release notes
  and retry/refresh/cancel actions.

## Learn and Community

`HubContentCatalog` provides deterministic local resources for tutorials, documentation, videos,
tips and community links. Both sections use a responsive two-column card grid with icon accents,
kind-aware color coding, live search, category filtering, one-line descriptions, preview cards and
safe external URL launching. Community also exposes quick-link action tiles for the website,
repository and releases. The legacy `Gallery` entity remains available for compatibility.

## Preferences

`PreferencesSection` is a complete Hub section backed by the same persisted `ScenePreferences`
document used by the editor (`ScenePreferencesStore`). It uses the shared modern preferences
layout from `Editor/PreferencesUi.cs`: a dark category sidebar with live search, a large category
heading, two-column property rows with toggle switches and sliders, and a footer with saved/error
status plus **Reset defaults** and **Save** actions. Every change applies to runtime services
through `EngineRuntimeSettings` and saves automatically.

- **General:** language selector (the only language setting entry point; applied immediately and persisted through localization, not exposed as a top-level menu),
  interface scale slider plus Compact/Default/Large presets (applied to editor and Hub layout via
  `EngineRuntimeSettings.UiScale`), recent-project count and safe **Clear Recent Projects** action
  (project files are never deleted).
- **Graphics:** quality preset, VSync, target FPS, render scale, window mode, resolution,
  brightness/contrast/saturation/gamma/vignette and **Reset graphics**.
- **Audio:** master, music, ambience, effects and voices mixers with per-bus mute toggles, spatial
  audio, max voice count and **Reset audio**.
- **Editor:** grid visibility, trace level, debug validations, console/file logging toggles and
  **Reset Tool Window Layout**. Diagnostics and audio changes are forwarded to active runtime
  services immediately when available.

The Hub and the editor Settings window share the same `ScenePreferences` document. Extended
options edited from the editor Settings window — appearance/theme presets, custom colors, corner
radius, density, grid/snap values, code-editor behavior and zoom/pan settings — are applied through
`EngineRuntimeSettings`, `EditorTheme`, `CodeEditorView` and `EditorState`, so both surfaces stay
consistent and existing preference files load with defaults for the new fields. See
[editor-settings.md](editor-settings.md) for the full category list.

## About

The About modal shows the Hub version, author and safe links to the website and documentation.

## Tests

`HubImprovementTests` covers catalog persistence/recovery/filtering, project scaffolding and
validation, release parsing and fetch failures/retry, installation scanning/deletion guards,
curated content and safe URL handling, plus native ImGui render tests for all sections, popups and
shell navigation. `HubPreferencesTests` covers loading, live runtime application, persistence,
reset behavior and rendering of every preferences tab. Localization tests validate that all
languages register complete catalogs.
