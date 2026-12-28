using System;
using System.Collections.Generic;
using System.IO;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Entity;
using Alis.App.Engine.Export;
using Alis.App.Engine.Extensions;
using Alis.App.Engine.Menus;
using Alis.App.Engine.Windows;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Platforms;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test.Extensions
{
    /// <summary>Tests for the optional extension catalog, project settings, UI and export flags.</summary>
    public class ExtensionsTests
    {
        /// <summary>
        /// Finds the root
        /// </summary>
        /// <returns>The directory</returns>
        private static string FindRoot()
        {
            string directory = AppContext.BaseDirectory;
            while (!string.IsNullOrEmpty(directory) && !File.Exists(Path.Combine(directory, "alis.slnx")))
            {
                directory = Directory.GetParent(directory)?.FullName;
            }

            return directory;
        }

        /// <summary>
        /// Tests that catalog covers every repository extension project and core rules
        /// </summary>
        [Fact]
        public void Catalog_CoversEveryRepositoryExtensionProjectAndCoreRules()
        {
            string root = FindRoot();
            Assert.False(string.IsNullOrEmpty(root));
            HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> projectPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (EngineExtensionDefinition definition in EngineExtensionCatalog.All)
            {
                Assert.True(ids.Add(definition.Id), "Duplicate extension id: " + definition.Id);
                Assert.False(string.IsNullOrWhiteSpace(definition.DisplayName));
                Assert.False(string.IsNullOrWhiteSpace(definition.Description));
                Assert.False(string.IsNullOrWhiteSpace(definition.AssemblyName));
                projectPaths.Add(definition.ProjectPath);
                Assert.True(File.Exists(Path.Combine(root, definition.ProjectPath)),
                    "Missing extension project: " + definition.ProjectPath);
                if (!definition.Required)
                {
                    Assert.False(string.IsNullOrWhiteSpace(definition.MsBuildProperty),
                        "Optional extension lacks MSBuild property: " + definition.Id);
                }
            }

            string extensionRoot = Path.Combine(root, "1_Presentation", "Extension");
            foreach (string project in Directory.GetFiles(extensionRoot, "*.csproj", SearchOption.AllDirectories))
            {
                string relative = Path.GetRelativePath(root, project).Replace('\\', '/');
                if (!relative.Contains("/src/", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                Assert.Contains(relative, projectPaths);
            }

            EngineExtensionDefinition required = EngineExtensionCatalog.Find("graphics.ui");
            Assert.NotNull(required);
            Assert.True(required.Required);
            Assert.Contains("graphics.ui", EngineExtensionCatalog.GetDefaultEnabledIds());
            Assert.DoesNotContain("network", EngineExtensionCatalog.GetDefaultEnabledIds());
        }

        /// <summary>
        /// Tests that build properties reflect selection and force required extensions
        /// </summary>
        [Fact]
        public void BuildProperties_ReflectSelectionAndForceRequiredExtensions()
        {
            ProjectExtensionSettings settings = ProjectExtensionSettings.CreateDefault();
            settings.SetEnabled("media.ffmpeg", false);
            settings.SetEnabled("network", true);
            settings.SetEnabled("graphics.ui", false);
            Dictionary<string, string> properties = EngineExtensionCatalog.BuildMsBuildProperties(settings.EnabledIds);
            Assert.Equal("false", properties["AlisExtensionMediaFFmpeg"]);
            Assert.Equal("true", properties["AlisExtensionNetwork"]);
            Assert.Equal("false", properties["AlisExtensionPaymentStripe"]);
            Assert.True(settings.IsEnabled("graphics.ui"));
            Assert.Contains("graphics.ui", settings.EnabledIds);

            List<string> args = EngineExtensionCatalog.BuildMsBuildArguments(settings.EnabledIds);
            Assert.Contains("-p:AlisExtensionMediaFFmpeg=false", args);
            Assert.Contains("-p:AlisExtensionNetwork=true", args);

            ProjectExtensionSettings defaults = settings.Clone();
            defaults.DisableOptional();
            Assert.Single(defaults.EnabledIds);
            Assert.Equal("graphics.ui", defaults.EnabledIds[0]);
            defaults.EnableAll();
            Assert.Equal(EngineExtensionCatalog.All.Count, defaults.EnabledIds.Count);
            defaults.ResetToDefaults();
            Assert.Equal(EngineExtensionCatalog.GetDefaultEnabledIds().Count, defaults.EnabledIds.Count);
        }

        /// <summary>
        /// Tests that project store saves loads validates and supports browser storage
        /// </summary>
        [Fact]
        public void ProjectStore_SavesLoadsValidatesAndSupportsBrowserStorage()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis-ext-store-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                ProjectExtensionSettings defaults = ProjectExtensionStore.Load(root);
                Assert.True(defaults.IsEnabled("graphics.opengl"));
                Assert.False(defaults.IsEnabled("network"));
                Assert.True(ProjectExtensionStore.SetEnabled(root, "network", true, out string error), error);
                Assert.True(ProjectExtensionStore.SetEnabled(root, "media.ffmpeg", false, out error), error);
                Assert.False(ProjectExtensionStore.SetEnabled(root, "graphics.ui", false, out error));

                string path = ProjectExtensionStore.GetSettingsPath(root);
                Assert.True(File.Exists(path));
                string json = File.ReadAllText(path);
                Assert.Contains("\"schemaVersion\": 1", json);
                Assert.Contains("\"network\"", json);
                Assert.DoesNotContain("\"media.ffmpeg\"", json);

                ProjectExtensionSettings loaded = ProjectExtensionStore.Load(root);
                Assert.True(loaded.IsEnabled("network"));
                Assert.False(loaded.IsEnabled("media.ffmpeg"));
                Assert.True(loaded.IsEnabled("graphics.ui"));
                Assert.Equal(EngineExtensionCatalog.GetDefaultEnabledIds().Count + 1 - 1, loaded.EnabledIds.Count);

                File.WriteAllText(path, "{ broken");
                ProjectExtensionSettings fallback = ProjectExtensionStore.Load(root);
                Assert.True(fallback.IsEnabled("graphics.opengl"));
                Assert.False(ProjectExtensionCodec.TryDeserialize("{\"schemaVersion\":99}",
                    out _, out _));

                Dictionary<string, string> browser = new Dictionary<string, string>(StringComparer.Ordinal);
                Engine2DPlatform.SetBrowserOverride(
                    () => true,
                    key => browser.TryGetValue(key, out string value) ? value : null,
                    (key, value) => { browser[key] = value; return true; },
                    key => browser.Remove(key),
                    prefix => new List<string>(browser.Keys).ToArray());
                try
                {
                    Assert.True(ProjectExtensionStore.SetEnabled("/alis/project-a", "thread", true, out error), error);
                    ProjectExtensionSettings browserLoaded = ProjectExtensionStore.Load("/alis/project-a");
                    Assert.True(browserLoaded.IsEnabled("thread"));
                    Assert.False(ProjectExtensionStore.Load("/alis/project-b").IsEnabled("thread"));
                }
                finally
                {
                    Engine2DPlatform.ResetOverrides();
                }
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        /// <summary>
        /// Tests that export arguments include project extension switches
        /// </summary>
        [Fact]
        public void ExportArguments_IncludeProjectExtensionSwitches()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis-ext-export-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                ProjectExtensionSettings settings = ProjectExtensionSettings.CreateDefault();
                settings.SetEnabled("media.ffmpeg", false);
                settings.SetEnabled("network", true);
                Assert.True(ProjectExtensionStore.Save(root, settings, out string error), error);

                ProjectExtensionSettings loaded = ProjectExtensionStore.Load(root);
                EngineExportTarget target = EngineExportService.FindTarget("windows-x64");
                Assert.NotNull(target);
                List<string> args = EngineExportService.BuildPublishArguments(
                    Path.Combine(root, "Alis.App.Engine.csproj"), target, Path.Combine(root, "publish"), false,
                    "Release", loaded.EnabledIds);
                Assert.Contains("-p:AlisExtensionMediaFFmpeg=false", args);
                Assert.Contains("-p:AlisExtensionNetwork=true", args);
                Assert.Contains("-p:AlisExtensionPaymentStripe=false", args);
                Assert.Contains("-p:AlisExtensionUpdater=true", args);
                Assert.Contains("-p:PublishAot=false", args);

                List<string> legacy = EngineExportService.BuildPublishArguments(
                    Path.Combine(root, "Alis.App.Engine.csproj"), target, Path.Combine(root, "publish"), false);
                Assert.DoesNotContain(legacy, arg => arg.StartsWith("-p:AlisExtension", StringComparison.Ordinal));
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        /// <summary>
        /// Tests that extensions window toggles all reset and persists selection
        /// </summary>
        [Fact]
        public void ExtensionsWindow_TogglesAllResetAndPersistsSelection()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis-ext-window-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                SpaceWork spaceWork = new SpaceWork
                {
                    Project = new Project("Extensions Test", root, "Local", "now", "1.0.0")
                };
                ExtensionsWindow window = new ExtensionsWindow(spaceWork);
                window.Reload();
                Assert.True(window.IsEnabled("graphics.opengl"));
                Assert.False(window.IsEnabled("network"));
                Assert.False(window.SetEnabled("graphics.ui", false));
                Assert.True(window.HasError);

                Assert.True(window.SetEnabled("network", true));
                Assert.True(window.IsEnabled("network"));
                Assert.True(ProjectExtensionStore.Load(root).IsEnabled("network"));

                Assert.True(window.DisableOptional());
                Assert.Equal(1, window.EnabledCount);
                Assert.Equal("graphics.ui", window.Settings.EnabledIds[0]);

                Assert.True(window.EnableAll());
                Assert.Equal(EngineExtensionCatalog.All.Count, window.EnabledCount);

                Assert.True(window.ResetToDefaults());
                Assert.True(window.IsEnabled("graphics.opengl"));
                Assert.False(window.IsEnabled("network"));
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        /// <summary>
        /// Extensionses the window renders and menus open it with sidebar entry
        /// </summary>
        [NativeImGuiFact]
        public void ExtensionsWindow_RendersAndMenusOpenItWithSidebarEntry()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis-ext-ui-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                using NativeImGuiSession session = NativeImGuiSession.Create();
                SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
                spaceWork.Project = new Project("Extensions UI", root, "Local", "now", "1.0.0");
                ExtensionsWindow window = new ExtensionsWindow(spaceWork);
                ImDrawData drawData = session.RenderWindow(window.Render);
                Assert.True(drawData.Valid != 0);
                Assert.True(drawData.TotalVtxCount > 0);

                IReadOnlyList<EditorToolWindowId> right = spaceWork.ToolWindows.GetSidebarItems(EditorToolWindowSidebar.Right);
                Assert.Contains(EditorToolWindowId.Extensions, right);
                Assert.False(string.IsNullOrEmpty(Engine.GetSidebarIcon(EditorToolWindowId.Extensions)));

                TopMenuAction.SetSpaceWork(spaceWork);
                spaceWork.ToolWindows.Hide(EditorToolWindowId.Extensions);
                TopMenuAction.ExecuteMenuAction("Extensions...");
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Extensions));
                spaceWork.ToolWindows.Hide(EditorToolWindowId.Extensions);
                TopMenuAction.ExecuteMenuAction("Plugins...");
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Extensions));

                List<AppMenuGroup> groups = EditorMenuCatalog.BuildGroups();
                Assert.Contains(groups, group => group.Title == "Tools" &&
                                                 group.Items.Exists(item => item.ActionId == "Extensions..."));
                Assert.Contains(groups, group => group.Title == "Window" &&
                                                 group.Items.Exists(item => item.ActionId == "Extensions"));
            }
            finally
            {
                TopMenuAction.SetSpaceWork(null);
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }
    }
}
