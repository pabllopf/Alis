// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AlisBanner.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;

namespace Alis.Core.Ecs.Components.Ui
{
    /// <summary>
    ///     Draws the default Alis launch splash: a full-screen configurable background with the
    ///     Alis logo and wordmark centered and tinted with a configurable foreground color.
    ///     Visibility defaults to enabled and can be disabled through
    ///     <see cref="Alis.Core.Ecs.Systems.Configuration.General.GeneralSetting.ShowAlisBanner" />.
    /// </summary>
    public static class AlisBanner
    {
        /// <summary>Wordmark displayed beside the Alis logo.</summary>
        public const string DisplayText = "Alis";

        /// <summary>Total time in seconds the splash remains visible.</summary>
        public const float DefaultDuration = 3f;

        /// <summary>Time in seconds the splash takes to fade in.</summary>
        public const float FadeInDuration = 0.35f;

        /// <summary>Time in seconds the splash takes to fade out.</summary>
        public const float FadeOutDuration = 0.65f;

        /// <summary>Default full-screen background color of the splash (opaque black).</summary>
        public static Color DefaultBackgroundColor => Color.Black;

        /// <summary>Default color of the centered logo and wordmark (opaque white).</summary>
        public static Color DefaultForegroundColor => Color.White;

        /// <summary>
        ///     Computes the splash opacity for the elapsed launch time.
        /// </summary>
        /// <param name="elapsedSeconds">Seconds elapsed since the game started drawing.</param>
        /// <returns>Opacity in the 0..1 range; zero outside the display window.</returns>
        public static float ResolveOpacity(float elapsedSeconds)
        {
            if (elapsedSeconds <= 0f || elapsedSeconds >= DefaultDuration)
            {
                return 0f;
            }

            float fadeIn = Math.Min(1f, elapsedSeconds / FadeInDuration);
            float fadeOut = Math.Min(1f, (DefaultDuration - elapsedSeconds) / FadeOutDuration);
            return Math.Min(fadeIn, fadeOut);
        }

        /// <summary>
        ///     Queues the splash background, centered Alis logo and wordmark with the default colors.
        /// </summary>
        /// <param name="ui">Target immediate-mode UI batch.</param>
        /// <param name="viewportWidth">Logical viewport width in pixels.</param>
        /// <param name="viewportHeight">Logical viewport height in pixels.</param>
        /// <param name="elapsedSeconds">Seconds elapsed since the game started drawing.</param>
        public static void Render(UiBatch ui, int viewportWidth, int viewportHeight, float elapsedSeconds)
        {
            Render(ui, viewportWidth, viewportHeight, elapsedSeconds, DefaultBackgroundColor, DefaultForegroundColor);
        }

        /// <summary>
        ///     Queues the splash background, centered Alis logo and wordmark with explicit colors.
        /// </summary>
        /// <param name="ui">Target immediate-mode UI batch.</param>
        /// <param name="viewportWidth">Logical viewport width in pixels.</param>
        /// <param name="viewportHeight">Logical viewport height in pixels.</param>
        /// <param name="elapsedSeconds">Seconds elapsed since the game started drawing.</param>
        /// <param name="backgroundColor">Full-screen splash background color.</param>
        /// <param name="foregroundColor">Color applied to both the Alis logo and wordmark.</param>
        public static void Render(UiBatch ui, int viewportWidth, int viewportHeight, float elapsedSeconds,
            Color backgroundColor, Color foregroundColor)
        {
            if (ui == null || viewportWidth <= 0 || viewportHeight <= 0)
            {
                return;
            }

            float opacity = ResolveOpacity(elapsedSeconds);
            if (opacity <= 0f)
            {
                return;
            }

            Color background = ScaleAlpha(backgroundColor, opacity);
            if (background.A > 0)
            {
                ui.Rect(0f, 0f, viewportWidth, viewportHeight, background);
            }

            Color foreground = ScaleAlpha(foregroundColor, opacity);
            if (foreground.A == 0)
            {
                return;
            }

            float logoSize = Clamp(viewportHeight * 0.24f, 64f, 240f);
            float textScale = logoSize / (BitmapFont.LineHeight * 1.15f);
            float gap = logoSize * 0.22f;
            float textWidth = BitmapFont.MeasureWidth(DisplayText, textScale);
            float totalWidth = logoSize + gap + textWidth;
            float fit = 1f;
            float maxWidth = viewportWidth * 0.82f;
            float maxHeight = viewportHeight * 0.8f;
            if (totalWidth > maxWidth && totalWidth > 0f)
            {
                fit = Math.Min(fit, maxWidth / totalWidth);
            }

            if (logoSize > maxHeight && logoSize > 0f)
            {
                fit = Math.Min(fit, maxHeight / logoSize);
            }

            if (fit < 1f)
            {
                logoSize *= fit;
                gap *= fit;
                textScale *= fit;
                textWidth = BitmapFont.MeasureWidth(DisplayText, textScale);
                totalWidth = logoSize + gap + textWidth;
            }

            float startX = (viewportWidth - totalWidth) * 0.5f;
            float logoY = (viewportHeight - logoSize) * 0.5f;
            float textY = (viewportHeight - BitmapFont.LineHeight * textScale) * 0.5f;
            ui.Image(AlisBannerLogo.Logo, startX, logoY, logoSize, logoSize, foreground);
            ui.Text(DisplayText, startX + logoSize + gap, textY, foreground, textScale, UiTextAlign.Left, false);
        }

        /// <summary>
        ///     Scales a color alpha channel by the splash opacity while preserving RGB channels.
        /// </summary>
        /// <param name="color">Source color.</param>
        /// <param name="opacity">Opacity multiplier in the 0..1 range.</param>
        /// <returns>The color with scaled alpha.</returns>
        private static Color ScaleAlpha(Color color, float opacity)
        {
            int alpha = (int) Math.Round(color.A * opacity);
            return new Color(color.R, color.G, color.B, alpha);
        }

        /// <summary>
        ///     Clamps a value to the inclusive range bounded by the supplied limits.
        /// </summary>
        /// <param name="value">Value to clamp.</param>
        /// <param name="min">Lower bound.</param>
        /// <param name="max">Upper bound.</param>
        /// <returns>The clamped value.</returns>
        private static float Clamp(float value, float min, float max)
        {
            if (value < min)
            {
                return min;
            }

            return value > max ? max : value;
        }
    }
}