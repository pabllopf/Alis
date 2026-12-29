using System;
using System.Collections.Generic;
using System.IO;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Platforms;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

namespace Alis.App.Engine.Menus
{
    /// <summary>
    ///     Rider-style Search Everywhere popup for the 2D engine editor. Searches scene symbols,
    ///     C# classes, project files, editor menu actions and text content, with category tabs,
    ///     an optional non-project scope, live results and an inline preview pane.
    /// </summary>
    internal static class SearchEverywherePopup
    {
        private const string PopupTitle = "Search Everywhere";
        private const int MaxIndexedFiles = 1600;
        private const int MaxIndexedClasses = 2400;
        private const int MaxTextSearchFiles = 180;
        private const int MaxResults = 240;

        private enum SearchTab
        {
            All,
            Classes,
            Files,
            Symbols,
            Actions,
            Text
        }

        private enum SearchResultKind
        {
            SceneObject,
            SceneSymbol,
            Class,
            File,
            Action,
            Text
        }

        private sealed class SearchResult
        {
            public SearchResultKind Kind;
            public SearchTab Category;
            public string Title = string.Empty;
            public string Subtitle = string.Empty;
            public string FullPath = string.Empty;
            public string RelativePath = string.Empty;
            public string Description = string.Empty;
            public string ActionId = string.Empty;
            public int LineNumber;
            public SceneObject Object;
        }

        private sealed class IndexedFile
        {
            public string FullPath = string.Empty;
            public string RelativePath = string.Empty;
        }

        private sealed class ClassEntry
        {
            public string Name = string.Empty;
            public string FullPath = string.Empty;
            public string RelativePath = string.Empty;
            public string Declaration = string.Empty;
            public int LineNumber;
        }

        private static readonly SearchTab[] Tabs =
        {
            SearchTab.All, SearchTab.Classes, SearchTab.Files, SearchTab.Symbols, SearchTab.Actions, SearchTab.Text
        };

        private static readonly string[] TextExtensions =
        {
            ".cs", ".json", ".md", ".txt", ".xml", ".ini", ".cfg", ".config", ".yaml", ".yml",
            ".scene", ".alis", ".shader", ".glsl", ".hlsl", ".frag", ".vert", ".wgsl", ".csv",
            ".csproj", ".props", ".targets", ".log"
        };

        private static readonly string[] SkipDirectories =
        {
            "bin", "obj", ".git", ".vs", ".idea", "node_modules", "Builds", "Library", "Temp",
            "Logs", "dist", "artifacts"
        };

        private static bool _openRequested;
        private static bool _focusSearch;
        private static string _query = string.Empty;
        private static SearchTab _activeTab = SearchTab.All;
        private static bool _includeNonProjectItems;
        private static bool _showPreview = true;
        private static int _selectedIndex;

        private static bool _resultsDirty = true;
        private static List<SearchResult> _results = new List<SearchResult>();

        private static string _indexedProjectRoot = "\0";
        private static string _indexedRepoRoot = string.Empty;
        private static bool _indexedIncludeNonProject;
        private static int _indexVersion;
        private static readonly HashSet<string> IndexedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly List<IndexedFile> IndexedFiles = new List<IndexedFile>();
        private static readonly List<ClassEntry> IndexedClasses = new List<ClassEntry>();

        private static string _previewCachePath = string.Empty;
        private static string[] _previewCacheLines = Array.Empty<string>();

        /// <summary>Opens the search-everywhere modal on the next rendered frame.</summary>
        internal static void Open()
        {
            _openRequested = true;
            _focusSearch = true;
            _query = string.Empty;
            _activeTab = SearchTab.All;
            _selectedIndex = 0;
            _resultsDirty = true;
        }

        /// <summary>Gets the number of results built for the active query and tab.</summary>
        internal static int VisibleResultCount => _results.Count;

        /// <summary>Gets the title of the first visible search result.</summary>
        internal static string FirstResultTitle => _results.Count > 0 ? _results[0].Title : string.Empty;

        /// <summary>Sets the query and category for focused search tests.</summary>
        internal static void SetQueryForTests(string query, int tabIndex)
        {
            _query = query ?? string.Empty;
            _activeTab = (SearchTab) Math.Clamp(tabIndex, 0, (int) SearchTab.Text);
            _selectedIndex = 0;
            _resultsDirty = true;
        }

        /// <summary>Renders the search-everywhere modal when opened by the menu action.</summary>
        internal static void Render(SpaceWork spaceWork)
        {
            if (_openRequested)
            {
                _openRequested = false;
                ImGui.OpenPopup(PopupTitle);
            }

            float displayWidth = ImGui.GetIo().DisplaySize.X;
            float displayHeight = ImGui.GetIo().DisplaySize.Y;
            if (displayWidth < 320f || displayHeight < 240f)
            {
                displayWidth = 1280f;
                displayHeight = 720f;
            }

            float width = Math.Clamp(displayWidth - 140f, 640f, 1080f);
            float height = Math.Clamp(displayHeight - 130f, 480f, 760f);
            Vector2F position = new Vector2F(MathF.Max(20f, (displayWidth - width) * 0.5f),
                MathF.Max(36f, (displayHeight - height) * 0.5f));
            ImGui.SetNextWindowPos(position, ImGuiCond.Always);
            ImGui.SetNextWindowSize(new Vector2F(width, height), ImGuiCond.Always);
            ImGui.PushStyleColor(ImGuiCol.PopupBg, EditorTheme.Panel);
            ImGui.PushStyleColor(ImGuiCol.WindowBg, EditorTheme.Panel);
            ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.BorderStrong);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 8f);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(10f, 10f));

            bool open = ImGui.BeginPopupModal(PopupTitle);
            if (!open)
            {
                ImGui.PopStyleVar(2);
                ImGui.PopStyleColor(3);
                return;
            }

            RenderTabsRow();
            RenderSearchInput(spaceWork, out Vector2F searchMin, out Vector2F searchMax);
            EnsureIndex(spaceWork);
            EnsureResults(spaceWork);
            DrawSearchStatus(searchMin, searchMax, _results.Count);

            float footerHeight = 28f;
            float availableHeight = MathF.Max(120f, ImGui.GetContentRegionAvail().Y - footerHeight - 4f);
            float previewHeight = _showPreview ? MathF.Max(92f, availableHeight * 0.54f) : 0f;
            float resultsHeight = MathF.Max(54f, availableHeight - previewHeight - (_showPreview ? 6f : 0f));
            RenderResultsList(spaceWork, resultsHeight);
            if (_showPreview)
            {
                ImGui.Dummy(new Vector2F(0f, 6f));
                RenderPreview(previewHeight);
            }

            RenderFooter(spaceWork);
            HandleKeyboardNavigation(spaceWork);

            if (ImGui.IsKeyPressed(ImGuiKey.Escape))
            {
                ImGui.CloseCurrentPopup();
            }

            ImGui.EndPopup();
            ImGui.PopStyleVar(2);
            ImGui.PopStyleColor(3);
        }

        private static void RenderTabsRow()
        {
            float rowStartX = ImGui.GetCursorPosX();
            float rowWidth = MathF.Max(320f, ImGui.GetContentRegionAvail().X);
            for (int i = 0; i < Tabs.Length; i++)
            {
                if (i > 0)
                {
                    ImGui.SameLine(0f, 4f);
                }

                if (DrawTabButton(Tabs[i], Loc.T(TabLabel(Tabs[i]))))
                {
                    _activeTab = Tabs[i];
                    _selectedIndex = 0;
                    _resultsDirty = true;
                }
            }

            float checkWidth = ImGui.GetFrameHeight() + EditorUi.MeasureText(Loc.T("Include non-project items")).X + 8f;
            float rightWidth = checkWidth + 8f + 24f + 4f + 24f;
            float rightX = rowStartX + MathF.Max(0f, rowWidth - rightWidth);
            ImGui.SameLine(rightX);
            bool include = _includeNonProjectItems;
            if (ImGui.Checkbox(Loc.T("Include non-project items") + "##SearchIncludeNonProject", ref include))
            {
                _includeNonProjectItems = include;
                _indexedProjectRoot = "\0";
                _resultsDirty = true;
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip(Loc.T("Include engine repository files in addition to the active project."));
            }

            ImGui.SameLine(0f, 8f);
            if (DrawCompactIconButton("SearchRefreshIndex", FontAwesome5.Sync, _indexedIncludeNonProject))
            {
                _indexedProjectRoot = "\0";
                _resultsDirty = true;
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip(Loc.T("Refresh search index"));
            }

            ImGui.SameLine(0f, 4f);
            if (DrawCompactIconButton("SearchTogglePreview", FontAwesome5.Columns, _showPreview))
            {
                _showPreview = !_showPreview;
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip(Loc.T("Toggle preview pane"));
            }

            ImGui.Dummy(new Vector2F(0f, 2f));
        }

        private static void RenderSearchInput(SpaceWork spaceWork, out Vector2F min, out Vector2F max)
        {
            if (_focusSearch)
            {
                ImGui.SetKeyboardFocusHere();
                _focusSearch = false;
            }

            ImGui.PushStyleColor(ImGuiCol.FrameBg, EditorTheme.Background);
            ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, EditorTheme.Surface);
            ImGui.PushStyleColor(ImGuiCol.FrameBgActive, EditorTheme.Surface);
            ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.Accent);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 6f);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 1f);
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2F(10f, 7f));
            ImGui.SetNextItemWidth(-1f);
            string hint = FontAwesome5.Search + "  " + Loc.T("Search everywhere") + "...";
            if (ImGui.InputTextWithHint("##SearchEverywhereInput", hint, ref _query, 256))
            {
                _resultsDirty = true;
                _selectedIndex = 0;
            }

            min = ImGui.GetItemRectMin();
            max = ImGui.GetItemRectMax();
            ImGui.PopStyleVar(3);
            ImGui.PopStyleColor(4);
            ImGui.Dummy(new Vector2F(0f, 4f));
        }

        private static void DrawSearchStatus(Vector2F min, Vector2F max, int count)
        {
            string text = Loc.F("{0} results", count);
            float width = EditorUi.MeasureText(text).X;
            float x = max.X - width - 10f;
            if (x <= min.X + 120f)
            {
                return;
            }

            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            float y = min.Y + ((max.Y - min.Y - ImGui.GetFontSize()) * 0.5f);
            drawList.AddText(new Vector2F(x, y), ImGui.GetColorU32(EditorTheme.TextMuted),
                FontAwesome5.Spinner + "  " + text);
        }

        private static void RenderResultsList(SpaceWork spaceWork, float height)
        {
            ImGui.PushStyleColor(ImGuiCol.ChildBg, EditorTheme.Background);
            ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.Border);
            ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, 5f);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(3f, 3f));
            ImGui.BeginChild("##SearchEverywhereResults", new Vector2F(0f, height), true, ImGuiWindowFlags.None);
            if (_results.Count == 0)
            {
                ImGui.Dummy(new Vector2F(0f, 8f));
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextMuted);
                ImGui.TextUnformatted(_query.Trim().Length == 0
                    ? Loc.T("Start typing to search the project.")
                    : Loc.T("No results found."));
                ImGui.PopStyleColor();
            }
            else
            {
                float width = MathF.Max(120f, ImGui.GetContentRegionAvail().X);
                const float rowHeight = 28f;
                for (int i = 0; i < _results.Count; i++)
                {
                    SearchResult result = _results[i];
                    Vector2F rowStart = ImGui.GetCursorScreenPos();
                    bool clicked = ImGui.InvisibleButton("##SearchResult" + i, new Vector2F(width, rowHeight));
                    bool hovered = ImGui.IsItemHovered();
                    if (i == _selectedIndex)
                    {
                        ImGui.SetScrollHereY(0.45f);
                    }

                    Vector2F rowEnd = new Vector2F(rowStart.X + width, rowStart.Y + rowHeight);
                    ImDrawListPtr drawList = ImGui.GetWindowDrawList();
                    if (i == _selectedIndex)
                    {
                        drawList.AddRectFilled(rowStart, rowEnd, ImGui.GetColorU32(EditorTheme.Selection), 4f);
                        drawList.AddRect(rowStart, rowEnd,
                            ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.SelectionBorder, 0.65f)), 4f);
                    }
                    else if (hovered)
                    {
                        drawList.AddRectFilled(rowStart, rowEnd, ImGui.GetColorU32(EditorTheme.SurfaceHover), 4f);
                    }

                    Vector2F iconMin = new Vector2F(rowStart.X + 8f, rowStart.Y + 6f);
                    Vector2F iconMax = new Vector2F(iconMin.X + 16f, iconMin.Y + 16f);
                    DrawResultIcon(drawList, result, iconMin, iconMax);
                    float textY = rowStart.Y + ((rowHeight - ImGui.GetFontSize()) * 0.5f);
                    Vector4F titleColor = i == _selectedIndex ? EditorTheme.TextPrimary : EditorTheme.TextSecondary;
                    float titleMax = MathF.Min(280f, MathF.Max(80f, width * 0.36f));
                    float titleWidth = MathF.Min(titleMax, EditorUi.MeasureText(result.Title).X);
                    EditorUi.DrawTextEllipsized(drawList, result.Title, new Vector2F(rowStart.X + 32f, textY),
                        titleMax, ImGui.GetColorU32(titleColor));
                    float subtitleX = rowStart.X + 32f + titleWidth + 14f;
                    float subtitleWidth = MathF.Max(20f, rowEnd.X - subtitleX - 10f);
                    if (subtitleWidth > 20f && !string.IsNullOrEmpty(result.Subtitle))
                    {
                        EditorUi.DrawTextEllipsized(drawList, result.Subtitle, new Vector2F(subtitleX, textY),
                            subtitleWidth, ImGui.GetColorU32(i == _selectedIndex ? EditorTheme.TextSecondary : EditorTheme.TextMuted));
                    }

                    if (clicked)
                    {
                        if (_selectedIndex == i && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
                        {
                            ActivateResult(spaceWork, result);
                            break;
                        }

                        _selectedIndex = i;
                    }
                }
            }

            ImGui.EndChild();
            ImGui.PopStyleVar(2);
            ImGui.PopStyleColor(2);
        }

        private static void RenderPreview(float height)
        {
            ImGui.PushStyleColor(ImGuiCol.ChildBg, EditorTheme.Canvas);
            ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.Border);
            ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, 5f);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(10f, 7f));
            ImGui.BeginChild("##SearchEverywherePreview", new Vector2F(0f, height), true,
                ImGuiWindowFlags.HorizontalScrollbar);
            SearchResult result = SelectedResult();
            if (result == null)
            {
                DrawDynamicText(EditorTheme.TextDisabled, Loc.T("Select a result to preview."));
            }
            else if (result.Kind == SearchResultKind.SceneObject || result.Kind == SearchResultKind.SceneSymbol)
            {
                RenderSymbolPreview(result);
            }
            else if (result.Kind == SearchResultKind.Action)
            {
                RenderActionPreview(result);
            }
            else
            {
                RenderFilePreview(result);
            }

            ImGui.EndChild();
            ImGui.PopStyleVar(2);
            ImGui.PopStyleColor(2);
        }

        private static void RenderFilePreview(SearchResult result)
        {
            if (string.IsNullOrEmpty(result.FullPath) || !File.Exists(result.FullPath))
            {
                DrawDynamicText(EditorTheme.TextDisabled, Loc.T("Preview is not available for this item."));
                return;
            }

            if (!string.Equals(_previewCachePath, result.FullPath, StringComparison.Ordinal))
            {
                try
                {
                    _previewCacheLines = File.ReadAllLines(result.FullPath);
                }
                catch (Exception exception)
                {
                    _previewCacheLines = new[] {"Could not preview file: " + exception.Message};
                }

                _previewCachePath = result.FullPath;
            }

            string[] lines = _previewCacheLines;
            if (lines.Length == 0)
            {
                DrawDynamicText(EditorTheme.TextDisabled, Loc.T("File is empty."));
                return;
            }

            int focus = result.LineNumber > 0 ? result.LineNumber : 1;
            int start = result.LineNumber > 0 ? Math.Max(1, focus - 6) : 1;
            int end = result.LineNumber > 0
                ? Math.Min(lines.Length, focus + (result.Kind == SearchResultKind.Class ? 18 : 14))
                : Math.Min(lines.Length, 60);
            for (int lineNumber = start; lineNumber <= end; lineNumber++)
            {
                string text = lines[lineNumber - 1];
                if (text.Length > 220)
                {
                    text = text.Substring(0, 220) + "...";
                }

                string trimmed = text.TrimStart();
                bool comment = trimmed.StartsWith("//", StringComparison.Ordinal) ||
                               trimmed.StartsWith("/*", StringComparison.Ordinal) ||
                               trimmed.StartsWith("*", StringComparison.Ordinal);
                Vector4F color = comment
                    ? EditorTheme.SyntaxComment
                    : lineNumber == focus ? EditorTheme.TextPrimary : EditorTheme.TextSecondary;
                DrawDynamicText(EditorTheme.TextMuted, lineNumber.ToString().PadLeft(4));
                ImGui.SameLine(0f, 8f);
                DrawDynamicText(color, text.Length == 0 ? " " : text);
            }
        }

        private static void RenderSymbolPreview(SearchResult result)
        {
            if (result.Kind == SearchResultKind.SceneObject && result.Object != null)
            {
                SceneObject selected = result.Object;
                DrawDynamicText(EditorTheme.AccentHover, "GameObject: " + selected.Name);
                DrawDynamicText(EditorTheme.TextSecondary,
                    "Id: #" + selected.Id + "  ·  Shape: " + selected.Shape);
                DrawDynamicText(EditorTheme.TextSecondary,
                    "Tag: " + selected.Tag + "  ·  Layer: " + selected.Layer);
                DrawDynamicText(EditorTheme.TextSecondary,
                    "Position: " + selected.Position.X.ToString("0.##") + ", " + selected.Position.Y.ToString("0.##") +
                    "  ·  Scale: " + selected.Scale.X.ToString("0.##") + ", " + selected.Scale.Y.ToString("0.##"));
                string components = selected.Components != null && selected.Components.Count > 0
                    ? string.Join(", ", selected.Components)
                    : "None";
                DrawDynamicText(EditorTheme.TextSecondary, "Components: " + components);
                DrawDynamicText(EditorTheme.TextMuted,
                    "Visible: " + selected.Visible + "  ·  Active: " + selected.Active + "  ·  Locked: " + selected.Locked);
                return;
            }

            DrawDynamicText(EditorTheme.AccentHover, result.Title);
            DrawDynamicText(EditorTheme.TextSecondary, result.Subtitle);
            if (!string.IsNullOrEmpty(result.Description))
            {
                DrawDynamicText(EditorTheme.TextSecondary, result.Description);
            }
        }

        private static void RenderActionPreview(SearchResult result)
        {
            DrawDynamicText(EditorTheme.AccentHover, result.Title);
            DrawDynamicText(EditorTheme.TextSecondary, "Menu: " + result.Subtitle);
            DrawDynamicText(EditorTheme.TextMuted, "Action id: " + result.ActionId);
            if (!string.IsNullOrEmpty(result.Description))
            {
                DrawDynamicText(EditorTheme.TextSecondary, result.Description);
            }
        }

        private static void RenderFooter(SpaceWork spaceWork)
        {
            SearchResult result = SelectedResult();
            string path = result == null ? string.Empty : FooterPath(result);
            float rowStartX = ImGui.GetCursorPosX();
            float available = MathF.Max(120f, ImGui.GetContentRegionAvail().X);
            string buttonLabel = Loc.T("Open In Right Split");
            float buttonWidth = EditorUi.MeasureText(buttonLabel).X + 18f;
            ImGui.AlignTextToFramePadding();
            if (!string.IsNullOrEmpty(path))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.Info);
                ImGui.TextUnformatted(EditorUi.Ellipsize(path, MathF.Max(40f, available - buttonWidth - 20f)));
                ImGui.PopStyleColor();
                ImGui.SameLine(0f, 0f);
            }

            ImGui.SetCursorPosX(rowStartX + MathF.Max(0f, available - buttonWidth));
            bool clicked = DrawLinkButton(buttonLabel, "SearchOpenInRightSplit", buttonWidth, 24f);
            if (clicked && result != null)
            {
                ActivateResult(spaceWork, result);
            }
        }

        private static void HandleKeyboardNavigation(SpaceWork spaceWork)
        {
            if (_results.Count == 0)
            {
                return;
            }

            if (ImGui.IsKeyPressed(ImGuiKey.DownArrow))
            {
                _selectedIndex = Math.Min(_results.Count - 1, _selectedIndex + 1);
            }
            else if (ImGui.IsKeyPressed(ImGuiKey.UpArrow))
            {
                _selectedIndex = Math.Max(0, _selectedIndex - 1);
            }
            else if (ImGui.IsKeyPressed(ImGuiKey.Enter))
            {
                SearchResult result = SelectedResult();
                if (result != null)
                {
                    ActivateResult(spaceWork, result);
                }
            }
        }

        private static void ActivateResult(SpaceWork spaceWork, SearchResult result)
        {
            if (result == null)
            {
                return;
            }

            EditorState editor = spaceWork?.Editor;
            switch (result.Kind)
            {
                case SearchResultKind.SceneObject:
                    if (editor != null && result.Object != null)
                    {
                        editor.SelectObject(result.Object.Id);
                        editor.SetStatus(Loc.F("Selected {0}.", result.Object.Name));
                    }

                    spaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.Scene);
                    break;
                case SearchResultKind.Class:
                case SearchResultKind.File:
                case SearchResultKind.Text:
                    if (!string.IsNullOrEmpty(result.RelativePath) &&
                        result.RelativePath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) &&
                        spaceWork?.ScriptEditorWindow != null)
                    {
                        if (spaceWork.ScriptEditorWindow.OpenFromAssetPath(result.RelativePath))
                        {
                            spaceWork.ToolWindows?.ShowAndFocus(EditorToolWindowId.ScriptEditor);
                            editor?.SetStatus("Opened script: " + result.RelativePath);
                        }
                        else
                        {
                            spaceWork.ToolWindows?.ShowAndFocus(EditorToolWindowId.Assets);
                        }
                    }
                    else
                    {
                        spaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.Assets);
                        editor?.SetStatus(string.IsNullOrEmpty(result.RelativePath)
                            ? "Opened asset."
                            : "Located asset: " + result.RelativePath);
                    }

                    break;
                case SearchResultKind.Action:
                    TopMenuAction.ExecuteMenuAction(result.ActionId);
                    break;
                default:
                    spaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.Scene);
                    break;
            }

            ImGui.CloseCurrentPopup();
        }

        private static SearchResult SelectedResult()
        {
            if (_results.Count == 0)
            {
                return null;
            }

            _selectedIndex = Math.Clamp(_selectedIndex, 0, _results.Count - 1);
            return _results[_selectedIndex];
        }

        private static bool DrawTabButton(SearchTab tab, string label)
        {
            float width = MathF.Max(44f, EditorUi.MeasureText(label).X + 24f);
            Vector2F start = ImGui.GetCursorScreenPos();
            bool clicked = ImGui.InvisibleButton("##SearchTab_" + tab, new Vector2F(width, 28f));
            bool hovered = ImGui.IsItemHovered();
            bool selected = _activeTab == tab;
            Vector2F end = new Vector2F(start.X + width, start.Y + 28f);
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            if (selected)
            {
                drawList.AddRectFilled(start, end, ImGui.GetColorU32(EditorTheme.Selection), 5f);
            }
            else if (hovered)
            {
                drawList.AddRectFilled(start, end, ImGui.GetColorU32(EditorTheme.SurfaceHover), 5f);
            }

            EditorUi.DrawTextCentered(drawList, label, start, end,
                ImGui.GetColorU32(selected ? EditorTheme.TextPrimary : EditorTheme.TextSecondary));
            if (hovered)
            {
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            }

            return clicked;
        }

        private static bool DrawCompactIconButton(string id, string icon, bool active)
        {
            Vector2F start = ImGui.GetCursorScreenPos();
            bool clicked = ImGui.InvisibleButton("##" + id, new Vector2F(24f, 24f));
            bool hovered = ImGui.IsItemHovered();
            Vector2F end = new Vector2F(start.X + 24f, start.Y + 24f);
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            if (active)
            {
                drawList.AddRectFilled(start, end, ImGui.GetColorU32(EditorTheme.Selection), 4f);
            }
            else if (hovered)
            {
                drawList.AddRectFilled(start, end, ImGui.GetColorU32(EditorTheme.SurfaceHover), 4f);
            }

            EditorUi.DrawTextCentered(drawList, icon, start, end,
                ImGui.GetColorU32(active || hovered ? EditorTheme.TextPrimary : EditorTheme.TextSecondary));
            return clicked;
        }

        private static bool DrawLinkButton(string label, string id, float width, float height)
        {
            ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.WithAlpha(EditorTheme.Accent, 0f));
            ImGui.PushStyleColor(ImGuiCol.ButtonHovered, EditorTheme.SurfaceHover);
            ImGui.PushStyleColor(ImGuiCol.ButtonActive, EditorTheme.SurfacePressed);
            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.AccentHover);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 4f);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 0f);
            bool clicked = ImGui.Button(label + "##" + id, new Vector2F(width, height));
            ImGui.PopStyleVar(2);
            ImGui.PopStyleColor(4);
            return clicked;
        }

        private static void DrawDynamicText(Vector4F color, string text)
        {
            ImGui.PushStyleColor(ImGuiCol.Text, color);
            ImGui.TextUnformatted(text ?? string.Empty);
            ImGui.PopStyleColor();
        }

        private static void DrawResultIcon(ImDrawListPtr drawList, SearchResult result, Vector2F min, Vector2F max)
        {
            switch (result.Kind)
            {
                case SearchResultKind.Class:
                    EditorUi.DrawTextCentered(drawList, "C#", min, max, ImGui.GetColorU32(EditorTheme.Success));
                    break;
                case SearchResultKind.File:
                    EditorIconKind icon = EditorIcons.ForPath(result.FullPath);
                    EditorIcons.Draw(drawList, icon, min, max, ImGui.GetColorU32(EditorIcons.ColorFor(icon)));
                    break;
                case SearchResultKind.Action:
                    EditorUi.DrawTextCentered(drawList, FontAwesome5.Bolt, min, max, ImGui.GetColorU32(EditorTheme.Warning));
                    break;
                case SearchResultKind.Text:
                    EditorUi.DrawTextCentered(drawList, FontAwesome5.Font, min, max, ImGui.GetColorU32(EditorTheme.Purple));
                    break;
                case SearchResultKind.SceneSymbol:
                    EditorUi.DrawTextCentered(drawList, FontAwesome5.Cube, min, max, ImGui.GetColorU32(EditorTheme.Info));
                    break;
                default:
                    EditorUi.DrawTextCentered(drawList, FontAwesome5.Cube, min, max, ImGui.GetColorU32(EditorTheme.AccentHover));
                    break;
            }
        }

        private static string TabLabel(SearchTab tab)
        {
            switch (tab)
            {
                case SearchTab.Classes:
                    return "Classes";
                case SearchTab.Files:
                    return "Files";
                case SearchTab.Symbols:
                    return "Symbols";
                case SearchTab.Actions:
                    return "Actions";
                case SearchTab.Text:
                    return "Text";
                default:
                    return "All";
            }
        }

        private static string FooterPath(SearchResult result)
        {
            switch (result.Kind)
            {
                case SearchResultKind.SceneObject:
                    return "Scene / " + (result.Object != null ? result.Object.Name : result.Title);
                case SearchResultKind.SceneSymbol:
                    return "Scene / " + result.Subtitle;
                case SearchResultKind.Action:
                    return "Menus / " + result.Subtitle;
                default:
                    return result.RelativePath;
            }
        }

        private static void EnsureIndex(SpaceWork spaceWork)
        {
            string projectRoot = NormalizeRoot(spaceWork?.Project.Path);
            if (string.Equals(_indexedProjectRoot, projectRoot, StringComparison.OrdinalIgnoreCase) &&
                _indexedIncludeNonProject == _includeNonProjectItems && _indexVersion > 0)
            {
                return;
            }

            _indexedProjectRoot = projectRoot;
            _indexedIncludeNonProject = _includeNonProjectItems;
            _indexedRepoRoot = FindRepositoryRoot(projectRoot);
            IndexedPaths.Clear();
            IndexedFiles.Clear();
            IndexedClasses.Clear();
            if (projectRoot.Length > 0 && Directory.Exists(projectRoot))
            {
                ScanDirectory(projectRoot, projectRoot, MaxIndexedFiles);
            }

            if (_includeNonProjectItems && _indexedRepoRoot.Length > 0 &&
                !string.Equals(_indexedRepoRoot, projectRoot, StringComparison.OrdinalIgnoreCase) &&
                Directory.Exists(_indexedRepoRoot))
            {
                ScanDirectory(_indexedRepoRoot, _indexedRepoRoot, MaxIndexedFiles);
            }

            IndexedFiles.Sort((left, right) =>
                string.Compare(left.RelativePath, right.RelativePath, StringComparison.OrdinalIgnoreCase));
            IndexedClasses.Sort((left, right) =>
            {
                int name = string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase);
                return name != 0 ? name : string.Compare(left.RelativePath, right.RelativePath, StringComparison.OrdinalIgnoreCase);
            });
            _indexVersion++;
            _resultsDirty = true;
        }

        private static void ScanDirectory(string root, string displayRoot, int maxFiles)
        {
            Stack<string> pending = new Stack<string>();
            pending.Push(root);
            while (pending.Count > 0 && IndexedFiles.Count < maxFiles)
            {
                string directory = pending.Pop();
                string[] files;
                try
                {
                    files = Directory.GetFiles(directory);
                }
                catch
                {
                    continue;
                }

                for (int i = 0; i < files.Length && IndexedFiles.Count < maxFiles; i++)
                {
                    string file = files[i];
                    if (string.Equals(Path.GetFileName(file), ".DS_Store", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string full = NormalizeRoot(file);
                    if (!IndexedPaths.Add(full))
                    {
                        continue;
                    }

                    string relative = MakeRelativePath(displayRoot, full);
                    IndexedFiles.Add(new IndexedFile { FullPath = full, RelativePath = relative });
                    if (full.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
                    {
                        ScanClasses(full, relative);
                    }
                }

                string[] directories;
                try
                {
                    directories = Directory.GetDirectories(directory);
                }
                catch
                {
                    continue;
                }

                for (int i = 0; i < directories.Length; i++)
                {
                    if (!ShouldSkipDirectory(Path.GetFileName(directories[i])))
                    {
                        pending.Push(directories[i]);
                    }
                }
            }
        }

        private static void ScanClasses(string fullPath, string relativePath)
        {
            if (IndexedClasses.Count >= MaxIndexedClasses)
            {
                return;
            }

            try
            {
                FileInfo info = new FileInfo(fullPath);
                if (!info.Exists || info.Length > 512 * 1024)
                {
                    return;
                }

                string[] keywords = {"class ", "struct ", "interface ", "enum ", "record "};
                using StreamReader reader = new StreamReader(fullPath);
                string line;
                int lineNumber = 0;
                while (IndexedClasses.Count < MaxIndexedClasses && lineNumber < 5000 &&
                       (line = reader.ReadLine()) != null)
                {
                    lineNumber++;
                    string trimmed = line.TrimStart();
                    if (trimmed.Length == 0 || trimmed.StartsWith("//", StringComparison.Ordinal) ||
                        trimmed.StartsWith("*", StringComparison.Ordinal) ||
                        trimmed.StartsWith("/*", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    for (int k = 0; k < keywords.Length; k++)
                    {
                        int index = trimmed.IndexOf(keywords[k], StringComparison.Ordinal);
                        if (index < 0 || (index > 0 && IsIdentifierChar(trimmed[index - 1])))
                        {
                            continue;
                        }

                        int nameStart = index + keywords[k].Length;
                        while (nameStart < trimmed.Length && char.IsWhiteSpace(trimmed[nameStart]))
                        {
                            nameStart++;
                        }

                        int nameEnd = nameStart;
                        while (nameEnd < trimmed.Length && IsIdentifierChar(trimmed[nameEnd]))
                        {
                            nameEnd++;
                        }

                        if (nameEnd > nameStart)
                        {
                            string name = trimmed.Substring(nameStart, nameEnd - nameStart);
                            IndexedClasses.Add(new ClassEntry
                            {
                                Name = name,
                                FullPath = fullPath,
                                RelativePath = relativePath,
                                Declaration = trimmed.Length > 160 ? trimmed.Substring(0, 160) : trimmed,
                                LineNumber = lineNumber
                            });
                            break;
                        }
                    }
                }
            }
            catch
            {
                // Ignore unreadable source files in the search index.
            }
        }

        private static void EnsureResults(SpaceWork spaceWork)
        {
            if (!_resultsDirty)
            {
                return;
            }

            _resultsDirty = false;
            string query = (_query ?? string.Empty).Trim();
            List<SearchResult> results = new List<SearchResult>();
            if (_activeTab == SearchTab.All || _activeTab == SearchTab.Classes)
            {
                AddClassResults(query, results);
            }

            if (_activeTab == SearchTab.All || _activeTab == SearchTab.Files)
            {
                AddFileResults(query, results);
            }

            if (_activeTab == SearchTab.All || _activeTab == SearchTab.Symbols)
            {
                AddSymbolResults(spaceWork, query, results);
            }

            if (_activeTab == SearchTab.All || _activeTab == SearchTab.Actions)
            {
                AddActionResults(query, results);
            }

            if ((_activeTab == SearchTab.All || _activeTab == SearchTab.Text) && query.Length > 0)
            {
                AddTextResults(query, results);
            }

            results.Sort((left, right) => CompareResults(left, right, query));
            if (results.Count > MaxResults)
            {
                results.RemoveRange(MaxResults, results.Count - MaxResults);
            }

            _results = results;
            _selectedIndex = _results.Count == 0 ? 0 : Math.Clamp(_selectedIndex, 0, _results.Count - 1);
        }

        private static void AddClassResults(string query, List<SearchResult> results)
        {
            for (int i = 0; i < IndexedClasses.Count; i++)
            {
                ClassEntry entry = IndexedClasses[i];
                if (!MatchesQuery(query, entry.Name, entry.RelativePath))
                {
                    continue;
                }

                results.Add(new SearchResult
                {
                    Kind = SearchResultKind.Class,
                    Category = SearchTab.Classes,
                    Title = entry.Name,
                    Subtitle = entry.RelativePath,
                    FullPath = entry.FullPath,
                    RelativePath = entry.RelativePath,
                    Description = entry.Declaration,
                    LineNumber = entry.LineNumber
                });
                if (query.Length == 0 && results.Count >= 80)
                {
                    return;
                }
            }
        }

        private static void AddFileResults(string query, List<SearchResult> results)
        {
            for (int i = 0; i < IndexedFiles.Count; i++)
            {
                IndexedFile entry = IndexedFiles[i];
                string fileName = Path.GetFileName(entry.FullPath);
                if (!MatchesQuery(query, fileName, entry.RelativePath))
                {
                    continue;
                }

                string directory = Path.GetDirectoryName(entry.RelativePath) ?? string.Empty;
                if (directory.Length == 0)
                {
                    directory = ".";
                }

                results.Add(new SearchResult
                {
                    Kind = SearchResultKind.File,
                    Category = SearchTab.Files,
                    Title = fileName,
                    Subtitle = directory.Replace('\\', '/'),
                    FullPath = entry.FullPath,
                    RelativePath = entry.RelativePath
                });
                if (query.Length == 0 && results.Count >= 100)
                {
                    return;
                }
            }
        }

        private static void AddSymbolResults(SpaceWork spaceWork, string query, List<SearchResult> results)
        {
            EditorState editor = spaceWork?.Editor;
            if (editor?.Scene == null)
            {
                return;
            }

            string sceneName = editor.Scene.Name ?? string.Empty;
            for (int i = 0; i < editor.Scene.Objects.Count; i++)
            {
                SceneObject candidate = editor.Scene.Objects[i];
                if (candidate == null ||
                    !MatchesQuery(query, candidate.Name, sceneName + " " + candidate.Tag + " " + candidate.Shape) &&
                    query.Length > 0 && !MatchesQuery(query, candidate.Tag, candidate.Shape.ToString()))
                {
                    continue;
                }

                results.Add(new SearchResult
                {
                    Kind = SearchResultKind.SceneObject,
                    Category = SearchTab.Symbols,
                    Title = candidate.Name,
                    Subtitle = "Scene / " + sceneName + "  ·  #" + candidate.Id,
                    Description = candidate.Tag + " · " + candidate.Shape,
                    Object = candidate
                });
            }

            if (editor.Scene.MaterialLibrary != null)
            {
                for (int i = 0; i < editor.Scene.MaterialLibrary.Materials.Count; i++)
                {
                    SceneMaterial2D material = editor.Scene.MaterialLibrary.Materials[i];
                    if (material != null && MatchesQuery(query, material.Name, sceneName + " material"))
                    {
                        results.Add(new SearchResult
                        {
                            Kind = SearchResultKind.SceneSymbol,
                            Category = SearchTab.Symbols,
                            Title = material.Name,
                            Subtitle = "Scene material / " + sceneName,
                            Description = "Scene material definition."
                        });
                    }
                }
            }

            if (editor.Scene.SortingLayers != null)
            {
                for (int i = 0; i < editor.Scene.SortingLayers.Count; i++)
                {
                    SceneSortingLayer layer = editor.Scene.SortingLayers[i];
                    if (layer != null && MatchesQuery(query, layer.Name, sceneName + " sorting layer"))
                    {
                        results.Add(new SearchResult
                        {
                            Kind = SearchResultKind.SceneSymbol,
                            Category = SearchTab.Symbols,
                            Title = layer.Name,
                            Subtitle = "Sorting layer / " + sceneName,
                            Description = "Order id: " + layer.Order + "."
                        });
                    }
                }
            }

            for (int i = 0; i < editor.Scene.AnimationClips.Count; i++)
            {
                SceneAnimationClip clip = editor.Scene.AnimationClips[i];
                if (clip != null && MatchesQuery(query, clip.Name, sceneName + " animation clip"))
                {
                    results.Add(new SearchResult
                    {
                        Kind = SearchResultKind.SceneSymbol,
                        Category = SearchTab.Symbols,
                        Title = clip.Name,
                        Subtitle = "Animation clip / " + sceneName,
                        Description = "Frames: " + clip.Frames.Count + " · " + clip.FramesPerSecond.ToString("0.##") + " FPS."
                    });
                }
            }

            for (int i = 0; i < editor.Scene.AudioClips.Count; i++)
            {
                SceneAudioClip clip = editor.Scene.AudioClips[i];
                if (clip != null && MatchesQuery(query, clip.Name, sceneName + " audio clip"))
                {
                    results.Add(new SearchResult
                    {
                        Kind = SearchResultKind.SceneSymbol,
                        Category = SearchTab.Symbols,
                        Title = clip.Name,
                        Subtitle = "Audio clip / " + sceneName,
                        Description = string.IsNullOrEmpty(clip.Resource) ? "Audio clip." : "Resource: " + clip.Resource
                    });
                }
            }
        }

        private static void AddActionResults(string query, List<SearchResult> results)
        {
            List<AppMenuGroup> groups = EditorMenuCatalog.BuildGroups(true);
            for (int g = 0; g < groups.Count; g++)
            {
                AppMenuGroup group = groups[g];
                AddActionItems(group.Items, group.Title, query, results);
            }
        }

        /// <summary>Adds flattened menu actions including nested submenu entries.</summary>
        private static void AddActionItems(List<AppMenuItem> items, string groupTitle, string query,
            List<SearchResult> results)
        {
            for (int i = 0; i < items.Count; i++)
            {
                AppMenuItem item = items[i];
                if (item == null || item.Separator)
                {
                    continue;
                }

                if (item.HasChildren)
                {
                    AddActionItems(item.Children, groupTitle + " / " + item.Label, query, results);
                    continue;
                }

                if (string.IsNullOrEmpty(item.ActionId))
                {
                    continue;
                }

                if (!MatchesQuery(query, item.Label, groupTitle + " " + item.ActionId + " " + item.Shortcut))
                {
                    continue;
                }

                string subtitle = groupTitle + (string.IsNullOrEmpty(item.Shortcut) ? string.Empty : " · " + item.Shortcut);
                results.Add(new SearchResult
                {
                    Kind = SearchResultKind.Action,
                    Category = SearchTab.Actions,
                    Title = item.Label,
                    Subtitle = subtitle,
                    ActionId = item.ActionId,
                    Description = "Editor menu action."
                });
            }
        }

        private static void AddTextResults(string query, List<SearchResult> results)
        {
            int filesScanned = 0;
            int matches = 0;
            for (int i = 0; i < IndexedFiles.Count && filesScanned < MaxTextSearchFiles && matches < 80; i++)
            {
                IndexedFile file = IndexedFiles[i];
                if (!IsTextFile(file.FullPath))
                {
                    continue;
                }

                filesScanned++;
                try
                {
                    FileInfo info = new FileInfo(file.FullPath);
                    if (!info.Exists || info.Length > 512 * 1024)
                    {
                        continue;
                    }

                    string[] lines = File.ReadAllLines(file.FullPath);
                    for (int lineIndex = 0; lineIndex < lines.Length && matches < 80; lineIndex++)
                    {
                        string line = lines[lineIndex];
                        int matchIndex = line.IndexOf(query, StringComparison.OrdinalIgnoreCase);
                        if (matchIndex < 0)
                        {
                            continue;
                        }

                        string trimmed = line.Trim();
                        if (trimmed.Length > 120)
                        {
                            trimmed = trimmed.Substring(0, 120) + "...";
                        }

                        results.Add(new SearchResult
                        {
                            Kind = SearchResultKind.Text,
                            Category = SearchTab.Text,
                            Title = trimmed,
                            Subtitle = file.RelativePath + ":" + (lineIndex + 1),
                            FullPath = file.FullPath,
                            RelativePath = file.RelativePath,
                            LineNumber = lineIndex + 1
                        });
                        matches++;
                    }
                }
                catch
                {
                    // Ignore unreadable files.
                }
            }
        }

        private static bool MatchesQuery(string query, string title, string context)
        {
            if (string.IsNullOrEmpty(query))
            {
                return true;
            }

            return (!string.IsNullOrEmpty(title) && title.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) ||
                   (!string.IsNullOrEmpty(context) && context.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static int CompareResults(SearchResult left, SearchResult right, string query)
        {
            int leftScore = query.Length == 0 ? 0 : ScoreResult(left, query);
            int rightScore = query.Length == 0 ? 0 : ScoreResult(right, query);
            if (leftScore != rightScore)
            {
                return leftScore.CompareTo(rightScore);
            }

            int leftOrder = KindOrder(left.Kind);
            int rightOrder = KindOrder(right.Kind);
            if (leftOrder != rightOrder)
            {
                return leftOrder.CompareTo(rightOrder);
            }

            int title = string.Compare(left.Title, right.Title, StringComparison.OrdinalIgnoreCase);
            return title != 0 ? title : string.Compare(left.Subtitle, right.Subtitle, StringComparison.OrdinalIgnoreCase);
        }

        private static int ScoreResult(SearchResult result, string query)
        {
            int title = ScoreText(result.Title, query);
            int subtitle = ScoreText(result.Subtitle, query);
            return Math.Min(title, subtitle + 1);
        }

        private static int ScoreText(string text, string query)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 9;
            }

            if (string.Equals(text, query, StringComparison.OrdinalIgnoreCase))
            {
                return 0;
            }

            if (text.StartsWith(query, StringComparison.OrdinalIgnoreCase))
            {
                return 1;
            }

            int index = text.IndexOf(query, StringComparison.OrdinalIgnoreCase);
            return index < 0 ? 9 : index == 0 || !char.IsLetterOrDigit(text[index - 1]) ? 2 : 3;
        }

        private static int KindOrder(SearchResultKind kind)
        {
            switch (kind)
            {
                case SearchResultKind.File:
                    return 0;
                case SearchResultKind.Class:
                    return 1;
                case SearchResultKind.SceneObject:
                case SearchResultKind.SceneSymbol:
                    return 2;
                case SearchResultKind.Action:
                    return 3;
                default:
                    return 4;
            }
        }

        private static bool IsTextFile(string path)
        {
            string extension = Path.GetExtension(path ?? string.Empty).ToLowerInvariant();
            for (int i = 0; i < TextExtensions.Length; i++)
            {
                if (string.Equals(extension, TextExtensions[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool ShouldSkipDirectory(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return true;
            }

            for (int i = 0; i < SkipDirectories.Length; i++)
            {
                if (string.Equals(name, SkipDirectories[i], StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsIdentifierChar(char value)
        {
            return char.IsLetterOrDigit(value) || value == '_';
        }

        private static string NormalizeRoot(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return string.Empty;
            }

            try
            {
                return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }
            catch
            {
                return path.Trim().TrimEnd('/', '\\');
            }
        }

        private static string MakeRelativePath(string root, string fullPath)
        {
            if (string.IsNullOrEmpty(root))
            {
                return fullPath.Replace('\\', '/');
            }

            try
            {
                string relative = Path.GetRelativePath(root, fullPath);
                return relative.Replace('\\', '/');
            }
            catch
            {
                return fullPath.Replace('\\', '/');
            }
        }

        private static string FindRepositoryRoot(string startPath)
        {
            string start = startPath;
            if (string.IsNullOrEmpty(start))
            {
                try
                {
                    start = Path.GetFullPath(AppContext.BaseDirectory);
                }
                catch
                {
                    start = string.Empty;
                }
            }

            if (string.IsNullOrEmpty(start))
            {
                return string.Empty;
            }

            try
            {
                DirectoryInfo directory = new DirectoryInfo(start);
                if (File.Exists(start))
                {
                    directory = directory.Parent;
                }

                while (directory != null)
                {
                    if (File.Exists(Path.Combine(directory.FullName, "alis.slnx")))
                    {
                        return NormalizeRoot(directory.FullName);
                    }

                    directory = directory.Parent;
                }
            }
            catch
            {
                // Ignore invalid paths.
            }

            return string.Empty;
        }
    }
}
