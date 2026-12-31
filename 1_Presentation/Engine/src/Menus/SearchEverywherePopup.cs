using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Windows;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic;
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
        /// <summary>
        /// The popup title
        /// </summary>
        private const string PopupTitle = "Search Everywhere";
        /// <summary>
        /// The max indexed files
        /// </summary>
        private const int MaxIndexedFiles = 1600;
        /// <summary>
        /// The max indexed classes
        /// </summary>
        private const int MaxIndexedClasses = 2400;
        /// <summary>
        /// The max text search files
        /// </summary>
        private const int MaxTextSearchFiles = 180;
        /// <summary>
        /// The max results
        /// </summary>
        private const int MaxResults = 240;

        /// <summary>
        /// The search tab enum
        /// </summary>
        private enum SearchTab
        {
            /// <summary>
            /// The all search tab
            /// </summary>
            All,
            /// <summary>
            /// The classes search tab
            /// </summary>
            Classes,
            /// <summary>
            /// The files search tab
            /// </summary>
            Files,
            /// <summary>
            /// The symbols search tab
            /// </summary>
            Symbols,
            /// <summary>
            /// The actions search tab
            /// </summary>
            Actions,
            /// <summary>
            /// The text search tab
            /// </summary>
            Text,
            /// <summary>
            /// The assets search tab
            /// </summary>
            Assets,
            /// <summary>
            /// The scene search tab
            /// </summary>
            Scene
        }

        /// <summary>
        /// The search result kind enum
        /// </summary>
        private enum SearchResultKind
        {
            /// <summary>
            /// The scene object search result kind
            /// </summary>
            SceneObject,
            /// <summary>
            /// The scene symbol search result kind
            /// </summary>
            SceneSymbol,
            /// <summary>
            /// The  search result kind
            /// </summary>
            Class,
            /// <summary>
            /// The file search result kind
            /// </summary>
            File,
            /// <summary>
            /// The action search result kind
            /// </summary>
            Action,
            /// <summary>
            /// The text search result kind
            /// </summary>
            Text
        }

        /// <summary>
        /// The search result class
        /// </summary>
        private sealed class SearchResult
        {
            /// <summary>
            /// The kind
            /// </summary>
            public SearchResultKind Kind;
            /// <summary>
            /// The category
            /// </summary>
            public SearchTab Category;
            /// <summary>
            /// The empty
            /// </summary>
            public string Title = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string Subtitle = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string FullPath = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string RelativePath = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string Description = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string ActionId = string.Empty;
            /// <summary>
            /// The line number
            /// </summary>
            public int LineNumber;
            /// <summary>
            /// The object
            /// </summary>
            public SceneObject Object;
            /// <summary>
            /// The empty
            /// </summary>
            public string Badge = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string AssetPath = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string ActivationHint = string.Empty;
            /// <summary>
            /// The size
            /// </summary>
            public long Size;
            /// <summary>
            /// The is project asset
            /// </summary>
            public bool IsProjectAsset;
            /// <summary>
            /// The is script
            /// </summary>
            public bool IsScript;
            /// <summary>
            /// The is audio
            /// </summary>
            public bool IsAudio;
            /// <summary>
            /// The is video
            /// </summary>
            public bool IsVideo;
            /// <summary>
            /// The is image
            /// </summary>
            public bool IsImage;
        }

        /// <summary>
        /// The indexed file class
        /// </summary>
        private sealed class IndexedFile
        {
            /// <summary>
            /// The empty
            /// </summary>
            public string FullPath = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string RelativePath = string.Empty;
            /// <summary>
            /// The size
            /// </summary>
            public long Size;
        }

        /// <summary>
        /// The class entry class
        /// </summary>
        private sealed class ClassEntry
        {
            /// <summary>
            /// The empty
            /// </summary>
            public string Name = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string FullPath = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string RelativePath = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string Declaration = string.Empty;
            /// <summary>
            /// The kind
            /// </summary>
            public string Kind = "class";
            /// <summary>
            /// The line number
            /// </summary>
            public int LineNumber;
        }

        /// <summary>
        /// The scene
        /// </summary>
        private static readonly SearchTab[] Tabs =
        {
            SearchTab.All, SearchTab.Classes, SearchTab.Files, SearchTab.Symbols, SearchTab.Actions, SearchTab.Text,
            SearchTab.Assets, SearchTab.Scene
        };

        /// <summary>
        /// The text extensions
        /// </summary>
        private static readonly string[] TextExtensions =
        {
            ".cs", ".json", ".md", ".txt", ".xml", ".ini", ".cfg", ".config", ".yaml", ".yml",
            ".scene", ".alis", ".shader", ".glsl", ".hlsl", ".frag", ".vert", ".wgsl", ".csv",
            ".csproj", ".props", ".targets", ".log"
        };

        /// <summary>
        /// The skip directories
        /// </summary>
        private static readonly string[] SkipDirectories =
        {
            "bin", "obj", ".git", ".vs", ".idea", "node_modules", "Builds", "Library", "Temp",
            "Logs", "dist", "artifacts"
        };

        /// <summary>
        /// The open requested
        /// </summary>
        private static bool _openRequested;
        /// <summary>
        /// The focus search
        /// </summary>
        private static bool _focusSearch;
        /// <summary>
        /// The empty
        /// </summary>
        private static string _query = string.Empty;
        /// <summary>
        /// The all
        /// </summary>
        private static SearchTab _activeTab = SearchTab.All;
        /// <summary>
        /// The include non project items
        /// </summary>
        private static bool _includeNonProjectItems;
        /// <summary>
        /// The show preview
        /// </summary>
        private static bool _showPreview = true;
        /// <summary>
        /// The selected index
        /// </summary>
        private static int _selectedIndex;

        /// <summary>
        /// The results dirty
        /// </summary>
        private static bool _resultsDirty = true;
        /// <summary>
        /// The search result
        /// </summary>
        private static List<SearchResult> _results = new List<SearchResult>();

        /// <summary>
        /// The indexed project root
        /// </summary>
        private static string _indexedProjectRoot = "\0";
        /// <summary>
        /// The empty
        /// </summary>
        private static string _indexedRepoRoot = string.Empty;
        /// <summary>
        /// The indexed include non project
        /// </summary>
        private static bool _indexedIncludeNonProject;
        /// <summary>
        /// The index version
        /// </summary>
        private static int _indexVersion;
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private static readonly HashSet<string> IndexedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The indexed file
        /// </summary>
        private static readonly List<IndexedFile> IndexedFiles = new List<IndexedFile>();
        /// <summary>
        /// The class entry
        /// </summary>
        private static readonly List<ClassEntry> IndexedClasses = new List<ClassEntry>();

        /// <summary>
        /// The empty
        /// </summary>
        private static string _previewCachePath = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private static string[] _previewCacheLines = Array.Empty<string>();

        /// <summary>Resets transient popup state between independent UI sessions.</summary>
        internal static void ResetForTests()
        {
            _openRequested = false;
            _focusSearch = false;
            _query = string.Empty;
            _activeTab = SearchTab.All;
            _includeNonProjectItems = false;
            _showPreview = true;
            _selectedIndex = 0;
            _resultsDirty = true;
            _results.Clear();
            _indexedProjectRoot = "\0";
            _indexedRepoRoot = string.Empty;
            _indexedIncludeNonProject = false;
            _indexVersion = 0;
            IndexedPaths.Clear();
            IndexedFiles.Clear();
            IndexedClasses.Clear();
            _previewCachePath = string.Empty;
            _previewCacheLines = Array.Empty<string>();
        }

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
            _activeTab = (SearchTab) Math.Clamp(tabIndex, 0, (int) SearchTab.Scene);
            _selectedIndex = 0;
            _resultsDirty = true;
        }

        /// <summary>Gets result titles visible for the current query and tab (test helper).</summary>
        internal static IReadOnlyList<string> ResultTitlesForTests()
        {
            List<string> titles = new List<string>();
            for (int i = 0; i < _results.Count; i++)
            {
                titles.Add(_results[i].Title);
            }

            return titles;
        }

        /// <summary>Gets result badges visible for the current query and tab (test helper).</summary>
        internal static IReadOnlyList<string> ResultBadgesForTests()
        {
            List<string> badges = new List<string>();
            for (int i = 0; i < _results.Count; i++)
            {
                badges.Add(_results[i].Badge);
            }

            return badges;
        }

        /// <summary>Gets whether the active result at an index points to a project asset (test helper).</summary>
        internal static bool ResultIsProjectAssetForTests(int index)
        {
            return index >= 0 && index < _results.Count && _results[index].IsProjectAsset;
        }

        /// <summary>Builds the current query results without an ImGui frame (test helper).</summary>
        internal static void PrepareForTests(SpaceWork spaceWork)
        {
            EnsureIndex(spaceWork);
            EnsureResults(spaceWork);
        }

        /// <summary>
        ///     Builds results for the current query and activates one result by index without
        ///     requiring an ImGui mouse interaction. Returns false when no result exists.
        /// </summary>
        internal static bool ActivateResultAtForTests(SpaceWork spaceWork, int index)
        {
            PrepareForTests(spaceWork);
            if (index < 0 || index >= _results.Count)
            {
                return false;
            }

            _selectedIndex = index;
            ActivateResult(spaceWork, _results[index]);
            return true;
        }

        /// <summary>Builds results and activates the first exact title match (test helper).</summary>
        internal static bool ActivateResultForTests(SpaceWork spaceWork, string query, int tabIndex, string title)
        {
            SetQueryForTests(query, tabIndex);
            PrepareForTests(spaceWork);
            for (int i = 0; i < _results.Count; i++)
            {
                if (string.Equals(_results[i].Title, title, StringComparison.OrdinalIgnoreCase))
                {
                    _selectedIndex = i;
                    ActivateResult(spaceWork, _results[i]);
                    return true;
                }
            }

            return false;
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
                RenderPreview(spaceWork, previewHeight);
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

        /// <summary>
        /// Renders the tabs row
        /// </summary>
        private static void RenderTabsRow()
        {
            float rowStartX = ImGui.GetCursorPosX();
            float rowWidth = MathF.Max(320f, ImGui.GetContentRegionAvail().X);
            float tabsWidth = 0f;
            for (int i = 0; i < Tabs.Length; i++)
            {
                string label = Loc.T(TabLabel(Tabs[i]));
                tabsWidth += (i > 0 ? 4f : 0f) + TabButtonWidth(label);
                if (i > 0)
                {
                    ImGui.SameLine(0f, 4f);
                }

                if (DrawTabButton(Tabs[i], label))
                {
                    _activeTab = Tabs[i];
                    _selectedIndex = 0;
                    _resultsDirty = true;
                }
            }

            float checkWidth = ImGui.GetFrameHeight() + EditorUi.MeasureText(Loc.T("Include non-project items")).X + 8f;
            float rightWidth = checkWidth + 8f + 24f + 4f + 24f;
            float rightX = rowStartX + MathF.Max(0f, rowWidth - rightWidth);
            if (tabsWidth + rightWidth + 16f <= rowWidth)
            {
                ImGui.SameLine(rightX);
            }
            else
            {
                ImGui.Dummy(new Vector2F(0f, 2f));
            }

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

        /// <summary>
        /// Renders the search input using the specified space work
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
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

        /// <summary>
        /// Draws the search status using the specified min
        /// </summary>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <param name="count">The count</param>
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

        /// <summary>
        /// Renders the results list using the specified space work
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        /// <param name="height">The height</param>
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
                if (_query.Trim().Length == 0)
                {
                    ImGui.Dummy(new Vector2F(0f, 2f));
                    ImGui.TextDisabled(Loc.T("Search assets, scripts, scene objects, actions, classes and text."));
                    ImGui.TextDisabled(Loc.T("Double-click a result to reveal, open, select or play it."));
                }
            }
            else
            {
                float width = MathF.Max(120f, ImGui.GetContentRegionAvail().X);
                const float rowHeight = 38f;
                for (int i = 0; i < _results.Count; i++)
                {
                    SearchResult result = _results[i];
                    Vector2F rowStart = ImGui.GetCursorScreenPos();
                    bool clicked = ImGui.InvisibleButton("##SearchResult" + i, new Vector2F(width, rowHeight));
                    bool hovered = ImGui.IsItemHovered();
                    bool doubleClicked = hovered && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left);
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
                        drawList.AddRectFilled(new Vector2F(rowStart.X + 1f, rowStart.Y + 6f),
                            new Vector2F(rowStart.X + 4f, rowEnd.Y - 6f),
                            ImGui.GetColorU32(EditorTheme.AccentHover), 2f);
                    }
                    else if (hovered)
                    {
                        drawList.AddRectFilled(rowStart, rowEnd, ImGui.GetColorU32(EditorTheme.SurfaceHover), 4f);
                    }

                    Vector2F iconMin = new Vector2F(rowStart.X + 12f, rowStart.Y + 10f);
                    Vector2F iconMax = new Vector2F(iconMin.X + 18f, iconMin.Y + 18f);
                    DrawResultIcon(drawList, result, iconMin, iconMax);
                    float textX = rowStart.X + 38f;
                    Vector4F titleColor = i == _selectedIndex ? EditorTheme.TextPrimary : EditorTheme.TextSecondary;
                    Vector4F subtitleColor = i == _selectedIndex ? EditorTheme.TextSecondary : EditorTheme.TextMuted;
                    float badgeWidth = DrawResultBadge(drawList, result, rowEnd, rowStart.Y);
                    float textWidth = MathF.Max(40f, rowEnd.X - textX - badgeWidth - 14f);
                    EditorUi.DrawTextEllipsized(drawList, result.Title, new Vector2F(textX, rowStart.Y + 4f),
                        textWidth, ImGui.GetColorU32(titleColor));
                    if (!string.IsNullOrEmpty(result.Subtitle))
                    {
                        EditorUi.DrawTextEllipsized(drawList, result.Subtitle, new Vector2F(textX, rowStart.Y + 20f),
                            textWidth, ImGui.GetColorU32(subtitleColor));
                    }

                    if (doubleClicked)
                    {
                        _selectedIndex = i;
                        ActivateResult(spaceWork, result);
                        break;
                    }

                    if (clicked)
                    {
                        _selectedIndex = i;
                    }
                }
            }

            ImGui.EndChild();
            ImGui.PopStyleVar(2);
            ImGui.PopStyleColor(2);
        }

        /// <summary>
        /// Renders the preview using the specified space work
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        /// <param name="height">The height</param>
        private static void RenderPreview(SpaceWork spaceWork, float height)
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
                DrawDynamicText(EditorTheme.TextMuted, Loc.T("Assets, scripts and media can be opened or played with a double-click."));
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
                RenderFilePreview(result, spaceWork);
            }

            ImGui.EndChild();
            ImGui.PopStyleVar(2);
            ImGui.PopStyleColor(2);
        }

        /// <summary>
        /// Draws the result badge using the specified draw list
        /// </summary>
        /// <param name="drawList">The draw list</param>
        /// <param name="result">The result</param>
        /// <param name="rowEnd">The row end</param>
        /// <param name="rowY">The row</param>
        /// <returns>The float</returns>
        private static float DrawResultBadge(ImDrawListPtr drawList, SearchResult result, Vector2F rowEnd, float rowY)
        {
            if (string.IsNullOrEmpty(result.Badge))
            {
                return 0f;
            }

            string badge = result.Badge;
            float textWidth = EditorUi.MeasureText(badge).X;
            float badgeWidth = MathF.Min(130f, textWidth + 14f);
            float badgeX = rowEnd.X - badgeWidth - 8f;
            Vector2F min = new Vector2F(badgeX, rowY + 10f);
            Vector2F max = new Vector2F(badgeX + badgeWidth, rowY + 26f);
            Vector4F accent = ResultAccent(result);
            drawList.AddRectFilled(min, max, ImGui.GetColorU32(EditorTheme.WithAlpha(accent, 0.16f)), 4f);
            drawList.AddRect(min, max, ImGui.GetColorU32(EditorTheme.WithAlpha(accent, 0.35f)), 4f);
            EditorUi.DrawTextCentered(drawList, EditorUi.Ellipsize(badge, badgeWidth - 8f), min, max,
                ImGui.GetColorU32(accent));
            return badgeWidth + 8f;
        }

        /// <summary>
        /// Results the accent using the specified result
        /// </summary>
        /// <param name="result">The result</param>
        /// <returns>The vector</returns>
        private static Vector4F ResultAccent(SearchResult result)
        {
            switch (result.Kind)
            {
                case SearchResultKind.Class:
                    return EditorTheme.Success;
                case SearchResultKind.Action:
                    return EditorTheme.Warning;
                case SearchResultKind.Text:
                    return EditorTheme.Purple;
                case SearchResultKind.SceneObject:
                    return EditorTheme.AccentHover;
                case SearchResultKind.SceneSymbol:
                    return EditorTheme.Info;
                default:
                    return EditorIcons.ColorFor(EditorIcons.ForPath(result.FullPath));
            }
        }

        /// <summary>
        /// Renders the file preview using the specified result
        /// </summary>
        /// <param name="result">The result</param>
        /// <param name="spaceWork">The space work</param>
        private static void RenderFilePreview(SearchResult result, SpaceWork spaceWork)
        {
            if (string.IsNullOrEmpty(result.FullPath) || !File.Exists(result.FullPath))
            {
                DrawDynamicText(EditorTheme.TextDisabled, Loc.T("Preview is not available for this item."));
                return;
            }

            FileInfo info = new FileInfo(result.FullPath);
            long size = info.Exists ? info.Length : 0;
            string fileName = Path.GetFileName(result.FullPath);
            string assetRelative = result.RelativePath.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase)
                ? result.RelativePath.Substring("Assets/".Length)
                : result.RelativePath;
            string projectRoot = spaceWork?.Project.Path ?? string.Empty;

            if (result.IsImage)
            {
                RenderImageFilePreview(result, fileName, assetRelative, projectRoot, size);
                return;
            }

            if (result.IsAudio || result.IsVideo)
            {
                RenderMediaFilePreview(result, fileName, size, info);
                return;
            }

            if (!IsPreviewTextFile(result.FullPath))
            {
                RenderBinaryFilePreview(result, fileName, size, info);
                return;
            }

            DrawDynamicText(EditorTheme.AccentHover,
                fileName + (result.LineNumber > 0 ? ":" + result.LineNumber : string.Empty));
            DrawDynamicText(EditorTheme.TextMuted,
                string.IsNullOrEmpty(result.RelativePath)
                    ? FormatFileSize(size)
                    : result.RelativePath + "  ·  " + FormatFileSize(size));
            ImGui.Dummy(new Vector2F(0f, 2f));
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

        /// <summary>
        /// Renders the image file preview using the specified result
        /// </summary>
        /// <param name="result">The result</param>
        /// <param name="fileName">The file name</param>
        /// <param name="assetRelative">The asset relative</param>
        /// <param name="projectRoot">The project root</param>
        /// <param name="size">The size</param>
        private static void RenderImageFilePreview(SearchResult result, string fileName, string assetRelative,
            string projectRoot, long size)
        {
            DrawDynamicText(EditorTheme.AccentHover, fileName + "  ·  " + Loc.T("Image"));
            DrawDynamicText(EditorTheme.TextSecondary, result.RelativePath);
            DrawDynamicText(EditorTheme.TextMuted, FormatFileSize(size));
            string lookupPath = result.IsProjectAsset ? assetRelative : result.FullPath;
            IntPtr texture = TextureLibrary.GetOrLoad(lookupPath, projectRoot);
            if (texture != IntPtr.Zero &&
                TextureLibrary.TryGetImageSize(lookupPath, projectRoot, out int width, out int height) &&
                width > 0 && height > 0)
            {
                DrawDynamicText(EditorTheme.TextSecondary,
                    Loc.F("{0} x {1} px", width, height));
                float availableWidth = MathF.Max(80f, ImGui.GetContentRegionAvail().X);
                float availableHeight = MathF.Max(40f, MathF.Min(128f, ImGui.GetContentRegionAvail().Y - 52f));
                float scale = MathF.Min(availableWidth / width, availableHeight / height);
                float drawWidth = MathF.Max(1f, width * scale);
                float drawHeight = MathF.Max(1f, height * scale);
                Vector2F cursor = ImGui.GetCursorScreenPos();
                Vector2F imageMin = new Vector2F(cursor.X + ((availableWidth - drawWidth) * 0.5f), cursor.Y + 2f);
                Vector2F imageMax = new Vector2F(imageMin.X + drawWidth, imageMin.Y + drawHeight);
                ImDrawListPtr drawList = ImGui.GetWindowDrawList();
                drawList.AddRectFilled(new Vector2F(cursor.X, cursor.Y),
                    new Vector2F(cursor.X + availableWidth, cursor.Y + drawHeight + 4f),
                    ImGui.GetColorU32(EditorTheme.Background), 4f);
                AssetPreviewView.DrawPreviewTexture(drawList, texture, imageMin, imageMax);
                drawList.AddRect(imageMin, imageMax, ImGui.GetColorU32(EditorTheme.BorderStrong));
                ImGui.Dummy(new Vector2F(availableWidth, drawHeight + 6f));
            }

            DrawDynamicText(EditorTheme.Info, Loc.T("Double-click to open in Preview"));
        }

        /// <summary>
        /// Renders the media file preview using the specified result
        /// </summary>
        /// <param name="result">The result</param>
        /// <param name="fileName">The file name</param>
        /// <param name="size">The size</param>
        /// <param name="info">The info</param>
        private static void RenderMediaFilePreview(SearchResult result, string fileName, long size, FileInfo info)
        {
            string mediaType = result.IsAudio ? Loc.T("Audio") : Loc.T("Video");
            DrawDynamicText(EditorTheme.AccentHover, fileName + "  ·  " + mediaType);
            DrawDynamicText(EditorTheme.TextSecondary, result.RelativePath);
            DrawDynamicText(EditorTheme.TextMuted,
                FormatFileSize(size) + "  ·  " +
                info.LastWriteTimeUtc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC");
            ImGui.Dummy(new Vector2F(0f, 4f));
            DrawDynamicText(EditorTheme.Info, result.IsAudio
                ? Loc.T("Double-click to play in Audio Player")
                : Loc.T("Double-click to play in Video Player"));
            DrawDynamicText(EditorTheme.TextSecondary,
                Loc.T("The asset is revealed in the Assets window and playback opens in its editor."));
        }

        /// <summary>
        /// Renders the binary file preview using the specified result
        /// </summary>
        /// <param name="result">The result</param>
        /// <param name="fileName">The file name</param>
        /// <param name="size">The size</param>
        /// <param name="info">The info</param>
        private static void RenderBinaryFilePreview(SearchResult result, string fileName, long size, FileInfo info)
        {
            DrawDynamicText(EditorTheme.AccentHover,
                fileName + "  ·  " + EditorIcons.DescribeAssetType(result.FullPath));
            DrawDynamicText(EditorTheme.TextSecondary, result.RelativePath);
            DrawDynamicText(EditorTheme.TextMuted,
                FormatFileSize(size) + "  ·  " +
                info.LastWriteTimeUtc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC");
            ImGui.Dummy(new Vector2F(0f, 4f));
            DrawDynamicText(EditorTheme.TextDisabled, Loc.T("Binary preview is not available."));
            DrawDynamicText(EditorTheme.Info, result.IsProjectAsset
                ? Loc.T("Double-click to reveal in the Assets window.")
                : Loc.T("Double-click to open the file location."));
        }

        /// <summary>
        /// Formats the file size using the specified bytes
        /// </summary>
        /// <param name="bytes">The bytes</param>
        /// <returns>The string</returns>
        private static string FormatFileSize(long bytes)
        {
            if (bytes < 1024)
            {
                return bytes.ToString(CultureInfo.InvariantCulture) + " B";
            }

            if (bytes < 1024L * 1024L)
            {
                return (bytes / 1024f).ToString("0.0", CultureInfo.InvariantCulture) + " KB";
            }

            if (bytes < 1024L * 1024L * 1024L)
            {
                return (bytes / (1024f * 1024f)).ToString("0.0", CultureInfo.InvariantCulture) + " MB";
            }

            return (bytes / (1024f * 1024f * 1024f)).ToString("0.0", CultureInfo.InvariantCulture) + " GB";
        }

        /// <summary>
        /// Renders the symbol preview using the specified result
        /// </summary>
        /// <param name="result">The result</param>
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
                if (!string.IsNullOrEmpty(result.ActivationHint))
                {
                    ImGui.Dummy(new Vector2F(0f, 2f));
                    DrawDynamicText(EditorTheme.Info, result.ActivationHint);
                }

                return;
            }

            DrawDynamicText(EditorTheme.AccentHover, result.Title);
            DrawDynamicText(EditorTheme.TextSecondary, result.Subtitle);
            if (!string.IsNullOrEmpty(result.Description))
            {
                DrawDynamicText(EditorTheme.TextSecondary, result.Description);
            }

            if (!string.IsNullOrEmpty(result.ActivationHint))
            {
                ImGui.Dummy(new Vector2F(0f, 2f));
                DrawDynamicText(EditorTheme.Info, result.ActivationHint);
            }
        }

        /// <summary>
        /// Renders the action preview using the specified result
        /// </summary>
        /// <param name="result">The result</param>
        private static void RenderActionPreview(SearchResult result)
        {
            DrawDynamicText(EditorTheme.AccentHover, result.Title);
            DrawDynamicText(EditorTheme.TextSecondary, "Menu: " + result.Subtitle);
            DrawDynamicText(EditorTheme.TextMuted, "Action id: " + result.ActionId);
            if (!string.IsNullOrEmpty(result.Description))
            {
                DrawDynamicText(EditorTheme.TextSecondary, result.Description);
            }

            if (!string.IsNullOrEmpty(result.ActivationHint))
            {
                DrawDynamicText(EditorTheme.Info, result.ActivationHint);
            }
        }

        /// <summary>
        /// Renders the footer using the specified space work
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        private static void RenderFooter(SpaceWork spaceWork)
        {
            SearchResult result = SelectedResult();
            string path = result == null ? string.Empty : FooterPath(result);
            float rowStartX = ImGui.GetCursorPosX();
            float available = MathF.Max(120f, ImGui.GetContentRegionAvail().X);
            string buttonLabel = ResultActionLabel(result);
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
            if (ImGui.IsItemHovered() && result != null && !string.IsNullOrEmpty(result.ActivationHint))
            {
                ImGui.SetTooltip(result.ActivationHint);
            }

            if (clicked && result != null)
            {
                ActivateResult(spaceWork, result);
            }
        }

        /// <summary>
        /// Results the action label using the specified result
        /// </summary>
        /// <param name="result">The result</param>
        /// <returns>The string</returns>
        private static string ResultActionLabel(SearchResult result)
        {
            if (result == null)
            {
                return Loc.T("Open");
            }

            if (result.IsScript)
            {
                return Loc.T("Open Script");
            }

            if (result.IsAudio)
            {
                return Loc.T("Play Audio");
            }

            if (result.IsVideo)
            {
                return Loc.T("Play Video");
            }

            if (result.IsImage)
            {
                return Loc.T("Preview Image");
            }

            switch (result.Kind)
            {
                case SearchResultKind.SceneObject:
                    return Loc.T("Select in Scene");
                case SearchResultKind.SceneSymbol:
                    return Loc.T("Show in Scene");
                case SearchResultKind.Action:
                    return Loc.T("Run Action");
                case SearchResultKind.Class:
                    return Loc.T("Open Script");
                case SearchResultKind.Text:
                    return result.IsProjectAsset ? Loc.T("Reveal in Assets") : Loc.T("Open Script");
                default:
                    return result.IsProjectAsset ? Loc.T("Reveal in Assets") : Loc.T("Open");
            }
        }

        /// <summary>
        /// Handles the keyboard navigation using the specified space work
        /// </summary>
        /// <param name="spaceWork">The space work</param>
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

        /// <summary>
        /// Activates the result using the specified space work
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        /// <param name="result">The result</param>
        private static void ActivateResult(SpaceWork spaceWork, SearchResult result)
        {
            if (result == null)
            {
                return;
            }

            EditorState editor = spaceWork?.Editor;
            bool projectAsset = result.IsProjectAsset && !string.IsNullOrEmpty(result.AssetPath);
            switch (result.Kind)
            {
                case SearchResultKind.SceneObject:
                    if (editor != null && result.Object != null)
                    {
                        SceneObject live = editor.Scene.FindObject(result.Object.Id);
                        if (live != null)
                        {
                            bool revealed = spaceWork?.SolutionWindow?.RevealObject(editor, live.Id) == true;
                            if (!revealed)
                            {
                                editor.SelectObject(live.Id);
                            }

                            editor.FrameSelected();
                            EditorToolWindowManager tools = spaceWork?.ToolWindows;
                            if (tools != null)
                            {
                                tools.Show(EditorToolWindowId.Scene);
                                tools.Show(EditorToolWindowId.Hierarchy);
                                tools.Show(EditorToolWindowId.Inspector);
                                tools.ShowAndFocus(EditorToolWindowId.Scene);
                            }

                            editor.SetStatus(Loc.F("Selected {0} in Scene, Hierarchy and Inspector.", live.Name));
                        }
                    }

                    break;
                case SearchResultKind.SceneSymbol:
                    if (projectAsset)
                    {
                        ActivateAssetResult(spaceWork, result, editor);
                    }
                    else
                    {
                        spaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.Scene);
                        editor?.SetStatus(string.IsNullOrEmpty(result.Title)
                            ? "Scene symbol selected."
                            : "Selected scene symbol: " + result.Title);
                    }

                    break;
                case SearchResultKind.Action:
                    TopMenuAction.ExecuteMenuAction(result.ActionId);
                    break;
                case SearchResultKind.Class:
                case SearchResultKind.File:
                case SearchResultKind.Text:
                    if (result.IsScript && !string.IsNullOrEmpty(result.RelativePath) &&
                        spaceWork?.ScriptEditorWindow != null)
                    {
                        if (projectAsset)
                        {
                            spaceWork.AssetsWindow?.RevealAsset(result.AssetPath, false, false);
                        }

                        if (spaceWork.ScriptEditorWindow.OpenFromAssetPath(result.RelativePath, result.LineNumber))
                        {
                            editor?.SetStatus(Loc.F("Opened script: {0}", result.RelativePath) +
                                              (result.LineNumber > 0 ? ":" + result.LineNumber : string.Empty));
                            break;
                        }
                    }

                    if (projectAsset)
                    {
                        ActivateAssetResult(spaceWork, result, editor);
                        break;
                    }

                    if (!string.IsNullOrEmpty(result.RelativePath) &&
                        result.RelativePath.StartsWith("docs/", StringComparison.OrdinalIgnoreCase) &&
                        result.RelativePath.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
                    {
                        HelpDocumentationPopup.OpenDocument(spaceWork, result.RelativePath);
                        break;
                    }

                    spaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.Assets);
                    editor?.SetStatus(string.IsNullOrEmpty(result.RelativePath)
                        ? "No file location is available for this result."
                        : "File is outside the active project Assets folder: " + result.RelativePath);
                    break;
                default:
                    spaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.Scene);
                    break;
            }

            if (ImGui.GetCurrentContext() != IntPtr.Zero)
            {
                ImGui.CloseCurrentPopup();
            }
        }

        /// <summary>
        /// Activates the asset result using the specified space work
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        /// <param name="result">The result</param>
        /// <param name="editor">The editor</param>
        /// <returns>The bool</returns>
        private static bool ActivateAssetResult(SpaceWork spaceWork, SearchResult result, EditorState editor)
        {
            if (result == null || !result.IsProjectAsset || string.IsNullOrEmpty(result.AssetPath))
            {
                return false;
            }

            AssetsWindow assets = spaceWork?.AssetsWindow;
            if (assets == null)
            {
                return false;
            }

            bool media = result.IsAudio || result.IsVideo || result.IsImage;
            if (!assets.RevealAsset(result.AssetPath, media, true))
            {
                editor?.SetStatus(Loc.F("Asset was not found: {0}", result.AssetPath));
                return false;
            }

            if (editor != null)
            {
                if (result.IsAudio)
                {
                    editor.SetStatus(Loc.F("Playing audio: {0}", result.AssetPath));
                }
                else if (result.IsVideo)
                {
                    editor.SetStatus(Loc.F("Playing video: {0}", result.AssetPath));
                }
                else if (result.IsImage)
                {
                    editor.SetStatus(Loc.F("Previewing image: {0}", result.AssetPath));
                }
                else
                {
                    editor.SetStatus(Loc.F("Revealed in Assets: {0}", result.AssetPath));
                }
            }

            return true;
        }

        /// <summary>
        /// Selecteds the result
        /// </summary>
        /// <returns>The search result</returns>
        private static SearchResult SelectedResult()
        {
            if (_results.Count == 0)
            {
                return null;
            }

            _selectedIndex = Math.Clamp(_selectedIndex, 0, _results.Count - 1);
            return _results[_selectedIndex];
        }

        /// <summary>
        /// Tabs the button width using the specified label
        /// </summary>
        /// <param name="label">The label</param>
        /// <returns>The float</returns>
        private static float TabButtonWidth(string label)
        {
            return MathF.Max(44f, EditorUi.MeasureText(label).X + 24f);
        }

        /// <summary>
        /// Draws the tab button using the specified tab
        /// </summary>
        /// <param name="tab">The tab</param>
        /// <param name="label">The label</param>
        /// <returns>The clicked</returns>
        private static bool DrawTabButton(SearchTab tab, string label)
        {
            float width = TabButtonWidth(label);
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

        /// <summary>
        /// Draws the compact icon button using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="icon">The icon</param>
        /// <param name="active">The active</param>
        /// <returns>The clicked</returns>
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

        /// <summary>
        /// Draws the link button using the specified label
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="id">The id</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <returns>The clicked</returns>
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

        /// <summary>
        /// Draws the dynamic text using the specified color
        /// </summary>
        /// <param name="color">The color</param>
        /// <param name="text">The text</param>
        private static void DrawDynamicText(Vector4F color, string text)
        {
            ImGui.PushStyleColor(ImGuiCol.Text, color);
            ImGui.TextUnformatted(text ?? string.Empty);
            ImGui.PopStyleColor();
        }

        /// <summary>
        /// Draws the result icon using the specified draw list
        /// </summary>
        /// <param name="drawList">The draw list</param>
        /// <param name="result">The result</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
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

        /// <summary>
        /// Tabs the label using the specified tab
        /// </summary>
        /// <param name="tab">The tab</param>
        /// <returns>The string</returns>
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
                case SearchTab.Assets:
                    return "Assets";
                case SearchTab.Scene:
                    return "Scene";
                default:
                    return "All";
            }
        }

        /// <summary>
        /// Footers the path using the specified result
        /// </summary>
        /// <param name="result">The result</param>
        /// <returns>The string</returns>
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

        /// <summary>
        /// Ensures the index using the specified space work
        /// </summary>
        /// <param name="spaceWork">The space work</param>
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

        /// <summary>
        /// Scans the directory using the specified root
        /// </summary>
        /// <param name="root">The root</param>
        /// <param name="displayRoot">The display root</param>
        /// <param name="maxFiles">The max files</param>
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
                    if (ShouldSkipFile(file))
                    {
                        continue;
                    }

                    string full = NormalizeRoot(file);
                    if (!IndexedPaths.Add(full))
                    {
                        continue;
                    }

                    long size = 0;
                    try
                    {
                        size = new FileInfo(full).Length;
                    }
                    catch
                    {
                        size = 0;
                    }

                    string relative = MakeRelativePath(displayRoot, full);
                    IndexedFiles.Add(new IndexedFile { FullPath = full, RelativePath = relative, Size = size });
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

        /// <summary>
        /// Scans the classes using the specified full path
        /// </summary>
        /// <param name="fullPath">The full path</param>
        /// <param name="relativePath">The relative path</param>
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
                                Kind = keywords[k].Trim(),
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

        /// <summary>
        /// Ensures the results using the specified space work
        /// </summary>
        /// <param name="spaceWork">The space work</param>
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
                AddFileResults(query, results, false);
            }

            if (_activeTab == SearchTab.Assets)
            {
                AddFileResults(query, results, true);
            }

            if (_activeTab == SearchTab.All || _activeTab == SearchTab.Symbols || _activeTab == SearchTab.Scene)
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

        /// <summary>
        /// Adds the class results using the specified query
        /// </summary>
        /// <param name="query">The query</param>
        /// <param name="results">The results</param>
        private static void AddClassResults(string query, List<SearchResult> results)
        {
            for (int i = 0; i < IndexedClasses.Count; i++)
            {
                ClassEntry entry = IndexedClasses[i];
                if (!MatchesQuery(query, entry.Name, entry.RelativePath))
                {
                    continue;
                }

                bool projectAsset = TryGetProjectAssetPath(entry.RelativePath, out string assetPath);
                results.Add(new SearchResult
                {
                    Kind = SearchResultKind.Class,
                    Category = SearchTab.Classes,
                    Title = entry.Name,
                    Subtitle = entry.RelativePath + ":" + entry.LineNumber.ToString(CultureInfo.InvariantCulture),
                    Badge = Capitalize(entry.Kind),
                    FullPath = entry.FullPath,
                    RelativePath = entry.RelativePath,
                    AssetPath = assetPath,
                    Description = entry.Declaration,
                    LineNumber = entry.LineNumber,
                    IsProjectAsset = projectAsset,
                    IsScript = true,
                    ActivationHint = Loc.F("Open script at line {0}", entry.LineNumber)
                });
                if (query.Length == 0 && results.Count >= 80)
                {
                    return;
                }
            }
        }

        /// <summary>
        /// Adds the file results using the specified query
        /// </summary>
        /// <param name="query">The query</param>
        /// <param name="results">The results</param>
        /// <param name="assetsOnly">The assets only</param>
        private static void AddFileResults(string query, List<SearchResult> results, bool assetsOnly)
        {
            for (int i = 0; i < IndexedFiles.Count; i++)
            {
                IndexedFile entry = IndexedFiles[i];
                bool projectAsset = TryGetProjectAssetPath(entry.RelativePath, out string assetPath);
                if (assetsOnly && !projectAsset)
                {
                    continue;
                }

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

                bool isScript = ScriptStorage.IsCSharpScriptPath(fileName);
                bool isAudio = EditorIcons.IsAudioPath(fileName);
                bool isVideo = EditorIcons.IsVideoPath(fileName);
                bool isImage = EditorIcons.IsImagePath(fileName);
                string subtitle = directory.Replace('\\', '/');
                if (entry.Size > 0)
                {
                    subtitle += "  ·  " + FormatFileSize(entry.Size);
                }

                string badge = isScript ? Loc.T("Script") : EditorIcons.DescribeAssetType(fileName);
                string hint = isScript
                    ? Loc.T("Open in Script Editor")
                    : isAudio
                        ? Loc.T("Recall in Assets and play in Audio Player")
                        : isVideo
                            ? Loc.T("Recall in Assets and play in Video Player")
                            : isImage
                                ? Loc.T("Recall in Assets and open Preview")
                                : projectAsset
                                    ? Loc.T("Reveal in Assets")
                                    : Loc.T("Open file location");
                results.Add(new SearchResult
                {
                    Kind = SearchResultKind.File,
                    Category = assetsOnly ? SearchTab.Assets : SearchTab.Files,
                    Title = fileName,
                    Subtitle = subtitle,
                    Badge = badge,
                    FullPath = entry.FullPath,
                    RelativePath = entry.RelativePath,
                    AssetPath = assetPath,
                    Size = entry.Size,
                    IsProjectAsset = projectAsset,
                    IsScript = isScript,
                    IsAudio = isAudio,
                    IsVideo = isVideo,
                    IsImage = isImage,
                    ActivationHint = hint
                });
                if (query.Length == 0 && results.Count >= 120)
                {
                    return;
                }
            }
        }

        /// <summary>
        /// Adds the symbol results using the specified space work
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        /// <param name="query">The query</param>
        /// <param name="results">The results</param>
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
                if (candidate == null)
                {
                    continue;
                }

                SceneObject parent = candidate.ParentId > 0 ? editor.Scene.FindObject(candidate.ParentId) : null;
                string parentName = parent?.Name ?? string.Empty;
                string components = candidate.Components != null && candidate.Components.Count > 0
                    ? string.Join(", ", candidate.Components)
                    : string.Empty;
                string context = sceneName + " " + candidate.Tag + " " + candidate.Layer + " " + candidate.Shape +
                                 " #" + candidate.Id + " " + parentName + " " + components;
                if (!MatchesQuery(query, candidate.Name, context))
                {
                    continue;
                }

                string subtitle = "Scene / " + sceneName + "  ·  #" + candidate.Id;
                if (!string.IsNullOrEmpty(parentName))
                {
                    subtitle += "  ·  Parent: " + parentName;
                }

                string details = "Tag: " + candidate.Tag + "  ·  Layer: " + candidate.Layer +
                                 "  ·  Shape: " + candidate.Shape;
                if (!string.IsNullOrEmpty(components))
                {
                    details += "  ·  Components: " + components;
                }

                results.Add(new SearchResult
                {
                    Kind = SearchResultKind.SceneObject,
                    Category = SearchTab.Symbols,
                    Title = candidate.Name,
                    Subtitle = subtitle,
                    Badge = Loc.T("GameObject"),
                    Description = details,
                    ActivationHint = Loc.T("Select and frame in Scene, Hierarchy and Inspector"),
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
                            Badge = Loc.T("Material"),
                            Description = "Scene material definition.",
                            ActivationHint = Loc.T("Show the scene material context")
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
                            Badge = Loc.T("Sorting layer"),
                            Description = "Order id: " + layer.Order + ".",
                            ActivationHint = Loc.T("Show sorting layers in the Scene window")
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
                        Badge = Loc.T("Animation"),
                        Description = "Frames: " + clip.Frames.Count + " · " + clip.FramesPerSecond.ToString("0.##") + " FPS.",
                        ActivationHint = Loc.T("Show the animation clip in the Scene window")
                    });
                }
            }

            for (int i = 0; i < editor.Scene.AudioClips.Count; i++)
            {
                SceneAudioClip clip = editor.Scene.AudioClips[i];
                if (clip != null && MatchesQuery(query, clip.Name, sceneName + " audio clip " + clip.Resource))
                {
                    bool isAudio = !string.IsNullOrEmpty(clip.Resource) && EditorIcons.IsAudioPath(clip.Resource);
                    bool projectAsset = TryResolveAssetReference(clip.Resource, out string assetPath) &&
                                        ProjectAssetExists(spaceWork, assetPath);
                    results.Add(new SearchResult
                    {
                        Kind = SearchResultKind.SceneSymbol,
                        Category = SearchTab.Symbols,
                        Title = clip.Name,
                        Subtitle = "Audio clip / " + sceneName,
                        Badge = Loc.T("Audio clip"),
                        Description = string.IsNullOrEmpty(clip.Resource) ? "Audio clip." : "Resource: " + clip.Resource,
                        AssetPath = projectAsset ? assetPath : string.Empty,
                        IsProjectAsset = projectAsset,
                        IsAudio = isAudio,
                        ActivationHint = projectAsset && isAudio
                            ? Loc.T("Reveal in Assets and play in Audio Player")
                            : Loc.T("Show the audio clip in the Scene window")
                    });
                }
            }
        }

        /// <summary>
        /// Adds the action results using the specified query
        /// </summary>
        /// <param name="query">The query</param>
        /// <param name="results">The results</param>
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
                    Badge = Loc.T("Action"),
                    ActionId = item.ActionId,
                    Description = "Editor menu action.",
                    ActivationHint = Loc.T("Run this editor action")
                });
            }
        }

        /// <summary>
        /// Adds the text results using the specified query
        /// </summary>
        /// <param name="query">The query</param>
        /// <param name="results">The results</param>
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

                        bool projectAsset = TryGetProjectAssetPath(file.RelativePath, out string assetPath);
                        bool isScript = ScriptStorage.IsCSharpScriptPath(file.RelativePath);
                        bool isAudio = EditorIcons.IsAudioPath(file.RelativePath);
                        bool isVideo = EditorIcons.IsVideoPath(file.RelativePath);
                        bool isImage = EditorIcons.IsImagePath(file.RelativePath);
                        results.Add(new SearchResult
                        {
                            Kind = SearchResultKind.Text,
                            Category = SearchTab.Text,
                            Title = trimmed,
                            Subtitle = file.RelativePath + ":" + (lineIndex + 1).ToString(CultureInfo.InvariantCulture),
                            Badge = Loc.T("Text"),
                            FullPath = file.FullPath,
                            RelativePath = file.RelativePath,
                            AssetPath = assetPath,
                            LineNumber = lineIndex + 1,
                            IsProjectAsset = projectAsset,
                            IsScript = isScript,
                            IsAudio = isAudio,
                            IsVideo = isVideo,
                            IsImage = isImage,
                            ActivationHint = isScript
                                ? Loc.F("Open script at line {0}", lineIndex + 1)
                                : projectAsset ? Loc.T("Reveal in Assets") : Loc.T("Open file location")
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

        /// <summary>
        /// Matcheses the query using the specified query
        /// </summary>
        /// <param name="query">The query</param>
        /// <param name="title">The title</param>
        /// <param name="context">The context</param>
        /// <returns>The bool</returns>
        private static bool MatchesQuery(string query, string title, string context)
        {
            if (string.IsNullOrEmpty(query))
            {
                return true;
            }

            return (!string.IsNullOrEmpty(title) && title.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) ||
                   (!string.IsNullOrEmpty(context) && context.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        /// <summary>
        /// Compares the results using the specified left
        /// </summary>
        /// <param name="left">The left</param>
        /// <param name="right">The right</param>
        /// <param name="query">The query</param>
        /// <returns>The int</returns>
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

        /// <summary>
        /// Scores the result using the specified result
        /// </summary>
        /// <param name="result">The result</param>
        /// <param name="query">The query</param>
        /// <returns>The int</returns>
        private static int ScoreResult(SearchResult result, string query)
        {
            int title = ScoreText(result.Title, query);
            int subtitle = ScoreText(result.Subtitle, query);
            return Math.Min(title, subtitle + 1);
        }

        /// <summary>
        /// Scores the text using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="query">The query</param>
        /// <returns>The int</returns>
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

        /// <summary>
        /// Kinds the order using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <returns>The int</returns>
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

        /// <summary>Returns whether the file extension is indexed as text content.</summary>
        internal static bool IsTextFile(string path)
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

        /// <summary>
        ///     Returns whether a file can be shown as a text preview. Binary files and media are
        ///     excluded before reading lines so previews never display control-character noise.
        /// </summary>
        internal static bool IsPreviewTextFile(string path)
        {
            if (!IsTextFile(path))
            {
                return false;
            }

            try
            {
                using FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                byte[] buffer = new byte[(int) Math.Min(2048L, stream.Length)];
                int read = stream.Read(buffer, 0, buffer.Length);
                if (read == 0)
                {
                    return true;
                }

                int suspicious = 0;
                for (int i = 0; i < read; i++)
                {
                    byte value = buffer[i];
                    if (value == 0)
                    {
                        return false;
                    }

                    if (value < 0x09 || (value > 0x0D && value < 0x20))
                    {
                        suspicious++;
                    }
                }

                return read <= 8 || suspicious <= read / 10;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Tries the get project asset path using the specified relative path
        /// </summary>
        /// <param name="relativePath">The relative path</param>
        /// <param name="assetPath">The asset path</param>
        /// <returns>The bool</returns>
        private static bool TryGetProjectAssetPath(string relativePath, out string assetPath)
        {
            assetPath = string.Empty;
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return false;
            }

            string normalized = relativePath.Replace('\\', '/').TrimStart('/');
            if (!normalized.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            assetPath = "Assets/" + normalized.Substring("Assets/".Length);
            return assetPath.Length > "Assets/".Length;
        }

        /// <summary>
        /// Tries the resolve asset reference using the specified reference
        /// </summary>
        /// <param name="reference">The reference</param>
        /// <param name="assetPath">The asset path</param>
        /// <returns>The bool</returns>
        private static bool TryResolveAssetReference(string reference, out string assetPath)
        {
            if (TryGetProjectAssetPath(reference, out assetPath))
            {
                return true;
            }

            assetPath = string.Empty;
            if (string.IsNullOrWhiteSpace(reference))
            {
                return false;
            }

            string normalized = reference.Replace('\\', '/').TrimStart('/');
            if (normalized.Length == 0)
            {
                return false;
            }

            assetPath = "Assets/" + normalized;
            return true;
        }

        /// <summary>
        /// Projects the asset exists using the specified space work
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        /// <param name="assetPath">The asset path</param>
        /// <returns>The bool</returns>
        private static bool ProjectAssetExists(SpaceWork spaceWork, string assetPath)
        {
            string projectRoot = spaceWork?.Project.Path ?? string.Empty;
            if (string.IsNullOrWhiteSpace(projectRoot) || !Directory.Exists(projectRoot) ||
                !assetPath.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            try
            {
                string full = Path.Combine(projectRoot, assetPath.Replace('/', Path.DirectorySeparatorChar));
                return File.Exists(full);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Capitalizes the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The string</returns>
        private static string Capitalize(string value)
        {
            string text = (value ?? string.Empty).Trim();
            if (text.Length == 0)
            {
                return string.Empty;
            }

            return char.ToUpperInvariant(text[0]) + text.Substring(1);
        }

        /// <summary>
        /// Shoulds the skip file using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <returns>The bool</returns>
        private static bool ShouldSkipFile(string path)
        {
            string name = Path.GetFileName(path ?? string.Empty);
            if (string.IsNullOrEmpty(name) || name.StartsWith(".", StringComparison.Ordinal))
            {
                return true;
            }

            return name.EndsWith(".meta", StringComparison.OrdinalIgnoreCase) ||
                   name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) ||
                   name.EndsWith(".alispkg", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Shoulds the skip directory using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <returns>The bool</returns>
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

        /// <summary>
        /// Ises the identifier char using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The bool</returns>
        private static bool IsIdentifierChar(char value)
        {
            return char.IsLetterOrDigit(value) || value == '_';
        }

        /// <summary>
        /// Normalizes the root using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <returns>The string</returns>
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

        /// <summary>
        /// Makes the relative path using the specified root
        /// </summary>
        /// <param name="root">The root</param>
        /// <param name="fullPath">The full path</param>
        /// <returns>The string</returns>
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

        /// <summary>
        /// Finds the repository root using the specified start path
        /// </summary>
        /// <param name="startPath">The start path</param>
        /// <returns>The string</returns>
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
