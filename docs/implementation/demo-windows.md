# Demo Windows

Optional sample/demo windows are kept separate from normal editor tool windows so examples never
mix with production panels or layouts.

## Available demos

- **Icon Demo**: Font Awesome icon glyph gallery.
- **Dear ImGui Demo**: the native Dear ImGui demo window.
- **ImPlot Demo**: the native ImPlot demo window plus the simple bar/line plot window.
- **Node Editor Demo**: the ImNodes sample node editor.
- **ImGuizmo Demo**: the ImGuizmo transform manipulator sample.

## Closed by default

Every demo starts closed. `SpaceWork.OnRender` still calls each demo's `Run()`, but closed demos
return immediately and submit no ImGui windows. Opening one is explicit only through
**Window → Demos**. Because demo windows are not registered with `EditorToolWindowManager` and
are not docked in `Engine.BuildDefaultLayout`, they open as standalone floating windows rather
than joining the Scene, Inspector or Assets docks.

## Window menu

The top **Window** menu contains a **Demos** submenu after the production tool windows and
before **Show All Tool Windows**:

- **Icon Demo**
- **Dear ImGui Demo**
- **ImPlot Demo**
- **Node Editor Demo**
- **ImGuizmo Demo**
- **Close All Demos**

Selecting a demo item opens and focuses that demo window. `Close All Demos` closes every demo
without affecting production tool windows. **Reset Layout** also closes all demos so the default
workspace is restored cleanly.

## Implementation

- `Demos/DemoWindowManager.cs` defines `DemoWindowId`, `IDemoWindow` and
  `DemoWindowManager`; `SpaceWork.Demos` exposes the shared manager.
- Each demo implements `IDemoWindow` with `IsOpen`, `Open`, `Close` and `Toggle`; windows use
  `p_open` references so clicking the window close button updates the open state and they can be
  reopened from the menu.
- `ImGui.ShowDemoWindow(ref bool)` and `ImPlot.ShowDemoWindow(ref bool)` marshal a real native
  bool pointer so the native close state round-trips correctly.
- `TopMenuAction` exposes the `Open ... Demo` and `Close All Demos` actions and `TopMenuAction`
  status messages; `EditorMenuCatalog` builds the **Window → Demos** submenu.
- Strings are localized in all six locale catalogs.

## Tests

`EngineNativeUiCoverageTests` verifies all demos start closed, the Window menu contains the
Demos submenu, menu actions open each demo, `Close All Demos` and `Reset Layout` close them, and
opened demo `Run()` methods render inside a framed ImGui context without throwing.
