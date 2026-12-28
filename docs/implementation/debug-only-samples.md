# Debug-Only Sample Content

Bundled sample content is an authoring aid for local Debug builds and must not be exposed by
Release builds.

## Build policy

- `EngineBuildInfo.IsDebugBuild` is the single source of truth for sample availability.
- Debug builds keep the embedded sample project in the Hub and the sample scene in the editor.
- Release builds hide the embedded sample project from the Hub, ignore stale sample entries in
  recent-project storage, and use a neutral project configuration when no real project is
  configured.
- Release builds start the editor with an empty `New Scene` document. The sample scene command,
  menu entries and editor buttons exist only in Debug builds.

## Affected entry points

- `Core/SpaceWork.cs`: default desktop/browser project configuration is the sample project only
  when `DEBUG` is defined; Release uses a neutral `Alis Project`/`Browser Project` entry with no
  sample path. A persisted Release configuration that still points to the sample path is
  replaced on startup, and Release rejects opening the embedded sample path in the editor.
- `Hub/Sections/ProjectsSection.cs`: the embedded sample row, browser fallback text and sample
  open action are debug-only. Release also filters sample paths out of the desktop recent list.
- `Editor/EditorState.cs`: the initial scene uses `SceneDocument.CreateSampleScene()` only in
  Debug builds; Release initializes an empty scene and rejects `LoadSampleScene`.
- `Menus/EditorMenuCatalog.cs`, `Menus/TopMenuAction.cs`, `Windows/ProjectWindow.cs`,
  `Windows/InspectorWindow.cs` and `Windows/ConsoleWindow.cs`: sample scene menu commands,
  buttons, help text and console command handling are exposed only in Debug builds.

## Verification

`test/Core/SampleAvailabilityTests.cs` covers sample availability, sample path recognition,
Debug/Release initial scene selection, and menu visibility. `SpaceWorkLifecycleTest` checks the
default startup project policy for both build configurations.
