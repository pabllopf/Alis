using System;
using System.Collections.Generic;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Menus;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

namespace Alis.App.Engine.Windows
{
    /// <summary>
    ///     Git history and branches window: commit log, local/remote branches, branch creation,
    ///     checkout, merge, delete, fetch/pull/push/sync and GitHub links.
    /// </summary>
    public class HistoryWindow : IWindow
    {
        /// <summary>Window title.</summary>
        public static string WindowName => $"{FontAwesome5.History} {Loc.T("History & Branches")}###HistoryWindow";

        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _newBranchName = new UiTextBuffer(128);
        /// <summary>
        /// The git status result
        /// </summary>
        private GitStatusResult _status = new GitStatusResult();
        /// <summary>
        /// The git branch info
        /// </summary>
        private readonly List<GitBranchInfo> _branches = new List<GitBranchInfo>();
        /// <summary>
        /// The git commit info
        /// </summary>
        private readonly List<GitCommitInfo> _commits = new List<GitCommitInfo>();
        /// <summary>
        /// The loaded root
        /// </summary>
        private string _loadedRoot = "\0";
        /// <summary>
        /// The loaded revision
        /// </summary>
        private int _loadedRevision = -1;
        /// <summary>
        /// The all branches
        /// </summary>
        private bool _allBranches;
        /// <summary>
        /// The empty
        /// </summary>
        private string _selectedBranch = string.Empty;
        /// <summary>
        /// The selected commit
        /// </summary>
        private GitCommitInfo _selectedCommit;
        /// <summary>
        /// The empty
        /// </summary>
        private string _message = string.Empty;
        /// <summary>
        /// The message is error
        /// </summary>
        private bool _messageIsError;

        /// <summary>Initializes the history window for a space work.</summary>
        public HistoryWindow(SpaceWork spaceWork) => SpaceWork = spaceWork;

        /// <summary>Gets the owning space work.</summary>
        public SpaceWork SpaceWork { get; }

        /// <summary>Gets the last repository snapshot loaded by this window.</summary>
        public GitStatusResult Status => _status;

        /// <summary>Gets the last loaded branches.</summary>
        public IReadOnlyList<GitBranchInfo> Branches => _branches;

        /// <summary>Gets the last loaded commits.</summary>
        public IReadOnlyList<GitCommitInfo> Commits => _commits;

        /// <summary>Gets the last operation/error message shown by the window.</summary>
        public string Feedback => _message;

        /// <inheritdoc />
        public void Initialize()
        {
        }

        /// <inheritdoc />
        public void Start()
        {
        }

        /// <inheritdoc />
        public void Render()
        {
            bool open = ImGui.Begin(WindowName, ImGuiWindowFlags.NoCollapse);
            if (open)
            {
                EnsureLoaded();
                RenderHeader();
                RenderToolbar();
                ImGui.Separator();
                RenderContent();
                RenderFeedback();
            }

            ImGui.End();
        }

        /// <summary>
        /// Gets the value of the project path
        /// </summary>
        private string ProjectPath => SpaceWork?.Project.Path ?? string.Empty;

        /// <summary>
        /// Ensures the loaded
        /// </summary>
        private void EnsureLoaded()
        {
            string path = ProjectPath;
            int revision = GitService.Revision;
            if (!string.Equals(path, _loadedRoot, StringComparison.Ordinal) || revision != _loadedRevision)
            {
                Reload();
            }
        }

        /// <summary>Reloads status, branches and history.</summary>
        public void Reload()
        {
            string path = ProjectPath;
            _status = GitService.GetStatus(path);
            _loadedRoot = path;
            _loadedRevision = GitService.Revision;
            _branches.Clear();
            _commits.Clear();
            if (!_status.IsRepository)
            {
                _selectedBranch = string.Empty;
                _selectedCommit = null;
                return;
            }

            _branches.AddRange(GitService.GetBranches(_status.RepositoryRoot, out _));
            if (string.IsNullOrEmpty(_selectedBranch))
            {
                _selectedBranch = CurrentBranchName();
            }
            else
            {
                bool exists = false;
                for (int i = 0; i < _branches.Count; i++)
                {
                    if (string.Equals(_branches[i].Name, _selectedBranch, StringComparison.Ordinal))
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    _selectedBranch = CurrentBranchName();
                }
            }

            ReloadCommits();
        }

        /// <summary>
        /// Reloads the commits
        /// </summary>
        private void ReloadCommits()
        {
            _commits.Clear();
            if (!_status.IsRepository)
            {
                _selectedCommit = null;
                return;
            }

            _commits.AddRange(GitService.GetHistory(_status.RepositoryRoot, 150, _allBranches, out _));
            if (_selectedCommit != null)
            {
                GitCommitInfo match = null;
                for (int i = 0; i < _commits.Count; i++)
                {
                    if (string.Equals(_commits[i].Hash, _selectedCommit.Hash, StringComparison.Ordinal))
                    {
                        match = _commits[i];
                        break;
                    }
                }

                _selectedCommit = match;
            }
        }

        /// <summary>
        /// Currents the branch name
        /// </summary>
        /// <returns>The string</returns>
        private string CurrentBranchName()
        {
            for (int i = 0; i < _branches.Count; i++)
            {
                if (_branches[i].IsCurrent)
                {
                    return _branches[i].Name;
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// Renders the header
        /// </summary>
        private void RenderHeader()
        {
            if (!_status.IsRepository)
            {
                ImGui.TextDisabled(GitUi.DescribeUnavailable(_status));
                return;
            }

            string branch = _status.IsDetached
                ? Loc.T("Detached HEAD")
                : string.IsNullOrEmpty(_status.Branch) ? Loc.T("No branch") : _status.Branch;
            ImGui.TextUnformatted($"{FontAwesome5.CodeBranch} {branch}");
            ImGui.SameLine();
            ImGui.TextDisabled(_status.RepositoryRoot);
            if (!string.IsNullOrEmpty(_status.Upstream))
            {
                ImGui.SameLine();
                ImGui.TextDisabled($"→ {_status.Upstream}  ↑{_status.Ahead} ↓{_status.Behind}");
            }

            ImGui.SameLine();
            ImGui.TextColored(EditorTheme.Warning,
                Loc.F("{0} staged, {1} unstaged", _status.StagedCount, _status.UnstagedCount));
        }

        /// <summary>
        /// Renders the toolbar
        /// </summary>
        private void RenderToolbar()
        {
            bool disabled = !_status.IsRepository;
            ImGui.BeginDisabled(disabled);
            if (ImGui.SmallButton(FontAwesome5.Sync + Loc.T("Refresh") + "##historyRefresh"))
            {
                GitService.NotifyChanged();
                Reload();
                _message = Loc.T("Repository status refreshed.");
                _messageIsError = false;
            }

            ImGui.SameLine();
            if (ImGui.SmallButton(FontAwesome5.CloudDownloadAlt + Loc.T("Fetch") + "##historyFetch"))
            {
                RunAction(Loc.T("Fetch"), () => GitService.Fetch(_status.RepositoryRoot));
            }

            ImGui.SameLine();
            if (ImGui.SmallButton(FontAwesome5.ArrowDown + Loc.T("Pull") + "##historyPull"))
            {
                RunAction(Loc.T("Pull"), () => GitService.Pull(_status.RepositoryRoot));
            }

            ImGui.SameLine();
            if (ImGui.SmallButton(FontAwesome5.ArrowUp + Loc.T("Push") + "##historyPush"))
            {
                RunAction(Loc.T("Push"), () => GitService.Push(_status.RepositoryRoot));
            }

            ImGui.SameLine();
            if (ImGui.SmallButton(FontAwesome5.ExchangeAlt + Loc.T("Sync") + "##historySync"))
            {
                RunAction(Loc.T("Sync"), () => GitService.Sync(_status.RepositoryRoot));
            }

            ImGui.SameLine();
            if (ImGui.SmallButton(FontAwesome5.FileAlt + Loc.T("Changes") + "##historyChanges"))
            {
                SpaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.Changes);
            }

            ImGui.EndDisabled();
            ImGui.SameLine();
            if (ImGui.SmallButton(FontAwesome5.Code + Loc.T("Open on GitHub") + "##historyGitHub"))
            {
                OpenGitHub();
            }

            ImGui.SameLine();
            if (ImGui.SmallButton(FontAwesome5.ExchangeAlt + Loc.T("Create Pull Request") + "##historyPr"))
            {
                CreatePullRequest();
            }
        }

        /// <summary>
        /// Renders the content
        /// </summary>
        private void RenderContent()
        {
            Vector2F available = ImGui.GetContentRegionAvail();
            float width = MathF.Max(320f, available.X);
            float height = MathF.Max(140f, available.Y - 30f);
            float branchWidth = Math.Clamp(width * 0.34f, 230f, 430f);

            ImGui.BeginChild("##GitBranches", new Vector2F(branchWidth, height), true,
                ImGuiWindowFlags.HorizontalScrollbar);
            RenderBranches();
            ImGui.EndChild();

            ImGui.SameLine();
            ImGui.BeginChild("##GitHistoryList", new Vector2F(0f, height), true,
                ImGuiWindowFlags.HorizontalScrollbar);
            RenderHistory();
            ImGui.EndChild();
        }

        /// <summary>
        /// Renders the branches
        /// </summary>
        private void RenderBranches()
        {
            ImGui.TextDisabled(Loc.T("Branches"));
            if (!_status.IsRepository)
            {
                ImGui.TextDisabled(GitUi.DescribeUnavailable(_status));
                return;
            }

            ImGui.TextDisabled(Loc.T("New branch name"));
            ImGui.SetNextItemWidth(-1f);
            _newBranchName.InputText("##GitNewBranch", 128);

            if (ImGui.SmallButton(FontAwesome5.Plus + Loc.T("Create Branch") + "##gitCreateBranch"))
            {
                string name = _newBranchName.Text.Trim();
                if (name.Length == 0)
                {
                    SetMessage(Loc.T("Branch name is required."), true);
                }
                else
                {
                    RunAction(Loc.T("Create Branch"), () => GitService.CreateBranch(_status.RepositoryRoot, name));
                    if (!_messageIsError)
                    {
                        _newBranchName.Write(string.Empty);
                        _selectedBranch = name;
                    }
                }
            }

            ImGui.SameLine();
            GitBranchInfo selectedInfo = FindBranch(_selectedBranch);
            ImGui.BeginDisabled(selectedInfo == null);
            if (ImGui.SmallButton(FontAwesome5.Check + Loc.T("Checkout") + "##gitCheckoutBranch"))
            {
                string target = selectedInfo == null ? string.Empty : BranchCheckoutName(selectedInfo);
                if (target.Length > 0)
                {
                    RunAction(Loc.T("Checkout"), () => GitService.Checkout(_status.RepositoryRoot, target));
                }
            }

            ImGui.EndDisabled();

            ImGui.SameLine();
            ImGui.BeginDisabled(selectedInfo == null || selectedInfo.IsRemote || selectedInfo.IsCurrent);
            if (ImGui.SmallButton(FontAwesome5.Trash + Loc.T("Delete Branch") + "##gitDeleteBranch"))
            {
                string name = selectedInfo.Name;
                RunAction(Loc.T("Delete Branch"), () => GitService.DeleteBranch(_status.RepositoryRoot, name));
            }

            ImGui.EndDisabled();

            ImGui.SameLine();
            ImGui.BeginDisabled(selectedInfo == null || selectedInfo.IsCurrent);
            if (ImGui.SmallButton(FontAwesome5.ExchangeAlt + Loc.T("Merge") + "##gitMergeBranch"))
            {
                string name = selectedInfo.Name;
                RunAction(Loc.T("Merge"), () => GitService.Merge(_status.RepositoryRoot, name));
            }

            ImGui.EndDisabled();

            ImGui.Separator();
            ImGui.TextDisabled(Loc.T("Local branches"));
            bool anyLocal = false;
            for (int i = 0; i < _branches.Count; i++)
            {
                GitBranchInfo branch = _branches[i];
                if (branch.IsRemote)
                {
                    continue;
                }

                anyLocal = true;
                RenderBranchRow(branch, i);
            }

            if (!anyLocal)
            {
                ImGui.TextDisabled(Loc.T("No local branches."));
            }

            ImGui.TextDisabled(Loc.T("Remote branches"));
            bool anyRemote = false;
            for (int i = 0; i < _branches.Count; i++)
            {
                GitBranchInfo branch = _branches[i];
                if (!branch.IsRemote)
                {
                    continue;
                }

                anyRemote = true;
                RenderBranchRow(branch, i);
            }

            if (!anyRemote)
            {
                ImGui.TextDisabled(Loc.T("No remote branches."));
            }
        }

        /// <summary>
        /// Renders the branch row using the specified branch
        /// </summary>
        /// <param name="branch">The branch</param>
        /// <param name="index">The index</param>
        private void RenderBranchRow(GitBranchInfo branch, int index)
        {
            bool selected = string.Equals(branch.Name, _selectedBranch, StringComparison.Ordinal);
            string marker = branch.IsCurrent ? "* " : string.Empty;
            string label = $"{marker}{FontAwesome5.CodeBranch} {branch.Name}##branch{index}";
            if (ImGui.Selectable(label, selected))
            {
                _selectedBranch = branch.Name;
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.BeginTooltip();
                ImGui.TextUnformatted(branch.ShortHash + "  " + branch.Subject);
                if (!string.IsNullOrEmpty(branch.Upstream))
                {
                    ImGui.TextDisabled("→ " + branch.Upstream);
                }

                ImGui.EndTooltip();
            }
        }

        /// <summary>
        /// Renders the history
        /// </summary>
        private void RenderHistory()
        {
            ImGui.TextDisabled(Loc.T("History"));
            if (!_status.IsRepository)
            {
                ImGui.TextDisabled(GitUi.DescribeUnavailable(_status));
                return;
            }

            bool allBranches = _allBranches;
            if (ImGui.Checkbox("##gitHistoryAllBranches", ref allBranches))
            {
                _allBranches = allBranches;
                ReloadCommits();
            }

            ImGui.SameLine();
            ImGui.TextUnformatted(Loc.T("All branches"));
            ImGui.Separator();

            if (_commits.Count == 0)
            {
                ImGui.TextDisabled(Loc.T("No commits yet."));
                return;
            }

            float listHeight = MathF.Max(80f, ImGui.GetContentRegionAvail().Y - 118f);
            ImGui.BeginChild("##GitCommitRows", new Vector2F(0f, listHeight), true,
                ImGuiWindowFlags.HorizontalScrollbar);
            for (int i = 0; i < _commits.Count; i++)
            {
                GitCommitInfo commit = _commits[i];
                bool selected = _selectedCommit != null &&
                                string.Equals(_selectedCommit.Hash, commit.Hash, StringComparison.Ordinal);
                string refs = string.IsNullOrEmpty(commit.Refs) ? string.Empty : "  " + commit.Refs;
                if (ImGui.Selectable($"{commit.ShortHash}  {commit.Subject}{refs}##commit{i}", selected))
                {
                    _selectedCommit = commit;
                }
            }

            ImGui.EndChild();
            ImGui.Separator();
            if (_selectedCommit == null)
            {
                ImGui.TextDisabled(Loc.T("Select a commit to inspect details."));
                return;
            }

            ImGui.TextWrapped(_selectedCommit.Subject);
            ImGui.TextDisabled(Loc.F("{0} · {1} · {2}", _selectedCommit.Author, _selectedCommit.Date,
                _selectedCommit.ShortHash));
            if (ImGui.SmallButton(FontAwesome5.Sync + Loc.T("Copy Hash") + "##copyCommitHash"))
            {
                try
                {
                    ImGui.SetClipboardText(_selectedCommit.Hash);
                    SetMessage(Loc.F("Copied {0}", _selectedCommit.ShortHash), false);
                }
                catch (Exception exception)
                {
                    SetMessage(exception.Message, true);
                }
            }

            ImGui.SameLine();
            if (ImGui.SmallButton(FontAwesome5.Code + Loc.T("Open Commit on GitHub") + "##openCommitGitHub"))
            {
                if (GitService.TryGetGitHubWebUrl(_status.RepositoryRoot, out string webUrl, out string error))
                {
                    string commitUrl = GitService.BuildCommitUrl(webUrl, _selectedCommit.Hash);
                    TopMenuAction.OpenUrl(commitUrl);
                    SetMessage(Loc.F("Opened {0}", commitUrl), false);
                }
                else
                {
                    SetMessage(Loc.F("GitHub URL unavailable: {0}", error), true);
                }
            }
        }

        /// <summary>
        /// Renders the feedback
        /// </summary>
        private void RenderFeedback()
        {
            if (string.IsNullOrEmpty(_message))
            {
                return;
            }

            if (_messageIsError)
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.Error);
                ImGui.TextWrapped(_message);
                ImGui.PopStyleColor();
            }
            else
            {
                ImGui.TextDisabled(_message);
            }
        }

        /// <summary>
        /// Finds the branch using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <returns>The git branch info</returns>
        private GitBranchInfo FindBranch(string name)
        {
            for (int i = 0; i < _branches.Count; i++)
            {
                if (string.Equals(_branches[i].Name, name, StringComparison.Ordinal))
                {
                    return _branches[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Branches the checkout name using the specified branch
        /// </summary>
        /// <param name="branch">The branch</param>
        /// <returns>The string</returns>
        private static string BranchCheckoutName(GitBranchInfo branch)
        {
            if (!branch.IsRemote)
            {
                return branch.Name;
            }

            int slash = branch.Name.IndexOf('/');
            return slash >= 0 && slash + 1 < branch.Name.Length ? branch.Name.Substring(slash + 1) : branch.Name;
        }

        /// <summary>
        /// Runs the action using the specified label
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="action">The action</param>
        private void RunAction(string label, Func<GitCommandResult> action)
        {
            GitCommandResult result;
            try
            {
                result = action();
            }
            catch (Exception exception)
            {
                result = GitCommandResult.Fail(exception.Message);
            }

            _message = GitUi.DescribeResult(result);
            _messageIsError = !result.Success;
            string status = result.Success ? label + ": " + _message : label + " failed: " + _message;
            SpaceWork?.Editor?.SetStatus(status);
            SpaceWork?.ConsoleWindow?.WriteLine(status, !result.Success);
            _loadedRoot = "\0";
            Reload();
        }

        /// <summary>
        /// Opens the git hub
        /// </summary>
        private void OpenGitHub()
        {
            if (!_status.IsRepository)
            {
                SetMessage(GitUi.DescribeUnavailable(_status), true);
                return;
            }

            if (!GitService.TryGetGitHubWebUrl(_status.RepositoryRoot, out string url, out string error))
            {
                SetMessage(Loc.F("GitHub URL unavailable: {0}", error), true);
                return;
            }

            TopMenuAction.OpenUrl(url);
            SetMessage(Loc.F("Opened {0}", url), false);
        }

        /// <summary>
        /// Creates the pull request
        /// </summary>
        private void CreatePullRequest()
        {
            if (!_status.IsRepository)
            {
                SetMessage(GitUi.DescribeUnavailable(_status), true);
                return;
            }

            if (!GitService.TryGetGitHubWebUrl(_status.RepositoryRoot, out string url, out string error))
            {
                SetMessage(Loc.F("GitHub URL unavailable: {0}", error), true);
                return;
            }

            if (_status.IsDetached || string.IsNullOrEmpty(_status.Branch))
            {
                SetMessage(Loc.T("Detached HEAD cannot create a pull request."), true);
                return;
            }

            string baseBranch = GitService.ResolveDefaultBaseBranch(_status.RepositoryRoot);
            if (string.Equals(baseBranch, _status.Branch, StringComparison.OrdinalIgnoreCase))
            {
                SetMessage(Loc.T("Current branch is already the base branch."), true);
                return;
            }

            string pullUrl = GitService.BuildPullRequestUrl(url, _status.Branch, baseBranch);
            TopMenuAction.OpenUrl(pullUrl);
            SetMessage(Loc.F("Opened pull request page for {0}.", _status.Branch), false);
        }

        /// <summary>
        /// Sets the message using the specified message
        /// </summary>
        /// <param name="message">The message</param>
        /// <param name="error">The error</param>
        private void SetMessage(string message, bool error)
        {
            _message = message ?? string.Empty;
            _messageIsError = error;
        }
    }
}
