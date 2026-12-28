// --------------------------------------------------------------------------
//  File:EggUi.cs
//  Alis: Egg sample custom UI theme, kitchen motifs and menu renderer
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.Egg
{
    /// <summary>
    ///     Shared visual identity for the Egg sample: toasted espresso panels, warm cream text and
    ///     golden amber accents with beveled frames. Keeps custom buttons aligned with
    ///     <see cref="UiMenu" /> hit-testing geometry.
    /// </summary>
    internal static class EggUi
    {
        /// <summary>Creates the warm kitchen theme.</summary>
        internal static UiWidgetTheme CreateTheme()
        {
            return new UiWidgetTheme
            {
                PanelFill = new Color(42, 25, 19, 255),
                PanelRaised = new Color(66, 40, 28, 255),
                Border = new Color(186, 126, 74, 255),
                BorderBright = new Color(255, 198, 104, 255),
                Accent = new Color(246, 158, 54, 255),
                AccentSoft = new Color(255, 224, 156, 255),
                ButtonFill = new Color(58, 35, 25, 255),
                ButtonHover = new Color(84, 51, 34, 255),
                ButtonSelected = new Color(150, 86, 34, 255),
                ButtonDisabled = new Color(42, 28, 22, 255),
                Text = new Color(255, 244, 226, 255),
                MutedText = new Color(226, 192, 158, 255),
                SelectedText = new Color(255, 252, 240, 255),
                Track = new Color(26, 15, 11, 255),
                Positive = new Color(132, 218, 144, 255),
                Negative = new Color(255, 124, 108, 255),
                Shape = UiWidgetShape.Beveled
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

        /// <summary>Draws a themed menu panel with custom buttons matching <see cref="UiMenu.HitTest" />.</summary>
        internal static void DrawMenu(UiBatch ui, UiMenu menu, float centerX, float topY, string title,
            UiWidgetTheme theme, int hoverIndex)
        {
            float panelWidth = UiMenu.DefaultWidth;
            float panelHeight = menu.GetPanelHeight();
            float panelX = centerX - panelWidth * 0.5f;
            UiWidgets.Panel(ui, panelX, topY, panelWidth, panelHeight, theme, false, true);
            DrawHeaderMotif(ui, panelX, topY, panelWidth, theme);
            ui.Text(title, centerX, topY + 20f, theme.BorderBright, 1.65f, UiTextAlign.Center);
            ui.Rect(panelX + 34f, topY + 52f, panelWidth - 68f, 2f, theme.Border);
            ui.Rect(centerX - 38f, topY + 50f, 76f, 6f, theme.Accent);
            for (int i = 0; i < menu.Count; i++)
            {
                UiRect rect = UiMenu.GetItemRect(i, centerX, topY);
                bool selected = i == menu.SelectedIndex;
                UiWidgets.Button(ui, rect.X, rect.Y, rect.Width, rect.Height, menu.Items[i],
                    selected, i == hoverIndex, theme, 1.5f);
            }
        }

        /// <summary>Draws a fried-egg inspired ornament across the panel header.</summary>
        internal static void DrawHeaderMotif(UiBatch ui, float x, float y, float width, UiWidgetTheme theme)
        {
            ui.Rect(x + 40f, y + 10f, 44f, 2f, theme.Accent);
            ui.Rect(x + width - 84f, y + 10f, 44f, 2f, theme.Accent);
            ui.Rect(x + 28f, y + 8f, 6f, 6f, theme.AccentSoft);
            ui.Rect(x + width - 34f, y + 8f, 6f, 6f, theme.AccentSoft);
            ui.Rect(x + 10f, y + 24f, 3f, 30f, theme.Border);
            ui.Rect(x + width - 13f, y + 24f, 3f, 30f, theme.Border);
            ui.Rect(x + 14f, y + 52f, 2f, 14f, theme.AccentSoft);
            ui.Rect(x + width - 16f, y + 52f, 2f, 14f, theme.AccentSoft);
        }

        /// <summary>Draws a small decorative divider strip used on result cards.</summary>
        internal static void DrawDivider(UiBatch ui, float centerX, float y, float width, UiWidgetTheme theme)
        {
            ui.Rect(centerX - width * 0.5f, y, width, 2f, theme.Border);
            ui.Rect(centerX - 30f, y - 2f, 60f, 6f, theme.Accent);
            ui.Rect(centerX - width * 0.5f - 10f, y - 3f, 6f, 8f, theme.AccentSoft);
            ui.Rect(centerX + width * 0.5f + 4f, y - 3f, 6f, 8f, theme.AccentSoft);
        }
    }
}
