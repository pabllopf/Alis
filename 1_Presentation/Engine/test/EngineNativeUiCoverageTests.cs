// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:EngineNativeUiCoverageTests.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Entity;
using Alis.App.Engine.Demos;
using Alis.App.Engine.Menus;
using Alis.App.Engine.Windows;
using Alis.App.Engine.Windows.Settings;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Graphic.Platforms;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test
{
    /// <summary>
    ///     Executes Engine UI rendering code against a real headless ImGui context.
    /// </summary>
    public class EngineNativeUiCoverageTests
    {
        /// <summary>
        ///     Creates a temporary project directory with an Assets tree containing files, subfolders and a leaf folder.
        /// </summary>
        /// <returns>The temporary project root path.</returns>
        private static string CreateTemporaryProject()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis-engine-tests-" + Guid.NewGuid().ToString("N"));
            string assets = Path.Combine(root, "Assets");
            string textures = Path.Combine(assets, "Textures");
            string icons = Path.Combine(textures, "Icons");

            Directory.CreateDirectory(icons);
            File.WriteAllText(Path.Combine(assets, "image.png"), "png");
            File.WriteAllText(Path.Combine(assets, "script.cs"), "class Sample { }");
            File.WriteAllText(Path.Combine(assets, "unknown.xyz"), "data");
            File.WriteAllText(Path.Combine(assets, "ignored.meta"), "meta");
            File.WriteAllText(Path.Combine(textures, "detail.txt"), "text");

            return root;
        }

        /// <summary>
        ///     Deletes a temporary project directory created by <see cref="CreateTemporaryProject" />.
        /// </summary>
        /// <param name="root">The project root path.</param>
        private static void DeleteTemporaryProject(string root)
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        ///     Rendering the top menu bar produces draw commands with a balanced style stack.
        /// </summary>
        [NativeImGuiFact]
        public void TopMenu_Render_WithFramedContext_RendersMenuBarContent()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWork();
            TopMenu menu = new TopMenu(spaceWork);

            ImDrawData drawData = session.RenderWindow(menu.Render);

            Assert.True(drawData.Valid != 0);
            Assert.True(drawData.TotalVtxCount > 0);
        }

        /// <summary>
        ///     The dock space top bar renders only the centered play, stop and reset controls.
        /// </summary>
        [NativeImGuiFact]
        public void DockSpaceMenu_Update_RendersCompactPlaybackBar()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWork();
            DockSpaceMenu menu = new DockSpaceMenu(spaceWork);

            ImDrawData drawData = session.RenderWindow(() =>
            {
                ImGui.Begin("DockSpace Demo");
                menu.Update();
                ImGui.End();
            });

            Assert.True(drawData.Valid != 0);
            Assert.True(drawData.TotalVtxCount > 0);
        }

        /// <summary>
        ///     Play, stop/pause and reset playback buttons render with state colors in every mode.
        /// </summary>
        [NativeImGuiFact]
        public void DockSpaceMenu_PlaybackButtons_RenderInStoppedPlayingAndPausedStates()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWork();
            DockSpaceMenu menu = new DockSpaceMenu(spaceWork);

            ImDrawData RenderMenu()
            {
                return session.RenderWindow(() =>
                {
                    ImGui.Begin("DockSpace Demo");
                    menu.Update();
                    ImGui.End();
                });
            }

            ImDrawData stopped = RenderMenu();
            Assert.True(stopped.Valid != 0);
            Assert.True(stopped.TotalVtxCount > 0);

            spaceWork.Editor.Play();
            ImDrawData playing = RenderMenu();
            Assert.True(playing.Valid != 0);
            Assert.True(playing.TotalVtxCount > 0);
            Assert.True(spaceWork.Editor.IsPlaying);
            Assert.False(spaceWork.Editor.IsPaused);

            spaceWork.Editor.StopAtCurrentFrame();
            ImDrawData paused = RenderMenu();
            Assert.True(paused.Valid != 0);
            Assert.True(paused.TotalVtxCount > 0);
            Assert.True(spaceWork.Editor.IsPlaying);
            Assert.True(spaceWork.Editor.IsPaused);

            spaceWork.Editor.ResetPlay();
            ImDrawData reset = RenderMenu();
            Assert.True(reset.Valid != 0);
            Assert.True(reset.TotalVtxCount > 0);
            Assert.False(spaceWork.Editor.IsPlaying);
        }

        /// <summary>
        ///     In-window menus use two rows (application menu row and play/build toolbar row), while
        ///     native macOS windowed mode keeps only the single control bar.
        /// </summary>
        [NativeImGuiFact]
        public void DockSpaceMenu_InWindowMenuLayout_UsesTwoRows()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            spaceWork.TopMenuMac.IsMacOsOverride = () => true;
            spaceWork.TopMenuMac.NativeMenuInstalledOverride = () => true;
            spaceWork.TopMenuMac.IsFullscreenOverride = () => true;
            DockSpaceMenu menu = new DockSpaceMenu(spaceWork);

            ImDrawData fullscreenData = session.RenderWindow(() =>
            {
                ImGui.Begin("DockSpace Demo");
                menu.Update();
                ImGui.End();
            });

            Assert.True(menu.UsesTwoRowTopBar);
            Assert.True(menu.ControlBarRenderedLastFrame);
            Assert.True(spaceWork.TopMenu.MenuBarRenderedLastFrame);
            Assert.True(DockSpaceMenu.ControlBarHeight >= 24f);
            Assert.True(DockSpaceMenu.ControlBarHeight <= 30f);
            Assert.True(spaceWork.TopMenu.LastMenuBarHeight >= 18f);
            Assert.True(spaceWork.TopMenu.LastMenuBarHeight <= 26f);
            Assert.True(menu.TopRowsHeight >= DockSpaceMenu.ControlBarHeight +
                spaceWork.TopMenu.LastMenuBarHeight - 0.01f);
            Assert.True(menu.TopRowsHeight <= 56f);
            Assert.Equal(spaceWork.TopMenu.LastMenuBarHeight, menu.LastControlBarPos.Y, 2);
            Assert.True(fullscreenData.Valid != 0);
            Assert.True(fullscreenData.TotalVtxCount > 0);

            spaceWork.TopMenuMac.IsFullscreenOverride = () => false;
            ImDrawData nativeData = session.RenderWindow(() =>
            {
                ImGui.Begin("DockSpace Demo");
                menu.Update();
                ImGui.End();
            });

            Assert.False(menu.UsesTwoRowTopBar);
            Assert.True(menu.ControlBarRenderedLastFrame);
            Assert.Equal(0f, menu.LastControlBarPos.Y, 2);
            Assert.Equal(DockSpaceMenu.ControlBarHeight, menu.LastControlBarSize.Y, 2);
            Assert.True(nativeData.Valid != 0);
            Assert.True(nativeData.TotalVtxCount > 0);
        }

        /// <summary>
        ///     Search Everywhere renders the tab strip, results list, preview pane and footer actions.
        /// </summary>
        [NativeImGuiFact]
        public void SearchEverywhere_Render_WithOpenAction_ProducesDrawData()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            TopMenuAction.SetSpaceWork(spaceWork);
            TopMenuAction.ExecuteMenuAction("Search");

            ImDrawData drawData = session.RenderWindow(() =>
            {
                ImGui.Begin("SearchHost");
                TopMenuAction.RenderModals();
                ImGui.End();
            });

            Assert.True(drawData.Valid != 0);
            Assert.True(drawData.TotalVtxCount > 0);
        }

        /// <summary>
        ///     Search Everywhere filters menu actions, classes, files and symbols by query and tab.
        /// </summary>
        [NativeImGuiFact]
        public void SearchEverywhere_FiltersMenuActionsAndSymbols()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            TestEditorScenes.LoadSampleScene(spaceWork.Editor);
            TopMenuAction.SetSpaceWork(spaceWork);
            string objectName = spaceWork.Editor.Scene.Objects[0].Name;
            TopMenuAction.ExecuteMenuAction("Search");
            SearchEverywherePopup.SetQueryForTests("Play", 4);
            session.RenderWindow(() =>
            {
                ImGui.Begin("SearchHost");
                TopMenuAction.RenderModals();
                ImGui.End();
            });
            Assert.True(SearchEverywherePopup.VisibleResultCount > 0);

            SearchEverywherePopup.Open();
            SearchEverywherePopup.SetQueryForTests(objectName, 3);
            session.RenderWindow(() =>
            {
                ImGui.Begin("SearchHost");
                TopMenuAction.RenderModals();
                ImGui.End();
            });
            Assert.True(SearchEverywherePopup.VisibleResultCount > 0);
            Assert.Equal(objectName, SearchEverywherePopup.FirstResultTitle);
        }

        /// <summary>
        ///     Initializing the top menu wires the space work into the shared menu action dispatcher.
        /// </summary>
        [Fact]
        public void TopMenu_Initialize_WhenCloseActionExecutes_MarksSpaceWorkAsRunning()
        {
            SpaceWork spaceWork = new SpaceWork();
            spaceWork.IsRunning = false;
            TopMenu menu = new TopMenu(spaceWork);

            menu.Initialize();
            TopMenuAction.ExecuteMenuAction("Close");

            Assert.True(spaceWork.IsRunning);
        }

        /// <summary>
        ///     Rendering the bottom menu produces draw commands and uses the space work viewport.
        /// </summary>
        [NativeImGuiFact]
        public void BottomMenu_Render_WithFramedContext_RendersMenuContent()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWork();
            BottomMenu menu = new BottomMenu(spaceWork);

            ImDrawData drawData = session.RenderWindow(menu.Render);

            Assert.True(drawData.Valid != 0);
            Assert.True(drawData.TotalVtxCount > 0);
        }

        /// <summary>
        ///     The console window renders every categorized log line and produces draw commands.
        /// </summary>
        [NativeImGuiFact]
        public void ConsoleWindow_Render_WithCategorizedLogLines_RendersConsoleOutput()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            ConsoleWindow window = new ConsoleWindow(spaceWork);
            Console.WriteLine("Trace: detailed step");
            Console.WriteLine("Info: informational entry");
            Console.WriteLine("Log: log entry");
            Console.WriteLine("Warning: caution entry");
            Console.WriteLine("Error: failure entry");
            Console.WriteLine("Exception: thrown error");
            Console.WriteLine("plain entry");

            ImDrawData drawData = session.RenderWindow(window.Render);

            Assert.True(drawData.Valid != 0);
            Assert.True(drawData.TotalVtxCount > 0);
        }

        /// <summary>
        ///     Disposing the console window releases its writer and is idempotent.
        /// </summary>
        [NativeImGuiFact]
        public void ConsoleWindow_Dispose_WhenCalledTwice_DoesNotThrow()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWork();
            ConsoleWindow window = new ConsoleWindow(spaceWork);

            Exception exception = Record.Exception(() =>
            {
                window.Dispose();
                window.Dispose();
            });

            Assert.Null(exception);
        }

        /// <summary>
        ///     Disposing the console window asynchronously releases its writer.
        /// </summary>
        [NativeImGuiFact]
        public async Task ConsoleWindow_DisposeAsync_WhenCalled_ReleasesWriter()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWork();
            ConsoleWindow window = new ConsoleWindow(spaceWork);

            ValueTask disposeTask = window.DisposeAsync();

            Assert.True(disposeTask.IsCompletedSuccessfully);
            await disposeTask;
        }

        /// <summary>
        ///     The audio player window renders its controls while playing.
        /// </summary>
        [NativeImGuiFact]
        public void AudioPlayerWindow_Render_WithFramedContext_RendersPlayerControls()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWork();
            AudioPlayerWindow window = new AudioPlayerWindow(spaceWork);

            ImDrawData drawData = session.RenderWindow(window.Render);

            Assert.True(drawData.Valid != 0);
            Assert.True(drawData.TotalVtxCount > 0);
        }

        /// <summary>
        ///     The inspector window renders an empty frame for its named window.
        /// </summary>
        [NativeImGuiFact]
        public void InspectorWindow_Render_WithFramedContext_RendersWindow()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWork();
            InspectorWindow window = new InspectorWindow(spaceWork);

            ImDrawData drawData = session.RenderWindow(window.Render);

            Assert.True(drawData.Valid != 0);
            Assert.True(drawData.TotalVtxCount > 0);
        }

        /// <summary>
        ///     The project window renders an empty frame for its named window.
        /// </summary>
        [NativeImGuiFact]
        public void ProjectWindow_Render_WithFramedContext_RendersWindow()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWork();
            ProjectWindow window = new ProjectWindow(spaceWork);

            ImDrawData drawData = session.RenderWindow(window.Render);

            Assert.True(drawData.Valid != 0);
            Assert.True(drawData.TotalVtxCount > 0);
        }

        /// <summary>
        ///     The scene window renders an empty frame for its named window.
        /// </summary>
        [NativeImGuiFact]
        public void SceneWindow_Render_WithFramedContext_RendersWindow()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWork();
            SceneWindow window = new SceneWindow(spaceWork);

            ImDrawData drawData = session.RenderWindow(window.Render);

            Assert.True(drawData.Valid != 0);
            Assert.True(drawData.TotalVtxCount > 0);
        }

        /// <summary>
        ///     The solution window renders an empty frame for its named window.
        /// </summary>
        [NativeImGuiFact]
        public void SolutionWindow_Render_WithFramedContext_RendersWindow()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWork();
            SolutionWindow window = new SolutionWindow(spaceWork);

            ImDrawData drawData = session.RenderWindow(window.Render);

            Assert.True(drawData.Valid != 0);
            Assert.True(drawData.TotalVtxCount > 0);
        }

        /// <summary>
        ///     The settings window renders an empty frame for its named window.
        /// </summary>
        [NativeImGuiFact]
        public void SettingsWindow_Render_WithFramedContext_RendersWindow()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWork();
            SettingsWindow window = new SettingsWindow(spaceWork);

            ImDrawData drawData = session.RenderWindow(window.Render);

            Assert.True(drawData.Valid != 0);
            Assert.True(drawData.TotalVtxCount > 0);
        }

        /// <summary>
        ///     Every settings category renders with the modern sidebar/content layout.
        /// </summary>
        [NativeImGuiFact]
        public void SettingsWindow_Render_AllCategories_ProduceDrawData()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            SettingsWindow window = new SettingsWindow(spaceWork);
            for (int category = 0; category < SettingsWindow.CategoryCount; category++)
            {
                window.SelectCategory(category);
                Assert.Equal(category, window.ActiveCategory);
                ImDrawData drawData = session.RenderWindow(window.Render);
                Assert.True(drawData.Valid != 0);
                Assert.True(drawData.TotalVtxCount > 0);
            }
        }

        /// <summary>
        ///     The assets window renders a real project tree on its first visible frame and leaves
        ///     the default column sizing state.
        /// </summary>
        [NativeImGuiFact]
        public void AssetsWindow_Render_WithProjectTree_RendersFoldersAndFiles()
        {
            string projectRoot = CreateTemporaryProject();
            try
            {
                using NativeImGuiSession session = NativeImGuiSession.Create();
                SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
                spaceWork.Project = new Project("Assets Project", projectRoot, "CONNECTED", "now", "1.0.0");
                AssetsWindow window = new AssetsWindow(spaceWork);

                ImDrawData drawData = session.RenderWindow(window.Render);

                Assert.True(drawData.Valid != 0);
                Assert.True(drawData.TotalVtxCount > 0);
                Assert.False(window.IsDefaultSize);
            }
            finally
            {
                DeleteTemporaryProject(projectRoot);
            }
        }

        /// <summary>
        ///     The Save menu action writes the current ImGui settings file to the application directory.
        /// </summary>
        [NativeImGuiFact]
        public void TopMenuAction_ExecuteMenuActionSave_WithActiveContext_WritesSettingsFile()
        {
            string settingsPath = AppDomain.CurrentDomain.BaseDirectory + "settings.ini";
            if (File.Exists(settingsPath))
            {
                File.Delete(settingsPath);
            }

            try
            {
                using NativeImGuiSession session = NativeImGuiSession.Create();
                TopMenuAction.SetSpaceWork(null);

                TopMenuAction.ExecuteMenuAction("Save");

                Assert.True(File.Exists(settingsPath));
                Assert.NotEqual(0, new FileInfo(settingsPath).Length);
            }
            finally
            {
                if (File.Exists(settingsPath))
                {
                    File.Delete(settingsPath);
                }
            }
        }

        /// <summary>
        ///     Running the whole space work render pass draws all demos and public windows inside one frame.
        /// </summary>
        [NativeImGuiFact(requiresExtras: true)]
        public void SpaceWork_OnRender_WithFramedContext_RendersDemosAndWindows()
        {
            string projectRoot = CreateTemporaryProject();
            try
            {
                using NativeImGuiSession session = NativeImGuiSession.Create();
                SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
                spaceWork.Project = new Project("Render Project", projectRoot, "CONNECTED", "now", "1.0.0");

                ImDrawData drawData;

                session.BeginFrame();
                spaceWork.OnRender(1.0f);
                drawData = session.RenderFrame();

                Assert.True(drawData.Valid != 0);
                Assert.True(drawData.TotalVtxCount > 0);
            }
            finally
            {
                DeleteTemporaryProject(projectRoot);
            }
        }

        /// <summary>
        ///     Starting play mode during the render pass must focus the Game window instead of Metrics.
        /// </summary>
        [NativeImGuiFact(requiresExtras: true)]
        public void SpaceWork_OnRender_WhenPlayStarts_FocusesGameWindow()
        {
            string projectRoot = CreateTemporaryProject();
            try
            {
                using NativeImGuiSession session = NativeImGuiSession.Create();
                SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
                spaceWork.Project = new Project("Render Project", projectRoot, "CONNECTED", "now", "1.0.0");
                spaceWork.ToolWindows.Hide(EditorToolWindowId.Game);
                spaceWork.Editor.Play();

                session.BeginFrame();
                spaceWork.OnRender(1.0f);
                session.RenderFrame();

                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Game));
                Assert.False(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Metrics));
            }
            finally
            {
                DeleteTemporaryProject(projectRoot);
            }
        }

        /// <summary>
        ///     Initializing and starting the space work invokes every subsystem lifecycle hook.
        /// </summary>
        [Fact]
        public void SpaceWork_OnInitAndOnStart_WithSubsystems_KeepsDefaultState()
        {
            SpaceWork spaceWork = new SpaceWork();
            int initialFps = spaceWork.Fps;

            spaceWork.OnInit();
            spaceWork.OnStart();

            Assert.Equal(initialFps, spaceWork.Fps);
            Assert.True(spaceWork.IsRunning);
        }

        /// <summary>
        ///     The engine constructor initializes default frame bookkeeping values.
        /// </summary>
        [Fact]
        public void Engine_Constructor_InitializesDefaultState()
        {
            Engine engine = new Engine();

            Assert.False(engine.IsInit);
            Assert.Equal(0, engine.FrameCounter);
        }

        /// <summary>
        ///     Every demo starts closed and only opens from Window → Demos menu actions.
        /// </summary>
        [Fact]
        public void Demos_DefaultClosedAndWindowMenuExposesDemosSection()
        {
            SpaceWork spaceWork = new SpaceWork();
            SpaceWork previous = null;
            try
            {
                Assert.NotNull(spaceWork.Demos);
                Assert.False(spaceWork.Demos.IsAnyOpen);
                Assert.False(spaceWork.IconDemo.IsOpen);
                Assert.False(spaceWork.ImGuiDemo.IsOpen);
                Assert.False(spaceWork.ImPlotDemo.IsOpen);
                Assert.False(spaceWork.ImNodeDemo.IsOpen);
                Assert.False(spaceWork.ImGuizmoDemo.IsOpen);

                List<AppMenuGroup> groups = EditorMenuCatalog.BuildGroups();
                AppMenuGroup window = Assert.Single(groups, group => group.Title == "Window");
                AppMenuItem demos = Assert.Single(window.Items, item => item.ActionId == "Demos");
                Assert.True(demos.HasChildren);
                Assert.Contains(demos.Children, item => item.ActionId == "Open Icon Demo");
                Assert.Contains(demos.Children, item => item.ActionId == "Open Dear ImGui Demo");
                Assert.Contains(demos.Children, item => item.ActionId == "Open ImPlot Demo");
                Assert.Contains(demos.Children, item => item.ActionId == "Open Node Editor Demo");
                Assert.Contains(demos.Children, item => item.ActionId == "Open ImGuizmo Demo");
                Assert.Contains(demos.Children, item => item.ActionId == "Close All Demos");

                TopMenuAction.SetSpaceWork(spaceWork);
                TopMenuAction.ExecuteMenuAction("Open Icon Demo");
                Assert.True(spaceWork.Demos.IsOpen(DemoWindowId.IconDemo));
                TopMenuAction.ExecuteMenuAction("Open Dear ImGui Demo");
                Assert.True(spaceWork.Demos.IsOpen(DemoWindowId.ImGuiDemo));
                TopMenuAction.ExecuteMenuAction("Open ImPlot Demo");
                Assert.True(spaceWork.Demos.IsOpen(DemoWindowId.ImPlotDemo));
                TopMenuAction.ExecuteMenuAction("Open Node Editor Demo");
                Assert.True(spaceWork.Demos.IsOpen(DemoWindowId.NodeEditorDemo));
                TopMenuAction.ExecuteMenuAction("Open ImGuizmo Demo");
                Assert.True(spaceWork.Demos.IsOpen(DemoWindowId.ImGuizmoDemo));
                TopMenuAction.ExecuteMenuAction("Close All Demos");
                Assert.False(spaceWork.Demos.IsAnyOpen);

                TopMenuAction.ExecuteMenuAction("Open Icon Demo");
                TopMenuAction.ExecuteMenuAction("Reset Layout");
                Assert.False(spaceWork.Demos.IsAnyOpen);
            }
            finally
            {
                TopMenuAction.SetSpaceWork(previous);
            }
        }

        /// <summary>
        ///     Every opened demo Run method renders inside a framed ImGui context.
        /// </summary>
        [NativeImGuiFact(true)]
        public void Demos_Run_WithFramedContext_ShouldRenderWithoutThrowing()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            session.BeginFrame();

            IconDemo icon = new IconDemo();
            icon.Open();
            icon.Run();
            ImGuiDemo imGui = new ImGuiDemo();
            imGui.Open();
            imGui.Run();
            ImGuizmoDemo guizmo = new ImGuizmoDemo();
            guizmo.Open();
            guizmo.Run();
            ImNodeDemo node = new ImNodeDemo();
            node.Open();
            node.Run();
            ImPlotDemo plot = new ImPlotDemo();
            plot.Open();
            plot.Run();

            ImDrawData drawData = session.RenderFrame();
            Assert.True(drawData.Valid != 0);
        }
    }
}
