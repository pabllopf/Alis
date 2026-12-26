using System;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Core.Engine2D
{
    /// <summary>
    ///     Maps world space to a screen-space viewport.
    /// </summary>
    public sealed class SceneView
    {
        /// <summary>
        ///     Gets or sets the screen-space top-left corner of the viewport.
        /// </summary>
        public Vector2F Origin { get; set; }

        /// <summary>
        ///     Gets or sets the screen-space viewport size.
        /// </summary>
        public Vector2F Size { get; set; }

        /// <summary>
        ///     Gets or sets the world point at the center of the viewport.
        /// </summary>
        public Vector2F Center { get; set; }

        /// <summary>
        ///     Gets or sets the zoom in pixels per world unit.
        /// </summary>
        public float Zoom { get; set; } = 1f;

        /// <summary>
        ///     Gets the screen-space center of the viewport.
        /// </summary>
        public Vector2F ScreenCenter => new Vector2F(Origin.X + Size.X * 0.5f, Origin.Y + Size.Y * 0.5f);

        /// <summary>
        ///     Converts a world point to screen space.
        /// </summary>
        public Vector2F WorldToScreen(Vector2F world)
        {
            return new Vector2F(
                Origin.X + Size.X * 0.5f + (world.X - Center.X) * Zoom,
                Origin.Y + Size.Y * 0.5f + (world.Y - Center.Y) * Zoom);
        }

        /// <summary>
        ///     Converts a screen point to world space.
        /// </summary>
        public Vector2F ScreenToWorld(Vector2F screen)
        {
            float zoom = EngineMathF.Abs(Zoom) < 0.0001f ? 0.0001f : Zoom;
            return new Vector2F(
                Center.X + (screen.X - Origin.X - Size.X * 0.5f) / zoom,
                Center.Y + (screen.Y - Origin.Y - Size.Y * 0.5f) / zoom);
        }

        /// <summary>
        ///     Gets the visible world rectangle.
        /// </summary>
        public Bounds2D VisibleWorldBounds
        {
            get
            {
                Vector2F min = ScreenToWorld(Origin);
                Vector2F max = ScreenToWorld(new Vector2F(Origin.X + Size.X, Origin.Y + Size.Y));
                return new Bounds2D(min, max);
            }
        }

        /// <summary>
        ///     Fits the given bounds inside the viewport with a pixel padding.
        /// </summary>
        public void Fit(Bounds2D bounds, float padding)
        {
            Vector2F size = bounds.Size;
            float safeWidth = EngineMathF.Max(1f, size.X);
            float safeHeight = EngineMathF.Max(1f, size.Y);
            float availableWidth = EngineMathF.Max(16f, Size.X - padding * 2f);
            float availableHeight = EngineMathF.Max(16f, Size.Y - padding * 2f);
            Zoom = EngineMath.Clamp(EngineMathF.Min(availableWidth / safeWidth, availableHeight / safeHeight), 0.05f, 8f);
            Center = bounds.Center;
        }
    }
}
