using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Alis.App.Engine.Editor
{
    /// <summary>State of a changed file in the Git working tree/index.</summary>
    public enum GitFileState
    {
        /// <summary>
        /// The modified git file state
        /// </summary>
        Modified,
        /// <summary>
        /// The added git file state
        /// </summary>
        Added,
        /// <summary>
        /// The deleted git file state
        /// </summary>
        Deleted,
        /// <summary>
        /// The renamed git file state
        /// </summary>
        Renamed,
        /// <summary>
        /// The copied git file state
        /// </summary>
        Copied,
        /// <summary>
        /// The untracked git file state
        /// </summary>
        Untracked,
        /// <summary>
        /// The conflicted git file state
        /// </summary>
        Conflicted,
        /// <summary>
        /// The type changed git file state
        /// </summary>
        TypeChanged,
        /// <summary>
        /// The unknown git file state
        /// </summary>
        Unknown
    }

    /// <summary>Result of running a git command without throwing.</summary>
    public sealed class GitCommandResult
    {
        /// <summary>Gets whether the command exited successfully.</summary>
        public bool Success { get; internal set; }

        /// <summary>Gets the process exit code.</summary>
        public int ExitCode { get; internal set; }

        /// <summary>Gets captured standard output.</summary>
        public string Output { get; internal set; } = string.Empty;

        /// <summary>Gets captured standard error.</summary>
        public string Error { get; internal set; } = string.Empty;

        /// <summary>Gets a compact one-line summary suitable for status bars.</summary>
        public string Summary
        {
            get
            {
                string source = Success ? Output : string.IsNullOrWhiteSpace(Error) ? Output : Error;
                string[] lines = (source ?? string.Empty).Split(new[] {'\r', '\n'}, StringSplitOptions.RemoveEmptyEntries);
                for (int i = lines.Length - 1; i >= 0; i--)
                {
                    string line = lines[i].Trim();
                    if (line.Length > 0)
                    {
                        return line;
                    }
                }

                return Success ? "OK" : "Git command failed.";
            }
        }

        /// <summary>Creates a successful result.</summary>
        public static GitCommandResult Ok(string output = "") =>
            new GitCommandResult {Success = true, ExitCode = 0, Output = output ?? string.Empty};

        /// <summary>Creates a failed result with a human-readable error.</summary>
        public static GitCommandResult Fail(string error, int exitCode = 1) =>
            new GitCommandResult {Success = false, ExitCode = exitCode, Error = error ?? string.Empty};
    }

    /// <summary>One changed file reported by <c>git status --porcelain</c>.</summary>
    public sealed class GitFileChange
    {
        /// <summary>Gets the repository-relative path.</summary>
        public string Path { get; internal set; } = string.Empty;

        /// <summary>Gets the original path for renames/copies, if any.</summary>
        public string OriginalPath { get; internal set; } = string.Empty;

        /// <summary>Gets the index status character.</summary>
        public char IndexStatus { get; internal set; } = ' ';

        /// <summary>Gets the working-tree status character.</summary>
        public char WorkTreeStatus { get; internal set; } = ' ';

        /// <summary>Gets whether the change has staged content.</summary>
        public bool IsStaged { get; internal set; }

        /// <summary>Gets whether the change has unstaged/untracked content.</summary>
        public bool IsUnstaged { get; internal set; }

        /// <summary>Gets the parsed file state.</summary>
        public GitFileState State { get; internal set; }

        /// <summary>Gets the two-character porcelain status code.</summary>
        public string StatusCode => new string(new[] {IndexStatus, WorkTreeStatus});

        /// <summary>Gets a display label including rename/copy source when present.</summary>
        public string DisplayPath => string.IsNullOrEmpty(OriginalPath) ? Path : Path + " ← " + OriginalPath;
    }

    /// <summary>Snapshot of repository status and branch tracking information.</summary>
    public sealed class GitStatusResult
    {
        /// <summary>Gets whether the command succeeded.</summary>
        public bool Success { get; internal set; }

        /// <summary>Gets whether the path belongs to a Git repository.</summary>
        public bool IsRepository { get; internal set; }

        /// <summary>Gets the repository top-level directory.</summary>
        public string RepositoryRoot { get; internal set; } = string.Empty;

        /// <summary>Gets the current branch name (empty when detached).</summary>
        public string Branch { get; internal set; } = string.Empty;

        /// <summary>Gets the configured upstream branch, if any.</summary>
        public string Upstream { get; internal set; } = string.Empty;

        /// <summary>Gets the number of commits ahead of upstream.</summary>
        public int Ahead { get; internal set; }

        /// <summary>Gets the number of commits behind upstream.</summary>
        public int Behind { get; internal set; }

        /// <summary>Gets whether HEAD is detached.</summary>
        public bool IsDetached { get; internal set; }

        /// <summary>Gets an error message when opening/status failed.</summary>
        public string Error { get; internal set; } = string.Empty;

        /// <summary>Gets every changed file in the working tree.</summary>
        public List<GitFileChange> Changes { get; } = new List<GitFileChange>();

        /// <summary>Gets how many changes include staged content.</summary>
        public int StagedCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Changes.Count; i++)
                {
                    if (Changes[i].IsStaged)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>Gets how many changes include unstaged/untracked content.</summary>
        public int UnstagedCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Changes.Count; i++)
                {
                    if (Changes[i].IsUnstaged)
                    {
                        count++;
                    }
                }

                return count;
            }
        }
    }

    /// <summary>Branch entry for local and remote branches.</summary>
    public sealed class GitBranchInfo
    {
        /// <summary>Gets the short branch name.</summary>
        public string Name { get; internal set; } = string.Empty;

        /// <summary>Gets the full ref name.</summary>
        public string FullName { get; internal set; } = string.Empty;

        /// <summary>Gets whether this is the checked-out branch.</summary>
        public bool IsCurrent { get; internal set; }

        /// <summary>Gets whether this is a remote-tracking branch.</summary>
        public bool IsRemote { get; internal set; }

        /// <summary>Gets the upstream branch name, if configured.</summary>
        public string Upstream { get; internal set; } = string.Empty;

        /// <summary>Gets the abbreviated tip commit hash.</summary>
        public string ShortHash { get; internal set; } = string.Empty;

        /// <summary>Gets the tip commit subject.</summary>
        public string Subject { get; internal set; } = string.Empty;
    }

    /// <summary>One commit entry in the history view.</summary>
    public sealed class GitCommitInfo
    {
        /// <summary>Gets the full commit hash.</summary>
        public string Hash { get; internal set; } = string.Empty;

        /// <summary>Gets the abbreviated commit hash.</summary>
        public string ShortHash { get; internal set; } = string.Empty;

        /// <summary>Gets the author name.</summary>
        public string Author { get; internal set; } = string.Empty;

        /// <summary>Gets the author email.</summary>
        public string AuthorEmail { get; internal set; } = string.Empty;

        /// <summary>Gets the ISO-8601 author date.</summary>
        public string Date { get; internal set; } = string.Empty;

        /// <summary>Gets decorated refs (branches/tags/HEAD).</summary>
        public string Refs { get; internal set; } = string.Empty;

        /// <summary>Gets the commit subject line.</summary>
        public string Subject { get; internal set; } = string.Empty;
    }

    /// <summary>One file touched by a commit, as reported by <c>git show --name-status</c>.</summary>
    public sealed class GitCommitFileChange
    {
        /// <summary>Gets the status letter or status pair (for example <c>M</c> or <c>R100</c>).</summary>
        public string Status { get; internal set; } = string.Empty;

        /// <summary>Gets the repository-relative path (or rename source/target pair).</summary>
        public string Path { get; internal set; } = string.Empty;
    }

    /// <summary>
    ///     Safe, dependency-free Git/GitHub integration built on the system <c>git</c> CLI.
    ///     Every operation is non-throwing, uses argument lists (no shell expansion), disables
    ///     interactive prompts and reports failures as data so editor UI can continue rendering.
    /// </summary>
    public static class GitService
    {
        /// <summary>
        /// The revision
        /// </summary>
        private static int _revision;
        /// <summary>
        /// The availability checked
        /// </summary>
        private static bool _availabilityChecked;
        /// <summary>
        /// The available
        /// </summary>
        private static bool _available;

        /// <summary>Gets a monotonically increasing revision bumped after every mutating operation.</summary>
        public static int Revision => Volatile.Read(ref _revision);

        /// <summary>Bumps the shared revision so open Git windows refresh their cached snapshots.</summary>
        public static void NotifyChanged()
        {
            Interlocked.Increment(ref _revision);
        }

        /// <summary>Gets whether the system git executable is available.</summary>
        public static bool IsAvailable
        {
            get
            {
                if (_availabilityChecked)
                {
                    return _available;
                }

                _availabilityChecked = true;
                _available = !IsBrowser() && RunRaw(Environment.CurrentDirectory, new[] {"--version"}, 5000).Success;
                return _available;
            }
        }

        /// <summary>Resolves the repository top-level directory for a path inside a repository.</summary>
        public static bool TryGetRepositoryRoot(string path, out string repositoryRoot, out string error)
        {
            repositoryRoot = string.Empty;
            error = string.Empty;
            if (IsBrowser())
            {
                error = "Git is not available in the browser.";
                return false;
            }

            if (!IsAvailable)
            {
                error = "Git is not available. Install git and ensure it is on PATH.";
                return false;
            }

            string workingDirectory = ResolveWorkingDirectory(path);
            if (workingDirectory.Length == 0)
            {
                error = "Project path does not exist.";
                return false;
            }

            GitCommandResult result = RunRaw(workingDirectory, new[] {"rev-parse", "--show-toplevel"}, 10000);
            if (!result.Success || string.IsNullOrWhiteSpace(result.Output))
            {
                error = "Not a Git repository.";
                return false;
            }

            string[] lines = result.Output.Split(new[] {'\r', '\n'}, StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length == 0)
            {
                error = "Not a Git repository.";
                return false;
            }

            repositoryRoot = lines[0].Trim();
            if (repositoryRoot.Length == 0)
            {
                error = "Not a Git repository.";
                return false;
            }

            return true;
        }

        /// <summary>Initializes a new Git repository in an existing project folder.</summary>
        public static GitCommandResult Init(string path)
        {
            string directory = ResolveWorkingDirectory(path);
            if (directory.Length == 0)
            {
                return GitCommandResult.Fail("Project folder does not exist.");
            }

            GitCommandResult result = RunRaw(directory, new[] {"init"}, 15000);
            NotifyIfSuccess(result);
            return result;
        }

        /// <summary>Reads repository status, branch tracking and every changed file.</summary>
        public static GitStatusResult GetStatus(string path)
        {
            GitStatusResult status = new GitStatusResult();
            if (!TryGetRepositoryRoot(path, out string root, out string error))
            {
                status.Error = error;
                return status;
            }

            status.RepositoryRoot = root;
            status.IsRepository = true;
            GitCommandResult result = RunRaw(root,
                new[] {"-c", "core.quotepath=false", "status", "--porcelain=v1", "-z", "-b"}, 15000);
            if (!result.Success)
            {
                status.Error = string.IsNullOrWhiteSpace(result.Error) ? result.Summary : result.Error.Trim();
                return status;
            }

            ParseStatus(result.Output, status);
            status.Success = true;
            return status;
        }

        /// <summary>Stages one changed file (all hunks in that path).</summary>
        public static GitCommandResult Stage(string repositoryRoot, string filePath)
        {
            GitCommandResult result = RunRaw(repositoryRoot, new[] {"add", "--", filePath ?? string.Empty}, 15000);
            NotifyIfSuccess(result);
            return result;
        }

        /// <summary>Stages every change in the repository.</summary>
        public static GitCommandResult StageAll(string repositoryRoot)
        {
            GitCommandResult result = RunRaw(repositoryRoot, new[] {"add", "-A"}, 30000);
            NotifyIfSuccess(result);
            return result;
        }

        /// <summary>Removes one path from the index while keeping working-tree content.</summary>
        public static GitCommandResult Unstage(string repositoryRoot, string filePath)
        {
            string path = filePath ?? string.Empty;
            GitCommandResult result = RunRaw(repositoryRoot, new[] {"restore", "--staged", "--", path}, 10000);
            if (result.Success)
            {
                NotifyChanged();
                return result;
            }

            result = RunRaw(repositoryRoot, new[] {"reset", "-q", "HEAD", "--", path}, 10000);
            if (result.Success)
            {
                NotifyChanged();
                return result;
            }

            result = RunRaw(repositoryRoot, new[] {"rm", "--cached", "-q", "--ignore-unmatch", "--", path}, 10000);
            NotifyIfSuccess(result);
            return result;
        }

        /// <summary>Removes every path from the index while keeping working-tree content.</summary>
        public static GitCommandResult UnstageAll(string repositoryRoot)
        {
            GitCommandResult result = RunRaw(repositoryRoot, new[] {"reset", "-q", "HEAD", "--", "."}, 15000);
            if (!result.Success)
            {
                result = RunRaw(repositoryRoot, new[] {"restore", "--staged", "."}, 15000);
            }

            if (!result.Success)
            {
                result = RunRaw(repositoryRoot, new[] {"rm", "-r", "--cached", "-q", "--ignore-unmatch", "."}, 15000);
            }

            NotifyIfSuccess(result);
            return result;
        }

        /// <summary>Discards working-tree changes for a path (restores tracked files or cleans untracked ones).</summary>
        public static GitCommandResult Discard(string repositoryRoot, string filePath)
        {
            string path = filePath ?? string.Empty;
            GitCommandResult tracked = RunRaw(repositoryRoot, new[] {"ls-files", "--error-unmatch", "--", path}, 10000);
            GitCommandResult result;
            if (!tracked.Success)
            {
                result = RunRaw(repositoryRoot, new[] {"clean", "-f", "--", path}, 15000);
            }
            else
            {
                result = RunRaw(repositoryRoot, new[] {"restore", "--worktree", "--", path}, 15000);
                if (!result.Success)
                {
                    result = RunRaw(repositoryRoot, new[] {"checkout", "--", path}, 15000);
                }
            }

            NotifyIfSuccess(result);
            return result;
        }

        /// <summary>Creates a commit from currently staged changes.</summary>
        public static GitCommandResult Commit(string repositoryRoot, string message)
        {
            string commitMessage = (message ?? string.Empty).Trim();
            if (commitMessage.Length == 0)
            {
                return GitCommandResult.Fail("Commit message is required.");
            }

            GitCommandResult result = RunRaw(repositoryRoot, new[] {"commit", "-m", commitMessage}, 30000);
            NotifyIfSuccess(result);
            return result;
        }

        /// <summary>Stages all changes and commits them in one operation.</summary>
        public static GitCommandResult CommitAll(string repositoryRoot, string message)
        {
            GitCommandResult staged = StageAll(repositoryRoot);
            if (!staged.Success)
            {
                return staged;
            }

            return Commit(repositoryRoot, message);
        }

        /// <summary>Returns local and remote-tracking branches sorted by recent commits.</summary>
        public static List<GitBranchInfo> GetBranches(string repositoryRoot, out string error)
        {
            error = string.Empty;
            List<GitBranchInfo> branches = new List<GitBranchInfo>();
            string format = "%(refname)\u001f%(refname:short)\u001f%(HEAD)\u001f%(upstream:short)\u001f%(objectname:short)\u001f%(subject)";
            GitCommandResult result = RunRaw(repositoryRoot,
                new[]
                {
                    "for-each-ref", "--sort=-committerdate", "--format=" + format, "refs/heads", "refs/remotes"
                }, 15000);
            if (!result.Success)
            {
                error = string.IsNullOrWhiteSpace(result.Error) ? result.Summary : result.Error.Trim();
                return branches;
            }

            string[] lines = result.Output.Split(new[] {'\r', '\n'}, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string[] fields = lines[i].Split('\u001f');
                if (fields.Length < 6)
                {
                    continue;
                }

                string fullName = fields[0].Trim();
                string name = fields[1].Trim();
                if (name.Length == 0 || name.EndsWith("/HEAD", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                branches.Add(new GitBranchInfo
                {
                    FullName = fullName,
                    Name = name,
                    IsCurrent = string.Equals(fields[2].Trim(), "*", StringComparison.Ordinal),
                    IsRemote = fullName.StartsWith("refs/remotes/", StringComparison.Ordinal),
                    Upstream = fields[3].Trim(),
                    ShortHash = fields[4].Trim(),
                    Subject = fields[5].Trim()
                });
            }

            return branches;
        }

        /// <summary>Returns recent commits in reverse chronological order.</summary>
        public static List<GitCommitInfo> GetHistory(string repositoryRoot, out string error) =>
            GetHistory(repositoryRoot, 100, false, out error);

        /// <summary>Returns recent commits in reverse chronological order with limit/branch filtering.</summary>
        public static List<GitCommitInfo> GetHistory(string repositoryRoot, int limit, bool allBranches,
            out string error) => GetHistory(repositoryRoot, limit, allBranches, string.Empty, out error);

        /// <summary>
        ///     Returns recent commits in reverse chronological order, optionally scoped to one ref or tag.
        /// </summary>
        public static List<GitCommitInfo> GetHistory(string repositoryRoot, int limit, bool allBranches,
            string revision, out string error)
        {
            error = string.Empty;
            List<GitCommitInfo> commits = new List<GitCommitInfo>();
            int safeLimit = Math.Max(1, Math.Min(limit, 1000));
            List<string> args = new List<string>
            {
                "log", "--max-count=" + safeLimit, "--date=iso-strict", "--decorate=short",
                "--pretty=format:%H%x1f%h%x1f%an%x1f%ae%x1f%ad%x1f%D%x1f%s%x1e"
            };
            if (allBranches)
            {
                args.Add("--all");
            }
            else if (!string.IsNullOrWhiteSpace(revision))
            {
                args.Add(revision.Trim());
            }

            GitCommandResult result = RunRaw(repositoryRoot, args.ToArray(), 20000);
            if (!result.Success)
            {
                string message = result.Error ?? string.Empty;
                if (message.IndexOf("does not have any commits yet", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    message.IndexOf("unknown revision", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    message.IndexOf("bad default revision", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return commits;
                }

                error = string.IsNullOrWhiteSpace(message) ? result.Summary : message.Trim();
                return commits;
            }

            string[] records = result.Output.Split('\u001e');
            for (int i = 0; i < records.Length; i++)
            {
                string record = records[i].Trim('\r', '\n');
                if (record.Length == 0)
                {
                    continue;
                }

                string[] fields = record.Split('\u001f');
                if (fields.Length < 7)
                {
                    continue;
                }

                commits.Add(new GitCommitInfo
                {
                    Hash = fields[0].Trim(),
                    ShortHash = fields[1].Trim(),
                    Author = fields[2].Trim(),
                    AuthorEmail = fields[3].Trim(),
                    Date = fields[4].Trim(),
                    Refs = fields[5].Trim(),
                    Subject = fields[6].Trim()
                });
            }

            return commits;
        }

        /// <summary>Returns the files changed by a commit using <c>git show --name-status</c>.</summary>
        public static List<GitCommitFileChange> GetCommitFiles(string repositoryRoot, string hash, out string error)
        {
            error = string.Empty;
            List<GitCommitFileChange> files = new List<GitCommitFileChange>();
            string commit = (hash ?? string.Empty).Trim();
            if (commit.Length == 0 || commit.StartsWith("-", StringComparison.Ordinal))
            {
                return files;
            }

            GitCommandResult result = RunRaw(repositoryRoot,
                new[] {"show", "--no-color", "--name-status", "--format=", commit}, 15000);
            if (!result.Success)
            {
                error = string.IsNullOrWhiteSpace(result.Error) ? result.Summary : result.Error.Trim();
                return files;
            }

            string[] lines = (result.Output ?? string.Empty).Split(new[] {'\r', '\n'},
                StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                int tab = line.IndexOf('\t');
                if (tab <= 0)
                {
                    continue;
                }

                string status = line.Substring(0, tab).Trim();
                string path = line.Substring(tab + 1).Trim();
                int secondTab = path.IndexOf('\t');
                if (secondTab > 0)
                {
                    path = path.Substring(0, secondTab).Trim() + " <- " + path.Substring(secondTab + 1).Trim();
                }

                if (path.Length == 0)
                {
                    continue;
                }

                files.Add(new GitCommitFileChange {Status = status, Path = path});
            }

            return files;
        }

        /// <summary>Returns a unified diff for one path, optionally from the index.</summary>
        public static string GetDiff(string repositoryRoot, string filePath, bool staged, out string error)
        {
            error = string.Empty;
            List<string> args = new List<string> {"diff", "--no-color", "--unified=3"};
            if (staged)
            {
                args.Add("--cached");
            }

            args.Add("--");
            args.Add(filePath ?? string.Empty);
            GitCommandResult result = RunRaw(repositoryRoot, args.ToArray(), 15000);
            if (!result.Success)
            {
                error = string.IsNullOrWhiteSpace(result.Error) ? result.Summary : result.Error.Trim();
                return string.Empty;
            }

            return result.Output;
        }

        /// <summary>Creates and checks out a new branch.</summary>
        public static GitCommandResult CreateBranch(string repositoryRoot, string branchName)
        {
            string name = (branchName ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                return GitCommandResult.Fail("Branch name is required.");
            }

            GitCommandResult valid = RunRaw(repositoryRoot, new[] {"check-ref-format", "--branch", name}, 10000);
            if (!valid.Success)
            {
                return GitCommandResult.Fail("Invalid branch name: " + name);
            }

            GitCommandResult result = RunRaw(repositoryRoot, new[] {"checkout", "-b", name}, 30000);
            NotifyIfSuccess(result);
            return result;
        }

        /// <summary>Checks out an existing local or remote-tracking branch.</summary>
        public static GitCommandResult Checkout(string repositoryRoot, string branchName)
        {
            string name = (branchName ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                return GitCommandResult.Fail("Branch name is required.");
            }

            GitCommandResult result = RunRaw(repositoryRoot, new[] {"checkout", name}, 30000);
            NotifyIfSuccess(result);
            return result;
        }

        /// <summary>Deletes a local branch (safe delete unless <paramref name="force" /> is true).</summary>
        public static GitCommandResult DeleteBranch(string repositoryRoot, string branchName, bool force = false)
        {
            string name = (branchName ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                return GitCommandResult.Fail("Branch name is required.");
            }

            GitCommandResult result = RunRaw(repositoryRoot, new[] {"branch", force ? "-D" : "-d", name}, 15000);
            NotifyIfSuccess(result);
            return result;
        }

        /// <summary>Merges a branch into the current branch.</summary>
        public static GitCommandResult Merge(string repositoryRoot, string branchName)
        {
            string name = (branchName ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                return GitCommandResult.Fail("Branch name is required.");
            }

            GitCommandResult result = RunRaw(repositoryRoot, new[] {"merge", "--no-edit", name}, 60000);
            NotifyIfSuccess(result);
            return result;
        }

        /// <summary>Fetches remotes and prunes deleted remote-tracking branches.</summary>
        public static GitCommandResult Fetch(string repositoryRoot)
        {
            GitCommandResult result = RunRaw(repositoryRoot, new[] {"fetch", "--prune", "--tags"}, 60000);
            NotifyIfSuccess(result);
            return result;
        }

        /// <summary>Pulls upstream changes with fast-forward only protection.</summary>
        public static GitCommandResult Pull(string repositoryRoot)
        {
            GitCommandResult result = RunRaw(repositoryRoot, new[] {"pull", "--ff-only"}, 60000);
            NotifyIfSuccess(result);
            return result;
        }

        /// <summary>Pushes the current branch, setting origin/upstream on first push.</summary>
        public static GitCommandResult Push(string repositoryRoot)
        {
            GitCommandResult upstream = RunRaw(repositoryRoot,
                new[] {"rev-parse", "--abbrev-ref", "--symbolic-full-name", "@{u}"}, 5000);
            GitCommandResult result;
            if (upstream.Success && !string.IsNullOrWhiteSpace(upstream.Output))
            {
                result = RunRaw(repositoryRoot, new[] {"push"}, 60000);
            }
            else
            {
                GitCommandResult branch = RunRaw(repositoryRoot,
                    new[] {"rev-parse", "--abbrev-ref", "HEAD"}, 5000);
                string name = branch.Success ? branch.Output.Trim() : string.Empty;
                if (name.Length == 0 || string.Equals(name, "HEAD", StringComparison.Ordinal))
                {
                    return GitCommandResult.Fail("Cannot push a detached HEAD. Checkout a branch first.");
                }

                result = RunRaw(repositoryRoot, new[] {"push", "-u", "origin", name}, 60000);
            }

            NotifyIfSuccess(result);
            return result;
        }

        /// <summary>Pulls then pushes the current branch.</summary>
        public static GitCommandResult Sync(string repositoryRoot)
        {
            GitCommandResult pull = Pull(repositoryRoot);
            if (!pull.Success)
            {
                return pull;
            }

            GitCommandResult push = Push(repositoryRoot);
            if (!push.Success)
            {
                return push;
            }

            return GitCommandResult.Ok((pull.Output ?? string.Empty) + "\n" + (push.Output ?? string.Empty));
        }

        /// <summary>Reads the URL of a remote (origin by default).</summary>
        public static string GetRemoteUrl(string repositoryRoot, string remoteName = "origin")
        {
            string remote = string.IsNullOrWhiteSpace(remoteName) ? "origin" : remoteName.Trim();
            GitCommandResult result = RunRaw(repositoryRoot, new[] {"remote", "get-url", remote}, 5000);
            if (result.Success && !string.IsNullOrWhiteSpace(result.Output))
            {
                return result.Output.Trim();
            }

            result = RunRaw(repositoryRoot, new[] {"config", "--get", "remote." + remote + ".url"}, 5000);
            return result.Success ? result.Output.Trim() : string.Empty;
        }

        /// <summary>Converts the origin remote into a browsable GitHub HTTPS URL when possible.</summary>
        public static bool TryGetGitHubWebUrl(string repositoryRoot, out string webUrl, out string error)
        {
            webUrl = string.Empty;
            error = string.Empty;
            string remote = GetRemoteUrl(repositoryRoot);
            if (remote.Length == 0)
            {
                error = "No origin remote is configured.";
                return false;
            }

            if (!TryParseRemoteUrl(remote, out string host, out string path))
            {
                error = "Unsupported remote URL: " + remote;
                return false;
            }

            if (host.IndexOf("github", StringComparison.OrdinalIgnoreCase) < 0)
            {
                error = "Remote is not hosted on GitHub: " + host;
                return false;
            }

            path = path.Trim('/');
            if (path.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
            {
                path = path.Substring(0, path.Length - 4);
            }

            if (path.Length == 0)
            {
                error = "Remote does not include a repository path.";
                return false;
            }

            webUrl = "https://" + host + "/" + path;
            return true;
        }

        /// <summary>Builds a GitHub compare URL that opens a new pull request for the branch.</summary>
        public static string BuildPullRequestUrl(string repositoryUrl, string branch, string baseBranch)
        {
            string repo = (repositoryUrl ?? string.Empty).Trim().TrimEnd('/');
            string head = (branch ?? string.Empty).Trim();
            string baseRef = (baseBranch ?? string.Empty).Trim();
            if (repo.Length == 0 || head.Length == 0 || baseRef.Length == 0)
            {
                return string.Empty;
            }

            return repo + "/compare/" + Uri.EscapeDataString(baseRef) + "..." + Uri.EscapeDataString(head) +
                   "?expand=1";
        }

        /// <summary>Builds the GitHub web URL for a commit hash.</summary>
        public static string BuildCommitUrl(string repositoryUrl, string hash)
        {
            string repo = (repositoryUrl ?? string.Empty).Trim().TrimEnd('/');
            string commit = (hash ?? string.Empty).Trim();
            return repo.Length == 0 || commit.Length == 0 ? string.Empty : repo + "/commit/" + commit;
        }

        /// <summary>Resolves the default base branch for pull requests (origin/HEAD, main or master).</summary>
        public static string ResolveDefaultBaseBranch(string repositoryRoot)
        {
            GitCommandResult result = RunRaw(repositoryRoot,
                new[] {"symbolic-ref", "--short", "refs/remotes/origin/HEAD"}, 5000);
            if (result.Success && !string.IsNullOrWhiteSpace(result.Output))
            {
                string name = result.Output.Trim();
                int slash = name.IndexOf('/');
                if (slash >= 0 && slash + 1 < name.Length)
                {
                    return name.Substring(slash + 1);
                }
            }

            string error;
            List<GitBranchInfo> branches = GetBranches(repositoryRoot, out error);
            bool hasMaster = false;
            for (int i = 0; i < branches.Count; i++)
            {
                GitBranchInfo branch = branches[i];
                if (branch.IsRemote)
                {
                    continue;
                }

                if (string.Equals(branch.Name, "main", StringComparison.OrdinalIgnoreCase))
                {
                    return "main";
                }

                if (string.Equals(branch.Name, "master", StringComparison.OrdinalIgnoreCase))
                {
                    hasMaster = true;
                }
            }

            return hasMaster ? "master" : "main";
        }

        /// <summary>
        /// Parses the status using the specified output
        /// </summary>
        /// <param name="output">The output</param>
        /// <param name="status">The status</param>
        private static void ParseStatus(string output, GitStatusResult status)
        {
            string[] tokens = (output ?? string.Empty).Split('\0');
            for (int i = 0; i < tokens.Length; i++)
            {
                string token = tokens[i];
                if (token.Length == 0)
                {
                    continue;
                }

                if (token.StartsWith("## ", StringComparison.Ordinal))
                {
                    ParseBranchHeader(token.Substring(3), status);
                    continue;
                }

                if (token.Length < 3)
                {
                    continue;
                }

                char index = token[0];
                char workTree = token[1];
                string filePath = token.Substring(3);
                string original = string.Empty;
                if ((index == 'R' || index == 'C' || workTree == 'R' || workTree == 'C') &&
                    i + 1 < tokens.Length)
                {
                    original = tokens[++i];
                }

                status.Changes.Add(new GitFileChange
                {
                    Path = filePath,
                    OriginalPath = original,
                    IndexStatus = index,
                    WorkTreeStatus = workTree,
                    IsStaged = index != ' ' && index != '?' && index != '!',
                    IsUnstaged = workTree != ' ' || index == '?',
                    State = ResolveFileState(index, workTree)
                });
            }
        }

        /// <summary>
        /// Parses the branch header using the specified header
        /// </summary>
        /// <param name="header">The header</param>
        /// <param name="status">The status</param>
        private static void ParseBranchHeader(string header, GitStatusResult status)
        {
            string text = (header ?? string.Empty).Trim();
            int bracket = text.LastIndexOf(" [", StringComparison.Ordinal);
            if (bracket >= 0 && text.EndsWith("]", StringComparison.Ordinal))
            {
                string tracking = text.Substring(bracket + 2, text.Length - bracket - 3);
                status.Ahead = ParseTrackingCount(tracking, "ahead ");
                status.Behind = ParseTrackingCount(tracking, "behind ");
                text = text.Substring(0, bracket).Trim();
            }

            if (text.StartsWith("HEAD (no branch)", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(text, "HEAD", StringComparison.OrdinalIgnoreCase))
            {
                status.IsDetached = true;
                status.Branch = string.Empty;
                return;
            }

            if (text.StartsWith("No commits yet on ", StringComparison.OrdinalIgnoreCase))
            {
                status.Branch = text.Substring("No commits yet on ".Length).Trim();
                return;
            }

            if (text.StartsWith("Initial commit on ", StringComparison.OrdinalIgnoreCase))
            {
                status.Branch = text.Substring("Initial commit on ".Length).Trim();
                return;
            }

            int dots = text.IndexOf("...", StringComparison.Ordinal);
            if (dots >= 0)
            {
                status.Branch = text.Substring(0, dots).Trim();
                string upstream = text.Substring(dots + 3).Trim();
                int gone = upstream.IndexOf(" [", StringComparison.Ordinal);
                if (gone >= 0)
                {
                    upstream = upstream.Substring(0, gone).Trim();
                }

                status.Upstream = upstream;
                return;
            }

            if (text.StartsWith("HEAD detached at ", StringComparison.OrdinalIgnoreCase))
            {
                status.IsDetached = true;
                status.Branch = string.Empty;
                return;
            }

            status.Branch = text;
        }

        /// <summary>
        /// Parses the tracking count using the specified tracking
        /// </summary>
        /// <param name="tracking">The tracking</param>
        /// <param name="label">The label</param>
        /// <returns>The int</returns>
        private static int ParseTrackingCount(string tracking, string label)
        {
            int start = tracking.IndexOf(label, StringComparison.OrdinalIgnoreCase);
            if (start < 0)
            {
                return 0;
            }

            start += label.Length;
            int end = start;
            while (end < tracking.Length && char.IsDigit(tracking[end]))
            {
                end++;
            }

            return end > start && int.TryParse(tracking.Substring(start, end - start), out int value) ? value : 0;
        }

        /// <summary>
        /// Resolves the file state using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <param name="workTree">The work tree</param>
        /// <returns>The git file state</returns>
        private static GitFileState ResolveFileState(char index, char workTree)
        {
            if (index == '?' && workTree == '?')
            {
                return GitFileState.Untracked;
            }

            if (index == 'U' || workTree == 'U' ||
                (index == 'A' && workTree == 'A') || (index == 'D' && workTree == 'D'))
            {
                return GitFileState.Conflicted;
            }

            char code = index != ' ' ? index : workTree;
            switch (code)
            {
                case 'A':
                    return GitFileState.Added;
                case 'D':
                    return GitFileState.Deleted;
                case 'R':
                    return GitFileState.Renamed;
                case 'C':
                    return GitFileState.Copied;
                case 'T':
                    return GitFileState.TypeChanged;
                case 'M':
                    return GitFileState.Modified;
                default:
                    return GitFileState.Unknown;
            }
        }

        /// <summary>
        /// Tries the parse remote url using the specified remote
        /// </summary>
        /// <param name="remote">The remote</param>
        /// <param name="host">The host</param>
        /// <param name="path">The path</param>
        /// <returns>The bool</returns>
        private static bool TryParseRemoteUrl(string remote, out string host, out string path)
        {
            host = string.Empty;
            path = string.Empty;
            string value = (remote ?? string.Empty).Trim();
            if (value.Length == 0)
            {
                return false;
            }

            if (value.StartsWith("git@", StringComparison.OrdinalIgnoreCase) ||
                value.StartsWith("ssh://", StringComparison.OrdinalIgnoreCase))
            {
                string remainder = value.StartsWith("ssh://", StringComparison.OrdinalIgnoreCase)
                    ? value.Substring("ssh://".Length)
                    : value.Substring("git@".Length);
                if (remainder.StartsWith("git@", StringComparison.OrdinalIgnoreCase))
                {
                    remainder = remainder.Substring(4);
                }

                int colon = remainder.IndexOf(':');
                int slash = remainder.IndexOf('/');
                int separator = colon >= 0 && (slash < 0 || colon < slash) ? colon : slash;
                if (separator <= 0 || separator + 1 >= remainder.Length)
                {
                    return false;
                }

                host = remainder.Substring(0, separator);
                path = remainder.Substring(separator + 1);
                return host.Length > 0 && path.Length > 0;
            }

            if (Uri.TryCreate(value, UriKind.Absolute, out Uri uri) &&
                (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            {
                host = uri.Host;
                path = uri.AbsolutePath.Trim('/');
                return host.Length > 0 && path.Length > 0;
            }

            return false;
        }

        /// <summary>
        /// Notifies the if success using the specified result
        /// </summary>
        /// <param name="result">The result</param>
        private static void NotifyIfSuccess(GitCommandResult result)
        {
            if (result != null && result.Success)
            {
                NotifyChanged();
            }
        }

        /// <summary>
        /// Resolves the working directory using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <returns>The string</returns>
        private static string ResolveWorkingDirectory(string path)
        {
            try
            {
                string candidate = (path ?? string.Empty).Trim();
                if (candidate.Length == 0)
                {
                    candidate = Environment.CurrentDirectory;
                }
                else if (File.Exists(candidate))
                {
                    candidate = Path.GetDirectoryName(candidate) ?? string.Empty;
                }

                if (candidate.Length == 0)
                {
                    return string.Empty;
                }

                string full = Path.GetFullPath(candidate);
                return Directory.Exists(full) ? full : string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        /// <summary>
        /// Runs the raw using the specified working directory
        /// </summary>
        /// <param name="workingDirectory">The working directory</param>
        /// <param name="arguments">The arguments</param>
        /// <param name="timeoutMs">The timeout ms</param>
        /// <returns>The git command result</returns>
        private static GitCommandResult RunRaw(string workingDirectory, IReadOnlyList<string> arguments, int timeoutMs)
        {
            if (IsBrowser())
            {
                return GitCommandResult.Fail("Git is not available in the browser.");
            }

            string directory = ResolveWorkingDirectory(workingDirectory);
            if (directory.Length == 0)
            {
                return GitCommandResult.Fail("Working directory does not exist.");
            }

            Process process = null;
            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = "git",
                    WorkingDirectory = directory,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                for (int i = 0; i < arguments.Count; i++)
                {
                    startInfo.ArgumentList.Add(arguments[i] ?? string.Empty);
                }

                startInfo.Environment["GIT_TERMINAL_PROMPT"] = "0";
                startInfo.Environment["GIT_PAGER"] = "cat";
                startInfo.Environment["PAGER"] = "cat";
                startInfo.Environment["LC_ALL"] = "C";

                process = new Process {StartInfo = startInfo};
                if (!process.Start())
                {
                    return GitCommandResult.Fail("Could not start git.");
                }

                Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync();
                Task<string> stderrTask = process.StandardError.ReadToEndAsync();
                bool exited = process.WaitForExit(timeoutMs);
                if (!exited)
                {
                    try
                    {
                        process.Kill(true);
                    }
                    catch
                    {
                        // Process already exited.
                    }

                    return GitCommandResult.Fail("Git command timed out.", -1);
                }

                try
                {
                    Task.WaitAll(new Task[] {stdoutTask, stderrTask}, 2000);
                }
                catch
                {
                    // Streams normally complete when the process exits.
                }

                string stdout = stdoutTask.IsCompleted ? stdoutTask.Result : string.Empty;
                string stderr = stderrTask.IsCompleted ? stderrTask.Result : string.Empty;
                return new GitCommandResult
                {
                    ExitCode = process.ExitCode,
                    Success = process.ExitCode == 0,
                    Output = stdout ?? string.Empty,
                    Error = stderr ?? string.Empty
                };
            }
            catch (Exception exception)
            {
                return GitCommandResult.Fail(exception.Message);
            }
            finally
            {
                process?.Dispose();
            }
        }

        /// <summary>
        /// Ises the browser
        /// </summary>
        /// <returns>The bool</returns>
        private static bool IsBrowser()
        {
#if NET5_0_OR_GREATER
            return OperatingSystem.IsBrowser();
#else
            return false;
#endif
        }
    }
}
