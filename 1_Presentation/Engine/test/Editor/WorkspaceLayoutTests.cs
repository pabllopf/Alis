using System;
using System.Collections.Generic;
using System.IO;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Entity;
using Alis.App.Engine.Windows;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test
{
    /// <summary>
    ///     Covers the Layout menu presets, project layout persistence, sidebar state restoration
    ///     and actual ImGui docking restore after reopening a project.
    /// </summary>
    public class WorkspaceLayoutTests
    {
        /// <summary>
        /// Renders the dock space frame using the specified session
        /// </summary>
        /// <param name="session">The session</param>
        /// <param name="afterDockSpace">The after dock space</param>
        private static void RenderDockSpaceFrame(NativeImGuiSession session, Action afterDockSpace = null)
        {
            session.RenderWindow(() =>
            {
                ImGui.SetNextWindowPos(new Vector2F(0, 0));
                ImGui.SetNextWindowSize(new Vector2F(1280, 720));
                ImGui.Begin("DockSpace Demo", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize |
                                               ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoCollapse |
                                               ImGuiWindowFlags.NoBringToFrontOnFocus |
                                               ImGuiWindowFlags.NoNavFocus);
                ImGui.DockSpace(ImGui.GetId("MyDockSpace"), new Vector2F(1280, 720));
                afterDockSpace?.Invoke();
                ImGui.End();
            });
        }

        /// <summary>
        /// Extracts the docking section using the specified ini
        /// </summary>
        /// <param name="ini">The ini</param>
        /// <returns>The string</returns>
        private static string ExtractDockingSection(string ini)
        {
            int index = ini.IndexOf("[Docking][Data]", StringComparison.Ordinal);
            return index >= 0 ? ini.Substring(index) : string.Empty;
        }

        /// <summary>
        /// Tests that layout menu exposes unity order labels and parsing
        /// </summary>
        [Fact]
        public void LayoutMenu_ExposesUnityOrderLabelsAndParsing()
        {
            Assert.Equal(new[]
            {
                EditorWorkspaceLayout.TwoByThree,
                EditorWorkspaceLayout.FourSplit,
                EditorWorkspaceLayout.Default,
                EditorWorkspaceLayout.Tall,
                EditorWorkspaceLayout.Wide
            }, EditorWorkspaceLayouts.MenuOrder);
            Assert.Equal("2 by 3", EditorWorkspaceLayouts.GetLabelKey(EditorWorkspaceLayout.TwoByThree));
            Assert.Equal("4 Split", EditorWorkspaceLayouts.GetLabelKey(EditorWorkspaceLayout.FourSplit));
            Assert.Equal("Default", EditorWorkspaceLayouts.GetLabelKey(EditorWorkspaceLayout.Default));
            Assert.Equal("Tall", EditorWorkspaceLayouts.GetLabelKey(EditorWorkspaceLayout.Tall));
            Assert.Equal("Wide", EditorWorkspaceLayouts.GetLabelKey(EditorWorkspaceLayout.Wide));
            Assert.True(EditorWorkspaceLayouts.TryParse("2x3", out EditorWorkspaceLayout parsed));
            Assert.Equal(EditorWorkspaceLayout.TwoByThree, parsed);
            Assert.True(EditorWorkspaceLayouts.TryParse("4-split", out parsed));
            Assert.Equal(EditorWorkspaceLayout.FourSplit, parsed);
            Assert.True(EditorWorkspaceLayouts.TryParse("WIDE", out parsed));
            Assert.Equal(EditorWorkspaceLayout.Wide, parsed);
            Assert.False(EditorWorkspaceLayouts.TryParse("not-a-layout", out _));
        }

        /// <summary>
        /// Tests that project layout codec round trips ini and sidebar state
        /// </summary>
        [Fact]
        public void ProjectLayoutCodec_RoundTripsIniAndSidebarState()
        {
            ProjectLayoutSettings settings = new ProjectLayoutSettings
            {
                ActiveLayout = nameof(EditorWorkspaceLayout.Tall),
                ImGuiSettings = "[Window][###SceneWindow]\nPos=1,2\n\n[Docking][Data]\nDockSpace\n",
                ToolWindows = new EditorToolWindowLayoutState
                {
                    ShowToolWindowNames = true,
                    LeftTop = {nameof(EditorToolWindowId.Hierarchy), nameof(EditorToolWindowId.Project)},
                    LeftBottom = {nameof(EditorToolWindowId.Console)},
                    RightTop = {nameof(EditorToolWindowId.Inspector)},
                    RightBottom = {nameof(EditorToolWindowId.Metrics)},
                    Hidden = {nameof(EditorToolWindowId.Export)},
                    SidebarHidden = {nameof(EditorToolWindowId.Preview)}
                }
            };

            string json = ProjectLayoutCodec.Serialize(settings);
            Assert.Contains("\"activeLayout\": \"Tall\"", json);
            Assert.Contains("\\n", json);
            Assert.True(ProjectLayoutCodec.TryDeserialize(json, out ProjectLayoutSettings restored, out string error), error);
            Assert.Equal("Tall", restored.ActiveLayout);
            Assert.Equal(settings.ImGuiSettings, restored.ImGuiSettings);
            Assert.True(restored.ToolWindows.ShowToolWindowNames);
            Assert.Equal(settings.ToolWindows.LeftTop, restored.ToolWindows.LeftTop);
            Assert.Equal(settings.ToolWindows.LeftBottom, restored.ToolWindows.LeftBottom);
            Assert.Equal(settings.ToolWindows.RightTop, restored.ToolWindows.RightTop);
            Assert.Equal(settings.ToolWindows.RightBottom, restored.ToolWindows.RightBottom);
            Assert.Equal(settings.ToolWindows.Hidden, restored.ToolWindows.Hidden);
            Assert.Equal(settings.ToolWindows.SidebarHidden, restored.ToolWindows.SidebarHidden);

            Assert.False(ProjectLayoutCodec.TryDeserialize(string.Empty, out _, out _));
            Assert.False(ProjectLayoutCodec.TryDeserialize("[]", out _, out _));
            Assert.False(ProjectLayoutCodec.TryDeserialize("{bad", out _, out _));
            Assert.False(ProjectLayoutCodec.TryDeserialize("{\"schemaVersion\":99}", out _, out _));
        }

        /// <summary>
        /// Tests that project layout store persists layout per project
        /// </summary>
        [Fact]
        public void ProjectLayoutStore_PersistsLayoutPerProject()
        {
            string rootA = CreateTempProject();
            string rootB = CreateTempProject();
            try
            {
                ProjectLayoutSettings settings = new ProjectLayoutSettings
                {
                    ActiveLayout = nameof(EditorWorkspaceLayout.Wide),
                    ImGuiSettings = "[Docking][Data]\nDockSpace ID=1\n",
                    ToolWindows = new EditorToolWindowLayoutState
                    {
                        LeftTop = {nameof(EditorToolWindowId.Assets)},
                        Hidden = {nameof(EditorToolWindowId.Metrics)}
                    }
                };
                Assert.True(ProjectLayoutStore.Save(rootA, settings, out string saveError), saveError);
                Assert.True(File.Exists(ProjectLayoutStore.GetSettingsPath(rootA)));
                Assert.True(ProjectLayoutStore.TryLoad(rootA, out ProjectLayoutSettings loaded, out string loadError), loadError);
                Assert.Equal(nameof(EditorWorkspaceLayout.Wide), loaded.ActiveLayout);
                Assert.Equal(settings.ImGuiSettings, loaded.ImGuiSettings);
                Assert.Equal(new[] {nameof(EditorToolWindowId.Assets)}, loaded.ToolWindows.LeftTop);

                Assert.False(ProjectLayoutStore.TryLoad(rootB, out _, out _));
                ProjectLayoutSettings fallback = ProjectLayoutStore.Load(rootB);
                Assert.Equal(nameof(EditorWorkspaceLayout.Default), fallback.ActiveLayout);
            }
            finally
            {
                DeleteTempProject(rootA);
                DeleteTempProject(rootB);
            }
        }

        /// <summary>
        /// Tests that tool window manager restores captured sidebar state and layout requests
        /// </summary>
        [Fact]
        public void ToolWindowManager_RestoresCapturedSidebarStateAndLayoutRequests()
        {
            EditorToolWindowManager manager = new EditorToolWindowManager();
            manager.ShowToolWindowNames = true;
            manager.MoveToolWindow(EditorToolWindowId.Inspector, EditorToolWindowSidebar.Left, 0);
            manager.MoveToolWindow(EditorToolWindowId.Project, EditorToolWindowSidebar.Right, 0);
            manager.Hide(EditorToolWindowId.Export);
            EditorToolWindowLayoutState state = manager.CaptureLayoutState();
            Assert.True(state.ShowToolWindowNames);
            Assert.Contains(nameof(EditorToolWindowId.Export), state.Hidden);

            manager.ResetToStartupDefaults();
            Assert.False(manager.ShowToolWindowNames);
            Assert.Equal(EditorToolWindowSidebar.Right, manager.GetSidebar(EditorToolWindowId.Inspector));
            Assert.False(manager.IsVisible(EditorToolWindowId.Export));

            manager.ApplyLayoutState(state);
            Assert.True(manager.ShowToolWindowNames);
            Assert.Equal(EditorToolWindowSidebar.Left, manager.GetSidebar(EditorToolWindowId.Inspector));
            Assert.Equal(EditorToolWindowId.Inspector, manager.GetSidebarItems(EditorToolWindowSidebar.Left)[0]);
            Assert.Equal(EditorToolWindowSidebar.Right, manager.GetSidebar(EditorToolWindowId.Project));
            Assert.Equal(EditorToolWindowId.Project, manager.GetSidebarItems(EditorToolWindowSidebar.Right)[0]);
            Assert.False(manager.IsVisible(EditorToolWindowId.Export));

            manager.RequestLayout(EditorWorkspaceLayout.Tall);
            Assert.True(manager.ConsumeLayoutRequest(out EditorWorkspaceLayout consumed));
            Assert.Equal(EditorWorkspaceLayout.Tall, consumed);
            Assert.Equal(EditorWorkspaceLayout.Tall, manager.ActiveLayout);
            Assert.True(manager.IsVisible(EditorToolWindowId.Export));

            manager.MoveToolWindow(EditorToolWindowId.Inspector, EditorToolWindowSidebar.Right, 0);
            manager.RequestResetLayout();
            Assert.True(manager.ConsumeResetLayoutRequest());
            Assert.Equal(EditorWorkspaceLayout.Default, manager.ActiveLayout);
            Assert.Equal(EditorToolWindowId.Hierarchy, manager.GetSidebarItems(EditorToolWindowSidebar.Left)[0]);
            Assert.Equal(EditorToolWindowId.Notifications, manager.GetSidebarItems(EditorToolWindowSidebar.Right)[0]);
        }

        /// <summary>
        /// Builds the workspace layout all presets create distinct dock trees
        /// </summary>
        [NativeImGuiFact]
        public void BuildWorkspaceLayout_AllPresetsCreateDistinctDockTrees()
        {
            Dictionary<EditorWorkspaceLayout, string> dockingSections = new Dictionary<EditorWorkspaceLayout, string>();
            foreach (EditorWorkspaceLayout layout in Enum.GetValues<EditorWorkspaceLayout>())
            {
                using NativeImGuiSession session = NativeImGuiSession.Create(true);
                SpaceWork scaffold = session.CreateSpaceWorkWithFonts();
                Engine engine = new Engine(HostMode.Editor);
                engine._spaceWork.Viewport = scaffold.Viewport;
                engine._spaceWork.FontLoaded16Solid = scaffold.FontLoaded16Solid;

                RenderDockSpaceFrame(session, () => engine.BuildWorkspaceLayout(layout));
                RenderDockSpaceFrame(session);
                string ini = ImGui.SaveIniSettingsToMemory();
                string docking = ExtractDockingSection(ini);
                Assert.False(string.IsNullOrEmpty(docking), layout + " did not produce docking data.");
                Assert.Contains("DockNode", docking);
                Assert.Equal(layout, engine._spaceWork.ToolWindows.ActiveLayout);
                dockingSections[layout] = docking;
            }

            Assert.Equal(5, new HashSet<string>(dockingSections.Values).Count);
        }

        /// <summary>
        /// Saveds the project layout restores docked window after reopen
        /// </summary>
        [NativeImGuiFact]
        public void SavedProjectLayout_RestoresDockedWindowAfterReopen()
        {
            string root = CreateTempProject();
            try
            {
                using (NativeImGuiSession session = NativeImGuiSession.Create(true))
                {
                    SpaceWork scaffold = session.CreateSpaceWorkWithFonts();
                    Engine engine = new Engine(HostMode.Editor);
                    engine._spaceWork.Viewport = scaffold.Viewport;
                    engine._spaceWork.FontLoaded16Solid = scaffold.FontLoaded16Solid;
                    engine._spaceWork.Project = new Project("Layout Project", root,
                        "Local", "now", "0.8.6");
                    engine._spaceWork.ToolWindows.Hide(EditorToolWindowId.Metrics);
                    engine.EnsureProjectLayoutLoaded();
                    RenderDockSpaceFrame(session, () =>
                    {
                        ImGui.Begin(SceneWindow.NameWindow);
                        ImGui.End();
                        engine.BuildWorkspaceLayout(EditorWorkspaceLayout.Tall);
                        engine.MarkLayoutReady();
                    });
                    RenderDockSpaceFrame(session);
                    engine.SaveCurrentProjectLayout(root);
                }

                Assert.True(ProjectLayoutStore.TryLoad(root, out ProjectLayoutSettings saved, out string error), error);
                Assert.Equal(nameof(EditorWorkspaceLayout.Tall), saved.ActiveLayout);
                Assert.Contains("[Docking][Data]", saved.ImGuiSettings);
                Assert.Contains(nameof(EditorToolWindowId.Metrics), saved.ToolWindows.Hidden);

                using (NativeImGuiSession reopened = NativeImGuiSession.Create(true))
                {
                    SpaceWork scaffold = reopened.CreateSpaceWorkWithFonts();
                    Engine engine = new Engine(HostMode.Editor);
                    engine._spaceWork.Viewport = scaffold.Viewport;
                    engine._spaceWork.FontLoaded16Solid = scaffold.FontLoaded16Solid;
                    engine._spaceWork.Project = new Project("Layout Project", root,
                        "Local", "now", "0.8.6");
                    engine.EnsureProjectLayoutLoaded();
                    Assert.True(engine.IsInit);
                    Assert.Equal(EditorWorkspaceLayout.Tall, engine._spaceWork.ToolWindows.ActiveLayout);
                    Assert.False(engine._spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Metrics));

                    bool sceneDocked = false;
                    RenderDockSpaceFrame(reopened, () =>
                    {
                        ImGui.Begin(SceneWindow.NameWindow);
                        sceneDocked = ImGui.IsWindowDocked();
                        ImGui.End();
                    });
                    Assert.True(sceneDocked);
                }
            }
            finally
            {
                DeleteTempProject(root);
            }
        }

        /// <summary>
        /// Creates the temp project
        /// </summary>
        /// <returns>The root</returns>
        private static string CreateTempProject()
        {
            string root = Path.Combine(Path.GetTempPath(), "AlisWorkspaceLayoutTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            return root;
        }

        /// <summary>
        /// Deletes the temp project using the specified root
        /// </summary>
        /// <param name="root">The root</param>
        private static void DeleteTempProject(string root)
        {
            try
            {
                if (!string.IsNullOrEmpty(root) && Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
            catch
            {
                // Best-effort cleanup.
            }
        }
    }
}
