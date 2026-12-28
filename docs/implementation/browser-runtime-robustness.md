# Browser Runtime Robustness

The web build now handles browser API failures and user cancellations without printing fatal
red error overlays or aborting the WebAssembly runtime.

## Browser API safety

- `web/native/alis_web.c` wraps `requestFullscreen`, `exitFullscreen`, pointer lock and
  clipboard writes so rejected promises are consumed and returned as status values. Exiting
  fullscreen when no element is fullscreen is a no-op instead of calling
  `document.exitFullscreen()` and producing a `Document not active` rejection on startup.
- The same fullscreen/pointer-lock guards are applied to the standalone sample web bridge.
- `EmscriptenWebScript` uses the same safe promise handling and guards optional media/clipboard
  APIs for pages that include the legacy bridge script directly.
- `index.html` makes the error overlay dismissible, logs errors to the console, truncates the
  displayed text and ignores benign promise rejections such as `AbortError` and fullscreen
  focus errors.

## Browser local filesystem hardening

- Asynchronous disk writes, deletes and folder creation share one ordered queue and capture the
  target directory handle when queued, preventing a project switch from redirecting pending
  writes.
- Writable streams abort cleanly on write errors; relative paths are validated against `.` and
  `..`; preloading has file-count, per-file and total-byte limits plus per-directory error
  collection.
- IndexedDB handle persistence is best-effort: if it fails, the folder remains usable for the
  session and a non-error notice is shown. Cancelling the directory picker produces a notice
  (`pickCancelled=1`) rather than an error and never auto-opens a different remembered folder.
- The status payload includes `notice` and `pickCancelled`; errors and notices are truncated to
  300 characters before crossing the bridge.

## Hub and export behavior in the browser

- The Hub **New Project** modal no longer calls the desktop `FilePickerFactory` in browser
  builds. Its folder button uses the browser local-folder picker and updates the project path
  when a folder is ready.
- The **Export / Build** window detects browser builds, displays a warning that desktop
  `dotnet` is required, and disables the folder browse and export actions instead of throwing
  `NotSupportedException` or attempting a desktop publish. The existing
  `EngineExportService` browser guard remains the final safety net.
- `Engine.RunBrowserFrameCallback` catches managed frame exceptions, logs them through the
  engine logger/diagnostics, updates the editor status and stops the browser loop after three
  consecutive failures instead of letting an exception escape into Emscripten as a fatal
  runtime abort.

## WebGL2 graphics operation

- `web/native/alis_web.c` registers WebGL context loss/restore listeners and
  prevents default on loss so the browser can restore the GPU context.
- `Engine` recreates the ImGui shader, buffers and font texture from the saved font
  atlas, then reinitializes `SceneGlRenderer` and drops stale `TextureLibrary` handles.
- `GraphicManager` and the shared renderers (`Sprite`, `WorldEffectsRenderer`,
  `UiRenderer`, `BoxCollider`, `TextureUploader`, `ImageLoader`) detect the new GL
  resolver generation and rebuild their GPU resources lazily.
- Gamepad polling now reads `navigator.getGamepads()` (indices, axes and buttons)
  instead of returning empty arrays.
- The Ancient Wars sample web bridge includes the same context and gamepad functions.
- Browser verification covers Editor, Game View FBO, Play mode, WebGL context loss
  and restore, and the Ancient Wars main menu/recovery after context loss; see
  `docs/implementation/web-graphics.md`.

## Verification

- `node --check 1_Presentation/Engine/src/web/main.js`.
- Desktop engine build with zero warnings/errors.
- `browser-wasm` build with zero warnings/errors.
- Unit tests covering browser status notices, bridge failure containment, existing Hub,
  localization, export, extensions and agent behavior.
- Headless Chrome smoke tests for startup, Hub/editor navigation, menus, Preferences,
  fullscreen toggle, browser **New Project** browse cancellation, **Export / Build** warning,
  window toggles, and a mock File System Access folder verifying auto-open, script/scene/
  extension reads, ordered writes, directory creation and picker cancellation without overlay
  errors or console exceptions.
