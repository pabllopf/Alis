using System;
using System.Diagnostics;
using System.IO;
using Alis.App.Engine.Core;
using Alis.App.Engine.Entity;
using Alis.App.Engine.Menus;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Windows;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test.Git
{
    /// <summary>
    ///     Verifies top-menu Git actions, the dedicated Changes/History windows and native
    ///     ImGui rendering of both source-control tool windows against a real repository.
    /// </summary>
    public class GitIntegrationUiTests
    {
        [Fact]
        public void TopMenuGitActions_InitializeStageUnstageShowWindowsAndReportErrors()
        {
            if (!GitService.IsAvailable)
            {
                return;
            }

            string root = Path.Combine(Path.GetTempPath(), "alis-git-menu-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            SpaceWork spaceWork = new SpaceWork
            {
                Project = new Project("Git Menu", root, "Local", "now", "1.0.0")
            };
            TopMenuAction.SetSpaceWork(spaceWork);
            try
            {
                TopMenuAction.ExecuteMenuAction("Git Init");
                Assert.Contains("Initialize Repository", spaceWork.Editor.StatusMessage);
                GitStatusResult initialized = GitService.GetStatus(root);
                Assert.True(initialized.IsRepository, initialized.Error);

                ConfigureIdentity(root);
                File.WriteAllText(Path.Combine(root, "scene.txt"), "initial\n");
                TopMenuAction.ExecuteMenuAction("Git Stage All");
                Assert.Equal(1, GitService.GetStatus(root).StagedCount);
                Assert.True(GitService.Commit(root, "initial commit").Success);

                File.AppendAllText(Path.Combine(root, "scene.txt"), "modified\n");
                File.WriteAllText(Path.Combine(root, "new.txt"), "new\n");
                TopMenuAction.ExecuteMenuAction("Git Refresh");
                Assert.Contains("staged", spaceWork.Editor.StatusMessage);
                Assert.Contains("unstaged", spaceWork.Editor.StatusMessage);

                TopMenuAction.ExecuteMenuAction("Git Stage All");
                Assert.Equal(2, GitService.GetStatus(root).StagedCount);
                TopMenuAction.ExecuteMenuAction("Git Unstage All");
                Assert.Equal(0, GitService.GetStatus(root).StagedCount);

                TopMenuAction.ExecuteMenuAction("Show Changes");
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Changes));
                TopMenuAction.ExecuteMenuAction("Show History");
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.History));

                TopMenuAction.ExecuteMenuAction("Open on GitHub");
                Assert.Contains("GitHub URL unavailable", spaceWork.Editor.StatusMessage);
                TopMenuAction.ExecuteMenuAction("Create Pull Request");
                Assert.Contains("GitHub URL unavailable", spaceWork.Editor.StatusMessage);
            }
            finally
            {
                TopMenuAction.SetSpaceWork(null);
                DeleteDirectory(root);
            }
        }

        [NativeImGuiFact]
        public void GitWindows_RenderWithFramedContextAgainstRealRepository()
        {
            if (!GitService.IsAvailable)
            {
                return;
            }

            string root = Path.Combine(Path.GetTempPath(), "alis-git-ui-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                Assert.True(GitService.Init(root).Success);
                ConfigureIdentity(root);
                File.WriteAllText(Path.Combine(root, "scene.json"), "{}\n");
                Assert.True(GitService.StageAll(root).Success);
                Assert.True(GitService.Commit(root, "initial scene").Success);
                File.AppendAllText(Path.Combine(root, "scene.json"), "changed\n");
                File.WriteAllText(Path.Combine(root, "notes.txt"), "notes\n");

                using NativeImGuiSession session = NativeImGuiSession.Create();
                SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
                spaceWork.Project = new Project("Git UI", root, "Local", "now", "1.0.0");

                ChangesWindow changes = new ChangesWindow(spaceWork);
                ImDrawData changesData = session.RenderWindow(changes.Render);
                Assert.True(changesData.Valid != 0);
                Assert.True(changes.Status.IsRepository, changes.Status.Error);
                Assert.Equal(2, changes.Status.Changes.Count);

                HistoryWindow history = new HistoryWindow(spaceWork);
                ImDrawData historyData = session.RenderWindow(history.Render);
                Assert.True(historyData.Valid != 0);
                Assert.True(history.Status.IsRepository, history.Status.Error);
                Assert.True(history.Branches.Count >= 1);
                Assert.True(history.Commits.Count >= 1);
                Assert.Equal("initial scene", history.Commits[0].Subject);
            }
            finally
            {
                DeleteDirectory(root);
            }
        }

        private static void ConfigureIdentity(string root)
        {
            Assert.True(RunGit(root, "config", "user.name", "Tester"));
            Assert.True(RunGit(root, "config", "user.email", "tester@example.com"));
        }

        private static bool RunGit(string workingDirectory, params string[] arguments)
        {
            try
            {
                ProcessStartInfo start = new ProcessStartInfo
                {
                    FileName = "git",
                    WorkingDirectory = workingDirectory,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                for (int i = 0; i < arguments.Length; i++)
                {
                    start.ArgumentList.Add(arguments[i]);
                }

                using Process process = Process.Start(start);
                process.StandardOutput.ReadToEnd();
                process.StandardError.ReadToEnd();
                process.WaitForExit(15000);
                return process.ExitCode == 0;
            }
            catch
            {
                return false;
            }
        }

        private static void DeleteDirectory(string path)
        {
            try
            {
                if (!Directory.Exists(path))
                {
                    return;
                }

                foreach (string file in Directory.GetFiles(path, "*", SearchOption.AllDirectories))
                {
                    File.SetAttributes(file, FileAttributes.Normal);
                }

                Directory.Delete(path, true);
            }
            catch
            {
                // Best-effort temp cleanup.
            }
        }
    }
}
