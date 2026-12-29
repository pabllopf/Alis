using System;
using System.IO;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Entity;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Editor
{
    /// <summary>
    ///     Verifies that sidebar buttons follow tool windows when they are docked into another
    ///     region (for example bottom-right) while preserving manual sidebar ordering otherwise.
    /// </summary>
    public class SidebarPlacementSyncTests
    {
        /// <summary>
        ///     Observed dock quadrants move sidebar buttons to the matching side and section, but
        ///     unchanged regions do not override a manual sidebar drag.
        /// </summary>
        [Fact]
        public void EditorToolWindowManager_ObserveWindowBounds_SyncsSidebarPlacement()
        {
            EditorToolWindowManager manager = new EditorToolWindowManager();
            manager.SetDockAreaBounds(new Vector2F(40f, 56f), new Vector2F(1800f, 900f));

            manager.ObserveWindowBounds(EditorToolWindowId.Preview,
                new Vector2F(1420f, 660f), new Vector2F(360f, 240f), true);
            Assert.Equal(EditorToolWindowSidebar.Right, manager.GetSidebar(EditorToolWindowId.Preview));
            Assert.Equal(EditorToolWindowSection.Bottom,
                manager.GetSidebarSection(EditorToolWindowId.Preview));
            Assert.Contains(EditorToolWindowId.Preview,
                manager.GetSidebarItems(EditorToolWindowSidebar.Right, EditorToolWindowSection.Bottom));

            // A manual sidebar move survives later frames while the window stays in the same quadrant.
            manager.MoveToolWindowToSection(EditorToolWindowId.Preview, EditorToolWindowSidebar.Left,
                EditorToolWindowSection.Top);
            manager.ObserveWindowBounds(EditorToolWindowId.Preview,
                new Vector2F(1440f, 680f), new Vector2F(340f, 220f), true);
            Assert.Equal(EditorToolWindowSidebar.Left, manager.GetSidebar(EditorToolWindowId.Preview));
            Assert.Equal(EditorToolWindowSection.Top,
                manager.GetSidebarSection(EditorToolWindowId.Preview));

            // Moving the window to another quadrant updates the button again.
            manager.ObserveWindowBounds(EditorToolWindowId.Preview,
                new Vector2F(80f, 80f), new Vector2F(320f, 220f), true);
            Assert.Equal(EditorToolWindowSidebar.Left, manager.GetSidebar(EditorToolWindowId.Preview));
            Assert.Equal(EditorToolWindowSection.Top,
                manager.GetSidebarSection(EditorToolWindowId.Preview));

            // Floating windows do not rewrite the sidebar placement.
            manager.ObserveWindowBounds(EditorToolWindowId.Preview,
                new Vector2F(1500f, 700f), new Vector2F(320f, 220f), false);
            Assert.Equal(EditorToolWindowSidebar.Left, manager.GetSidebar(EditorToolWindowId.Preview));
            Assert.Equal(EditorToolWindowSection.Top,
                manager.GetSidebarSection(EditorToolWindowId.Preview));
        }

        /// <summary>
        ///     Real tool windows docked into the 4 Split layout update their sidebar buttons to the
        ///     side and top/bottom section matching those dock regions.
        /// </summary>
        [NativeImGuiFact]
        public void DockedToolWindows_SyncSidebarButtonsFromLayoutRegions()
        {
            string root = Path.Combine(Path.GetTempPath(), "AlisSidebarSync", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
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
                engine._spaceWork.Project = new Project("Sidebar Sync", root, "Local", "now", "1.0.0");
                engine._spaceWork.TopMenuMac.IsMacOsOverride = () => true;
                engine._spaceWork.TopMenuMac.NativeMenuInstalledOverride = () => true;
                engine._spaceWork.TopMenuMac.IsFullscreenOverride = () => false;

                // Create the windows first so DockBuilder can move their live dock settings, then
                // build the dock tree and render the windows into their new regions.
                session.RenderWindow(() => engine.RenderEditorDockHost(() =>
                {
                    engine._spaceWork.AudioPlayerWindow.Render();
                    engine._spaceWork.PreviewWindow.Render();
                }));
                session.RenderWindow(() => engine.RenderEditorDockHost(() =>
                    engine.BuildWorkspaceLayout(EditorWorkspaceLayout.FourSplit)));
                session.RenderWindow(() => engine.RenderEditorDockHost(() =>
                {
                    engine._spaceWork.AudioPlayerWindow.Render();
                    engine._spaceWork.PreviewWindow.Render();
                }));
                session.RenderWindow(() => engine.RenderEditorDockHost(() =>
                {
                    engine._spaceWork.AudioPlayerWindow.Render();
                    engine._spaceWork.PreviewWindow.Render();
                }));

                EditorToolWindowManager manager = engine._spaceWork.ToolWindows;
                // Audio Player lives in the bottom-right quadrant of the 4 Split preset.
                Assert.Equal(EditorToolWindowSidebar.Right,
                    manager.GetSidebar(EditorToolWindowId.AudioPlayer));
                Assert.Equal(EditorToolWindowSection.Bottom,
                    manager.GetSidebarSection(EditorToolWindowId.AudioPlayer));
                // Preview lives in the top-right quadrant of the 4 Split preset.
                Assert.Equal(EditorToolWindowSidebar.Right,
                    manager.GetSidebar(EditorToolWindowId.Preview));
                Assert.Equal(EditorToolWindowSection.Top,
                    manager.GetSidebarSection(EditorToolWindowId.Preview));
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }
    }
}
