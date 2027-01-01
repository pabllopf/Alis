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
    ///     Draws the Alis startup splash: a full-screen configurable background with the
    ///     anti-aliased Alis logo and wordmark centered and tinted with a configurable color.
    ///     The splash is presented before the game runtime starts and defaults to 3 seconds;
    ///     it can be disabled or configured through
    ///     <see cref="Alis.Core.Ecs.Systems.Configuration.General.GeneralSetting" />.
    /// </summary>
    public static class AlisBanner
    {
        /// <summary>Wordmark displayed beside the Alis logo.</summary>
        public const string DisplayText = "Alis";

        /// <summary>Default time in seconds the splash remains visible.</summary>
        public const float DefaultDuration = 3f;

        /// <summary>Maximum time in seconds the splash takes to fade in.</summary>
        public const float FadeInDuration = 0.35f;

        /// <summary>Maximum time in seconds the splash takes to fade out.</summary>
        public const float FadeOutDuration = 0.65f;

        /// <summary>Default full-screen background color of the splash (opaque black).</summary>
        public static Color DefaultBackgroundColor => Color.Black;

        /// <summary>Default color of the centered logo and wordmark (opaque white).</summary>
        public static Color DefaultForegroundColor => Color.White;

        /// <summary>Height of the wordmark relative to the logo mark.</summary>
        private const float WordmarkHeightRatio = 0.54f;

        /// <summary>Horizontal gap between the logo and wordmark relative to the logo size.</summary>
        private const float WordmarkGapRatio = 0f;

        /// <summary>Transparent left/right inset of the logo mask relative to its width.</summary>
        private const float LogoHorizontalInsetRatio = 12f / 160f;

        /// <summary>Visible vertical center of the logo mask relative to its height.</summary>
        private const float LogoVerticalCenterRatio = 81.5f / 160f;

        /// <summary>Transparent left/right inset of the wordmark mask relative to its width.</summary>
        private const float WordmarkHorizontalInsetRatio = 3f / 320f;

        /// <summary>
        ///     Computes the splash opacity for the elapsed startup time with the default duration.
        /// </summary>
        /// <param name="elapsedSeconds">Seconds elapsed since the splash started.</param>
        /// <returns>Opacity in the 0..1 range; zero outside the display window.</returns>
        public static float ResolveOpacity(float elapsedSeconds)
        {
            return ResolveOpacity(elapsedSeconds, DefaultDuration);
        }

        /// <summary>
        ///     Computes the splash opacity for the elapsed startup time and configured duration.
        /// </summary>
        /// <param name="elapsedSeconds">Seconds elapsed since the splash started.</param>
        /// <param name="durationSeconds">Total splash duration in seconds.</param>
        /// <returns>Opacity in the 0..1 range; zero outside the display window.</returns>
        public static float ResolveOpacity(float elapsedSeconds, float durationSeconds)
        {
            if (durationSeconds <= 0f || elapsedSeconds <= 0f || elapsedSeconds >= durationSeconds)
            {
                return 0f;
            }

            float fadeInDuration = Math.Min(FadeInDuration, durationSeconds * 0.35f);
            float fadeOutDuration = Math.Min(FadeOutDuration, durationSeconds * 0.35f);
            float fadeIn = fadeInDuration <= 0f ? 1f : Math.Min(1f, elapsedSeconds / fadeInDuration);
            float fadeOut = fadeOutDuration <= 0f ? 1f : Math.Min(1f, (durationSeconds - elapsedSeconds) / fadeOutDuration);
            return Math.Min(fadeIn, fadeOut);
        }

        /// <summary>
        ///     Queues the splash background, centered Alis logo and wordmark with the default
        ///     colors and duration.
        /// </summary>
        /// <param name="ui">Target immediate-mode UI batch.</param>
        /// <param name="viewportWidth">Logical viewport width in pixels.</param>
        /// <param name="viewportHeight">Logical viewport height in pixels.</param>
        /// <param name="elapsedSeconds">Seconds elapsed since the splash started.</param>
        public static void Render(UiBatch ui, int viewportWidth, int viewportHeight, float elapsedSeconds)
        {
            Render(ui, viewportWidth, viewportHeight, elapsedSeconds, DefaultDuration,
                DefaultBackgroundColor, DefaultForegroundColor);
        }

        /// <summary>
        ///     Queues the splash background, centered Alis logo and wordmark with explicit colors
        ///     and the default duration.
        /// </summary>
        /// <param name="ui">Target immediate-mode UI batch.</param>
        /// <param name="viewportWidth">Logical viewport width in pixels.</param>
        /// <param name="viewportHeight">Logical viewport height in pixels.</param>
        /// <param name="elapsedSeconds">Seconds elapsed since the splash started.</param>
        /// <param name="backgroundColor">Full-screen splash background color.</param>
        /// <param name="foregroundColor">Color applied to both the Alis logo and wordmark.</param>
        public static void Render(UiBatch ui, int viewportWidth, int viewportHeight, float elapsedSeconds,
            Color backgroundColor, Color foregroundColor)
        {
            Render(ui, viewportWidth, viewportHeight, elapsedSeconds, DefaultDuration, backgroundColor, foregroundColor);
        }

        /// <summary>
        ///     Queues the splash background, centered Alis logo and wordmark with explicit
        ///     duration and colors.
        /// </summary>
        /// <param name="ui">Target immediate-mode UI batch.</param>
        /// <param name="viewportWidth">Logical viewport width in pixels.</param>
        /// <param name="viewportHeight">Logical viewport height in pixels.</param>
        /// <param name="elapsedSeconds">Seconds elapsed since the splash started.</param>
        /// <param name="durationSeconds">Total splash duration in seconds.</param>
        /// <param name="backgroundColor">Full-screen splash background color.</param>
        /// <param name="foregroundColor">Color applied to both the Alis logo and wordmark.</param>
        public static void Render(UiBatch ui, int viewportWidth, int viewportHeight, float elapsedSeconds,
            float durationSeconds, Color backgroundColor, Color foregroundColor)
        {
            if (ui == null || viewportWidth <= 0 || viewportHeight <= 0)
            {
                return;
            }

            float opacity = ResolveOpacity(elapsedSeconds, durationSeconds);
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

            float logoSize = Clamp(viewportHeight * 0.24f, 64f, 360f);
            float textHeight = logoSize * WordmarkHeightRatio;
            float wordmarkWidth = textHeight * (AlisBannerWordmark.Width / (float) AlisBannerWordmark.Height);
            float gap = logoSize * WordmarkGapRatio;
            float totalWidth = logoSize + gap + wordmarkWidth;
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
                textHeight *= fit;
                wordmarkWidth *= fit;
                gap *= fit;
                totalWidth = logoSize + gap + wordmarkWidth;
            }

            float logoInset = logoSize * LogoHorizontalInsetRatio;
            float wordmarkInset = wordmarkWidth * WordmarkHorizontalInsetRatio;
            float visualWidth = totalWidth - logoInset - wordmarkInset;
            float startX = (viewportWidth - visualWidth) * 0.5f - logoInset;
            float logoY = viewportHeight * 0.5f - logoSize * LogoVerticalCenterRatio;
            float wordmarkY = (viewportHeight - textHeight) * 0.5f;
            ui.Image(AlisBannerLogo.Texture, startX, logoY, logoSize, logoSize, foreground, 0f, true);
            ui.Image(AlisBannerWordmark.Texture, startX + logoSize + gap, wordmarkY, wordmarkWidth, textHeight,
                foreground, 0f, true);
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