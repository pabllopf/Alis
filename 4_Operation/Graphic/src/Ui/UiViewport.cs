// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:UiViewport.cs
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

using Alis.Core.Aspect.Math.Vector;

namespace Alis.Core.Graphic.Ui
{
    /// <summary>
    ///     Describes the transform between a fixed logical UI design size and the physical
    ///     viewport. It centralizes letterbox scaling, centering offsets and pointer mapping
    ///     so every game and tool can render responsive immediate-mode UI consistently.
    /// </summary>
    public readonly struct UiViewport
    {
        /// <summary>Default logical UI width in design pixels.</summary>
        public const float DefaultLogicalWidth = 1280f;

        /// <summary>Default logical UI height in design pixels.</summary>
        public const float DefaultLogicalHeight = 720f;

        /// <summary>
        ///     Initializes a viewport transform from explicit values.
        /// </summary>
        /// <param name="viewportWidth">Physical viewport width in pixels.</param>
        /// <param name="viewportHeight">Physical viewport height in pixels.</param>
        /// <param name="logicalWidth">Logical design width in pixels.</param>
        /// <param name="logicalHeight">Logical design height in pixels.</param>
        /// <param name="scale">Uniform scale applied to logical coordinates.</param>
        /// <param name="offsetX">Horizontal centering offset in viewport pixels.</param>
        /// <param name="offsetY">Vertical centering offset in viewport pixels.</param>
        public UiViewport(int viewportWidth, int viewportHeight, float logicalWidth, float logicalHeight,
            float scale, float offsetX, float offsetY)
        {
            ViewportWidth = viewportWidth;
            ViewportHeight = viewportHeight;
            LogicalWidth = logicalWidth;
            LogicalHeight = logicalHeight;
            Scale = scale > 0f ? scale : 1f;
            OffsetX = offsetX;
            OffsetY = offsetY;
        }

        /// <summary>Gets the physical viewport width in pixels.</summary>
        public int ViewportWidth { get; }

        /// <summary>Gets the physical viewport height in pixels.</summary>
        public int ViewportHeight { get; }

        /// <summary>Gets the logical design width in pixels.</summary>
        public float LogicalWidth { get; }

        /// <summary>Gets the logical design height in pixels.</summary>
        public float LogicalHeight { get; }

        /// <summary>Gets the uniform scale from logical pixels to viewport pixels.</summary>
        public float Scale { get; }

        /// <summary>Gets the horizontal offset of the logical canvas in viewport pixels.</summary>
        public float OffsetX { get; }

        /// <summary>Gets the vertical offset of the logical canvas in viewport pixels.</summary>
        public float OffsetY { get; }

        /// <summary>Gets whether the logical canvas is centered with letterbox offsets.</summary>
        public bool Letterboxed => OffsetX > 0.0001f || OffsetY > 0.0001f;

        /// <summary>
        ///     Fits a logical design canvas inside a physical viewport while preserving aspect ratio.
        /// </summary>
        /// <param name="viewportWidth">Physical viewport width in pixels.</param>
        /// <param name="viewportHeight">Physical viewport height in pixels.</param>
        /// <param name="logicalWidth">Logical design width in pixels.</param>
        /// <param name="logicalHeight">Logical design height in pixels.</param>
        /// <returns>The fitted viewport transform.</returns>
        public static UiViewport Fit(int viewportWidth, int viewportHeight, float logicalWidth = DefaultLogicalWidth, float logicalHeight = DefaultLogicalHeight)
        {
            float safeLogicalWidth = logicalWidth > 0f ? logicalWidth : DefaultLogicalWidth;
            float safeLogicalHeight = logicalHeight > 0f ? logicalHeight : DefaultLogicalHeight;
            int safeViewportWidth = viewportWidth > 0 ? viewportWidth : (int) safeLogicalWidth;
            int safeViewportHeight = viewportHeight > 0 ? viewportHeight : (int) safeLogicalHeight;

            float scaleX = safeViewportWidth / safeLogicalWidth;
            float scaleY = safeViewportHeight / safeLogicalHeight;
            float scale = scaleX < scaleY ? scaleX : scaleY;
            if (scale <= 0f)
            {
                scale = 1f;
            }

            float renderedWidth = safeLogicalWidth * scale;
            float renderedHeight = safeLogicalHeight * scale;
            float offsetX = (safeViewportWidth - renderedWidth) * 0.5f;
            float offsetY = (safeViewportHeight - renderedHeight) * 0.5f;
            return new UiViewport(safeViewportWidth, safeViewportHeight, safeLogicalWidth, safeLogicalHeight, scale, offsetX, offsetY);
        }

        /// <summary>
        ///     Applies this transform to every command currently queued in the batch.
        /// </summary>
        /// <param name="batch">The UI batch to transform.</param>
        public void Apply(UiBatch batch)
        {
            batch?.Transform(Scale, OffsetX, OffsetY);
        }

        /// <summary>
        ///     Converts physical viewport coordinates to logical design coordinates.
        /// </summary>
        /// <param name="viewportX">Viewport X coordinate in pixels.</param>
        /// <param name="viewportY">Viewport Y coordinate in pixels.</param>
        /// <returns>The logical coordinate.</returns>
        public Vector2F ToLogical(float viewportX, float viewportY)
        {
            return new Vector2F((viewportX - OffsetX) / Scale, (viewportY - OffsetY) / Scale);
        }

        /// <summary>
        ///     Converts logical design coordinates to physical viewport coordinates.
        /// </summary>
        /// <param name="logicalX">Logical X coordinate in pixels.</param>
        /// <param name="logicalY">Logical Y coordinate in pixels.</param>
        /// <returns>The viewport coordinate.</returns>
        public Vector2F ToViewport(float logicalX, float logicalY)
        {
            return new Vector2F(logicalX * Scale + OffsetX, logicalY * Scale + OffsetY);
        }
    }
}
