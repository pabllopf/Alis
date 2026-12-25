using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.Core.Aspect.Memory;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Audio;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

namespace Alis.App.Engine.Windows
{
    /// <summary>
    ///     Rider-style assets browser with a vector icon suite, image/sprite previews and an
    ///     integrated audio/video player.
    /// </summary>
    /// <seealso cref="IWindow" />
    public class AssetsWindow : IWindow
    {
        /// <summary>
        ///     The folder open
        /// </summary>
        public static readonly string WindowName = $"{FontAwesome5.FolderOpen} Assets";

        /// <summary>
        ///     The command ptr kept for backwards compatibility with older callers.
        /// </summary>
        internal readonly IntPtr commandPtr;

        /// <summary>
        ///     The ignore patterns
        /// </summary>
        internal readonly string[] ignorePatterns = {"*.meta", "*.tmp", ".DS_Store"};

        /// <summary>
        ///     The directory separator based project asset path.
        /// </summary>
        internal string currentPath = $"{Path.DirectorySeparatorChar}Assets";

        /// <summary>
        ///     The search text
        /// </summary>
        internal string searchText = string.Empty;

        private readonly UiTextBuffer _searchBuffer = new UiTextBuffer(128);
        private readonly AssetPreviewController _preview = new AssetPreviewController();
        private readonly List<string> _embeddedEntries = new List<string>();
        private string _selectedFile = string.Empty;
        private string _selectedDirectory = string.Empty;
        private string _lastProjectRoot = "\0";
        private bool _lastEmbeddedMode;
        private bool _embeddedDirty = true;
        private bool _listView;
        private bool _showChecker = true;
        private bool _showSpriteGrid = true;
        private float _imageZoom = 1f;
        private float _lastLayoutWidth = -1f;
        private string _previewKey = string.Empty;

        /// <summary>
        ///     Initializes a new instance of the <see cref="AssetsWindow" /> class
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        public AssetsWindow(SpaceWork spaceWork)
        {
            SpaceWork = spaceWork;
            commandPtr = Marshal.AllocHGlobal(256);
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
            if (open)
            {
                string projectRoot = SpaceWork?.Project.Path ?? string.Empty;
                bool embeddedMode = IsEmbeddedMode(projectRoot);
                if (!string.Equals(_lastProjectRoot, projectRoot, StringComparison.Ordinal) || _lastEmbeddedMode != embeddedMode)
                {
                    _lastProjectRoot = projectRoot;
                    _lastEmbeddedMode = embeddedMode;
                    _embeddedDirty = true;
                    currentPath = $"{Path.DirectorySeparatorChar}Assets";
                    _selectedDirectory = string.Empty;
                    ClearSelection();
                    IsDefaultSize = true;
                }

                _preview.Update((float) ImGui.GetIo().DeltaTime);
                RenderToolbar();
                ImGui.Separator();
                RenderMainColumns(projectRoot, embeddedMode);
                RenderSelectedAssetFooter();
                IsDefaultSize = false;
            }

            ImGui.End();
        }

        private void RenderToolbar()
        {
            ImGui.PushStyleColor(ImGuiCol.Button, new Vector4F(0.15f, 0.16f, 0.18f, 1.0f));
            ImGui.PushStyleColor(ImGuiCol.FrameBg, new Vector4F(0.13f, 0.14f, 0.16f, 1.0f));
            ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 0f);

            if (EditorIcons.Button("assetsPlus", EditorIconKind.FolderPlus, "Create folder, scene or clips"))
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
            if (EditorIcons.Button("assetsUp", EditorIconKind.Up, "Go up one folder", false, canGoUp))
            {
                GoUpFolder();
            }

            ImGui.SameLine();
            if (EditorIcons.Button("assetsRefresh", EditorIconKind.Refresh, "Refresh assets"))
            {
                _embeddedDirty = true;
                SpaceWork?.Editor?.SetStatus("Assets refreshed");
            }

            ImGui.SameLine();
            if (EditorIcons.Button("assetsView", _listView ? EditorIconKind.Grid : EditorIconKind.List,
                    _listView ? "Switch to grid view" : "Switch to list view", _listView))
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
            if (ImGui.Selectable("New Folder"))
            {
                CreateNewFolder();
            }

            if (ImGui.Selectable("Save Current Scene"))
            {
                EditorState editor = SpaceWork?.Editor;
                if (editor != null)
                {
                    editor.SaveScene(SpaceWork.Project.Path);
                }
            }

            if (ImGui.Selectable("New Audio Clip on Selection"))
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

            if (ImGui.Selectable("New Animation Clip on Selection"))
            {
                EditorState editor = SpaceWork?.Editor;
                SceneObject selected = editor?.GetSelectedObject();
                if (editor != null && selected != null)
                {
                    editor.AddAnimationClip(selected);
                }
            }

            ImGui.Separator();
            ImGui.TextDisabled("Asset creation options");
            if (ImGui.Selectable("Refresh"))
            {
                _embeddedDirty = true;
                SpaceWork?.Editor?.SetStatus("Assets refreshed");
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
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.BeginTooltip();
                ImGui.TextUnformatted("Search files and folders in the current assets folder");
                ImGui.EndTooltip();
            }

            if (!string.IsNullOrEmpty(_searchBuffer.Text))
            {
                ImGui.SameLine();
                if (EditorIcons.Button("assetsClearSearch", EditorIconKind.Clear, "Clear search", false, true, 22f))
                {
                    _searchBuffer.Write(string.Empty);
                    searchText = string.Empty;
                }
            }
            else
            {
                ImGui.SameLine();
                EditorIcons.Draw(ImGui.GetWindowDrawList(), EditorIconKind.Search,
                    new Vector2F(ImGui.GetCursorScreenPos().X + 4f, ImGui.GetCursorScreenPos().Y + 3f),
                    new Vector2F(ImGui.GetCursorScreenPos().X + 21f, ImGui.GetCursorScreenPos().Y + 20f),
                    ImGui.GetColorU32(new Vector4F(0.52f, 0.56f, 0.62f, 1f)));
            }
        }

        private void RenderMainColumns(string projectRoot, bool embeddedMode)
        {
            float totalWidth = MathF.Max(360f, ImGui.GetContentRegionAvail().X);
            ImGui.Columns(3, "AssetsColumns", false);
            if (IsDefaultSize || MathF.Abs(_lastLayoutWidth - totalWidth) > 0.5f)
            {
                float folderWidth = Math.Clamp(totalWidth * 0.23f, 150f, 230f);
                float previewWidth = Math.Clamp(totalWidth * 0.34f, 250f, 380f);
                float filesWidth = MathF.Max(180f, totalWidth - folderWidth - previewWidth - 12f);
                ImGui.SetColumnWidth(0, folderWidth);
                ImGui.SetColumnWidth(1, filesWidth);
                ImGui.SetColumnWidth(2, previewWidth);
                _lastLayoutWidth = totalWidth;
            }

            RenderFoldersPanel(projectRoot, embeddedMode);
            ImGui.NextColumn();
            RenderFilesColumn(projectRoot, embeddedMode);
            ImGui.NextColumn();
            RenderPreviewPanel();
            ImGui.Columns(1);
        }

        private void RenderFoldersPanel(string projectRoot, bool embeddedMode)
        {
            bool open = ImGui.BeginChild("FoldersRegion", ImGui.GetContentRegionAvail(), true, ImGuiWindowFlags.HorizontalScrollbar);
            if (open)
            {
                ImGui.TextDisabled("PROJECT ASSETS");
                ImGui.Separator();
                string activeFolder = GetRelativeFolder();
                RenderFolderRow(string.Empty, "Assets", 0, activeFolder.Length == 0);
                List<FolderNode> nodes = BuildFolderNodes(projectRoot, embeddedMode);
                for (int i = 0; i < nodes.Count; i++)
                {
                    FolderNode node = nodes[i];
                    RenderFolderRow(node.RelativePath, node.Name, node.Depth, string.Equals(node.RelativePath, activeFolder, StringComparison.OrdinalIgnoreCase));
                }
            }

            ImGui.EndChild();
        }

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
                drawList.AddRectFilled(min, max, ImGui.GetColorU32(new Vector4F(0.17f, 0.34f, 0.54f, 0.95f)), 3f);
            }
            else if (hovered)
            {
                drawList.AddRectFilled(min, max, ImGui.GetColorU32(new Vector4F(0.20f, 0.22f, 0.25f, 0.85f)), 3f);
            }

            uint iconColor = ImGui.GetColorU32(selected ? new Vector4F(0.96f, 0.98f, 1f, 1f) : new Vector4F(0.82f, 0.85f, 0.90f, 1f));
            EditorIcons.Draw(drawList, selected ? EditorIconKind.FolderOpen : EditorIconKind.Folder,
                new Vector2F(min.X + 3f, min.Y + 2f), new Vector2F(min.X + 19f, min.Y + 20f), iconColor);
            EditorUi.DrawTextEllipsized(drawList, name, new Vector2F(min.X + 24f, min.Y + 3f), MathF.Max(10f, width - 28f), iconColor);
            if (clicked)
            {
                SetCurrentFolder(relativePath);
            }
        }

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
            else
            {
                string root = Path.Combine(projectRoot ?? string.Empty, "Assets");
                AppendRealFolders(root, string.Empty, 1, nodes, 0);
            }

            nodes.Sort((left, right) => string.Compare(left.RelativePath, right.RelativePath, StringComparison.OrdinalIgnoreCase));
            return nodes;
        }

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

        private void RenderFilesColumn(string projectRoot, bool embeddedMode)
        {
            RenderPathOfFolder();
            ImGui.Separator();

            float footerSpace = string.IsNullOrEmpty(_selectedFile) ? 24f : 42f;
            float filesHeight = MathF.Max(80f, ImGui.GetContentRegionAvail().Y - footerSpace);
            bool childOpen = ImGui.BeginChild("FilesAndFoldersRegion", new Vector2F(0f, filesHeight), true, ImGuiWindowFlags.HorizontalScrollbar);
            if (childOpen)
            {
                List<AssetItem> folders = GetItems(GetRelativeFolder(), projectRoot, embeddedMode, true);
                List<AssetItem> files = GetItems(GetRelativeFolder(), projectRoot, embeddedMode, false);
                string filter = searchText;
                if (!string.IsNullOrEmpty(filter))
                {
                    folders = folders.Where(item => item.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)).ToList();
                    files = files.Where(item => item.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)).ToList();
                }

                if (folders.Count == 0 && files.Count == 0)
                {
                    ImGui.Spacing();
                    ImGui.TextDisabled("No assets found in this folder.");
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

            ImGui.EndChild();

            if (!string.IsNullOrEmpty(_selectedFile))
            {
                string relative = GetRelativeAssetPath(_selectedFile, embeddedMode);
                long size = GetSelectedSize(projectRoot, embeddedMode);
                ImGui.TextDisabled(size > 0 ? $"{relative}  ·  {FormatFileSize(size)}" : relative);
            }
            else if (string.IsNullOrEmpty(_selectedDirectory))
            {
                ImGui.TextDisabled(_listView ? "List view" : "Grid view");
            }
            else
            {
                ImGui.TextDisabled("Folder: " + _selectedDirectory);
            }
        }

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

        private void RenderAssetTile(AssetItem item, int index, Vector2F tileSize)
        {
            ImGui.TableNextColumn();
            string tileId = item.Key + "#" + index.ToString(CultureInfo.InvariantCulture);
            bool selected = item.IsDirectory
                ? string.Equals(item.Key, _selectedDirectory, StringComparison.Ordinal)
                : string.Equals(item.Key, _selectedFile, StringComparison.Ordinal);
            bool clicked = ImGui.InvisibleButton("##assetTile_" + tileId, tileSize);
            bool hovered = ImGui.IsItemHovered();
            bool doubleClicked = hovered && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left);
            Vector2F min = ImGui.GetItemRectMin();
            Vector2F max = ImGui.GetItemRectMax();
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();

            if (selected)
            {
                drawList.AddRectFilled(min, max, ImGui.GetColorU32(new Vector4F(0.16f, 0.33f, 0.53f, 0.95f)), 5f);
                drawList.AddRect(min, max, ImGui.GetColorU32(new Vector4F(0.34f, 0.66f, 0.96f, 0.95f)), 5f);
            }
            else if (hovered)
            {
                drawList.AddRectFilled(min, max, ImGui.GetColorU32(new Vector4F(0.19f, 0.21f, 0.24f, 0.95f)), 5f);
                drawList.AddRect(min, max, ImGui.GetColorU32(new Vector4F(0.34f, 0.37f, 0.42f, 0.8f)), 5f);
            }
            else
            {
                drawList.AddRectFilled(min, max, ImGui.GetColorU32(new Vector4F(0.115f, 0.12f, 0.135f, 0.9f)), 5f);
                drawList.AddRect(min, max, ImGui.GetColorU32(new Vector4F(0.23f, 0.25f, 0.28f, 0.65f)), 5f);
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
                        ImGui.GetColorU32(new Vector4F(0.08f, 0.09f, 0.10f, 0.92f)));
                    EditorIcons.Draw(drawList, EditorIconKind.Play, badgeMin, badgeMax,
                        ImGui.GetColorU32(new Vector4F(0.95f, 0.97f, 1f, 1f)));
                }
                else if (icon == EditorIconKind.Audio)
                {
                    EditorIcons.Draw(drawList, EditorIconKind.Volume, new Vector2F(max.X - 24f, max.Y - 23f),
                        new Vector2F(max.X - 7f, max.Y - 6f), ImGui.GetColorU32(new Vector4F(0.95f, 0.97f, 1f, 0.9f)));
                }
            }

            string displayName = item.IsDirectory ? item.Name : Path.GetFileNameWithoutExtension(item.Name);
            float labelMax = tileSize.X;
            float labelWidth = MathF.Min(labelMax, EditorUi.MeasureText(displayName).X);
            Vector2F labelPos = new Vector2F(min.X + MathF.Max(0f, (tileSize.X - labelWidth) * 0.5f), max.Y + 4f);
            uint labelColor = ImGui.GetColorU32(selected
                ? new Vector4F(0.96f, 0.98f, 1f, 1f)
                : hovered ? new Vector4F(0.90f, 0.93f, 0.97f, 1f) : new Vector4F(0.72f, 0.76f, 0.82f, 1f));
            EditorUi.DrawTextEllipsized(drawList, displayName, labelPos, labelMax, labelColor);
            ImGui.Dummy(new Vector2F(tileSize.X, 18f));

            if (hovered)
            {
                ImGui.BeginTooltip();
                ImGui.TextUnformatted(item.IsDirectory ? item.Name + "/" : item.Name);
                if (!item.IsDirectory)
                {
                    ImGui.TextDisabled(DescribeType(item.Name) + (item.Size > 0 ? "  ·  " + FormatFileSize(item.Size) : string.Empty));
                }

                ImGui.EndTooltip();
            }

            if (clicked)
            {
                SelectItem(item);
            }

            if (doubleClicked)
            {
                ActivateItem(item);
            }
        }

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
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            if (selected)
            {
                drawList.AddRectFilled(min, max, ImGui.GetColorU32(new Vector4F(0.16f, 0.33f, 0.53f, 0.95f)), 3f);
            }
            else if (hovered)
            {
                drawList.AddRectFilled(min, max, ImGui.GetColorU32(new Vector4F(0.19f, 0.21f, 0.24f, 0.9f)), 3f);
            }

            EditorIconKind icon = item.IsDirectory ? EditorIconKind.Folder : EditorIcons.ForPath(item.Name);
            EditorIcons.Draw(drawList, icon, new Vector2F(min.X + 4f, min.Y + 3f), new Vector2F(min.X + 22f, min.Y + 21f));
            string name = item.IsDirectory ? item.Name + "/" : item.Name;
            string sizeText = item.IsDirectory ? "folder" : DescribeType(item.Name);
            float sizeWidth = EditorUi.MeasureText(sizeText).X;
            uint textColor = ImGui.GetColorU32(selected ? new Vector4F(0.96f, 0.98f, 1f, 1f) : new Vector4F(0.80f, 0.84f, 0.89f, 1f));
            EditorUi.DrawTextEllipsized(drawList, name, new Vector2F(min.X + 28f, min.Y + 4f), MathF.Max(20f, width - sizeWidth - 40f), textColor);
            drawList.AddText(new Vector2F(max.X - sizeWidth - 6f, min.Y + 4f), ImGui.GetColorU32(new Vector4F(0.55f, 0.60f, 0.67f, 1f)), sizeText);
            if (clicked)
            {
                SelectItem(item);
            }

            if (doubleClicked)
            {
                ActivateItem(item);
            }
        }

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
            SpaceWork?.Editor?.SetStatus("Selected asset: " + item.RelativePath);
        }

        private void ActivateItem(AssetItem item)
        {
            if (item.IsDirectory)
            {
                SetCurrentFolder(item.RelativePath);
                return;
            }

            _selectedDirectory = string.Empty;
            _selectedFile = item.Key;
            OpenPreview(item, true, true);
            SpaceWork?.Editor?.SetStatus("Preview: " + item.RelativePath);
        }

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

                return;
            }

            _previewKey = key;
            _imageZoom = 1f;
            string relative = item.RelativePath.Replace('\\', '/').TrimStart('/');
            if (kind == 1)
            {
                _preview.OpenImage(key, relative, _lastProjectRoot);
            }
            else if (kind == 2)
            {
                _preview.OpenAudio(key, item.Embedded ? item.Key : item.Key, relative, item.Embedded, autoPlay);
            }
            else
            {
                _preview.OpenVideo(key, item.Embedded ? item.Key : item.Key, relative, item.Embedded, autoPlay);
            }
        }

        private void RenderPreviewPanel()
        {
            bool childOpen = ImGui.BeginChild("AssetPreviewRegion", ImGui.GetContentRegionAvail(), true, ImGuiWindowFlags.HorizontalScrollbar);
            if (!childOpen)
            {
                ImGui.EndChild();
                return;
            }

            AssetPreviewController preview = _preview;
            if (preview.Kind == AssetPreviewKind.None)
            {
                ImGui.Spacing();
                Vector2F cursor = ImGui.GetCursorScreenPos();
                float width = MathF.Max(80f, ImGui.GetContentRegionAvail().X);
                ImDrawListPtr drawList = ImGui.GetWindowDrawList();
                Vector2F iconMin = new Vector2F(cursor.X + ((width - 64f) * 0.5f), cursor.Y + 36f);
                Vector2F iconMax = new Vector2F(iconMin.X + 64f, iconMin.Y + 64f);
                EditorIcons.Draw(drawList, EditorIconKind.Camera, iconMin, iconMax,
                    ImGui.GetColorU32(new Vector4F(0.42f, 0.47f, 0.55f, 0.8f)));
                ImGui.Dummy(new Vector2F(width, 110f));
                ImGui.TextWrapped("Selecciona un recurso para ver su vista previa. Doble clic en audio o vídeo inicia la reproducción integrada.");
            }
            else
            {
                RenderPreviewHeader();
                if (!string.IsNullOrEmpty(preview.Error))
                {
                    ImGui.PushStyleColor(ImGuiCol.Text, new Vector4F(0.95f, 0.48f, 0.42f, 1f));
                    ImGui.TextWrapped(preview.Error);
                    ImGui.PopStyleColor();
                }

                if (preview.Kind == AssetPreviewKind.Image)
                {
                    RenderImagePreview(preview);
                }
                else if (preview.Kind == AssetPreviewKind.Audio)
                {
                    RenderAudioPreview(preview);
                }
                else if (preview.Kind == AssetPreviewKind.Video)
                {
                    RenderVideoPreview(preview);
                }
            }

            ImGui.EndChild();
        }

        private void RenderPreviewHeader()
        {
            AssetPreviewController preview = _preview;
            EditorIconKind kind = preview.Kind == AssetPreviewKind.Image
                ? EditorIcons.ForPath(preview.RelativePath)
                : preview.Kind == AssetPreviewKind.Audio ? EditorIconKind.Audio : EditorIconKind.Video;
            Vector2F cursor = ImGui.GetCursorScreenPos();
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            Vector2F iconMin = new Vector2F(cursor.X + 1f, cursor.Y + 2f);
            Vector2F iconMax = new Vector2F(cursor.X + 25f, cursor.Y + 26f);
            EditorIcons.Draw(drawList, kind, iconMin, iconMax);
            ImGui.Dummy(new Vector2F(28f, 28f));
            ImGui.SameLine();
            float headerWidth = MathF.Max(40f, ImGui.GetContentRegionAvail().X - 4f);
            string name = Path.GetFileName(preview.RelativePath);
            EditorUi.DrawTextEllipsized(drawList, name, new Vector2F(cursor.X + 30f, cursor.Y + 1f), headerWidth,
                ImGui.GetColorU32(new Vector4F(0.94f, 0.96f, 1f, 1f)));
            string typeLine = preview.Kind == AssetPreviewKind.Audio ? "Audio" : preview.Kind == AssetPreviewKind.Video ? "Video" : "Imagen";
            EditorUi.DrawTextEllipsized(drawList, typeLine + "  ·  " + preview.RelativePath.Replace('\\', '/'), new Vector2F(cursor.X + 30f, cursor.Y + 15f),
                headerWidth, ImGui.GetColorU32(new Vector4F(0.56f, 0.61f, 0.68f, 1f)));
            if (!string.IsNullOrEmpty(preview.Format))
            {
                ImGui.TextDisabled(preview.Format);
            }

            ImGui.Separator();
        }

        private void RenderImagePreview(AssetPreviewController preview)
        {
            float width = MathF.Max(120f, ImGui.GetContentRegionAvail().X);
            float height = Math.Clamp(width * 0.68f, 150f, 250f);
            Vector2F viewportMin = ImGui.GetCursorScreenPos();
            Vector2F viewportMax = new Vector2F(viewportMin.X + width, viewportMin.Y + height);
            ImGui.InvisibleButton("##imagePreviewViewport", new Vector2F(width, height));
            viewportMin = ImGui.GetItemRectMin();
            viewportMax = ImGui.GetItemRectMax();
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            drawList.AddRectFilled(viewportMin, viewportMax, ImGui.GetColorU32(new Vector4F(0.075f, 0.08f, 0.09f, 1f)), 4f);
            if (_showChecker)
            {
                DrawCheckerboard(drawList, viewportMin, viewportMax, 10f, true);
            }

            if (preview.ImageTexture != IntPtr.Zero && preview.ImageWidth > 0 && preview.ImageHeight > 0)
            {
                drawList.PushClipRect(viewportMin, viewportMax, true);
                float availW = MathF.Max(1f, viewportMax.X - viewportMin.X - 12f);
                float availH = MathF.Max(1f, viewportMax.Y - viewportMin.Y - 12f);
                float fit = MathF.Min(availW / preview.ImageWidth, availH / preview.ImageHeight);
                float scale = fit * Math.Clamp(_imageZoom, 0.25f, 8f);
                float drawW = preview.ImageWidth * scale;
                float drawH = preview.ImageHeight * scale;
                Vector2F center = new Vector2F((viewportMin.X + viewportMax.X) * 0.5f, (viewportMin.Y + viewportMax.Y) * 0.5f);
                Vector2F imageMin = new Vector2F(center.X - (drawW * 0.5f), center.Y - (drawH * 0.5f));
                Vector2F imageMax = new Vector2F(center.X + (drawW * 0.5f), center.Y + (drawH * 0.5f));
                drawList.AddImage(preview.ImageTexture, imageMin, imageMax, new Vector2F(0f, 1f), new Vector2F(1f, 0f));
                if (preview.IsSpriteSheet && _showSpriteGrid && preview.SpriteColumns > 0 && preview.SpriteRows > 0)
                {
                    int totalFrames = preview.SpriteColumns * preview.SpriteRows;
                    if (totalFrames > 0)
                    {
                        if (preview.SpriteFrame < 0 || preview.SpriteFrame >= totalFrames)
                        {
                            preview.SpriteFrame = 0;
                        }
                    }

                    uint gridColor = ImGui.GetColorU32(new Vector4F(0.95f, 0.97f, 1f, 0.62f));
                    for (int c = 1; c < preview.SpriteColumns; c++)
                    {
                        float x = imageMin.X + (drawW * c / preview.SpriteColumns);
                        drawList.AddLine(new Vector2F(x, imageMin.Y), new Vector2F(x, imageMax.Y), gridColor, 1f);
                    }

                    for (int r = 1; r < preview.SpriteRows; r++)
                    {
                        float y = imageMin.Y + (drawH * r / preview.SpriteRows);
                        drawList.AddLine(new Vector2F(imageMin.X, y), new Vector2F(imageMax.X, y), gridColor, 1f);
                    }

                    int frame = Math.Clamp(preview.SpriteFrame, 0, Math.Max(0, totalFrames - 1));
                    int frameCol = frame % preview.SpriteColumns;
                    int frameRow = frame / preview.SpriteColumns;
                    float cellW = drawW / preview.SpriteColumns;
                    float cellH = drawH / preview.SpriteRows;
                    Vector2F cellMin = new Vector2F(imageMin.X + (frameCol * cellW), imageMin.Y + (frameRow * cellH));
                    Vector2F cellMax = new Vector2F(cellMin.X + cellW, cellMin.Y + cellH);
                    drawList.AddRect(cellMin, cellMax, ImGui.GetColorU32(new Vector4F(0.98f, 0.78f, 0.30f, 1f)), 0f, ImDrawFlags.None, 2f);
                }

                drawList.AddRect(imageMin, imageMax, ImGui.GetColorU32(new Vector4F(0.42f, 0.46f, 0.52f, 0.9f)));
                drawList.PopClipRect();
            }

            ImGui.TextDisabled($"{preview.ImageWidth} x {preview.ImageHeight} px  ·  Zoom {_imageZoom * 100f:0}%");
            if (EditorIcons.Button("imageZoomOut", EditorIconKind.ZoomOut, "Zoom out"))
            {
                _imageZoom = MathF.Max(0.25f, _imageZoom / 1.25f);
            }

            ImGui.SameLine();
            if (EditorIcons.Button("imageZoomIn", EditorIconKind.ZoomIn, "Zoom in"))
            {
                _imageZoom = MathF.Min(8f, _imageZoom * 1.25f);
            }

            ImGui.SameLine();
            if (EditorIcons.Button("imageFit", EditorIconKind.Fit, "Fit to panel"))
            {
                _imageZoom = 1f;
            }

            ImGui.SameLine();
            if (EditorIcons.Button("imageChecker", EditorIconKind.Checker, "Toggle transparency checkerboard", _showChecker))
            {
                _showChecker = !_showChecker;
            }

            ImGui.SameLine();
            if (EditorIcons.Button("imageGrid", EditorIconKind.Grid, "Toggle sprite-sheet grid", _showSpriteGrid))
            {
                _showSpriteGrid = !_showSpriteGrid;
            }

            if (preview.IsSpriteSheet)
            {
                EditorUi.Section("Sprite Sheet");
                int columns = Math.Max(1, preview.SpriteColumns);
                int rows = Math.Max(1, preview.SpriteRows);
                ImGui.SetNextItemWidth(90f);
                if (ImGui.DragInt("Columns##spriteCols", ref columns, 0.15f, 1, 32))
                {
                    preview.SpriteColumns = Math.Max(1, columns);
                }

                ImGui.SameLine();
                ImGui.SetNextItemWidth(90f);
                if (ImGui.DragInt("Rows##spriteRows", ref rows, 0.15f, 1, 32))
                {
                    preview.SpriteRows = Math.Max(1, rows);
                }

                int total = Math.Max(1, preview.SpriteColumns * preview.SpriteRows);
                int frame = Math.Clamp(preview.SpriteFrame, 0, total - 1);
                if (EditorIcons.Button("spritePrev", EditorIconKind.Previous, "Previous frame"))
                {
                    frame = (frame - 1 + total) % total;
                    preview.SpriteFrame = frame;
                }

                ImGui.SameLine();
                if (EditorIcons.Button("spriteNext", EditorIconKind.Next, "Next frame"))
                {
                    frame = (frame + 1) % total;
                    preview.SpriteFrame = frame;
                }

                ImGui.SameLine();
                ImGui.SetNextItemWidth(100f);
                if (ImGui.DragInt("Frame##spriteFrame", ref frame, 0.1f, 0, total - 1))
                {
                    preview.SpriteFrame = Math.Clamp(frame, 0, total - 1);
                }

                ImGui.SameLine();
                ImGui.TextDisabled($"{(preview.SpriteFrame % total) + 1}/{total}");
            }

            ImGui.Separator();
            if (ImGui.Button("Assign Texture to Selection"))
            {
                AssignImageAsset();
            }

            ImGui.TextDisabled("Se aplica la textura al objeto seleccionado de la escena.");
        }

        private void RenderAudioPreview(AssetPreviewController preview)
        {
            float width = MathF.Max(120f, ImGui.GetContentRegionAvail().X);
            float height = 112f;
            Vector2F min = ImGui.GetCursorScreenPos();
            Vector2F max = new Vector2F(min.X + width, min.Y + height);
            ImGui.InvisibleButton("##audioVisualizer", new Vector2F(width, height));
            min = ImGui.GetItemRectMin();
            max = ImGui.GetItemRectMax();
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            drawList.AddRectFilled(min, max, ImGui.GetColorU32(new Vector4F(0.07f, 0.085f, 0.10f, 1f)), 5f);
            drawList.AddRect(min, max, ImGui.GetColorU32(new Vector4F(0.22f, 0.26f, 0.31f, 0.9f)), 5f);

            double duration = preview.DurationSeconds;
            double position = duration > 0.0 ? Math.Clamp(preview.PositionSeconds / duration, 0.0, 1.0) : 0.0;
            int bars = Math.Max(12, (int) (width / 9f));
            float padding = 10f;
            float usableW = MathF.Max(20f, width - (padding * 2f));
            float barStep = usableW / bars;
            int seed = 17;
            string relative = preview.RelativePath ?? string.Empty;
            for (int i = 0; i < relative.Length; i++)
            {
                seed = ((seed * 31) + relative[i]) & 0x7FFFFFFF;
            }

            for (int i = 0; i < bars; i++)
            {
                float normalized = (i + 0.5f) / bars;
                int value = ((seed >> ((i * 5) % 24)) ^ (i * 73)) & 0xFF;
                float wave = 0.18f + (value / 255f) * 0.62f;
                float barHeight = wave * (height - 26f);
                float x = min.X + padding + (i * barStep);
                float y0 = min.Y + height - 12f;
                uint barColor = ImGui.GetColorU32(normalized <= position
                    ? new Vector4F(0.38f, 0.82f, 0.62f, 0.95f)
                    : new Vector4F(0.32f, 0.37f, 0.43f, 0.85f));
                drawList.AddRectFilled(new Vector2F(x, y0 - barHeight), new Vector2F(x + MathF.Max(2f, barStep - 2f), y0), barColor, 1f);
            }

            Vector2F playIconMin = new Vector2F((min.X + max.X) * 0.5f - 20f, min.Y + (height * 0.5f) - 26f);
            Vector2F playIconMax = new Vector2F(playIconMin.X + 40f, playIconMin.Y + 40f);
            drawList.AddCircleFilled(new Vector2F((playIconMin.X + playIconMax.X) * 0.5f, (playIconMin.Y + playIconMax.Y) * 0.5f), 23f,
                ImGui.GetColorU32(new Vector4F(0.06f, 0.07f, 0.08f, 0.78f)));
            EditorIcons.Draw(drawList, preview.IsPlaying ? EditorIconKind.Pause : EditorIconKind.Audio, playIconMin, playIconMax,
                ImGui.GetColorU32(new Vector4F(0.94f, 0.97f, 1f, 0.95f)));

            RenderTransport(preview, false);
            ImGui.Separator();
            if (ImGui.Button("Assign Audio to Selection"))
            {
                AssignAudioAsset();
            }

            ImGui.TextDisabled("Doble clic en el asset para reproducir sin salir del editor.");
        }

        private void RenderVideoPreview(AssetPreviewController preview)
        {
            float width = MathF.Max(120f, ImGui.GetContentRegionAvail().X);
            float height = Math.Clamp(width * 0.62f, 140f, 230f);
            Vector2F min = ImGui.GetCursorScreenPos();
            Vector2F max = new Vector2F(min.X + width, min.Y + height);
            bool toggle = ImGui.InvisibleButton("##videoViewport", new Vector2F(width, height));
            min = ImGui.GetItemRectMin();
            max = ImGui.GetItemRectMax();
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            drawList.AddRectFilled(min, max, ImGui.GetColorU32(new Vector4F(0.045f, 0.05f, 0.06f, 1f)), 5f);

            if (preview.VideoTexture != IntPtr.Zero && preview.VideoWidth > 0 && preview.VideoHeight > 0)
            {
                drawList.PushClipRect(min, max, true);
                Vector2F innerMin = new Vector2F(min.X + 4f, min.Y + 4f);
                Vector2F innerMax = new Vector2F(max.X - 4f, max.Y - 4f);
                FitTexture(drawList, preview.VideoTexture, innerMin, innerMax);
                drawList.PopClipRect();
            }
            else
            {
                Vector2F iconMin = new Vector2F((min.X + max.X) * 0.5f - 28f, (min.Y + max.Y) * 0.5f - 34f);
                Vector2F iconMax = new Vector2F(iconMin.X + 56f, iconMin.Y + 56f);
                EditorIcons.Draw(drawList, EditorIconKind.Video, iconMin, iconMax,
                    ImGui.GetColorU32(new Vector4F(0.62f, 0.66f, 0.72f, 0.85f)));
                EditorUi.DrawTextCentered(drawList, string.IsNullOrEmpty(preview.Error) ? "Cargando vídeo..." : "Vista previa no disponible",
                    new Vector2F(min.X + 8f, max.Y - 34f), new Vector2F(max.X - 8f, max.Y - 10f),
                    ImGui.GetColorU32(new Vector4F(0.62f, 0.66f, 0.72f, 0.9f)));
            }

            drawList.AddRect(min, max, ImGui.GetColorU32(new Vector4F(0.26f, 0.30f, 0.35f, 0.9f)), 5f);
            if (toggle)
            {
                preview.TogglePlayPause();
            }

            RenderTransport(preview, true);
            ImGui.TextDisabled("El vídeo se decodifica dentro del editor; no se abre ningún reproductor externo.");
        }

        private void RenderTransport(AssetPreviewController preview, bool video)
        {
            string idPrefix = video ? "video" : "audio";
            if (EditorIcons.Button(idPrefix + "PlayPause", preview.IsPlaying ? EditorIconKind.Pause : EditorIconKind.Play,
                    preview.IsPlaying ? "Pause" : "Play"))
            {
                preview.TogglePlayPause();
            }

            ImGui.SameLine();
            if (EditorIcons.Button(idPrefix + "Stop", EditorIconKind.Stop, "Stop"))
            {
                preview.Stop();
            }

            ImGui.SameLine();
            if (EditorIcons.Button(idPrefix + "Loop", EditorIconKind.Loop, "Loop playback", preview.Loop, true, 28f))
            {
                preview.SetLoop(!preview.Loop);
            }

            ImGui.SameLine();
            if (EditorIcons.Button(idPrefix + "Mute", preview.Muted ? EditorIconKind.Mute : EditorIconKind.Volume,
                    preview.Muted ? "Unmute" : "Mute", preview.Muted))
            {
                preview.SetMuted(!preview.Muted);
            }

            ImGui.SameLine();
            float volume = preview.Volume;
            float avail = ImGui.GetContentRegionAvail().X;
            ImGui.SetNextItemWidth(MathF.Max(48f, MathF.Min(110f, avail - 4f)));
            if (ImGui.SliderFloat(("##" + idPrefix + "Volume"), ref volume, 0f, 1f, "%.0f"))
            {
                preview.SetVolume(volume);
            }

            double duration = preview.DurationSeconds;
            double position = preview.PositionSeconds;
            if (preview.CanSeek && duration > 0.001)
            {
                float seekValue = (float) Math.Clamp(position, 0.0, duration);
                ImGui.SetNextItemWidth(MathF.Max(80f, ImGui.GetContentRegionAvail().X));
                if (ImGui.SliderFloat(("##" + idPrefix + "Seek"), ref seekValue, 0f, (float) duration, "%.00f s"))
                {
                    preview.Seek(seekValue);
                }
            }
            else
            {
                float progress = duration > 0.001 ? (float) Math.Clamp(position / duration, 0.0, 1.0) : 0f;
                ImGui.ProgressBar(progress, new Vector2F(-1f, 6f), string.Empty);
            }

            ImGui.TextUnformatted($"{FormatTime(position)} / {FormatTime(duration)}");
            ImGui.SameLine();
            if (preview.IsEnded && !preview.IsPlaying)
            {
                ImGui.TextDisabled("Finalizado");
            }
            else if (preview.IsPlaying)
            {
                ImGui.TextDisabled("Reproduciendo");
            }
            else
            {
                ImGui.TextDisabled("Detenido");
            }
        }

        /// <summary>
        ///     Renders the path breadcrumb of the current folder.
        /// </summary>
        internal void RenderPathOfFolder()
        {
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2F(5f, 2f));
            if (ImGui.SmallButton("Assets"))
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
                ImGui.TextDisabled(_lastEmbeddedMode ? "  Embedded pack" : "  Project files");
            }

            ImGui.PopStyleVar();
        }

        private void RenderSelectedAssetFooter()
        {
            if (string.IsNullOrEmpty(_selectedFile))
            {
                return;
            }

            ImGui.Separator();
            string relative = GetRelativeAssetPath(_selectedFile, _lastEmbeddedMode);
            long size = GetSelectedSize(_lastProjectRoot, _lastEmbeddedMode);
            ImGui.TextDisabled(size > 0 ? $"{relative}  ·  {FormatFileSize(size)}" : relative);
            AssetPreviewController preview = _preview;
            if (preview.Kind == AssetPreviewKind.Audio || preview.Kind == AssetPreviewKind.Video)
            {
                ImGui.SameLine();
                ImGui.TextDisabled("  ·  Doble clic para reproducir en la vista previa integrada");
            }
        }

        private void AssignImageAsset()
        {
            EditorState editor = SpaceWork?.Editor;
            if (editor == null || editor.IsPlaying)
            {
                editor?.SetStatus("Stop play mode to assign textures");
                return;
            }

            SceneObject selected = editor.GetSelectedObject();
            if (selected == null)
            {
                editor.SetStatus("Select a scene object before assigning this texture");
                return;
            }

            string relative = _preview.RelativePath.Replace('\\', '/').TrimStart('/');
            if (string.IsNullOrEmpty(relative))
            {
                return;
            }

            editor.BeforeChange();
            selected.TexturePath = relative;
            editor.SetStatus("Assigned texture: " + relative);
        }

        private void AssignAudioAsset()
        {
            EditorState editor = SpaceWork?.Editor;
            if (editor == null || editor.IsPlaying)
            {
                editor?.SetStatus("Stop play mode to assign audio clips");
                return;
            }

            SceneObject selected = editor.GetSelectedObject();
            if (selected == null)
            {
                editor.SetStatus("Select a scene object before assigning this audio clip");
                return;
            }

            string relative = _preview.RelativePath.Replace('\\', '/').TrimStart('/');
            if (string.IsNullOrEmpty(relative))
            {
                return;
            }

            SceneAudioClip clip = editor.Scene.FindAudioClip(selected.AudioClipId);
            if (clip == null)
            {
                clip = editor.AddAudioClip(selected);
            }
            else
            {
                editor.BeforeChange();
            }

            if (clip != null)
            {
                clip.Resource = relative;
                clip.Name = Path.GetFileNameWithoutExtension(relative);
                clip.Loop = false;
                editor.SetStatus("Assigned audio clip: " + relative);
            }
        }

        private void CreateNewFolder()
        {
            if (OperatingSystem.IsBrowser() || _lastEmbeddedMode)
            {
                SpaceWork?.Editor?.SetStatus("New folders are unavailable in the embedded browser pack");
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
                SpaceWork?.Editor?.SetStatus("Created folder: " + Path.GetFileName(candidate));
            }
            catch (Exception exception)
            {
                SpaceWork?.Editor?.SetStatus("Create folder failed: " + exception.Message);
            }
        }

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

        private void SetCurrentFolder(string relative)
        {
            string normalized = (relative ?? string.Empty).Replace('\\', '/').Trim('/');
            currentPath = normalized.Length == 0
                ? $"{Path.DirectorySeparatorChar}Assets"
                : $"{Path.DirectorySeparatorChar}Assets/{normalized}";
            _selectedDirectory = string.Empty;
            ClearSelection();
        }

        private void ClearSelection()
        {
            _selectedFile = string.Empty;
            if (_preview.Kind != AssetPreviewKind.None)
            {
                _preview.Close();
            }

            _previewKey = string.Empty;
        }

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

        private static bool IsEmbeddedMode(string projectRoot)
        {
            if (OperatingSystem.IsBrowser())
            {
                return true;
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

        private List<AssetItem> GetItems(string relativeFolder, string projectRoot, bool embeddedMode, bool directories)
        {
            List<AssetItem> items = new List<AssetItem>();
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
                                if (ignorePatterns.Any(pattern => name.Equals(pattern, StringComparison.OrdinalIgnoreCase)))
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

        private string GetRelativeAssetPath(string file, bool embeddedMode)
        {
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

        private long GetSelectedSize(string projectRoot, bool embeddedMode)
        {
            if (string.IsNullOrEmpty(_selectedFile))
            {
                return 0;
            }

            try
            {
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

        private static string DescribeType(string fileName)
        {
            EditorIconKind icon = EditorIcons.ForPath(fileName);
            switch (icon)
            {
                case EditorIconKind.Image:
                case EditorIconKind.Photo:
                    return "Image";
                case EditorIconKind.Sprite:
                case EditorIconKind.SpriteSheet:
                    return "Sprite sheet";
                case EditorIconKind.Audio:
                    return "Audio";
                case EditorIconKind.Video:
                    return "Video";
                case EditorIconKind.Code:
                    return "Source";
                case EditorIconKind.Config:
                    return "Config";
                case EditorIconKind.Font:
                    return "Font";
                case EditorIconKind.Archive:
                    return "Archive";
                case EditorIconKind.Scene:
                    return "Scene";
                case EditorIconKind.Shader:
                    return "Shader";
                case EditorIconKind.Binary:
                    return "Binary";
                case EditorIconKind.Text:
                    return "Text";
                default:
                    return string.IsNullOrEmpty(Path.GetExtension(fileName)) ? "File" : Path.GetExtension(fileName).TrimStart('.').ToUpperInvariant();
            }
        }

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

        private static string FormatTime(double seconds)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0.0)
            {
                seconds = 0.0;
            }

            int totalSeconds = (int) seconds;
            int minutes = totalSeconds / 60;
            int remaining = totalSeconds % 60;
            return $"{minutes:00}:{remaining:00}";
        }

        private static void DrawCheckerboard(ImDrawListPtr drawList, Vector2F min, Vector2F max, float cellSize, bool dark = false)
        {
            uint colorA = ImGui.GetColorU32(dark ? new Vector4F(0.10f, 0.11f, 0.12f, 1f) : new Vector4F(0.16f, 0.17f, 0.19f, 1f));
            uint colorB = ImGui.GetColorU32(dark ? new Vector4F(0.14f, 0.15f, 0.17f, 1f) : new Vector4F(0.23f, 0.25f, 0.28f, 1f));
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

        private static void FitTexture(ImDrawListPtr drawList, IntPtr texture, Vector2F boxMin, Vector2F boxMax)
        {
            float boxWidth = MathF.Max(1f, boxMax.X - boxMin.X);
            float boxHeight = MathF.Max(1f, boxMax.Y - boxMin.Y);
            Vector2F center = new Vector2F((boxMin.X + boxMax.X) * 0.5f, (boxMin.Y + boxMax.Y) * 0.5f);
            Vector2F drawMin = new Vector2F(center.X - (boxWidth * 0.48f), center.Y - (boxHeight * 0.48f));
            Vector2F drawMax = new Vector2F(center.X + (boxWidth * 0.48f), center.Y + (boxHeight * 0.48f));
            drawList.AddImage(texture, drawMin, drawMax, new Vector2F(0f, 1f), new Vector2F(1f, 0f));
        }

        private sealed class FolderNode
        {
            public FolderNode(string relativePath, string name, int depth)
            {
                RelativePath = relativePath;
                Name = name;
                Depth = depth;
            }

            public string RelativePath { get; }
            public string Name { get; }
            public int Depth { get; }
        }

        private sealed class AssetItem
        {
            public string Key;
            public string Name;
            public string RelativePath;
            public bool IsDirectory;
            public long Size;
            public bool Embedded;
        }
    }
}
