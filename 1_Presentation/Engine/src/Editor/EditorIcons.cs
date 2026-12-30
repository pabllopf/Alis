using System;
using System.IO;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Semantic icon identifiers used by the assets browser and its integrated media previews.
    /// </summary>
    public enum EditorIconKind
    {
        /// <summary>
        /// The folder editor icon kind
        /// </summary>
        Folder,
        /// <summary>
        /// The folder open editor icon kind
        /// </summary>
        FolderOpen,
        /// <summary>
        /// The file editor icon kind
        /// </summary>
        File,
        /// <summary>
        /// The image editor icon kind
        /// </summary>
        Image,
        /// <summary>
        /// The sprite editor icon kind
        /// </summary>
        Sprite,
        /// <summary>
        /// The sprite sheet editor icon kind
        /// </summary>
        SpriteSheet,
        /// <summary>
        /// The photo editor icon kind
        /// </summary>
        Photo,
        /// <summary>
        /// The audio editor icon kind
        /// </summary>
        Audio,
        /// <summary>
        /// The video editor icon kind
        /// </summary>
        Video,
        /// <summary>
        /// The text editor icon kind
        /// </summary>
        Text,
        /// <summary>
        /// The code editor icon kind
        /// </summary>
        Code,
        /// <summary>
        /// The config editor icon kind
        /// </summary>
        Config,
        /// <summary>
        /// The font editor icon kind
        /// </summary>
        Font,
        /// <summary>
        /// The archive editor icon kind
        /// </summary>
        Archive,
        /// <summary>
        /// The scene editor icon kind
        /// </summary>
        Scene,
        /// <summary>
        /// The shader editor icon kind
        /// </summary>
        Shader,
        /// <summary>
        /// The binary editor icon kind
        /// </summary>
        Binary,
        /// <summary>
        /// The unknown editor icon kind
        /// </summary>
        Unknown,
        /// <summary>
        /// The up editor icon kind
        /// </summary>
        Up,
        /// <summary>
        /// The refresh editor icon kind
        /// </summary>
        Refresh,
        /// <summary>
        /// The search editor icon kind
        /// </summary>
        Search,
        /// <summary>
        /// The clear editor icon kind
        /// </summary>
        Clear,
        /// <summary>
        /// The grid editor icon kind
        /// </summary>
        Grid,
        /// <summary>
        /// The list editor icon kind
        /// </summary>
        List,
        /// <summary>
        /// The plus editor icon kind
        /// </summary>
        Plus,
        /// <summary>
        /// The folder plus editor icon kind
        /// </summary>
        FolderPlus,
        /// <summary>
        /// The save editor icon kind
        /// </summary>
        Save,
        /// <summary>
        /// The play editor icon kind
        /// </summary>
        Play,
        /// <summary>
        /// The pause editor icon kind
        /// </summary>
        Pause,
        /// <summary>
        /// The stop editor icon kind
        /// </summary>
        Stop,
        /// <summary>
        /// The previous editor icon kind
        /// </summary>
        Previous,
        /// <summary>
        /// The next editor icon kind
        /// </summary>
        Next,
        /// <summary>
        /// The volume editor icon kind
        /// </summary>
        Volume,
        /// <summary>
        /// The mute editor icon kind
        /// </summary>
        Mute,
        /// <summary>
        /// The loop editor icon kind
        /// </summary>
        Loop,
        /// <summary>
        /// The zoom in editor icon kind
        /// </summary>
        ZoomIn,
        /// <summary>
        /// The zoom out editor icon kind
        /// </summary>
        ZoomOut,
        /// <summary>
        /// The fit editor icon kind
        /// </summary>
        Fit,
        /// <summary>
        /// The checker editor icon kind
        /// </summary>
        Checker,
        /// <summary>
        /// The assign editor icon kind
        /// </summary>
        Assign,
        /// <summary>
        /// The trash editor icon kind
        /// </summary>
        Trash,
        /// <summary>
        /// The info editor icon kind
        /// </summary>
        Info,
        /// <summary>
        /// The warning editor icon kind
        /// </summary>
        Warning,
        /// <summary>
        /// The error editor icon kind
        /// </summary>
        Error,
        /// <summary>
        /// The check editor icon kind
        /// </summary>
        Check,
        /// <summary>
        /// The close editor icon kind
        /// </summary>
        Close,
        /// <summary>
        /// The camera editor icon kind
        /// </summary>
        Camera
    }

    /// <summary>
    ///     Renders a crisp, self-contained vector icon suite with ImDrawList primitives.
    ///     No external image atlas or icon font is required, so the icons work on desktop and WebGL2.
    /// </summary>
    public static class EditorIcons
    {
        /// <summary>
        /// The text primary
        /// </summary>
        private static readonly Vector4F Neutral = EditorTheme.TextPrimary;
        /// <summary>
        /// The text muted
        /// </summary>
        private static readonly Vector4F Muted = EditorTheme.TextMuted;
        /// <summary>
        /// The accent
        /// </summary>
        private static readonly Vector4F Blue = EditorTheme.Accent;
        /// <summary>
        /// The cyan
        /// </summary>
        private static readonly Vector4F Cyan = EditorTheme.Cyan;
        /// <summary>
        /// The success
        /// </summary>
        private static readonly Vector4F Green = EditorTheme.Success;
        /// <summary>
        /// The warning
        /// </summary>
        private static readonly Vector4F Amber = EditorTheme.Warning;
        /// <summary>
        /// The orange
        /// </summary>
        private static readonly Vector4F Orange = EditorTheme.Orange;
        /// <summary>
        /// The purple
        /// </summary>
        private static readonly Vector4F Purple = EditorTheme.Purple;
        /// <summary>
        /// The pink
        /// </summary>
        private static readonly Vector4F Pink = EditorTheme.Pink;
        /// <summary>
        /// The error
        /// </summary>
        private static readonly Vector4F Red = EditorTheme.Error;

        /// <summary>
        ///     Maps a file name or extension to the most useful semantic icon.
        /// </summary>
        public static EditorIconKind ForPath(string path, bool isDirectory = false)
        {
            if (isDirectory)
            {
                return EditorIconKind.Folder;
            }

            string name = Path.GetFileName(path ?? string.Empty);
            string extension = Path.GetExtension(name).ToLowerInvariant();
            string stem = Path.GetFileNameWithoutExtension(name).ToLowerInvariant();
            if (extension == ".png" || extension == ".bmp" || extension == ".gif" || extension == ".tga" || extension == ".webp")
            {
                return IsSpriteSheetName(stem) ? EditorIconKind.SpriteSheet : EditorIconKind.Image;
            }

            if (extension == ".jpg" || extension == ".jpeg" || extension == ".svg" || extension == ".psd" || extension == ".ai" || extension == ".eps")
            {
                return EditorIconKind.Photo;
            }

            if (IsAudioPath(extension))
            {
                return EditorIconKind.Audio;
            }

            if (IsVideoPath(extension))
            {
                return EditorIconKind.Video;
            }

            switch (extension)
            {
                case ".txt":
                case ".md":
                case ".log":
                case ".csv":
                    return EditorIconKind.Text;
                case ".cs":
                case ".js":
                case ".ts":
                case ".html":
                case ".css":
                case ".json":
                case ".xml":
                case ".py":
                case ".cpp":
                case ".c":
                case ".h":
                case ".hpp":
                case ".java":
                case ".rb":
                case ".php":
                case ".sql":
                case ".sh":
                case ".bat":
                case ".yaml":
                case ".yml":
                    return EditorIconKind.Code;
                case ".ini":
                case ".cfg":
                case ".conf":
                case ".toml":
                case ".properties":
                    return EditorIconKind.Config;
                case ".ttf":
                case ".otf":
                case ".woff":
                case ".woff2":
                case ".eot":
                    return EditorIconKind.Font;
                case ".zip":
                case ".rar":
                case ".7z":
                case ".tar":
                case ".gz":
                case ".iso":
                case ".dmg":
                    return EditorIconKind.Archive;
                case ".scene":
                case ".engine":
                case ".alis":
                    return EditorIconKind.Scene;
                case ".glsl":
                case ".hlsl":
                case ".frag":
                case ".vert":
                case ".shader":
                case ".wgsl":
                    return EditorIconKind.Shader;
                case ".dll":
                case ".so":
                case ".dylib":
                case ".exe":
                case ".bin":
                case ".dat":
                    return EditorIconKind.Binary;
                default:
                    return EditorIconKind.File;
            }
        }

        /// <summary>Gets whether an extension is a supported image format.</summary>
        public static bool IsImagePath(string path)
        {
            string extension = Path.GetExtension(path ?? string.Empty).ToLowerInvariant();
            return extension == ".png" || extension == ".jpg" || extension == ".jpeg" || extension == ".bmp" ||
                   extension == ".gif" || extension == ".tga";
        }

        /// <summary>Gets whether an extension is a supported audio format.</summary>
        public static bool IsAudioPath(string path)
        {
            return IsAudioExtension(Path.GetExtension(path ?? string.Empty).ToLowerInvariant());
        }

        /// <summary>Gets whether an extension is a supported video format.</summary>
        public static bool IsVideoPath(string path)
        {
            string extension = Path.GetExtension(path ?? string.Empty).ToLowerInvariant();
            return extension == ".mp4" || extension == ".mov" || extension == ".m4v" || extension == ".webm" ||
                   extension == ".mkv" || extension == ".avi" || extension == ".ogv" || extension == ".flv" ||
                   extension == ".wmv";
        }

        /// <summary>Gets whether a texture name looks like a sprite sheet.</summary>
        public static bool IsSpriteSheetName(string stem)
        {
            if (string.IsNullOrEmpty(stem))
            {
                return false;
            }

            return stem.Contains("sheet", StringComparison.OrdinalIgnoreCase) ||
                   stem.Contains("atlas", StringComparison.OrdinalIgnoreCase) ||
                   stem.Contains("tileset", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        ///     Detects the sprite-sheet grid for an image. Horizontal strips and grids are inferred
        ///     from the pixel dimensions and sheet-like file names; regular images stay 1x1.
        /// </summary>
        public static void DetectSpriteSheetGrid(string assetName, int pixelWidth, int pixelHeight,
            out int columns, out int rows)
        {
            columns = 1;
            rows = 1;
            if (pixelWidth <= 0 || pixelHeight <= 0)
            {
                return;
            }

            string stem = Path.GetFileNameWithoutExtension(assetName ?? string.Empty);
            bool namedSheet = IsSpriteSheetName(stem);
            bool horizontalStrip = pixelWidth >= pixelHeight * 2 && pixelWidth % pixelHeight == 0;
            if (horizontalStrip)
            {
                columns = Math.Max(1, pixelWidth / pixelHeight);
            }
            else if (namedSheet && pixelWidth == pixelHeight && pixelWidth >= 64 && pixelWidth % 16 == 0)
            {
                columns = 4;
                rows = 4;
            }
            else if (namedSheet && pixelWidth % pixelHeight == 0)
            {
                columns = Math.Max(1, pixelWidth / pixelHeight);
            }
            else if (namedSheet && pixelHeight > pixelWidth && pixelHeight % pixelWidth == 0)
            {
                rows = Math.Max(1, pixelHeight / pixelWidth);
            }
        }

        /// <summary>Returns the localized user-facing type label for an asset path.</summary>
        public static string DescribeAssetType(string path)
        {
            EditorIconKind icon = ForPath(path);
            switch (icon)
            {
                case EditorIconKind.Image:
                case EditorIconKind.Photo:
                    return Loc.T("Image");
                case EditorIconKind.Sprite:
                case EditorIconKind.SpriteSheet:
                    return Loc.T("Sprite sheet");
                case EditorIconKind.Audio:
                    return Loc.T("Audio");
                case EditorIconKind.Video:
                    return Loc.T("Video");
                case EditorIconKind.Code:
                    return Loc.T("Source");
                case EditorIconKind.Config:
                    return Loc.T("Config");
                case EditorIconKind.Font:
                    return Loc.T("Font");
                case EditorIconKind.Archive:
                    return Loc.T("Archive");
                case EditorIconKind.Scene:
                    return Loc.T("Scene");
                case EditorIconKind.Shader:
                    return Loc.T("Shader");
                case EditorIconKind.Binary:
                    return Loc.T("Binary");
                case EditorIconKind.Text:
                    return Loc.T("Text");
                default:
                    string extension = Path.GetExtension(path ?? string.Empty);
                    return string.IsNullOrEmpty(extension) ? Loc.T("File") : extension.TrimStart('.').ToUpperInvariant();
            }
        }

        /// <summary>Gets a semantic accent color for the asset type.</summary>
        public static Vector4F ColorFor(EditorIconKind kind)
        {
            switch (kind)
            {
                case EditorIconKind.Folder:
                case EditorIconKind.FolderOpen:
                    return EditorTheme.FolderIcon;
                case EditorIconKind.Image:
                case EditorIconKind.Photo:
                    return Cyan;
                case EditorIconKind.Sprite:
                    return Pink;
                case EditorIconKind.Audio:
                    return Green;
                case EditorIconKind.Video:
                    return Orange;
                case EditorIconKind.SpriteSheet:
                    return Pink;
                case EditorIconKind.Text:
                    return Neutral;
                case EditorIconKind.Code:
                    return Purple;
                case EditorIconKind.Config:
                case EditorIconKind.Shader:
                    return Blue;
                case EditorIconKind.Font:
                    return EditorTheme.Gold;
                case EditorIconKind.Archive:
                    return Orange;
                case EditorIconKind.Scene:
                    return Red;
                case EditorIconKind.Binary:
                    return Muted;
                case EditorIconKind.Play:
                case EditorIconKind.Check:
                    return Green;
                case EditorIconKind.Pause:
                case EditorIconKind.Warning:
                    return Amber;
                case EditorIconKind.Stop:
                case EditorIconKind.Error:
                case EditorIconKind.Trash:
                    return Red;
                case EditorIconKind.Info:
                case EditorIconKind.Assign:
                case EditorIconKind.ZoomIn:
                case EditorIconKind.ZoomOut:
                case EditorIconKind.Fit:
                    return Blue;
                default:
                    return Neutral;
            }
        }

        /// <summary>
        ///     Draws a semantic icon into the supplied rectangle.
        /// </summary>
        public static void Draw(ImDrawListPtr drawList, EditorIconKind kind, Vector2F min, Vector2F max)
        {
            uint color = ImGui.GetColorU32(ColorFor(kind));
            Draw(drawList, kind, min, max, color);
        }

        /// <summary>
        ///     Draws a semantic icon using an explicit packed ImGui color.
        /// </summary>
        public static void Draw(ImDrawListPtr drawList, EditorIconKind kind, Vector2F min, Vector2F max, uint color)
        {
            float width = max.X - min.X;
            float height = max.Y - min.Y;
            float side = MathF.Min(width, height);
            if (side <= 0.5f)
            {
                return;
            }

            float pad = MathF.Max(1f, side * 0.08f);
            float originX = min.X + ((width - side) * 0.5f) + pad;
            float originY = min.Y + ((height - side) * 0.5f) + pad;
            float unit = (side - (pad * 2f)) / 24f;
            IconCanvas canvas = new IconCanvas(drawList, originX, originY, unit, color, MathF.Max(1.25f, side * 0.065f));

            switch (kind)
            {
                case EditorIconKind.Folder:
                    DrawFolder(canvas, false);
                    break;
                case EditorIconKind.FolderOpen:
                    DrawFolder(canvas, true);
                    break;
                case EditorIconKind.Image:
                case EditorIconKind.Photo:
                    DrawImage(canvas, kind == EditorIconKind.Photo);
                    break;
                case EditorIconKind.Sprite:
                case EditorIconKind.SpriteSheet:
                    DrawSpriteSheet(canvas);
                    break;
                case EditorIconKind.Audio:
                    DrawAudio(canvas);
                    break;
                case EditorIconKind.Video:
                    DrawVideo(canvas);
                    break;
                case EditorIconKind.Text:
                    DrawDocument(canvas, 3);
                    break;
                case EditorIconKind.Code:
                    DrawCode(canvas);
                    break;
                case EditorIconKind.Config:
                    DrawGear(canvas);
                    break;
                case EditorIconKind.Font:
                    DrawFont(canvas);
                    break;
                case EditorIconKind.Archive:
                    DrawArchive(canvas);
                    break;
                case EditorIconKind.Scene:
                    DrawScene(canvas);
                    break;
                case EditorIconKind.Shader:
                    DrawShader(canvas);
                    break;
                case EditorIconKind.Binary:
                    DrawChip(canvas);
                    break;
                case EditorIconKind.Up:
                    DrawChevron(canvas, 0, 0, -1);
                    break;
                case EditorIconKind.Refresh:
                    DrawRefresh(canvas);
                    break;
                case EditorIconKind.Search:
                    DrawSearch(canvas);
                    break;
                case EditorIconKind.Clear:
                case EditorIconKind.Close:
                    DrawCross(canvas, 6f);
                    break;
                case EditorIconKind.Grid:
                    DrawGrid(canvas);
                    break;
                case EditorIconKind.List:
                    DrawListIcon(canvas);
                    break;
                case EditorIconKind.Plus:
                    DrawPlus(canvas, 12f, 12f, 7f);
                    break;
                case EditorIconKind.FolderPlus:
                    DrawFolder(canvas, false);
                    DrawPlus(canvas, 12f, 13f, 4.5f);
                    break;
                case EditorIconKind.Save:
                    DrawSave(canvas);
                    break;
                case EditorIconKind.Play:
                    DrawPlay(canvas);
                    break;
                case EditorIconKind.Pause:
                    canvas.FillRect(6.5f, 5f, 10.2f, 19f, 0.8f);
                    canvas.FillRect(13.8f, 5f, 17.5f, 19f, 0.8f);
                    break;
                case EditorIconKind.Stop:
                    canvas.FillRect(6f, 6f, 18f, 18f, 2f);
                    break;
                case EditorIconKind.Previous:
                    canvas.FillTriangle(6f, 12f, 15f, 6f, 15f, 18f);
                    canvas.StrokeLine(17.5f, 6f, 17.5f, 18f);
                    break;
                case EditorIconKind.Next:
                    canvas.FillTriangle(18f, 12f, 9f, 6f, 9f, 18f);
                    canvas.StrokeLine(6.5f, 6f, 6.5f, 18f);
                    break;
                case EditorIconKind.Volume:
                    DrawSpeaker(canvas, true);
                    break;
                case EditorIconKind.Mute:
                    DrawSpeaker(canvas, false);
                    break;
                case EditorIconKind.Loop:
                    DrawLoop(canvas);
                    break;
                case EditorIconKind.ZoomIn:
                    DrawZoom(canvas, true);
                    break;
                case EditorIconKind.ZoomOut:
                    DrawZoom(canvas, false);
                    break;
                case EditorIconKind.Fit:
                    DrawFit(canvas);
                    break;
                case EditorIconKind.Checker:
                    DrawChecker(canvas);
                    break;
                case EditorIconKind.Assign:
                    DrawAssign(canvas);
                    break;
                case EditorIconKind.Trash:
                    DrawTrash(canvas);
                    break;
                case EditorIconKind.Info:
                    DrawCircleSymbol(canvas, true);
                    break;
                case EditorIconKind.Warning:
                    DrawWarning(canvas);
                    break;
                case EditorIconKind.Error:
                    DrawCircleSymbol(canvas, false);
                    break;
                case EditorIconKind.Check:
                    DrawCheck(canvas);
                    break;
                case EditorIconKind.Camera:
                    DrawCamera(canvas);
                    break;
                default:
                    DrawDocument(canvas, 2);
                    break;
            }
        }

        /// <summary>
        ///     Draws an icon inside a readable tile and returns whether it was clicked.
        /// </summary>
        public static bool Button(string id, EditorIconKind kind, string tooltip, bool active = false, bool enabled = true,
            float size = 28f)
        {
            if (!enabled)
            {
                ImGui.BeginDisabled();
            }

            bool clicked = ImGui.InvisibleButton("##" + id, new Vector2F(size, size));
            Vector2F min = ImGui.GetItemRectMin();
            Vector2F max = ImGui.GetItemRectMax();
            bool hovered = ImGui.IsItemHovered();
            bool held = ImGui.IsItemActive();
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();

            if (active)
            {
                drawList.AddRectFilled(min, max, ImGui.GetColorU32(EditorTheme.Selection), 4f);
                drawList.AddRect(min, max, ImGui.GetColorU32(EditorTheme.Accent), 4f, ImDrawFlags.None, 1f);
            }
            else if (hovered || held)
            {
                drawList.AddRectFilled(min, max, ImGui.GetColorU32(EditorTheme.SurfaceHover), 4f);
                drawList.AddRect(min, max, ImGui.GetColorU32(EditorTheme.BorderStrong), 4f, ImDrawFlags.None, 1f);
            }

            float inset = MathF.Max(4f, size * 0.19f);
            Vector2F iconMin = new Vector2F(min.X + inset, min.Y + inset);
            Vector2F iconMax = new Vector2F(max.X - inset, max.Y - inset);
            if (active)
            {
                Draw(drawList, kind, iconMin, iconMax, ImGui.GetColorU32(EditorTheme.TextPrimary));
            }
            else if (enabled)
            {
                Draw(drawList, kind, iconMin, iconMax, ImGui.GetColorU32(hovered || held ? EditorTheme.TextPrimary : ColorFor(kind)));
            }
            else
            {
                Draw(drawList, kind, iconMin, iconMax, ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.TextDisabled, 0.8f)));
            }

            if (hovered && !string.IsNullOrEmpty(tooltip))
            {
                ImGui.BeginTooltip();
                ImGui.TextUnformatted(tooltip);
                ImGui.EndTooltip();
            }

            if (!enabled)
            {
                ImGui.EndDisabled();
                return false;
            }

            return clicked;
        }

        /// <summary>
        /// Ises the audio extension using the specified extension
        /// </summary>
        /// <param name="extension">The extension</param>
        /// <returns>The bool</returns>
        private static bool IsAudioExtension(string extension)
        {
            return extension == ".wav" || extension == ".mp3" || extension == ".ogg" || extension == ".flac" ||
                   extension == ".m4a" || extension == ".aac" || extension == ".aiff" || extension == ".aif" ||
                   extension == ".wma" || extension == ".midi" || extension == ".mid";
        }

        /// <summary>
        ///     Triangulates a simple polygon (convex or concave) with ear clipping so fills never
        ///     overdraw wedges or leave holes in folder and other custom vector icons.
        /// </summary>
        internal static int[] TriangulatePolygon(Vector2F[] points, out int triangleCount)
        {
            triangleCount = 0;
            if (points == null || points.Length < 3)
            {
                return Array.Empty<int>();
            }

            int count = points.Length;
            float area = 0f;
            for (int i = 0; i < count; i++)
            {
                Vector2F a = points[i];
                Vector2F b = points[(i + 1) % count];
                area += (a.X * b.Y) - (b.X * a.Y);
            }

            if (MathF.Abs(area) < 0.0001f)
            {
                return Array.Empty<int>();
            }

            float orientation = area >= 0f ? 1f : -1f;
            int[] indices = new int[count];
            for (int i = 0; i < count; i++)
            {
                indices[i] = i;
            }

            int[] triangles = new int[(count - 2) * 3];
            int write = 0;
            int guard = 0;
            while (count > 3 && guard < points.Length * points.Length)
            {
                bool clipped = false;
                for (int i = 0; i < count; i++)
                {
                    int ia = indices[(i + count - 1) % count];
                    int ib = indices[i];
                    int ic = indices[(i + 1) % count];
                    Vector2F a = points[ia];
                    Vector2F b = points[ib];
                    Vector2F c = points[ic];
                    if (Cross(a, b, c) * orientation <= 0.0001f)
                    {
                        continue;
                    }

                    bool containsPoint = false;
                    for (int j = 0; j < count; j++)
                    {
                        int ip = indices[j];
                        if (ip == ia || ip == ib || ip == ic)
                        {
                            continue;
                        }

                        if (PointInTriangle(points[ip], a, b, c, orientation))
                        {
                            containsPoint = true;
                            break;
                        }
                    }

                    if (containsPoint)
                    {
                        continue;
                    }

                    triangles[write++] = ia;
                    triangles[write++] = ib;
                    triangles[write++] = ic;
                    for (int k = i; k < count - 1; k++)
                    {
                        indices[k] = indices[k + 1];
                    }

                    count--;
                    guard++;
                    clipped = true;
                    break;
                }

                if (!clipped)
                {
                    // Fallback for degenerate input so a malformed path still produces a fill.
                    for (int i = 1; i < count - 1; i++)
                    {
                        triangles[write++] = indices[0];
                        triangles[write++] = indices[i];
                        triangles[write++] = indices[i + 1];
                    }

                    count = 0;
                    break;
                }
            }

            if (count == 3)
            {
                triangles[write++] = indices[0];
                triangles[write++] = indices[1];
                triangles[write++] = indices[2];
            }

            triangleCount = write / 3;
            return triangles;
        }

        /// <summary>
        /// Crosses the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="c">The </param>
        /// <returns>The float</returns>
        private static float Cross(Vector2F a, Vector2F b, Vector2F c)
        {
            return ((b.X - a.X) * (c.Y - a.Y)) - ((b.Y - a.Y) * (c.X - a.X));
        }

        /// <summary>
        /// Points the in triangle using the specified point
        /// </summary>
        /// <param name="point">The point</param>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="c">The </param>
        /// <param name="orientation">The orientation</param>
        /// <returns>The bool</returns>
        private static bool PointInTriangle(Vector2F point, Vector2F a, Vector2F b, Vector2F c, float orientation)
        {
            float c1 = Cross(a, b, point) * orientation;
            float c2 = Cross(b, c, point) * orientation;
            float c3 = Cross(c, a, point) * orientation;
            return c1 >= -0.0001f && c2 >= -0.0001f && c3 >= -0.0001f;
        }

        /// <summary>
        /// Draws the folder using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="open">The open</param>
        private static void DrawFolder(IconCanvas c, bool open)
        {
            Vector2F[] body = open
                ? new[]
                {
                    c.P(2.5f, 8f), c.P(10f, 8f), c.P(12f, 5.5f), c.P(21.5f, 5.5f), c.P(21.5f, 10f),
                    c.P(18.5f, 19f), c.P(3f, 19f), c.P(2.5f, 9f)
                }
                : new[]
                {
                    c.P(2.5f, 6f), c.P(2.5f, 19f), c.P(21.5f, 19f), c.P(21.5f, 8.5f), c.P(11.5f, 8.5f),
                    c.P(9.5f, 6f)
                };
            c.FillPoly(body, c.ColorWithAlpha(0.24f));
            c.StrokePoly(body, true);
            c.StrokeLine(2.5f, 10f, 21.5f, 10f);
            if (open)
            {
                c.StrokeLine(6f, 12f, 17f, 12f);
            }
        }

        /// <summary>
        /// Draws the image using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="photo">The photo</param>
        private static void DrawImage(IconCanvas c, bool photo)
        {
            c.RoundRect(3f, 4.5f, 21f, 19.5f, 2.2f, true);
            c.FillCircle(8.2f, 8.8f, 1.8f);
            c.StrokePoly(new[] {c.P(4.5f, 17.5f), c.P(9f, 12f), c.P(12.5f, 15f), c.P(15f, 12.5f), c.P(19.5f, 17.5f)}, false);
            if (photo)
            {
                c.StrokeLine(3f, 6.5f, 21f, 6.5f);
                c.StrokeLine(6.5f, 4.5f, 6.5f, 6.5f);
            }
        }

        /// <summary>
        /// Draws the sprite sheet using the specified c
        /// </summary>
        /// <param name="c">The </param>
        private static void DrawSpriteSheet(IconCanvas c)
        {
            c.RoundRect(3f, 3f, 21f, 21f, 2f, true);
            c.StrokeLine(12f, 3f, 12f, 21f);
            c.StrokeLine(3f, 12f, 21f, 12f);
            c.FillRect(5.2f, 5.2f, 9.8f, 9.8f, 0.8f, 0.55f);
            c.FillTriangle(c.P(14.5f, 9.3f), c.P(16.2f, 5.8f), c.P(18.5f, 9.3f));
            c.StrokeLine(5.5f, 17.5f, 9.5f, 14f);
            c.StrokeLine(9.5f, 14f, 9.5f, 17.5f);
            c.FillCircle(16f, 16f, 2.1f);
        }

        /// <summary>
        /// Draws the audio using the specified c
        /// </summary>
        /// <param name="c">The </param>
        private static void DrawAudio(IconCanvas c)
        {
            c.FillEllipse(7.5f, 18f, 3.2f, 2.3f);
            c.FillEllipse(16.5f, 15.5f, 3.2f, 2.3f);
            c.StrokeLine(10f, 17.5f, 10f, 6.5f);
            c.StrokeLine(19f, 15f, 19f, 4.5f);
            c.StrokePoly(new[] {c.P(10f, 6.5f), c.P(14f, 7.8f), c.P(19f, 4.5f), c.P(19f, 8.2f), c.P(14f, 11.3f), c.P(10f, 10.2f)}, true);
        }

        /// <summary>
        /// Draws the video using the specified c
        /// </summary>
        /// <param name="c">The </param>
        private static void DrawVideo(IconCanvas c)
        {
            c.RoundRect(2.5f, 5f, 21.5f, 19f, 2.4f, true);
            c.StrokeLine(6.5f, 5f, 6.5f, 19f);
            c.StrokeLine(17.5f, 5f, 17.5f, 19f);
            c.FillTriangle(c.P(9.8f, 8.6f), c.P(15.8f, 12f), c.P(9.8f, 15.4f));
        }

        /// <summary>
        /// Draws the document using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="lines">The lines</param>
        private static void DrawDocument(IconCanvas c, int lines)
        {
            Vector2F[] page = new[]
            {
                c.P(5f, 2.5f), c.P(14f, 2.5f), c.P(19f, 7.5f), c.P(19f, 21.5f), c.P(5f, 21.5f)
            };
            c.FillPoly(page, c.ColorWithAlpha(0.16f));
            c.StrokePoly(page, true);
            c.StrokePoly(new[] {c.P(14f, 2.5f), c.P(14f, 7.5f), c.P(19f, 7.5f)}, false);
            for (int i = 0; i < lines; i++)
            {
                c.StrokeLine(8f, 11f + (i * 3f), 16f - ((i % 2) * 2f), 11f + (i * 3f));
            }
        }

        /// <summary>
        /// Draws the code using the specified c
        /// </summary>
        /// <param name="c">The </param>
        private static void DrawCode(IconCanvas c)
        {
            c.StrokePoly(new[] {c.P(8.5f, 7f), c.P(3.5f, 12f), c.P(8.5f, 17f)}, false);
            c.StrokePoly(new[] {c.P(15.5f, 7f), c.P(20.5f, 12f), c.P(15.5f, 17f)}, false);
            c.StrokeLine(13.5f, 5.5f, 10.5f, 18.5f);
        }

        /// <summary>
        /// Draws the gear using the specified c
        /// </summary>
        /// <param name="c">The </param>
        private static void DrawGear(IconCanvas c)
        {
            c.StrokeCircle(12f, 12f, 4.3f, 12);
            c.StrokeCircle(12f, 12f, 7.5f, 12);
            for (int i = 0; i < 8; i++)
            {
                float angle = (float) (i * Math.PI / 4.0);
                float cos = MathF.Cos(angle);
                float sin = MathF.Sin(angle);
                c.StrokeLine(12f + cos * 7.5f, 12f + sin * 7.5f, 12f + cos * 9.6f, 12f + sin * 9.6f);
            }
        }

        /// <summary>
        /// Draws the font using the specified c
        /// </summary>
        /// <param name="c">The </param>
        private static void DrawFont(IconCanvas c)
        {
            c.StrokePoly(new[] {c.P(5f, 20f), c.P(12f, 4f), c.P(19f, 20f)}, false);
            c.StrokeLine(8f, 14.5f, 16f, 14.5f);
            c.StrokeLine(4f, 20f, 8f, 20f);
            c.StrokeLine(16f, 20f, 20f, 20f);
        }

        /// <summary>
        /// Draws the archive using the specified c
        /// </summary>
        /// <param name="c">The </param>
        private static void DrawArchive(IconCanvas c)
        {
            c.RoundRect(3f, 5f, 21f, 20f, 2f, true);
            c.StrokeLine(3f, 8.5f, 21f, 8.5f);
            c.StrokeLine(10f, 8.5f, 10f, 11f);
            c.StrokeLine(14f, 8.5f, 14f, 11f);
            c.FillRect(10.5f, 13.5f, 13.5f, 17f, 0.8f, 0.55f);
        }

        /// <summary>
        /// Draws the scene using the specified c
        /// </summary>
        /// <param name="c">The </param>
        private static void DrawScene(IconCanvas c)
        {
            c.FillTriangle(c.P(4f, 18f), c.P(9f, 8f), c.P(14f, 18f), 0.25f);
            c.StrokePoly(new[] {c.P(4f, 18f), c.P(9f, 8f), c.P(14f, 18f)}, true);
            c.FillCircle(16.5f, 9f, 2.2f);
            c.StrokeLine(14f, 18f, 21f, 18f);
        }

        /// <summary>
        /// Draws the shader using the specified c
        /// </summary>
        /// <param name="c">The </param>
        private static void DrawShader(IconCanvas c)
        {
            c.RoundRect(2.5f, 4f, 21.5f, 20f, 2f, true);
            for (int i = 0; i < 3; i++)
            {
                float y = 8.2f + (i * 4f);
                c.StrokeLine(5.5f, y, 18.5f, y);
                float knob = i == 0 ? 14f : i == 1 ? 9f : 15.5f;
                c.FillCircle(knob, y, 1.45f);
            }
        }

        /// <summary>
        /// Draws the chip using the specified c
        /// </summary>
        /// <param name="c">The </param>
        private static void DrawChip(IconCanvas c)
        {
            c.RoundRect(6f, 6f, 18f, 18f, 1.5f, true);
            c.FillRect(9f, 9f, 15f, 15f, 1f, 0.35f);
            for (int i = 0; i < 4; i++)
            {
                float t = 8f + (i * 2.67f);
                c.StrokeLine(t, 2.5f, t, 6f);
                c.StrokeLine(t, 18f, t, 21.5f);
                c.StrokeLine(2.5f, t, 6f, t);
                c.StrokeLine(18f, t, 21.5f, t);
            }
        }

        /// <summary>
        /// Draws the chevron using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        /// <param name="direction">The direction</param>
        private static void DrawChevron(IconCanvas c, float dx, float dy, float direction)
        {
            _ = dx;
            _ = dy;
            if (direction < 0)
            {
                c.StrokePoly(new[] {c.P(5.5f, 14f), c.P(12f, 7.5f), c.P(18.5f, 14f)}, false);
                c.StrokeLine(12f, 7.5f, 12f, 19f);
            }
            else
            {
                c.StrokePoly(new[] {c.P(5.5f, 10f), c.P(12f, 16.5f), c.P(18.5f, 10f)}, false);
                c.StrokeLine(12f, 16.5f, 12f, 5f);
            }
        }

        /// <summary>
        /// Draws the refresh using the specified c
        /// </summary>
        /// <param name="c">The </param>
        private static void DrawRefresh(IconCanvas c)
        {
            c.DrawArc(12f, 12f, 7.2f, -55f, 255f, 18);
            c.FillTriangle(c.P(17.8f, 4.5f), c.P(21.5f, 8.5f), c.P(16f, 9.6f));
        }

        /// <summary>
        /// Draws the search using the specified c
        /// </summary>
        /// <param name="c">The </param>
        private static void DrawSearch(IconCanvas c)
        {
            c.StrokeCircle(10f, 10f, 6f, 20);
            c.StrokeLine(14.5f, 14.5f, 20.5f, 20.5f);
        }

        /// <summary>
        /// Draws the cross using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="radius">The radius</param>
        private static void DrawCross(IconCanvas c, float radius)
        {
            c.StrokeLine(12f - radius, 12f - radius, 12f + radius, 12f + radius);
            c.StrokeLine(12f + radius, 12f - radius, 12f - radius, 12f + radius);
        }

        /// <summary>
        /// Draws the grid using the specified c
        /// </summary>
        /// <param name="c">The </param>
        private static void DrawGrid(IconCanvas c)
        {
            c.RoundRect(4f, 4f, 10.5f, 10.5f, 1f, true);
            c.RoundRect(13.5f, 4f, 20f, 10.5f, 1f, true);
            c.RoundRect(4f, 13.5f, 10.5f, 20f, 1f, true);
            c.RoundRect(13.5f, 13.5f, 20f, 20f, 1f, true);
        }

        /// <summary>
        /// Draws the list icon using the specified c
        /// </summary>
        /// <param name="c">The </param>
        private static void DrawListIcon(IconCanvas c)
        {
            for (int i = 0; i < 3; i++)
            {
                float y = 7f + (i * 5f);
                c.FillCircle(5.5f, y, 1.3f);
                c.StrokeLine(9f, y, 20f, y);
            }
        }

        /// <summary>
        /// Draws the plus using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="radius">The radius</param>
        private static void DrawPlus(IconCanvas c, float x, float y, float radius)
        {
            c.StrokeLine(x - radius, y, x + radius, y);
            c.StrokeLine(x, y - radius, x, y + radius);
        }

        /// <summary>
        /// Draws the save using the specified c
        /// </summary>
        /// <param name="c">The </param>
        private static void DrawSave(IconCanvas c)
        {
            c.RoundRect(3.5f, 3.5f, 20.5f, 20.5f, 2f, true);
            c.StrokeRect(7f, 3.5f, 16f, 9f);
            c.StrokeRect(6.5f, 13f, 17.5f, 20.5f);
            c.FillRect(9f, 15.2f, 15f, 16.6f, 0.5f, 0.6f);
        }

        /// <summary>
        /// Draws the play using the specified c
        /// </summary>
        /// <param name="c">The </param>
        private static void DrawPlay(IconCanvas c)
        {
            c.FillTriangle(c.P(8f, 5f), c.P(19.5f, 12f), c.P(8f, 19f));
        }

        /// <summary>
        /// Draws the speaker using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="withWaves">The with waves</param>
        private static void DrawSpeaker(IconCanvas c, bool withWaves)
        {
            c.FillPoly(new[] {c.P(3f, 9.5f), c.P(6.5f, 9.5f), c.P(11.5f, 5f), c.P(11.5f, 19f), c.P(6.5f, 14.5f), c.P(3f, 14.5f)});
            if (withWaves)
            {
                c.DrawArc(11.5f, 12f, 4.2f, -55f, 55f, 10);
                c.DrawArc(11.5f, 12f, 7.4f, -55f, 55f, 10);
            }
            else
            {
                c.StrokeLine(14f, 8.5f, 20.5f, 15.5f);
                c.StrokeLine(20.5f, 8.5f, 14f, 15.5f);
            }
        }

        /// <summary>
        /// Draws the loop using the specified c
        /// </summary>
        /// <param name="c">The </param>
        private static void DrawLoop(IconCanvas c)
        {
            c.StrokePoly(new[] {c.P(6f, 8f), c.P(17f, 8f), c.P(20f, 11f), c.P(20f, 14f)}, false);
            c.FillTriangle(c.P(4.5f, 8f), c.P(8.5f, 5.5f), c.P(8.5f, 10.5f));
            c.StrokePoly(new[] {c.P(18f, 16f), c.P(7f, 16f), c.P(4f, 13f), c.P(4f, 10f)}, false);
            c.FillTriangle(c.P(19.5f, 16f), c.P(15.5f, 13.5f), c.P(15.5f, 18.5f));
        }

        /// <summary>
        /// Draws the zoom using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="plus">The plus</param>
        private static void DrawZoom(IconCanvas c, bool plus)
        {
            c.StrokeCircle(10f, 10f, 5.6f, 20);
            c.StrokeLine(14.2f, 14.2f, 20.5f, 20.5f);
            c.StrokeLine(7.2f, 10f, 12.8f, 10f);
            if (plus)
            {
                c.StrokeLine(10f, 7.2f, 10f, 12.8f);
            }
        }

        /// <summary>
        /// Draws the fit using the specified c
        /// </summary>
        /// <param name="c">The </param>
        private static void DrawFit(IconCanvas c)
        {
            c.StrokePoly(new[] {c.P(4f, 9f), c.P(4f, 4f), c.P(9f, 4f)}, false);
            c.StrokePoly(new[] {c.P(15f, 4f), c.P(20f, 4f), c.P(20f, 9f)}, false);
            c.StrokePoly(new[] {c.P(20f, 15f), c.P(20f, 20f), c.P(15f, 20f)}, false);
            c.StrokePoly(new[] {c.P(9f, 20f), c.P(4f, 20f), c.P(4f, 15f)}, false);
            c.StrokeRect(8.5f, 8.5f, 15.5f, 15.5f);
        }

        /// <summary>
        /// Draws the checker using the specified c
        /// </summary>
        /// <param name="c">The </param>
        private static void DrawChecker(IconCanvas c)
        {
            c.StrokeRect(3.5f, 3.5f, 20.5f, 20.5f);
            c.FillRect(3.5f, 3.5f, 12f, 12f, 0f, 0.45f);
            c.FillRect(12f, 12f, 20.5f, 20.5f, 0f, 0.45f);
            c.FillRect(12f, 3.5f, 20.5f, 12f, 0f, 0.16f);
            c.FillRect(3.5f, 12f, 12f, 20.5f, 0f, 0.16f);
        }

        /// <summary>
        /// Draws the assign using the specified c
        /// </summary>
        /// <param name="c">The </param>
        private static void DrawAssign(IconCanvas c)
        {
            c.RoundRect(3.5f, 4f, 14f, 20f, 2f, true);
            c.StrokeLine(8f, 12f, 21f, 12f);
            c.FillTriangle(c.P(21.5f, 12f), c.P(16.5f, 8.5f), c.P(16.5f, 15.5f));
        }

        /// <summary>
        /// Draws the trash using the specified c
        /// </summary>
        /// <param name="c">The </param>
        private static void DrawTrash(IconCanvas c)
        {
            c.StrokeLine(4.5f, 7f, 19.5f, 7f);
            c.StrokePoly(new[] {c.P(9f, 7f), c.P(9.5f, 4f), c.P(14.5f, 4f), c.P(15f, 7f)}, false);
            c.StrokePoly(new[] {c.P(6.5f, 7f), c.P(7.5f, 20.5f), c.P(16.5f, 20.5f), c.P(17.5f, 7f)}, false);
            c.StrokeLine(10f, 10.5f, 10.5f, 17.5f);
            c.StrokeLine(14f, 10.5f, 13.5f, 17.5f);
        }

        /// <summary>
        /// Draws the circle symbol using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="info">The info</param>
        private static void DrawCircleSymbol(IconCanvas c, bool info)
        {
            c.StrokeCircle(12f, 12f, 8.5f, 24);
            if (info)
            {
                c.FillCircle(12f, 7.8f, 1.15f);
                c.StrokeLine(12f, 11f, 12f, 17f);
            }
            else
            {
                c.StrokeLine(8.5f, 8.5f, 15.5f, 15.5f);
                c.StrokeLine(15.5f, 8.5f, 8.5f, 15.5f);
            }
        }

        /// <summary>
        /// Draws the warning using the specified c
        /// </summary>
        /// <param name="c">The </param>
        private static void DrawWarning(IconCanvas c)
        {
            c.StrokePoly(new[] {c.P(12f, 3.5f), c.P(21.5f, 20f), c.P(2.5f, 20f)}, true);
            c.StrokeLine(12f, 8.5f, 12f, 14.5f);
            c.FillCircle(12f, 17.2f, 1.2f);
        }

        /// <summary>
        /// Draws the check using the specified c
        /// </summary>
        /// <param name="c">The </param>
        private static void DrawCheck(IconCanvas c)
        {
            c.StrokePoly(new[] {c.P(4.5f, 12.5f), c.P(9.5f, 17.5f), c.P(19.5f, 6.5f)}, false);
        }

        /// <summary>
        /// Draws the camera using the specified c
        /// </summary>
        /// <param name="c">The </param>
        private static void DrawCamera(IconCanvas c)
        {
            c.RoundRect(3f, 7f, 21f, 19f, 2f, true);
            c.StrokePoly(new[] {c.P(7f, 7f), c.P(8.5f, 4f), c.P(15.5f, 4f), c.P(17f, 7f)}, false);
            c.StrokeCircle(12f, 13f, 4f, 16);
            c.FillCircle(12f, 13f, 1.4f);
        }

        /// <summary>
        /// The icon canvas
        /// </summary>
        private readonly struct IconCanvas
        {
            /// <summary>
            /// The draw list
            /// </summary>
            private readonly ImDrawListPtr _drawList;
            /// <summary>
            /// The origin
            /// </summary>
            private readonly float _originX;
            /// <summary>
            /// The origin
            /// </summary>
            private readonly float _originY;
            /// <summary>
            /// The unit
            /// </summary>
            private readonly float _unit;
            /// <summary>
            /// The thickness
            /// </summary>
            private readonly float _thickness;
            /// <summary>
            /// Gets the value of the color
            /// </summary>
            public uint Color { get; }

            /// <summary>
            /// Initializes a new instance of the <see cref="IconCanvas"/> class
            /// </summary>
            /// <param name="drawList">The draw list</param>
            /// <param name="originX">The origin</param>
            /// <param name="originY">The origin</param>
            /// <param name="unit">The unit</param>
            /// <param name="color">The color</param>
            /// <param name="thickness">The thickness</param>
            public IconCanvas(ImDrawListPtr drawList, float originX, float originY, float unit, uint color, float thickness)
            {
                _drawList = drawList;
                _originX = originX;
                _originY = originY;
                _unit = unit;
                _thickness = thickness;
                Color = color;
            }

            /// <summary>
            /// Ps the x
            /// </summary>
            /// <param name="x">The </param>
            /// <param name="y">The </param>
            /// <returns>The vector</returns>
            public Vector2F P(float x, float y) => new Vector2F(_originX + (x * _unit), _originY + (y * _unit));

            /// <summary>
            /// Colors the with alpha using the specified alpha
            /// </summary>
            /// <param name="alpha">The alpha</param>
            /// <returns>The uint</returns>
            public uint ColorWithAlpha(float alpha)
            {
                uint baseColor = Color;
                uint a = (baseColor >> 24) & 0xFF;
                return (baseColor & 0x00FFFFFF) | ((uint) Math.Clamp((int) (a * alpha), 0, 255) << 24);
            }

            /// <summary>
            /// Strokes the line using the specified x 1
            /// </summary>
            /// <param name="x1">The </param>
            /// <param name="y1">The </param>
            /// <param name="x2">The </param>
            /// <param name="y2">The </param>
            public void StrokeLine(float x1, float y1, float x2, float y2)
            {
                _drawList.AddLine(P(x1, y1), P(x2, y2), Color, _thickness);
            }

            /// <summary>
            /// Fills the rect using the specified x 1
            /// </summary>
            /// <param name="x1">The </param>
            /// <param name="y1">The </param>
            /// <param name="x2">The </param>
            /// <param name="y2">The </param>
            /// <param name="rounding">The rounding</param>
            /// <param name="alpha">The alpha</param>
            public void FillRect(float x1, float y1, float x2, float y2, float rounding = 0f, float alpha = 1f)
            {
                _drawList.AddRectFilled(P(x1, y1), P(x2, y2), alpha >= 1f ? Color : ColorWithAlpha(alpha), rounding * _unit);
            }

            /// <summary>
            /// Strokes the rect using the specified x 1
            /// </summary>
            /// <param name="x1">The </param>
            /// <param name="y1">The </param>
            /// <param name="x2">The </param>
            /// <param name="y2">The </param>
            /// <param name="rounding">The rounding</param>
            public void StrokeRect(float x1, float y1, float x2, float y2, float rounding = 0f)
            {
                _drawList.AddRect(P(x1, y1), P(x2, y2), Color, rounding * _unit, ImDrawFlags.None, _thickness);
            }

            /// <summary>
            /// Rounds the rect using the specified x 1
            /// </summary>
            /// <param name="x1">The </param>
            /// <param name="y1">The </param>
            /// <param name="x2">The </param>
            /// <param name="y2">The </param>
            /// <param name="rounding">The rounding</param>
            /// <param name="stroke">The stroke</param>
            public void RoundRect(float x1, float y1, float x2, float y2, float rounding, bool stroke)
            {
                Vector2F[] points =
                {
                    P(x1 + rounding, y1), P(x2 - rounding, y1), P(x2, y1 + rounding), P(x2, y2 - rounding),
                    P(x2 - rounding, y2), P(x1 + rounding, y2), P(x1, y2 - rounding), P(x1, y1 + rounding)
                };
                if (stroke)
                {
                    StrokePoly(points, true);
                }
            }

            /// <summary>
            /// Fills the circle using the specified x
            /// </summary>
            /// <param name="x">The </param>
            /// <param name="y">The </param>
            /// <param name="radius">The radius</param>
            public void FillCircle(float x, float y, float radius)
            {
                _drawList.AddCircleFilled(P(x, y), radius * _unit, Color, 16);
            }

            /// <summary>
            /// Strokes the circle using the specified x
            /// </summary>
            /// <param name="x">The </param>
            /// <param name="y">The </param>
            /// <param name="radius">The radius</param>
            /// <param name="segments">The segments</param>
            public void StrokeCircle(float x, float y, float radius, int segments = 16)
            {
                _drawList.AddCircle(P(x, y), radius * _unit, Color, segments, _thickness);
            }

            /// <summary>
            /// Fills the ellipse using the specified x
            /// </summary>
            /// <param name="x">The </param>
            /// <param name="y">The </param>
            /// <param name="radiusX">The radius</param>
            /// <param name="radiusY">The radius</param>
            public void FillEllipse(float x, float y, float radiusX, float radiusY)
            {
                Vector2F center = P(x, y);
                const int segments = 14;
                Vector2F previous = new Vector2F(center.X + (radiusX * _unit), center.Y);
                for (int i = 1; i <= segments; i++)
                {
                    float angle = (float) (i * Math.PI * 2.0 / segments);
                    Vector2F next = new Vector2F(center.X + (MathF.Cos(angle) * radiusX * _unit), center.Y + (MathF.Sin(angle) * radiusY * _unit));
                    _drawList.AddTriangleFilled(center, previous, next, Color);
                    previous = next;
                }
            }

            /// <summary>
            /// Fills the triangle using the specified a
            /// </summary>
            /// <param name="a">The </param>
            /// <param name="b">The </param>
            /// <param name="c">The </param>
            /// <param name="alpha">The alpha</param>
            public void FillTriangle(Vector2F a, Vector2F b, Vector2F c, float alpha = 1f)
            {
                _drawList.AddTriangleFilled(a, b, c, alpha >= 1f ? Color : ColorWithAlpha(alpha));
            }

            /// <summary>
            /// Fills the triangle using the specified ax
            /// </summary>
            /// <param name="ax">The ax</param>
            /// <param name="ay">The ay</param>
            /// <param name="bx">The bx</param>
            /// <param name="by">The by</param>
            /// <param name="cx">The cx</param>
            /// <param name="cy">The cy</param>
            public void FillTriangle(float ax, float ay, float bx, float by, float cx, float cy)
            {
                _drawList.AddTriangleFilled(P(ax, ay), P(bx, by), P(cx, cy), Color);
            }

            /// <summary>
            /// Fills the poly using the specified points
            /// </summary>
            /// <param name="points">The points</param>
            /// <param name="alpha">The alpha</param>
            public void FillPoly(Vector2F[] points, float alpha = 1f)
            {
                int[] triangles = TriangulatePolygon(points, out int triangleCount);
                if (triangleCount <= 0)
                {
                    return;
                }

                uint color = alpha >= 1f ? Color : ColorWithAlpha(alpha);
                Vector2F uv = ImGui.GetFontTexUvWhitePixel();
                // Raw non-anti-aliased interior triangles avoid overlapping alpha seams between
                // adjacent triangles; the outline stroke supplies the crisp icon silhouette.
                _drawList.PrimReserve(triangleCount * 3, triangleCount * 3);
                for (int i = 0; i < triangleCount; i++)
                {
                    _drawList.PrimVtx(points[triangles[(i * 3)]], uv, color);
                    _drawList.PrimVtx(points[triangles[(i * 3) + 1]], uv, color);
                    _drawList.PrimVtx(points[triangles[(i * 3) + 2]], uv, color);
                }
            }

            /// <summary>
            /// Strokes the poly using the specified points
            /// </summary>
            /// <param name="points">The points</param>
            /// <param name="closed">The closed</param>
            public void StrokePoly(Vector2F[] points, bool closed)
            {
                if (points.Length < 2)
                {
                    return;
                }

                if (points.Length == 2)
                {
                    _drawList.AddLine(points[0], points[1], Color, _thickness);
                    return;
                }

                _drawList.AddPolyline(ref points[0], points.Length, Color,
                    closed ? ImDrawFlags.Closed : ImDrawFlags.None, _thickness);
            }

            /// <summary>
            /// Draws the arc using the specified center x
            /// </summary>
            /// <param name="centerX">The center</param>
            /// <param name="centerY">The center</param>
            /// <param name="radius">The radius</param>
            /// <param name="startDegrees">The start degrees</param>
            /// <param name="endDegrees">The end degrees</param>
            /// <param name="segments">The segments</param>
            public void DrawArc(float centerX, float centerY, float radius, float startDegrees, float endDegrees, int segments)
            {
                Vector2F previous = new Vector2F();
                for (int i = 0; i <= segments; i++)
                {
                    float t = i / (float) segments;
                    float angle = (startDegrees + ((endDegrees - startDegrees) * t)) * MathF.PI / 180f;
                    Vector2F point = P(centerX + (MathF.Cos(angle) * radius), centerY + (MathF.Sin(angle) * radius));
                    if (i > 0)
                    {
                        _drawList.AddLine(previous, point, Color, _thickness);
                    }

                    previous = point;
                }
            }
        }
    }
}
