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
    ///     Draws the default "Made with Alis" launch banner over every game frame for a short
    ///     fade-in, hold and fade-out window. The banner can be disabled through
    ///     <see cref="Alis.Core.Ecs.Systems.Configuration.General.GeneralSetting.ShowAlisBanner" />.
    /// </summary>
    public static class AlisBanner
    {
        /// <summary>Text displayed by the default Alis launch banner.</summary>
        public const string DefaultText = "Made with Alis";

        /// <summary>Total time in seconds the banner remains visible.</summary>
        public const float DefaultDuration = 3f;

        /// <summary>Time in seconds the banner takes to fade in.</summary>
        public const float FadeInDuration = 0.35f;

        /// <summary>Time in seconds the banner takes to fade out.</summary>
        public const float FadeOutDuration = 0.65f;

        /// <summary>Minimum banner height in logical pixels.</summary>
        private const float MinimumHeight = 40f;

        /// <summary>Maximum banner height in logical pixels.</summary>
        private const float MaximumHeight = 64f;

        /// <summary>Minimum banner width in logical pixels.</summary>
        private const float MinimumWidth = 240f;

        /// <summary>Horizontal margin kept free around the banner in logical pixels.</summary>
        private const float HorizontalMargin = 16f;

        /// <summary>
        ///     Computes the banner opacity for the elapsed launch time.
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
        ///     Queues the banner geometry and text into the immediate-mode UI batch.
        /// </summary>
        /// <param name="ui">Target immediate-mode UI batch.</param>
        /// <param name="viewportWidth">Logical viewport width in pixels.</param>
        /// <param name="viewportHeight">Logical viewport height in pixels.</param>
        /// <param name="elapsedSeconds">Seconds elapsed since the game started drawing.</param>
        public static void Render(UiBatch ui, int viewportWidth, int viewportHeight, float elapsedSeconds)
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

            float bannerHeight = Clamp(viewportHeight * 0.075f, MinimumHeight, MaximumHeight);
            float textScale = Clamp(bannerHeight / 42f, 1f, 1.5f);
            float textWidth = BitmapFont.MeasureWidth(DefaultText, textScale);
            float padding = bannerHeight * 0.9f;
            float maxWidth = Math.Max(MinimumWidth, viewportWidth - HorizontalMargin * 2f);
            float bannerWidth = Math.Min(Clamp(textWidth + padding * 2f, MinimumWidth, maxWidth), viewportWidth);
            float margin = Math.Max(16f, viewportHeight * 0.04f);
            float x = (viewportWidth - bannerWidth) * 0.5f;
            float y = viewportHeight - margin - bannerHeight;

            int surfaceAlpha = (int) Math.Round(212f * opacity);
            int shadowAlpha = (int) Math.Round(110f * opacity);
            int accentAlpha = (int) Math.Round(238f * opacity);
            int textAlpha = (int) Math.Round(255f * opacity);
            Color surface = new Color(17, 20, 27, surfaceAlpha);
            Color shadow = new Color(0, 0, 0, shadowAlpha);
            Color accent = new Color(255, 210, 102, accentAlpha);
            Color text = new Color(255, 246, 224, textAlpha);

            ui.Rect(x + 4f, y + 4f, bannerWidth, bannerHeight, shadow);
            ui.Panel(x, y, bannerWidth, bannerHeight, surface, accent, 2f);
            ui.Rect(x, y, 5f, bannerHeight, accent);
            float textY = y + (bannerHeight - BitmapFont.LineHeight * textScale) * 0.5f;
            ui.Text(DefaultText, x + bannerWidth * 0.5f, textY, text, textScale, UiTextAlign.Center, true);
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