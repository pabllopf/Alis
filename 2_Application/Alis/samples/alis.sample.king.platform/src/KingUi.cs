// --------------------------------------------------------------------------
//  File:KingUi.cs
//  Alis: King Platform custom UI theme, heraldic motifs and menu renderer
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.King.Platform
{
    /// <summary>
    ///     Royal visual identity for King Platform: midnight blue panels, gilded ornate frames and
    ///     crown/diamond ornaments. Custom buttons mirror <see cref="UiMenu" /> hit geometry.
    /// </summary>
    internal static class KingUi
    {
        /// <summary>Creates the royal theme.</summary>
        internal static UiWidgetTheme CreateTheme()
        {
            return new UiWidgetTheme
            {
                PanelFill = new Color(14, 22, 44, 255),
                PanelRaised = new Color(25, 38, 68, 255),
                Border = new Color(154, 122, 62, 255),
                BorderBright = new Color(255, 222, 124, 255),
                Accent = new Color(250, 202, 86, 255),
                AccentSoft = new Color(128, 204, 255, 255),
                ButtonFill = new Color(21, 34, 62, 255),
                ButtonHover = new Color(34, 52, 88, 255),
                ButtonSelected = new Color(94, 74, 32, 255),
                ButtonDisabled = new Color(18, 24, 40, 255),
                Text = new Color(242, 246, 255, 255),
                MutedText = new Color(176, 196, 226, 255),
                SelectedText = new Color(255, 252, 236, 255),
                Track = new Color(8, 13, 28, 255),
                Positive = new Color(130, 228, 156, 255),
                Negative = new Color(255, 124, 124, 255),
                Shape = UiWidgetShape.Ornate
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
            DrawCrownMotif(ui, centerX, topY + 12f, theme);
            if (!string.IsNullOrEmpty(title))
            {
                ui.Text(title, centerX, topY + 28f, theme.BorderBright, 1.6f, UiTextAlign.Center);
                ui.Rect(panelX + 42f, topY + 54f, panelWidth - 84f, 2f, theme.Border);
                ui.Rect(centerX - 30f, topY + 52f, 60f, 6f, theme.Accent);
            }
            for (int i = 0; i < menu.Count; i++)
            {
                UiRect rect = UiMenu.GetItemRect(i, centerX, topY);
                bool selected = i == menu.SelectedIndex;
                UiWidgets.Button(ui, rect.X, rect.Y, rect.Width, rect.Height, menu.Items[i],
                    selected, i == hoverIndex, theme, 1.5f);
            }
        }

        /// <summary>Draws a small pixel crown ornament for headers.</summary>
        internal static void DrawCrownMotif(UiBatch ui, float centerX, float y, UiWidgetTheme theme)
        {
            ui.Rect(centerX - 22f, y + 12f, 44f, 5f, theme.Accent);
            ui.Rect(centerX - 22f, y + 2f, 5f, 12f, theme.Accent);
            ui.Rect(centerX - 3f, y - 2f, 6f, 16f, theme.BorderBright);
            ui.Rect(centerX + 17f, y + 2f, 5f, 12f, theme.Accent);
            ui.Rect(centerX - 14f, y + 6f, 5f, 8f, theme.AccentSoft);
            ui.Rect(centerX + 9f, y + 6f, 5f, 8f, theme.AccentSoft);
        }

        /// <summary>Draws a horizontal gilded rule with diamond endpoints.</summary>
        internal static void DrawDivider(UiBatch ui, float centerX, float y, float width, UiWidgetTheme theme)
        {
            ui.Rect(centerX - width * 0.5f, y, width, 2f, theme.Border);
            ui.Rect(centerX - 8f, y - 3f, 16f, 8f, theme.Accent);
            ui.Rect(centerX - width * 0.5f - 8f, y - 2f, 8f, 6f, theme.AccentSoft);
            ui.Rect(centerX + width * 0.5f, y - 2f, 8f, 6f, theme.AccentSoft);
        }
    }
}
