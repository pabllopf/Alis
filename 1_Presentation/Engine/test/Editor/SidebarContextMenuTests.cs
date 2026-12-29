using System;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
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
