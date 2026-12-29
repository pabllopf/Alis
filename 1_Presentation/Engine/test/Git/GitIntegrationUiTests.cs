using System;
using System.Collections.Generic;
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
        /// <summary>
        /// Tests that top menu git actions initialize stage unstage show windows and report errors
        /// </summary>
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

                int notificationsBefore = spaceWork.Notifications.Count;
                TopMenuAction.ExecuteMenuAction("Open on GitHub");
                Assert.Contains("GitHub URL unavailable", spaceWork.Editor.StatusMessage);
                Assert.True(spaceWork.Notifications.Count > notificationsBefore);
                Assert.Equal(NotificationSeverity.Error, spaceWork.Notifications.Snapshot()[0].Severity);
                TopMenuAction.ExecuteMenuAction("Create Pull Request");
                Assert.Contains("GitHub URL unavailable", spaceWork.Editor.StatusMessage);
            }
            finally
            {
                TopMenuAction.SetSpaceWork(null);
                DeleteDirectory(root);
            }
        }

        /// <summary>
        /// Gits the windows render with framed context against real repository
        /// </summary>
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

        /// <summary>
        ///     Git windows expose Rider-style sections, filter the commit log and load changed files.
        /// </summary>
        [NativeImGuiFact]
        public void GitWindows_FilterCommitLogListFilesAndSwitchSections()
        {
            if (!GitService.IsAvailable)
            {
                return;
            }

            string root = Path.Combine(Path.GetTempPath(), "alis-git-filter-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                Assert.True(GitService.Init(root).Success);
                ConfigureIdentity(root);
                File.WriteAllText(Path.Combine(root, "scene.json"), "{}\n");
                Assert.True(GitService.StageAll(root).Success);
                Assert.True(GitService.Commit(root, "initial scene").Success);
                File.WriteAllText(Path.Combine(root, "notes.txt"), "notes\n");
                Assert.True(GitService.StageAll(root).Success);
                Assert.True(GitService.Commit(root, "add notes").Success);

                using NativeImGuiSession session = NativeImGuiSession.Create();
                SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
                spaceWork.Project = new Project("Git UI", root, "Local", "now", "1.0.0");

                HistoryWindow history = new HistoryWindow(spaceWork);
                ImDrawData logData = session.RenderWindow(history.Render);
                Assert.True(logData.Valid != 0);
                Assert.Equal(2, history.Commits.Count);
                Assert.Equal(2, history.FilteredCommitCount);

                history.SetLogFiltersForTests("Tester", "initial", 0);
                Assert.Equal(1, history.FilteredCommitCount);
                Assert.Equal("add notes", history.Commits[0].Subject);
                Assert.Equal("initial scene", history.Commits[1].Subject);
                List<GitCommitFileChange> files = GitService.GetCommitFiles(root, history.Commits[1].Hash, out _);
                Assert.Contains(files, file => file.Path == "scene.json" && file.Status == "A");
                ImDrawData filteredData = session.RenderWindow(history.Render);
                Assert.True(filteredData.Valid != 0);

                history.SetLogFiltersForTests(string.Empty, string.Empty, 1);
                Assert.Equal(2, history.FilteredCommitCount);
                history.ShowSection(GitSection.Branches);
                Assert.Equal(GitSection.Branches, history.Section);
                ImDrawData branchesData = session.RenderWindow(history.Render);
                Assert.True(branchesData.Valid != 0);
                history.ShowSection(GitSection.Log);
                Assert.Equal(GitSection.Log, history.Section);
            }
            finally
            {
                DeleteDirectory(root);
            }
        }

        /// <summary>
        /// Configures the identity using the specified root
        /// </summary>
        /// <param name="root">The root</param>
        private static void ConfigureIdentity(string root)
        {
            Assert.True(RunGit(root, "config", "user.name", "Tester"));
            Assert.True(RunGit(root, "config", "user.email", "tester@example.com"));
        }

        /// <summary>
        /// Runs the git using the specified working directory
        /// </summary>
        /// <param name="workingDirectory">The working directory</param>
        /// <param name="arguments">The arguments</param>
        /// <returns>The bool</returns>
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

        /// <summary>
        /// Deletes the directory using the specified path
        /// </summary>
        /// <param name="path">The path</param>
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
