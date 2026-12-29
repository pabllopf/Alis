using System;
using System.Collections.Generic;
using System.IO;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Menus;
using Alis.Core.Graphic.Platforms;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test
{
    /// <summary>
    ///     Tests for the expanded application menus, native menu helpers and visible app icons.
    /// </summary>
    public class MenusAndIconsTests
    {
        /// <summary>
        /// Finds the repository root
        /// </summary>
        /// <returns>The directory</returns>
        private static string FindRepositoryRoot()
        {
            string directory = AppContext.BaseDirectory;
            while (!string.IsNullOrEmpty(directory) && !File.Exists(Path.Combine(directory, "alis.slnx")))
            {
                directory = Directory.GetParent(directory)?.FullName;
            }

            return directory;
        }

        /// <summary>
        /// Tests that editor menu catalog contains expanded groups and registered actions
        /// </summary>
        [Fact]
        public void EditorMenuCatalog_ContainsExpandedGroupsAndRegisteredActions()
        {
            List<AppMenuGroup> groups = EditorMenuCatalog.BuildGroups();
            string[] expectedGroups = {"Alis", "File", "Edit", "View", "Assets", "GameObject", "Component", "Tools", "Window", "Help"};
            for (int i = 0; i < expectedGroups.Length; i++)
            {
                Assert.Contains(groups, group => group.Title == expectedGroups[i]);
            }

            HashSet<string> registered = new HashSet<string>(TopMenuAction.GetRegisteredActions(), StringComparer.Ordinal);
            int commandCount = 0;
            foreach (AppMenuGroup group in groups)
            {
                foreach (AppMenuItem item in group.Items)
                {
                    if (item.Separator)
                    {
                        continue;
                    }

                    commandCount++;
                    Assert.False(string.IsNullOrWhiteSpace(item.ActionId), $"Missing action for {group.Title}/{item.Label}");
                    if (!item.ActionId.StartsWith("language:", StringComparison.OrdinalIgnoreCase))
                    {
                        Assert.Contains(item.ActionId, registered);
                    }
                }
            }

            Assert.True(commandCount >= 90, $"Expected expanded menus, found {commandCount} commands.");
            Assert.Contains(groups, group => group.Title == "View" && group.Items.Exists(item => item.ActionId == "Toggle Grid"));
            Assert.Contains(groups, group => group.Title == "Tools" && group.Items.Exists(item => item.ActionId == "Open Node Graph Editor"));
            Assert.Contains(groups, group => group.Title == "Window" && group.Items.Exists(item => item.ActionId == "Node Graph"));
            Assert.Contains(groups, group => group.Title == "Help" && group.Items.Exists(item => item.ActionId == "Report Bug"));
        }

        /// <summary>
        /// Tests that editor menu actions execute real editor operations
        /// </summary>
        [Fact]
        public void EditorMenuActions_ExecuteRealEditorOperations()
        {
            SpaceWork spaceWork = new SpaceWork();
            TopMenuAction.SetSpaceWork(spaceWork);
            try
            {
                bool grid = spaceWork.Editor.ShowGrid;
                TopMenuAction.ExecuteMenuAction("Toggle Grid");
                Assert.Equal(!grid, spaceWork.Editor.ShowGrid);
                bool snap = spaceWork.Editor.SnapEnabled;
                TopMenuAction.ExecuteMenuAction("Toggle Snap");
                Assert.NotEqual(snap, spaceWork.Editor.SnapEnabled);
                TopMenuAction.ExecuteMenuAction("Toggle Snap");
                Assert.Equal(snap, spaceWork.Editor.SnapEnabled);

                TopMenuAction.ExecuteMenuAction("Play");
                Assert.True(spaceWork.Editor.IsPlaying);
                TopMenuAction.ExecuteMenuAction("Pause");
                Assert.True(spaceWork.Editor.IsPaused);
                TopMenuAction.ExecuteMenuAction("Stop");
                Assert.True(spaceWork.Editor.IsPlaying);
                Assert.True(spaceWork.Editor.IsPaused);
                spaceWork.Editor.Stop();
                Assert.False(spaceWork.Editor.IsPlaying);

                int count = spaceWork.Editor.Scene.Objects.Count;
                TopMenuAction.ExecuteMenuAction("Create Empty");
                Assert.Equal(count + 1, spaceWork.Editor.Scene.Objects.Count);
                TopMenuAction.ExecuteMenuAction("Undo");
                Assert.Equal(count, spaceWork.Editor.Scene.Objects.Count);

                TopMenuAction.ExecuteMenuAction("Node Graph");
                TopMenuAction.ExecuteMenuAction("Console");
                TopMenuAction.ExecuteMenuAction("Open Settings");
                TopMenuAction.ExecuteMenuAction("Reset Layout");
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.NodeGraph));
            }
            finally
            {
                TopMenuAction.SetSpaceWork(null);
            }
        }

        /// <summary>
        /// Tests that native app menu parses mac shortcuts for key equivalents
        /// </summary>
        [Fact]
        public void NativeAppMenu_ParsesMacShortcutsForKeyEquivalents()
        {
            Assert.True(NativeAppMenu.TryParseShortcut("Cmd+Shift+S", out ulong modifiers, out string key));
            Assert.Equal("s", key);
            Assert.True((modifiers & NativeAppMenu.CommandModifier) != 0);
            Assert.True((modifiers & NativeAppMenu.ShiftModifier) != 0);

            Assert.True(NativeAppMenu.TryParseShortcut("Cmd+Alt+H", out modifiers, out key));
            Assert.Equal("h", key);
            Assert.True((modifiers & NativeAppMenu.OptionModifier) != 0);

            Assert.True(NativeAppMenu.TryParseShortcut("Cmd+Backspace", out modifiers, out key));
            Assert.Equal("\b", key);

            Assert.False(NativeAppMenu.TryParseShortcut(string.Empty, out _, out _));
        }

        /// <summary>
        /// Tests that engine app icon files are valid and bundled in project
        /// </summary>
        [Fact]
        public void Engine_AppIconFilesAreValidAndBundledInProject()
        {
            string root = FindRepositoryRoot();
            Assert.False(string.IsNullOrEmpty(root));

            string engineLogo = Path.Combine(root, "1_Presentation", "Engine", "src", "Assets", "Logo");
            AssertIconFile(Path.Combine(engineLogo, "Engine_app.png"), 0x89);
            AssertIconFile(Path.Combine(engineLogo, "Engine_app.ico"), 0x00);
            AssertIconFile(Path.Combine(engineLogo, "Engine_app.icns"), (byte) 'i');
            AssertBmp25x(Path.Combine(engineLogo, "Engine_app_256.bmp"));
            AssertIconFile(Path.Combine(engineLogo, "logo.png"), 0x89);
            AssertIconFile(Path.Combine(engineLogo, "logo.ico"), 0x00);
            AssertIconFile(Path.Combine(engineLogo, "logo.icns"), (byte) 'i');
            AssertBmp25x(Path.Combine(engineLogo, "logo_256.bmp"));

            string infoPlist = File.ReadAllText(Path.Combine(engineLogo, "Info.plist"));
            Assert.Contains("logo.icns", infoPlist);
            Assert.Contains("CFBundleName", infoPlist);
            Assert.Contains("NSHighResolutionCapable", infoPlist);
            Assert.Contains("Alis.App.Engine", infoPlist);

            string engineProject = File.ReadAllText(Path.Combine(root, "1_Presentation", "Engine", "src", "Alis.App.Engine.csproj"));
            Assert.Contains("ApplicationIcon", engineProject);
            Assert.Contains("Engine_app.ico", engineProject);
            Assert.DoesNotContain("Alis.App.Hub", engineProject);
        }

        /// <summary>
        /// Asserts the icon file using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <param name="expectedFirstByte">The expected first byte</param>
        private static void AssertIconFile(string path, byte expectedFirstByte)
        {
            Assert.True(File.Exists(path), $"Missing icon file: {path}");
            byte[] bytes = File.ReadAllBytes(path);
            Assert.True(bytes.Length > 16, $"Icon file too small: {path}");
            Assert.Equal(expectedFirstByte, bytes[0]);
        }

        /// <summary>
        /// Asserts the bmp 25x using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        private static void AssertBmp25x(string path)
        {
            Assert.True(File.Exists(path), $"Missing icon file: {path}");
            byte[] bytes = File.ReadAllBytes(path);
            Assert.True(bytes.Length > 54);
            Assert.Equal((byte) 'B', bytes[0]);
            Assert.Equal((byte) 'M', bytes[1]);
            int width = BitConverter.ToInt32(bytes, 18);
            int height = BitConverter.ToInt32(bytes, 22);
            Assert.Equal(256, width);
            Assert.Equal(256, Math.Abs(height));
        }
    }
}
