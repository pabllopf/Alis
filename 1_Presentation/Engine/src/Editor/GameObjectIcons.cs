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
            SceneObjectIcon.Flag,
            SceneObjectIcon.Diamond,
            SceneObjectIcon.Document,
            SceneObjectIcon.Palette,
            SceneObjectIcon.Warning,
            SceneObjectIcon.Bolt,
            SceneObjectIcon.Key,
            SceneObjectIcon.Rocket,
            SceneObjectIcon.Shield,
            SceneObjectIcon.Crown,
            SceneObjectIcon.Ghost,
            SceneObjectIcon.Bomb,
            SceneObjectIcon.Tree,
            SceneObjectIcon.Snowflake,
            SceneObjectIcon.Fire,
            SceneObjectIcon.Anchor,
            SceneObjectIcon.Bell,
            SceneObjectIcon.Book,
            SceneObjectIcon.Bug,
            SceneObjectIcon.Cloud,
            SceneObjectIcon.Gift,
            SceneObjectIcon.Globe,
            SceneObjectIcon.Lock,
            SceneObjectIcon.Map,
            SceneObjectIcon.Phone,
            SceneObjectIcon.Plane,
            SceneObjectIcon.Puzzle,
            SceneObjectIcon.Crosshairs
        };

        /// <summary>Palette offered by the Inspector icon color picker; empty means semantic default.</summary>
        public static readonly (string Hex, string Label)[] ColorPalette =
        {
            ("", "Default"),
            ("#DFE1E5", "White"),
            ("#57A05C", "Green"),
            ("#4CB8C4", "Cyan"),
            ("#3574F0", "Blue"),
            ("#9876CF", "Purple"),
            ("#D5759B", "Pink"),
            ("#F75464", "Red"),
            ("#D9824C", "Orange"),
            ("#E5A13A", "Amber"),
            ("#D6B45C", "Gold"),
            ("#4CC38A", "Mint"),
            ("#B4B8BF", "Gray")
        };

        /// <summary>Returns whether a string is a valid #RRGGBB color.</summary>
        public static bool IsValidHexColor(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            string s = value.Trim();
            if (s.Length != 7 || s[0] != '#')
            {
                return false;
            }

            for (int i = 1; i < s.Length; i++)
            {
                if (!Uri.IsHexDigit(s[i]))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Resolves an object's custom icon color or the semantic icon color when unset/invalid.</summary>
        public static Vector4F ResolveColor(SceneObjectIcon icon, string customColor)
        {
            Vector4F fallback = ColorFor(icon);
            return IsValidHexColor(customColor) ? EditorTheme.FromHex(customColor.Trim(), fallback) : fallback;
        }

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
                case SceneObjectIcon.Diamond:
                    return FontAwesome5.Gem;
                case SceneObjectIcon.Document:
                    return FontAwesome5.FileAlt;
                case SceneObjectIcon.Palette:
                    return FontAwesome5.Palette;
                case SceneObjectIcon.Warning:
                    return FontAwesome5.ExclamationTriangle;
                case SceneObjectIcon.Bolt:
                    return FontAwesome5.Bolt;
                case SceneObjectIcon.Key:
                    return FontAwesome5.Key;
                case SceneObjectIcon.Rocket:
                    return FontAwesome5.Rocket;
                case SceneObjectIcon.Shield:
                    return FontAwesome5.ShieldAlt;
                case SceneObjectIcon.Crown:
                    return FontAwesome5.Crown;
                case SceneObjectIcon.Ghost:
                    return FontAwesome5.Ghost;
                case SceneObjectIcon.Bomb:
                    return FontAwesome5.Bomb;
                case SceneObjectIcon.Tree:
                    return FontAwesome5.Tree;
                case SceneObjectIcon.Snowflake:
                    return FontAwesome5.Snowflake;
                case SceneObjectIcon.Fire:
                    return FontAwesome5.Fire;
                case SceneObjectIcon.Anchor:
                    return FontAwesome5.Anchor;
                case SceneObjectIcon.Bell:
                    return FontAwesome5.Bell;
                case SceneObjectIcon.Book:
                    return FontAwesome5.Book;
                case SceneObjectIcon.Bug:
                    return FontAwesome5.Bug;
                case SceneObjectIcon.Cloud:
                    return FontAwesome5.Cloud;
                case SceneObjectIcon.Gift:
                    return FontAwesome5.Gift;
                case SceneObjectIcon.Globe:
                    return FontAwesome5.Globe;
                case SceneObjectIcon.Lock:
                    return FontAwesome5.Lock;
                case SceneObjectIcon.Map:
                    return FontAwesome5.Map;
                case SceneObjectIcon.Phone:
                    return FontAwesome5.Phone;
                case SceneObjectIcon.Plane:
                    return FontAwesome5.Plane;
                case SceneObjectIcon.Puzzle:
                    return FontAwesome5.PuzzlePiece;
                case SceneObjectIcon.Crosshairs:
                    return FontAwesome5.Crosshairs;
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
                case SceneObjectIcon.Warning:
                case SceneObjectIcon.Lock:
                    return EditorTheme.Warning;
                case SceneObjectIcon.Diamond:
                case SceneObjectIcon.Snowflake:
                case SceneObjectIcon.Plane:
                case SceneObjectIcon.Shield:
                case SceneObjectIcon.Cloud:
                    return EditorTheme.Cyan;
                case SceneObjectIcon.Document:
                case SceneObjectIcon.Book:
                    return EditorTheme.TextPrimary;
                case SceneObjectIcon.Palette:
                case SceneObjectIcon.Gift:
                    return EditorTheme.Pink;
                case SceneObjectIcon.Bolt:
                case SceneObjectIcon.Key:
                case SceneObjectIcon.Crown:
                case SceneObjectIcon.Bell:
                    return EditorTheme.Gold;
                case SceneObjectIcon.Rocket:
                case SceneObjectIcon.Fire:
                    return EditorTheme.Orange;
                case SceneObjectIcon.Ghost:
                case SceneObjectIcon.Puzzle:
                    return EditorTheme.Purple;
                case SceneObjectIcon.Bomb:
                case SceneObjectIcon.Bug:
                case SceneObjectIcon.Crosshairs:
                    return EditorTheme.Error;
                case SceneObjectIcon.Tree:
                case SceneObjectIcon.Map:
                case SceneObjectIcon.Phone:
                    return EditorTheme.Success;
                case SceneObjectIcon.Anchor:
                case SceneObjectIcon.Globe:
                    return EditorTheme.Info;
                default:
                    return EditorTheme.TextSecondary;
            }
        }

        /// <summary>Draws the selected GameObject icon into a screen rectangle.</summary>
        public static void Draw(ImDrawListPtr drawList, SceneObjectIcon icon, Vector2F min, Vector2F max,
            Vector4F? colorOverride = null, string customColor = null)
        {
            Vector4F baseColor = colorOverride ?? ResolveColor(icon, customColor);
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

        /// <summary>
        /// Draws the cube using the specified draw list
        /// </summary>
        /// <param name="drawList">The draw list</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <param name="baseColor">The base color</param>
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
