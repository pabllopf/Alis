// --------------------------------------------------------------------------
//  File: InfernalDirector.Widgets.cs
//  Alis: INFERNAL PROTOCOL - image-layer widget fallbacks for HUD and frozen-world overlays
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The infernal director class
    /// </summary>
    public sealed partial class InfernalDirector
    {
        /// <summary>
        /// Opaques the color using the specified color
        /// </summary>
        /// <param name="color">The color</param>
        /// <returns>The color</returns>
        private static Color OpaqueColor(Color color)
        {
            return new Color((int)color.R, (int)color.G, (int)color.B, 255);
        }

        /// <summary>
        /// Alphas the color using the specified color
        /// </summary>
        /// <param name="color">The color</param>
        /// <param name="alpha">The alpha</param>
        /// <returns>The color</returns>
        private static Color AlphaColor(Color color, int alpha)
        {
            return new Color((int)color.R, (int)color.G, (int)color.B,
                Math.Max(0, Math.Min(255, alpha)));
        }

        /// <summary>
        /// Overlays the scrim using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="alpha">The alpha</param>
        /// <param name="tint">The tint</param>
        private void OverlayScrim(UiBatch ui, int alpha, Color tint)
        {
            Solid(ui, 0f, 0f, GameConfig.DesignWidth, GameConfig.DesignHeight, AlphaColor(tint, alpha));
        }

        /// <summary>
        /// Overlays the panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="selected">The selected</param>
        /// <param name="modal">The modal</param>
        private void OverlayPanel(UiBatch ui, float x, float y, float width, float height, bool selected, bool modal)
        {
            if (width <= 0f || height <= 0f) return;
            Color fill = OpaqueColor(IndustrialTheme.PanelFill);
            Color border = selected ? IndustrialTheme.BorderBright : IndustrialTheme.Border;
            if (modal)
            {
                Solid(ui, x + 4f, y + 5f, width, height, new Color(0, 0, 0, 120));
                Solid(ui, x + 2f, y + 2f, width, height, new Color(0, 0, 0, 70));
            }

            Solid(ui, x, y, width, height, fill);
            Solid(ui, x, y, width, 3f, new Color(14, 8, 8, 255));
            Solid(ui, x + 1f, y + 3f, width - 2f, 1f, new Color(255, 220, 190, 20));
            Solid(ui, x + 4f, y + height - 5f, width - 8f, 1f, AlphaColor(IndustrialTheme.Accent, 90));
            Outline(ui, x, y, width, height, selected ? 2.4f : 1.6f, border);
            if (selected)
            {
                Solid(ui, x + 4f, y + 5f, 3f, height - 10f, IndustrialTheme.Accent);
            }

            const float cut = 9f;
            Solid(ui, x, y + cut, 3f, cut, border);
            Solid(ui, x + cut, y, cut, 3f, border);
            Solid(ui, x + width - cut * 2f, y, cut, 3f, border);
            Solid(ui, x + width - 3f, y + cut, 3f, cut, border);
            Solid(ui, x, y + height - cut * 2f, 3f, cut, border);
            Solid(ui, x + cut, y + height - 3f, cut, 3f, border);
            Solid(ui, x + width - cut * 2f, y + height - 3f, cut, 3f, border);
            Solid(ui, x + width - 3f, y + height - cut * 2f, 3f, cut, border);
        }

        /// <summary>
        /// Overlays the button using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="rect">The rect</param>
        /// <param name="label">The label</param>
        /// <param name="selected">The selected</param>
        /// <param name="enabled">The enabled</param>
        /// <param name="textScale">The text scale</param>
        private void OverlayButton(UiBatch ui, InfernalRect rect, string label, bool selected, bool enabled = true,
            float textScale = 0.68f)
        {
            bool hover = Hover(_mouseX, _mouseY, rect);
            Color fill = !enabled ? IndustrialTheme.ButtonDisabled :
                selected ? IndustrialTheme.ButtonSelected :
                hover ? IndustrialTheme.ButtonHover : IndustrialTheme.ButtonFill;
            fill = OpaqueColor(fill);
            Color border = selected ? IndustrialTheme.BorderBright :
                hover ? IndustrialTheme.AccentSoft : IndustrialTheme.Border;
            Solid(ui, rect.X + 2f, rect.Y + 3f, rect.Width, rect.Height, new Color(0, 0, 0, selected ? 105 : 70));
            Solid(ui, rect.X, rect.Y, rect.Width, rect.Height, fill);
            Solid(ui, rect.X + 1f, rect.Y + 1f, rect.Width - 2f, Math.Max(2f, rect.Height * 0.24f),
                new Color(255, 255, 255, 20));
            Solid(ui, rect.X + 1f, rect.Y + rect.Height - 3f, rect.Width - 2f, 2f, new Color(0, 0, 0, 70));
            Outline(ui, rect.X, rect.Y, rect.Width, rect.Height, selected ? 2.4f : 1.5f, border);
            if (selected)
            {
                Solid(ui, rect.X + 4f, rect.Y + 4f, 3f, rect.Height - 8f, IndustrialTheme.Accent);
                Solid(ui, rect.X + rect.Width - 7f, rect.Y + 4f, 3f, rect.Height - 8f, IndustrialTheme.Accent);
            }

            float scale = Math.Max(0.65f, textScale);
            Color textColor = enabled ? (selected ? IndustrialTheme.SelectedText : IndustrialTheme.Text) : IndustrialTheme.MutedText;
            float textY = rect.Y + (rect.Height - BitmapFont.LineHeight * scale) * 0.5f;
            DrawText(ui, label, rect.CenterX, textY, textColor, scale, UiTextAlign.Center);
        }

        /// <summary>
        /// Overlays the bar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="value">The value</param>
        /// <param name="fill">The fill</param>
        /// <param name="ticks">The ticks</param>
        private void OverlayBar(UiBatch ui, float x, float y, float width, float height, float value, Color fill, int ticks = 0)
        {
            float normalized = Math.Max(0f, Math.Min(1f, value));
            Solid(ui, x, y, width, height, OpaqueColor(IndustrialTheme.Track));
            float fillWidth = width * normalized;
            if (fillWidth > 0f)
            {
                Solid(ui, x, y, fillWidth, height, fill);
                Solid(ui, x + 1f, y + 1f, Math.Max(0f, fillWidth - 2f), Math.Max(1f, height * 0.32f),
                    new Color(255, 255, 255, 55));
                Solid(ui, x, y + height - Math.Max(1f, height * 0.25f), fillWidth, Math.Max(1f, height * 0.25f),
                    new Color(0, 0, 0, 42));
            }

            for (int i = 1; i <= ticks; i++)
            {
                float tx = x + width * i / (ticks + 1f);
                Solid(ui, tx, y + 1f, 1f, height - 2f, new Color(0, 0, 0, 75));
            }

            Outline(ui, x, y, width, height, 1.5f, AlphaColor(IndustrialTheme.Border, 235));
        }

        /// <summary>
        /// Overlays the slider using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="valueText">The value text</param>
        /// <param name="focused">The focused</param>
        /// <param name="labelScale">The label scale</param>
        private void OverlaySlider(UiBatch ui, float x, float y, float width, string label, float value,
            string valueText, bool focused, float labelScale = 0.65f)
        {
            float scale = Math.Max(0.65f, labelScale);
            float normalized = Math.Max(0f, Math.Min(1f, value));
            DrawText(ui, label ?? string.Empty, x, y, focused ? IndustrialTheme.SelectedText : IndustrialTheme.Text, scale);
            if (!string.IsNullOrEmpty(valueText))
            {
                DrawText(ui, valueText, x + width, y, IndustrialTheme.Accent, scale, UiTextAlign.Right);
            }

            float trackY = y + BitmapFont.LineHeight * scale + 8f;
            const float trackHeight = 10f;
            Solid(ui, x, trackY, width, trackHeight, OpaqueColor(IndustrialTheme.Track));
            Solid(ui, x + 1f, trackY + 1f, width - 2f, 2f, new Color(255, 255, 255, 18));
            float fillWidth = Math.Max(trackHeight, width * normalized);
            Solid(ui, x, trackY, fillWidth, trackHeight, focused ? IndustrialTheme.Accent : IndustrialTheme.AccentSoft);
            Solid(ui, x + 1f, trackY + 1f, Math.Max(0f, fillWidth - 2f), 2f, new Color(255, 255, 255, 56));
            for (int i = 1; i < 4; i++)
            {
                float tickX = x + width * i / 4f;
                Solid(ui, tickX, trackY - 2f, 1f, trackHeight + 4f, AlphaColor(IndustrialTheme.Border, 170));
            }

            float knobX = x + (width - 14f) * normalized;
            Solid(ui, knobX + 1f, trackY - 4f, 14f, 18f, new Color(0, 0, 0, 110));
            Solid(ui, knobX, trackY - 5f, 14f, 18f, focused ? IndustrialTheme.BorderBright : IndustrialTheme.Border);
            Solid(ui, knobX + 2f, trackY - 2f, 10f, 12f, OpaqueColor(IndustrialTheme.PanelRaised));
            Solid(ui, knobX + 4f, trackY + 1f, 6f, 5f, focused ? IndustrialTheme.Accent : IndustrialTheme.AccentSoft);
            Outline(ui, x, trackY, width, trackHeight, 1.5f,
                focused ? IndustrialTheme.BorderBright : AlphaColor(IndustrialTheme.Border, 210));
        }

        /// <summary>
        /// Overlays the toggle using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="label">The label</param>
        /// <param name="on">The on</param>
        /// <param name="focused">The focused</param>
        /// <param name="textScale">The text scale</param>
        private void OverlayToggle(UiBatch ui, float x, float y, float width, float height, string label, bool on,
            bool focused, float textScale = 0.68f)
        {
            float scale = Math.Max(0.65f, textScale);
            Solid(ui, x, y, width, height, OpaqueColor(focused ? IndustrialTheme.ButtonHover : IndustrialTheme.ButtonFill));
            Outline(ui, x, y, width, height, focused ? 2f : 1f,
                focused ? IndustrialTheme.BorderBright : IndustrialTheme.Border);
            float textY = y + (height - BitmapFont.LineHeight * scale) * 0.5f;
            DrawText(ui, label ?? string.Empty, x + 12f, textY, IndustrialTheme.Text, scale);

            const float switchW = 42f;
            const float switchH = 18f;
            float sx = x + width - switchW - 12f;
            float sy = y + (height - switchH) * 0.5f;
            Solid(ui, sx, sy, switchW, switchH, on ? new Color(34, 82, 54, 255) : OpaqueColor(IndustrialTheme.Track));
            Outline(ui, sx, sy, switchW, switchH, 1.5f,
                on ? IndustrialTheme.Positive : IndustrialTheme.MutedText);
            float knobX = on ? sx + switchW - 16f : sx + 2f;
            Solid(ui, knobX, sy + 2f, 14f, switchH - 4f, on ? IndustrialTheme.Positive : IndustrialTheme.MutedText);
        }

        /// <summary>
        /// Overlays the chip using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="label">The label</param>
        /// <param name="accent">The accent</param>
        /// <param name="textScale">The text scale</param>
        private void OverlayChip(UiBatch ui, float x, float y, float width, float height, string label, Color accent,
            float textScale = 0.65f)
        {
            float scale = Math.Max(0.65f, textScale);
            Color color = accent;
            Solid(ui, x, y, width, height, OpaqueColor(IndustrialTheme.PanelRaised));
            Solid(ui, x, y, 4f, height, color);
            Outline(ui, x, y, width, height, 1f, AlphaColor(color, 210));
            if (!string.IsNullOrEmpty(label))
            {
                float textY = y + (height - BitmapFont.LineHeight * scale) * 0.5f;
                DrawText(ui, label, x + 8f, textY, IndustrialTheme.Text, scale);
            }
        }
    }
}
