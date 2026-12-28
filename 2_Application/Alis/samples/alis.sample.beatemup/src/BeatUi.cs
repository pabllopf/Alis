// --------------------------------------------------------------------------
//  File:BeatUi.cs
//  Alis: NEON RAMPAGE custom UI theme, neon motifs and menu renderer
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.BeatEmUp
{
    /// <summary>
    ///     Neon arcade visual identity for NEON RAMPAGE: carbon panels, cyan and magenta glow strips
    ///     with sharp chamfered accents. Custom buttons match <see cref="UiMenu" /> hit boxes.
    /// </summary>
    internal static class BeatUi
    {
        /// <summary>Creates the neon arcade theme.</summary>
        internal static UiWidgetTheme CreateTheme()
        {
            return new UiWidgetTheme
            {
                PanelFill = new Color(7, 9, 19, 255),
                PanelRaised = new Color(16, 21, 38, 255),
                Border = new Color(56, 170, 196, 255),
                BorderBright = new Color(255, 84, 176, 255),
                Accent = new Color(64, 230, 244, 255),
                AccentSoft = new Color(255, 88, 172, 255),
                ButtonFill = new Color(13, 19, 34, 255),
                ButtonHover = new Color(23, 34, 58, 255),
                ButtonSelected = new Color(26, 68, 96, 255),
                ButtonDisabled = new Color(12, 15, 26, 255),
                Text = new Color(236, 244, 252, 255),
                MutedText = new Color(152, 178, 208, 255),
                SelectedText = new Color(255, 252, 232, 255),
                Track = new Color(4, 8, 16, 255),
                Positive = new Color(120, 236, 170, 255),
                Negative = new Color(255, 96, 116, 255),
                Shape = UiWidgetShape.Sharp
            };
        }

        /// <summary>Returns the hovered menu item index, or -1.</summary>
        internal static int HoverIndex(UiMenu menu, float pointerX, float pointerY, bool hasPointer,
            float centerX, float topY)
        {
            if (menu == null || !hasPointer)
            {
                return -1;
            }

            for (int i = 0; i < menu.Count; i++)
            {
                UiRect rect = UiMenu.GetItemRect(i, centerX, topY);
                if (pointerX >= rect.X && pointerX <= rect.X + rect.Width &&
                    pointerY >= rect.Y && pointerY <= rect.Y + rect.Height)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>Draws a themed menu panel with custom buttons aligned to <see cref="UiMenu.HitTest" />.</summary>
        internal static void DrawMenu(UiBatch ui, UiMenu menu, float centerX, float topY, string title,
            UiWidgetTheme theme, int hoverIndex)
        {
            float panelWidth = UiMenu.DefaultWidth;
            float panelHeight = menu.GetPanelHeight();
            float panelX = centerX - panelWidth * 0.5f;
            UiWidgets.Panel(ui, panelX, topY, panelWidth, panelHeight, theme, false, true);
            DrawNeonMotif(ui, panelX, topY, panelWidth, theme);
            ui.Text(title, centerX, topY + 22f, theme.Accent, 1.65f, UiTextAlign.Center);
            ui.Rect(panelX + 30f, topY + 54f, panelWidth - 60f, 2f, theme.Border);
            ui.Rect(panelX + 30f, topY + 52f, 90f, 6f, theme.AccentSoft);
            ui.Rect(panelX + panelWidth - 120f, topY + 52f, 90f, 6f, theme.Accent);
            for (int i = 0; i < menu.Count; i++)
            {
                UiRect rect = UiMenu.GetItemRect(i, centerX, topY);
                bool selected = i == menu.SelectedIndex;
                UiWidgets.Button(ui, rect.X, rect.Y, rect.Width, rect.Height, menu.Items[i],
                    selected, i == hoverIndex, theme, 1.5f);
            }
        }

        /// <summary>Draws diagonal neon stripes and corner ticks on a menu panel header.</summary>
        internal static void DrawNeonMotif(UiBatch ui, float x, float y, float width, UiWidgetTheme theme)
        {
            ui.Rect(x, y + 10f, 6f, 22f, theme.Accent);
            ui.Rect(x + width - 6f, y + 10f, 6f, 22f, theme.AccentSoft);
            ui.Rect(x + 10f, y + 18f, 2f, 12f, theme.AccentSoft);
            ui.Rect(x + width - 12f, y + 18f, 2f, 12f, theme.Accent);
            ui.Rect(x + width * 0.5f - 3f, y + 8f, 6f, 6f, theme.BorderBright);
        }

        /// <summary>Draws a horizontal neon divider with cyan and magenta ends.</summary>
        internal static void DrawDivider(UiBatch ui, float centerX, float y, float width, UiWidgetTheme theme)
        {
            ui.Rect(centerX - width * 0.5f, y, width, 2f, theme.Border);
            ui.Rect(centerX - width * 0.5f, y - 1f, 70f, 4f, theme.AccentSoft);
            ui.Rect(centerX + width * 0.5f - 70f, y - 1f, 70f, 4f, theme.Accent);
        }
    }
}
