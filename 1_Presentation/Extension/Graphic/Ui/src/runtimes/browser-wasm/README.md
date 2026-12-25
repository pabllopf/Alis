# browser-wasm native runtime

`native/cimgui.a` is the WebAssembly (Emscripten) static archive linked into the
Hub and Engine browser bundles through `NativeFileReference` (`cimgui` P/Invoke
module). It provides the same C API surface as the desktop `cimgui` runtime:

- Dear ImGui 1.89.2 (docking) + cimgui 1.89.2dock
- ImPlot 0.14 + cimplot v0.14
- ImNodes (cimnodes 987e75f) with the `ImNodes_*` export names used by the C# bindings
- ImGuizmo (cimguizmo 25098a3) with `ImGuizmo_IsOverOPERATION`
- Non-variadic wrappers for the text/tooltip/tree C entry points used by the C#
  bindings (`.NET` WebAssembly does not support calling native varargs functions)
- Compatibility shims for `igScaleAllSizes`, `igDockBuilderSetNodeFlags` and
  `_igInputInt3`

Build with the Emscripten SDK shipped with the .NET workload (`em++`/`emar`,
Emscripten 3.1.34 for `net8.0`), then copy the resulting archive here as
`cimgui.a` (the file name determines the P/Invoke module name, so do not prefix
it with `lib`).
