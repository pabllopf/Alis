using System;
using Alis.Core.Graphic;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Alis.App.Engine.Browser;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Memory;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Audio;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

using Alis.Core.Aspect.Data.Localization;

namespace Alis.App.Engine.Windows
{
    /// <summary>
    ///     Assets browser with a vector icon suite, image/sprite previews and an
    ///     integrated audio/video player.
    /// </summary>
    /// <seealso cref="IWindow" />
    public class AssetsWindow : IWindow
    {
        /// <summary>
        ///     The folder open
        /// </summary>
        public static string WindowName => $"{FontAwesome5.FolderOpen} {Loc.T("Assets")}###AssetsWindow";

        /// <summary>
        ///     The command ptr kept for backwards compatibility with older callers.
        /// </summary>
        internal readonly IntPtr commandPtr;

        /// <summary>
        ///     The ignore patterns
        /// </summary>
        internal readonly string[] ignorePatterns = {"*.meta", "*.tmp", ".DS_Store"};

        /// <summary>Returns whether an asset file name matches an ignore pattern (including *.ext globs).</summary>
        internal bool IsIgnoredAssetFileName(string name)
        {
            if (string.IsNullOrEmpty(name) || ignorePatterns == null)
            {
                return false;
            }

            for (int i = 0; i < ignorePatterns.Length; i++)
            {
                string pattern = ignorePatterns[i];
                if (string.IsNullOrEmpty(pattern))
                {
                    continue;
                }

                if (pattern.StartsWith("*.", StringComparison.Ordinal))
                {
                    if (name.EndsWith(pattern.Substring(1), StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
                else if (string.Equals(name, pattern, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        ///     The directory separator based project asset path.
        /// </summary>
        internal string currentPath = $"{Path.DirectorySeparatorChar}Assets";

        /// <summary>
        ///     The search text
        /// </summary>
        internal string searchText = string.Empty;

        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _searchBuffer = new UiTextBuffer(128);
        /// <summary>Cache key for the global asset search results.</summary>
        private string _searchCacheKey = string.Empty;
        /// <summary>Cached recursive search results for the current query.</summary>
        private readonly List<AssetItem> _searchCache = new List<AssetItem>();
        /// <summary>
        /// The preview
        /// </summary>
        private readonly AssetPreviewController _preview;
        /// <summary>
        /// The list
        /// </summary>
        private readonly List<string> _embeddedEntries = new List<string>();
        /// <summary>
        /// The empty
        /// </summary>
        private string _selectedFile = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private string _selectedDirectory = string.Empty;
        /// <summary>
        /// The last project root
        /// </summary>
        private string _lastProjectRoot = "\0";
        /// <summary>
        /// The last embedded mode
        /// </summary>
        private bool _lastEmbeddedMode;
        /// <summary>Project root whose assets were last auto-imported.</summary>
        private string _assetImportRoot = "\0";
        /// <summary>Result of the most recent editor asset import pass.</summary>
        private EditorAssetImportResult _lastAssetImport = new EditorAssetImportResult();
        /// <summary>
        /// The embedded dirty
        /// </summary>
        private bool _embeddedDirty = true;
        /// <summary>
        /// The list view
        /// </summary>
        private bool _listView;
        /// <summary>
        /// The last layout width
        /// </summary>
        private float _lastLayoutWidth = -1f;
        /// <summary>
        /// The empty
        /// </summary>
        private string _previewKey = string.Empty;

        /// <summary>Gets the screen-space center of the last asset tile rendered in grid view.</summary>
        internal Vector2F LastAssetTileCenter { get; private set; }

        /// <summary>
        ///     Initializes a new instance of the <see cref="AssetsWindow" /> class
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        public AssetsWindow(SpaceWork spaceWork)
        {
            SpaceWork = spaceWork;
            _preview = spaceWork?.AssetPreview ?? new AssetPreviewController();
            commandPtr = Marshal.AllocHGlobal(256);
        }

        /// <summary>
        ///     Gets the shared preview controller used by the dedicated preview/player windows.
        /// </summary>
        internal AssetPreviewController PreviewController => _preview;

        /// <summary>Gets the absolute or embedded key of the selected asset, or empty when none.</summary>
        public string SelectedAssetPath => _selectedFile;

        /// <summary>Gets the project-relative path of the selected asset, or empty when none.</summary>
        public string SelectedAssetRelativePath =>
            string.IsNullOrEmpty(_selectedFile) ? string.Empty : GetRelativeAssetPath(_selectedFile, _lastEmbeddedMode);

        /// <summary>Gets the current assets folder relative to <c>Assets/</c> using forward slashes.</summary>
        public string CurrentRelativeFolder => GetRelativeFolder();

        /// <summary>
        ///     Navigates to an asset under <c>Assets/</c> and selects it. When the asset is an
        ///     image, audio or video file the preview opens in its dedicated editor window; when
        ///     <paramref name="activateMedia" /> is true, audio and video start playing.
        /// </summary>
        public bool RevealAsset(string assetPath, bool activateMedia = false, bool showWindow = true)
        {
            if (string.IsNullOrWhiteSpace(assetPath))
            {
                return false;
            }

            string projectRoot = SpaceWork?.Project.Path ?? string.Empty;
            bool embeddedMode = IsEmbeddedMode(projectRoot);
            bool browserLocal = BrowserLocalFileSystem.Current.CanUseFiles;
            string normalized = assetPath.Replace('\\', '/').Trim();
            if (normalized.Length == 0)
            {
                return false;
            }

            if (Path.IsPathRooted(assetPath) && !browserLocal && !embeddedMode &&
                !string.IsNullOrWhiteSpace(projectRoot))
            {
                try
                {
                    string full = Path.GetFullPath(assetPath);
                    string root = Path.GetFullPath(projectRoot).TrimEnd(Path.DirectorySeparatorChar,
                        Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
                    StringComparison comparison = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
                        ? StringComparison.OrdinalIgnoreCase
                        : StringComparison.Ordinal;
                    if (!full.StartsWith(root, comparison))
                    {
                        return false;
                    }

                    normalized = full.Substring(root.Length).Replace('\\', '/');
                }
                catch
                {
                    return false;
                }
            }

            if (!AssetPathSafety.IsSafeRelativePath(normalized))
            {
                return false;
            }

            if (!normalized.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
            {
                normalized = "Assets/" + normalized.TrimStart('/');
            }
            else
            {
                normalized = "Assets/" + normalized.Substring("Assets/".Length);
            }

            if (!AssetPathSafety.IsSafeRelativePath(normalized))
            {
                return false;
            }

            string relative = normalized.Substring("Assets/".Length);
            if (relative.Length == 0)
            {
                return false;
            }

            int slash = relative.LastIndexOf('/');
            string folder = slash >= 0 ? relative.Substring(0, slash) : string.Empty;
            string fileName = slash >= 0 ? relative.Substring(slash + 1) : relative;
            if (fileName.Length == 0)
            {
                return false;
            }

            string key;
            long size = 0;
            if (browserLocal)
            {
                key = normalized;
                bool exists = false;
                IReadOnlyList<BrowserLocalFileInfo> files = BrowserLocalFileSystem.ListFiles();
                for (int i = 0; i < files.Count; i++)
                {
                    if (string.Equals(files[i].RelativePath, normalized, StringComparison.OrdinalIgnoreCase))
                    {
                        exists = true;
                        size = files[i].Size;
                        break;
                    }
                }

                if (!exists)
                {
                    return false;
                }
            }
            else if (embeddedMode)
            {
                EnsureEmbeddedEntries();
                key = string.Empty;
                for (int i = 0; i < _embeddedEntries.Count; i++)
                {
                    string candidate = _embeddedEntries[i];
                    if (string.Equals(candidate, relative, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(candidate, normalized, StringComparison.OrdinalIgnoreCase))
                    {
                        key = candidate;
                        try
                        {
                            size = AssetRegistry.GetResourceLength(candidate);
                        }
                        catch
                        {
                            size = 0;
                        }

                        break;
                    }
                }

                if (key.Length == 0)
                {
                    return false;
                }
            }
            else
            {
                try
                {
                    if (!AssetPathSafety.TryResolveUnderRoot(projectRoot, normalized, out key) || !File.Exists(key))
                    {
                        return false;
                    }

                    size = new FileInfo(key).Length;
                }
                catch
                {
                    return false;
                }
            }

            _lastProjectRoot = projectRoot;
            _lastEmbeddedMode = embeddedMode;
            SetCurrentFolder(folder);
            _selectedDirectory = string.Empty;
            _selectedFile = key;
            string previewRelative = embeddedMode ? key : relative;
            AssetItem item = new AssetItem
            {
                Key = key,
                Name = fileName,
                RelativePath = previewRelative,
                IsDirectory = false,
                Size = size,
                Embedded = embeddedMode
            };
            bool media = EditorIcons.IsImagePath(fileName) || EditorIcons.IsAudioPath(fileName) ||
                         EditorIcons.IsVideoPath(fileName);
            OpenPreview(item, activateMedia && media, true);
            if (showWindow)
            {
                if (activateMedia && media)
                {
                    SpaceWork?.ToolWindows?.Show(EditorToolWindowId.Assets);
                }
                else
                {
                    SpaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.Assets);
                }
            }

            SpaceWork?.Editor?.SetStatus(Loc.F("Selected asset: {0}", relative));
            return true;
        }

        /// <summary>Marks the asset browser for a refresh and closes stale previews.</summary>
        public void RefreshAssets(bool clearPreview = true)
        {
            _embeddedDirty = true;
            InvalidateSearchCache();
            if (clearPreview)
            {
                _previewKey = string.Empty;
                if (_preview.Kind != AssetPreviewKind.None)
                {
                    _preview.Close();
                }
            }
        }

        /// <summary>
        ///     Gets or sets whether the default column widths must be applied.
        /// </summary>
        public bool IsDefaultSize { get; set; } = true;

        /// <summary>
        ///     Gets the space work.
        /// </summary>
        public SpaceWork SpaceWork { get; }

        /// <summary>
        ///     Initializes this instance
        /// </summary>
        public void Initialize()
        {
        }

        /// <summary>
        ///     Starts this instance
        /// </summary>
        public void Start()
        {
        }

        /// <summary>
        ///     Stops any audio or video preview playback.
        /// </summary>
        public void StopPlayback()
        {
            if (_preview.HasTransport)
            {
                _preview.Stop();
            }
        }

        /// <summary>
        ///     Renders this instance
        /// </summary>
        public void Render()
        {
            bool open = ImGui.Begin(WindowName);
            EditorUi.ObserveToolWindowBounds(SpaceWork, EditorToolWindowId.Assets);
            if (open)
            {
                BrowserLocalFileSystem.RefreshStatus();
                string projectRoot = SpaceWork?.Project.Path ?? string.Empty;
                bool embeddedMode = IsEmbeddedMode(projectRoot);
                if (!string.Equals(_lastProjectRoot, projectRoot, StringComparison.Ordinal) || _lastEmbeddedMode != embeddedMode)
                {
                    _lastProjectRoot = projectRoot;
                    _lastEmbeddedMode = embeddedMode;
                    _embeddedDirty = true;
                    InvalidateSearchCache();
                    currentPath = $"{Path.DirectorySeparatorChar}Assets";
                    _selectedDirectory = string.Empty;
                    ClearSelection();
                    IsDefaultSize = true;
                }

                EnsureProjectAssetsImported(projectRoot, embeddedMode);

                RenderToolbar();
                ImGui.Separator();
                RenderMainColumns(projectRoot, embeddedMode);
                RenderSelectedAssetFooter();
                IsDefaultSize = false;
            }

            ImGui.End();
        }

        /// <summary>
        /// Renders the toolbar
        /// </summary>
        private void RenderToolbar()
        {
            ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Surface);
            ImGui.PushStyleColor(ImGuiCol.FrameBg, EditorTheme.Background);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 0f);

            if (EditorIcons.Button("assetsPlus", EditorIconKind.FolderPlus, Loc.T("Create folder, scene or clips")))
            {
                ImGui.OpenPopup("assets_plus_popup");
            }

            if (ImGui.BeginPopup("assets_plus_popup"))
            {
                RenderPlusMenu();
                ImGui.EndPopup();
            }

            ImGui.SameLine();
            bool canGoUp = GetRelativeFolder().Length > 0;
            if (EditorIcons.Button("assetsUp", EditorIconKind.Up, Loc.T("Go up one folder"), false, canGoUp))
            {
                GoUpFolder();
            }

            ImGui.SameLine();
            if (EditorIcons.Button("assetsRefresh", EditorIconKind.Refresh, Loc.T("Refresh assets")))
            {
                _embeddedDirty = true;
                InvalidateSearchCache();
                SpaceWork?.Editor?.SetStatus(Loc.T("Assets refreshed"));
            }

            ImGui.SameLine();
            if (EditorIcons.Button("assetsReimport", EditorIconKind.Check, Loc.T("Reimport assets and metadata")))
            {
                ReimportAssets();
            }

            ImGui.SameLine();
            if (EditorIcons.Button("assetsView", _listView ? EditorIconKind.Grid : EditorIconKind.List,
                    _listView ? Loc.T("Switch to grid view") : Loc.T("Switch to list view"), _listView))
            {
                _listView = !_listView;
            }

            ImGui.SameLine();
            RenderSearchBar();

            ImGui.PopStyleVar(1);
            ImGui.PopStyleColor(2);
        }

        /// <summary>
        ///     Renders the create / asset actions menu with real editor operations.
        /// </summary>
        private void RenderPlusMenu()
        {
            if (ImGui.Selectable(Loc.T("New Folder")))
            {
                CreateNewFolder();
            }

            if (ImGui.Selectable("New C# Script"))
            {
                SpaceWork?.ScriptEditorWindow?.RequestNewScript();
            }

            if (ImGui.Selectable(Loc.T("Save Current Scene")))
            {
                EditorState editor = SpaceWork?.Editor;
                if (editor != null)
                {
                    editor.SaveScene(SpaceWork.Project.Path);
                }
            }

            if (ImGui.Selectable(Loc.T("New Audio Clip on Selection")))
            {
                EditorState editor = SpaceWork?.Editor;
                SceneObject selected = editor?.GetSelectedObject();
                if (editor != null && selected != null)
                {
                    SceneAudioClip clip = editor.AddAudioClip(selected);
                    if (clip != null && !string.IsNullOrEmpty(_preview.RelativePath) && EditorIcons.IsAudioPath(_preview.RelativePath))
                    {
                        clip.Resource = _preview.RelativePath;
                    }
                }
            }

            if (ImGui.Selectable(Loc.T("New Animation Clip on Selection")))
            {
                EditorState editor = SpaceWork?.Editor;
                SceneObject selected = editor?.GetSelectedObject();
                if (editor != null && selected != null)
                {
                    editor.AddAnimationClip(selected);
                }
            }

            ImGui.Separator();
            ImGui.TextDisabled(Loc.T("Asset creation options"));
            if (ImGui.Selectable(Loc.T("Refresh")))
            {
                _embeddedDirty = true;
                SpaceWork?.Editor?.SetStatus(Loc.T("Assets refreshed"));
            }

            ImGui.Separator();
            if (ImGui.Selectable(Loc.T("Import Package...")))
            {
                AssetPackageDialogs.OpenImport(SpaceWork);
            }

            if (ImGui.Selectable(Loc.T("Export Package...")))
            {
                AssetPackageDialogs.OpenExport(SpaceWork);
            }
        }

        /// <summary>
        ///     Renders the search bar.
        /// </summary>
        internal void RenderSearchBar()
        {
            float width = MathF.Max(96f, ImGui.GetContentRegionAvail().X - 30f);
            ImGui.SetNextItemWidth(width);
            if (_searchBuffer.InputText("##SearchBar", 128))
            {
                searchText = _searchBuffer.Text.Trim();
                InvalidateSearchCache();
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.BeginTooltip();
                ImGui.TextUnformatted(Loc.T("Search files and folders in the current assets folder"));
                ImGui.EndTooltip();
            }

            if (!string.IsNullOrEmpty(_searchBuffer.Text))
            {
                ImGui.SameLine();
                if (EditorIcons.Button("assetsClearSearch", EditorIconKind.Clear, Loc.T("Clear search"), false, true, 22f))
                {
                    _searchBuffer.Write(string.Empty);
                    searchText = string.Empty;
                    InvalidateSearchCache();
                }
            }
            else
            {
                ImGui.SameLine();
                EditorIcons.Draw(ImGui.GetWindowDrawList(), EditorIconKind.Search,
                    new Vector2F(ImGui.GetCursorScreenPos().X + 4f, ImGui.GetCursorScreenPos().Y + 3f),
                    new Vector2F(ImGui.GetCursorScreenPos().X + 21f, ImGui.GetCursorScreenPos().Y + 20f),
                    ImGui.GetColorU32(EditorTheme.TextMuted));
            }
        }

        /// <summary>
        /// Renders the main columns using the specified project root
        /// </summary>
        /// <param name="projectRoot">The project root</param>
        /// <param name="embeddedMode">The embedded mode</param>
        private void RenderMainColumns(string projectRoot, bool embeddedMode)
        {
            float totalWidth = MathF.Max(320f, ImGui.GetContentRegionAvail().X);
            ImGui.Columns(2, "AssetsColumns", false);
            if (IsDefaultSize || MathF.Abs(_lastLayoutWidth - totalWidth) > 0.5f)
            {
                float folderWidth = Math.Clamp(totalWidth * 0.25f, 160f, 260f);
                float filesWidth = MathF.Max(200f, totalWidth - folderWidth - 10f);
                ImGui.SetColumnWidth(0, folderWidth);
                ImGui.SetColumnWidth(1, filesWidth);
                _lastLayoutWidth = totalWidth;
            }

            RenderFoldersPanel(projectRoot, embeddedMode);
            ImGui.NextColumn();
            RenderFilesColumn(projectRoot, embeddedMode);
            ImGui.Columns(1);
        }

        /// <summary>
        /// Renders the folders panel using the specified project root
        /// </summary>
        /// <param name="projectRoot">The project root</param>
        /// <param name="embeddedMode">The embedded mode</param>
        private void RenderFoldersPanel(string projectRoot, bool embeddedMode)
        {
            bool open = ImGui.BeginChild("FoldersRegion", ImGui.GetContentRegionAvail(), true, ImGuiWindowFlags.HorizontalScrollbar);
            if (open)
            {
                ImGui.TextDisabled(Loc.T("PROJECT ASSETS"));
                ImGui.Separator();
                string activeFolder = GetRelativeFolder();
                RenderFolderRow(string.Empty, Loc.T("Assets"), 0, activeFolder.Length == 0);
                List<FolderNode> nodes = BuildFolderNodes(projectRoot, embeddedMode);
                for (int i = 0; i < nodes.Count; i++)
                {
                    FolderNode node = nodes[i];
                    RenderFolderRow(node.RelativePath, node.Name, node.Depth, string.Equals(node.RelativePath, activeFolder, StringComparison.OrdinalIgnoreCase));
                }
            }

            ImGui.EndChild();
        }

        /// <summary>
        /// Renders the folder row using the specified relative path
        /// </summary>
        /// <param name="relativePath">The relative path</param>
        /// <param name="name">The name</param>
        /// <param name="depth">The depth</param>
        /// <param name="selected">The selected</param>
        private void RenderFolderRow(string relativePath, string name, int depth, bool selected)
        {
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + (depth * 12f));
            float width = MathF.Max(72f, ImGui.GetContentRegionAvail().X - 2f);
            string rowId = relativePath.Length == 0 ? "assets_root_folder" : "assets_folder_" + relativePath;
            bool clicked = ImGui.InvisibleButton("##folderRow_" + rowId, new Vector2F(width, 22f));
            Vector2F min = ImGui.GetItemRectMin();
            Vector2F max = ImGui.GetItemRectMax();
            bool hovered = ImGui.IsItemHovered();
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            if (selected)
            {
                drawList.AddRectFilled(min, max, ImGui.GetColorU32(EditorTheme.Selection), 3f);
            }
            else if (hovered)
            {
                drawList.AddRectFilled(min, max, ImGui.GetColorU32(EditorTheme.SurfaceHover), 3f);
            }

            uint iconColor = ImGui.GetColorU32(selected ? EditorTheme.TextPrimary : EditorTheme.TextSecondary);
            EditorIcons.Draw(drawList, selected ? EditorIconKind.FolderOpen : EditorIconKind.Folder,
                new Vector2F(min.X + 3f, min.Y + 2f), new Vector2F(min.X + 19f, min.Y + 20f), iconColor);
            EditorUi.DrawTextEllipsized(drawList, name, new Vector2F(min.X + 24f, min.Y + 3f), MathF.Max(10f, width - 28f), iconColor);
            if (clicked)
            {
                SetCurrentFolder(relativePath);
            }
        }

        /// <summary>
        /// Builds the folder nodes using the specified project root
        /// </summary>
        /// <param name="projectRoot">The project root</param>
        /// <param name="embeddedMode">The embedded mode</param>
        /// <returns>The nodes</returns>
        private List<FolderNode> BuildFolderNodes(string projectRoot, bool embeddedMode)
        {
            List<FolderNode> nodes = new List<FolderNode>();
            if (embeddedMode)
            {
                EnsureEmbeddedEntries();
                HashSet<string> directories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < _embeddedEntries.Count; i++)
                {
                    string entry = _embeddedEntries[i];
                    int slash = entry.LastIndexOf('/');
                    while (slash > 0)
                    {
                        string directory = entry.Substring(0, slash);
                        if (directories.Add(directory))
                        {
                            int depth = 1;
                            for (int c = 0; c < directory.Length; c++)
                            {
                                if (directory[c] == '/')
                                {
                                    depth++;
                                }
                            }

                            nodes.Add(new FolderNode(directory, Path.GetFileName(directory), depth));
                        }

                        slash = directory.LastIndexOf('/');
                    }
                }
            }
            else if (BrowserLocalFileSystem.Current.CanUseFiles)
            {
                AppendBrowserLocalFolders(nodes);
            }
            else
            {
                string root = Path.Combine(projectRoot ?? string.Empty, "Assets");
                AppendRealFolders(root, string.Empty, 1, nodes, 0);
            }

            nodes.Sort((left, right) => string.Compare(left.RelativePath, right.RelativePath, StringComparison.OrdinalIgnoreCase));
            return nodes;
        }

        /// <summary>
        /// Appends the browser local folders using the specified nodes
        /// </summary>
        /// <param name="nodes">The nodes</param>
        private static void AppendBrowserLocalFolders(List<FolderNode> nodes)
        {
            HashSet<string> directories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            IReadOnlyList<BrowserLocalFileInfo> files = BrowserLocalFileSystem.ListFiles();
            const string assetsPrefix = "Assets/";
            for (int i = 0; i < files.Count; i++)
            {
                string path = files[i].RelativePath;
                if (!path.StartsWith(assetsPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string relative = path.Substring(assetsPrefix.Length);
                int slash = relative.LastIndexOf('/');
                while (slash > 0)
                {
                    string directory = relative.Substring(0, slash);
                    if (directories.Add(directory))
                    {
                        int depth = 1;
                        for (int c = 0; c < directory.Length; c++)
                        {
                            if (directory[c] == '/')
                            {
                                depth++;
                            }
                        }

                        nodes.Add(new FolderNode(directory, Path.GetFileName(directory), depth));
                    }

                    slash = directory.LastIndexOf('/');
                }
            }
        }

        /// <summary>
        /// Gets the browser local items using the specified relative folder
        /// </summary>
        /// <param name="relativeFolder">The relative folder</param>
        /// <param name="directories">The directories</param>
        /// <returns>The items</returns>
        private List<AssetItem> GetBrowserLocalItems(string relativeFolder, bool directories)
        {
            List<AssetItem> items = new List<AssetItem>();
            string prefix = relativeFolder.Length == 0 ? "Assets/" : "Assets/" + relativeFolder + "/";
            IReadOnlyList<BrowserLocalFileInfo> files = BrowserLocalFileSystem.ListFiles();
            HashSet<string> seenFolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < files.Count; i++)
            {
                BrowserLocalFileInfo file = files[i];
                if (!file.RelativePath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string remainder = file.RelativePath.Substring(prefix.Length);
                if (remainder.Length == 0)
                {
                    continue;
                }

                int slash = remainder.IndexOf('/');
                if (directories)
                {
                    if (slash > 0)
                    {
                        string folderName = remainder.Substring(0, slash);
                        if (seenFolders.Add(folderName))
                        {
                            string relative = relativeFolder.Length == 0 ? folderName : relativeFolder + "/" + folderName;
                            items.Add(new AssetItem
                            {
                                Key = "local-dir:" + relative,
                                Name = folderName,
                                RelativePath = relative,
                                IsDirectory = true,
                                Embedded = false
                            });
                        }
                    }
                }
                else if (slash < 0)
                {
                    string name = remainder;
                    if (IsIgnoredAssetFileName(name))
                    {
                        continue;
                    }

                    string relative = relativeFolder.Length == 0 ? name : relativeFolder + "/" + name;
                    items.Add(new AssetItem
                    {
                        Key = "Assets/" + relative,
                        Name = name,
                        RelativePath = relative,
                        IsDirectory = false,
                        Size = file.Size,
                        Embedded = false
                    });
                }
            }

            items.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase));
            return items;
        }

        /// <summary>
        /// Appends the real folders using the specified absolute directory
        /// </summary>
        /// <param name="absoluteDirectory">The absolute directory</param>
        /// <param name="relativePrefix">The relative prefix</param>
        /// <param name="depth">The depth</param>
        /// <param name="nodes">The nodes</param>
        /// <param name="recursion">The recursion</param>
        private static void AppendRealFolders(string absoluteDirectory, string relativePrefix, int depth, List<FolderNode> nodes, int recursion)
        {
            if (recursion > 12 || nodes.Count > 400)
            {
                return;
            }

            try
            {
                if (!Directory.Exists(absoluteDirectory))
                {
                    return;
                }

                string[] children = Directory.GetDirectories(absoluteDirectory);
                Array.Sort(children, StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < children.Length; i++)
                {
                    string name = Path.GetFileName(children[i]);
                    string relative = relativePrefix.Length == 0 ? name : relativePrefix + "/" + name;
                    nodes.Add(new FolderNode(relative, name, depth));
                    AppendRealFolders(children[i], relative, depth + 1, nodes, recursion + 1);
                }
            }
            catch
            {
                // Directory unavailable or unreadable.
            }
        }

        /// <summary>
        /// Renders the files column using the specified project root
        /// </summary>
        /// <param name="projectRoot">The project root</param>
        /// <param name="embeddedMode">The embedded mode</param>
        private void RenderFilesColumn(string projectRoot, bool embeddedMode)
        {
            RenderPathOfFolder();
            ImGui.Separator();

            float footerSpace = string.IsNullOrEmpty(_selectedFile) ? 24f : 42f;
            float filesHeight = MathF.Max(80f, ImGui.GetContentRegionAvail().Y - footerSpace);
            bool childOpen = ImGui.BeginChild("FilesAndFoldersRegion", new Vector2F(0f, filesHeight), true, ImGuiWindowFlags.HorizontalScrollbar);
            if (childOpen)
            {
                if (!string.IsNullOrWhiteSpace(searchText))
                {
                    List<AssetItem> searchResults = CollectSearchItems(searchText, projectRoot, embeddedMode);
                    RenderSearchResults(searchResults);
                }
                else
                {
                    List<AssetItem> folders = GetItems(GetRelativeFolder(), projectRoot, embeddedMode, true);
                    List<AssetItem> files = GetItems(GetRelativeFolder(), projectRoot, embeddedMode, false);
                    if (folders.Count == 0 && files.Count == 0)
                    {
                        ImGui.Spacing();
                        ImGui.TextDisabled(Loc.T("No assets found in this folder."));
                    }
                    else if (_listView)
                    {
                        RenderListView(folders, files);
                    }
                    else
                    {
                        RenderGridView(folders, files);
                    }
                }
            }

            ImGui.EndChild();

            if (!string.IsNullOrEmpty(_selectedFile))
            {
                string relative = GetRelativeAssetPath(_selectedFile, embeddedMode);
                long size = GetSelectedSize(projectRoot, embeddedMode);
                ImGui.TextDisabled(size > 0 ? $"{relative}  ·  {FormatFileSize(size)}" : relative);
            }
            else if (string.IsNullOrEmpty(_selectedDirectory))
            {
                ImGui.TextDisabled(_listView ? Loc.T("List view") : Loc.T("Grid view"));
            }
            else
            {
                ImGui.TextDisabled(Loc.F("Folder: {0}", _selectedDirectory));
            }
        }

        /// <summary>Clears cached recursive asset search results.</summary>
        private void InvalidateSearchCache()
        {
            _searchCacheKey = string.Empty;
            _searchCache.Clear();
        }

        /// <summary>Clears the active asset search query and its cached results.</summary>
        private void ClearSearch()
        {
            _searchBuffer.Write(string.Empty);
            searchText = string.Empty;
            InvalidateSearchCache();
        }

        /// <summary>
        ///     Recursively searches every folder under Assets for files and folders matching all
        ///     whitespace-separated query tokens. Cached by query, project root and browser revision.
        /// </summary>
        private List<AssetItem> CollectSearchItems(string query, string projectRoot, bool embeddedMode)
        {
            string normalizedQuery = (query ?? string.Empty).Trim();
            if (normalizedQuery.Length == 0)
            {
                return new List<AssetItem>();
            }

            string cacheKey = (projectRoot ?? string.Empty) + "|" + (embeddedMode ? "1" : "0") + "|" +
                              BrowserLocalFileSystem.Current.Revision.ToString(CultureInfo.InvariantCulture) + "|" +
                              normalizedQuery;
            if (string.Equals(_searchCacheKey, cacheKey, StringComparison.Ordinal))
            {
                return _searchCache;
            }

            _searchCacheKey = cacheKey;
            _searchCache.Clear();
            string[] tokens = normalizedQuery.Split(new[] {' ', '\t'}, StringSplitOptions.RemoveEmptyEntries);
            HashSet<string> visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            CollectSearchItemsInFolder(string.Empty, 0, tokens, projectRoot, embeddedMode, visited);
            _searchCache.Sort((left, right) =>
            {
                if (left.IsDirectory != right.IsDirectory)
                {
                    return left.IsDirectory ? -1 : 1;
                }

                return string.Compare(left.RelativePath, right.RelativePath, StringComparison.OrdinalIgnoreCase);
            });
            return _searchCache;
        }

        /// <summary>Recursively walks one assets folder and collects matching search options.</summary>
        private void CollectSearchItemsInFolder(string folder, int depth, string[] tokens, string projectRoot,
            bool embeddedMode, HashSet<string> visited)
        {
            if (depth > 32 || _searchCache.Count >= 500 || !visited.Add(folder))
            {
                return;
            }

            List<AssetItem> files = GetItems(folder, projectRoot, embeddedMode, false);
            for (int i = 0; i < files.Count && _searchCache.Count < 500; i++)
            {
                if (MatchesAssetSearch(files[i], tokens))
                {
                    _searchCache.Add(files[i]);
                }
            }

            List<AssetItem> folders = GetItems(folder, projectRoot, embeddedMode, true);
            for (int i = 0; i < folders.Count && _searchCache.Count < 500; i++)
            {
                AssetItem child = folders[i];
                if (MatchesAssetSearch(child, tokens))
                {
                    _searchCache.Add(child);
                }

                CollectSearchItemsInFolder(child.RelativePath, depth + 1, tokens, projectRoot, embeddedMode, visited);
            }
        }

        /// <summary>Returns whether a file or folder matches every search token in its name or path.</summary>
        private static bool MatchesAssetSearch(AssetItem item, string[] tokens)
        {
            string haystack = (item.Name ?? string.Empty) + " " + (item.RelativePath ?? string.Empty);
            for (int i = 0; i < tokens.Length; i++)
            {
                if (haystack.IndexOf(tokens[i], StringComparison.OrdinalIgnoreCase) < 0)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Renders global search results with full paths and click-to-locate navigation.</summary>
        private void RenderSearchResults(List<AssetItem> results)
        {
            if (results.Count == 0)
            {
                ImGui.Spacing();
                ImGui.TextDisabled(Loc.F("No assets match \"{0}\".", searchText));
                return;
            }

            ImGui.TextDisabled(Loc.F("{0} results across all folders", results.Count));
            ImGui.Separator();
            float width = MathF.Max(120f, ImGui.GetContentRegionAvail().X);
            const float rowHeight = 40f;
            for (int i = 0; i < results.Count; i++)
            {
                AssetItem item = results[i];
                Vector2F rowStart = ImGui.GetCursorScreenPos();
                bool clicked = ImGui.InvisibleButton("##assetSearchResult" + i, new Vector2F(width, rowHeight));
                bool hovered = ImGui.IsItemHovered();
                Vector2F rowEnd = new Vector2F(rowStart.X + width, rowStart.Y + rowHeight);
                ImDrawListPtr drawList = ImGui.GetWindowDrawList();
                if (hovered)
                {
                    drawList.AddRectFilled(rowStart, rowEnd, ImGui.GetColorU32(EditorTheme.SurfaceHover), 4f);
                }

                EditorIconKind icon = item.IsDirectory ? EditorIconKind.Folder : EditorIcons.ForPath(item.Name);
                EditorIcons.Draw(drawList, icon, new Vector2F(rowStart.X + 8f, rowStart.Y + 10f),
                    new Vector2F(rowStart.X + 28f, rowStart.Y + 30f), ImGui.GetColorU32(EditorIcons.ColorFor(icon)));
                string detail = item.IsDirectory
                    ? Loc.T("Folder")
                    : EditorIcons.DescribeAssetType(item.Name) +
                      (item.Size > 0 ? "  ·  " + FormatFileSize(item.Size) : string.Empty);
                float detailWidth = EditorUi.MeasureText(detail).X;
                float textWidth = MathF.Max(40f, width - detailWidth - 56f);
                EditorUi.DrawTextEllipsized(drawList, item.Name, new Vector2F(rowStart.X + 34f, rowStart.Y + 4f),
                    textWidth, ImGui.GetColorU32(hovered ? EditorTheme.TextPrimary : EditorTheme.TextSecondary));
                string location = item.IsDirectory
                    ? "Assets/" + item.RelativePath + "/"
                    : "Assets/" + item.RelativePath;
                EditorUi.DrawTextEllipsized(drawList, location, new Vector2F(rowStart.X + 34f, rowStart.Y + 21f),
                    MathF.Max(40f, width - 46f), ImGui.GetColorU32(EditorTheme.TextMuted));
                drawList.AddText(new Vector2F(rowEnd.X - detailWidth - 8f, rowStart.Y + 11f),
                    ImGui.GetColorU32(EditorTheme.TextMuted), detail);
                if (hovered)
                {
                    ImGui.SetTooltip(Loc.T("Click to open this location"));
                }

                if (clicked)
                {
                    ActivateSearchItem(item);
                    break;
                }
            }
        }

        /// <summary>
        ///     Navigates from a global search result to its folder and selects/reveals a file result.
        /// </summary>
        private void ActivateSearchItem(AssetItem item)
        {
            if (item == null)
            {
                return;
            }

            string relative = (item.RelativePath ?? string.Empty).Replace('\\', '/').TrimStart('/');
            if (item.IsDirectory)
            {
                ClearSearch();
                SetCurrentFolder(relative);
                SpaceWork?.Editor?.SetStatus(Loc.F("Folder: {0}", relative));
                return;
            }

            int slash = relative.LastIndexOf('/');
            string folder = slash >= 0 ? relative.Substring(0, slash) : string.Empty;
            ClearSearch();
            SetCurrentFolder(folder);
            _selectedDirectory = string.Empty;
            _selectedFile = item.Key;
            OpenPreview(item, false, true);
            SpaceWork?.Editor?.SetStatus(Loc.F("Located asset: {0}", relative));
        }

        /// <summary>Returns matching asset paths across all folders for tests.</summary>
        internal List<string> GetSearchResultPathsForTests(string query, string projectRoot)
        {
            searchText = query ?? string.Empty;
            bool embeddedMode = IsEmbeddedMode(projectRoot);
            List<AssetItem> results = CollectSearchItems(searchText, projectRoot, embeddedMode);
            List<string> paths = new List<string>();
            for (int i = 0; i < results.Count; i++)
            {
                paths.Add(results[i].RelativePath);
            }

            return paths;
        }

        /// <summary>Clicks a global search result by relative path for tests.</summary>
        internal bool ActivateSearchResultForTests(string query, string projectRoot, string relativePath)
        {
            searchText = query ?? string.Empty;
            bool embeddedMode = IsEmbeddedMode(projectRoot);
            List<AssetItem> results = CollectSearchItems(searchText, projectRoot, embeddedMode);
            for (int i = 0; i < results.Count; i++)
            {
                if (string.Equals(results[i].RelativePath, relativePath, StringComparison.OrdinalIgnoreCase))
                {
                    ActivateSearchItem(results[i]);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Renders the grid view using the specified folders
        /// </summary>
        /// <param name="folders">The folders</param>
        /// <param name="files">The files</param>
        private void RenderGridView(List<AssetItem> folders, List<AssetItem> files)
        {
            float availWidth = MathF.Max(120f, ImGui.GetContentRegionAvail().X);
            const float tileWidth = 96f;
            const float tileHeight = 70f;
            int columns = Math.Max(1, (int) (availWidth / (tileWidth + 12f)));
            if (ImGui.BeginTable("FilesAndFoldersTable", columns, ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.PadOuterX))
            {
                for (int i = 0; i < folders.Count; i++)
                {
                    RenderAssetTile(folders[i], i, new Vector2F(tileWidth, tileHeight));
                }

                for (int i = 0; i < files.Count; i++)
                {
                    RenderAssetTile(files[i], folders.Count + i, new Vector2F(tileWidth, tileHeight));
                }

                ImGui.EndTable();
            }
        }

        /// <summary>
        /// Renders the asset tile using the specified item
        /// </summary>
        /// <param name="item">The item</param>
        /// <param name="index">The index</param>
        /// <param name="tileSize">The tile size</param>
        private void RenderAssetTile(AssetItem item, int index, Vector2F tileSize)
        {
            ImGui.TableNextColumn();
            string tileId = item.Key + "#" + index.ToString(CultureInfo.InvariantCulture);
            bool selected = item.IsDirectory
                ? string.Equals(item.Key, _selectedDirectory, StringComparison.Ordinal)
                : string.Equals(item.Key, _selectedFile, StringComparison.Ordinal);
            Vector2F itemSize = new Vector2F(tileSize.X, tileSize.Y + 18f);
            bool clicked = ImGui.InvisibleButton("##assetTile_" + tileId, itemSize);
            bool hovered = ImGui.IsItemHovered();
            bool doubleClicked = hovered && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left);
            Vector2F min = ImGui.GetItemRectMin();
            Vector2F max = new Vector2F(min.X + tileSize.X, min.Y + tileSize.Y);
            LastAssetTileCenter = new Vector2F((min.X + max.X) * 0.5f, (min.Y + max.Y) * 0.5f);
            bool dragging = !item.IsDirectory && AssetDragDrop.BeginDragSource(item.RelativePath, item.Name);
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();

            if (selected)
            {
                drawList.AddRectFilled(min, max, ImGui.GetColorU32(EditorTheme.Selection), 5f);
                drawList.AddRect(min, max, ImGui.GetColorU32(EditorTheme.SelectionBorder), 5f);
            }
            else if (hovered)
            {
                drawList.AddRectFilled(min, max, ImGui.GetColorU32(EditorTheme.SurfaceHover), 5f);
                drawList.AddRect(min, max, ImGui.GetColorU32(EditorTheme.BorderStrong), 5f);
            }
            else
            {
                drawList.AddRectFilled(min, max, ImGui.GetColorU32(EditorTheme.PanelAlt), 5f);
                drawList.AddRect(min, max, ImGui.GetColorU32(EditorTheme.Border), 5f);
            }

            EditorIconKind icon = item.IsDirectory ? EditorIconKind.Folder : EditorIcons.ForPath(item.Name);
            Vector2F innerMin = new Vector2F(min.X + 5f, min.Y + 5f);
            Vector2F innerMax = new Vector2F(max.X - 5f, max.Y - 5f);
            bool drewTexture = false;
            if (!item.IsDirectory && EditorIcons.IsImagePath(item.Name))
            {
                IntPtr texture = TextureLibrary.GetOrLoad(item.RelativePath, _lastProjectRoot);
                if (texture != IntPtr.Zero)
                {
                    DrawCheckerboard(drawList, innerMin, innerMax, 7f);
                    FitTexture(drawList, texture, innerMin, innerMax);
                    drewTexture = true;
                }
            }

            if (!drewTexture)
            {
                Vector4F accent = EditorIcons.ColorFor(icon);
                Vector4F background = new Vector4F(accent.X * 0.22f, accent.Y * 0.22f, accent.Z * 0.22f, 0.85f);
                drawList.AddRectFilled(innerMin, innerMax, ImGui.GetColorU32(background), 4f);
                float iconSize = item.IsDirectory ? 42f : 38f;
                Vector2F iconMin = new Vector2F(min.X + ((tileSize.X - iconSize) * 0.5f), min.Y + ((tileSize.Y - iconSize) * 0.5f));
                Vector2F iconMax = new Vector2F(iconMin.X + iconSize, iconMin.Y + iconSize);
                EditorIcons.Draw(drawList, icon, iconMin, iconMax);
                if (icon == EditorIconKind.Video)
                {
                    Vector2F badgeMin = new Vector2F(max.X - 24f, max.Y - 22f);
                    Vector2F badgeMax = new Vector2F(max.X - 7f, max.Y - 7f);
                    drawList.AddCircleFilled(new Vector2F((badgeMin.X + badgeMax.X) * 0.5f, (badgeMin.Y + badgeMax.Y) * 0.5f), 8f,
                        ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.Background, 0.92f)));
                    EditorIcons.Draw(drawList, EditorIconKind.Play, badgeMin, badgeMax,
                        ImGui.GetColorU32(EditorTheme.TextPrimary));
                }
                else if (icon == EditorIconKind.Audio)
                {
                    EditorIcons.Draw(drawList, EditorIconKind.Volume, new Vector2F(max.X - 24f, max.Y - 23f),
                        new Vector2F(max.X - 7f, max.Y - 6f), ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.TextPrimary, 0.9f)));
                }
            }

            string displayName = item.IsDirectory ? item.Name : Path.GetFileNameWithoutExtension(item.Name);
            float labelMax = tileSize.X;
            float labelWidth = MathF.Min(labelMax, EditorUi.MeasureText(displayName).X);
            Vector2F labelPos = new Vector2F(min.X + MathF.Max(0f, (tileSize.X - labelWidth) * 0.5f), max.Y + 4f);
            uint labelColor = ImGui.GetColorU32(selected ? EditorTheme.TextPrimary
                : hovered ? EditorTheme.TextPrimary : EditorTheme.TextSecondary);
            EditorUi.DrawTextEllipsized(drawList, displayName, labelPos, labelMax, labelColor);

            if (hovered && !dragging)
            {
                ImGui.BeginTooltip();
                ImGui.TextUnformatted(item.IsDirectory ? item.Name + "/" : item.Name);
                if (!item.IsDirectory)
                {
                    ImGui.TextDisabled(EditorIcons.DescribeAssetType(item.Name) + (item.Size > 0 ? "  ·  " + FormatFileSize(item.Size) : string.Empty));
                    ImGui.TextDisabled(Loc.T("Drag to the Scene to place"));
                }

                ImGui.EndTooltip();
            }

            if (clicked && !dragging)
            {
                SelectItem(item);
            }

            if (doubleClicked && !dragging)
            {
                ActivateItem(item);
            }
        }

        /// <summary>
        /// Renders the list view using the specified folders
        /// </summary>
        /// <param name="folders">The folders</param>
        /// <param name="files">The files</param>
        private void RenderListView(List<AssetItem> folders, List<AssetItem> files)
        {
            int row = 0;
            for (int i = 0; i < folders.Count; i++, row++)
            {
                RenderListRow(folders[i], row);
            }

            for (int i = 0; i < files.Count; i++, row++)
            {
                RenderListRow(files[i], row);
            }
        }

        /// <summary>
        /// Renders the list row using the specified item
        /// </summary>
        /// <param name="item">The item</param>
        /// <param name="row">The row</param>
        private void RenderListRow(AssetItem item, int row)
        {
            float width = MathF.Max(120f, ImGui.GetContentRegionAvail().X);
            string rowId = item.Key + "#list" + row.ToString(CultureInfo.InvariantCulture);
            bool selected = item.IsDirectory
                ? string.Equals(item.Key, _selectedDirectory, StringComparison.Ordinal)
                : string.Equals(item.Key, _selectedFile, StringComparison.Ordinal);
            bool clicked = ImGui.InvisibleButton("##listRow_" + rowId, new Vector2F(width, 24f));
            bool hovered = ImGui.IsItemHovered();
            bool doubleClicked = hovered && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left);
            Vector2F min = ImGui.GetItemRectMin();
            Vector2F max = ImGui.GetItemRectMax();
            bool dragging = !item.IsDirectory && AssetDragDrop.BeginDragSource(item.RelativePath, item.Name);
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            if (selected)
            {
                drawList.AddRectFilled(min, max, ImGui.GetColorU32(EditorTheme.Selection), 3f);
            }
            else if (hovered)
            {
                drawList.AddRectFilled(min, max, ImGui.GetColorU32(EditorTheme.SurfaceHover), 3f);
            }

            EditorIconKind icon = item.IsDirectory ? EditorIconKind.Folder : EditorIcons.ForPath(item.Name);
            EditorIcons.Draw(drawList, icon, new Vector2F(min.X + 4f, min.Y + 3f), new Vector2F(min.X + 22f, min.Y + 21f));
            string name = item.IsDirectory ? item.Name + "/" : item.Name;
            string sizeText = item.IsDirectory ? Loc.T("folder") : EditorIcons.DescribeAssetType(item.Name);
            float sizeWidth = EditorUi.MeasureText(sizeText).X;
            uint textColor = ImGui.GetColorU32(selected ? EditorTheme.TextPrimary : EditorTheme.TextSecondary);
            EditorUi.DrawTextEllipsized(drawList, name, new Vector2F(min.X + 28f, min.Y + 4f), MathF.Max(20f, width - sizeWidth - 40f), textColor);
            drawList.AddText(new Vector2F(max.X - sizeWidth - 6f, min.Y + 4f), ImGui.GetColorU32(EditorTheme.TextMuted), sizeText);
            if (clicked && !dragging)
            {
                SelectItem(item);
            }

            if (doubleClicked && !dragging)
            {
                ActivateItem(item);
            }
        }

        /// <summary>
        /// Selects the item using the specified item
        /// </summary>
        /// <param name="item">The item</param>
        private void SelectItem(AssetItem item)
        {
            if (item.IsDirectory)
            {
                _selectedDirectory = item.Key;
                ClearSelection();
                return;
            }

            _selectedDirectory = string.Empty;
            bool changed = !string.Equals(_selectedFile, item.Key, StringComparison.Ordinal);
            _selectedFile = item.Key;
            OpenPreview(item, false, changed);
            SpaceWork?.Editor?.SetStatus(Loc.F("Selected asset: {0}", item.RelativePath));
        }

        /// <summary>
        /// Activates the item using the specified item
        /// </summary>
        /// <param name="item">The item</param>
        private void ActivateItem(AssetItem item)
        {
            if (item.IsDirectory)
            {
                SetCurrentFolder(item.RelativePath);
                return;
            }

            _selectedDirectory = string.Empty;
            _selectedFile = item.Key;
            if (ScriptStorage.IsCSharpScriptPath(item.Name))
            {
                string path = item.Embedded ? item.RelativePath : item.Key;
                if (SpaceWork?.ScriptEditorWindow?.OpenFromAssetPath(path) == true)
                {
                    SpaceWork.Editor?.SetStatus("Opened script: " + item.RelativePath);
                }

                return;
            }

            OpenPreview(item, true, true);
            SpaceWork?.Editor?.SetStatus(Loc.F("Preview: {0}", item.RelativePath));
        }

        /// <summary>
        /// Opens the preview using the specified item
        /// </summary>
        /// <param name="item">The item</param>
        /// <param name="autoPlay">The auto play</param>
        /// <param name="forceReload">The force reload</param>
        private void OpenPreview(AssetItem item, bool autoPlay, bool forceReload)
        {
            string key = item.Key;
            int kind = EditorIcons.IsImagePath(item.Name) ? 1 : EditorIcons.IsAudioPath(item.Name) ? 2 : EditorIcons.IsVideoPath(item.Name) ? 3 : 0;
            if (kind == 0)
            {
                _preview.Close();
                _previewKey = string.Empty;
                return;
            }

            bool same = !forceReload && _previewKey == key && _preview.Kind != AssetPreviewKind.None;
            if (same)
            {
                if (autoPlay && _preview.HasTransport)
                {
                    _preview.Play();
                }

                ShowPreviewWindow(_preview.Kind);
                return;
            }

            _previewKey = key;
            string relative = item.RelativePath.Replace('\\', '/').TrimStart('/');
            if (kind == 1)
            {
                _preview.OpenImage(key, relative, _lastProjectRoot);
            }
            else if (kind == 2)
            {
                _preview.OpenAudio(key, item.Key, relative, item.Embedded, autoPlay);
            }
            else
            {
                _preview.OpenVideo(key, item.Key, relative, item.Embedded, autoPlay);
            }

            ShowPreviewWindow(_preview.Kind);
        }

        /// <summary>
        /// Shows the preview window using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        private void ShowPreviewWindow(AssetPreviewKind kind)
        {
            EditorToolWindowManager tools = SpaceWork?.ToolWindows;
            if (tools == null)
            {
                return;
            }

            switch (kind)
            {
                case AssetPreviewKind.Image:
                    tools.ShowAndFocus(EditorToolWindowId.Preview);
                    break;
                case AssetPreviewKind.Audio:
                    tools.ShowAndFocus(EditorToolWindowId.AudioPlayer);
                    break;
                case AssetPreviewKind.Video:
                    tools.ShowAndFocus(EditorToolWindowId.VideoPlayer);
                    break;
            }
        }

        /// <summary>
        ///     Renders the path breadcrumb of the current folder.
        /// </summary>
        internal void RenderPathOfFolder()
        {
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2F(5f, 2f));
            if (ImGui.SmallButton(Loc.T("Assets")))
            {
                SetCurrentFolder(string.Empty);
            }

            string relative = GetRelativeFolder();
            if (!string.IsNullOrEmpty(relative))
            {
                string[] folders = relative.Split(new[] {'/'}, StringSplitOptions.RemoveEmptyEntries);
                string built = string.Empty;
                for (int i = 0; i < folders.Length; i++)
                {
                    ImGui.SameLine();
                    ImGui.TextDisabled("/");
                    ImGui.SameLine();
                    built = built.Length == 0 ? folders[i] : built + "/" + folders[i];
                    if (ImGui.SmallButton(folders[i] + "##crumb" + i))
                    {
                        SetCurrentFolder(built);
                    }
                }
            }

            ImGui.SameLine();
            if (ImGui.GetContentRegionAvail().X > 80f)
            {
                ImGui.TextDisabled(_lastEmbeddedMode ? "  " + Loc.T("Embedded pack") : "  " + Loc.T("Project files"));
            }

            ImGui.PopStyleVar();
        }

        /// <summary>
        /// Renders the selected asset footer
        /// </summary>
        private void RenderSelectedAssetFooter()
        {
            if (string.IsNullOrEmpty(_selectedFile))
            {
                return;
            }

            ImGui.Separator();
            string relative = GetRelativeAssetPath(_selectedFile, _lastEmbeddedMode);
            long size = GetSelectedSize(_lastProjectRoot, _lastEmbeddedMode);
            string metadataLabel = string.Empty;
            if (!_lastEmbeddedMode && EditorAssetImportService.TryReadMetadata(_lastProjectRoot, relative,
                    out AssetMetadata metadata))
            {
                string id = metadata.AssetId ?? string.Empty;
                metadataLabel = "  ·  " + (id.Length > 8 ? id.Substring(0, 8) : id) + " · " + metadata.ImporterId;
            }

            ImGui.TextDisabled((size > 0 ? $"{relative}  ·  {FormatFileSize(size)}" : relative) + metadataLabel);
            ImGui.SameLine();
            ImGui.TextDisabled("  ·  " + Loc.T("Drag to the Scene to place"));
            AssetPreviewController preview = _preview;
            if (preview.Kind == AssetPreviewKind.Audio || preview.Kind == AssetPreviewKind.Video)
            {
                ImGui.SameLine();
                ImGui.TextDisabled("  ·  " + Loc.T("Double-click to play in its dedicated window"));
            }
        }

        /// <summary>Gets the result of the most recent automatic or explicit asset import pass.</summary>
        public EditorAssetImportResult LastAssetImport => _lastAssetImport;

        /// <summary>
        ///     Runs the project asset import pipeline, refreshes browser caches and reports the
        ///     resulting imported/up-to-date/failed counts in the editor status bar.
        /// </summary>
        public EditorAssetImportResult ReimportAssets()
        {
            string projectRoot = SpaceWork?.Project.Path ?? string.Empty;
            EditorAssetImportResult result = RunProjectAssetImport(projectRoot);
            RefreshAssets();
            TextureLibrary.Clear();
            SoftwareSceneRenderer.ClearTextureCache();
            if (!string.IsNullOrWhiteSpace(result.Message))
            {
                SpaceWork?.Editor?.SetStatus(result.Message);
            }
            else if (result.Available)
            {
                SpaceWork?.Editor?.SetStatus(Loc.F("Assets imported: {0} updated, {1} up to date, {2} failed",
                    result.ImportedCount, result.UpToDateCount, result.FailedCount));
            }
            else
            {
                SpaceWork?.Editor?.SetStatus(result.Message);
            }

            return result;
        }

        /// <summary>Runs asset import once per project root when Assets is rendered for a desktop project.</summary>
        private void EnsureProjectAssetsImported(string projectRoot, bool embeddedMode)
        {
            if (embeddedMode || BrowserLocalFileSystem.Current.CanUseFiles || OperatingSystem.IsBrowser() ||
                string.IsNullOrWhiteSpace(projectRoot) || projectRoot.StartsWith("/alis/", StringComparison.Ordinal))
            {
                return;
            }

            if (string.Equals(_assetImportRoot, projectRoot, StringComparison.Ordinal))
            {
                return;
            }

            _assetImportRoot = projectRoot;
            RunProjectAssetImport(projectRoot);
        }

        /// <summary>Runs the import pipeline and stores the aggregate result.</summary>
        private EditorAssetImportResult RunProjectAssetImport(string projectRoot)
        {
            EditorAssetImportService service = new EditorAssetImportService(projectRoot);
            EditorAssetImportResult result = service.ImportAll();
            _lastAssetImport = result;
            if (result.HasChanges || result.FailedCount > 0)
            {
                InvalidateSearchCache();
                _embeddedDirty = true;
            }

            return result;
        }

        /// <summary>
        /// Creates the new folder
        /// </summary>
        private void CreateNewFolder()
        {
            InvalidateSearchCache();
            if (BrowserLocalFileSystem.Current.CanUseFiles)
            {

                string relativeFolder = GetRelativeFolder();
                string basePath = relativeFolder.Length == 0 ? "Assets" : "Assets/" + relativeFolder;
                HashSet<string> used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                IReadOnlyList<BrowserLocalFileInfo> files = BrowserLocalFileSystem.ListFiles();
                for (int i = 0; i < files.Count; i++)
                {
                    string path = files[i].RelativePath;
                    int slash = path.LastIndexOf('/');
                    if (slash > 0)
                    {
                        used.Add(path.Substring(0, slash));
                    }
                }

                string candidate = basePath + "/NewFolder";
                int suffix = 1;
                while (used.Contains(candidate))
                {
                    candidate = basePath + "/NewFolder (" + suffix.ToString(CultureInfo.InvariantCulture) + ")";
                    suffix++;
                }

                if (BrowserLocalFileSystem.CreateDirectory(candidate))
                {
                    SpaceWork?.Editor?.SetStatus(Loc.F("Created folder: {0}", Path.GetFileName(candidate)));
                }
                else
                {
                    SpaceWork?.Editor?.SetStatus(Loc.T("Create folder failed."));
                }

                return;
            }

            if (OperatingSystem.IsBrowser() || _lastEmbeddedMode)
            {
                SpaceWork?.Editor?.SetStatus(Loc.T("Open and grant permission to a local project folder first."));
                return;
            }

            try
            {
                string parent = Path.Combine(SpaceWork.Project.Path, "Assets", GetRelativeFolder().Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(parent);
                string candidate = Path.Combine(parent, "NewFolder");
                int suffix = 1;
                while (Directory.Exists(candidate))
                {
                    candidate = Path.Combine(parent, $"NewFolder ({suffix++})");
                }

                Directory.CreateDirectory(candidate);
                SpaceWork?.Editor?.SetStatus(Loc.F("Created folder: {0}", Path.GetFileName(candidate)));
            }
            catch (Exception exception)
            {
                SpaceWork?.Editor?.SetStatus(Loc.F("Create folder failed: {0}", exception.Message));
            }
        }

        /// <summary>
        /// Goes the up folder
        /// </summary>
        private void GoUpFolder()
        {
            string relative = GetRelativeFolder();
            if (relative.Length == 0)
            {
                return;
            }

            int slash = relative.LastIndexOf('/');
            SetCurrentFolder(slash >= 0 ? relative.Substring(0, slash) : string.Empty);
        }

        /// <summary>
        /// Sets the current folder using the specified relative
        /// </summary>
        /// <param name="relative">The relative</param>
        private void SetCurrentFolder(string relative)
        {
            string normalized = (relative ?? string.Empty).Replace('\\', '/').Trim('/');
            currentPath = normalized.Length == 0
                ? $"{Path.DirectorySeparatorChar}Assets"
                : $"{Path.DirectorySeparatorChar}Assets/{normalized}";
            _selectedDirectory = string.Empty;
            ClearSelection();
        }

        /// <summary>
        /// Clears the selection
        /// </summary>
        private void ClearSelection()
        {
            _selectedFile = string.Empty;
            if (_preview.Kind != AssetPreviewKind.None)
            {
                _preview.Close();
            }

            _previewKey = string.Empty;
        }

        /// <summary>
        /// Gets the relative folder
        /// </summary>
        /// <returns>The trimmed</returns>
        private string GetRelativeFolder()
        {
            string trimmed = (currentPath ?? string.Empty).Replace('\\', '/').Trim('/');
            if (trimmed.Equals("Assets", StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }

            if (trimmed.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
            {
                return trimmed.Substring(7);
            }

            return trimmed;
        }

        /// <summary>
        /// Ises the embedded mode using the specified project root
        /// </summary>
        /// <param name="projectRoot">The project root</param>
        /// <returns>The bool</returns>
        private static bool IsEmbeddedMode(string projectRoot)
        {
            if (OperatingSystem.IsBrowser())
            {
                return !BrowserLocalFileSystem.Current.CanUseFiles;
            }

            try
            {
                return string.IsNullOrEmpty(projectRoot) || !Directory.Exists(Path.Combine(projectRoot, "Assets"));
            }
            catch
            {
                return true;
            }
        }

        /// <summary>
        /// Ensures the embedded entries
        /// </summary>
        private void EnsureEmbeddedEntries()
        {
            if (!_embeddedDirty)
            {
                return;
            }

            _embeddedDirty = false;
            _embeddedEntries.Clear();
            try
            {
                string[] names = AssetRegistry.GetResourceNames();
                for (int i = 0; i < names.Length; i++)
                {
                    if (!string.IsNullOrWhiteSpace(names[i]))
                    {
                        _embeddedEntries.Add(names[i].Replace('\\', '/'));
                    }
                }
            }
            catch
            {
                // No embedded asset archive registered.
            }
        }

        /// <summary>
        /// Gets the items using the specified relative folder
        /// </summary>
        /// <param name="relativeFolder">The relative folder</param>
        /// <param name="projectRoot">The project root</param>
        /// <param name="embeddedMode">The embedded mode</param>
        /// <param name="directories">The directories</param>
        /// <returns>The items</returns>
        private List<AssetItem> GetItems(string relativeFolder, string projectRoot, bool embeddedMode, bool directories)
        {
            List<AssetItem> items = new List<AssetItem>();
            if (!embeddedMode && BrowserLocalFileSystem.Current.CanUseFiles)
            {
                return GetBrowserLocalItems(relativeFolder, directories);
            }

            if (embeddedMode)
            {
                EnsureEmbeddedEntries();
                string prefix = relativeFolder.Length == 0 ? string.Empty : relativeFolder + "/";
                HashSet<string> seenFolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < _embeddedEntries.Count; i++)
                {
                    string entry = _embeddedEntries[i];
                    if (!entry.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string remainder = entry.Substring(prefix.Length);
                    int slash = remainder.IndexOf('/');
                    if (directories)
                    {
                        if (slash > 0)
                        {
                            string folderName = remainder.Substring(0, slash);
                            if (seenFolders.Add(folderName))
                            {
                                string folderRelative = prefix + folderName;
                                items.Add(new AssetItem
                                {
                                    Key = "embedded-dir:" + folderRelative,
                                    Name = folderName,
                                    RelativePath = folderRelative,
                                    IsDirectory = true,
                                    Embedded = true
                                });
                            }
                        }
                    }
                    else if (slash < 0 && remainder.Length > 0)
                    {
                        long size = 0;
                        try
                        {
                            size = AssetRegistry.GetResourceLength(entry);
                        }
                        catch
                        {
                            // Size is optional metadata.
                        }

                        items.Add(new AssetItem
                        {
                            Key = entry,
                            Name = Path.GetFileName(entry),
                            RelativePath = entry,
                            IsDirectory = false,
                            Size = size,
                            Embedded = true
                        });
                    }
                }
            }
            else
            {
                try
                {
                    string baseDirectory = Path.Combine(projectRoot ?? string.Empty, "Assets");
                    string absolute = relativeFolder.Length == 0
                        ? baseDirectory
                        : Path.Combine(baseDirectory, relativeFolder.Replace('/', Path.DirectorySeparatorChar));
                    if (Directory.Exists(absolute))
                    {
                        if (directories)
                        {
                            string[] children = Directory.GetDirectories(absolute);
                            Array.Sort(children, StringComparer.OrdinalIgnoreCase);
                            for (int i = 0; i < children.Length; i++)
                            {
                                string name = Path.GetFileName(children[i]);
                                string relative = relativeFolder.Length == 0 ? name : relativeFolder + "/" + name;
                                items.Add(new AssetItem
                                {
                                    Key = children[i],
                                    Name = name,
                                    RelativePath = relative,
                                    IsDirectory = true,
                                    Embedded = false
                                });
                            }
                        }
                        else
                        {
                            string[] children = Directory.GetFiles(absolute);
                            Array.Sort(children, StringComparer.OrdinalIgnoreCase);
                            for (int i = 0; i < children.Length; i++)
                            {
                                string name = Path.GetFileName(children[i]);
                                if (IsIgnoredAssetFileName(name))
                                {
                                    continue;
                                }

                                string relative = relativeFolder.Length == 0 ? name : relativeFolder + "/" + name;
                                long size = 0;
                                try
                                {
                                    size = new FileInfo(children[i]).Length;
                                }
                                catch
                                {
                                    // Size is optional metadata.
                                }

                                items.Add(new AssetItem
                                {
                                    Key = children[i],
                                    Name = name,
                                    RelativePath = relative,
                                    IsDirectory = false,
                                    Size = size,
                                    Embedded = false
                                });
                            }
                        }
                    }
                }
                catch
                {
                    // The project asset folder is unavailable.
                }
            }

            items.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase));
            return items;
        }

        /// <summary>
        /// Gets the relative asset path using the specified file
        /// </summary>
        /// <param name="file">The file</param>
        /// <param name="embeddedMode">The embedded mode</param>
        /// <returns>The string</returns>
        private string GetRelativeAssetPath(string file, bool embeddedMode)
        {
            if (BrowserLocalFileSystem.Current.CanUseFiles)
            {
                string localPath = (file ?? string.Empty).Replace('\\', '/').TrimStart('/');
                return localPath.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase)
                    ? localPath.Substring("Assets/".Length)
                    : localPath;
            }

            if (embeddedMode || _lastEmbeddedMode)
            {
                return (file ?? string.Empty).Replace('\\', '/').TrimStart('/');
            }

            string root = Path.Combine(SpaceWork?.Project.Path ?? string.Empty, "Assets");
            string normalizedRoot = root.Replace('\\', '/').TrimEnd('/');
            string normalizedFile = (file ?? string.Empty).Replace('\\', '/');
            if (normalizedFile.StartsWith(normalizedRoot + "/", StringComparison.OrdinalIgnoreCase))
            {
                return normalizedFile.Substring(normalizedRoot.Length + 1);
            }

            return Path.GetFileName(normalizedFile);
        }

        /// <summary>
        /// Gets the selected size using the specified project root
        /// </summary>
        /// <param name="projectRoot">The project root</param>
        /// <param name="embeddedMode">The embedded mode</param>
        /// <returns>The long</returns>
        private long GetSelectedSize(string projectRoot, bool embeddedMode)
        {
            if (string.IsNullOrEmpty(_selectedFile))
            {
                return 0;
            }

            try
            {
                if (!embeddedMode && BrowserLocalFileSystem.Current.CanUseFiles)
                {
                    return BrowserLocalFileSystem.GetFileSize(_selectedFile);
                }

                if (embeddedMode)
                {
                    return AssetRegistry.GetResourceLength(_selectedFile);
                }

                return File.Exists(_selectedFile) ? new FileInfo(_selectedFile).Length : 0;
            }
            catch
            {
                return 0;
            }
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
                return bytes + " B";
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
        /// Draws the checkerboard using the specified draw list
        /// </summary>
        /// <param name="drawList">The draw list</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <param name="cellSize">The cell size</param>
        /// <param name="dark">The dark</param>
        private static void DrawCheckerboard(ImDrawListPtr drawList, Vector2F min, Vector2F max, float cellSize, bool dark = false)
        {
            uint colorA = ImGui.GetColorU32(dark ? EditorTheme.Background : EditorTheme.PanelAlt);
            uint colorB = ImGui.GetColorU32(dark ? EditorTheme.Panel : EditorTheme.SurfaceHover);
            float width = max.X - min.X;
            float height = max.Y - min.Y;
            int cols = Math.Max(1, (int) MathF.Ceiling(width / cellSize));
            int rows = Math.Max(1, (int) MathF.Ceiling(height / cellSize));
            drawList.PushClipRect(min, max, true);
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < cols; x++)
                {
                    Vector2F cellMin = new Vector2F(min.X + (x * cellSize), min.Y + (y * cellSize));
                    Vector2F cellMax = new Vector2F(MathF.Min(max.X, cellMin.X + cellSize), MathF.Min(max.Y, cellMin.Y + cellSize));
                    drawList.AddRectFilled(cellMin, cellMax, ((x + y) & 1) == 0 ? colorA : colorB);
                }
            }

            drawList.PopClipRect();
        }

        /// <summary>
        /// Fits the texture using the specified draw list
        /// </summary>
        /// <param name="drawList">The draw list</param>
        /// <param name="texture">The texture</param>
        /// <param name="boxMin">The box min</param>
        /// <param name="boxMax">The box max</param>
        private static void FitTexture(ImDrawListPtr drawList, IntPtr texture, Vector2F boxMin, Vector2F boxMax)
        {
            float boxWidth = MathF.Max(1f, boxMax.X - boxMin.X);
            float boxHeight = MathF.Max(1f, boxMax.Y - boxMin.Y);
            Vector2F center = new Vector2F((boxMin.X + boxMax.X) * 0.5f, (boxMin.Y + boxMax.Y) * 0.5f);
            Vector2F drawMin = new Vector2F(center.X - (boxWidth * 0.48f), center.Y - (boxHeight * 0.48f));
            Vector2F drawMax = new Vector2F(center.X + (boxWidth * 0.48f), center.Y + (boxHeight * 0.48f));
            AssetPreviewView.DrawPreviewTexture(drawList, texture, drawMin, drawMax);
        }

        /// <summary>
        /// The folder node class
        /// </summary>
        private sealed class FolderNode
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="FolderNode"/> class
            /// </summary>
            /// <param name="relativePath">The relative path</param>
            /// <param name="name">The name</param>
            /// <param name="depth">The depth</param>
            public FolderNode(string relativePath, string name, int depth)
            {
                RelativePath = relativePath;
                Name = name;
                Depth = depth;
            }

            /// <summary>
            /// Gets the value of the relative path
            /// </summary>
            public string RelativePath { get; }
            /// <summary>
            /// Gets the value of the name
            /// </summary>
            public string Name { get; }
            /// <summary>
            /// Gets the value of the depth
            /// </summary>
            public int Depth { get; }
        }

        /// <summary>
        /// The asset item class
        /// </summary>
        private sealed class AssetItem
        {
            /// <summary>
            /// The key
            /// </summary>
            public string Key;
            /// <summary>
            /// The name
            /// </summary>
            public string Name;
            /// <summary>
            /// The relative path
            /// </summary>
            public string RelativePath;
            /// <summary>
            /// The is directory
            /// </summary>
            public bool IsDirectory;
            /// <summary>
            /// The size
            /// </summary>
            public long Size;
            /// <summary>
            /// The embedded
            /// </summary>
            public bool Embedded;
        }
    }
}
