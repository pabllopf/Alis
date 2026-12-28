# Web graphics runtime

Date: 28/12/2026.

## Summary

`Alis.App.Engine`, `Alis.Core.Graphic` and the `Alis` game runtime use the same WebGL2
graphics pipeline in the browser as the desktop OpenGL backends. The browser path is
exercised end to end through the `browser-wasm` publish output, not only through
compilation.

## Rendering path

- `OpenGlGraphicsBackend` creates an `OpenGlGraphicsSession` that selects
  `WebAssemblyPlatform` on `browser-wasm`.
- `WebAssemblyPlatform` initializes the Emscripten EGL/WebGL2 context, installs input
  callbacks and exposes the canvas size, DPI scale and fullscreen state.
- `Gl.ShaderSource` adapts desktop GLSL (`#version 330 core`/`#version 150`) to
  GLSL ES 3.00 with precision qualifiers, covering the editor ImGui shader, the
  `SceneGlRenderer` framebuffer shader, `Sprite`, `WorldEffectsRenderer`,
  `UiRenderer`, `Font` and `BoxCollider`.
- The editor renders ImGui to the canvas and uses `SceneGlRenderer` for the Game View
  offscreen framebuffer. The `Alis` runtime renders sprites, colliders, UI and world
  effects through the same GL device.
- HiDPI canvas backing-store scaling is bounded (`0.5..2` DPR), canvas dimensions are
  synchronized with the browser viewport, and mouse coordinates are converted to
  logical viewport coordinates.

## Browser robustness

- **WebGL context loss/restore**: `alis_web.c` installs `webglcontextlost` and
  `webglcontextrestored` listeners on the game canvas. The lost event calls
  `preventDefault()` so the browser can restore the context. On restore, the engine
  host recreates its ImGui shader program, VAO/VBO/EBO and font texture from the
  stored font atlas, clears stale `TextureLibrary`/`SceneGlRenderer` handles and
  reinitializes the Scene FBO renderer. The `Alis` runtime resets its GL resolver
  generation so `Sprite`, `WorldEffectsRenderer`, `UiRenderer`, `BoxCollider`,
  `TextureUploader` and `ImageLoader` rebuild their GPU resources lazily.
- **Gamepad API**: browser gamepad indices, axes and buttons are projected through
  `navigator.getGamepads()` into Emscripten-managed arrays rather than returning
  empty stubs. The platform updates connected state each poll.
- **Resource loading**: textures load from opened browser project folders or the
  embedded asset pack; fonts, icons and embedded catalogs are recreated after context
  restoration.
- **Sample bridge parity**: `alis.sample.ancient.wars.sparta` has the same WebGL
  context and gamepad bridge functions as the Engine web host.

## Verification

Tested on macOS arm64 with headless Chromium against the local `browser-wasm`
AppBundle (`python3 -m http.server`):

| Scenario | Result |
|---|---|
| Engine Hub boot | Canvas displayed, no console errors |
| Engine Editor (`?arg=--editor`) | OpenGL backend active, Scene View renders all objects, 60 FPS |
| Game View | `Scene preview - OpenGL FBO (5 batches)` with textured sprites and shapes |
| Play mode | Runtime modules ready, physics/ECS simulation advances, animated render |
| WebGL2 context loss + restore | UI, fonts, Scene View and Game FBO fully recover; log reports `WEBGL_CONTEXT_RESTORED` |
| `Ancient Wars: Sparta` browser build | Main menu renders 2D art, fonts and UI; context loss/restore recovers the full scene |
| Graphics shader adaptation | `GlWebGLModeTests` pass for GLSL 330/150/precision cases |

Build/publish checks:

```bash
dotnet publish 1_Presentation/Engine/src/Alis.App.Engine.csproj \
  -c Release -r browser-wasm --self-contained true -v minimal --nologo
dotnet publish 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj \
  -c Release -r browser-wasm -f net8.0 --self-contained true -v minimal --nologo
```

For a quick local run, select `Debug` and the `wasm` platform or run
`dotnet run --project <sample.csproj> -c Debug -p:Platform=wasm`; the shared
configuration matrix in `.config/Config.props` and `.config/Config.targets`
handles the browser RID, single runnable target and shared web host. See
[build-configurations.md](build-configurations.md).
