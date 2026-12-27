# Engine Extensions and Plugins

The engine treats every extension shipped under `1_Presentation/Extension/` as an optional,
project-configurable capability. A project can enable only the extensions it uses, and its
exports/builds reference only those optional extension projects so the published output stays
small.

## Access

- Open the **Extensions** tool window from the right tool strip (puzzle-piece icon).
- Use **Tools → Extensions...**, **Window → Extensions** or the matching `Plugins...` /
  `Plugins` menu aliases.
- Use **Settings → Extensions → Manage extensions...** to jump to the same window.
- The window lists extensions grouped by category, supports text filtering and shows whether an
  extension is mandatory, enabled, or compiled into the running engine binary.

## Project selection

- Each project stores its selection in `project.extensions.json` at the project root.
- Browser hosts store the same document in `localStorage` under a project-scoped
  `project.extensions.*` key.
- New projects write the default selection to `project.extensions.json`.
- The complete effective extension set is persisted in the file, so a project is reproducible
  when opened on another machine.
- Actions in the window: toggle one extension, **Enable all**, **Disable optional**, and
  **Reset defaults**.
- `graphics.ui` (ImGui and editor widgets) is mandatory and cannot be disabled. All other
  catalog entries are optional.
- Default-enabled extensions preserve the previous engine behavior: GL/Vulkan/Direct3D/Metal
  backends, file dialogs, FFmpeg media tools and the updater. The AI agents/MCP extension
  (`ai.agent`) is opt-in by default; AI menus, the Agents tool window, the embedded MCP server
  and prompt-to-game scaffolding stay hidden or disabled until the project enables it. Dialogue,
  translation, priority queues, procedural dungeon, networking, profiling, security, threading,
  Google Ads, Dropbox, Google Drive and Stripe are also opt-in by default.

Example `project.extensions.json`:

```json
{
  "schemaVersion": 1,
  "enabled": [
    "graphics.opengl",
    "graphics.ui",
    "io.filedialog"
  ]
}
```

## Build and export integration

- `EngineExtensionCatalog` maps each extension id to its MSBuild property
  (for example `media.ffmpeg` → `AlisExtensionMediaFFmpeg`,
  `network` → `AlisExtensionNetwork`).
- `EngineExportService` passes every optional extension property explicitly as `true` or
  `false` to `dotnet publish` (`-p:AlisExtensionMediaFFmpeg=false`, etc.).
- `Alis.App.Engine.csproj` defaults the existing extensions to `true` and the opt-in extensions
  to `false`. Optional `ProjectReference` entries are conditional on those properties, so
  disabled extensions are not restored, compiled or copied into the export.
- The **Export / Build** window reads the active project settings and the CLI accepts
  `--project-root <dir>` so command-line exports use the same selection.
- Extension-specific code in the engine is guarded or has a fallback when an extension is
  disabled (for example FFmpeg video preview reports that the optional module is missing, and
  the file-picker button is disabled when the file-dialog extension is excluded).
- For `ai.agent`, disabling the project extension hides the Agents sidebar button, tool window
  and AI menu commands, stops the embedded MCP server and blocks agent tasks. A build can also
  omit the extension binary entirely with `-p:AlisExtensionAiAgent=false`; the engine still
  builds and the Extensions window reports it as not compiled.
- `Effects` of changing the selection apply to the next export/build. The currently running
  engine process keeps the extensions it was compiled with.

## Architecture

- `Extensions/EngineExtensionDefinition.cs`: extension descriptor model and categories.
- `Extensions/EngineExtensionCatalog.cs`: canonical catalog of all extension projects,
  normalization rules, defaults and MSBuild flag generation.
- `Extensions/ProjectExtensionSettings.cs`: `project.extensions.json` model, deterministic JSON
  codec, validation and file/browser storage.
- `Windows/ExtensionsWindow.cs`: Extensions/Plugins tool window with search, categories,
  toggles, bulk actions, persistence and status feedback.
- `Windows/Settings/SettingsWindow.cs`: Extensions summary section and navigation button.
- `Export/EngineExportService.cs` and `Export/EngineExportCli.cs`: inject project extension
  flags into publish arguments and expose `--project-root`.
- `Editor/EditorToolWindowManager.cs`, `Engine.cs`, `Core/SpaceWork.cs`, menus and locales:
  tool window registration, sidebar icon/tooltip, dock layout and menu actions.

The feature is covered by `test/Extensions/ExtensionsTests.cs`.
