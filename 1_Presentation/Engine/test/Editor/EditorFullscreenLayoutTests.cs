using System;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Menus;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test.Editor
{
    /// <summary>
    ///     Regression coverage for macOS fullscreen and viewport-aware editor chrome geometry.
    /// </summary>
    public class EditorFullscreenLayoutTests
    {
        /// <summary>
        ///     The shared chrome layout keeps the dockspace and sidebars below the in-window top rows
        ///     and above the bottom status bar, including when the viewport work origin is offset.
        /// </summary>
        [Fact]
        public void EditorChromeLayout_FullscreenAndWindowed_StayInsideViewportWorkArea()
        {
            Vector2F workPos = new Vector2F(12f, 30f);
            Vector2F workSize = new Vector2F(1900f, 1040f);
            float topRows = 92f;
            float sidebar = 40f;

            EditorChromeLayout fullscreen = new EditorChromeLayout(workPos, workSize, false, topRows, sidebar);
            Assert.Equal(topRows, fullscreen.TopOffset);
            Assert.Equal(new Vector2F(52f, 122f), fullscreen.DockWindowPos);
            Assert.Equal(new Vector2F(1820f, 1040f - topRows - EditorTheme.StatusBarHeight -
                EditorChromeLayout.BottomGap), fullscreen.DockWindowSize);
            Assert.Equal(new Vector2F(12f, 122f), fullscreen.LeftSidebarPos);
            Assert.Equal(new Vector2F(12f + 1900f - 40f, 122f), fullscreen.RightSidebarPos);
            Assert.Equal(fullscreen.DockWindowPos.Y, fullscreen.LeftSidebarPos.Y, 3);
            Assert.Equal(fullscreen.DockWindowPos.Y + fullscreen.DockWindowSize.Y,
                fullscreen.StatusBarTop, 3);
            Assert.Equal(fullscreen.StatusBarTop,
                fullscreen.LeftSidebarPos.Y + fullscreen.SidebarSize.Y, 3);

            EditorChromeLayout native = new EditorChromeLayout(workPos, workSize, true,
                DockSpaceMenu.ControlBarHeight, sidebar);
            Assert.Equal(DockSpaceMenu.ControlBarHeight, native.TopOffset);
            Assert.Equal(new Vector2F(52f, 30f + DockSpaceMenu.ControlBarHeight), native.DockWindowPos);
            Assert.Equal(new Vector2F(12f, 30f + DockSpaceMenu.ControlBarHeight), native.LeftSidebarPos);
            Assert.Equal(native.DockWindowPos.Y, native.LeftSidebarPos.Y, 3);
            Assert.Equal(native.StatusBarTop,
                native.LeftSidebarPos.Y + native.SidebarSize.Y, 3);
        }

        /// <summary>
        ///     In macOS fullscreen the in-window control toolbar renders as a visible top row and the
        ///     dockspace host background starts below both rows instead of covering the toolbar.
        /// </summary>
        [NativeImGuiFact]
        public void RenderEditorDockHost_MacOsFullscreen_DoesNotCoverControlBar()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create(true);
            SpaceWork scaffold = session.CreateSpaceWorkWithFonts();
            Engine engine = new Engine(HostMode.Editor);
            engine._spaceWork.Viewport = scaffold.Viewport;
            engine._spaceWork.FontLoaded10Solid = scaffold.FontLoaded10Solid;
            engine._spaceWork.FontLoaded16Light = scaffold.FontLoaded16Light;
            engine._spaceWork.FontLoaded16Solid = scaffold.FontLoaded16Solid;
            engine._spaceWork.FontLoaded30Bold = scaffold.FontLoaded30Bold;
            engine._spaceWork.FontLoaded45Bold = scaffold.FontLoaded45Bold;
            engine._spaceWork.TopMenuMac.IsMacOsOverride = () => true;
            engine._spaceWork.TopMenuMac.NativeMenuInstalledOverride = () => true;
            engine._spaceWork.TopMenuMac.IsFullscreenOverride = () => true;

            ImDrawData drawData = session.RenderWindow(() => engine.RenderEditorDockHost(() => { }));

            Assert.True(drawData.Valid != 0);
            Assert.True(engine._spaceWork.TopMenu.MenuBarRenderedLastFrame);
            Assert.True(engine._spaceWork.DockSpaceMenu.ControlBarRenderedLastFrame);
            float topRows = engine._spaceWork.DockSpaceMenu.TopRowsHeight;
            float menuHeight = engine._spaceWork.TopMenu.LastMenuBarHeight;
            float controlHeight = engine._spaceWork.DockSpaceMenu.LastControlBarSize.Y;
            Vector2F workPos = EditorChromeLayout.GetWorkPos(engine._spaceWork.Viewport);
            Vector2F workSize = EditorChromeLayout.GetWorkSize(engine._spaceWork.Viewport);
            Assert.True(menuHeight >= 18f);
            Assert.True(menuHeight <= 26f);
            Assert.Equal(DockSpaceMenu.ControlBarHeight, controlHeight, 2);
            Assert.True(controlHeight <= 30f);
            Assert.True(topRows <= 56f);
            Assert.Equal(workPos, engine._spaceWork.TopMenu.LastMenuBarPos);
            Assert.Equal(workSize.X, engine._spaceWork.TopMenu.LastMenuBarSize.X, 2);
            Assert.Equal(workPos.Y + menuHeight,
                engine._spaceWork.DockSpaceMenu.LastControlBarPos.Y, 2);
            Assert.Equal(workSize.X, engine._spaceWork.DockSpaceMenu.LastControlBarSize.X, 2);
            Assert.Equal(menuHeight, engine._spaceWork.DockSpaceMenu.LastControlBarPos.Y, 2);
            Assert.True(engine._spaceWork.DockSpaceMenu.LastControlBarPos.Y +
                        engine._spaceWork.DockSpaceMenu.LastControlBarSize.Y <= topRows + 0.5f);

            bool foundControlBar = false;
            bool foundMenuBar = false;
            bool foundDockBackground = false;
            int controlBarLists = 0;
            int menuBarLists = 0;
            for (int i = 0; i < drawData.CmdListsCount; i++)
            {
                ImDrawListPtr list = drawData.CmdListsRange[i];
                string owner = list.OwnerName.ToString();
                ImVectorG<ImDrawVert> vertices = list.VtxBuffer;
                if (owner.Contains("EditorTopControlBar", StringComparison.Ordinal))
                {
                    foundControlBar = true;
                    controlBarLists++;
                    Assert.True(vertices.Size > 0);
                }
                else if (owner.Contains("EditorTopMenuBar", StringComparison.Ordinal))
                {
                    foundMenuBar = true;
                    menuBarLists++;
                    Assert.True(vertices.Size > 0);
                }
                else if (owner == "DockSpace Demo")
                {
                    foundDockBackground = true;
                    for (int v = 0; v < vertices.Size; v++)
                    {
                        float minY = vertices[v].Pos.Y;
                        Assert.True(minY >= topRows - 2f,
                            "DockSpace host background overlaps the top rows at y=" + minY);
                    }
                }
            }

            Assert.True(foundControlBar);
            Assert.True(foundMenuBar);
            Assert.True(foundDockBackground);
            Assert.Equal(1, controlBarLists);
            Assert.Equal(1, menuBarLists);
        }

        /// <summary>
        ///     Switching between native macOS windowed mode and in-window fullscreen rebuilds chrome
        ///     geometry without leaving the control bar hidden or stale.
        /// </summary>
        [NativeImGuiFact]
        public void RenderEditorDockHost_NativeWindowedAndFullscreen_RebuildChromeGeometry()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create(true);
            SpaceWork scaffold = session.CreateSpaceWorkWithFonts();
            Engine engine = new Engine(HostMode.Editor);
            engine._spaceWork.Viewport = scaffold.Viewport;
            engine._spaceWork.FontLoaded16Solid = scaffold.FontLoaded16Solid;
            engine._spaceWork.TopMenuMac.IsMacOsOverride = () => true;
            engine._spaceWork.TopMenuMac.NativeMenuInstalledOverride = () => true;
            engine._spaceWork.TopMenuMac.IsFullscreenOverride = () => false;

            session.RenderWindow(() => engine.RenderEditorDockHost(() => { }));
            Assert.True(engine._spaceWork.TopMenuMac.UseNativeMacMenuLayout);
            Assert.False(engine._spaceWork.DockSpaceMenu.UsesTwoRowTopBar);
            Assert.True(engine._spaceWork.DockSpaceMenu.ControlBarRenderedLastFrame);
            Assert.Equal(0f, engine._spaceWork.DockSpaceMenu.LastControlBarPos.Y, 2);
            Assert.Equal(DockSpaceMenu.ControlBarHeight,
                engine._spaceWork.DockSpaceMenu.LastControlBarSize.Y, 2);
            Assert.Equal(EditorChromeLayout.GetWorkSize(engine._spaceWork.Viewport).X,
                engine._spaceWork.DockSpaceMenu.LastControlBarSize.X, 2);
            Assert.Equal(DockSpaceMenu.ControlBarHeight,
                engine._spaceWork.DockSpaceMenu.LastControlBarPos.Y +
                engine._spaceWork.DockSpaceMenu.LastControlBarSize.Y, 2);

            engine._spaceWork.TopMenuMac.IsFullscreenOverride = () => true;
            ImDrawData fullscreen = session.RenderWindow(() => engine.RenderEditorDockHost(() => { }));
            Assert.True(fullscreen.Valid != 0);
            Assert.False(engine._spaceWork.TopMenuMac.UseNativeMacMenuLayout);
            Assert.True(engine._spaceWork.DockSpaceMenu.UsesTwoRowTopBar);
            Assert.True(engine._spaceWork.DockSpaceMenu.ControlBarRenderedLastFrame);
            Assert.Equal(engine._spaceWork.TopMenu.LastMenuBarHeight,
                engine._spaceWork.DockSpaceMenu.LastControlBarPos.Y, 2);

            engine._spaceWork.TopMenuMac.IsFullscreenOverride = () => false;
            session.RenderWindow(() => engine.RenderEditorDockHost(() => { }));
            Assert.True(engine._spaceWork.TopMenuMac.UseNativeMacMenuLayout);
            Assert.True(engine._spaceWork.DockSpaceMenu.ControlBarRenderedLastFrame);
            Assert.Equal(0f, engine._spaceWork.DockSpaceMenu.LastControlBarPos.Y, 2);
        }
    }
}
