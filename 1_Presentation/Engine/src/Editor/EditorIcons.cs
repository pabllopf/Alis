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
        Folder,
        FolderOpen,
        File,
        Image,
        Sprite,
        SpriteSheet,
        Photo,
        Audio,
        Video,
        Text,
        Code,
        Config,
        Font,
        Archive,
        Scene,
        Shader,
        Binary,
        Unknown,
        Up,
        Refresh,
        Search,
        Clear,
        Grid,
        List,
        Plus,
        FolderPlus,
        Save,
        Play,
        Pause,
        Stop,
        Previous,
        Next,
        Volume,
        Mute,
        Loop,
        ZoomIn,
        ZoomOut,
        Fit,
        Checker,
        Assign,
        Trash,
        Info,
        Warning,
        Error,
        Check,
        Close,
        Camera
    }

    /// <summary>
    ///     Renders a crisp, self-contained vector icon suite with ImDrawList primitives.
    ///     No external image atlas or icon font is required, so the icons work on desktop and WebGL2.
    /// </summary>
    public static class EditorIcons
    {
        private static readonly Vector4F Neutral = EditorTheme.TextPrimary;
        private static readonly Vector4F Muted = EditorTheme.TextMuted;
        private static readonly Vector4F Blue = EditorTheme.Accent;
        private static readonly Vector4F Cyan = EditorTheme.Cyan;
        private static readonly Vector4F Green = EditorTheme.Success;
        private static readonly Vector4F Amber = EditorTheme.Warning;
        private static readonly Vector4F Orange = EditorTheme.Orange;
        private static readonly Vector4F Purple = EditorTheme.Purple;
        private static readonly Vector4F Pink = EditorTheme.Pink;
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

        private static bool IsAudioExtension(string extension)
        {
            return extension == ".wav" || extension == ".mp3" || extension == ".ogg" || extension == ".flac" ||
                   extension == ".m4a" || extension == ".aac" || extension == ".aiff" || extension == ".aif" ||
                   extension == ".wma" || extension == ".midi" || extension == ".mid";
        }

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

        private static void DrawAudio(IconCanvas c)
        {
            c.FillEllipse(7.5f, 18f, 3.2f, 2.3f);
            c.FillEllipse(16.5f, 15.5f, 3.2f, 2.3f);
            c.StrokeLine(10f, 17.5f, 10f, 6.5f);
            c.StrokeLine(19f, 15f, 19f, 4.5f);
            c.StrokePoly(new[] {c.P(10f, 6.5f), c.P(14f, 7.8f), c.P(19f, 4.5f), c.P(19f, 8.2f), c.P(14f, 11.3f), c.P(10f, 10.2f)}, true);
        }

        private static void DrawVideo(IconCanvas c)
        {
            c.RoundRect(2.5f, 5f, 21.5f, 19f, 2.4f, true);
            c.StrokeLine(6.5f, 5f, 6.5f, 19f);
            c.StrokeLine(17.5f, 5f, 17.5f, 19f);
            c.FillTriangle(c.P(9.8f, 8.6f), c.P(15.8f, 12f), c.P(9.8f, 15.4f));
        }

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

        private static void DrawCode(IconCanvas c)
        {
            c.StrokePoly(new[] {c.P(8.5f, 7f), c.P(3.5f, 12f), c.P(8.5f, 17f)}, false);
            c.StrokePoly(new[] {c.P(15.5f, 7f), c.P(20.5f, 12f), c.P(15.5f, 17f)}, false);
            c.StrokeLine(13.5f, 5.5f, 10.5f, 18.5f);
        }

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

        private static void DrawFont(IconCanvas c)
        {
            c.StrokePoly(new[] {c.P(5f, 20f), c.P(12f, 4f), c.P(19f, 20f)}, false);
            c.StrokeLine(8f, 14.5f, 16f, 14.5f);
            c.StrokeLine(4f, 20f, 8f, 20f);
            c.StrokeLine(16f, 20f, 20f, 20f);
        }

        private static void DrawArchive(IconCanvas c)
        {
            c.RoundRect(3f, 5f, 21f, 20f, 2f, true);
            c.StrokeLine(3f, 8.5f, 21f, 8.5f);
            c.StrokeLine(10f, 8.5f, 10f, 11f);
            c.StrokeLine(14f, 8.5f, 14f, 11f);
            c.FillRect(10.5f, 13.5f, 13.5f, 17f, 0.8f, 0.55f);
        }

        private static void DrawScene(IconCanvas c)
        {
            c.FillTriangle(c.P(4f, 18f), c.P(9f, 8f), c.P(14f, 18f), 0.25f);
            c.StrokePoly(new[] {c.P(4f, 18f), c.P(9f, 8f), c.P(14f, 18f)}, true);
            c.FillCircle(16.5f, 9f, 2.2f);
            c.StrokeLine(14f, 18f, 21f, 18f);
        }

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

        private static void DrawRefresh(IconCanvas c)
        {
            c.DrawArc(12f, 12f, 7.2f, -55f, 255f, 18);
            c.FillTriangle(c.P(17.8f, 4.5f), c.P(21.5f, 8.5f), c.P(16f, 9.6f));
        }

        private static void DrawSearch(IconCanvas c)
        {
            c.StrokeCircle(10f, 10f, 6f, 20);
            c.StrokeLine(14.5f, 14.5f, 20.5f, 20.5f);
        }

        private static void DrawCross(IconCanvas c, float radius)
        {
            c.StrokeLine(12f - radius, 12f - radius, 12f + radius, 12f + radius);
            c.StrokeLine(12f + radius, 12f - radius, 12f - radius, 12f + radius);
        }

        private static void DrawGrid(IconCanvas c)
        {
            c.RoundRect(4f, 4f, 10.5f, 10.5f, 1f, true);
            c.RoundRect(13.5f, 4f, 20f, 10.5f, 1f, true);
            c.RoundRect(4f, 13.5f, 10.5f, 20f, 1f, true);
            c.RoundRect(13.5f, 13.5f, 20f, 20f, 1f, true);
        }

        private static void DrawListIcon(IconCanvas c)
        {
            for (int i = 0; i < 3; i++)
            {
                float y = 7f + (i * 5f);
                c.FillCircle(5.5f, y, 1.3f);
                c.StrokeLine(9f, y, 20f, y);
            }
        }

        private static void DrawPlus(IconCanvas c, float x, float y, float radius)
        {
            c.StrokeLine(x - radius, y, x + radius, y);
            c.StrokeLine(x, y - radius, x, y + radius);
        }

        private static void DrawSave(IconCanvas c)
        {
            c.RoundRect(3.5f, 3.5f, 20.5f, 20.5f, 2f, true);
            c.StrokeRect(7f, 3.5f, 16f, 9f);
            c.StrokeRect(6.5f, 13f, 17.5f, 20.5f);
            c.FillRect(9f, 15.2f, 15f, 16.6f, 0.5f, 0.6f);
        }

        private static void DrawPlay(IconCanvas c)
        {
            c.FillTriangle(c.P(8f, 5f), c.P(19.5f, 12f), c.P(8f, 19f));
        }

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

        private static void DrawLoop(IconCanvas c)
        {
            c.StrokePoly(new[] {c.P(6f, 8f), c.P(17f, 8f), c.P(20f, 11f), c.P(20f, 14f)}, false);
            c.FillTriangle(c.P(4.5f, 8f), c.P(8.5f, 5.5f), c.P(8.5f, 10.5f));
            c.StrokePoly(new[] {c.P(18f, 16f), c.P(7f, 16f), c.P(4f, 13f), c.P(4f, 10f)}, false);
            c.FillTriangle(c.P(19.5f, 16f), c.P(15.5f, 13.5f), c.P(15.5f, 18.5f));
        }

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

        private static void DrawFit(IconCanvas c)
        {
            c.StrokePoly(new[] {c.P(4f, 9f), c.P(4f, 4f), c.P(9f, 4f)}, false);
            c.StrokePoly(new[] {c.P(15f, 4f), c.P(20f, 4f), c.P(20f, 9f)}, false);
            c.StrokePoly(new[] {c.P(20f, 15f), c.P(20f, 20f), c.P(15f, 20f)}, false);
            c.StrokePoly(new[] {c.P(9f, 20f), c.P(4f, 20f), c.P(4f, 15f)}, false);
            c.StrokeRect(8.5f, 8.5f, 15.5f, 15.5f);
        }

        private static void DrawChecker(IconCanvas c)
        {
            c.StrokeRect(3.5f, 3.5f, 20.5f, 20.5f);
            c.FillRect(3.5f, 3.5f, 12f, 12f, 0f, 0.45f);
            c.FillRect(12f, 12f, 20.5f, 20.5f, 0f, 0.45f);
            c.FillRect(12f, 3.5f, 20.5f, 12f, 0f, 0.16f);
            c.FillRect(3.5f, 12f, 12f, 20.5f, 0f, 0.16f);
        }

        private static void DrawAssign(IconCanvas c)
        {
            c.RoundRect(3.5f, 4f, 14f, 20f, 2f, true);
            c.StrokeLine(8f, 12f, 21f, 12f);
            c.FillTriangle(c.P(21.5f, 12f), c.P(16.5f, 8.5f), c.P(16.5f, 15.5f));
        }

        private static void DrawTrash(IconCanvas c)
        {
            c.StrokeLine(4.5f, 7f, 19.5f, 7f);
            c.StrokePoly(new[] {c.P(9f, 7f), c.P(9.5f, 4f), c.P(14.5f, 4f), c.P(15f, 7f)}, false);
            c.StrokePoly(new[] {c.P(6.5f, 7f), c.P(7.5f, 20.5f), c.P(16.5f, 20.5f), c.P(17.5f, 7f)}, false);
            c.StrokeLine(10f, 10.5f, 10.5f, 17.5f);
            c.StrokeLine(14f, 10.5f, 13.5f, 17.5f);
        }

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

        private static void DrawWarning(IconCanvas c)
        {
            c.StrokePoly(new[] {c.P(12f, 3.5f), c.P(21.5f, 20f), c.P(2.5f, 20f)}, true);
            c.StrokeLine(12f, 8.5f, 12f, 14.5f);
            c.FillCircle(12f, 17.2f, 1.2f);
        }

        private static void DrawCheck(IconCanvas c)
        {
            c.StrokePoly(new[] {c.P(4.5f, 12.5f), c.P(9.5f, 17.5f), c.P(19.5f, 6.5f)}, false);
        }

        private static void DrawCamera(IconCanvas c)
        {
            c.RoundRect(3f, 7f, 21f, 19f, 2f, true);
            c.StrokePoly(new[] {c.P(7f, 7f), c.P(8.5f, 4f), c.P(15.5f, 4f), c.P(17f, 7f)}, false);
            c.StrokeCircle(12f, 13f, 4f, 16);
            c.FillCircle(12f, 13f, 1.4f);
        }

        private readonly struct IconCanvas
        {
            private readonly ImDrawListPtr _drawList;
            private readonly float _originX;
            private readonly float _originY;
            private readonly float _unit;
            private readonly float _thickness;
            public uint Color { get; }

            public IconCanvas(ImDrawListPtr drawList, float originX, float originY, float unit, uint color, float thickness)
            {
                _drawList = drawList;
                _originX = originX;
                _originY = originY;
                _unit = unit;
                _thickness = thickness;
                Color = color;
            }

            public Vector2F P(float x, float y) => new Vector2F(_originX + (x * _unit), _originY + (y * _unit));

            public uint ColorWithAlpha(float alpha)
            {
                uint baseColor = Color;
                uint a = (baseColor >> 24) & 0xFF;
                return (baseColor & 0x00FFFFFF) | ((uint) Math.Clamp((int) (a * alpha), 0, 255) << 24);
            }

            public void StrokeLine(float x1, float y1, float x2, float y2)
            {
                _drawList.AddLine(P(x1, y1), P(x2, y2), Color, _thickness);
            }

            public void FillRect(float x1, float y1, float x2, float y2, float rounding = 0f, float alpha = 1f)
            {
                _drawList.AddRectFilled(P(x1, y1), P(x2, y2), alpha >= 1f ? Color : ColorWithAlpha(alpha), rounding * _unit);
            }

            public void StrokeRect(float x1, float y1, float x2, float y2, float rounding = 0f)
            {
                _drawList.AddRect(P(x1, y1), P(x2, y2), Color, rounding * _unit, ImDrawFlags.None, _thickness);
            }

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

            public void FillCircle(float x, float y, float radius)
            {
                _drawList.AddCircleFilled(P(x, y), radius * _unit, Color, 16);
            }

            public void StrokeCircle(float x, float y, float radius, int segments = 16)
            {
                _drawList.AddCircle(P(x, y), radius * _unit, Color, segments, _thickness);
            }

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

            public void FillTriangle(Vector2F a, Vector2F b, Vector2F c, float alpha = 1f)
            {
                _drawList.AddTriangleFilled(a, b, c, alpha >= 1f ? Color : ColorWithAlpha(alpha));
            }

            public void FillTriangle(float ax, float ay, float bx, float by, float cx, float cy)
            {
                _drawList.AddTriangleFilled(P(ax, ay), P(bx, by), P(cx, cy), Color);
            }

            public void FillPoly(Vector2F[] points, float alpha = 1f)
            {
                if (points.Length < 3)
                {
                    return;
                }

                uint color = alpha >= 1f ? Color : ColorWithAlpha(alpha);
                for (int i = 1; i < points.Length - 1; i++)
                {
                    _drawList.AddTriangleFilled(points[0], points[i], points[i + 1], color);
                }
            }

            public void StrokePoly(Vector2F[] points, bool closed)
            {
                if (points.Length < 2)
                {
                    return;
                }

                for (int i = 0; i < points.Length - 1; i++)
                {
                    _drawList.AddLine(points[i], points[i + 1], Color, _thickness);
                }

                if (closed)
                {
                    _drawList.AddLine(points[points.Length - 1], points[0], Color, _thickness);
                }
            }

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
