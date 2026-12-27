# Graphics Extension Samples and Tests

Every optional graphics extension module has its own standalone **sample** executable and
**test** project so it can be built, tested and validated independently from the engine and
from the other graphics modules.

All samples display a native window containing a triangle:

| Module | Sample | Test | Triangle rendering |
| --- | --- | --- | --- |
| OpenGL | `1_Presentation/Extension/Graphic/OpenGL/sample/Alis.Extension.Graphic.OpenGL.Sample.csproj` | `.../OpenGL/test/Alis.Extension.Graphic.OpenGL.Test.csproj` | Uses the OpenGL backend session and `IGraphicsDevice` to render the triangle. |
| Vulkan | `1_Presentation/Extension/Graphic/Vulkan/sample/Alis.Extension.Graphic.Vulkan.Sample.csproj` | `.../Vulkan/test/Alis.Extension.Graphic.Vulkan.Test.csproj` | Uses the Vulkan backend session when available; probe-only builds open the native triangle fallback window. |
| Metal | `1_Presentation/Extension/Graphic/Metal/sample/Alis.Extension.Graphic.Metal.Sample.csproj` | `.../Metal/test/Alis.Extension.Graphic.Metal.Test.csproj` | Uses the Metal backend session when available; probe-only builds open the native triangle fallback window. |
| Direct3D | `1_Presentation/Extension/Graphic/Direct3D/sample/Alis.Extension.Graphic.Direct3D.Sample.csproj` | `.../Direct3D/test/Alis.Extension.Graphic.Direct3D.Test.csproj` | Uses the Direct3D backend session when available; probe-only builds open the native triangle fallback window. |
| GLFW | `.../Glfw/sample/Alis.Extension.Graphic.Glfw.Sample.csproj` | `.../Glfw/test/...` | Defaults directly to `TriangleSample` (no console menu prompt). |
| SDL2 | `.../Sdl2/sample/Alis.Extension.Graphic.Sdl2.Sample.csproj` | `.../Sdl2/test/...` | Opens an SDL2 window and scanline-fills an orange triangle. |
| SFML | `.../Sfml/sample/Alis.Extension.Graphic.Sfml.Sample.csproj` | `.../Sfml/test/...` | Opens an SFML window and draws a `ConvexShape` triangle. |
| ImGui UI | `.../Ui/sample/Alis.Extension.Graphic.Ui.Sample.csproj` | `.../Ui/test/...` | Opens the ImGui host window and draws a filled triangle through `ImDrawListPtr`. |

## Running separately

Build and run a module sample from the repository root, for example:

```bash
dotnet run --project 1_Presentation/Extension/Graphic/OpenGL/sample/Alis.Extension.Graphic.OpenGL.Sample.csproj -c Debug -f net8.0
dotnet run --project 1_Presentation/Extension/Graphic/Vulkan/sample/Alis.Extension.Graphic.Vulkan.Sample.csproj -c Debug -f net8.0
dotnet run --project 1_Presentation/Extension/Graphic/Metal/sample/Alis.Extension.Graphic.Metal.Sample.csproj -c Debug -f net8.0
dotnet run --project 1_Presentation/Extension/Graphic/Direct3D/sample/Alis.Extension.Graphic.Direct3D.Sample.csproj -c Debug -f net8.0
```

Run one module test project independently:

```bash
dotnet test 1_Presentation/Extension/Graphic/OpenGL/test/Alis.Extension.Graphic.OpenGL.Test.csproj -c Debug -f net8.0
dotnet test 1_Presentation/Extension/Graphic/Vulkan/test/Alis.Extension.Graphic.Vulkan.Test.csproj -c Debug -f net8.0
dotnet test 1_Presentation/Extension/Graphic/Metal/test/Alis.Extension.Graphic.Metal.Test.csproj -c Debug -f net8.0
dotnet test 1_Presentation/Extension/Graphic/Direct3D/test/Alis.Extension.Graphic.Direct3D.Test.csproj -c Debug -f net8.0
```

Each test project verifies backend catalog registration, metadata, availability/session behavior
and that the matching sample keeps its triangle-window entry point and title. The new test and
sample projects are also listed under their module folders in `alis.slnx`.

## Notes

- Vulkan, Metal and Direct3D modules are currently probe-only descriptors (`IsAvailable` is
  `false` and `CreateSession` throws `NotSupportedException`). Their samples report the backend
  status, then show the native triangle window fallback so the example is still runnable and
  visually verifiable on a desktop host. Once a backend session is implemented, the same sample
  automatically renders through `IGraphicsSession` / `IGraphicsDevice`.
- OpenGL sample uses the real backend session, compiles a vertex/fragment shader pair and draws
  a single triangle with a VAO/VBO.
- All sample logs and comments are in English.
