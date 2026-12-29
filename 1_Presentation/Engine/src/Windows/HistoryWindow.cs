using System;
using System.Collections.Generic;
using System.Globalization;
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
    ///     Rider-style Git tool window: inner navigation rail (Local Changes, Branches, Log,
    ///     Console), commit log with filters, date groups, ref badges and details, plus branch
    ///     management and remote/GitHub actions backed by <see cref="GitService" />.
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
        /// The filtered commit info
        /// </summary>
        private readonly List<GitCommitInfo> _filteredCommits = new List<GitCommitInfo>();
        /// <summary>
        /// The files changed by the selected commit
        /// </summary>
        private readonly List<GitCommitFileChange> _commitFiles = new List<GitCommitFileChange>();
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
        /// The selected log revision
        /// </summary>
        private string _logRevision = string.Empty;
        /// <summary>
        /// The active log user filter
        /// </summary>
        private string _userFilter = string.Empty;
        /// <summary>
        /// The active log date filter (0 all, 1 today, 2 yesterday, 3 last 7 days, 4 last 30 days)
        /// </summary>
        private int _dateFilter;
        /// <summary>
        /// The active log text or hash filter
        /// </summary>
        private string _textFilter = string.Empty;
        /// <summary>
        /// The active navigation section
        /// </summary>
        private GitSection _section = GitSection.Log;
        /// <summary>
        /// The selected branch
        /// </summary>
        private string _selectedBranch = string.Empty;
        /// <summary>
        /// The selected commit
        /// </summary>
        private GitCommitInfo _selectedCommit;
        /// <summary>
        /// The hash whose changed files are currently loaded
        /// </summary>
        private string _loadedCommitHash = "\0";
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

        /// <summary>Gets the active inner navigation section.</summary>
        internal GitSection Section => _section;

        /// <summary>Gets how many commits pass the active log filters.</summary>
        internal int FilteredCommitCount
        {
            get
            {
                ApplyFilters();
                return _filteredCommits.Count;
            }
        }

        /// <summary>Sets the log filters for focused filter tests.</summary>
        internal void SetLogFiltersForTests(string user, string text, int dateFilter)
        {
            _userFilter = user ?? string.Empty;
            _textFilter = text ?? string.Empty;
            _dateFilter = dateFilter;
            ApplyFilters();
        }

        /// <inheritdoc />
        public void Initialize()
        {
        }

        /// <inheritdoc />
        public void Start()
        {
        }

        /// <summary>Switches the history window to the requested inner section.</summary>
        public void ShowSection(GitSection section)
        {
            if (section == GitSection.LocalChanges)
            {
                SpaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.Changes);
                return;
            }

            _section = section == GitSection.Branches ? GitSection.Branches : GitSection.Log;
            _message = string.Empty;
        }

        /// <inheritdoc />
        public void Render()
        {
            bool open = ImGui.Begin(WindowName, ImGuiWindowFlags.NoCollapse);
            EditorUi.ObserveToolWindowBounds(SpaceWork, EditorToolWindowId.History);
            if (open)
            {
                EnsureLoaded();
                Vector2F available = ImGui.GetContentRegionAvail();
                float height = MathF.Max(180f, available.Y);
                GitUi.BeginRail("##HistoryGitRail", new Vector2F(GitUi.RailWidth, height));
                RenderRail(ImGui.GetContentRegionAvail().X);
                GitUi.EndRail();

                ImGui.SameLine(0f, 6f);
                ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(0f, 0f));
                ImGui.BeginChild("##HistoryMain", new Vector2F(0f, height), false, ImGuiWindowFlags.None);
                if (!_status.IsRepository)
                {
                    RenderUnavailable();
                }
                else if (_section == GitSection.Branches)
                {
                    RenderBranchesView();
                }
                else
                {
                    RenderLogView();
                }

                ImGui.EndChild();
                ImGui.PopStyleVar();
            }

            ImGui.End();
        }

        /// <summary>
        /// Gets the value of the project path
        /// </summary>
        private string ProjectPath => SpaceWork?.Project.Path ?? string.Empty;

        /// <summary>
        /// Renders the inner navigation rail tabs.
        /// </summary>
        private void RenderRail(float width)
        {
            string changesBadge = _status.Changes.Count > 0
                ? _status.Changes.Count.ToString(CultureInfo.InvariantCulture)
                : string.Empty;
            string branchesBadge = _branches.Count > 0
                ? _branches.Count.ToString(CultureInfo.InvariantCulture)
                : string.Empty;
            if (GitUi.RailItem("changes", FontAwesome5.FileAlt, Loc.T("Local Changes"), changesBadge, false, width))
            {
                SpaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.Changes);
            }

            if (GitUi.RailItem("branches", FontAwesome5.CodeBranch, Loc.T("Branches"), branchesBadge,
                    _section == GitSection.Branches, width))
            {
                _section = GitSection.Branches;
                _message = string.Empty;
            }

            if (GitUi.RailItem("log", FontAwesome5.History, Loc.T("Log"), string.Empty,
                    _section == GitSection.Log, width))
            {
                _section = GitSection.Log;
                _message = string.Empty;
            }

            if (GitUi.RailItem("console", FontAwesome5.Terminal, Loc.T("Console"), string.Empty, false, width))
            {
                SpaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.Console);
            }
        }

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
            _filteredCommits.Clear();
            _commitFiles.Clear();
            _loadedCommitHash = "\0";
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

            if (!_allBranches && !string.IsNullOrEmpty(_logRevision) && !BranchOrTagExists(_logRevision))
            {
                _logRevision = string.Empty;
            }

            ReloadCommits();
        }

        /// <summary>
        /// Reloads the commits
        /// </summary>
        private void ReloadCommits()
        {
            _commits.Clear();
            _commitFiles.Clear();
            _loadedCommitHash = "\0";
            if (!_status.IsRepository)
            {
                _selectedCommit = null;
                _filteredCommits.Clear();
                return;
            }

            _commits.AddRange(GitService.GetHistory(_status.RepositoryRoot, 150, _allBranches, _logRevision, out _));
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

            if (_selectedCommit == null && _commits.Count > 0)
            {
                _selectedCommit = _commits[0];
            }

            ApplyFilters();
        }

        /// <summary>
        /// Checks whether the branch or tag exists in the loaded branch list.
        /// </summary>
        private bool BranchOrTagExists(string name)
        {
            for (int i = 0; i < _branches.Count; i++)
            {
                if (string.Equals(_branches[i].Name, name, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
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

            return _status.IsDetached ? string.Empty : _status.Branch;
        }

        /// <summary>
        /// Renders the unavailable repository state.
        /// </summary>
        private void RenderUnavailable()
        {
            GitUi.EmptyState(FontAwesome5.CodeBranch, Loc.T("Not a Git repository."),
                GitUi.DescribeUnavailable(_status));
            RenderFeedback();
        }

        /// <summary>
        /// Renders the Rider-style commit log view.
        /// </summary>
        private void RenderLogView()
        {
            RenderLogToolbar();
            RenderLogFilters();
            Vector2F available = ImGui.GetContentRegionAvail();
            float width = MathF.Max(260f, available.X);
            float bodyHeight = MathF.Max(80f, available.Y - FeedbackHeight());
            if (width >= 760f)
            {
                float detailsWidth = Math.Clamp(width * 0.30f, 270f, 380f);
                RenderCommitTable(width - detailsWidth - 6f, bodyHeight);
                ImGui.SameLine(0f, 6f);
                RenderCommitDetails(detailsWidth, bodyHeight);
            }
            else
            {
                float detailsHeight = Math.Clamp(bodyHeight * 0.38f, 96f, 160f);
                float listHeight = MathF.Max(64f, bodyHeight - detailsHeight - 6f);
                RenderCommitTable(width, listHeight);
                RenderCommitDetails(width, detailsHeight);
            }

            RenderFeedback();
        }

        /// <summary>
        /// Renders the top toolbar of the log section.
        /// </summary>
        private void RenderLogToolbar()
        {
            bool disabled = !_status.IsRepository;
            GitBranchInfo chosen = GitUi.BranchSelector("log", _status, _branches, !disabled);
            if (chosen != null)
            {
                CheckoutBranch(chosen);
            }

            ImGui.SameLine(0f, 8f);
            if (GitUi.FlatButton("logRefresh", FontAwesome5.Sync, string.Empty, Loc.T("Refresh"), !disabled))
            {
                GitService.NotifyChanged();
                Reload();
                _message = Loc.T("Repository status refreshed.");
                _messageIsError = false;
            }

            ImGui.SameLine(0f, 2f);
            if (GitUi.FlatButton("logFetch", FontAwesome5.CloudDownloadAlt, Loc.T("Fetch"), Loc.T("Fetch"), !disabled))
            {
                RunAction(Loc.T("Fetch"), () => GitService.Fetch(_status.RepositoryRoot));
            }

            ImGui.SameLine(0f, 2f);
            if (GitUi.FlatButton("logPull", FontAwesome5.ArrowDown, Loc.T("Pull"), Loc.T("Pull"), !disabled))
            {
                RunAction(Loc.T("Pull"), () => GitService.Pull(_status.RepositoryRoot));
            }

            ImGui.SameLine(0f, 2f);
            if (GitUi.FlatButton("logPush", FontAwesome5.ArrowUp, Loc.T("Push"), Loc.T("Push"), !disabled))
            {
                RunAction(Loc.T("Push"), () => GitService.Push(_status.RepositoryRoot));
            }

            ImGui.SameLine(0f, 8f);
            if (GitUi.FlatButton("logGitHub", FontAwesome5.Code, string.Empty, Loc.T("Open on GitHub"), !disabled))
            {
                OpenGitHub();
            }

            ImGui.SameLine(0f, 2f);
            if (GitUi.FlatButton("logPr", FontAwesome5.ExchangeAlt, string.Empty, Loc.T("Create Pull Request"),
                    !disabled))
            {
                CreatePullRequest();
            }

            ImGui.Dummy(new Vector2F(0f, 2f));
        }

        /// <summary>
        /// Renders the Rider-style filter row above the commit table.
        /// </summary>
        private void RenderLogFilters()
        {
            Vector2F available = ImGui.GetContentRegionAvail();
            float width = MathF.Max(260f, available.X);
            bool allBranches = _allBranches;
            bool filtersChanged = false;
            if (width >= 760f)
            {
                if (ImGui.Checkbox(Loc.T("All branches") + "##gitLogAllBranchesWide", ref allBranches))
                {
                    filtersChanged = ApplyAllBranchesToggle(allBranches);
                }

                ImGui.SameLine(0f, 6f);
                float scopeWidth = Math.Clamp(width * 0.20f, 130f, 210f);
                filtersChanged |= DrawScopeFilter("logWide", scopeWidth);
                ImGui.SameLine(0f, 6f);
                float userWidth = Math.Clamp(width * 0.15f, 100f, 170f);
                filtersChanged |= DrawUserFilter("logWide", userWidth);
                ImGui.SameLine(0f, 6f);
                float dateWidth = Math.Clamp(width * 0.13f, 92f, 132f);
                filtersChanged |= DrawDateFilter("logWide", dateWidth);
                ImGui.SameLine(0f, 6f);
                filtersChanged |= DrawTextFilter("logWide", MathF.Max(120f, ImGui.GetContentRegionAvail().X));
            }
            else if (width >= 520f)
            {
                if (ImGui.Checkbox(Loc.T("All branches") + "##gitLogAllBranchesMedium", ref allBranches))
                {
                    filtersChanged = ApplyAllBranchesToggle(allBranches);
                }

                ImGui.SameLine(0f, 6f);
                filtersChanged |= DrawScopeFilter("logMedium", MathF.Max(120f, ImGui.GetContentRegionAvail().X));
                ImGui.Dummy(new Vector2F(0f, 1f));
                float rowWidth = MathF.Max(260f, ImGui.GetContentRegionAvail().X);
                filtersChanged |= DrawUserFilter("logMedium", Math.Clamp(rowWidth * 0.28f, 90f, 170f));
                ImGui.SameLine(0f, 6f);
                filtersChanged |= DrawDateFilter("logMediumSmall", Math.Clamp(rowWidth * 0.25f, 90f, 130f));
                ImGui.SameLine(0f, 6f);
                filtersChanged |= DrawTextFilter("logMediumSmall", MathF.Max(90f, ImGui.GetContentRegionAvail().X));
            }
            else
            {
                if (ImGui.Checkbox(Loc.T("All branches") + "##gitLogAllBranchesNarrow", ref allBranches))
                {
                    filtersChanged = ApplyAllBranchesToggle(allBranches);
                }

                ImGui.SameLine(0f, 6f);
                filtersChanged |= DrawScopeFilter("logNarrow", MathF.Max(100f, ImGui.GetContentRegionAvail().X));
                ImGui.Dummy(new Vector2F(0f, 1f));
                float rowWidth = MathF.Max(220f, ImGui.GetContentRegionAvail().X);
                filtersChanged |= DrawUserFilter("logNarrow", Math.Clamp(rowWidth * 0.48f, 90f, 180f));
                ImGui.SameLine(0f, 6f);
                filtersChanged |= DrawDateFilter("logNarrowDate", MathF.Max(80f, ImGui.GetContentRegionAvail().X));
                ImGui.Dummy(new Vector2F(0f, 1f));
                filtersChanged |= DrawTextFilter("logNarrowText", MathF.Max(120f, ImGui.GetContentRegionAvail().X));
            }

            if (filtersChanged)
            {
                ApplyFilters();
            }

            ImGui.Dummy(new Vector2F(0f, 3f));
        }

        /// <summary>
        /// Applies the all-branches checkbox toggle and reloads commits when it changes.
        /// </summary>
        private bool ApplyAllBranchesToggle(bool allBranches)
        {
            _allBranches = allBranches;
            if (allBranches)
            {
                _logRevision = string.Empty;
            }

            ReloadCommits();
            return true;
        }

        /// <summary>
        /// Draws the styled "Branch or tag" scope combo.
        /// </summary>
        private bool DrawScopeFilter(string id, float width)
        {
            string current = _status.IsDetached ? Loc.T("Detached HEAD") : _status.Branch;
            string preview = _allBranches
                ? Loc.T("All branches")
                : string.IsNullOrEmpty(_logRevision)
                    ? string.IsNullOrEmpty(current) ? Loc.T("No branch") : current
                    : _logRevision;
            bool changed = false;
            PushFilterStyle();
            ImGui.SetNextItemWidth(width);
            if (ImGui.BeginCombo("##gitLogScope_" + id, FontAwesome5.Tag + "  " + preview))
            {
                if (ImGui.Selectable(FontAwesome5.CodeBranch + "  " + Loc.T("All branches") + "##scopeAll",
                        _allBranches))
                {
                    _allBranches = true;
                    _logRevision = string.Empty;
                    changed = true;
                }

                ImGui.Separator();
                for (int i = 0; i < _branches.Count; i++)
                {
                    GitBranchInfo branch = _branches[i];
                    if (branch == null)
                    {
                        continue;
                    }

                    bool selected = !_allBranches &&
                                    string.Equals(_logRevision.Length == 0 ? current : _logRevision, branch.Name,
                                        StringComparison.Ordinal);
                    string label = (branch.IsRemote ? FontAwesome5.CloudDownloadAlt : FontAwesome5.CodeBranch) +
                                   "  " + branch.Name + "##scopeBranch" + i;
                    if (ImGui.Selectable(label, selected))
                    {
                        _allBranches = false;
                        _logRevision = branch.IsCurrent ? string.Empty : branch.Name;
                        changed = true;
                    }
                }

                ImGui.EndCombo();
            }

            PopFilterStyle();
            if (changed)
            {
                ReloadCommits();
            }

            return changed;
        }

        /// <summary>
        /// Draws the "User" author filter input.
        /// </summary>
        private bool DrawUserFilter(string id, float width)
        {
            PushFilterInputStyle();
            ImGui.SetNextItemWidth(width);
            bool changed = ImGui.InputTextWithHint("##gitLogUser_" + id, FontAwesome5.User + "  " + Loc.T("User"),
                ref _userFilter, 96);
            PopFilterInputStyle();
            if (ImGui.IsItemHovered())
            {
                ImGui.BeginTooltip();
                ImGui.TextUnformatted(Loc.T("Filter commits by author name or email."));
                ImGui.EndTooltip();
            }

            return changed;
        }

        /// <summary>
        /// Draws the "Date" range filter combo.
        /// </summary>
        private bool DrawDateFilter(string id, float width)
        {
            string[] labels =
            {
                Loc.T("All time"), Loc.T("Today"), Loc.T("Yesterday"), Loc.T("Last 7 days"), Loc.T("Last 30 days")
            };

            bool changed = false;
            PushFilterStyle();
            ImGui.SetNextItemWidth(width);
            string preview = FontAwesome5.Calendar + "  " + labels[Math.Clamp(_dateFilter, 0, labels.Length - 1)];
            if (ImGui.BeginCombo("##gitLogDate_" + id, preview))
            {
                for (int i = 0; i < labels.Length; i++)
                {
                    if (ImGui.Selectable(labels[i] + "##dateOption" + i, _dateFilter == i))
                    {
                        _dateFilter = i;
                        changed = true;
                    }
                }

                ImGui.EndCombo();
            }

            PopFilterStyle();
            return changed;
        }

        /// <summary>
        /// Draws the "Text or hash" search filter input.
        /// </summary>
        private bool DrawTextFilter(string id, float width)
        {
            PushFilterInputStyle();
            ImGui.SetNextItemWidth(width);
            bool changed = ImGui.InputTextWithHint("##gitLogText_" + id, FontAwesome5.Search + "  " + Loc.T("Text or hash"),
                ref _textFilter, 160);
            PopFilterInputStyle();
            return changed;
        }

        /// <summary>
        /// Pushes combo styling matching the Rider filter bar.
        /// </summary>
        private static void PushFilterStyle()
        {
            ImGui.PushStyleColor(ImGuiCol.FrameBg, EditorTheme.PanelAlt);
            ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, EditorTheme.SurfaceHover);
            ImGui.PushStyleColor(ImGuiCol.FrameBgActive, EditorTheme.SurfacePressed);
            ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.Border);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 5f);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 1f);
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2F(6f, 4f));
        }

        /// <summary>
        /// Pops combo styling pushed by <see cref="PushFilterStyle" />.
        /// </summary>
        private static void PopFilterStyle()
        {
            ImGui.PopStyleVar(3);
            ImGui.PopStyleColor(4);
        }

        /// <summary>
        /// Pushes text input styling matching the Rider filter bar.
        /// </summary>
        private static void PushFilterInputStyle()
        {
            ImGui.PushStyleColor(ImGuiCol.FrameBg, EditorTheme.PanelAlt);
            ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, EditorTheme.SurfaceHover);
            ImGui.PushStyleColor(ImGuiCol.FrameBgActive, EditorTheme.SurfacePressed);
            ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.Border);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 5f);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 1f);
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2F(6f, 4f));
        }

        /// <summary>
        /// Pops text input styling pushed by <see cref="PushFilterInputStyle" />.
        /// </summary>
        private static void PopFilterInputStyle()
        {
            ImGui.PopStyleVar(3);
            ImGui.PopStyleColor(4);
        }

        /// <summary>
        /// Recomputes the visible commit list for the active filters.
        /// </summary>
        private void ApplyFilters()
        {
            _filteredCommits.Clear();
            string user = (_userFilter ?? string.Empty).Trim();
            string text = (_textFilter ?? string.Empty).Trim();
            DateTimeOffset now = DateTimeOffset.Now;
            for (int i = 0; i < _commits.Count; i++)
            {
                GitCommitInfo commit = _commits[i];
                if (commit == null)
                {
                    continue;
                }

                if (user.Length > 0 &&
                    commit.Author.IndexOf(user, StringComparison.OrdinalIgnoreCase) < 0 &&
                    commit.AuthorEmail.IndexOf(user, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                if (text.Length > 0 &&
                    commit.Subject.IndexOf(text, StringComparison.OrdinalIgnoreCase) < 0 &&
                    commit.Hash.IndexOf(text, StringComparison.OrdinalIgnoreCase) < 0 &&
                    commit.Author.IndexOf(text, StringComparison.OrdinalIgnoreCase) < 0 &&
                    commit.Refs.IndexOf(text, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                if (_dateFilter > 0)
                {
                    if (!TryGetLocalDate(commit.Date, out DateTimeOffset date))
                    {
                        continue;
                    }

                    DateTime day = date.Date;
                    DateTime today = now.Date;
                    bool keep;
                    switch (_dateFilter)
                    {
                        case 1:
                            keep = day == today;
                            break;
                        case 2:
                            keep = day == today.AddDays(-1);
                            break;
                        case 3:
                            keep = day >= today.AddDays(-6) && day <= today;
                            break;
                        default:
                            keep = day >= today.AddDays(-29) && day <= today;
                            break;
                    }

                    if (!keep)
                    {
                        continue;
                    }
                }

                _filteredCommits.Add(commit);
            }
        }

        /// <summary>
        /// Renders the commit table card with the header and scrollable rows.
        /// </summary>
        private void RenderCommitTable(float width, float height)
        {
            GitUi.BeginCard("##GitLogTableCard", new Vector2F(width, height), false, EditorTheme.Background);
            RenderCommitHeader();
            float rowsHeight = MathF.Max(40f, ImGui.GetContentRegionAvail().Y);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(0f, 0f));
            ImGui.BeginChild("##GitCommitRows", new Vector2F(0f, rowsHeight), false,
                ImGuiWindowFlags.HorizontalScrollbar);
            RenderCommitRows();
            ImGui.EndChild();
            ImGui.PopStyleVar();
            GitUi.EndCard();
        }

        /// <summary>
        /// Draws the commit table column header row.
        /// </summary>
        private static void RenderCommitHeader()
        {
            float width = MathF.Max(200f, ImGui.GetContentRegionAvail().X);
            Vector2F start = ImGui.GetCursorScreenPos();
            const float height = 26f;
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            drawList.AddRectFilled(start, new Vector2F(start.X + width, start.Y + height),
                ImGui.GetColorU32(EditorTheme.PanelAlt));
            drawList.AddLine(new Vector2F(start.X, start.Y + height - 1f),
                new Vector2F(start.X + width, start.Y + height - 1f), ImGui.GetColorU32(EditorTheme.Border));
            ColumnLayout(start, width, out float subjectX, out float subjectW, out float authorX, out float authorW,
                out float dateX, out float dateW);
            float textY = start.Y + ((height - ImGui.GetFontSize()) * 0.5f);
            EditorUi.DrawTextEllipsized(drawList, Loc.T("Subject"), new Vector2F(subjectX, textY), subjectW,
                ImGui.GetColorU32(EditorTheme.TextMuted));
            EditorUi.DrawTextEllipsized(drawList, Loc.T("Author"), new Vector2F(authorX, textY), authorW,
                ImGui.GetColorU32(EditorTheme.TextMuted));
            EditorUi.DrawTextEllipsized(drawList, Loc.T("Date"), new Vector2F(dateX, textY), dateW,
                ImGui.GetColorU32(EditorTheme.TextMuted));
            ImGui.Dummy(new Vector2F(width, height));
        }

        /// <summary>
        /// Computes the commit table column positions for a row.
        /// </summary>
        private static void ColumnLayout(Vector2F start, float rowWidth, out float subjectX, out float subjectW,
            out float authorX, out float authorW, out float dateX, out float dateW)
        {
            const float graphWidth = 46f;
            authorW = Math.Clamp(rowWidth * 0.19f, 86f, 168f);
            dateW = Math.Clamp(rowWidth * 0.13f, 68f, 120f);
            subjectX = start.X + graphWidth;
            authorX = start.X + rowWidth - authorW - dateW - 12f;
            dateX = start.X + rowWidth - dateW - 8f;
            subjectW = MathF.Max(50f, authorX - subjectX - 8f);
        }

        /// <summary>
        /// Renders the filtered commit rows grouped by date.
        /// </summary>
        private void RenderCommitRows()
        {
            float viewportWidth = MathF.Max(200f, ImGui.GetContentRegionAvail().X);
            float rowWidth = MathF.Max(viewportWidth, 560f);
            if (_filteredCommits.Count == 0)
            {
                GitUi.EmptyState(FontAwesome5.History,
                    _commits.Count == 0 ? Loc.T("No commits yet.") : Loc.T("No commits match the current filters."),
                    _commits.Count == 0 ? Loc.T("Create a commit to see it in the log.") : string.Empty);
                return;
            }

            string lastGroup = string.Empty;
            for (int i = 0; i < _filteredCommits.Count; i++)
            {
                GitCommitInfo commit = _filteredCommits[i];
                string group = FormatDateGroup(commit.Date);
                if (!string.Equals(group, lastGroup, StringComparison.Ordinal))
                {
                    lastGroup = group;
                    RenderDateGroupHeader(group, rowWidth);
                }

                bool selected = _selectedCommit != null &&
                                string.Equals(_selectedCommit.Hash, commit.Hash, StringComparison.Ordinal);
                if (RenderCommitRow(commit, i, selected, rowWidth))
                {
                    _selectedCommit = commit;
                    _loadedCommitHash = "\0";
                }
            }
        }

        /// <summary>
        /// Draws a date group header above commit rows.
        /// </summary>
        private static void RenderDateGroupHeader(string label, float width)
        {
            Vector2F start = ImGui.GetCursorScreenPos();
            const float height = 24f;
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            drawList.AddRectFilled(start, new Vector2F(start.X + width, start.Y + height),
                ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.Panel, 0.75f)));
            drawList.AddLine(new Vector2F(start.X, start.Y + height - 1f),
                new Vector2F(start.X + width, start.Y + height - 1f),
                ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.Border, 0.65f)));
            float textY = start.Y + ((height - ImGui.GetFontSize()) * 0.5f);
            EditorUi.DrawTextEllipsized(drawList, label, new Vector2F(start.X + 10f, textY), width - 20f,
                ImGui.GetColorU32(EditorTheme.TextSecondary));
            ImGui.Dummy(new Vector2F(width, height));
        }

        /// <summary>
        /// Renders one commit row with graph lane, subject, ref badges, author and date.
        /// Returns true when the row was clicked.
        /// </summary>
        private static bool RenderCommitRow(GitCommitInfo commit, int index, bool selected, float rowWidth)
        {
            const float rowHeight = 30f;
            Vector2F start = ImGui.GetCursorScreenPos();
            bool clicked = ImGui.InvisibleButton("##gitCommitRow" + index, new Vector2F(rowWidth, rowHeight));
            bool hovered = ImGui.IsItemHovered();
            Vector2F end = new Vector2F(start.X + rowWidth, start.Y + rowHeight);
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            if (selected)
            {
                drawList.AddRectFilled(start, end, ImGui.GetColorU32(EditorTheme.Selection));
                drawList.AddRect(start, end,
                    ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.SelectionBorder, 0.55f)));
            }
            else if (hovered)
            {
                drawList.AddRectFilled(start, end, ImGui.GetColorU32(EditorTheme.SurfaceHover));
            }

            Vector4F laneColor = LaneColor(commit.Hash);
            float centerY = start.Y + (rowHeight * 0.5f);
            float graphX = start.X + 22f;
            drawList.AddLine(new Vector2F(graphX, start.Y), new Vector2F(graphX, end.Y),
                ImGui.GetColorU32(EditorTheme.WithAlpha(laneColor, 0.38f)), 1.5f);
            drawList.AddCircleFilled(new Vector2F(graphX, centerY), 4f, ImGui.GetColorU32(laneColor));
            if (selected)
            {
                drawList.AddCircle(new Vector2F(graphX, centerY), 5.5f,
                    ImGui.GetColorU32(EditorTheme.TextPrimary), 16, 1.2f);
            }

            ColumnLayout(start, rowWidth, out float subjectX, out float subjectW, out float authorX, out float authorW,
                out float dateX, out float dateW);
            float textY = start.Y + ((rowHeight - ImGui.GetFontSize()) * 0.5f);
            List<string> refs = ParseRefs(commit.Refs);
            float badgeTotal = 0f;
            int shownRefs = 0;
            for (int i = 0; i < refs.Count; i++)
            {
                float width = GitUi.MeasureBadge(refs[i]) + 4f;
                if (i > 0 && badgeTotal + width > MathF.Min(subjectW * 0.55f, 210f))
                {
                    break;
                }

                badgeTotal += width;
                shownRefs++;
            }

            float subjectMax = subjectW;
            float badgeStart = authorX;
            if (shownRefs > 0 && subjectW - badgeTotal > 80f)
            {
                badgeStart = authorX - badgeTotal;
                subjectMax = MathF.Max(40f, badgeStart - subjectX - 8f);
            }
            else
            {
                shownRefs = 0;
            }

            Vector4F subjectColor = selected ? EditorTheme.TextPrimary : EditorTheme.TextSecondary;
            EditorUi.DrawTextEllipsized(drawList, commit.Subject, new Vector2F(subjectX, textY), subjectMax,
                ImGui.GetColorU32(subjectColor));
            float badgeX = badgeStart;
            for (int i = 0; i < shownRefs; i++)
            {
                string label = refs[i];
                GitUi.DrawBadge(drawList, label, badgeX, centerY, GitUi.RefColor(label));
                badgeX += GitUi.MeasureBadge(label) + 4f;
            }

            EditorUi.DrawTextEllipsized(drawList, commit.Author, new Vector2F(authorX, textY), authorW,
                ImGui.GetColorU32(EditorTheme.TextMuted));
            EditorUi.DrawTextEllipsized(drawList, FormatRowDate(commit.Date), new Vector2F(dateX, textY), dateW,
                ImGui.GetColorU32(EditorTheme.TextMuted));
            return clicked;
        }

        /// <summary>
        /// Parses a decorated refs string into display labels.
        /// </summary>
        private static List<string> ParseRefs(string refs)
        {
            List<string> labels = new List<string>();
            if (string.IsNullOrWhiteSpace(refs))
            {
                return labels;
            }

            string[] parts = refs.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                string label = GitUi.FormatRefLabel(parts[i]);
                if (label.Length > 0 && !labels.Contains(label))
                {
                    labels.Add(label);
                }
            }

            return labels;
        }

        /// <summary>
        /// Returns the graph lane colour for a commit hash.
        /// </summary>
        private static Vector4F LaneColor(string hash)
        {
            Vector4F[] colors =
            {
                EditorTheme.AccentHover, EditorTheme.Success, EditorTheme.Purple, EditorTheme.Warning, EditorTheme.Cyan,
                EditorTheme.Pink
            };
            int sum = 0;
            string value = hash ?? string.Empty;
            for (int i = 0; i < value.Length; i++)
            {
                sum = unchecked((sum * 31) + value[i]);
            }

            return colors[(sum & 0x7FFFFFFF) % colors.Length];
        }

        /// <summary>
        /// Renders the commit details card with metadata, actions and changed files.
        /// </summary>
        private void RenderCommitDetails(float width, float height)
        {
            GitUi.BeginCard("##GitCommitDetailsCard", new Vector2F(width, height), false, EditorTheme.PanelAlt, true);
            if (_selectedCommit == null)
            {
                GitUi.EmptyState(FontAwesome5.InfoCircle, Loc.T("Select a commit to inspect details."),
                    string.Empty);
                GitUi.EndCard();
                return;
            }

            EnsureCommitFiles();
            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextPrimary);
            ImGui.TextWrapped(_selectedCommit.Subject);
            ImGui.PopStyleColor();
            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextMuted);
            ImGui.TextWrapped($"{_selectedCommit.Author} · {FormatDetailDate(_selectedCommit.Date)} · {_selectedCommit.ShortHash}");
            ImGui.PopStyleColor();
            DrawRefBadges(_selectedCommit.Refs);
            if (GitUi.FlatButton("copyCommitHash", FontAwesome5.Sync, Loc.T("Copy Hash"), Loc.T("Copy Hash")))
            {
                TryCopyCommitHash();
            }

            ImGui.SameLine(0f, 4f);
            if (GitUi.FlatButton("openCommitGitHub", FontAwesome5.Code, Loc.T("Open on GitHub"),
                    Loc.T("Open Commit on GitHub")))
            {
                OpenSelectedCommitOnGitHub();
            }

            ImGui.Dummy(new Vector2F(0f, 2f));
            ImGui.Separator();
            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextSecondary);
            ImGui.TextUnformatted(Loc.F("Files ({0})", _commitFiles.Count));
            ImGui.PopStyleColor();
            float filesHeight = MathF.Max(22f, ImGui.GetContentRegionAvail().Y);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(0f, 0f));
            ImGui.BeginChild("##GitCommitFiles", new Vector2F(0f, filesHeight), false,
                ImGuiWindowFlags.HorizontalScrollbar);
            if (_commitFiles.Count == 0)
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextMuted);
                ImGui.TextUnformatted(Loc.T("No file details."));
                ImGui.PopStyleColor();
            }
            else
            {
                float rowWidth = MathF.Max(120f, ImGui.GetContentRegionAvail().X);
                ImDrawListPtr drawList = ImGui.GetWindowDrawList();
                for (int i = 0; i < _commitFiles.Count; i++)
                {
                    GitCommitFileChange file = _commitFiles[i];
                    Vector2F start = ImGui.GetCursorScreenPos();
                    const float rowHeight = 21f;
                    string status = string.IsNullOrEmpty(file.Status) ? "?" : file.Status;
                    Vector4F color = CommitFileColor(status);
                    drawList.AddText(new Vector2F(start.X + 2f, start.Y + ((rowHeight - ImGui.GetFontSize()) * 0.5f)),
                        ImGui.GetColorU32(color), status);
                    EditorUi.DrawTextEllipsized(drawList, file.Path,
                        new Vector2F(start.X + 38f, start.Y + ((rowHeight - ImGui.GetFontSize()) * 0.5f)),
                        MathF.Max(40f, rowWidth - 42f), ImGui.GetColorU32(EditorTheme.TextSecondary));
                    ImGui.Dummy(new Vector2F(rowWidth, rowHeight));
                }
            }

            ImGui.EndChild();
            ImGui.PopStyleVar();
            GitUi.EndCard();
        }

        /// <summary>
        /// Draws parsed ref badges inline at the current cursor and advances vertical space.
        /// </summary>
        private static void DrawRefBadges(string refs)
        {
            List<string> labels = ParseRefs(refs);
            if (labels.Count == 0)
            {
                return;
            }

            Vector2F start = ImGui.GetCursorScreenPos();
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            float x = start.X;
            float centerY = start.Y + 10f;
            for (int i = 0; i < labels.Count && i < 6; i++)
            {
                GitUi.DrawBadge(drawList, labels[i], x, centerY, GitUi.RefColor(labels[i]));
                x += GitUi.MeasureBadge(labels[i]) + 4f;
            }

            ImGui.Dummy(new Vector2F(MathF.Max(0f, x - start.X), 20f));
        }

        /// <summary>
        /// Loads changed files for the selected commit when the selection changes.
        /// </summary>
        private void EnsureCommitFiles()
        {
            if (_selectedCommit == null)
            {
                _commitFiles.Clear();
                _loadedCommitHash = "\0";
                return;
            }

            if (string.Equals(_loadedCommitHash, _selectedCommit.Hash, StringComparison.Ordinal))
            {
                return;
            }

            _loadedCommitHash = _selectedCommit.Hash;
            _commitFiles.Clear();
            if (_status.IsRepository)
            {
                _commitFiles.AddRange(GitService.GetCommitFiles(_status.RepositoryRoot, _selectedCommit.Hash, out _));
            }
        }

        /// <summary>
        /// Copies the selected commit hash to the clipboard.
        /// </summary>
        private void TryCopyCommitHash()
        {
            if (_selectedCommit == null)
            {
                return;
            }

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

        /// <summary>
        /// Opens the selected commit on GitHub in the browser.
        /// </summary>
        private void OpenSelectedCommitOnGitHub()
        {
            if (_selectedCommit == null)
            {
                return;
            }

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

        /// <summary>
        /// Renders the Rider-style Branches section.
        /// </summary>
        private void RenderBranchesView()
        {
            RenderBranchesToolbar();
            RenderNewBranchCard();
            float listHeight = MathF.Max(80f, ImGui.GetContentRegionAvail().Y - FeedbackHeight());
            RenderBranchList(listHeight);
            RenderFeedback();
        }

        /// <summary>
        /// Renders the top branch action toolbar.
        /// </summary>
        private void RenderBranchesToolbar()
        {
            GitBranchInfo selectedInfo = FindBranch(_selectedBranch);
            if (GitUi.FlatButton("branchRefresh", FontAwesome5.Sync, Loc.T("Refresh"), Loc.T("Refresh")))
            {
                GitService.NotifyChanged();
                Reload();
                _message = Loc.T("Repository status refreshed.");
                _messageIsError = false;
            }

            ImGui.SameLine(0f, 4f);
            if (GitUi.FlatButton("branchCheckout", FontAwesome5.Check, Loc.T("Checkout"), Loc.T("Checkout"),
                    selectedInfo != null))
            {
                string target = selectedInfo == null ? string.Empty : BranchCheckoutName(selectedInfo);
                if (target.Length > 0)
                {
                    RunAction(Loc.T("Checkout"), () => GitService.Checkout(_status.RepositoryRoot, target));
                }
            }

            ImGui.SameLine(0f, 4f);
            if (GitUi.FlatButton("branchMerge", FontAwesome5.ExchangeAlt, Loc.T("Merge"), Loc.T("Merge"),
                    selectedInfo != null && !selectedInfo.IsCurrent))
            {
                string name = selectedInfo.Name;
                RunAction(Loc.T("Merge"), () => GitService.Merge(_status.RepositoryRoot, name));
            }

            ImGui.SameLine(0f, 4f);
            if (GitUi.FlatButton("branchDelete", FontAwesome5.Trash, Loc.T("Delete Branch"), Loc.T("Delete Branch"),
                    selectedInfo != null && !selectedInfo.IsRemote && !selectedInfo.IsCurrent))
            {
                string name = selectedInfo.Name;
                RunAction(Loc.T("Delete Branch"), () => GitService.DeleteBranch(_status.RepositoryRoot, name));
            }

            ImGui.Dummy(new Vector2F(0f, 2f));
        }

        /// <summary>
        /// Renders the compact create-branch card.
        /// </summary>
        private void RenderNewBranchCard()
        {
            Vector2F available = ImGui.GetContentRegionAvail();
            float width = MathF.Max(240f, available.X);
            float createWidth = GitUi.MeasureFlatButton(FontAwesome5.Plus, Loc.T("Create Branch"));
            GitUi.BeginCard("##GitNewBranchCard", new Vector2F(width, 64f), false, EditorTheme.PanelAlt, true);
            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextSecondary);
            ImGui.TextUnformatted(Loc.T("New branch name"));
            ImGui.PopStyleColor();
            PushFilterInputStyle();
            ImGui.SetNextItemWidth(MathF.Max(80f, ImGui.GetContentRegionAvail().X - createWidth - 6f));
            _newBranchName.InputText("##GitNewBranch", 128);
            PopFilterInputStyle();
            ImGui.SameLine(0f, 6f);
            if (GitUi.FlatButton("gitCreateBranch", FontAwesome5.Plus, Loc.T("Create Branch"),
                    Loc.T("Create Branch"), true, true))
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

            GitUi.EndCard();
        }

        /// <summary>
        /// Renders local and remote branch rows inside a floating card.
        /// </summary>
        private void RenderBranchList(float height)
        {
            Vector2F available = ImGui.GetContentRegionAvail();
            float width = MathF.Max(240f, available.X);
            GitUi.BeginCard("##GitBranchListCard", new Vector2F(width, height), true, EditorTheme.Background);
            float rowWidth = MathF.Max(220f, ImGui.GetContentRegionAvail().X);
            ImGui.Dummy(new Vector2F(rowWidth, 4f));
            RenderBranchSectionHeader(Loc.T("Local branches"), rowWidth);
            bool anyLocal = false;
            for (int i = 0; i < _branches.Count; i++)
            {
                GitBranchInfo branch = _branches[i];
                if (branch.IsRemote)
                {
                    continue;
                }

                anyLocal = true;
                RenderBranchRow(branch, i, rowWidth);
            }

            if (!anyLocal)
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextMuted);
                ImGui.TextUnformatted(Loc.T("No local branches."));
                ImGui.PopStyleColor();
            }

            RenderBranchSectionHeader(Loc.T("Remote branches"), rowWidth);
            bool anyRemote = false;
            for (int i = 0; i < _branches.Count; i++)
            {
                GitBranchInfo branch = _branches[i];
                if (!branch.IsRemote)
                {
                    continue;
                }

                anyRemote = true;
                RenderBranchRow(branch, i, rowWidth);
            }

            if (!anyRemote)
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextMuted);
                ImGui.TextUnformatted(Loc.T("No remote branches."));
                ImGui.PopStyleColor();
            }

            GitUi.EndCard();
        }

        /// <summary>
        /// Draws a branch group header row.
        /// </summary>
        private static void RenderBranchSectionHeader(string title, float width)
        {
            Vector2F start = ImGui.GetCursorScreenPos();
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            drawList.AddRectFilled(start, new Vector2F(start.X + width, start.Y + 22f),
                ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.PanelAlt, 0.85f)));
            EditorUi.DrawTextEllipsized(drawList, title, new Vector2F(start.X + 8f, start.Y + 3f), width - 16f,
                ImGui.GetColorU32(EditorTheme.TextMuted));
            ImGui.Dummy(new Vector2F(width, 22f));
        }

        /// <summary>
        /// Renders one interactive branch row.
        /// </summary>
        private void RenderBranchRow(GitBranchInfo branch, int index, float rowWidth)
        {
            const float rowHeight = 32f;
            bool selected = string.Equals(branch.Name, _selectedBranch, StringComparison.Ordinal);
            Vector2F start = ImGui.GetCursorScreenPos();
            bool clicked = ImGui.InvisibleButton("##gitBranchRow" + index, new Vector2F(rowWidth, rowHeight));
            bool hovered = ImGui.IsItemHovered();
            Vector2F end = new Vector2F(start.X + rowWidth, start.Y + rowHeight);
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            if (selected)
            {
                drawList.AddRectFilled(start, end, ImGui.GetColorU32(EditorTheme.Selection), 4f);
                drawList.AddRect(start, end,
                    ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.SelectionBorder, 0.5f)), 4f);
            }
            else if (hovered)
            {
                drawList.AddRectFilled(start, end, ImGui.GetColorU32(EditorTheme.SurfaceHover), 4f);
            }

            float textY = start.Y + ((rowHeight - ImGui.GetFontSize()) * 0.5f);
            Vector4F accent = branch.IsRemote ? EditorTheme.Purple : EditorTheme.Success;
            Vector2F iconMin = new Vector2F(start.X + 8f, start.Y + ((rowHeight - 16f) * 0.5f));
            EditorUi.DrawTextCentered(drawList,
                branch.IsRemote ? FontAwesome5.CloudDownloadAlt : FontAwesome5.CodeBranch,
                iconMin, new Vector2F(iconMin.X + 16f, iconMin.Y + 16f),
                ImGui.GetColorU32(branch.IsCurrent ? EditorTheme.AccentHover : accent));
            string name = (branch.IsCurrent ? "* " : string.Empty) + branch.Name;
            float nameMax = MathF.Max(60f, rowWidth * 0.52f);
            EditorUi.DrawTextEllipsized(drawList, name, new Vector2F(start.X + 30f, textY), nameMax,
                ImGui.GetColorU32(selected ? EditorTheme.TextPrimary : EditorTheme.TextSecondary));
            if (branch.IsCurrent)
            {
                float nameWidth = MathF.Min(nameMax, EditorUi.MeasureText(name).X);
                GitUi.DrawBadge(drawList, Loc.T("Current"), start.X + 30f + nameWidth + 6f,
                    start.Y + (rowHeight * 0.5f), EditorTheme.Success);
            }

            float metaX = start.X + 30f + nameMax + 12f;
            float metaWidth = MathF.Max(20f, end.X - metaX - 8f);
            string meta = !string.IsNullOrEmpty(branch.Upstream) ? branch.Upstream : branch.Subject;
            EditorUi.DrawTextEllipsized(drawList, meta, new Vector2F(metaX, textY), metaWidth,
                ImGui.GetColorU32(EditorTheme.TextMuted));
            if (hovered)
            {
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                ImGui.BeginTooltip();
                ImGui.TextUnformatted($"{branch.ShortHash}  {branch.Subject}");
                if (!string.IsNullOrEmpty(branch.Upstream))
                {
                    ImGui.TextDisabled("→ " + branch.Upstream);
                }

                ImGui.EndTooltip();
            }

            if (clicked)
            {
                _selectedBranch = branch.Name;
                if (ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left) && !branch.IsCurrent)
                {
                    CheckoutBranch(branch);
                }
            }
        }

        /// <summary>
        /// Checks out a branch branch and reports the result.
        /// </summary>
        private void CheckoutBranch(GitBranchInfo branch)
        {
            if (branch == null)
            {
                return;
            }

            string target = BranchCheckoutName(branch);
            if (target.Length == 0 || branch.IsCurrent)
            {
                return;
            }

            RunAction(Loc.T("Checkout"), () => GitService.Checkout(_status.RepositoryRoot, target));
            if (!_messageIsError)
            {
                _selectedBranch = target;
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

            Vector4F color = _messageIsError ? EditorTheme.Error : EditorTheme.TextMuted;
            ImGui.PushStyleColor(ImGuiCol.Text, color);
            ImGui.TextWrapped(_message);
            ImGui.PopStyleColor();
        }

        /// <summary>
        /// Returns the vertical space reserved for the feedback line.
        /// </summary>
        private float FeedbackHeight()
        {
            return string.IsNullOrEmpty(_message) ? 0f : 24f;
        }

        /// <summary>
        /// Formats a commit ISO date as a Rider-style group label (Today, Yesterday or date).
        /// </summary>
        private static string FormatDateGroup(string isoDate)
        {
            if (!TryGetLocalDate(isoDate, out DateTimeOffset date))
            {
                return Loc.T("Unknown date");
            }

            DateTime today = DateTime.Today;
            if (date.Date == today)
            {
                return Loc.T("Today");
            }

            if (date.Date == today.AddDays(-1))
            {
                return Loc.T("Yesterday");
            }

            return date.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Formats a commit date for the log date column.
        /// </summary>
        private static string FormatRowDate(string isoDate)
        {
            if (!TryGetLocalDate(isoDate, out DateTimeOffset date))
            {
                return string.Empty;
            }

            DateTime today = DateTime.Today;
            if (date.Date == today)
            {
                return date.ToString("HH:mm", CultureInfo.InvariantCulture);
            }

            return date.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Formats a commit date for the details panel.
        /// </summary>
        private static string FormatDetailDate(string isoDate)
        {
            return TryGetLocalDate(isoDate, out DateTimeOffset date)
                ? date.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                : isoDate;
        }

        /// <summary>
        /// Tries to parse an ISO-8601 commit date into local time.
        /// </summary>
        private static bool TryGetLocalDate(string isoDate, out DateTimeOffset local)
        {
            if (DateTimeOffset.TryParse(isoDate, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind,
                    out DateTimeOffset parsed))
            {
                local = parsed.ToLocalTime();
                return true;
            }

            local = default;
            return false;
        }

        /// <summary>
        /// Returns the colour used for a commit file status label.
        /// </summary>
        private static Vector4F CommitFileColor(string status)
        {
            char code = string.IsNullOrEmpty(status) ? '?' : status[0];
            switch (code)
            {
                case 'A':
                    return EditorTheme.Success;
                case 'D':
                    return EditorTheme.Error;
                case 'R':
                case 'C':
                    return EditorTheme.Info;
                case 'M':
                    return EditorTheme.Warning;
                default:
                    return EditorTheme.TextMuted;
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
            if (!result.Success)
            {
                SpaceWork?.Notifications?.Add(NotificationSeverity.Error, status, "Git",
                    NotificationTarget.History);
            }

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
            if (string.Equals(baseBranch, _status.Branch, StringComparison.Ordinal))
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
