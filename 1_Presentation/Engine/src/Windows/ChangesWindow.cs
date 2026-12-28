using System;
using System.Collections.Generic;
using System.IO;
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
    ///     Source-control changes window: repository status, staging/unstaging, per-file diff,
    ///     commits, sync buttons and GitHub actions backed by <see cref="GitService" />.
    /// </summary>
    public class ChangesWindow : IWindow
    {
        /// <summary>Window title.</summary>
        public static string WindowName => $"{FontAwesome5.FileAlt} {Loc.T("Changes")}###ChangesWindow";

        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _commitMessage = new UiTextBuffer(256);
        /// <summary>
        /// The git status result
        /// </summary>
        private GitStatusResult _status = new GitStatusResult();
        /// <summary>
        /// The loaded root
        /// </summary>
        private string _loadedRoot = "\0";
        /// <summary>
        /// The loaded revision
        /// </summary>
        private int _loadedRevision = -1;
        /// <summary>
        /// The empty
        /// </summary>
        private string _selectedPath = string.Empty;
        /// <summary>
        /// The selected staged
        /// </summary>
        private bool _selectedStaged;
        /// <summary>
        /// The empty
        /// </summary>
        private string _diffText = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private string _message = string.Empty;
        /// <summary>
        /// The message is error
        /// </summary>
        private bool _messageIsError;
        /// <summary>
        /// The empty
        /// </summary>
        private string _pendingDiscardPath = string.Empty;
        /// <summary>
        /// The open discard popup
        /// </summary>
        private bool _openDiscardPopup;

        /// <summary>Initializes the changes window for a space work.</summary>
        public ChangesWindow(SpaceWork spaceWork) => SpaceWork = spaceWork;

        /// <summary>Gets the owning space work.</summary>
        public SpaceWork SpaceWork { get; }

        /// <summary>Gets the last repository snapshot loaded by this window.</summary>
        public GitStatusResult Status => _status;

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
                RenderCommitRow();
                ImGui.Separator();
                RenderBody();
                RenderFeedback();
                RenderDiscardModal();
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

        /// <summary>Reloads repository status and the selected diff.</summary>
        public void Reload()
        {
            string path = ProjectPath;
            _status = GitService.GetStatus(path);
            _loadedRoot = path;
            _loadedRevision = GitService.Revision;
            if (!_status.IsRepository)
            {
                _selectedPath = string.Empty;
                _diffText = string.Empty;
                return;
            }

            bool found = false;
            for (int i = 0; i < _status.Changes.Count; i++)
            {
                if (string.Equals(_status.Changes[i].Path, _selectedPath, StringComparison.Ordinal))
                {
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                _selectedPath = string.Empty;
                _diffText = string.Empty;
            }
            else
            {
                RefreshDiff();
            }
        }

        /// <summary>
        /// Renders the header
        /// </summary>
        private void RenderHeader()
        {
            if (!_status.IsRepository)
            {
                ImGui.TextDisabled(GitUi.DescribeUnavailable(_status));
                if (!string.IsNullOrEmpty(ProjectPath) && GitService.IsAvailable && !OperatingSystem.IsBrowser())
                {
                    if (ImGui.SmallButton(FontAwesome5.Plus + Loc.T("Initialize Repository") + "##changesInitRepo"))
                    {
                        GitCommandResult result = GitService.Init(ProjectPath);
                        _message = GitUi.DescribeResult(result);
                        _messageIsError = !result.Success;
                        SpaceWork?.Editor?.SetStatus(Loc.T("Initialize Repository") + ": " + _message);
                        SpaceWork?.ConsoleWindow?.WriteLine(_message, !result.Success);
                        _loadedRoot = "\0";
                        Reload();
                    }
                }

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
            ImGui.TextColored(
                _status.Changes.Count == 0
                    ? EditorTheme.Success
                    : EditorTheme.Warning,
                Loc.F("{0} staged, {1} unstaged", _status.StagedCount, _status.UnstagedCount));
        }

        /// <summary>
        /// Renders the toolbar
        /// </summary>
        private void RenderToolbar()
        {
            bool disabled = !_status.IsRepository;
            ImGui.BeginDisabled(disabled);
            if (ImGui.SmallButton(FontAwesome5.Sync + Loc.T("Refresh") + "##changesRefresh"))
            {
                Reload();
                _message = Loc.T("Repository status refreshed.");
                _messageIsError = false;
            }

            ImGui.SameLine();
            if (ImGui.SmallButton(FontAwesome5.Plus + Loc.T("Stage All") + "##changesStageAll"))
            {
                RunAction(Loc.T("Stage All"), () => GitService.StageAll(_status.RepositoryRoot));
            }

            ImGui.SameLine();
            if (ImGui.SmallButton(FontAwesome5.Minus + Loc.T("Unstage All") + "##changesUnstageAll"))
            {
                RunAction(Loc.T("Unstage All"), () => GitService.UnstageAll(_status.RepositoryRoot));
            }

            ImGui.SameLine();
            if (ImGui.SmallButton(FontAwesome5.CloudDownloadAlt + Loc.T("Fetch") + "##changesFetch"))
            {
                RunAction(Loc.T("Fetch"), () => GitService.Fetch(_status.RepositoryRoot));
            }

            ImGui.SameLine();
            if (ImGui.SmallButton(FontAwesome5.ArrowDown + Loc.T("Pull") + "##changesPull"))
            {
                RunAction(Loc.T("Pull"), () => GitService.Pull(_status.RepositoryRoot));
            }

            ImGui.SameLine();
            if (ImGui.SmallButton(FontAwesome5.ArrowUp + Loc.T("Push") + "##changesPush"))
            {
                RunAction(Loc.T("Push"), () => GitService.Push(_status.RepositoryRoot));
            }

            ImGui.SameLine();
            if (ImGui.SmallButton(FontAwesome5.ExchangeAlt + Loc.T("Sync") + "##changesSync"))
            {
                RunAction(Loc.T("Sync"), () => GitService.Sync(_status.RepositoryRoot));
            }

            ImGui.SameLine();
            if (ImGui.SmallButton(FontAwesome5.History + Loc.T("History") + "##changesHistory"))
            {
                SpaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.History);
            }

            ImGui.EndDisabled();
            ImGui.SameLine();
            if (ImGui.SmallButton(FontAwesome5.Code + Loc.T("Open on GitHub") + "##changesGitHub"))
            {
                OpenGitHub();
            }

            ImGui.SameLine();
            if (ImGui.SmallButton(FontAwesome5.ExchangeAlt + Loc.T("Create Pull Request") + "##changesPr"))
            {
                CreatePullRequest();
            }
        }

        /// <summary>
        /// Renders the commit row
        /// </summary>
        private void RenderCommitRow()
        {
            ImGui.BeginDisabled(!_status.IsRepository);
            ImGui.TextDisabled(Loc.T("Commit message"));
            ImGui.SetNextItemWidth(MathF.Max(120f, ImGui.GetContentRegionAvail().X - 170f));
            _commitMessage.InputText("##GitCommitMessage", 256);
            ImGui.SameLine();
            if (ImGui.Button(Loc.T("Commit") + "##changesCommit"))
            {
                string message = _commitMessage.Text;
                RunAction(Loc.T("Commit"), () => GitService.Commit(_status.RepositoryRoot, message));
                if (!_messageIsError)
                {
                    _commitMessage.Write(string.Empty);
                }
            }

            ImGui.SameLine();
            if (ImGui.Button(Loc.T("Commit All") + "##changesCommitAll"))
            {
                string message = _commitMessage.Text;
                RunAction(Loc.T("Commit All"), () => GitService.CommitAll(_status.RepositoryRoot, message));
                if (!_messageIsError)
                {
                    _commitMessage.Write(string.Empty);
                }
            }

            ImGui.EndDisabled();
        }

        /// <summary>
        /// Renders the body
        /// </summary>
        private void RenderBody()
        {
            float availableWidth = MathF.Max(320f, ImGui.GetContentRegionAvail().X);
            float availableHeight = MathF.Max(140f, ImGui.GetContentRegionAvail().Y - 58f);
            float listWidth = Math.Clamp(availableWidth * 0.44f, 220f, 520f);

            ImGui.BeginChild("##ChangesList", new Vector2F(listWidth, availableHeight), true,
                ImGuiWindowFlags.HorizontalScrollbar);
            if (!_status.IsRepository)
            {
                ImGui.TextDisabled(GitUi.DescribeUnavailable(_status));
            }
            else if (_status.Changes.Count == 0)
            {
                ImGui.TextDisabled(Loc.T("Working tree clean."));
            }
            else
            {
                bool changed = false;
                for (int i = 0; i < _status.Changes.Count && !changed; i++)
                {
                    GitFileChange change = _status.Changes[i];
                    Vector4F color = StatusColor(change);
                    ImGui.TextColored(color, change.StatusCode);
                    ImGui.SameLine();
                    float selectWidth = MathF.Max(80f, ImGui.GetContentRegionAvail().X - 142f);
                    bool selected = string.Equals(change.Path, _selectedPath, StringComparison.Ordinal);
                    if (ImGui.Selectable(change.DisplayPath, selected, ImGuiSelectableFlags.AllowDoubleClick,
                            new Vector2F(selectWidth, 0f)))
                    {
                        _selectedPath = change.Path;
                        _selectedStaged = change.IsStaged;
                        RefreshDiff();
                    }

                    ImGui.SameLine();
                    ImGui.BeginDisabled(!change.IsUnstaged);
                    if (ImGui.SmallButton(Loc.T("Stage") + "##stage" + i))
                    {
                        RunAction(Loc.T("Stage"), () => GitService.Stage(_status.RepositoryRoot, change.Path));
                        changed = true;
                    }

                    ImGui.EndDisabled();
                    ImGui.SameLine();
                    ImGui.BeginDisabled(!change.IsStaged);
                    if (ImGui.SmallButton(Loc.T("Unstage") + "##unstage" + i))
                    {
                        RunAction(Loc.T("Unstage"), () => GitService.Unstage(_status.RepositoryRoot, change.Path));
                        changed = true;
                    }

                    ImGui.EndDisabled();
                    ImGui.SameLine();
                    ImGui.BeginDisabled(!change.IsUnstaged);
                    if (ImGui.SmallButton(Loc.T("Discard") + "##discard" + i))
                    {
                        _pendingDiscardPath = change.Path;
                        _openDiscardPopup = true;
                        changed = true;
                    }

                    ImGui.EndDisabled();
                }
            }

            ImGui.EndChild();
            ImGui.SameLine();
            ImGui.BeginChild("##ChangesDiff", new Vector2F(0f, availableHeight), true,
                ImGuiWindowFlags.HorizontalScrollbar);
            if (string.IsNullOrEmpty(_selectedPath))
            {
                ImGui.TextDisabled(Loc.T("Select a changed file to inspect its diff."));
            }
            else if (string.IsNullOrEmpty(_diffText))
            {
                ImGui.TextDisabled(Loc.T("No diff available."));
            }
            else
            {
                string[] lines = _diffText.Split(new[] {'\r', '\n'}, StringSplitOptions.None);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (i == lines.Length - 1 && line.Length == 0)
                    {
                        continue;
                    }

                    if (line.StartsWith("+", StringComparison.Ordinal) &&
                        !line.StartsWith("+++", StringComparison.Ordinal))
                    {
                        ImGui.TextColored(EditorTheme.Success, line);
                    }
                    else if (line.StartsWith("-", StringComparison.Ordinal) &&
                             !line.StartsWith("---", StringComparison.Ordinal))
                    {
                        ImGui.TextColored(EditorTheme.Error, line);
                    }
                    else if (line.StartsWith("@@", StringComparison.Ordinal))
                    {
                        ImGui.TextColored(EditorTheme.Info, line);
                    }
                    else if (line.StartsWith("diff --git", StringComparison.Ordinal))
                    {
                        ImGui.TextDisabled(line);
                    }
                    else
                    {
                        ImGui.TextUnformatted(line);
                    }
                }
            }

            ImGui.EndChild();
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
        /// Renders the discard modal
        /// </summary>
        private void RenderDiscardModal()
        {
            if (_openDiscardPopup)
            {
                _openDiscardPopup = false;
                ImGui.OpenPopup(Loc.T("Discard Changes"));
            }

            if (!ImGui.BeginPopupModal(Loc.T("Discard Changes")))
            {
                return;
            }

            ImGui.TextWrapped(Loc.F("Discard changes to {0}?", _pendingDiscardPath));
            ImGui.Separator();
            if (ImGui.Button(Loc.T("Discard") + "##confirmDiscard") && _status.IsRepository)
            {
                string path = _pendingDiscardPath;
                _pendingDiscardPath = string.Empty;
                ImGui.CloseCurrentPopup();
                RunAction(Loc.T("Discard"), () => GitService.Discard(_status.RepositoryRoot, path));
            }

            ImGui.SameLine();
            if (ImGui.Button(Loc.T("Cancel") + "##cancelDiscard"))
            {
                _pendingDiscardPath = string.Empty;
                ImGui.CloseCurrentPopup();
            }

            ImGui.EndPopup();
        }

        /// <summary>
        /// Refreshes the diff
        /// </summary>
        private void RefreshDiff()
        {
            if (!_status.IsRepository || string.IsNullOrEmpty(_selectedPath))
            {
                _diffText = string.Empty;
                return;
            }

            GitFileChange selected = null;
            for (int i = 0; i < _status.Changes.Count; i++)
            {
                if (string.Equals(_status.Changes[i].Path, _selectedPath, StringComparison.Ordinal))
                {
                    selected = _status.Changes[i];
                    break;
                }
            }

            if (selected == null)
            {
                _diffText = string.Empty;
                return;
            }

            _selectedStaged = selected.IsStaged;
            if (selected.State == GitFileState.Untracked)
            {
                try
                {
                    string fullPath = Path.Combine(_status.RepositoryRoot,
                        selected.Path.Replace('/', Path.DirectorySeparatorChar));
                    if (File.Exists(fullPath) && new FileInfo(fullPath).Length <= 200000)
                    {
                        _diffText = File.ReadAllText(fullPath);
                    }
                    else
                    {
                        _diffText = string.Empty;
                    }
                }
                catch
                {
                    _diffText = string.Empty;
                }

                return;
            }

            _diffText = GitService.GetDiff(_status.RepositoryRoot, selected.Path, _selectedStaged, out _);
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
                _message = GitUi.DescribeUnavailable(_status);
                _messageIsError = true;
                return;
            }

            if (!GitService.TryGetGitHubWebUrl(_status.RepositoryRoot, out string url, out string error))
            {
                _message = Loc.F("GitHub URL unavailable: {0}", error);
                _messageIsError = true;
                return;
            }

            TopMenuAction.OpenUrl(url);
            _message = Loc.F("Opened {0}", url);
            _messageIsError = false;
        }

        /// <summary>
        /// Creates the pull request
        /// </summary>
        private void CreatePullRequest()
        {
            if (!_status.IsRepository)
            {
                _message = GitUi.DescribeUnavailable(_status);
                _messageIsError = true;
                return;
            }

            if (!GitService.TryGetGitHubWebUrl(_status.RepositoryRoot, out string url, out string error))
            {
                _message = Loc.F("GitHub URL unavailable: {0}", error);
                _messageIsError = true;
                return;
            }

            if (_status.IsDetached || string.IsNullOrEmpty(_status.Branch))
            {
                _message = Loc.T("Detached HEAD cannot create a pull request.");
                _messageIsError = true;
                return;
            }

            string baseBranch = GitService.ResolveDefaultBaseBranch(_status.RepositoryRoot);
            if (string.Equals(baseBranch, _status.Branch, StringComparison.OrdinalIgnoreCase))
            {
                _message = Loc.T("Current branch is already the base branch.");
                _messageIsError = true;
                return;
            }

            string pullUrl = GitService.BuildPullRequestUrl(url, _status.Branch, baseBranch);
            TopMenuAction.OpenUrl(pullUrl);
            _message = Loc.F("Opened pull request page for {0}.", _status.Branch);
            _messageIsError = false;
        }

        /// <summary>
        /// Statuses the color using the specified change
        /// </summary>
        /// <param name="change">The change</param>
        /// <returns>The vector</returns>
        private static Vector4F StatusColor(GitFileChange change)
        {
            if (change.State == GitFileState.Conflicted)
            {
                return EditorTheme.Error;
            }

            if (change.State == GitFileState.Untracked || change.State == GitFileState.Added)
            {
                return EditorTheme.Success;
            }

            if (change.IsStaged)
            {
                return EditorTheme.Info;
            }

            return EditorTheme.Warning;
        }
    }
}
