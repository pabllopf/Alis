//  --------------------------------------------------------------------------
//  File:ScreenLayout.cs
//  Alis Sample RTS - resolution-independent logical viewport and pointer mapping
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Numerics;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Presentation
{
    /// <summary>
    ///     Maps between physical window units and the logical coordinate space used by the HUD
    ///     and front-end screens. A uniform scale preserves aspect ratio and pointer round-trips
    ///     exactly; front-end layouts are centered with letterboxing and gameplay always fills
    ///     the whole window.
    /// </summary>
    public readonly struct ScreenLayout
    {
        /// <summary>Creates a layout transform.</summary>
        /// <param name="scale">Logical-to-window uniform scale.</param>
        /// <param name="offsetX">Horizontal offset of the logical canvas in window units.</param>
        /// <param name="offsetY">Vertical offset of the logical canvas in window units.</param>
        /// <param name="logicalWidth">Logical viewport width used by UI and HUD code.</param>
        /// <param name="logicalHeight">Logical viewport height used by UI and HUD code.</param>
        public ScreenLayout(float scale, float offsetX, float offsetY, int logicalWidth, int logicalHeight)
        {
            Scale = scale;
            OffsetX = offsetX;
            OffsetY = offsetY;
            LogicalWidth = logicalWidth;
            LogicalHeight = logicalHeight;
        }

        /// <summary>Uniform scale applied to logical coordinates to reach window units.</summary>
        public float Scale { get; }

        /// <summary>Horizontal offset of the logical canvas in window units.</summary>
        public float OffsetX { get; }

        /// <summary>Vertical offset of the logical canvas in window units.</summary>
        public float OffsetY { get; }

        /// <summary>Logical viewport width in design pixels.</summary>
        public int LogicalWidth { get; }

        /// <summary>Logical viewport height in design pixels.</summary>
        public int LogicalHeight { get; }

        /// <summary>True when the logical canvas is letterboxed (aspect ratio differs from 16:9).</summary>
        public bool Letterboxed => MathF.Abs(OffsetX) > 0.01f || MathF.Abs(OffsetY) > 0.01f;

        /// <summary>Converts a window-unit pointer position into logical coordinates.</summary>
        /// <param name="windowX">Pointer X in window units.</param>
        /// <param name="windowY">Pointer Y in window units.</param>
        /// <returns>Pointer in logical design coordinates.</returns>
        public Vector2 ToLogical(float windowX, float windowY)
        {
            float safeScale = Scale > 0.0001f ? Scale : 1f;
            return new Vector2((windowX - OffsetX) / safeScale, (windowY - OffsetY) / safeScale);
        }

        /// <summary>Converts logical coordinates into window units.</summary>
        /// <param name="logicalX">Logical X coordinate.</param>
        /// <param name="logicalY">Logical Y coordinate.</param>
        /// <returns>Position in window units.</returns>
        public Vector2 ToWindow(float logicalX, float logicalY)
        {
            return new Vector2(logicalX * Scale + OffsetX, logicalY * Scale + OffsetY);
        }
    }

    /// <summary>Computes resolution-independent layouts for front-end screens and gameplay.</summary>
    public static class ScreenLayoutCalculator
    {
        /// <summary>Width of the fixed front-end design canvas.</summary>
        public const float DesignWidth = 1280f;

        /// <summary>Height of the fixed front-end design canvas.</summary>
        public const float DesignHeight = 720f;

        /// <summary>Minimum logical width kept for the in-game HUD.</summary>
        public const float MinGameLogicalWidth = 1000f;

        /// <summary>Minimum logical height kept for the in-game HUD.</summary>
        public const float MinGameLogicalHeight = 620f;

        /// <summary>
        ///     Front-end screens use a fixed 1280×720 design canvas scaled uniformly to fit the
        ///     window and centered with letterboxing where the aspect ratio differs.
        /// </summary>
        /// <param name="windowWidth">Window content width in window units.</param>
        /// <param name="windowHeight">Window content height in window units.</param>
        /// <returns>The layout transform.</returns>
        public static ScreenLayout FrontEnd(int windowWidth, int windowHeight)
        {
            int w = Math.Max(1, windowWidth);
            int h = Math.Max(1, windowHeight);
            float scale = MathF.Min(w / DesignWidth, h / DesignHeight);
            if (scale <= 0f || float.IsNaN(scale))
            {
                scale = 1f;
            }

            float offsetX = (w - DesignWidth * scale) * 0.5f;
            float offsetY = (h - DesignHeight * scale) * 0.5f;
            return new ScreenLayout(scale, offsetX, offsetY, (int) DesignWidth, (int) DesignHeight);
        }

        /// <summary>
        ///     Gameplay uses the whole window. The logical viewport scales with the window height
        ///     (720 design units) and the accessibility UI scale, while keeping a minimum readable
        ///     logical size so the HUD never overlaps itself on small windows.
        /// </summary>
        /// <param name="windowWidth">Window content width in window units.</param>
        /// <param name="windowHeight">Window content height in window units.</param>
        /// <param name="uiScale">Accessibility UI scale in [0.8, 1.3].</param>
        /// <returns>The gameplay layout transform (offsets are zero).</returns>
        public static ScreenLayout Gameplay(int windowWidth, int windowHeight, float uiScale)
        {
            int w = Math.Max(1, windowWidth);
            int h = Math.Max(1, windowHeight);
            float accessibility = Math.Clamp(uiScale <= 0f ? 1f : uiScale, 0.8f, 1.3f);
            float baseScale = MathF.Min(h / DesignHeight, w / MinGameLogicalWidth);
            float scale = baseScale * accessibility;
            scale = MathF.Min(scale, w / MinGameLogicalWidth);
            scale = MathF.Min(scale, h / MinGameLogicalHeight);
            if (scale <= 0.0001f || float.IsNaN(scale))
            {
                scale = 1f;
            }

            int logicalWidth = Math.Max(1, (int) MathF.Round(w / scale));
            int logicalHeight = Math.Max(1, (int) MathF.Round(h / scale));
            // Recompute a uniform fit so the rounded logical viewport fills the window exactly.
            float fittedScale = MathF.Min(w / (float) logicalWidth, h / (float) logicalHeight);
            if (fittedScale > 0f)
            {
                scale = fittedScale;
            }

            return new ScreenLayout(scale, 0f, 0f, logicalWidth, logicalHeight);
        }

        /// <summary>Parses a "WxH" resolution label, returning false for malformed or tiny values.</summary>
        /// <param name="label">Resolution label such as 1600x900.</param>
        /// <param name="width">Parsed width.</param>
        /// <param name="height">Parsed height.</param>
        /// <returns>True when the label is valid.</returns>
        public static bool TryParseResolution(string label, out int width, out int height)
        {
            width = 0;
            height = 0;
            if (string.IsNullOrWhiteSpace(label))
            {
                return false;
            }

            int separator = label.IndexOf('x');
            if (separator <= 0 || separator >= label.Length - 1)
            {
                separator = label.IndexOf('X');
            }

            if (separator <= 0 || separator >= label.Length - 1)
            {
                return false;
            }

            if (!int.TryParse(label.Substring(0, separator), out width) ||
                !int.TryParse(label.Substring(separator + 1), out height))
            {
                return false;
            }

            return width >= 640 && width <= 7680 && height >= 360 && height <= 4320;
        }
    }
}
