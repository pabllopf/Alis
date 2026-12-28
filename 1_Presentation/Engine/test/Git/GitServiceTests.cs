using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Alis.App.Engine.Editor;
using Xunit;

namespace Alis.App.Engine.Test.Git
{
    /// <summary>
    ///     Integration tests for the Git CLI service against real temporary repositories:
    ///     status parsing, staging, diffs, commits, branches, history, cleanup and GitHub URLs.
    /// </summary>
    public class GitServiceTests
    {
        /// <summary>
        /// Tests that service works with real repository lifecycle and branches
        /// </summary>
        [Fact]
        public void Service_WorksWithRealRepositoryLifecycleAndBranches()
        {
            if (!GitService.IsAvailable)
            {
                return;
            }

            string root = CreateRepository("alis-git-service-");
            try
            {
                GitStatusResult initial = GitService.GetStatus(root);
                Assert.True(initial.IsRepository, initial.Error);
                Assert.True(initial.Success, initial.Error);
                Assert.False(initial.IsDetached);
                Assert.False(string.IsNullOrWhiteSpace(initial.Branch));
                string mainBranch = initial.Branch;
                Assert.Empty(initial.Changes);
                Assert.Equal(0, initial.StagedCount);
                Assert.Equal(0, initial.UnstagedCount);

                File.AppendAllText(Path.Combine(root, "a.txt"), "changed\n");
                File.WriteAllText(Path.Combine(root, "new.txt"), "new file\n");
                GitStatusResult changed = GitService.GetStatus(root);
                Assert.True(changed.Success, changed.Error);
                Assert.Equal(2, changed.Changes.Count);
                GitFileChange aChange = changed.Changes.Find(change => change.Path == "a.txt");
                Assert.NotNull(aChange);
                Assert.Equal(GitFileState.Modified, aChange.State);
                Assert.True(aChange.IsUnstaged);
                Assert.False(aChange.IsStaged);
                GitFileChange newChange = changed.Changes.Find(change => change.Path == "new.txt");
                Assert.NotNull(newChange);
                Assert.Equal(GitFileState.Untracked, newChange.State);
                Assert.Equal(0, changed.StagedCount);
                Assert.Equal(2, changed.UnstagedCount);

                int revision = GitService.Revision;
                Assert.True(GitService.Stage(root, "a.txt").Success);
                Assert.True(GitService.Revision > revision);
                GitStatusResult staged = GitService.GetStatus(root);
                Assert.Equal(1, staged.StagedCount);
                Assert.Equal(1, staged.UnstagedCount);
                string diff = GitService.GetDiff(root, "a.txt", staged: true, out string diffError);
                Assert.True(string.IsNullOrEmpty(diffError), diffError);
                Assert.Contains("+changed", diff);

                Assert.True(GitService.Unstage(root, "a.txt").Success);
                Assert.Equal(0, GitService.GetStatus(root).StagedCount);
                Assert.True(GitService.StageAll(root).Success);
                GitStatusResult allStaged = GitService.GetStatus(root);
                Assert.Equal(2, allStaged.StagedCount);
                Assert.True(GitService.UnstageAll(root).Success);
                Assert.Equal(0, GitService.GetStatus(root).StagedCount);

                Assert.True(GitService.StageAll(root).Success);
                Assert.False(GitService.Commit(root, "   ").Success);
                GitCommandResult commit = GitService.Commit(root, "second commit");
                Assert.True(commit.Success, commit.Error);
                Assert.Empty(GitService.GetStatus(root).Changes);

                List<GitCommitInfo> history = GitService.GetHistory(root, 20, true, out string historyError);
                Assert.True(string.IsNullOrEmpty(historyError), historyError);
                Assert.Equal(2, history.Count);
                Assert.Equal("second commit", history[0].Subject);
                Assert.Equal("Tester", history[0].Author);
                Assert.NotEmpty(history[0].Hash);
                Assert.NotEmpty(history[0].ShortHash);

                List<GitBranchInfo> branches = GitService.GetBranches(root, out string branchError);
                Assert.True(string.IsNullOrEmpty(branchError), branchError);
                Assert.Contains(branches, branch => branch.IsCurrent && branch.Name == mainBranch);
                Assert.True(GitService.CreateBranch(root, "feature/test").Success);
                GitStatusResult feature = GitService.GetStatus(root);
                Assert.Equal("feature/test", feature.Branch);
                Assert.True(GitService.Checkout(root, mainBranch).Success);
                Assert.Equal(mainBranch, GitService.GetStatus(root).Branch);
                Assert.True(GitService.DeleteBranch(root, "feature/test").Success);
                Assert.DoesNotContain(GitService.GetBranches(root, out _), branch => branch.Name == "feature/test");

                Assert.False(GitService.CreateBranch(root, "bad name").Success);
                Assert.False(GitService.CreateBranch(root, "   ").Success);
                Assert.False(GitService.Checkout(root, "missing-branch").Success);
                Assert.False(GitService.Merge(root, "  ").Success);

                File.AppendAllText(Path.Combine(root, "a.txt"), "discard me\n");
                Assert.True(GitService.Discard(root, "a.txt").Success);
                Assert.DoesNotContain("discard me", File.ReadAllText(Path.Combine(root, "a.txt")));
                File.WriteAllText(Path.Combine(root, "temp.txt"), "temp");
                Assert.True(GitService.Discard(root, "temp.txt").Success);
                Assert.False(File.Exists(Path.Combine(root, "temp.txt")));
                Assert.Empty(GitService.GetStatus(root).Changes);
            }
            finally
            {
                DeleteDirectory(root);
            }
        }

        /// <summary>
        /// Tests that service push pull fetch and sync work with local bare remote
        /// </summary>
        [Fact]
        public void Service_PushPullFetchAndSyncWorkWithLocalBareRemote()
        {
            if (!GitService.IsAvailable)
            {
                return;
            }

            string root = CreateRepository("alis-git-remote-");
            string bare = Path.Combine(Path.GetTempPath(), "alis-git-bare-" + Guid.NewGuid().ToString("N"));
            string clone = Path.Combine(Path.GetTempPath(), "alis-git-clone-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(bare);
                Assert.True(RunGit(bare, "init", "--bare", "-q"));
                Assert.True(RunGit(root, "remote", "add", "origin", bare));
                GitCommandResult push = GitService.Push(root);
                Assert.True(push.Success, push.Error);
                Assert.NotNull(GitService.GetRemoteUrl(root, "origin"));

                Assert.True(RunGit(root, "clone", "-q", bare, clone));
                ConfigureIdentity(clone);
                File.AppendAllText(Path.Combine(clone, "a.txt"), "from clone\n");
                Assert.True(GitService.StageAll(clone).Success);
                Assert.True(GitService.Commit(clone, "clone change").Success);
                Assert.True(GitService.Push(clone).Success);

                Assert.True(GitService.Fetch(root).Success);
                GitCommandResult pull = GitService.Pull(root);
                Assert.True(pull.Success, pull.Error);
                Assert.Contains("from clone", File.ReadAllText(Path.Combine(root, "a.txt")));
                Assert.True(GitService.Sync(root).Success);
                Assert.False(GitService.Push(Path.Combine(root, "missing-folder")).Success);
            }
            finally
            {
                DeleteDirectory(root);
                DeleteDirectory(bare);
                DeleteDirectory(clone);
            }
        }

        /// <summary>
        /// Tests that service resolves git hub urls pull requests and failures safely
        /// </summary>
        [Fact]
        public void Service_ResolvesGitHubUrlsPullRequestsAndFailuresSafely()
        {
            if (!GitService.IsAvailable)
            {
                return;
            }

            string root = CreateRepository("alis-git-github-");
            try
            {
                Assert.False(GitService.TryGetGitHubWebUrl(root, out _, out string noRemote));
                Assert.Contains("origin", noRemote);
                Assert.True(RunGit(root, "remote", "add", "origin", "git@github.com:owner/project.git"));
                Assert.True(GitService.TryGetGitHubWebUrl(root, out string webUrl, out string error), error);
                Assert.Equal("https://github.com/owner/project", webUrl);
                Assert.Equal("https://github.com/owner/project/compare/main...feature%2Ftest?expand=1",
                    GitService.BuildPullRequestUrl(webUrl, "feature/test", "main"));
                Assert.Equal("https://github.com/owner/project/commit/abc123",
                    GitService.BuildCommitUrl(webUrl, "abc123"));
                Assert.Equal(string.Empty, GitService.BuildPullRequestUrl(string.Empty, "a", "b"));
                Assert.Equal(string.Empty, GitService.BuildCommitUrl(webUrl, " "));
                string baseBranch = GitService.ResolveDefaultBaseBranch(root);
                Assert.False(string.IsNullOrWhiteSpace(baseBranch));

                Assert.True(RunGit(root, "remote", "set-url", "origin", "https://gitlab.com/owner/project.git"));
                Assert.False(GitService.TryGetGitHubWebUrl(root, out _, out string notGithub));
                Assert.Contains("not hosted on GitHub", notGithub);
            }
            finally
            {
                DeleteDirectory(root);
            }
        }

        /// <summary>
        /// Tests that service handles missing folders and non repositories without throwing
        /// </summary>
        [Fact]
        public void Service_HandlesMissingFoldersAndNonRepositoriesWithoutThrowing()
        {
            string missing = Path.Combine(Path.GetTempPath(), "alis-missing-" + Guid.NewGuid().ToString("N"));
            GitStatusResult missingStatus = GitService.GetStatus(missing);
            Assert.False(missingStatus.IsRepository);
            Assert.False(missingStatus.Success);
            Assert.False(string.IsNullOrWhiteSpace(missingStatus.Error));
            Assert.False(GitService.TryGetRepositoryRoot(missing, out _, out _));

            string plain = Path.Combine(Path.GetTempPath(), "alis-plain-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(plain);
            try
            {
                GitStatusResult plainStatus = GitService.GetStatus(plain);
                Assert.False(plainStatus.IsRepository);
                Assert.False(plainStatus.Success);
                Assert.False(GitService.StageAll(plain).Success);
                Assert.False(GitService.Commit(plain, "message").Success);
                Assert.False(GitService.CreateBranch(plain, "branch").Success);
                Assert.False(GitService.Push(plain).Success);
                Assert.Empty(GitService.GetBranches(plain, out _));
                Assert.Empty(GitService.GetHistory(plain, out _));
                Assert.Equal(string.Empty, GitService.GetRemoteUrl(plain));
                Assert.False(GitService.TryGetGitHubWebUrl(plain, out _, out _));
            }
            finally
            {
                DeleteDirectory(plain);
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
        /// Creates the repository using the specified prefix
        /// </summary>
        /// <param name="prefix">The prefix</param>
        /// <returns>The root</returns>
        private static string CreateRepository(string prefix)
        {
            string root = Path.Combine(Path.GetTempPath(), prefix + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            Assert.True(RunGit(root, "init", "-q"));
            Assert.True(RunGit(root, "config", "user.name", "Tester"));
            Assert.True(RunGit(root, "config", "user.email", "tester@example.com"));
            File.WriteAllText(Path.Combine(root, "a.txt"), "initial\n");
            Assert.True(RunGit(root, "add", "a.txt"));
            Assert.True(RunGit(root, "commit", "-q", "-m", "initial"));
            return root;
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
                if (Directory.Exists(path))
                {
                    // Clear read-only flags git may leave on object files.
                    foreach (string file in Directory.GetFiles(path, "*", SearchOption.AllDirectories))
                    {
                        File.SetAttributes(file, FileAttributes.Normal);
                    }

                    Directory.Delete(path, true);
                }
            }
            catch
            {
                // Best-effort temp cleanup.
            }
        }
    }
}
