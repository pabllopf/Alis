using System;
using System.Collections.Generic;
using System.IO;
using Alis.App.Engine.Core;
using Alis.App.Engine.Entity;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Export;
using Alis.App.Engine.Menus;
using Alis.App.Engine.Windows;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test.Export
{
    /// <summary>Tests for engine export targets, command generation, CLI and the export window.</summary>
    public class EngineExportTests
    {
        /// <summary>
        /// Tests that targets cover windows mac linux and web with expected arguments
        /// </summary>
        [Fact]
        public void Targets_CoverWindowsMacLinuxAndWebWithExpectedArguments()
        {
            IReadOnlyList<EngineExportTarget> targets = EngineExportService.GetTargets();
            string[] requiredIds =
            {
                "windows-x64", "windows-x86", "windows-arm64", "macos-arm64", "macos-x64",
                "linux-x64", "linux-arm64", "linux-arm", "web"
            };
            for (int i = 0; i < requiredIds.Length; i++)
            {
                Assert.Contains(targets, target => target.Id == requiredIds[i]);
                Assert.NotNull(EngineExportService.FindTarget(requiredIds[i]));
            }

            EngineExportTarget web = EngineExportService.FindTarget("browser-wasm");
            Assert.NotNull(web);
            Assert.Equal("web", web.Id);
            Assert.Equal(EngineExportPlatform.Web, web.Platform);
            Assert.False(web.DefaultNativeAot);

            EngineExportTarget windows = EngineExportService.FindTarget("win-x64");
            Assert.NotNull(windows);
            Assert.Equal(EngineExportPlatform.Windows, windows.Platform);
            EngineExportTarget linuxArm = EngineExportService.FindTarget("linux-arm64");
            Assert.NotNull(linuxArm);
            Assert.Equal(EngineExportPlatform.Linux, linuxArm.Platform);
            Assert.Null(EngineExportService.FindTarget("not-a-target"));

            string host = EngineExportService.GetHostRid();
            Assert.False(string.IsNullOrWhiteSpace(host));
            EngineExportTarget hostTarget = EngineExportService.FindTarget(host);
            if (hostTarget != null && host != "browser-wasm")
            {
                Assert.True(hostTarget.DefaultNativeAot);
            }

            string project = Path.Combine(Path.GetTempPath(), "Alis.App.Engine.csproj");
            List<string> args = EngineExportService.BuildPublishArguments(project, windows, "/tmp/out/publish", false);
            Assert.Equal("publish", args[0]);
            Assert.Equal(project, args[1]);
            Assert.Contains("-c", args);
            Assert.Contains("Release", args);
            Assert.Contains("-f", args);
            Assert.Contains("net8.0", args);
            Assert.Contains("-r", args);
            Assert.Contains("win-x64", args);
            Assert.Contains("--self-contained", args);
            Assert.Contains("-p:PublishAot=false", args);
            Assert.Contains("-o", args);
            Assert.Contains("/tmp/out/publish", args);
            Assert.Contains("-v:quiet", args);

            List<string> aotArgs = EngineExportService.BuildPublishArguments(project, web, "/tmp/out/web", true);
            Assert.DoesNotContain("-p:PublishAot=false", aotArgs);
            Assert.DoesNotContain("-p:PublishAot=true", aotArgs);
            string command = EngineExportService.FormatCommand("dotnet", aotArgs);
            Assert.StartsWith("dotnet publish", command);
            Assert.Contains("-r browser-wasm", command);
        }

        /// <summary>
        /// Tests that mobile targets select the Android and iOS profiles and commands
        /// </summary>
        [Fact]
        public void Targets_CoverAndroidAndIosWithExpectedArguments()
        {
            string[] requiredIds =
            {
                "android-arm64", "android-x64", "ios-arm64", "ios-simulator-arm64", "ios-simulator-x64"
            };
            for (int i = 0; i < requiredIds.Length; i++)
            {
                EngineExportTarget target = EngineExportService.FindTarget(requiredIds[i]);
                Assert.NotNull(target);
                Assert.Equal(requiredIds[i], target.Id);
                Assert.False(target.DefaultNativeAot);
                Assert.Equal(target.Rid.StartsWith("android", StringComparison.OrdinalIgnoreCase)
                    ? EngineExportPlatform.Android
                    : EngineExportPlatform.Ios, target.Platform);
            }

            Assert.Equal(EngineExportPlatform.Android, EngineExportService.FindTarget("android-arm64").Platform);
            Assert.Equal(EngineExportPlatform.Ios, EngineExportService.FindTarget("ios-arm64").Platform);

            string project = Path.Combine(Path.GetTempPath(), "Alis.Sample.Egg.csproj");
            List<string> androidArgs = EngineExportService.BuildPublishArguments(project,
                EngineExportService.FindTarget("android-arm64"), "/tmp/out/android/publish", false, "Release");
            Assert.Equal("publish", androidArgs[0]);
            Assert.Equal("net10.0-android", androidArgs[androidArgs.IndexOf("-f") + 1]);
            Assert.Equal("android-arm64", androidArgs[androidArgs.IndexOf("-r") + 1]);
            Assert.Contains("-p:AlisTargetOs=Android", androidArgs);
            Assert.Contains("-p:PublishAot=false", androidArgs);

            EngineExportTarget iosDevice = EngineExportService.FindTarget("ios-arm64");
            List<string> iosArgs = EngineExportService.BuildPublishArguments(project, iosDevice,
                "/tmp/out/ios/publish", false, "Release");
            Assert.Equal("publish", iosArgs[0]);
            Assert.Equal("net10.0-ios", iosArgs[iosArgs.IndexOf("-f") + 1]);
            Assert.Equal("ios-arm64", iosArgs[iosArgs.IndexOf("-r") + 1]);
            Assert.Contains("-p:AlisTargetOs=Ios", iosArgs);

            EngineExportTarget iosSimulator = EngineExportService.FindTarget("ios-simulator-arm64");
            List<string> simulatorArgs = EngineExportService.BuildPublishArguments(project, iosSimulator,
                "/tmp/out/ios-sim/publish", false, "Debug");
            Assert.Equal("build", simulatorArgs[0]);
            Assert.Equal("net10.0-ios", simulatorArgs[simulatorArgs.IndexOf("-f") + 1]);
            Assert.Equal("iossimulator-arm64", simulatorArgs[simulatorArgs.IndexOf("-r") + 1]);
            Assert.Contains("-p:AlisTargetOs=Ios", simulatorArgs);
            Assert.DoesNotContain("-p:AllowDebugPublish=true", simulatorArgs);
        }

        /// <summary>
        /// Tests that build publish arguments applies compilation options
        /// </summary>
        [Fact]
        public void BuildPublishArguments_AppliesCompilationOptions()
        {
            string project = Path.Combine(Path.GetTempPath(), "Alis.App.Engine.csproj");
            EngineExportTarget windows = EngineExportService.FindTarget("windows-x64");
            Assert.NotNull(windows);

            List<string> args = EngineExportService.BuildPublishArguments(project, windows, "/tmp/out/publish",
                false, "Debug", new[] {"graphics.ui"}, false, true, true, "detailed");
            Assert.Equal("Debug", args[args.IndexOf("-c") + 1]);
            Assert.Contains("-p:AllowDebugPublish=true", args);
            Assert.Equal("false", args[args.IndexOf("--self-contained") + 1]);
            Assert.Contains("-p:PublishSingleFile=true", args);
            Assert.Contains("-p:PublishTrimmed=true", args);
            Assert.Contains("-p:PublishAot=false", args);
            Assert.Contains("-v:detailed", args);

            List<string> aotButFrameworkDependent = EngineExportService.BuildPublishArguments(project, windows,
                "/tmp/out/publish", true, "Release", null, false, false, false, "quiet");
            Assert.Contains("-p:PublishAot=false", aotButFrameworkDependent);
            Assert.Contains("-v:quiet", aotButFrameworkDependent);

            Assert.Equal("Release", EngineExportService.NormalizeConfiguration("debug-ish"));
            Assert.Equal("Debug", EngineExportService.NormalizeConfiguration(" debug "));
            Assert.Equal("quiet", EngineExportService.NormalizeVerbosity("unknown"));
            Assert.Equal("normal", EngineExportService.NormalizeVerbosity("NORMAL"));
        }

        /// <summary>
        /// Tests that service resolves project rejects invalid requests and cli lists targets
        /// </summary>
        [Fact]
        public void Service_ResolvesProjectRejectsInvalidRequestsAndCliListsTargets()
        {
            Assert.True(EngineExportService.ResolveEngineProject(string.Empty, out string project, out string error), error);
            Assert.True(File.Exists(project));
            Assert.EndsWith("Alis.App.Engine.csproj", project);
            Assert.False(EngineExportService.ResolveEngineProject(Path.Combine(Path.GetTempPath(), "missing-" + Guid.NewGuid().ToString("N") + ".csproj"),
                out _, out string missingError));
            Assert.Contains("not found", missingError);

            EngineExportResult nullRequest = EngineExportService.Export(null);
            Assert.False(nullRequest.Success);
            Assert.Contains("null", nullRequest.Message);

            EngineExportResult unknown = EngineExportService.Export(new EngineExportRequest {TargetId = "unknown"});
            Assert.False(unknown.Success);
            Assert.Contains("Unknown export target", unknown.Message);

            EngineExportResult badProject = EngineExportService.Export(new EngineExportRequest
            {
                TargetId = "windows-x64",
                ProjectFile = Path.Combine(Path.GetTempPath(), "missing-" + Guid.NewGuid().ToString("N") + ".csproj"),
                OutputRoot = Path.Combine(Path.GetTempPath(), "alis-export-test-" + Guid.NewGuid().ToString("N"))
            });
            Assert.False(badProject.Success);
            Assert.Contains("not found", badProject.Message);

            StringWriter output = new StringWriter();
            StringWriter errorWriter = new StringWriter();
            Assert.Equal(0, EngineExportCli.Run(new[] {"--list-export-targets"}, output, errorWriter));
            string list = output.ToString();
            Assert.Contains("windows-x64", list);
            Assert.Contains("macos-arm64", list);
            Assert.Contains("linux-x64", list);
            Assert.Contains("browser-wasm", list);
            Assert.Contains("android-arm64", list);
            Assert.Contains("ios-arm64", list);

            output = new StringWriter();
            errorWriter = new StringWriter();
            Assert.Equal(2, EngineExportCli.Run(new[] {"--export"}, output, errorWriter));
            Assert.Contains("usage", errorWriter.ToString(), StringComparison.OrdinalIgnoreCase);
            errorWriter = new StringWriter();
            Assert.Equal(2, EngineExportCli.Run(new[] {"--export", "not-a-target"}, new StringWriter(), errorWriter));
            Assert.Contains("unknown export target", errorWriter.ToString());
            Assert.Equal(2, EngineExportCli.Run(new[] {"--unknown"}, new StringWriter(), new StringWriter()));
        }

        /// <summary>
        /// Tests that top menu export actions open the dedicated window
        /// </summary>
        [Fact]
        public void TopMenuExportActions_OpenTheDedicatedWindow()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis-export-ui-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            SpaceWork spaceWork = new SpaceWork
            {
                Project = new Project("Export Test", root, "Local", "now", "1.0.0")
            };
            TopMenuAction.SetSpaceWork(spaceWork);
            try
            {
                Assert.False(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Export));
                TopMenuAction.ExecuteMenuAction("Export...");
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Export));
                spaceWork.ToolWindows.Hide(EditorToolWindowId.Export);
                TopMenuAction.ExecuteMenuAction("Build Profiles");
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Export));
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

        /// <summary>
        /// Exports the window renders targets and options with framed context
        /// </summary>
        [NativeImGuiFact]
        public void ExportWindow_RendersTargetsAndOptionsWithFramedContext()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis-export-render-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                using NativeImGuiSession session = NativeImGuiSession.Create();
                SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
                spaceWork.Project = new Project("Export UI", root, "Local", "now", "1.0.0");
                ExportWindow window = new ExportWindow(spaceWork);
                string customOutput = Path.Combine(root, "CustomBuilds");
                window.OutputRoot = customOutput;
                window.Configuration = "Debug";
                window.NativeAotMode = 2;
                window.SelfContained = false;
                window.SingleFile = true;
                window.PublishTrimmed = true;
                window.Verbosity = "normal";
                window.CreateArchive = false;
                ImDrawData drawData = session.RenderWindow(window.Render);
                Assert.True(drawData.Valid != 0);
                Assert.True(drawData.TotalVtxCount > 0);
                Assert.False(window.IsExporting);
                Assert.Null(window.LastResult);
                Assert.Equal(customOutput, window.OutputRoot);

                EngineExportRequest request = window.CreateExportRequest("windows-x64");
                Assert.Equal(customOutput, request.OutputRoot);
                Assert.Equal("Debug", request.Configuration);
                Assert.False(request.SelfContained);
                Assert.True(request.SingleFile);
                Assert.True(request.PublishTrimmed);
                Assert.Equal("normal", request.Verbosity);
                Assert.False(request.CreateArchive);
                Assert.Equal(false, request.NativeAotOverride);
                Assert.Equal("windows-x64", request.TargetId);
                Assert.Equal(root, request.ProjectRoot);
                Assert.False(string.IsNullOrEmpty(request.ProjectFile));

                window.ResetBuildOptions();
                Assert.Equal("Release", window.Configuration);
                Assert.True(window.SelfContained);
                Assert.False(window.SingleFile);
                Assert.False(window.PublishTrimmed);
                Assert.Equal("quiet", window.Verbosity);
                Assert.True(window.CreateArchive);
                Assert.Equal(0, window.NativeAotMode);
                window.ResetOutputRootToDefault();
                Assert.Equal(Path.Combine(root, "Builds"), window.OutputRoot);
                window.Dispose();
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
