namespace Alis.Sample.King.Platform
{
    /// <summary>
    ///     Axis-aligned platform rectangle in world coordinates.
    /// </summary>
    public sealed class KingPlat
    {
        /// <summary>Gets or sets left X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets top Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets width.</summary>
        public float Width { get; set; }

        /// <summary>Gets or sets height.</summary>
        public float Height { get; set; }

        /// <summary>Gets or sets the base left X before motion.</summary>
        public float BaseX { get; set; }

        /// <summary>Gets or sets the base top Y before motion.</summary>
        public float BaseY { get; set; }

        /// <summary>Gets or sets the platform motion behavior.</summary>
        public KingPlatformMotion Motion { get; set; }

        /// <summary>Gets or sets motion amplitude in pixels.</summary>
        public float MoveRange { get; set; }

        /// <summary>Gets or sets motion speed in radians per second.</summary>
        public float MoveSpeed { get; set; }

        /// <summary>Gets or sets motion phase offset in radians.</summary>
        public float Phase { get; set; }

        /// <summary>Gets or sets previous frame left X.</summary>
        public float PrevX { get; set; }

        /// <summary>Gets or sets previous frame top Y.</summary>
        public float PrevY { get; set; }

        /// <summary>Gets or sets this frame horizontal delta.</summary>
        public float DeltaX { get; set; }

        /// <summary>Gets or sets this frame vertical delta.</summary>
        public float DeltaY { get; set; }
    }
}