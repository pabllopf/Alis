// --------------------------------------------------------------------------
//  File:RogueUi.cs
//  Alis: Rogue sample - shared dungeon/relic widget theme and drawing helpers
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.Rogue
{
    /// <summary>
    ///     Builds the Rogue-specific <see cref="UiWidgetTheme" /> palettes and small immediate-mode helpers
    ///     so every screen shares the same relic-gold, obsidian and floor-accent visual language.
    /// </summary>
    internal static class RogueUi
    {
        /// <summary>
        /// The ornate
        /// </summary>
        private static readonly UiWidgetTheme[] FloorThemes =
        {
            BuildTheme(RogueTheme.Cellar, UiWidgetShape.Ornate),
            BuildTheme(RogueTheme.FloodedHalls, UiWidgetShape.Ornate),
            BuildTheme(RogueTheme.EmberCatacombs, UiWidgetShape.Ornate),
            BuildTheme(RogueTheme.ThroneOfAsh, UiWidgetShape.Ornate)
        };

        /// <summary>
        /// The sharp
        /// </summary>
        private static readonly UiWidgetTheme[] InsetThemes =
        {
            BuildTheme(RogueTheme.Cellar, UiWidgetShape.Sharp),
            BuildTheme(RogueTheme.FloodedHalls, UiWidgetShape.Sharp),
            BuildTheme(RogueTheme.EmberCatacombs, UiWidgetShape.Sharp),
            BuildTheme(RogueTheme.ThroneOfAsh, UiWidgetShape.Sharp)
        };

        /// <summary>Gets the ornate floor-themed palette for panels, buttons and menus.</summary>
        /// <param name="floor">Current dungeon floor theme.</param>
        /// <returns>Shared widget theme.</returns>
        internal static UiWidgetTheme Theme(RogueTheme floor)
        {
            return FloorThemes[(int) floor];
        }

        /// <summary>Gets a compact sharp-edged variant for inset rows and stat strips.</summary>
        /// <param name="floor">Current dungeon floor theme.</param>
        /// <returns>Shared inset widget theme.</returns>
        internal static UiWidgetTheme Inset(RogueTheme floor)
        {
            return InsetThemes[(int) floor];
        }

        /// <summary>Measures a chip width including its left accent stripe and padding.</summary>
        /// <param name="label">Chip label.</param>
        /// <param name="textScale">Glyph scale.</param>
        /// <returns>Logical width in pixels.</returns>
        internal static float ChipWidth(string label, float textScale = 1f)
        {
            return BitmapFont.MeasureWidth(label ?? string.Empty, textScale) + 22f;
        }

        /// <summary>Draws a sized chip at the given position.</summary>
        /// <param name="ui">Target batch.</param>
        /// <param name="x">Left coordinate.</param>
        /// <param name="y">Top coordinate.</param>
        /// <param name="label">Localized chip label.</param>
        /// <param name="theme">Widget theme.</param>
        /// <param name="accent">Optional accent color.</param>
        /// <param name="textScale">Glyph scale.</param>
        /// <param name="height">Chip height.</param>
        internal static void DrawChip(UiBatch ui, float x, float y, string label, UiWidgetTheme theme,
            Color? accent = null, float textScale = 1f, float height = 24f)
        {
            float width = ChipWidth(label, textScale);
            UiWidgets.Chip(ui, x, y, width, height, label, theme, accent, textScale);
        }

        /// <summary>Draws a right-aligned sized chip whose right edge sits at <paramref name="rightX" />.</summary>
        /// <param name="ui">Target batch.</param>
        /// <param name="rightX">Right edge coordinate.</param>
        /// <param name="y">Top coordinate.</param>
        /// <param name="label">Localized chip label.</param>
        /// <param name="theme">Widget theme.</param>
        /// <param name="accent">Optional accent color.</param>
        /// <param name="textScale">Glyph scale.</param>
        /// <param name="height">Chip height.</param>
        internal static void DrawChipRight(UiBatch ui, float rightX, float y, string label, UiWidgetTheme theme,
            Color? accent = null, float textScale = 1f, float height = 24f)
        {
            float width = ChipWidth(label, textScale);
            UiWidgets.Chip(ui, rightX - width, y, width, height, label, theme, accent, textScale);
        }

        /// <summary>Draws a framed progress bar with a centered readable label overlay.</summary>
        /// <param name="ui">Target batch.</param>
        /// <param name="x">Left coordinate.</param>
        /// <param name="y">Top coordinate.</param>
        /// <param name="width">Bar width.</param>
        /// <param name="height">Bar height.</param>
        /// <param name="ratio">Normalized fill in 0..1.</param>
        /// <param name="fill">Bar fill color.</param>
        /// <param name="label">Localized bar label.</param>
        /// <param name="theme">Widget theme.</param>
        internal static void DrawBar(UiBatch ui, float x, float y, float width, float height, float ratio,
            Color fill, string label, UiWidgetTheme theme)
        {
            UiWidgets.ProgressBar(ui, x, y, width, height, ratio, fill, theme);
            const float labelScale = 1f;
            float textHeight = BitmapFont.LineHeight * labelScale;
            ui.Text(label, x + width * 0.5f, y + (height - textHeight) * 0.5f,
                new Color(255, 250, 238, 255), labelScale, UiTextAlign.Center);
        }

        /// <summary>Returns a color copy with a new alpha channel.</summary>
        /// <param name="color">Source color.</param>
        /// <param name="alpha">Alpha in 0..255.</param>
        /// <returns>Color with the requested alpha.</returns>
        internal static Color WithAlpha(Color color, int alpha)
        {
            return new Color((int) color.R, (int) color.G, (int) color.B, Math.Max(0, Math.Min(255, alpha)));
        }

        /// <summary>
        /// Builds the theme using the specified floor
        /// </summary>
        /// <param name="floor">The floor</param>
        /// <param name="shape">The shape</param>
        /// <returns>The ui widget theme</returns>
        private static UiWidgetTheme BuildTheme(RogueTheme floor, UiWidgetShape shape)
        {
            Color accentSoft;
            Color border;
            switch (floor)
            {
                case RogueTheme.FloodedHalls:
                    accentSoft = new Color(92, 188, 236, 255);
                    border = new Color(78, 118, 156, 255);
                    break;
                case RogueTheme.EmberCatacombs:
                    accentSoft = new Color(236, 142, 108, 255);
                    border = new Color(132, 92, 86, 255);
                    break;
                case RogueTheme.ThroneOfAsh:
                    accentSoft = new Color(194, 158, 246, 255);
                    border = new Color(112, 98, 152, 255);
                    break;
                default:
                    accentSoft = new Color(124, 204, 158, 255);
                    border = new Color(92, 124, 110, 255);
                    break;
            }

            return new UiWidgetTheme
            {
                Shape = shape,
                PanelFill = new Color(12, 14, 24, 255),
                PanelRaised = new Color(20, 23, 38, 255),
                Border = border,
                BorderBright = new Color(255, 216, 132, 255),
                Accent = new Color(255, 206, 118, 255),
                AccentSoft = accentSoft,
                ButtonFill = new Color(26, 30, 48, 255),
                ButtonHover = new Color(38, 46, 72, 255),
                ButtonSelected = new Color(66, 54, 94, 255),
                ButtonDisabled = new Color(22, 24, 34, 255),
                Text = new Color(240, 242, 250, 255),
                MutedText = new Color(170, 180, 204, 255),
                SelectedText = new Color(255, 246, 218, 255),
                Track = new Color(6, 8, 14, 255),
                Positive = new Color(122, 232, 164, 255),
                Negative = new Color(255, 112, 120, 255)
            };
        }
    }
}
