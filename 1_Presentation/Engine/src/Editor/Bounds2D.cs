using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     A 2D axis-aligned bounding box.
    /// </summary>
    public struct Bounds2D
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="Bounds2D" /> struct.
        /// </summary>
        public Bounds2D(Vector2F min, Vector2F max)
        {
            Min = min;
            Max = max;
        }

        /// <summary>
        ///     Gets or sets the minimum corner.
        /// </summary>
        public Vector2F Min { get; set; }

        /// <summary>
        ///     Gets or sets the maximum corner.
        /// </summary>
        public Vector2F Max { get; set; }

        /// <summary>
        ///     Gets the center of the bounds.
        /// </summary>
        public Vector2F Center => new Vector2F((Min.X + Max.X) * 0.5f, (Min.Y + Max.Y) * 0.5f);

        /// <summary>
        ///     Gets the size of the bounds.
        /// </summary>
        public Vector2F Size => new Vector2F(Max.X - Min.X, Max.Y - Min.Y);

        /// <summary>
        ///     Expands the bounds by the given amount on every side.
        /// </summary>
        public Bounds2D Expand(float amount) =>
            new Bounds2D(new Vector2F(Min.X - amount, Min.Y - amount), new Vector2F(Max.X + amount, Max.Y + amount));

        /// <summary>
        ///     Returns true when the point is inside the bounds.
        /// </summary>
        public bool Contains(Vector2F point) =>
            point.X >= Min.X && point.X <= Max.X && point.Y >= Min.Y && point.Y <= Max.Y;

        /// <summary>
        ///     Returns true when the two bounds intersect.
        /// </summary>
        public bool Intersects(Bounds2D other) =>
            Max.X > other.Min.X && Min.X < other.Max.X && Max.Y > other.Min.Y && Min.Y < other.Max.Y;

        /// <summary>
        ///     Returns the union of both bounds.
        /// </summary>
        public Bounds2D Merge(Bounds2D other) =>
            new Bounds2D(
                new Vector2F(System.MathF.Min(Min.X, other.Min.X), System.MathF.Min(Min.Y, other.Min.Y)),
                new Vector2F(System.MathF.Max(Max.X, other.Max.X), System.MathF.Max(Max.Y, other.Max.Y)));

        /// <summary>
        ///     Creates bounds from a minimum corner and a size.
        /// </summary>
        public static Bounds2D FromMinAndSize(Vector2F min, Vector2F size) =>
            new Bounds2D(min, new Vector2F(min.X + size.X, min.Y + size.Y));
    }
}
