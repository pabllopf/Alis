using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Alis.App.Engine.Browser;
using Alis.App.Engine.Core;
using Alis.App.Engine.Entity;
using Alis.App.Engine.Hub.Sections;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test.Browser
{
    /// <summary>Tests for browser local-folder permissions, project management and default Hub startup.</summary>
    public class BrowserLocalFileSystemTests
    {
        private sealed class FakeBridge : IBrowserLocalFileSystemBridge
        {
            public bool Supported = true;
            public bool HasProject;
            public bool Ready;
            public bool Busy;
            public string Id = string.Empty;
            public string Name = string.Empty;
            public string Permission = "none";
            public string Error = string.Empty;
            public string Notice = string.Empty;
            public bool PickCancelled;
            public bool ThrowOnProjectActions;
            public int Revision = 1;
            public readonly Dictionary<string, string> Projects = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            public readonly Dictionary<string, byte[]> Files = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
            public readonly List<string> Calls = new List<string>();

            public string GetStatusText()
            {
                StringBuilder builder = new StringBuilder();
                builder.AppendLine("supported=" + (Supported ? "1" : "0"));
                builder.AppendLine("hasProject=" + (HasProject ? "1" : "0"));
                builder.AppendLine("ready=" + (Ready ? "1" : "0"));
                builder.AppendLine("busy=" + (Busy ? "1" : "0"));
                builder.AppendLine("id=" + Id);
                builder.AppendLine("name=" + Name);
                builder.AppendLine("permission=" + Permission);
                builder.AppendLine("error=" + Error);
                builder.AppendLine("notice=" + Notice);
                builder.AppendLine("pickCancelled=" + (PickCancelled ? "1" : "0"));
                builder.AppendLine("revision=" + Revision);
                foreach (KeyValuePair<string, string> project in Projects)
                {
                    builder.Append("project=").Append(project.Key).Append('\t').Append(project.Value).Append('\t')
                        .Append(project.Key == Id ? Permission : "granted").Append('\t')
                        .Append(project.Key == Id ? "1" : "0").Append('\n');
                }

                return builder.ToString();
            }

            public bool PickProject()
            {
                if (ThrowOnProjectActions) throw new InvalidOperationException("bridge failure");
                Calls.Add("pick");
                HasProject = true;
                Id = "PickedProject";
                Name = "PickedProject";
                Permission = "granted";
                Ready = true;
                Revision++;
                Projects[Id] = Name;
                return true;
            }

            public bool RequestPermission()
            {
                if (ThrowOnProjectActions) throw new InvalidOperationException("bridge failure");
                Calls.Add("request");
                Permission = "granted";
                Ready = true;
                Revision++;
                return true;
            }

            public bool OpenProject(string id)
            {
                if (ThrowOnProjectActions) throw new InvalidOperationException("bridge failure");
                Calls.Add("open:" + id);
                if (!Projects.ContainsKey(id))
                {
                    Error = "Missing project: " + id;
                    return false;
                }

                Id = id;
                Name = Projects[id];
                HasProject = true;
                Permission = "prompt";
                Ready = false;
                return true;
            }

            public bool ForgetProject(string id)
            {
                if (ThrowOnProjectActions) throw new InvalidOperationException("bridge failure");
                Calls.Add("forget:" + id);
                return Projects.Remove(id);
            }

            public string ReadTextFile(string relativePath)
            {
                return Files.TryGetValue(relativePath, out byte[] bytes) ? Encoding.UTF8.GetString(bytes) : null;
            }

            public string ReadFileBase64(string relativePath)
            {
                return Files.TryGetValue(relativePath, out byte[] bytes) ? Convert.ToBase64String(bytes) : null;
            }

            public bool WriteTextFile(string relativePath, string content)
            {
                Calls.Add("write:" + relativePath);
                Files[relativePath] = Encoding.UTF8.GetBytes(content);
                Revision++;
                return true;
            }

            public bool DeleteFile(string relativePath)
            {
                Calls.Add("delete:" + relativePath);
                return Files.Remove(relativePath);
            }

            public bool CreateDirectory(string relativePath)
            {
                Calls.Add("mkdir:" + relativePath);
                return true;
            }

            public string GetFileListText()
            {
                StringBuilder builder = new StringBuilder();
                foreach (KeyValuePair<string, byte[]> file in Files)
                {
                    builder.Append(file.Key).Append('\t').Append(file.Value.Length).Append('\n');
                }

                return builder.ToString();
            }
        }

        [Fact]
        public void BrowserBridge_ParsesStatusManagesProjectsAndReadsFiles()
        {
            FakeBridge bridge = new FakeBridge();
            BrowserLocalFileSystem.SetBridgeForTests(bridge);
            try
            {
                bridge.Projects["LocalProject"] = "LocalProject";
                bridge.HasProject = true;
                bridge.Id = "LocalProject";
                bridge.Name = "LocalProject";
                bridge.Permission = "prompt";
                bridge.Files["Assets/Scripts/Player.cs"] = Encoding.UTF8.GetBytes("class Player {}");
                bridge.Files["Assets/Sprites/hero.png"] = new byte[] {1, 2, 3, 4};

                BrowserLocalFileSystemStatus prompt = BrowserLocalFileSystem.RefreshStatus();
                Assert.True(prompt.Supported);
                Assert.True(prompt.HasProject);
                Assert.False(prompt.Ready);
                Assert.False(prompt.CanUseFiles);
                Assert.Equal("prompt", prompt.Permission);
                Assert.Single(prompt.Projects);
                Assert.Null(BrowserLocalFileSystem.ReadText("Assets/Scripts/Player.cs"));
                Assert.Equal("/alis-local/LocalProject", BrowserLocalFileSystem.GetProjectPath("LocalProject"));
                Assert.True(BrowserLocalFileSystem.TryGetProjectId("/alis-local/LocalProject", out string projectId));
                Assert.Equal("LocalProject", projectId);
                Assert.False(BrowserLocalFileSystem.TryGetProjectId("/tmp/project", out _));

                Assert.True(BrowserLocalFileSystem.RequestPermission());
                BrowserLocalFileSystemStatus ready = BrowserLocalFileSystem.RefreshStatus();
                Assert.True(ready.CanUseFiles);
                Assert.Equal("class Player {}", BrowserLocalFileSystem.ReadText("Assets/Scripts/Player.cs"));
                Assert.True(BrowserLocalFileSystem.TryReadBytes("Assets/Sprites/hero.png", out byte[] imageBytes));
                Assert.Equal(4, imageBytes.Length);
                Assert.Equal(4, BrowserLocalFileSystem.GetFileSize("Assets/Sprites/hero.png"));
                Assert.NotNull(BrowserLocalFileSystem.ReadTextureBytes("Sprites/hero.png", "/alis-local/LocalProject"));
                Assert.Equal(2, BrowserLocalFileSystem.ListFiles().Count);

                Assert.True(BrowserLocalFileSystem.WriteText("project.extensions.json", "{\"enabled\":[]}"));
                Assert.Equal("{\"enabled\":[]}", BrowserLocalFileSystem.ReadText("project.extensions.json"));
                Assert.True(BrowserLocalFileSystem.CreateDirectory("Assets/NewFolder"));
                Assert.True(BrowserLocalFileSystem.DeleteFile("project.extensions.json"));
                Assert.Null(BrowserLocalFileSystem.ReadText("project.extensions.json"));

                Assert.True(BrowserLocalFileSystem.PickProject());
                Assert.Contains("pick", bridge.Calls);
                Assert.True(BrowserLocalFileSystem.ForgetProject("LocalProject"));
                Assert.Contains("forget:LocalProject", bridge.Calls);

                bridge.Permission = "denied";
                bridge.Error = "Permission denied";
                BrowserLocalFileSystemStatus denied = BrowserLocalFileSystem.RefreshStatus();
                Assert.Equal("denied", denied.Permission);
                Assert.Equal("Permission denied", denied.Error);
            }
            finally
            {
                BrowserLocalFileSystem.ResetForTests();
            }
        }

        [Fact]
        public void BrowserBridge_ParsesNoticeAndContainsBridgeFailures()
        {
            FakeBridge bridge = new FakeBridge();
            BrowserLocalFileSystem.SetBridgeForTests(bridge);
            try
            {
                bridge.Notice = "Folder selection cancelled.";
                bridge.PickCancelled = true;
                BrowserLocalFileSystemStatus status = BrowserLocalFileSystem.RefreshStatus();
                Assert.Equal("Folder selection cancelled.", status.Notice);
                Assert.True(status.PickCancelled);

                bridge.ThrowOnProjectActions = true;
                Assert.False(BrowserLocalFileSystem.PickProject());
                Assert.False(BrowserLocalFileSystem.RequestPermission());
                Assert.False(BrowserLocalFileSystem.OpenProject("Missing"));
                Assert.False(BrowserLocalFileSystem.ForgetProject("Missing"));
            }
            finally
            {
                BrowserLocalFileSystem.ResetForTests();
            }
        }

        [Fact]
        public void HubProjectsSection_OpensLocalFolderAwaitingPermission()
        {
            FakeBridge bridge = new FakeBridge();
            BrowserLocalFileSystem.SetBridgeForTests(bridge);
            SpaceWork spaceWork = null;
            try
            {
                bridge.Projects["LocalProject"] = "LocalProject";
                bridge.HasProject = true;
                bridge.Id = "LocalProject";
                bridge.Name = "LocalProject";
                bridge.Permission = "prompt";
                bridge.Ready = false;
                BrowserLocalFileSystem.RefreshStatus();
                spaceWork = new SpaceWork
                {
                    Project = new Project("Sample", "/alis/Engine/sample/alis.app.engine.sample", "Embedded", "now", "1.0.0")
                };
                ProjectsSection section = new ProjectsSection(spaceWork);
                Project localProject = new Project("LocalProject", "/alis-local/LocalProject", "Local folder", "now", "1.0.0");
                section.OpenProject(localProject);
                Assert.Contains("open:LocalProject", bridge.Calls);
                Assert.True(spaceWork.IsHubMode || spaceWork.Mode == HostMode.Editor);
                Assert.NotEqual("LocalProject", spaceWork.Project.Name);

                bridge.Permission = "granted";
                bridge.Ready = true;
                section.RefreshBrowserLocalProjects();
                Assert.Equal(HostMode.Editor, spaceWork.Mode);
                Assert.Equal("LocalProject", spaceWork.Project.Name);
                Assert.Equal("/alis-local/LocalProject", spaceWork.Project.Path);
            }
            finally
            {
                BrowserLocalFileSystem.ResetForTests();
            }
        }

        [NativeImGuiFact]
        public void HubProjectsSection_RendersBrowserLocalControls()
        {
            FakeBridge bridge = new FakeBridge();
            BrowserLocalFileSystem.SetBridgeForTests(bridge);
            try
            {
                bridge.Projects["LocalProject"] = "LocalProject";
                bridge.HasProject = true;
                bridge.Id = "LocalProject";
                bridge.Name = "LocalProject";
                bridge.Permission = "prompt";
                bridge.Ready = false;
                BrowserLocalFileSystem.RefreshStatus();
                using NativeImGuiSession session = NativeImGuiSession.Create();
                SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
                ProjectsSection section = new ProjectsSection(spaceWork);
                ImDrawData drawData = session.RenderWindow(() => section.OnRender(1f));
                Assert.True(drawData.Valid != 0);
                Assert.True(drawData.TotalVtxCount > 0);
            }
            finally
            {
                BrowserLocalFileSystem.ResetForTests();
            }
        }

        [Fact]
        public void Engine_DefaultStartupMode_IsHub()
        {
            Engine engine = new Engine();
            Assert.True(engine._spaceWork.IsHubMode);
            Assert.Equal(HostMode.Hub, engine._spaceWork.Mode);
            Assert.False(Program.TryResolveHostMode(Array.Empty<string>(), out HostMode defaultMode, out _));
            Assert.Equal(HostMode.Hub, defaultMode);
        }
    }
}
