// --------------------------------------------------------------------------
//  File:InefableUi.cs
//  Alis: Inefable sample custom UI theme, arcane motifs and menu renderer
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.Inefable
{
    /// <summary>
    ///     Arcane dungeon identity for Inefable: obsidian violet panels, pale gold runes and cyan
    ///     magic accents inside ornate frames. Menu geometry matches <see cref="UiMenu" /> hit tests.
    /// </summary>
    internal static class InefableUi
    {
        /// <summary>Creates the gothic dungeon theme.</summary>
        internal static UiWidgetTheme CreateTheme()
        {
            return new UiWidgetTheme
            {
                PanelFill = new Color(18, 14, 30, 255),
                PanelRaised = new Color(32, 24, 52, 255),
                Border = new Color(104, 86, 158, 255),
                BorderBright = new Color(238, 204, 128, 255),
                Accent = new Color(228, 180, 96, 255),
                AccentSoft = new Color(120, 224, 244, 255),
                ButtonFill = new Color(28, 22, 46, 255),
                ButtonHover = new Color(44, 34, 70, 255),
                ButtonSelected = new Color(72, 52, 116, 255),
                ButtonDisabled = new Color(22, 18, 34, 255),
                Text = new Color(244, 238, 255, 255),
                MutedText = new Color(178, 168, 210, 255),
                SelectedText = new Color(255, 250, 236, 255),
                Track = new Color(10, 8, 18, 255),
                Positive = new Color(126, 230, 160, 255),
                Negative = new Color(255, 112, 134, 255),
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
            DrawArcaneMotif(ui, centerX, topY + 20f, theme);
            if (!string.IsNullOrEmpty(title))
            {
                ui.Text(title, centerX, topY + 26f, theme.BorderBright, 1.6f, UiTextAlign.Center);
                ui.Rect(panelX + 42f, topY + 54f, panelWidth - 84f, 2f, theme.Border);
                ui.Rect(centerX - 34f, topY + 52f, 68f, 6f, theme.Accent);
            }
            for (int i = 0; i < menu.Count; i++)
            {
                UiRect rect = UiMenu.GetItemRect(i, centerX, topY);
                bool selected = i == menu.SelectedIndex;
                UiWidgets.Button(ui, rect.X, rect.Y, rect.Width, rect.Height, menu.Items[i],
                    selected, i == hoverIndex, theme, 1.5f);
            }
        }

        /// <summary>Draws an arcane diamond-and-rune ornament for headers and dividers.</summary>
        internal static void DrawArcaneMotif(UiBatch ui, float centerX, float y, UiWidgetTheme theme)
        {
            ui.Rect(centerX - 6f, y - 5f, 12f, 12f, theme.Accent);
            ui.Rect(centerX - 12f, y - 1f, 24f, 4f, theme.Accent);
            ui.Rect(centerX - 1f, y - 11f, 4f, 24f, theme.Accent);
            ui.Rect(centerX - 22f, y, 12f, 2f, theme.Border);
            ui.Rect(centerX + 10f, y, 12f, 2f, theme.Border);
            ui.Rect(centerX - 38f, y - 2f, 6f, 6f, theme.AccentSoft);
            ui.Rect(centerX + 32f, y - 2f, 6f, 6f, theme.AccentSoft);
        }

        /// <summary>Draws a horizontal arcane rule with cyan tips.</summary>
        internal static void DrawDivider(UiBatch ui, float centerX, float y, float width, UiWidgetTheme theme)
        {
            ui.Rect(centerX - width * 0.5f, y, width, 2f, theme.Border);
            ui.Rect(centerX - 10f, y - 3f, 20f, 8f, theme.Accent);
            ui.Rect(centerX - width * 0.5f - 8f, y - 2f, 8f, 6f, theme.AccentSoft);
            ui.Rect(centerX + width * 0.5f, y - 2f, 8f, 6f, theme.AccentSoft);
        }
    }
}
