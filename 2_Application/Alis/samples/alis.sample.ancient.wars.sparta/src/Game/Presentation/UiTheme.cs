//  --------------------------------------------------------------------------
//  File:UiTheme.cs
//  Alis: Guerras del Egeo — original stone/metal UI skin rendered with UiBatch
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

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
        internal static readonly Color Ink = new Color(10, 12, 15, 232);
        internal static readonly Color InkSolid = new Color(15, 17, 21, 248);
        internal static readonly Color Panel = new Color(25, 27, 31, 238);
        internal static readonly Color PanelLight = new Color(40, 43, 47, 240);
        internal static readonly Color Steel = new Color(103, 119, 132, 255);
        internal static readonly Color SteelLight = new Color(174, 190, 201, 255);
        internal static readonly Color SteelDark = new Color(42, 51, 59, 255);
        internal static readonly Color SteelDeep = new Color(20, 25, 30, 255);
        internal static readonly Color Bronze = new Color(133, 105, 63, 255);
        internal static readonly Color Gold = new Color(224, 184, 98, 255);
        internal static readonly Color GoldBright = new Color(250, 222, 148, 255);
        internal static readonly Color GoldDim = new Color(150, 120, 62, 255);
        internal static readonly Color Parchment = new Color(230, 220, 198, 255);
        internal static readonly Color Dim = new Color(168, 164, 150, 255);
        internal static readonly Color Muted = new Color(112, 110, 104, 255);
        internal static readonly Color Good = new Color(112, 191, 104, 255);
        internal static readonly Color Danger = new Color(212, 82, 69, 255);
        internal static readonly Color Warning = new Color(226, 164, 76, 255);
        internal static readonly Color Info = new Color(126, 176, 222, 255);
        internal static readonly Color Selection = new Color(80, 230, 110, 255);
        internal static readonly Color Shadow = new Color(0, 0, 0, 150);

        /// <summary>Draws a dark bevelled panel with bronze outer rim, steel highlights and rivets.</summary>
        internal static void DrawPanel(UiBatch ui, float x, float y, float w, float h, bool solid = false)
        {
            ui.Rect(x + 3f, y + 4f, w, h, Shadow);
            ui.Rect(x, y, w, h, solid ? InkSolid : Ink);
            ui.Rect(x, y, w, 2f, Bronze);
            ui.Rect(x, y + h - 2f, w, 2f, SteelDeep);
            ui.Rect(x, y, 2f, h, new Color(96, 78, 48, 255));
            ui.Rect(x + w - 2f, y, 2f, h, new Color(24, 28, 32, 255));
            ui.Rect(x + 3f, y + 3f, w - 6f, 1f, new Color(145, 124, 80, 190));
            ui.Rect(x + 3f, y + h - 4f, w - 6f, 1f, new Color(60, 67, 74, 200));
            ui.Rect(x + 3f, y + 3f, 1f, h - 6f, new Color(112, 98, 68, 160));
            ui.Rect(x + w - 4f, y + 3f, 1f, h - 6f, new Color(64, 72, 80, 160));
            DrawRivet(ui, x + 5f, y + 5f);
            DrawRivet(ui, x + w - 9f, y + 5f);
            DrawRivet(ui, x + 5f, y + h - 9f);
            DrawRivet(ui, x + w - 9f, y + h - 9f);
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

        /// <summary>Draws a beveled steel button in the style of the original menus.</summary>
        internal static void DrawButton(UiBatch ui, float x, float y, float w, float h, string label, bool hovered, bool active, bool enabled, float scale = 1f, string icon = null)
        {
            Color fill = active ? new Color(132, 92, 40, 245) : hovered && enabled ? new Color(91, 109, 122, 248) : SteelDark;
            Color top = active ? new Color(238, 196, 108, 220) : hovered && enabled ? new Color(190, 210, 222, 220) : Steel;
            Color bottom = active ? new Color(72, 47, 22, 255) : new Color(24, 31, 38, 255);
            ui.Rect(x + 2f, y + 3f, w, h, Shadow);
            ui.Rect(x, y, w, h, fill);
            ui.Rect(x, y, w, 2f, top);
            ui.Rect(x, y, 2f, h, top);
            ui.Rect(x, y + h - 2f, w, 2f, bottom);
            ui.Rect(x + w - 2f, y, 2f, h, bottom);
            ui.Rect(x + 3f, y + 3f, w - 6f, 1f, new Color(255, 255, 255, active ? 90 : 55));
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
                ui.Text(label, tx, ty, textColor, scale, UiTextAlign.Left, true);
            }
            else
            {
                ui.Text(label, tx, ty, textColor, scale, UiTextAlign.Center, true);
            }
        }

        /// <summary>Draws a square icon cell with hover/active feedback and optional cooldown overlay.</summary>
        internal static void DrawIconCell(UiBatch ui, float x, float y, float w, float h, string icon, bool hovered, bool active, bool enabled, float fillAmount = -1f)
        {
            Color fill = active ? new Color(112, 80, 40, 246) : hovered && enabled ? new Color(76, 91, 102, 246) : new Color(31, 35, 40, 242);
            ui.Rect(x, y, w, h, fill);
            ui.Rect(x, y, w, 1f, active ? GoldBright : hovered ? SteelLight : Bronze);
            ui.Rect(x, y + h - 1f, w, 1f, SteelDeep);
            ui.Rect(x, y, 1f, h, hovered ? SteelLight : new Color(84, 75, 57, 220));
            ui.Rect(x + w - 1f, y, 1f, h, SteelDeep);
            var image = UiAssets.Icon(icon);
            if (image != null)
            {
                float pad = 3f;
                ui.Image(image, x + pad, y + pad, w - pad * 2f, h - pad * 2f, enabled ? new Color(255, 255, 255, 255) : new Color(100, 100, 100, 175));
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
            ui.Rect(x - 1f, y - 1f, w + 2f, h + 2f, new Color(6, 8, 10, 235));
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
            if (healthFraction >= 0f)
            {
                DrawBar(ui, x + 4f, y + h - 7f, w - 8f, 4f, healthFraction, healthFraction > 0.5f ? Good : healthFraction > 0.25f ? Warning : Danger);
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
    }
}
