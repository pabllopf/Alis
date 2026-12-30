// --------------------------------------------------------------------------
//  File:EmptyUi.cs
//  Alis: minimal sample custom UI toolkit theme, motifs and menu renderer
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.Empty
{
    /// <summary>
    ///     Shared visual identity for the minimal base sample: cool navy surfaces, teal circuit accents
    ///     and gold highlights. Draws the custom menu so labels and hitboxes stay aligned with
    ///     <see cref="UiMenu" /> geometry.
    /// </summary>
    internal static class EmptyUi
    {
        /// <summary>
        /// The menu center
        /// </summary>
        internal const float MenuCenterX = 640f;
        /// <summary>
        /// The menu top
        /// </summary>
        internal const float MenuTop = 430f;

        /// <summary>Creates the sample theme.</summary>
        internal static UiWidgetTheme CreateTheme()
        {
            return new UiWidgetTheme
            {
                PanelFill = new Color(12, 19, 32, 255),
                PanelRaised = new Color(21, 33, 52, 255),
                Border = new Color(58, 96, 132, 255),
                BorderBright = new Color(108, 226, 214, 255),
                Accent = new Color(84, 214, 202, 255),
                AccentSoft = new Color(244, 198, 92, 255),
                ButtonFill = new Color(19, 33, 52, 255),
                ButtonHover = new Color(27, 52, 74, 255),
                ButtonSelected = new Color(22, 84, 94, 255),
                ButtonDisabled = new Color(18, 24, 34, 255),
                Text = new Color(232, 241, 252, 255),
                MutedText = new Color(150, 172, 198, 255),
                SelectedText = new Color(246, 255, 253, 255),
                Track = new Color(8, 14, 24, 255),
                Positive = new Color(112, 226, 160, 255),
                Negative = new Color(255, 122, 132, 255),
                Shape = UiWidgetShape.Sharp
            };
        }

        /// <summary>Returns the hovered menu item index, or -1.</summary>
        internal static int HoverIndex(UiMenu menu, float pointerX, float pointerY, float centerX, float topY)
        {
            if (menu == null)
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
            DrawHeaderMotif(ui, panelX, topY, panelWidth, theme);
            ui.Text(title, centerX, topY + 20f, theme.BorderBright, 1.7f, UiTextAlign.Center);
            ui.Rect(panelX + 30f, topY + 52f, panelWidth - 60f, 2f, theme.Border);
            ui.Rect(centerX - 46f, topY + 50f, 92f, 6f, theme.Accent);
            for (int i = 0; i < menu.Count; i++)
            {
                UiRect rect = UiMenu.GetItemRect(i, centerX, topY);
                bool selected = i == menu.SelectedIndex;
                UiWidgets.Button(ui, rect.X, rect.Y, rect.Width, rect.Height, menu.Items[i],
                    selected, i == hoverIndex, theme, 1.55f);
            }
        }

        /// <summary>Draws circuit-trace ornaments along the menu panel header.</summary>
        internal static void DrawHeaderMotif(UiBatch ui, float x, float y, float width, UiWidgetTheme theme)
        {
            ui.Rect(x + 12f, y + 10f, 3f, 14f, theme.Accent);
            ui.Rect(x + 12f, y + 10f, 20f, 3f, theme.Accent);
            ui.Rect(x + width - 15f, y + 10f, 3f, 14f, theme.AccentSoft);
            ui.Rect(x + width - 32f, y + 10f, 20f, 3f, theme.AccentSoft);
            ui.Rect(x + 36f, y + 11f, 4f, 4f, theme.AccentSoft);
            ui.Rect(x + width - 38f, y + 11f, 4f, 4f, theme.Accent);
        }
    }
}
