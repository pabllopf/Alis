using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Xml.Linq;
using Xunit;

namespace Alis.App.Engine.Test
{
    /// <summary>Validates implementation tracker evidence paths and architecture dependency boundaries.</summary>
    public class PlanProgressTests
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
        /// Tests that tracker references existing evidence and honest statuses
        /// </summary>
        [Fact]
        public void Tracker_ReferencesExistingEvidenceAndHonestStatuses()
        {
            string root = FindRoot();
            Assert.False(string.IsNullOrEmpty(root));
            using JsonDocument tracker = JsonDocument.Parse(
                File.ReadAllText(Path.Combine(root, "docs", "implementation", "alis2d-tracker.json")));
            JsonElement rootElement = tracker.RootElement;
            Assert.Equal(1, rootElement.GetProperty("schemaVersion").GetInt32());
            Assert.True(rootElement.GetProperty("items").GetArrayLength() >= 40);
            Assert.True(File.Exists(Path.Combine(root, "docs", "implementation", "alis2d-progress.md")));
            string engine2D = Path.Combine(root, "1_Presentation", "Engine", "src", "Engine2D");
            Assert.True(Directory.Exists(engine2D));
            foreach (string moved in new[]
                     {
                         "SceneDocument.cs", "SceneRuntime.cs", "SceneInputActions.cs", "SceneSaveSystem.cs",
                         "ScenePrefabs.cs", "SceneTilemaps.cs", "SceneAnimationTimeline.cs", "SceneNavigation.cs",
                         "SceneVfx.cs", "SceneVectorGeometry.cs", "SceneUi.cs", "SceneSkeleton.cs",
                         "SceneValidation.cs", "EngineCli.cs", "SoftwareSceneRenderer.cs",
                         "SceneAssetPipeline.cs", "SceneAssetCodecs.cs"
                     })
            {
                Assert.True(File.Exists(Path.Combine(engine2D, moved)), "Missing Engine2D module file: " + moved);
                Assert.False(File.Exists(Path.Combine(root, "1_Presentation", "Engine", "src", "Editor", moved)),
                    "Generic engine file still in editor app: " + moved);
            }

            HashSet<string> allowedStatuses = new HashSet<string>
            {
                "DONE", "PARTIAL", "MISSING", "BLOCKED", "DEFERRED", "PLANNED"
            };
            HashSet<string> ids = new HashSet<string>();
            foreach (JsonElement item in rootElement.GetProperty("items").EnumerateArray())
            {
                string id = item.GetProperty("id").GetString();
                string status = item.GetProperty("status").GetString();
                Assert.False(string.IsNullOrWhiteSpace(id));
                Assert.True(ids.Add(id), "Duplicate tracker id " + id);
                Assert.Contains(status, allowedStatuses);
                Assert.False(string.IsNullOrWhiteSpace(item.GetProperty("evidence").GetString()));
                if (item.TryGetProperty("tests", out JsonElement tests))
                {
                    foreach (JsonElement test in tests.EnumerateArray())
                    {
                        string relative = test.GetString();
                        Assert.True(File.Exists(Path.Combine(root, relative)),
                            "Tracker test evidence missing: " + relative);
                    }
                }
            }

            Assert.Contains("CMP-06", ids);
            Assert.Contains("PFB-01/02/03/05/06/07", ids);
            Assert.Contains("TIL-01..08", ids);
            Assert.Contains("DAT-03/04/05/06", ids);
            Assert.Contains("VFX-01/02/05/10", ids);
            Assert.Contains("UIX-01..07/09", ids);
            Assert.Contains("RIG-04/05/06", ids);
            Assert.Contains("AST-02/03/04/05/08/09/10", ids);
            Assert.Contains("ASSET-CODECS", ids);

            // Deferred/excluded features must not be reported as done.
            foreach (JsonElement item in rootElement.GetProperty("items").EnumerateArray())
            {
                string id = item.GetProperty("id").GetString();
                string status = item.GetProperty("status").GetString();
                if (id == "VFX-08" || id == "H5 RIG-09/VFX-08/VFX-09")
                {
                    Assert.NotEqual("DONE", status);
                }
            }
        }

        /// <summary>
        /// Tests that architecture runtime libraries do not reference editor projects or dynamic code loading
        /// </summary>
        [Fact]
        public void Architecture_RuntimeLibrariesDoNotReferenceEditorProjectsOrDynamicCodeLoading()
        {
            string root = FindRoot();
            string[] runtimeRoots =
            {
                Path.Combine(root, "3_Structuration"), Path.Combine(root, "4_Operation"),
                Path.Combine(root, "6_Ideation")
            };
            foreach (string runtimeRoot in runtimeRoots)
            {
                foreach (string project in Directory.GetFiles(runtimeRoot, "*.csproj", SearchOption.AllDirectories))
                {
                    string text = File.ReadAllText(project);
                    XDocument document = XDocument.Parse(text);
                    foreach (XElement element in document.Descendants())
                    {
                        if (!string.Equals(element.Name.LocalName, "ProjectReference", StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        string include = element.Attribute("Include")?.Value ?? string.Empty;
                        Assert.DoesNotContain("Alis.App.Engine", include, StringComparison.OrdinalIgnoreCase);
                        Assert.DoesNotContain("Alis.App.Hub", include, StringComparison.OrdinalIgnoreCase);
                        Assert.DoesNotContain("Alis.Extension.Graphic.Ui", include, StringComparison.OrdinalIgnoreCase);
                    }
                }
            }

            bool scanned = false;
            foreach (string sourceDir in new[]
                     {
                         Path.Combine(root, "1_Presentation", "Engine", "src", "Editor"),
                         Path.Combine(root, "4_Operation", "Graphic", "src")
                     })
            {
                foreach (string file in Directory.GetFiles(sourceDir, "*.cs", SearchOption.AllDirectories))
                {
                    scanned = true;
                    string text = File.ReadAllText(file);
                    Assert.DoesNotContain("Assembly.Load", text, StringComparison.Ordinal);
                    Assert.DoesNotContain("Reflection.Emit", text, StringComparison.Ordinal);
                    Assert.DoesNotContain("BinaryFormatter", text, StringComparison.Ordinal);
                }
            }

            Assert.True(scanned);
            string engineProject = File.ReadAllText(Path.Combine(root, "1_Presentation", "Engine", "src", "Alis.App.Engine.csproj"));
            Assert.DoesNotContain("Alis.App.Hub.csproj", engineProject, StringComparison.OrdinalIgnoreCase);
            Assert.False(File.Exists(Path.Combine(root, "1_Presentation", "Hub", "src", "Alis.App.Hub.csproj")),
                "The legacy standalone Hub project must stay removed after unifying Hub and Engine.");
            string alisProject = File.ReadAllText(Path.Combine(root, "2_Application", "Alis", "src", "Alis.csproj"));
            Assert.DoesNotContain("Alis.App.Engine", alisProject, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Alis.App.Hub", alisProject, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Alis.Extension.Graphic.Ui", alisProject, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Tests that debug builds cannot be published and show build indicator
        /// </summary>
        [Fact]
        public void DebugBuilds_CannotBePublishedAndShowBuildIndicator()
        {
            string root = FindRoot();
            foreach (string relative in new[]
                     {
                         Path.Combine("1_Presentation", "Engine", "src", "Alis.App.Engine.csproj")
                     })
            {
                string project = File.ReadAllText(Path.Combine(root, relative));
                Assert.Contains("RejectDebugPublish", project);
                Assert.Contains("ALIS001", project);
                Assert.Contains("BeforeTargets=\"Publish;Pack\"", project);
            }

            string engine = File.ReadAllText(Path.Combine(root, "1_Presentation", "Engine", "src", "Engine.cs"));
            Assert.Contains("EngineBuildInfo.DecorateTitle", engine);
            Assert.DoesNotContain("DrawDebugBuildWatermark", engine);
            Assert.Contains("EngineDiagnostics", engine);
            Assert.Contains("HostMode.Hub", engine);
            string hubWindow = File.ReadAllText(
                Path.Combine(root, "1_Presentation", "Engine", "src", "Hub", "HubWindow.cs"));
            Assert.Contains("EditorMenuCatalog.BuildGroups", hubWindow);
            Assert.Contains("TopMenuAction.ExecuteMenuAction", hubWindow);
            string program = File.ReadAllText(Path.Combine(root, "1_Presentation", "Engine", "src", "Program.cs"));
            Assert.Contains("--hub", program);
            Assert.Contains("--editor", program);
            string settings = File.ReadAllText(
                Path.Combine(root, "1_Presentation", "Engine", "src", "Windows", "Settings", "SettingsWindow.cs"));
            Assert.Contains("Diagnostics and traces", settings);
            Assert.Contains("TraceLevel", settings);
        }

        /// <summary>
        /// Tests that graphics and audio configuration is modular optimized and exposed in settings
        /// </summary>
        [Fact]
        public void GraphicsAndAudioConfiguration_IsModularOptimizedAndExposedInSettings()
        {
            string root = FindRoot();
            string[] requiredFiles =
            {
                Path.Combine("4_Operation", "Graphic", "src", "Backends", "GraphicsRenderSettings.cs"),
                Path.Combine("4_Operation", "Audio", "src", "AudioSettings.cs"),
                Path.Combine("1_Presentation", "Engine", "src", "Engine2D", "EngineRuntimeSettings.cs")
            };
            foreach (string relative in requiredFiles)
            {
                Assert.True(File.Exists(Path.Combine(root, relative)), "Missing settings module: " + relative);
            }

            string renderer = File.ReadAllText(Path.Combine(root, "1_Presentation", "Engine", "src", "Engine2D", "SceneGlRenderer.cs"));
            Assert.Contains("BatchPool", renderer);
            Assert.Contains("GraphicsRenderConfiguration.CopyCurrentTo", renderer);
            Assert.Contains("LastVertices", renderer);
            Assert.Contains("FillSortedForRendering", renderer);
            string software = File.ReadAllText(Path.Combine(root, "1_Presentation", "Engine", "src", "Engine2D", "SoftwareSceneRenderer.cs"));
            Assert.Contains("TextureCache", software);
            Assert.Contains("ApplyColorGrading", software);
            Assert.Contains("AntiAliasingFactor", software);
            Assert.Contains("FillSortedForRendering", software);
            string settings = File.ReadAllText(
                Path.Combine(root, "1_Presentation", "Engine", "src", "Windows", "Settings", "SettingsWindow.cs"));
            Assert.Contains("RenderGraphicsPreferences", settings);
            Assert.Contains("RenderAudioPreferences", settings);
            Assert.Contains("EngineRuntimeSettings.ApplyDisplay", settings);
            Assert.Contains("Spatial audio", settings);
            Assert.Contains("Color and post-processing", settings);
            string gameWindow = File.ReadAllText(Path.Combine(root, "1_Presentation", "Engine", "src", "Windows", "GameWindow.cs"));
            Assert.Contains("ResolveRenderSize", gameWindow);
            Assert.Contains("GraphicsRenderConfiguration.CopyCurrentTo", gameWindow);
            Assert.DoesNotContain("ToolbarButton", gameWindow);
            Assert.Contains("RenderStatus", gameWindow);
            Assert.Contains("Playback controls are in the Edit menu.", gameWindow);
            string engine = File.ReadAllText(Path.Combine(root, "1_Presentation", "Engine", "src", "Engine.cs"));
            Assert.Contains("EngineRuntimeSettings.TargetFrameTime", engine);
            Assert.Contains("GraphicsDisplaySettings.Apply", engine);
        }

        /// <summary>
        /// Tests that git integration is implemented across service windows menus and bottom bar
        /// </summary>
        [Fact]
        public void GitIntegration_IsImplementedAcrossServiceWindowsMenusAndBottomBar()
        {
            string root = FindRoot();
            string[] files =
            {
                Path.Combine("1_Presentation", "Engine", "src", "Editor", "GitService.cs"),
                Path.Combine("1_Presentation", "Engine", "src", "Editor", "GitUi.cs"),
                Path.Combine("1_Presentation", "Engine", "src", "Windows", "ChangesWindow.cs"),
                Path.Combine("1_Presentation", "Engine", "src", "Windows", "HistoryWindow.cs")
            };
            foreach (string relative in files)
            {
                Assert.True(File.Exists(Path.Combine(root, relative)), "Missing Git integration file: " + relative);
            }

            string service = File.ReadAllText(Path.Combine(root, files[0]));
            Assert.Contains("ArgumentList", service);
            Assert.Contains("UseShellExecute = false", service);
            Assert.DoesNotContain("cmd.exe", service, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("/bin/sh", service, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("GIT_TERMINAL_PROMPT", service);
            Assert.Contains("TryGetGitHubWebUrl", service);
            Assert.Contains("BuildPullRequestUrl", service);
            Assert.Contains("CommitAll", service);

            string catalog = File.ReadAllText(Path.Combine(root, "1_Presentation", "Engine", "src", "Menus", "EditorMenuCatalog.cs"));
            Assert.Contains("Group(\"Git\")", catalog);
            Assert.Contains("Show Changes", catalog);
            Assert.Contains("Show History & Branches", catalog);
            Assert.Contains("Git Stage All", catalog);
            Assert.Contains("Open on GitHub", catalog);
            Assert.Contains("Create Pull Request", catalog);

            string actions = File.ReadAllText(Path.Combine(root, "1_Presentation", "Engine", "src", "Menus", "TopMenuAction.cs"));
            Assert.Contains("\"Show Changes\"", actions);
            Assert.Contains("\"Git Sync\"", actions);
            Assert.Contains("\"Open on GitHub\"", actions);

            string spaceWork = File.ReadAllText(Path.Combine(root, "1_Presentation", "Engine", "src", "Core", "SpaceWork.cs"));
            Assert.Contains("new ChangesWindow(this)", spaceWork);
            Assert.Contains("new HistoryWindow(this)", spaceWork);
            Assert.Contains("EditorToolWindowId.Changes", spaceWork);
            Assert.Contains("EditorToolWindowId.History", spaceWork);

            string bottom = File.ReadAllText(Path.Combine(root, "1_Presentation", "Engine", "src", "Menus", "BottomMenu.cs"));
            Assert.Contains("EditorToolWindowId.Changes", bottom);
            Assert.Contains("EditorToolWindowId.History", bottom);
            Assert.Contains("Open Git history and branches", bottom);
        }

        /// <summary>
        /// Tests that engine export supports desktop web targets cli and dedicated window
        /// </summary>
        [Fact]
        public void EngineExport_SupportsDesktopWebTargetsCliAndDedicatedWindow()
        {
            string root = FindRoot();
            string[] files =
            {
                Path.Combine("1_Presentation", "Engine", "src", "Export", "EngineExportService.cs"),
                Path.Combine("1_Presentation", "Engine", "src", "Export", "EngineExportCli.cs"),
                Path.Combine("1_Presentation", "Engine", "src", "Windows", "ExportWindow.cs"),
                Path.Combine("1_Presentation", "Engine", "test", "Export", "EngineExportTests.cs")
            };
            foreach (string relative in files)
            {
                Assert.True(File.Exists(Path.Combine(root, relative)), "Missing export file: " + relative);
            }

            string service = File.ReadAllText(Path.Combine(root, files[0]));
            foreach (string rid in new[] { "win-x64", "win-x86", "win-arm64", "osx-arm64", "osx-x64", "linux-x64", "linux-arm64", "linux-arm", "browser-wasm", "android-arm64", "ios-arm64", "iossimulator-arm64" })
            {
                Assert.Contains(rid, service);
            }

            Assert.Contains("ArgumentList", service);
            Assert.Contains("PublishAot", service);
            Assert.Contains("ZipFile.CreateFromDirectory", service);
            Assert.Contains("WaitForExitAsync", service);
            Assert.DoesNotContain("cmd.exe", service, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("/bin/sh", service, StringComparison.OrdinalIgnoreCase);

            string catalog = File.ReadAllText(Path.Combine(root, "1_Presentation", "Engine", "src", "Menus", "EditorMenuCatalog.cs"));
            Assert.Contains("Export...", catalog);
            Assert.Contains("Build Profiles", catalog);
            string program = File.ReadAllText(Path.Combine(root, "1_Presentation", "Engine", "src", "Program.cs"));
            Assert.Contains("--export", program);
            Assert.Contains("--list-export-targets", program);
            string bottom = File.ReadAllText(Path.Combine(root, "1_Presentation", "Engine", "src", "Menus", "BottomMenu.cs"));
            Assert.Contains("EditorToolWindowId.Export", bottom);
            string engine = File.ReadAllText(Path.Combine(root, "1_Presentation", "Engine", "src", "Engine.cs"));
            Assert.Contains("ExportWindow.WindowName", engine);
        }
    }
}
