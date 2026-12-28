# Browser Local Projects and Startup Workspace

The web build of the engine can work directly with folders on the user's computer through the
browser File System Access API. It also starts in the **Hub** workspace by default so projects
and folder permissions are managed before entering the editor.

## Startup workspace

- `new Engine()` now defaults to `HostMode.Hub`; normal engine startup opens the Hub first.
- Use `--editor` to launch directly in the editor workspace, or `--hub` to force Hub mode.
- `Program.TryResolveHostMode` also defaults its output mode to `HostMode.Hub` when no
  workspace flag is present.
- Opening a project from the Hub activates the shared editor workspace; switching back to the
  Hub is available from the application menu.

## Browser local project folders

### Permissions and persistence

- The web bridge (`web/main.js` `AlisLocalFs`) uses `window.showDirectoryPicker({ mode:
  'readwrite' })`. The picker itself asks the browser/user for read/write access to the chosen
  folder.
- Directory handles are persisted in IndexedDB (`alis-local-fs` database, `projects` store);
  the active project id is stored in the `meta` store.
- On boot, `main.js` restores the remembered handle before running the .NET engine. If browser
  permission is `prompt` or `denied`, files are not read until the user clicks **Grant folder
  access** in the Hub, which calls `DirectoryHandle.requestPermission({ mode: 'readwrite' })`
  from a user gesture.
- The engine polls a synchronous status payload (`supported`, active project, permission,
  ready, busy, error, notice, pickCancelled, revision and remembered projects) through the
  native C/EM_JS bridge. Cancelling the browser dialog is reported as a non-red notice instead
  of an error, and a cancelled pick never auto-opens a previously selected folder.
- If `showDirectoryPicker` needs a direct DOM gesture, a floating **Select local project
  folder** button is shown; clicking it opens the picker and resumes the same operation.

### Project management in the Hub

The Hub **Projects** section contains a **LOCAL COMPUTER PROJECTS** panel:

- **Open local folder...** opens the directory picker, persists the handle and automatically
  opens the selected folder in the editor once files are preloaded.
- **Grant folder access** requests read/write permission for the active remembered folder.
- **Open '<folder>'** opens the active local folder in the editor.
- Double-clicking a local project in the project table opens it; if permission is not yet
  granted, the engine waits for the permission request before switching to the editor.
- The context menu for a local project offers **Forget local folder**, removing its handle from
  IndexedDB. In Debug builds, the embedded sample project remains available as a fallback;
  Release builds hide the embedded sample entry.

## File integration

When a local project folder is open and permission is granted, project-relative files are
preloaded into a browser-side cache and mirrored back to disk through writable file streams:

- `script.<relative path>` <-> project file (`.cs` scripts under `Assets/Scripts/` or any
  project `.cs` path).
- `scene.<name>` <-> `Assets/Scenes/<name>.scene.json`.
- `project.extensions.*` <-> `project.extensions.json`.
- `project.agent.*` <-> `project.agent.json`.

The existing browser storage bridge (`alis_storage_get/set/remove/keys`) transparently routes
these keys to the local project files and keeps `localStorage` for global browser data such as
preferences, language and non-project save slots. This means the existing script editor,
scene storage, extension manager, agent configuration and project windows use the user's real
files without separate implementations.

Project-relative writes update the in-memory cache synchronously and queue an ordered
asynchronous `FileSystemWritableFileStream` write against the handle that was active at queue
time, so switching or forgetting a project cannot redirect pending writes. New directories are
created on demand, write failures abort the stream cleanly, and relative paths containing `.`
or `..` are rejected. Build/output folders (`bin`, `obj`, `.git`, `node_modules`) are skipped
while preloading; preloading is capped at 20,000 files, 64 MiB per file and 256 MiB total.
If IndexedDB cannot store the handle (for example in a restricted session), the folder still
opens for the current session and the persistence warning is reported as a status notice.

### Assets and previews

- The **Assets** window switches from the embedded pack to the real local `Assets/` tree when a
  local project is ready: folders and files are listed from the cached local file list, new
  folders can be created (when permitted), and `.cs` assets open in the script editor.
- Images are decoded from local file bytes through the `TextureLibrary.BrowserFileReader`
  hook; audio and video previews read local bytes through
  `BrowserLocalFileSystem.TryReadBytes`.
- The **Project** window reports the active local folder and permission state instead of only
  showing `browser localStorage`.

## Browser requirements and limits

- The File System Access API requires a secure context (HTTPS or localhost) and a
  Chromium-based browser; unsupported browsers show a clear status message and keep the
  Debug-only embedded sample or localStorage fallback.
- Permissions can be revoked or reset by the browser; the Hub always exposes the current
  state and a button to request access again.
- Async writes finish in the background; status `busy`, errors and notices are surfaced in the
  Hub panel. Errors and notices are truncated in the status payload so long browser exceptions
  cannot stretch the interface.

## Architecture

- `web/main.js`: `AlisLocalFs` IndexedDB handle store, directory picker, permissions,
  recursive preload, write queue, status payload and storage-key mapping.
- `web/native/alis_web.c`: EM_JS/C bridge functions (`alisFs*`) and local-project-aware
  `alis_storage_*` routing.
- `Engine/src/Browser/BrowserLocalFileSystem.cs`: C# facade, status parser, file cache,
  permission/project actions and texture-reader hook.
- `Engine/src/Hub/Sections/ProjectsSection.cs`: local folder panel, remembered project list,
  permission flow and pending open handling.
- `Engine/src/Windows/AssetsWindow.cs`, `ProjectWindow.cs`, `Editor/AssetPreviewController.cs`
  and `4_Operation/Graphic/src/TextureLibrary.cs`: local file browsing and preview hooks.
- `Engine/test/Browser/BrowserLocalFileSystemTests.cs`: fake bridge tests for status parsing,
  permissions, project open/forget, file reads/writes, Hub controls and Hub-first startup.
