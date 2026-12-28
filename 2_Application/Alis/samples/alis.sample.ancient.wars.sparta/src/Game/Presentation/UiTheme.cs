//  --------------------------------------------------------------------------
//  File:UiTheme.cs
//  Alis: Aegean Wars — original stone/metal UI skin rendered with UiBatch
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Presentation
{
    /// <summary>
    ///     Shared palette and drawing primitives that reproduce the sombre steel, dark stone,
    ///     bronze and gold visual language of the reference interface using our own artwork.
    /// </summary>
    internal static class UiTheme
    {
        /// <summary>
        /// The color
        /// </summary>
        internal static readonly Color Ink = new Color(12, 10, 8, 255);
        /// <summary>
        /// The color
        /// </summary>
        internal static readonly Color InkSolid = new Color(9, 8, 7, 255);
        /// <summary>
        /// The color
        /// </summary>
        internal static readonly Color Panel = new Color(29, 22, 17, 255);
        /// <summary>
        /// The color
        /// </summary>
        internal static readonly Color PanelLight = new Color(47, 36, 26, 255);
        /// <summary>
        /// The color
        /// </summary>
        internal static readonly Color Steel = new Color(128, 108, 80, 255);
        /// <summary>
        /// The color
        /// </summary>
        internal static readonly Color SteelLight = new Color(208, 184, 138, 255);
        /// <summary>
        /// The color
        /// </summary>
        internal static readonly Color SteelDark = new Color(41, 32, 24, 255);
        /// <summary>
        /// The color
        /// </summary>
        internal static readonly Color SteelDeep = new Color(20, 15, 11, 255);
        /// <summary>
        /// The color
        /// </summary>
        internal static readonly Color Bronze = new Color(158, 114, 53, 255);
        /// <summary>
        /// The color
        /// </summary>
        internal static readonly Color Gold = new Color(233, 188, 87, 255);
        /// <summary>
        /// The color
        /// </summary>
        internal static readonly Color GoldBright = new Color(255, 230, 153, 255);
        /// <summary>
        /// The color
        /// </summary>
        internal static readonly Color GoldDim = new Color(159, 123, 63, 255);
        /// <summary>Bright yellow used for small experience stars above units.</summary>
        internal static readonly Color StarYellow = new Color(255, 222, 78, 255);
        /// <summary>
        /// The color
        /// </summary>
        internal static readonly Color Parchment = new Color(238, 223, 189, 255);
        /// <summary>
        /// The color
        /// </summary>
        internal static readonly Color Dim = new Color(181, 166, 139, 255);
        /// <summary>
        /// The color
        /// </summary>
        internal static readonly Color Muted = new Color(123, 109, 91, 255);
        /// <summary>
        /// The color
        /// </summary>
        internal static readonly Color Good = new Color(119, 193, 104, 255);
        /// <summary>
        /// The color
        /// </summary>
        internal static readonly Color Danger = new Color(207, 67, 48, 255);
        /// <summary>
        /// The color
        /// </summary>
        internal static readonly Color Warning = new Color(232, 164, 74, 255);
        /// <summary>
        /// The color
        /// </summary>
        internal static readonly Color Info = new Color(130, 181, 224, 255);
        /// <summary>
        /// The color
        /// </summary>
        internal static readonly Color Selection = new Color(118, 184, 108, 190);
        /// <summary>
        /// The color
        /// </summary>
        internal static readonly Color SelectionShadow = new Color(8, 12, 9, 135);
        /// <summary>
        /// The color
        /// </summary>
        internal static readonly Color Shadow = new Color(0, 0, 0, 185);

        /// <summary>
        ///     Draws the Greek-key meander band used by the original-style HUD and menu frames.
        /// </summary>
        /// <param name="ui">Overlay batch.</param>
        /// <param name="x">Left edge in logical pixels.</param>
        /// <param name="y">Top edge in logical pixels.</param>
        /// <param name="width">Band width in logical pixels.</param>
        /// <param name="color">Glyph colour, or null for default gold dim.</param>
        /// <param name="height">Band height (3 px by default).</param>
        internal static void DrawMeander(UiBatch ui, float x, float y, float width, Color? color = null, float height = 3f)
        {
            if (width < 12f)
            {
                return;
            }

            Color c = color ?? GoldDim;
            float bandHeight = Math.Max(2f, height);
            ui.Rect(x, y, width, 1f, c);
            if (bandHeight > 2f)
            {
                ui.Rect(x, y + bandHeight - 1f, width, 1f, new Color(c.R, c.G, c.B, (byte) 150));
            }

            const float step = 14f;
            for (float px = x + 3f; px + 9f <= x + width - 3f; px += step)
            {
                ui.Rect(px, y, 1f, bandHeight, c);
                ui.Rect(px, y + bandHeight - 1f, 6f, 1f, c);
                ui.Rect(px + 5f, y + 1f, 1f, Math.Max(1f, bandHeight - 1f), c);
                ui.Rect(px + 2f, y + 1f, 3f, 1f, c);
            }
        }

        /// <summary>Draws small golden corner brackets that frame an original-style panel.</summary>
        internal static void DrawCornerOrnaments(UiBatch ui, float x, float y, float w, float h, Color? color = null)
        {
            Color c = color ?? Gold;
            for (int i = 0; i < 4; i++)
            {
                bool right = (i & 1) != 0;
                bool bottom = (i & 2) != 0;
                float cx = right ? x + w - 11f : x + 4f;
                float cy = bottom ? y + h - 4f : y + 4f;
                ui.Rect(cx, cy, 7f, 1f, c);
                ui.Rect(right ? cx + 6f : cx, cy, 1f, 7f, c);
                ui.Rect(right ? cx + 4f : cx + 1f, bottom ? cy - 2f : cy + 2f, 2f, 2f, GoldBright);
            }
        }

        /// <summary>Draws an opaque dark bevelled panel with bronze/gold rims, meander frieze and rivets.</summary>
        internal static void DrawPanel(UiBatch ui, float x, float y, float w, float h, bool solid = false)
        {
            ui.Rect(x + 4f, y + 5f, w, h, new Color(0, 0, 0, 185));
            ui.Rect(x, y, w, h, solid ? InkSolid : Ink);
            // Outer dark outline + bronze and gold frames.
            ui.Rect(x, y, w, 2f, Bronze);
            ui.Rect(x, y + h - 3f, w, 3f, SteelDeep);
            ui.Rect(x, y, 2f, h, new Color(104, 82, 48, 255));
            ui.Rect(x + w - 3f, y, 3f, h, new Color(22, 26, 30, 255));
            ui.Rect(x + 3f, y + 3f, w - 6f, 1f, new Color(226, 190, 112, 210));
            ui.Rect(x + 3f, y + h - 5f, w - 6f, 1f, new Color(78, 56, 30, 230));
            ui.Rect(x + 3f, y + 3f, 1f, h - 7f, new Color(170, 136, 78, 190));
            ui.Rect(x + w - 5f, y + 3f, 1f, h - 7f, new Color(74, 53, 29, 200));
            if (w >= 110f && h >= 46f)
            {
                DrawMeander(ui, x + 12f, y + 4f, w - 24f, new Color(202, 158, 82, 170), 3f);
            }

            DrawCornerOrnaments(ui, x, y, w, h, Bronze);
            DrawRivet(ui, x + 5f, y + 12f);
            DrawRivet(ui, x + w - 9f, y + 12f);
            DrawRivet(ui, x + 5f, y + h - 15f);
            DrawRivet(ui, x + w - 9f, y + h - 15f);
        }

        /// <summary>Draws a small metallic rivet ornament.</summary>
        internal static void DrawRivet(UiBatch ui, float x, float y)
        {
            ui.Rect(x, y, 4f, 4f, Bronze);
            ui.Rect(x + 1f, y + 1f, 2f, 2f, GoldBright);
        }

        /// <summary>Draws a decorative Greek-key style horizontal divider.</summary>
        internal static void DrawOrnament(UiBatch ui, float x, float y, float width, Color? color = null)
        {
            Color c = color ?? GoldDim;
            ui.Rect(x, y, width, 1f, c);
            float step = 16f;
            for (float px = x + 4f; px + 10f <= x + width - 4f; px += step)
            {
                ui.Rect(px, y - 2f, 6f, 1f, c);
                ui.Rect(px + 5f, y - 2f, 1f, 5f, c);
                ui.Rect(px + 1f, y + 2f, 5f, 1f, c);
            }
        }

        /// <summary>Truncates a single-line label with an ellipsis so it stays inside the given width.</summary>
        /// <param name="text">Source label.</param>
        /// <param name="maxWidth">Available width in logical pixels.</param>
        /// <param name="scale">Text scale applied to the 6px-wide bitmap font.</param>
        /// <returns>The original text or a truncated version ending in "...".</returns>
        internal static string FitText(string text, float maxWidth, float scale = 1f)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            float advance = 6f * (scale <= 0f ? 1f : scale);
            int maxChars = (int) MathF.Floor(maxWidth / advance);
            if (maxChars <= 0)
            {
                return string.Empty;
            }

            if (text.Length <= maxChars)
            {
                return text;
            }

            if (maxChars <= 3)
            {
                return text.Substring(0, maxChars);
            }

            return text.Substring(0, maxChars - 3) + "...";
        }

        /// <summary>Draws a beveled steel button in the style of the original menus.</summary>
        internal static void DrawButton(UiBatch ui, float x, float y, float w, float h, string label, bool hovered, bool active, bool enabled, float scale = 1f, string icon = null)
        {
            Color fill = active ? new Color(132, 36, 26, 255) : hovered && enabled ? new Color(86, 68, 46, 255) : new Color(45, 37, 29, 255);
            Color top = active ? GoldBright : hovered && enabled ? new Color(236, 207, 148, 255) : new Color(178, 135, 72, 255);
            Color bottom = active ? new Color(54, 16, 12, 255) : new Color(18, 14, 11, 255);
            ui.Rect(x + 3f, y + 4f, w, h, new Color(0, 0, 0, 185));
            ui.Rect(x, y, w, h, fill);
            ui.Rect(x, y, w, 2f, top);
            ui.Rect(x, y, 2f, h, top);
            ui.Rect(x, y + h - 3f, w, 3f, bottom);
            ui.Rect(x + w - 3f, y, 3f, h, bottom);
            ui.Rect(x + 4f, y + 4f, w - 8f, 1f, new Color(255, 242, 200, active ? 110 : 65));
            ui.Rect(x + 4f, y + h - 6f, w - 8f, 1f, new Color(0, 0, 0, 92));
            // Engraved end caps and brass rivets evoke the original carved-stone buttons.
            ui.Rect(x + 4f, y + 4f, 2f, h - 10f, new Color(210, 172, 102, active ? 170 : 110));
            ui.Rect(x + w - 6f, y + 4f, 2f, h - 10f, new Color(22, 16, 11, 180));
            ui.Rect(x + 7f, y + 6f, 2f, 2f, active ? GoldBright : Bronze);
            ui.Rect(x + w - 9f, y + h - 8f, 2f, 2f, active ? Gold : Bronze);
            if (!string.IsNullOrEmpty(icon))
            {
                var img = UiAssets.Icon(icon);
                if (img != null)
                {
                    float iconSize = h - 8f;
                    ui.Image(img, x + 6f, y + 4f, iconSize, iconSize, enabled ? new Color(255, 255, 255, 255) : new Color(120, 120, 120, 180));
                }
            }

            Color textColor = !enabled ? Muted : active ? GoldBright : Parchment;
            float tx = x + w * 0.5f;
            float ty = y + (h - 13f * scale) * 0.5f;
            if (!string.IsNullOrEmpty(icon))
            {
                tx = x + 10f + (h - 8f);
                float available = x + w - tx - 8f;
                ui.Text(FitText(label, available, scale), tx, ty, textColor, scale, UiTextAlign.Left, true);
            }
            else
            {
                ui.Text(FitText(label, w - 10f, scale), tx, ty, textColor, scale, UiTextAlign.Center, true);
            }
        }

        /// <summary>Draws a square icon inside a cell, preserving aspect ratio and optional bottom label space.</summary>
        internal static void DrawIconCell(UiBatch ui, float x, float y, float w, float h, string icon, bool hovered, bool active, bool enabled, float fillAmount = -1f, float reservedBottom = 0f)
        {
            Color fill = active ? new Color(128, 36, 26, 255) : hovered && enabled ? new Color(86, 68, 46, 255) : new Color(32, 27, 22, 255);
            ui.Rect(x + 1f, y + 2f, w, h, new Color(0, 0, 0, 100));
            ui.Rect(x, y, w, h, fill);
            ui.Rect(x, y, w, 1.5f, active ? GoldBright : hovered ? Gold : Bronze);
            ui.Rect(x, y + h - 2f, w, 2f, SteelDeep);
            ui.Rect(x, y, 1.5f, h, hovered ? SteelLight : new Color(118, 93, 54, 230));
            ui.Rect(x + w - 1.5f, y, 1.5f, h, SteelDeep);
            ui.Rect(x + 3f, y + 3f, w - 6f, 1f, new Color(255, 238, 190, active ? 85 : 38));
            var image = UiAssets.Icon(icon);
            if (image != null)
            {
                const float pad = 2f;
                float availableH = MathF.Max(1f, h - reservedBottom - pad * 2f);
                float size = MathF.Max(1f, MathF.Min(w - pad * 2f, availableH));
                float ix = x + (w - size) * 0.5f;
                float iy = y + (h - reservedBottom - size) * 0.5f;
                ui.Image(image, ix, iy, size, size, enabled ? new Color(255, 255, 255, 255) : new Color(100, 100, 100, 175));
            }
            else
            {
                ui.Text(icon ?? "?", x + w * 0.5f, y + (h - 13f) * 0.5f, enabled ? Parchment : Muted, 1f, UiTextAlign.Center, false);
            }

            if (fillAmount >= 0f)
            {
                float clamped = fillAmount > 1f ? 1f : fillAmount < 0f ? 0f : fillAmount;
                ui.Rect(x + 1f, y + h - 4f, w - 2f, 3f, new Color(8, 10, 12, 220));
                ui.Rect(x + 1f, y + h - 4f, (w - 2f) * clamped, 3f, clamped > 0.5f ? Good : Warning);
            }
        }

        /// <summary>Draws a framed horizontal progress bar.</summary>
        internal static void DrawBar(UiBatch ui, float x, float y, float w, float h, float fraction, Color fill)
        {
            float f = fraction > 1f ? 1f : fraction < 0f ? 0f : fraction;
            ui.Rect(x - 1f, y - 1f, w + 2f, h + 2f, new Color(6, 8, 10, 255));
            ui.Rect(x, y, w, h, new Color(24, 28, 31, 255));
            if (f > 0f)
            {
                ui.Rect(x, y, w * f, h, fill);
                ui.Rect(x, y, w * f, 1f, new Color(255, 255, 255, 60));
            }
        }

        /// <summary>Draws a framed portrait with health strip underneath.</summary>
        internal static void DrawPortrait(UiBatch ui, Alis.Core.Graphic.Image portrait, float x, float y, float w, float h, float healthFraction = -1f, bool selected = false)
        {
            ui.Rect(x + 2f, y + 3f, w, h, Shadow);
            ui.Rect(x, y, w, h, new Color(16, 19, 22, 255));
            if (portrait != null)
            {
                ui.Image(portrait, x + 2f, y + 2f, w - 4f, h - 4f);
            }
            else
            {
                ui.Rect(x + 4f, y + 4f, w - 8f, h - 8f, PanelLight);
            }

            ui.Rect(x, y, w, 2f, selected ? GoldBright : Bronze);
            ui.Rect(x, y + h - 2f, w, 2f, SteelDeep);
            ui.Rect(x, y, 2f, h, selected ? Gold : Bronze);
            ui.Rect(x + w - 2f, y, 2f, h, SteelDeep);
            ui.Rect(x + 2f, y + 2f, w - 4f, 1f, new Color(255, 238, 190, selected ? 130 : 72));
            ui.Rect(x + 1f, y + 1f, 2f, 2f, GoldBright);
            ui.Rect(x + w - 3f, y + 1f, 2f, 2f, Gold);
            if (healthFraction >= 0f)
            {
                DrawBar(ui, x + 4f, y + h - 7f, w - 8f, 4f, healthFraction, healthFraction > 0.6f ? Good : healthFraction > 0.3f ? Warning : Danger);
            }
        }

        /// <summary>Draws a small coloured diamond used for objective/alert bullets.</summary>
        internal static void DrawDiamond(UiBatch ui, float cx, float cy, float size, Color color)
        {
            for (int i = 0; i < (int) size; i++)
            {
                float half = size - i;
                ui.Rect(cx - half, cy - size + i, half * 2f + 1f, 1f, color);
                ui.Rect(cx - half, cy + size - i, half * 2f + 1f, 1f, color);
            }
        }

        /// <summary>
        /// The star pattern
        /// </summary>
        private static readonly string[] StarPattern =
        {
            "...#...",
            "..###..",
            "#######",
            ".#####.",
            "..###..",
            ".##.##.",
            ".#...#."
        };

        /// <summary>Draws one small pixel-art yellow star with a dark drop shadow.</summary>
        /// <param name="ui">Overlay batch.</param>
        /// <param name="cx">Centre X in logical pixels.</param>
        /// <param name="cy">Centre Y in logical pixels.</param>
        /// <param name="size">Bounding size in logical pixels.</param>
        /// <param name="color">Star fill colour.</param>
        internal static void DrawStar(UiBatch ui, float cx, float cy, float size, Color color)
        {
            float pixel = MathF.Max(0.5f, size / 7f);
            float left = cx - pixel * 3.5f;
            float top = cy - pixel * 3.5f;
            DrawStarPattern(ui, left + pixel * 0.75f, top + pixel * 0.75f, pixel, new Color(20, 14, 8, 215));
            DrawStarPattern(ui, left, top, pixel, color);
        }

        /// <summary>Draws a horizontally centred row of small experience stars.</summary>
        /// <param name="ui">Overlay batch.</param>
        /// <param name="centerX">Row centre X in logical pixels.</param>
        /// <param name="centerY">Row centre Y in logical pixels.</param>
        /// <param name="count">Number of stars (zero or negative draws nothing).</param>
        /// <param name="size">Bounding size of each star.</param>
        /// <param name="gap">Horizontal gap between stars.</param>
        /// <param name="color">Star fill colour.</param>
        internal static void DrawStarRow(UiBatch ui, float centerX, float centerY, int count, float size = 7f,
            float gap = 1.5f, Color? color = null)
        {
            if (count <= 0)
            {
                return;
            }

            Color fill = color ?? StarYellow;
            float pitch = size + gap;
            float startX = centerX - (count - 1) * pitch * 0.5f;
            for (int i = 0; i < count; i++)
            {
                DrawStar(ui, startX + i * pitch, centerY, size, fill);
            }
        }

        /// <summary>
        /// Draws the star pattern using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="left">The left</param>
        /// <param name="top">The top</param>
        /// <param name="pixel">The pixel</param>
        /// <param name="color">The color</param>
        private static void DrawStarPattern(UiBatch ui, float left, float top, float pixel, Color color)
        {
            for (int row = 0; row < StarPattern.Length; row++)
            {
                string line = StarPattern[row];
                for (int col = 0; col < line.Length; col++)
                {
                    if (line[col] != '#')
                    {
                        continue;
                    }

                    ui.Rect(left + col * pixel, top + row * pixel, pixel, pixel, color);
                }
            }
        }
    }
}
