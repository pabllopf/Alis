using System;
using System.Collections.Generic;
using System.Globalization;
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
    ///     Rider-style Local Changes tool window: inner navigation rail, branch/remote toolbar,
    ///     commit composer, grouped staged/unstaged file list with status letters, side-by-side
    ///     diff card with inline highlighted lines and discard confirmation backed by
    ///     <see cref="GitService" />.
    /// </summary>
    public class ChangesWindow : IWindow
    {
        /// <summary>Window title.</summary>
        public static string WindowName => $"{FontAwesome5.FileAlt} {Loc.T("Changes")}###ChangesWindow";

        /// <summary>
        /// The commit message text
        /// </summary>
        private string _commitMessageText = string.Empty;
        /// <summary>
        /// The git status result
        /// </summary>
        private GitStatusResult _status = new GitStatusResult();
        /// <summary>
        /// The loaded branches
        /// </summary>
        private readonly List<GitBranchInfo> _branches = new List<GitBranchInfo>();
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
            EditorUi.ObserveToolWindowBounds(SpaceWork, EditorToolWindowId.Changes);
            if (open)
            {
                EnsureLoaded();
                Vector2F available = ImGui.GetContentRegionAvail();
                float height = MathF.Max(180f, available.Y);
                GitUi.BeginRail("##ChangesGitRail", new Vector2F(GitUi.RailWidth, height));
                RenderRail(ImGui.GetContentRegionAvail().X);
                GitUi.EndRail();

                ImGui.SameLine(0f, 6f);
                ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(0f, 0f));
                ImGui.BeginChild("##ChangesMain", new Vector2F(0f, height), false, ImGuiWindowFlags.None);
                RenderMain();
                ImGui.EndChild();
                ImGui.PopStyleVar();
                RenderDiscardModal();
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
            string branchCount = _branches.Count > 0
                ? _branches.Count.ToString(CultureInfo.InvariantCulture)
                : string.Empty;
            if (GitUi.RailItem("changes", FontAwesome5.FileAlt, Loc.T("Local Changes"), changesBadge, true, width))
            {
                _message = string.Empty;
            }

            if (GitUi.RailItem("branches", FontAwesome5.CodeBranch, Loc.T("Branches"), branchCount, false, width))
            {
                SpaceWork?.HistoryWindow?.ShowSection(GitSection.Branches);
                SpaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.History);
            }

            if (GitUi.RailItem("log", FontAwesome5.History, Loc.T("Log"), string.Empty, false, width))
            {
                SpaceWork?.HistoryWindow?.ShowSection(GitSection.Log);
                SpaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.History);
            }

            if (GitUi.RailItem("console", FontAwesome5.Terminal, Loc.T("Console"), string.Empty, false, width))
            {
                SpaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.Console);
            }
        }

        /// <summary>
        /// Renders the main Local Changes content pane.
        /// </summary>
        private void RenderMain()
        {
            if (!_status.IsRepository)
            {
                RenderUnavailable();
                return;
            }

            RenderToolbar();
            ImGui.Dummy(new Vector2F(0f, 2f));
            RenderCommitComposer();
            ImGui.Dummy(new Vector2F(0f, 4f));
            Vector2F available = ImGui.GetContentRegionAvail();
            float width = MathF.Max(260f, available.X);
            float bodyHeight = MathF.Max(90f, available.Y - FeedbackHeight());
            float listWidth = Math.Clamp(width * 0.40f, 220f, 430f);
            RenderFileListCard(listWidth, bodyHeight);
            ImGui.SameLine(0f, 6f);
            RenderDiffCard(MathF.Max(120f, width - listWidth - 6f), bodyHeight);
            RenderFeedback();
        }

        /// <summary>
        /// Renders the unavailable repository state with the initialize action.
        /// </summary>
        private void RenderUnavailable()
        {
            GitUi.EmptyState(FontAwesome5.CodeBranch, Loc.T("Not a Git repository."),
                GitUi.DescribeUnavailable(_status));
            if (!string.IsNullOrEmpty(ProjectPath) && GitService.IsAvailable && !OperatingSystem.IsBrowser())
            {
                if (GitUi.FlatButton("changesInitRepo", FontAwesome5.Plus, Loc.T("Initialize Repository"),
                        Loc.T("Initialize Repository"), true, true))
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

            RenderFeedback();
        }

        /// <summary>
        /// Renders the top toolbar with branch selector and remote actions.
        /// </summary>
        private void RenderToolbar()
        {
            GitBranchInfo chosen = GitUi.BranchSelector("changes", _status, _branches, true);
            if (chosen != null && !chosen.IsCurrent)
            {
                string target = BranchCheckoutName(chosen);
                if (target.Length > 0)
                {
                    RunAction(Loc.T("Checkout"), () => GitService.Checkout(_status.RepositoryRoot, target));
                }
            }

            ImGui.SameLine(0f, 8f);
            if (GitUi.FlatButton("changesRefresh", FontAwesome5.Sync, string.Empty, Loc.T("Refresh")))
            {
                Reload();
                _message = Loc.T("Repository status refreshed.");
                _messageIsError = false;
            }

            ImGui.SameLine(0f, 2f);
            if (GitUi.FlatButton("changesFetch", FontAwesome5.CloudDownloadAlt, Loc.T("Fetch"), Loc.T("Fetch")))
            {
                RunAction(Loc.T("Fetch"), () => GitService.Fetch(_status.RepositoryRoot));
            }

            ImGui.SameLine(0f, 2f);
            if (GitUi.FlatButton("changesPull", FontAwesome5.ArrowDown, Loc.T("Pull"), Loc.T("Pull")))
            {
                RunAction(Loc.T("Pull"), () => GitService.Pull(_status.RepositoryRoot));
            }

            ImGui.SameLine(0f, 2f);
            if (GitUi.FlatButton("changesPush", FontAwesome5.ArrowUp, Loc.T("Push"), Loc.T("Push")))
            {
                RunAction(Loc.T("Push"), () => GitService.Push(_status.RepositoryRoot));
            }

            ImGui.SameLine(0f, 2f);
            if (GitUi.FlatButton("changesSync", FontAwesome5.ExchangeAlt, string.Empty, Loc.T("Sync")))
            {
                RunAction(Loc.T("Sync"), () => GitService.Sync(_status.RepositoryRoot));
            }

            ImGui.SameLine(0f, 8f);
            if (GitUi.FlatButton("changesGitHub", FontAwesome5.Code, string.Empty, Loc.T("Open on GitHub")))
            {
                OpenGitHub();
            }

            ImGui.SameLine(0f, 2f);
            if (GitUi.FlatButton("changesPr", FontAwesome5.ExchangeAlt, string.Empty, Loc.T("Create Pull Request")))
            {
                CreatePullRequest();
            }
        }

        /// <summary>
        /// Renders the commit message composer with Commit and Commit All actions.
        /// </summary>
        private void RenderCommitComposer()
        {
            Vector2F available = ImGui.GetContentRegionAvail();
            float width = MathF.Max(240f, available.X);
            float commitWidth = GitUi.MeasureFlatButton(FontAwesome5.Check, Loc.T("Commit"));
            float commitAllWidth = GitUi.MeasureFlatButton(FontAwesome5.CheckCircle, Loc.T("Commit All"));
            GitUi.BeginCard("##GitCommitComposer", new Vector2F(width, 58f), false, EditorTheme.PanelAlt, true);
            float inputWidth = MathF.Max(80f, ImGui.GetContentRegionAvail().X - commitWidth - commitAllWidth - 12f);
            ImGui.PushStyleColor(ImGuiCol.FrameBg, EditorTheme.Background);
            ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, EditorTheme.Surface);
            ImGui.PushStyleColor(ImGuiCol.FrameBgActive, EditorTheme.Surface);
            ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.BorderStrong);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 6f);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 1f);
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2F(8f, 5f));
            ImGui.SetNextItemWidth(inputWidth);
            ImGui.InputTextWithHint("##GitCommitMessage", Loc.T("Commit message"), ref _commitMessageText, 256);
            ImGui.PopStyleVar(3);
            ImGui.PopStyleColor(4);
            ImGui.SameLine(0f, 6f);
            if (GitUi.FlatButton("changesCommit", FontAwesome5.Check, Loc.T("Commit"), Loc.T("Commit"), true, true))
            {
                string message = _commitMessageText;
                RunAction(Loc.T("Commit"), () => GitService.Commit(_status.RepositoryRoot, message));
                if (!_messageIsError)
                {
                    _commitMessageText = string.Empty;
                }
            }

            ImGui.SameLine(0f, 4f);
            if (GitUi.FlatButton("changesCommitAll", FontAwesome5.CheckCircle, Loc.T("Commit All"),
                    Loc.T("Commit All")))
            {
                string message = _commitMessageText;
                RunAction(Loc.T("Commit All"), () => GitService.CommitAll(_status.RepositoryRoot, message));
                if (!_messageIsError)
                {
                    _commitMessageText = string.Empty;
                }
            }

            GitUi.EndCard();
        }

        /// <summary>
        /// Renders the changed-file list card with header and stage/discard actions.
        /// </summary>
        private void RenderFileListCard(float width, float height)
        {
            GitUi.BeginCard("##GitChangesListCard", new Vector2F(width, height), false, EditorTheme.Background);
            RenderFileListHeader(width);
            RenderFileListActions(width);
            float listHeight = MathF.Max(40f, ImGui.GetContentRegionAvail().Y);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(0f, 0f));
            ImGui.BeginChild("##GitChangesScroll", new Vector2F(0f, listHeight), false,
                ImGuiWindowFlags.HorizontalScrollbar);
            RenderFileRows();
            ImGui.EndChild();
            ImGui.PopStyleVar();
            GitUi.EndCard();
        }

        /// <summary>
        /// Draws the file list card header with change count.
        /// </summary>
        private void RenderFileListHeader(float width)
        {
            ImGui.PushStyleColor(ImGuiCol.ChildBg, EditorTheme.PanelAlt);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(8f, 5f));
            ImGui.BeginChild("##GitChangesListHeader", new Vector2F(width, 30f), false,
                ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextPrimary);
            ImGui.TextUnformatted(Loc.T("Changes"));
            ImGui.PopStyleColor();
            ImGui.SameLine();
            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextMuted);
            ImGui.TextUnformatted(_status.Changes.Count.ToString(CultureInfo.InvariantCulture));
            ImGui.PopStyleColor();
            ImGui.EndChild();
            ImGui.PopStyleVar();
            ImGui.PopStyleColor();
        }

        /// <summary>
        /// Draws the compact stage, unstage and discard action icon buttons.
        /// </summary>
        private void RenderFileListActions(float width)
        {
            GitFileChange selected = FindSelectedChange();
            ImGui.PushStyleColor(ImGuiCol.ChildBg, EditorTheme.PanelAlt);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(8f, 3f));
            ImGui.BeginChild("##GitChangesListActions", new Vector2F(width, 28f), false,
                ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
            if (GitUi.FlatButton("changesStageSelected", FontAwesome5.Plus, string.Empty, Loc.T("Stage"),
                    selected != null && selected.IsUnstaged, false, 22f))
            {
                string path = selected.Path;
                RunAction(Loc.T("Stage"), () => GitService.Stage(_status.RepositoryRoot, path));
            }

            ImGui.SameLine(0f, 2f);
            if (GitUi.FlatButton("changesUnstageSelected", FontAwesome5.Minus, string.Empty, Loc.T("Unstage"),
                    selected != null && selected.IsStaged, false, 22f))
            {
                string path = selected.Path;
                RunAction(Loc.T("Unstage"), () => GitService.Unstage(_status.RepositoryRoot, path));
            }

            ImGui.SameLine(0f, 2f);
            if (GitUi.FlatButton("changesDiscardSelected", FontAwesome5.Trash, string.Empty, Loc.T("Discard"),
                    selected != null && selected.IsUnstaged, false, 22f))
            {
                _pendingDiscardPath = selected.Path;
                _openDiscardPopup = true;
            }

            ImGui.SameLine(0f, 10f);
            if (GitUi.FlatButton("changesStageAll", FontAwesome5.AngleDoubleUp, string.Empty, Loc.T("Stage All"),
                    _status.UnstagedCount > 0, false, 22f))
            {
                RunAction(Loc.T("Stage All"), () => GitService.StageAll(_status.RepositoryRoot));
            }

            ImGui.SameLine(0f, 2f);
            if (GitUi.FlatButton("changesUnstageAll", FontAwesome5.AngleDoubleDown, string.Empty,
                    Loc.T("Unstage All"), _status.StagedCount > 0, false, 22f))
            {
                RunAction(Loc.T("Unstage All"), () => GitService.UnstageAll(_status.RepositoryRoot));
            }

            ImGui.EndChild();
            ImGui.PopStyleVar();
            ImGui.PopStyleColor();
        }

        /// <summary>
        /// Renders grouped staged and unstaged file rows.
        /// </summary>
        private void RenderFileRows()
        {
            if (_status.Changes.Count == 0)
            {
                GitUi.EmptyState(FontAwesome5.CheckCircle, Loc.T("Working tree clean."),
                    Loc.T("There are no local changes to commit."));
                return;
            }

            float rowWidth = MathF.Max(200f, ImGui.GetContentRegionAvail().X);
            bool stagedHeader = false;
            bool unstagedHeader = false;
            for (int i = 0; i < _status.Changes.Count; i++)
            {
                GitFileChange change = _status.Changes[i];
                if (change.IsStaged)
                {
                    if (!stagedHeader)
                    {
                        stagedHeader = true;
                        RenderChangeGroupHeader(Loc.T("Staged Changes"), _status.StagedCount, rowWidth);
                    }

                    RenderFileRow(change, i, true, rowWidth);
                }
            }

            for (int i = 0; i < _status.Changes.Count; i++)
            {
                GitFileChange change = _status.Changes[i];
                if (change.IsUnstaged)
                {
                    if (!unstagedHeader)
                    {
                        unstagedHeader = true;
                        RenderChangeGroupHeader(Loc.T("Unstaged Changes"), _status.UnstagedCount, rowWidth);
                    }

                    RenderFileRow(change, i, false, rowWidth);
                }
            }
        }

        /// <summary>
        /// Draws a group header row inside the changed-file list.
        /// </summary>
        private static void RenderChangeGroupHeader(string title, int count, float width)
        {
            Vector2F start = ImGui.GetCursorScreenPos();
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            drawList.AddRectFilled(start, new Vector2F(start.X + width, start.Y + 22f),
                ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.PanelAlt, 0.85f)));
            float textY = start.Y + ((22f - ImGui.GetFontSize()) * 0.5f);
            EditorUi.DrawTextEllipsized(drawList, $"{title}  ·  {count}", new Vector2F(start.X + 8f, textY),
                width - 16f, ImGui.GetColorU32(EditorTheme.TextMuted));
            ImGui.Dummy(new Vector2F(width, 22f));
        }

        /// <summary>
        /// Renders one clickable changed-file row with status letter, file name and directory.
        /// </summary>
        private void RenderFileRow(GitFileChange change, int index, bool staged, float rowWidth)
        {
            const float rowHeight = 29f;
            bool selected = string.Equals(change.Path, _selectedPath, StringComparison.Ordinal) &&
                            _selectedStaged == staged;
            Vector2F start = ImGui.GetCursorScreenPos();
            string id = "##gitChangeRow" + (staged ? "s" : "u") + index;
            bool clicked = ImGui.InvisibleButton(id, new Vector2F(rowWidth, rowHeight));
            bool hovered = ImGui.IsItemHovered();
            Vector2F end = new Vector2F(start.X + rowWidth, start.Y + rowHeight);
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            if (selected)
            {
                drawList.AddRectFilled(start, end, ImGui.GetColorU32(EditorTheme.Selection), 4f);
                drawList.AddRect(start, end,
                    ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.SelectionBorder, 0.55f)), 4f);
            }
            else if (hovered)
            {
                drawList.AddRectFilled(start, end, ImGui.GetColorU32(EditorTheme.SurfaceHover), 4f);
            }

            char status = FileStatusCode(change, staged);
            Vector4F statusColor = FileStatusColor(status, staged);
            float textY = start.Y + ((rowHeight - ImGui.GetFontSize()) * 0.5f);
            drawList.AddText(new Vector2F(start.X + 9f, textY), ImGui.GetColorU32(statusColor),
                status.ToString());
            string fileName = Path.GetFileName(change.Path);
            if (string.IsNullOrEmpty(fileName))
            {
                fileName = change.Path;
            }

            string directory = Path.GetDirectoryName(change.Path) ?? string.Empty;
            directory = directory.Replace('\\', '/');
            float nameX = start.X + 26f;
            float nameMax = MathF.Max(40f, (end.X - nameX) - 8f);
            float titleWidth = MathF.Min(nameMax, EditorUi.MeasureText(fileName).X);
            EditorUi.DrawTextEllipsized(drawList, fileName, new Vector2F(nameX, textY), nameMax,
                ImGui.GetColorU32(selected ? EditorTheme.TextPrimary : EditorTheme.TextSecondary));
            if (directory.Length > 0 && titleWidth + 12f < nameMax)
            {
                EditorUi.DrawTextEllipsized(drawList, directory,
                    new Vector2F(nameX + titleWidth + 8f, textY), nameMax - titleWidth - 8f,
                    ImGui.GetColorU32(EditorTheme.TextMuted));
            }

            if (hovered)
            {
                ImGui.BeginTooltip();
                ImGui.TextUnformatted(change.DisplayPath);
                ImGui.EndTooltip();
            }

            if (clicked)
            {
                _selectedPath = change.Path;
                _selectedStaged = staged;
                _diffText = string.Empty;
                RefreshDiff();
            }
        }

        /// <summary>
        /// Renders the side-by-side diff card with a file header and highlighted diff lines.
        /// </summary>
        private void RenderDiffCard(float width, float height)
        {
            GitUi.BeginCard("##GitChangesDiffCard", new Vector2F(width, height), false, EditorTheme.Background);
            RenderDiffHeader(width);
            float diffHeight = MathF.Max(40f, ImGui.GetContentRegionAvail().Y);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(0f, 0f));
            ImGui.BeginChild("##GitDiffScroll", new Vector2F(0f, diffHeight), false,
                ImGuiWindowFlags.HorizontalScrollbar);
            RenderDiffContent();
            ImGui.EndChild();
            ImGui.PopStyleVar();
            GitUi.EndCard();
        }

        /// <summary>
        /// Draws the diff card header showing the selected path and staging side.
        /// </summary>
        private void RenderDiffHeader(float width)
        {
            string title = string.IsNullOrEmpty(_selectedPath)
                ? Loc.T("Diff")
                : _selectedPath + "  ·  " + (_selectedStaged ? Loc.T("Staged") : Loc.T("Unstaged"));
            ImGui.PushStyleColor(ImGuiCol.ChildBg, EditorTheme.PanelAlt);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(8f, 5f));
            ImGui.BeginChild("##GitDiffHeader", new Vector2F(width, 30f), false,
                ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextSecondary);
            ImGui.TextUnformatted(EditorUi.Ellipsize(title, MathF.Max(60f, width - 28f)));
            ImGui.PopStyleColor();
            ImGui.EndChild();
            ImGui.PopStyleVar();
            ImGui.PopStyleColor();
        }

        /// <summary>
        /// Draws the selected diff with full-width tinted add/remove/hunk rows.
        /// </summary>
        private void RenderDiffContent()
        {
            float viewportWidth = MathF.Max(120f, ImGui.GetContentRegionAvail().X);
            if (string.IsNullOrEmpty(_selectedPath))
            {
                DrawEmptyDiffText(Loc.T("Select a changed file to inspect its diff."), viewportWidth);
                return;
            }

            if (string.IsNullOrEmpty(_diffText))
            {
                DrawEmptyDiffText(Loc.T("No diff available."), viewportWidth);
                return;
            }

            string[] lines = _diffText.Split(new[] {'\r', '\n'}, StringSplitOptions.None);
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            float lineHeight = ImGui.GetFontSize() + 5f;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (i == lines.Length - 1 && line.Length == 0)
                {
                    continue;
                }

                string display = line.Length > 600 ? line.Substring(0, 600) + "..." : line;
                Vector4F background = new Vector4F(0f, 0f, 0f, 0f);
                Vector4F foreground = EditorTheme.TextSecondary;
                if (line.StartsWith("+", StringComparison.Ordinal) &&
                    !line.StartsWith("+++", StringComparison.Ordinal))
                {
                    background = EditorTheme.WithAlpha(EditorTheme.Success, 0.12f);
                    foreground = EditorTheme.Success;
                }
                else if (line.StartsWith("-", StringComparison.Ordinal) &&
                         !line.StartsWith("---", StringComparison.Ordinal))
                {
                    background = EditorTheme.WithAlpha(EditorTheme.Error, 0.12f);
                    foreground = EditorTheme.Error;
                }
                else if (line.StartsWith("@@", StringComparison.Ordinal))
                {
                    background = EditorTheme.WithAlpha(EditorTheme.Info, 0.10f);
                    foreground = EditorTheme.Info;
                }
                else if (line.StartsWith("diff --git", StringComparison.Ordinal) ||
                         line.StartsWith("index ", StringComparison.Ordinal) ||
                         line.StartsWith("---", StringComparison.Ordinal) ||
                         line.StartsWith("+++", StringComparison.Ordinal))
                {
                    foreground = EditorTheme.TextMuted;
                }

                Vector2F start = ImGui.GetCursorScreenPos();
                float textWidth = EditorUi.MeasureText(display).X + 28f;
                float rowWidth = MathF.Max(viewportWidth, textWidth);
                if (background.W > 0f || background.X > 0f || background.Y > 0f || background.Z > 0f)
                {
                    drawList.AddRectFilled(start, new Vector2F(start.X + rowWidth, start.Y + lineHeight),
                        ImGui.GetColorU32(background));
                }

                drawList.AddText(new Vector2F(start.X + 10f, start.Y + ((lineHeight - ImGui.GetFontSize()) * 0.5f)),
                    ImGui.GetColorU32(foreground), display.Length == 0 ? " " : display);
                ImGui.Dummy(new Vector2F(rowWidth, lineHeight));
            }
        }

        /// <summary>
        /// Draws a muted empty-state line at the top of the diff view.
        /// </summary>
        private static void DrawEmptyDiffText(string text, float width)
        {
            Vector2F start = ImGui.GetCursorScreenPos();
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            EditorUi.DrawTextEllipsized(drawList, text, new Vector2F(start.X + 12f, start.Y + 12f),
                MathF.Max(40f, width - 24f), ImGui.GetColorU32(EditorTheme.TextMuted));
            ImGui.Dummy(new Vector2F(width, 34f));
        }

        /// <summary>
        /// Renders the feedback line beneath the Local Changes body.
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
            _branches.Clear();
            if (!_status.IsRepository)
            {
                _selectedPath = string.Empty;
                _diffText = string.Empty;
                return;
            }

            _branches.AddRange(GitService.GetBranches(_status.RepositoryRoot, out _));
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
        /// Forces the diff for the selected path to reload.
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

            if (_selectedStaged && !selected.IsStaged)
            {
                _selectedStaged = false;
            }
            else if (!_selectedStaged && !selected.IsUnstaged)
            {
                _selectedStaged = selected.IsStaged;
            }

            if (selected.State == GitFileState.Untracked)
            {
                try
                {
                    string fullPath = Path.Combine(_status.RepositoryRoot,
                        selected.Path.Replace('/', Path.DirectorySeparatorChar));
                    if (File.Exists(fullPath) && new FileInfo(fullPath).Length <= 200000)
                    {
                        string content = File.ReadAllText(fullPath);
                        _diffText = AddAllLinesAsAdditions(content);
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
        /// Formats untracked file content as added lines in unified diff style.
        /// </summary>
        private static string AddAllLinesAsAdditions(string content)
        {
            string[] lines = (content ?? string.Empty).Split(new[] {'\r', '\n'}, StringSplitOptions.None);
            System.Text.StringBuilder builder = new System.Text.StringBuilder();
            for (int i = 0; i < lines.Length; i++)
            {
                if (i == lines.Length - 1 && lines[i].Length == 0)
                {
                    break;
                }

                builder.Append('+').Append(lines[i]).Append('\n');
            }

            return builder.ToString();
        }

        /// <summary>
        /// Finds the currently selected file change in the loaded status.
        /// </summary>
        private GitFileChange FindSelectedChange()
        {
            for (int i = 0; i < _status.Changes.Count; i++)
            {
                if (string.Equals(_status.Changes[i].Path, _selectedPath, StringComparison.Ordinal))
                {
                    return _status.Changes[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Returns a single concise status letter for a file row.
        /// </summary>
        private static char FileStatusCode(GitFileChange change, bool staged)
        {
            if (change.State == GitFileState.Untracked)
            {
                return 'U';
            }

            if (change.State == GitFileState.Conflicted)
            {
                return '!';
            }

            char code = staged ? change.IndexStatus : change.WorkTreeStatus;
            if (code == ' ' || code == '?')
            {
                code = staged ? change.WorkTreeStatus : change.IndexStatus;
            }

            switch (code)
            {
                case '?':
                    return 'U';
                case 'A':
                case 'M':
                case 'D':
                case 'R':
                case 'C':
                case 'T':
                case 'U':
                    return code;
                default:
                    return change.State switch
                    {
                        GitFileState.Added => 'A',
                        GitFileState.Deleted => 'D',
                        GitFileState.Renamed => 'R',
                        GitFileState.Copied => 'C',
                        GitFileState.TypeChanged => 'T',
                        _ => 'M'
                    };
            }
        }

        /// <summary>
        /// Returns the colour for a file status letter.
        /// </summary>
        private static Vector4F FileStatusColor(char status, bool staged)
        {
            switch (status)
            {
                case 'A':
                case 'U':
                    return EditorTheme.Success;
                case 'D':
                    return EditorTheme.Error;
                case 'R':
                case 'C':
                    return EditorTheme.Info;
                case '!':
                    return EditorTheme.Error;
                default:
                    return staged ? EditorTheme.Info : EditorTheme.Warning;
            }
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
                    NotificationTarget.Changes);
            }

            _loadedRoot = "\0";
            Reload();
        }

        /// <summary>
        /// Checks out the local name of a branch.
        /// </summary>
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
            if (string.Equals(baseBranch, _status.Branch, StringComparison.Ordinal))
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
    }
}
