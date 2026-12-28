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
        /// <summary>Dark marble tone used as the raised interior of shared widgets.</summary>
        internal static readonly Color MarbleDark = new Color(27, 21, 16, 255);
        /// <summary>Warm marble highlight used for bevels and separators.</summary>
        internal static readonly Color MarbleLight = new Color(226, 214, 190, 255);

        /// <summary>Shared Spartan bronze-and-marble widget theme for ornate panels and controls.</summary>
        private static readonly UiWidgetTheme WidgetTheme = new UiWidgetTheme
        {
            PanelFill = Ink,
            PanelRaised = MarbleDark,
            Border = Bronze,
            BorderBright = GoldBright,
            Accent = Gold,
            AccentSoft = GoldDim,
            ButtonFill = new Color(45, 37, 29, 255),
            ButtonHover = new Color(86, 68, 46, 255),
            ButtonSelected = new Color(132, 36, 26, 255),
            ButtonDisabled = new Color(30, 25, 20, 255),
            Text = Parchment,
            MutedText = Dim,
            SelectedText = GoldBright,
            Track = new Color(8, 10, 13, 255),
            Positive = Good,
            Negative = Danger,
            Shape = UiWidgetShape.Ornate
        };
        /// <summary>Opaque variant used by modal panels so the battlefield never bleeds through.</summary>
        private static readonly UiWidgetTheme SolidWidgetTheme = CreateSolidWidgetTheme();
        /// <summary>Compact cut-corner variant for small command cells and micro buttons.</summary>
        private static readonly UiWidgetTheme CompactWidgetTheme = CreateCompactWidgetTheme();

        /// <summary>Gets the shared Spartan widget theme for sample controls such as sliders and toggles.</summary>
        internal static UiWidgetTheme WidgetThemeForControls => WidgetTheme;

        /// <summary>Builds the opaque modal panel variant from the shared widget theme.</summary>
        private static UiWidgetTheme CreateSolidWidgetTheme()
        {
            UiWidgetTheme theme = WidgetTheme.Clone();
            theme.PanelFill = InkSolid;
            theme.PanelRaised = new Color(22, 17, 13, 255);
            return theme;
        }

        /// <summary>Builds the compact cut-corner variant for tiny HUD buttons.</summary>
        private static UiWidgetTheme CreateCompactWidgetTheme()
        {
            UiWidgetTheme theme = WidgetTheme.Clone();
            theme.Shape = UiWidgetShape.CutCorner;
            return theme;
        }

        /// <summary>Draws the shared modal scrim using the Spartan dark stone tint.</summary>
        /// <param name="ui">Target batch.</param>
        /// <param name="width">Logical width.</param>
        /// <param name="height">Logical height.</param>
        /// <param name="alpha">Scrim opacity (default 230).</param>
        internal static void DrawModalScrim(UiBatch ui, float width, float height, int alpha = 230)
        {
            UiWidgets.ModalScrim(ui, width, height, alpha, new Color(3, 5, 8, 255));
        }

        /// <summary>Draws a compact themed badge/chip for metadata such as category or section titles.</summary>
        /// <param name="ui">Target batch.</param>
        /// <param name="x">Left.</param>
        /// <param name="y">Top.</param>
        /// <param name="width">Chip width.</param>
        /// <param name="height">Chip height.</param>
        /// <param name="label">Localizable label.</param>
        /// <param name="accent">Optional accent override.</param>
        /// <param name="scale">Text scale (raised to at least 0.8 for readability).</param>
        internal static void DrawChip(UiBatch ui, float x, float y, float width, float height, string label, Color? accent = null, float scale = 0.84f)
        {
            UiWidgets.Chip(ui, x, y, width, height, label, WidgetTheme, accent, MathF.Max(0.8f, scale));
        }

        /// <summary>Draws the Greek-key meander band used by the original-style HUD and menu frames.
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

        /// <summary>Draws an opaque dark marble panel with shared ornate bronze framing, meander frieze and rivets.</summary>
        internal static void DrawPanel(UiBatch ui, float x, float y, float w, float h, bool solid = false)
        {
            UiWidgets.Panel(ui, x, y, w, h, solid ? SolidWidgetTheme : WidgetTheme, false, true);
            if (w >= 110f && h >= 46f)
            {
                DrawMeander(ui, x + 20f, y + 7f, w - 40f, new Color(202, 158, 82, 175), 3f);
            }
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

        /// <summary>Truncates a label using the bitmap font's real 8 px advance so text never overflows its box.</summary>
        /// <param name="text">Source label.</param>
        /// <param name="maxWidth">Available width in logical pixels.</param>
        /// <param name="scale">Text scale applied to the bitmap font.</param>
        /// <returns>The original text or a correctly measured version ending in "...".</returns>
        internal static string FitTextExact(string text, float maxWidth, float scale = 1f)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            float advance = BitmapFont.Advance * (scale <= 0f ? 1f : scale);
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

        /// <summary>Draws a carved bronze/marble button using the shared cut-corner or ornate widget frame.</summary>
        internal static void DrawButton(UiBatch ui, float x, float y, float w, float h, string label, bool hovered, bool active, bool enabled, float scale = 1f, string icon = null)
        {
            UiWidgetTheme theme = w < 72f ? CompactWidgetTheme : WidgetTheme;
            UiWidgets.Button(ui, x, y, w, h, null, active, hovered, theme, scale, enabled);
            bool hasIcon = false;
            float iconSize = MathF.Min(h - 8f, 28f);
            if (!string.IsNullOrEmpty(icon))
            {
                var img = UiAssets.Icon(icon);
                if (img != null)
                {
                    hasIcon = true;
                    ui.Image(img, x + 12f, y + (h - iconSize) * 0.5f, iconSize, iconSize,
                        enabled ? new Color(255, 255, 255, 255) : new Color(120, 120, 120, 180));
                }
            }

            Color textColor = !enabled ? Muted : active ? GoldBright : Parchment;
            float ty = y + (h - BitmapFont.LineHeight * scale) * 0.5f;
            if (hasIcon)
            {
                float tx = x + 12f + iconSize + 6f;
                float available = x + w - tx - 8f;
                ui.Text(FitText(label, available, scale), tx, ty, textColor, scale, UiTextAlign.Left, true);
            }
            else
            {
                ui.Text(FitText(label, w - 8f, scale), x + w * 0.5f, ty, textColor, scale, UiTextAlign.Center, true);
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
                ui.Text(icon ?? "?", x + w * 0.5f, y + (h - BitmapFont.LineHeight) * 0.5f, enabled ? Parchment : Muted, 1f, UiTextAlign.Center, false);
            }

            if (fillAmount >= 0f)
            {
                float clamped = fillAmount > 1f ? 1f : fillAmount < 0f ? 0f : fillAmount;
                ui.Rect(x + 1f, y + h - 4f, w - 2f, 3f, new Color(8, 10, 12, 220));
                ui.Rect(x + 1f, y + h - 4f, (w - 2f) * clamped, 3f, clamped > 0.5f ? Good : Warning);
            }
        }

        /// <summary>Draws a framed horizontal progress bar through the shared glossy widget.</summary>
        internal static void DrawBar(UiBatch ui, float x, float y, float w, float h, float fraction, Color fill)
        {
            UiWidgets.ProgressBar(ui, x, y, w, h, fraction, fill, WidgetTheme);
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
