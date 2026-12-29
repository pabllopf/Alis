using System;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Presentation metadata for selectable GameObject icons used by the Inspector picker and
    ///     the Hierarchy rows.
    /// </summary>
    public static class GameObjectIcons
    {
        /// <summary>Icons offered by the Inspector GameObject icon picker.</summary>
        public static readonly SceneObjectIcon[] Options =
        {
            SceneObjectIcon.Auto,
            SceneObjectIcon.Cube,
            SceneObjectIcon.Circle,
            SceneObjectIcon.Triangle,
            SceneObjectIcon.Capsule,
            SceneObjectIcon.Sprite,
            SceneObjectIcon.Image,
            SceneObjectIcon.Audio,
            SceneObjectIcon.Video,
            SceneObjectIcon.Text,
            SceneObjectIcon.Script,
            SceneObjectIcon.Config,
            SceneObjectIcon.Scene,
            SceneObjectIcon.Camera,
            SceneObjectIcon.Player,
            SceneObjectIcon.Enemy,
            SceneObjectIcon.Item,
            SceneObjectIcon.Light,
            SceneObjectIcon.Heart,
            SceneObjectIcon.Star,
            SceneObjectIcon.Flag
        };

        /// <summary>Returns the localized display label for an icon.</summary>
        public static string Label(SceneObjectIcon icon)
        {
            return Loc.T(icon == SceneObjectIcon.Auto ? "Auto" : icon.ToString());
        }

        /// <summary>Returns the FontAwesome glyph used by Hierarchy rows, or empty for Auto.</summary>
        public static string GetGlyph(SceneObjectIcon icon)
        {
            switch (icon)
            {
                case SceneObjectIcon.Auto:
                    return string.Empty;
                case SceneObjectIcon.Cube:
                    return FontAwesome5.Cube;
                case SceneObjectIcon.Circle:
                    return FontAwesome5.Circle;
                case SceneObjectIcon.Triangle:
                    return FontAwesome5.CaretUp;
                case SceneObjectIcon.Capsule:
                    return FontAwesome5.Shapes;
                case SceneObjectIcon.Sprite:
                    return FontAwesome5.Image;
                case SceneObjectIcon.Image:
                    return FontAwesome5.Image;
                case SceneObjectIcon.Audio:
                    return FontAwesome5.Music;
                case SceneObjectIcon.Video:
                    return FontAwesome5.Film;
                case SceneObjectIcon.Text:
                    return FontAwesome5.Font;
                case SceneObjectIcon.Script:
                    return FontAwesome5.Code;
                case SceneObjectIcon.Config:
                    return FontAwesome5.Cog;
                case SceneObjectIcon.Scene:
                    return FontAwesome5.ProjectDiagram;
                case SceneObjectIcon.Camera:
                    return FontAwesome5.Camera;
                case SceneObjectIcon.Player:
                    return FontAwesome5.User;
                case SceneObjectIcon.Enemy:
                    return FontAwesome5.Skull;
                case SceneObjectIcon.Item:
                    return FontAwesome5.Gem;
                case SceneObjectIcon.Light:
                    return FontAwesome5.Lightbulb;
                case SceneObjectIcon.Heart:
                    return FontAwesome5.Heart;
                case SceneObjectIcon.Star:
                    return FontAwesome5.Star;
                case SceneObjectIcon.Flag:
                    return FontAwesome5.Flag;
                default:
                    return FontAwesome5.Cube;
            }
        }

        /// <summary>Returns the semantic color used for an icon.</summary>
        public static Vector4F ColorFor(SceneObjectIcon icon)
        {
            switch (icon)
            {
                case SceneObjectIcon.Auto:
                case SceneObjectIcon.Cube:
                    return EditorTheme.TextSecondary;
                case SceneObjectIcon.Circle:
                case SceneObjectIcon.Triangle:
                case SceneObjectIcon.Capsule:
                    return EditorTheme.Cyan;
                case SceneObjectIcon.Sprite:
                    return EditorTheme.Pink;
                case SceneObjectIcon.Image:
                    return EditorTheme.Cyan;
                case SceneObjectIcon.Audio:
                case SceneObjectIcon.Flag:
                    return EditorTheme.Success;
                case SceneObjectIcon.Video:
                    return EditorTheme.Orange;
                case SceneObjectIcon.Text:
                    return EditorTheme.TextPrimary;
                case SceneObjectIcon.Script:
                    return EditorTheme.Purple;
                case SceneObjectIcon.Config:
                case SceneObjectIcon.Player:
                    return EditorTheme.Accent;
                case SceneObjectIcon.Scene:
                case SceneObjectIcon.Enemy:
                case SceneObjectIcon.Heart:
                    return EditorTheme.Error;
                case SceneObjectIcon.Camera:
                    return EditorTheme.Cyan;
                case SceneObjectIcon.Item:
                case SceneObjectIcon.Star:
                    return EditorTheme.Gold;
                case SceneObjectIcon.Light:
                    return EditorTheme.Warning;
                default:
                    return EditorTheme.TextSecondary;
            }
        }

        /// <summary>Draws the selected GameObject icon into a screen rectangle.</summary>
        public static void Draw(ImDrawListPtr drawList, SceneObjectIcon icon, Vector2F min, Vector2F max,
            Vector4F? colorOverride = null)
        {
            Vector4F baseColor = colorOverride ?? ColorFor(icon);
            uint color = ImGui.GetColorU32(baseColor);
            SceneObjectIcon resolved = icon == SceneObjectIcon.Auto ? SceneObjectIcon.Cube : icon;
            switch (resolved)
            {
                case SceneObjectIcon.Cube:
                    DrawCube(drawList, min, max, baseColor);
                    return;
                case SceneObjectIcon.Sprite:
                    EditorIcons.Draw(drawList, EditorIconKind.Sprite, min, max, color);
                    return;
                case SceneObjectIcon.Image:
                    EditorIcons.Draw(drawList, EditorIconKind.Image, min, max, color);
                    return;
                case SceneObjectIcon.Audio:
                    EditorIcons.Draw(drawList, EditorIconKind.Audio, min, max, color);
                    return;
                case SceneObjectIcon.Video:
                    EditorIcons.Draw(drawList, EditorIconKind.Video, min, max, color);
                    return;
                case SceneObjectIcon.Text:
                    EditorIcons.Draw(drawList, EditorIconKind.Text, min, max, color);
                    return;
                case SceneObjectIcon.Script:
                    EditorIcons.Draw(drawList, EditorIconKind.Code, min, max, color);
                    return;
                case SceneObjectIcon.Config:
                    EditorIcons.Draw(drawList, EditorIconKind.Config, min, max, color);
                    return;
                case SceneObjectIcon.Scene:
                    EditorIcons.Draw(drawList, EditorIconKind.Scene, min, max, color);
                    return;
                case SceneObjectIcon.Camera:
                    EditorIcons.Draw(drawList, EditorIconKind.Camera, min, max, color);
                    return;
                default:
                    EditorUi.DrawTextCentered(drawList, GetGlyph(resolved), min, max, color);
                    return;
            }
        }

        private static void DrawCube(ImDrawListPtr drawList, Vector2F min, Vector2F max, Vector4F baseColor)
        {
            uint color = ImGui.GetColorU32(baseColor);
            uint fill = ImGui.GetColorU32(EditorTheme.WithAlpha(baseColor, 0.12f));
            float cx = (min.X + max.X) * 0.5f;
            Vector2F top = new Vector2F(cx, min.Y + 1f);
            Vector2F leftTop = new Vector2F(min.X + 2f, min.Y + 7f);
            Vector2F rightTop = new Vector2F(max.X - 2f, min.Y + 7f);
            Vector2F mid = new Vector2F(cx, min.Y + 13f);
            Vector2F leftBottom = new Vector2F(min.X + 2f, max.Y - 7f);
            Vector2F rightBottom = new Vector2F(max.X - 2f, max.Y - 7f);
            Vector2F bottom = new Vector2F(cx, max.Y - 1f);
            drawList.AddTriangleFilled(top, leftTop, mid, fill);
            drawList.AddTriangleFilled(top, mid, rightTop, fill);
            drawList.AddLine(top, leftTop, color, 1.3f);
            drawList.AddLine(top, rightTop, color, 1.3f);
            drawList.AddLine(leftTop, mid, color, 1.3f);
            drawList.AddLine(rightTop, mid, color, 1.3f);
            drawList.AddLine(mid, leftBottom, color, 1.3f);
            drawList.AddLine(mid, rightBottom, color, 1.3f);
            drawList.AddLine(leftTop, leftBottom, color, 1.3f);
            drawList.AddLine(rightTop, rightBottom, color, 1.3f);
            drawList.AddLine(leftBottom, bottom, color, 1.3f);
            drawList.AddLine(rightBottom, bottom, color, 1.3f);
        }
    }
}
