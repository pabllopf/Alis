using System;
using System.Collections.Generic;
using System.Globalization;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

namespace Alis.App.Engine.Menus
{
    /// <summary>
    ///     Searchable documentation browser modal for the Help menu. It lists every indexed
    ///     Markdown document from the repository, filters them live and renders the selected
    ///     document inline.
    /// </summary>
    internal static class HelpDocumentationPopup
    {
        /// <summary>
        /// The popup title
        /// </summary>
        private const string PopupTitle = "Documentation";
        /// <summary>
        /// The open requested
        /// </summary>
        private static bool _openRequested;
        /// <summary>
        /// The requested document
        /// </summary>
        private static string _requestedDocument = string.Empty;
        /// <summary>
        /// The focus search
        /// </summary>
        private static bool _focusSearch;
        /// <summary>
        /// The query
        /// </summary>
        private static string _query = string.Empty;
        /// <summary>
        /// The viewing path
        /// </summary>
        private static string _viewingPath = string.Empty;
        /// <summary>
        /// The viewing title
        /// </summary>
        private static string _viewingTitle = string.Empty;
        /// <summary>
        /// The viewing error
        /// </summary>
        private static string _viewingError = string.Empty;
        /// <summary>
        /// The viewing lines
        /// </summary>
        private static string[] _viewingLines = Array.Empty<string>();
        /// <summary>
        /// The results
        /// </summary>
        private static List<DocumentationSearchResult> _results = new List<DocumentationSearchResult>();
        /// <summary>
        /// The results root
        /// </summary>
        private static string _resultsRoot = "\0";
        /// <summary>
        /// The results query
        /// </summary>
        private static string _resultsQuery = "\0";
        /// <summary>
        /// The results dirty
        /// </summary>
        private static bool _resultsDirty = true;
        /// <summary>
        /// The indexed count
        /// </summary>
        private static int _indexedCount;

        /// <summary>Gets the number of visible documentation results after rendering.</summary>
        internal static int ResultCount => _results.Count;

        /// <summary>Gets the relative path of the first visible documentation result.</summary>
        internal static string FirstResultPath => _results.Count > 0 ? _results[0].RelativePath : string.Empty;

        /// <summary>Gets whether the modal is currently showing a document body.</summary>
        internal static bool IsViewingDocument => _viewingPath.Length > 0;

        /// <summary>Gets the relative path of the document currently shown.</summary>
        internal static string ViewingPath => _viewingPath;

        /// <summary>Gets the number of lines in the document currently shown.</summary>
        internal static int ViewingLineCount => _viewingLines.Length;

        /// <summary>Requests opening the documentation search modal.</summary>
        internal static void OpenSearch()
        {
            _openRequested = true;
            _requestedDocument = string.Empty;
            _focusSearch = true;
            _query = string.Empty;
            _viewingPath = string.Empty;
            _viewingLines = Array.Empty<string>();
            _viewingError = string.Empty;
            _resultsDirty = true;
        }

        /// <summary>Requests opening a specific indexed document in the modal.</summary>
        internal static void OpenDocument(SpaceWork spaceWork, string relativePath)
        {
            _openRequested = true;
            _requestedDocument = relativePath ?? string.Empty;
            _viewingPath = string.Empty;
            _viewingLines = Array.Empty<string>();
            _viewingError = string.Empty;
            _focusSearch = false;
            _resultsDirty = true;
        }

        /// <summary>Sets a query and clears the viewer for focused search tests.</summary>
        internal static void SetQueryForTests(string query)
        {
            _query = query ?? string.Empty;
            _viewingPath = string.Empty;
            _viewingLines = Array.Empty<string>();
            _resultsDirty = true;
            _focusSearch = false;
        }

        /// <summary>Resets transient popup state for tests.</summary>
        internal static void ResetForTests()
        {
            _openRequested = false;
            _requestedDocument = string.Empty;
            _query = string.Empty;
            _viewingPath = string.Empty;
            _viewingTitle = string.Empty;
            _viewingError = string.Empty;
            _viewingLines = Array.Empty<string>();
            _results.Clear();
            _resultsRoot = "\0";
            _resultsQuery = "\0";
            _resultsDirty = true;
            _focusSearch = false;
        }

        /// <summary>Renders the documentation modal when requested.</summary>
        internal static void Render(SpaceWork spaceWork)
        {
            string root = DocumentationIndex.FindDocumentationRoot(spaceWork?.Project.Path);
            _indexedCount = DocumentationIndex.IndexedDocumentCount(root);
            if (_openRequested)
            {
                _openRequested = false;
                if (!string.IsNullOrEmpty(_requestedDocument))
                {
                    LoadDocument(root, _requestedDocument);
                    _requestedDocument = string.Empty;
                }

                ImGui.OpenPopup(PopupTitle);
            }

            float displayWidth = ImGui.GetIo().DisplaySize.X;
            float displayHeight = ImGui.GetIo().DisplaySize.Y;
            if (displayWidth < 320f || displayHeight < 240f)
            {
                displayWidth = 1280f;
                displayHeight = 720f;
            }

            float width = Math.Clamp(displayWidth - 160f, 560f, 920f);
            float height = Math.Clamp(displayHeight - 150f, 420f, 680f);
            ImGui.SetNextWindowPos(
                new Vector2F(MathF.Max(20f, (displayWidth - width) * 0.5f),
                    MathF.Max(36f, (displayHeight - height) * 0.5f)), ImGuiCond.Always);
            ImGui.SetNextWindowSize(new Vector2F(width, height), ImGuiCond.Always);
            ImGui.PushStyleColor(ImGuiCol.PopupBg, EditorTheme.Panel);
            ImGui.PushStyleColor(ImGuiCol.WindowBg, EditorTheme.Panel);
            ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.BorderStrong);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 8f);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(12f, 12f));
            bool open = ImGui.BeginPopupModal(PopupTitle);
            if (!open)
            {
                ImGui.PopStyleVar(2);
                ImGui.PopStyleColor(3);
                return;
            }

            RenderSearchField(root);
            float footerHeight = 30f;
            float bodyHeight = MathF.Max(100f, ImGui.GetContentRegionAvail().Y - footerHeight - 6f);
            if (_viewingPath.Length > 0)
            {
                RenderDocumentViewer(root, bodyHeight);
            }
            else
            {
                RenderResults(root, bodyHeight);
            }

            RenderFooter(root);
            if (ImGui.IsKeyPressed(ImGuiKey.Escape))
            {
                ImGui.CloseCurrentPopup();
            }

            ImGui.EndPopup();
            ImGui.PopStyleVar(2);
            ImGui.PopStyleColor(3);
        }

        /// <summary>Draws the search row at the top of the modal.</summary>
        private static void RenderSearchField(string root)
        {
            if (_focusSearch)
            {
                ImGui.SetKeyboardFocusHere();
                _focusSearch = false;
            }

            ImGui.PushStyleColor(ImGuiCol.FrameBg, EditorTheme.Background);
            ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, EditorTheme.Surface);
            ImGui.PushStyleColor(ImGuiCol.FrameBgActive, EditorTheme.Surface);
            ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.BorderStrong);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 6f);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 1f);
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2F(10f, 7f));
            ImGui.SetNextItemWidth(-1f);
            string hint = FontAwesome5.Search + "  " + Loc.T("Search") + " " + Loc.T("Documentation") + "...";
            if (ImGui.InputTextWithHint("##HelpDocumentationSearch", hint, ref _query, 160))
            {
                _viewingPath = string.Empty;
                _viewingLines = Array.Empty<string>();
                _viewingError = string.Empty;
                _resultsDirty = true;
            }

            ImGui.PopStyleVar(3);
            ImGui.PopStyleColor(4);
            ImGui.Dummy(new Vector2F(0f, 6f));
            _ = root;
        }

        /// <summary>Renders the scrollable documentation result cards.</summary>
        private static void RenderResults(string root, float height)
        {
            EnsureResults(root);
            float count = _results.Count;
            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextMuted);
            ImGui.TextUnformatted(Loc.F("{0} matches", count));
            ImGui.PopStyleColor();
            ImGui.PushStyleColor(ImGuiCol.ChildBg, EditorTheme.Background);
            ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.Border);
            ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, 5f);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(4f, 4f));
            ImGui.BeginChild("##HelpDocumentationResults", new Vector2F(0f, height), true,
                ImGuiWindowFlags.None);
            if (_results.Count == 0)
            {
                ImGui.Dummy(new Vector2F(0f, 12f));
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextMuted);
                ImGui.TextWrapped(_query.Trim().Length == 0
                    ? Loc.T("No indexed documentation files were found.")
                    : Loc.T("No documentation matches your search."));
                ImGui.PopStyleColor();
            }
            else
            {
                float rowWidth = MathF.Max(120f, ImGui.GetContentRegionAvail().X);
                for (int i = 0; i < _results.Count; i++)
                {
                    RenderResultRow(root, _results[i], i, rowWidth);
                }
            }

            ImGui.EndChild();
            ImGui.PopStyleVar(2);
            ImGui.PopStyleColor(2);
        }

        /// <summary>Draws one clickable documentation result card.</summary>
        private static void RenderResultRow(string root, DocumentationSearchResult result, int index, float width)
        {
            const float rowHeight = 54f;
            Vector2F start = ImGui.GetCursorScreenPos();
            bool clicked = ImGui.InvisibleButton("##HelpDocumentationResult" + index, new Vector2F(width, rowHeight));
            bool hovered = ImGui.IsItemHovered();
            Vector2F end = new Vector2F(start.X + width, start.Y + rowHeight);
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            if (hovered)
            {
                drawList.AddRectFilled(start, end, ImGui.GetColorU32(EditorTheme.SurfaceHover), 5f);
                drawList.AddRect(start, end,
                    ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.SelectionBorder, 0.45f)), 5f);
            }

            float titleX = start.X + 10f;
            float titleY = start.Y + 6f;
            float pathWidth = MathF.Min(width * 0.42f, EditorUi.MeasureText(result.RelativePath).X);
            float titleWidth = MathF.Max(40f, width - 20f - pathWidth - 10f);
            EditorUi.DrawTextEllipsized(drawList, result.Title, new Vector2F(titleX, titleY), titleWidth,
                ImGui.GetColorU32(EditorTheme.TextPrimary));
            float pathX = end.X - pathWidth - 10f;
            EditorUi.DrawTextEllipsized(drawList, result.RelativePath, new Vector2F(pathX, titleY + 2f), pathWidth,
                ImGui.GetColorU32(EditorTheme.TextMuted));
            EditorUi.DrawTextEllipsized(drawList, result.Snippet, new Vector2F(titleX, titleY + 23f),
                MathF.Max(40f, width - 20f), ImGui.GetColorU32(EditorTheme.TextSecondary));
            if (result.LineNumber > 0)
            {
                drawList.AddText(new Vector2F(pathX, titleY + 23f), ImGui.GetColorU32(EditorTheme.TextMuted),
                    "L" + result.LineNumber.ToString(CultureInfo.InvariantCulture));
            }

            if (hovered)
            {
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            }

            if (clicked)
            {
                LoadDocument(root, result.RelativePath);
            }
        }

        /// <summary>Renders the document body with a back button and header.</summary>
        private static void RenderDocumentViewer(string root, float height)
        {
            if (DrawTextButton("##HelpDocumentationBack", "< " + Loc.T("Back"), 90f, 24f, true))
            {
                _viewingPath = string.Empty;
                _viewingLines = Array.Empty<string>();
                _viewingError = string.Empty;
                _focusSearch = true;
                _resultsDirty = true;
                return;
            }

            ImGui.SameLine(0f, 8f);
            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextPrimary);
            ImGui.TextUnformatted(EditorUi.Ellipsize(_viewingTitle, MathF.Max(120f, ImGui.GetContentRegionAvail().X - 10f)));
            ImGui.PopStyleColor();
            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextMuted);
            ImGui.TextUnformatted(_viewingPath);
            ImGui.PopStyleColor();
            ImGui.Dummy(new Vector2F(0f, 2f));
            float viewerHeight = MathF.Max(60f, height - 42f);
            ImGui.PushStyleColor(ImGuiCol.ChildBg, EditorTheme.Canvas);
            ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.Border);
            ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, 5f);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(12f, 8f));
            ImGui.BeginChild("##HelpDocumentationViewer", new Vector2F(0f, viewerHeight), true,
                ImGuiWindowFlags.HorizontalScrollbar);
            if (!string.IsNullOrEmpty(_viewingError))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.Error);
                ImGui.TextWrapped(_viewingError);
                ImGui.PopStyleColor();
            }
            else
            {
                for (int i = 0; i < _viewingLines.Length; i++)
                {
                    string line = _viewingLines[i];
                    if (line.Length == 0)
                    {
                        ImGui.Dummy(new Vector2F(0f, 6f));
                        continue;
                    }

                    string trimmed = line.TrimStart();
                    Vector4F color = EditorTheme.TextSecondary;
                    if (trimmed.StartsWith("#", StringComparison.Ordinal))
                    {
                        color = EditorTheme.AccentHover;
                    }
                    else if (trimmed.StartsWith("```", StringComparison.Ordinal) ||
                             trimmed.StartsWith("|", StringComparison.Ordinal))
                    {
                        color = EditorTheme.TextMuted;
                    }
                    else if (trimmed.StartsWith("- ", StringComparison.Ordinal) ||
                             trimmed.StartsWith("* ", StringComparison.Ordinal) ||
                             trimmed.StartsWith("1. ", StringComparison.Ordinal))
                    {
                        color = EditorTheme.TextPrimary;
                    }

                    ImGui.PushStyleColor(ImGuiCol.Text, color);
                    ImGui.TextUnformatted(line);
                    ImGui.PopStyleColor();
                }
            }

            ImGui.EndChild();
            ImGui.PopStyleVar(2);
            ImGui.PopStyleColor(2);
            _ = root;
        }

        /// <summary>Draws the bottom status and close button.</summary>
        private static void RenderFooter(string root)
        {
            ImGui.Dummy(new Vector2F(0f, 2f));
            float startX = ImGui.GetCursorPosX();
            float width = MathF.Max(160f, ImGui.GetContentRegionAvail().X);
            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextMuted);
            ImGui.AlignTextToFramePadding();
            ImGui.TextUnformatted(Loc.F("{0} documents indexed", _indexedCount));
            ImGui.PopStyleColor();
            float closeWidth = 72f;
            ImGui.SameLine();
            ImGui.SetCursorPosX(startX + MathF.Max(0f, width - closeWidth));
            if (DrawTextButton("##HelpDocumentationClose", Loc.T("Close"), closeWidth, 24f, true))
            {
                ImGui.CloseCurrentPopup();
            }

            _ = root;
        }

        /// <summary>Refreshes cached search results for the current root and query.</summary>
        private static void EnsureResults(string root)
        {
            if (!_resultsDirty && string.Equals(_resultsRoot, root, StringComparison.Ordinal) &&
                string.Equals(_resultsQuery, _query, StringComparison.Ordinal))
            {
                return;
            }

            _resultsRoot = root;
            _resultsQuery = _query;
            _resultsDirty = false;
            int limit = _query.Trim().Length == 0 ? 80 : 14;
            _results = DocumentationIndex.SearchInRoot(root, _query, limit);
        }

        /// <summary>Loads a document body into the viewer.</summary>
        private static void LoadDocument(string root, string relativePath)
        {
            _viewingPath = relativePath ?? string.Empty;
            _viewingTitle = DocumentationIndex.FindTitle(root, _viewingPath);
            _viewingError = string.Empty;
            _viewingLines = Array.Empty<string>();
            if (!DocumentationIndex.TryReadDocument(root, _viewingPath, out string content, out string error))
            {
                _viewingError = error;
                return;
            }

            _viewingLines = content.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        }

        /// <summary>Draws a compact flat text button used by the modal.</summary>
        private static bool DrawTextButton(string id, string label, float width, float height, bool enabled)
        {
            if (!enabled)
            {
                ImGui.BeginDisabled();
            }

            ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Surface);
            ImGui.PushStyleColor(ImGuiCol.ButtonHovered, EditorTheme.SurfaceHover);
            ImGui.PushStyleColor(ImGuiCol.ButtonActive, EditorTheme.SurfacePressed);
            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextPrimary);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 5f);
            bool clicked = ImGui.Button(label + id, new Vector2F(width, height));
            ImGui.PopStyleVar();
            ImGui.PopStyleColor(4);
            if (!enabled)
            {
                ImGui.EndDisabled();
            }

            return clicked && enabled;
        }
    }
}
