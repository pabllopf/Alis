using System;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Menus;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;
using Xunit;

namespace Alis.App.Engine.Test.Editor
{
    /// <summary>
    ///     Verifies Rider-style sidebar tool window context menu behavior: hide, move to side/section
    ///     and show tool window names.
    /// </summary>
    public class SidebarContextMenuTests
    {
        /// <summary>
        /// Prepares the engine using the specified session
        /// </summary>
        /// <param name="session">The session</param>
        /// <param name="engine">The engine</param>
        private static void PrepareEngine(NativeImGuiSession session, Engine engine)
        {
            SpaceWork scaffold = session.CreateSpaceWorkWithFonts();
            engine._spaceWork.Viewport = scaffold.Viewport;
            engine._spaceWork.FontLoaded16Solid = scaffold.FontLoaded16Solid;
        }

        /// <summary>Right-clicking a sidebar tool window button opens its context menu.</summary>
        [NativeImGuiFact]
        public void SidebarButton_RightClickOpensContextMenu()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            ImGuiIoPtr io = ImGui.GetIo();
            Engine engine = new Engine();
            PrepareEngine(session, engine);

            Vector2F center = default;
            void Draw()
            {
                ImGui.SetNextWindowPos(new Vector2F(100f, 100f));
                ImGui.SetNextWindowSize(new Vector2F(180f, 180f));
                ImGui.Begin("SidebarContextProbe", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize |
                                                   ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoScrollbar);
                ImGui.SetCursorPos(new Vector2F(10f, 10f));
                engine.DrawSidebarToolButton(EditorToolWindowId.Hierarchy, EditorToolWindowSidebar.Left,
                    FontAwesome5.ProjectDiagram, "Hierarchy (Shift+click to hide)");
                Vector2F min = ImGui.GetItemRectMin();
                Vector2F max = ImGui.GetItemRectMax();
                center = new Vector2F((min.X + max.X) * 0.5f, (min.Y + max.Y) * 0.5f);
                ImGui.End();
            }

            session.RenderWindow(Draw);
            io.AddMousePosEvent(center.X, center.Y);
            session.RenderWindow(Draw);
            io.AddMouseButtonEvent(1, true);
            session.RenderWindow(Draw);
            io.AddMouseButtonEvent(1, false);
            session.RenderWindow(Draw);

            ImDrawData drawData = session.RenderWindow(Draw);
            ImDrawData popupData = session.RenderWindow(Draw);
            Assert.True(popupData.Valid != 0);
            Assert.True(drawData.Valid != 0);
            Assert.True(drawData.TotalVtxCount > 0);
            Assert.Equal("##sidebarContextHierarchy", engine.SidebarContextMenuId);
        }

        /// <summary>Context menu actions hide, move and toggle tool window names.</summary>
        [Fact]
        public void SidebarContextActions_WorkOnToolWindowManager()
        {
            Engine engine = new Engine();
            SpaceWork spaceWork = engine._spaceWork;

            engine.HideSidebarToolWindow(EditorToolWindowId.Hierarchy);
            Assert.False(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Hierarchy));
            Assert.False(spaceWork.ToolWindows.IsSidebarButtonVisible(EditorToolWindowId.Hierarchy));
            Assert.Contains(nameof(EditorToolWindowId.Hierarchy),
                spaceWork.ToolWindows.CaptureLayoutState().SidebarHidden);
            spaceWork.ToolWindows.Show(EditorToolWindowId.Hierarchy);
            Assert.True(spaceWork.ToolWindows.IsSidebarButtonVisible(EditorToolWindowId.Hierarchy));

            engine.MoveSidebarToolWindow(EditorToolWindowId.Console, EditorToolWindowSidebar.Right,
                EditorToolWindowSection.Top);
            Assert.Equal(EditorToolWindowSidebar.Right, spaceWork.ToolWindows.GetSidebar(EditorToolWindowId.Console));
            Assert.Equal(EditorToolWindowSection.Top,
                spaceWork.ToolWindows.GetSidebarSection(EditorToolWindowId.Console));

            Assert.False(spaceWork.ToolWindows.ShowToolWindowNames);
            engine.ToggleSidebarToolWindowNames();
            Assert.True(spaceWork.ToolWindows.ShowToolWindowNames);
            engine.ToggleSidebarToolWindowNames();
            Assert.False(spaceWork.ToolWindows.ShowToolWindowNames);
        }

        /// <summary>
        ///     Clicking a sidebar button opens and highlights the tool window with the blue active
        ///     style; clicking it again closes the window while keeping its sidebar button.
        /// </summary>
        [NativeImGuiFact]
        public void SidebarButton_ClickTogglesWindowAndHighlightsActiveButton()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            Engine engine = new Engine();
            PrepareEngine(session, engine);
            EditorToolWindowManager manager = engine._spaceWork.ToolWindows;
            manager.Hide(EditorToolWindowId.Hierarchy);
            Assert.False(manager.IsVisible(EditorToolWindowId.Hierarchy));
            Assert.True(manager.IsSidebarButtonVisible(EditorToolWindowId.Hierarchy));

            Vector2F center = default;
            uint accentColor = 0;
            uint accentHoverColor = 0;
            ImDrawData RenderProbe()
            {
                return session.RenderWindow(() =>
                {
                    ImGui.SetNextWindowPos(new Vector2F(100f, 100f));
                    ImGui.SetNextWindowSize(new Vector2F(140f, 140f));
                    ImGui.Begin("SidebarClickProbe", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize |
                                                     ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoScrollbar);
                    ImGui.SetCursorPos(new Vector2F(10f, 10f));
                    engine.DrawSidebarToolButton(EditorToolWindowId.Hierarchy,
                        EditorToolWindowSidebar.Left, FontAwesome5.ProjectDiagram, "Hierarchy");
                    Vector2F min = ImGui.GetItemRectMin();
                    Vector2F max = ImGui.GetItemRectMax();
                    center = new Vector2F((min.X + max.X) * 0.5f, (min.Y + max.Y) * 0.5f);
                    accentColor = ImGui.GetColorU32(EditorTheme.Accent);
                    accentHoverColor = ImGui.GetColorU32(EditorTheme.AccentHover);
                    ImGui.End();
                });
            }

            ImDrawData closedData = RenderProbe();
            Assert.False(ContainsColor(closedData, accentColor) || ContainsColor(closedData, accentHoverColor));

            ImGuiIoPtr io = ImGui.GetIo();
            io.AddMousePosEvent(center.X, center.Y);
            RenderProbe();
            RenderProbe();
            io.AddMouseButtonEvent(0, true);
            RenderProbe();
            io.AddMouseButtonEvent(0, false);
            RenderProbe();
            RenderProbe();

            Assert.True(manager.IsVisible(EditorToolWindowId.Hierarchy));
            ImDrawData activeData = RenderProbe();
            Assert.True(ContainsColor(activeData, accentColor) || ContainsColor(activeData, accentHoverColor));

            io.AddMouseButtonEvent(0, true);
            RenderProbe();
            io.AddMouseButtonEvent(0, false);
            RenderProbe();
            RenderProbe();

            Assert.False(manager.IsVisible(EditorToolWindowId.Hierarchy));
            Assert.True(manager.IsSidebarButtonVisible(EditorToolWindowId.Hierarchy));
            ImDrawData hiddenData = RenderProbe();
            Assert.False(ContainsColor(hiddenData, accentColor) || ContainsColor(hiddenData, accentHoverColor));
        }

        /// <summary>
        ///     Only the focused tool window is highlighted blue; other visible but unfocused
        ///     windows keep the dark sidebar style.
        /// </summary>
        [NativeImGuiFact]
        public void SidebarButtons_HighlightOnlyFocusedVisibleWindow()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            Engine engine = new Engine();
            PrepareEngine(session, engine);
            EditorToolWindowManager manager = engine._spaceWork.ToolWindows;
            manager.Show(EditorToolWindowId.Inspector);
            manager.Show(EditorToolWindowId.Settings);
            manager.Show(EditorToolWindowId.AudioPlayer);

            ImDrawData RenderButton(EditorToolWindowId id)
            {
                return session.RenderWindow(() =>
                {
                    ImGui.SetNextWindowPos(new Vector2F(100f, 100f));
                    ImGui.SetNextWindowSize(new Vector2F(140f, 140f));
                    ImGui.Begin("SidebarFocusProbe", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize |
                                                      ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoScrollbar);
                    ImGui.SetCursorPos(new Vector2F(10f, 10f));
                    engine.DrawSidebarToolButton(id, EditorToolWindowSidebar.Right,
                        Engine.GetSidebarIcon(id), "Tool");
                    ImGui.End();
                });
            }

            manager.BeginFocusFrame();
            manager.SetFocusedWindow(EditorToolWindowId.Inspector);
            uint accent = 0;
            uint accentHover = 0;
            ImDrawData inspectorData = RenderButton(EditorToolWindowId.Inspector);
            accent = ImGui.GetColorU32(EditorTheme.Accent);
            accentHover = ImGui.GetColorU32(EditorTheme.AccentHover);
            Assert.True(ContainsColor(inspectorData, accent) || ContainsColor(inspectorData, accentHover));
            ImDrawData settingsData = RenderButton(EditorToolWindowId.Settings);
            Assert.False(ContainsColor(settingsData, accent) || ContainsColor(settingsData, accentHover));
            ImDrawData audioData = RenderButton(EditorToolWindowId.AudioPlayer);
            Assert.False(ContainsColor(audioData, accent) || ContainsColor(audioData, accentHover));

            manager.BeginFocusFrame();
            manager.SetFocusedWindow(EditorToolWindowId.AudioPlayer);
            Assert.True(manager.IsVisible(EditorToolWindowId.AudioPlayer));
            Assert.True(manager.IsFocused(EditorToolWindowId.AudioPlayer));
            ImDrawData audioFocused = RenderButton(EditorToolWindowId.AudioPlayer);
            Assert.True(ContainsColor(audioFocused, accent) || ContainsColor(audioFocused, accentHover));
            ImDrawData inspectorUnfocused = RenderButton(EditorToolWindowId.Inspector);
            Assert.False(ContainsColor(inspectorUnfocused, accent) || ContainsColor(inspectorUnfocused, accentHover));

            manager.BeginFocusFrame();
            ImDrawData noneFocused = RenderButton(EditorToolWindowId.AudioPlayer);
            Assert.False(ContainsColor(noneFocused, accent) || ContainsColor(noneFocused, accentHover));
        }

        /// <summary>
        ///     Tool window rendering records the real ImGui focused window and clears focus when no
        ///     tool window owns it.
        /// </summary>
        [NativeImGuiFact]
        public void ObserveToolWindowBounds_TracksFocusedImGuiWindow()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            Engine engine = new Engine();
            PrepareEngine(session, engine);
            EditorToolWindowManager manager = engine._spaceWork.ToolWindows;

            Vector2F center = default;
            void DrawProbe(bool focusWindow)
            {
                session.RenderWindow(() =>
                {
                    if (focusWindow)
                    {
                        ImGui.SetWindowFocus("SidebarFocusTrackProbe");
                    }

                    ImGui.SetNextWindowPos(new Vector2F(100f, 100f));
                    ImGui.SetNextWindowSize(new Vector2F(200f, 160f));
                    ImGui.Begin("SidebarFocusTrackProbe", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize |
                                                           ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoScrollbar);
                    EditorUi.ObserveToolWindowBounds(engine._spaceWork, EditorToolWindowId.Inspector);
                    center = ImGui.GetCursorScreenPos();
                    ImGui.End();
                });
            }

            DrawProbe(false);
            DrawProbe(true);
            DrawProbe(true);
            Assert.True(manager.IsFocused(EditorToolWindowId.Inspector));

            manager.BeginFocusFrame();
            session.RenderWindow(() =>
            {
                ImGui.SetNextWindowPos(new Vector2F(400f, 100f));
                ImGui.SetNextWindowSize(new Vector2F(200f, 160f));
                ImGui.Begin("OtherProbe", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize |
                                             ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoScrollbar);
                ImGui.End();
            });
            Assert.False(manager.IsFocused(EditorToolWindowId.Inspector));
        }

        /// <summary>
        /// Containses the color using the specified draw data
        /// </summary>
        /// <param name="drawData">The draw data</param>
        /// <param name="color">The color</param>
        /// <returns>The bool</returns>
        private static bool ContainsColor(ImDrawData drawData, uint color)
        {
            for (int i = 0; i < drawData.CmdListsCount; i++)
            {
                ImDrawListPtr list = drawData.CmdListsRange[i];
                ImVectorG<ImDrawVert> vertices = list.VtxBuffer;
                for (int v = 0; v < vertices.Size; v++)
                {
                    if (vertices[v].Col == color)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        ///     Hiding a tool window removes its sidebar button immediately; reopening from the
        ///     Window menu restores it.
        /// </summary>
        [NativeImGuiFact]
        public void SidebarButtons_HiddenToolWindowRemovedAndReopenedFromWindowMenu()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            Engine engine = new Engine();
            PrepareEngine(session, engine);
            TopMenuAction.SetSpaceWork(engine._spaceWork);

            ImDrawData before = session.RenderWindow(engine.DrawLeftSidebar);
            Assert.True(before.TotalVtxCount > 0);

            engine.HideSidebarToolWindow(EditorToolWindowId.Hierarchy);
            Assert.False(engine._spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Hierarchy));
            ImDrawData hidden = session.RenderWindow(engine.DrawLeftSidebar);
            Assert.True(hidden.Valid != 0);
            Assert.True(hidden.TotalVtxCount < before.TotalVtxCount);

            TopMenuAction.ExecuteMenuAction("Hierarchy");
            Assert.True(engine._spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Hierarchy));
            ImDrawData reopened = session.RenderWindow(engine.DrawLeftSidebar);
            Assert.True(reopened.TotalVtxCount > hidden.TotalVtxCount);
        }

        /// <summary>
        ///     The Window menu exposes an entry for every sidebar tool window, including Git and
        ///     Export windows that can be hidden from the sidebars.
        /// </summary>
        [Fact]
        public void WindowMenu_ListsEveryToolWindowToReopenHiddenWindows()
        {
            Alis.Core.Graphic.Platforms.AppMenuGroup window = null;
            foreach (Alis.Core.Graphic.Platforms.AppMenuGroup group in EditorMenuCatalog.BuildGroups())
            {
                if (group.Title == "Window")
                {
                    window = group;
                    break;
                }
            }

            Assert.NotNull(window);
            foreach (string action in new[]
                     {
                         "Hierarchy", "Project", "Inspector", "Node Graph", "Script Editor", "Extensions",
                         "Agents", "Assets", "Preview", "Console", "Audio Player", "Video Player", "Settings",
                         "Scene View", "Game View", "Runtime Metrics", "Changes", "History", "Export",
                         "Notifications"
                     })
            {
                Assert.Contains(window.Items, item => item.ActionId == action);
            }
        }

        /// <summary>Tool window names are derived from localized toolbar tooltips.</summary>
        [Fact]
        public void SidebarDisplayName_StripsShiftClickSuffix()
        {
            Assert.Equal("Hierarchy", Engine.GetSidebarDisplayName("Hierarchy (Shift+click to hide)"));
            Assert.Equal("Runtime Metrics", Engine.GetSidebarDisplayName("Runtime Metrics"));
            Assert.Equal(string.Empty, Engine.GetSidebarDisplayName(null));
        }

        /// <summary>Enabling names renders floating labels beside sidebar buttons.</summary>
        [NativeImGuiFact]
        public void SidebarToolWindowNames_RenderBesideButtons()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            Engine engine = new Engine();
            PrepareEngine(session, engine);
            engine._spaceWork.ToolWindows.ShowToolWindowNames = true;
            ImDrawData drawData = session.RenderWindow(engine.DrawLeftSidebar);
            Assert.True(drawData.Valid != 0);
            Assert.True(drawData.TotalVtxCount > 0);
        }
    }
}
