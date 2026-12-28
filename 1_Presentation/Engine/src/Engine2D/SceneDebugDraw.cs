using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>Primitive kinds supported by the formal debug draw layer.</summary>
    public enum SceneDebugShapeKind
    {
        /// <summary>
        /// The line scene debug shape kind
        /// </summary>
        Line,
        /// <summary>
        /// The rect scene debug shape kind
        /// </summary>
        Rect,
        /// <summary>
        /// The circle scene debug shape kind
        /// </summary>
        Circle,
        /// <summary>
        /// The text scene debug shape kind
        /// </summary>
        Text
    }

    /// <summary>A single retained debug draw command for one frame.</summary>
    public sealed class SceneDebugCommand
    {
        /// <summary>Gets or sets the primitive kind.</summary>
        public SceneDebugShapeKind Kind { get; set; }

        /// <summary>Gets or sets the first point (line start, rect top-left, circle center or text origin).</summary>
        public Vector2F A { get; set; }

        /// <summary>Gets or sets the second point (line end or rect bottom-right).</summary>
        public Vector2F B { get; set; }

        /// <summary>Gets or sets the circle radius.</summary>
        public float Radius { get; set; }

        /// <summary>Gets or sets the stroke thickness.</summary>
        public float Thickness { get; set; } = 1f;

        /// <summary>Gets or sets the RGBA color.</summary>
        public Vector4F Color { get; set; } = new Vector4F(1f, 1f, 1f, 1f);

        /// <summary>Gets or sets the optional text label.</summary>
        public string Text { get; set; } = string.Empty;
    }

    /// <summary>
    ///     Formal debug draw layer for gameplay/editor overlays. Commands are collected per frame
    ///     and are release-gated unless <see cref="AllowInRelease" /> is explicitly enabled.
    /// </summary>
    public sealed class SceneDebugDraw
    {
        /// <summary>
        /// The scene debug command
        /// </summary>
        private readonly List<SceneDebugCommand> _commands = new List<SceneDebugCommand>();

        /// <summary>Gets or sets whether debug drawing is enabled.</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>Gets or sets whether an explicit opt-in allows debug commands in Release builds.</summary>
        public bool AllowInRelease { get; set; }

        /// <summary>Gets whether commands are currently accepted for the active build.</summary>
        #if DEBUG
        public bool IsActive => Enabled;
#else
        public bool IsActive => Enabled && AllowInRelease;
#endif

        /// <summary>Gets the retained commands for the current frame.</summary>
        public IReadOnlyList<SceneDebugCommand> Commands => _commands;

        /// <summary>Gets the number of retained commands.</summary>
        public int CommandCount => _commands.Count;

        /// <summary>Gets how many draw attempts were ignored because debug draw is inactive or invalid.</summary>
        public int DiscardedCount { get; private set; }

        /// <summary>Clears commands for a new frame.</summary>
        public void BeginFrame()
        {
            _commands.Clear();
        }

        /// <summary>Adds a line segment command.</summary>
        public bool Line(Vector2F from, Vector2F to, Vector4F color, float thickness = 1f)
        {
            if (!Accepts(from) || !Accepts(to))
            {
                DiscardedCount++;
                return false;
            }

            _commands.Add(new SceneDebugCommand
            {
                Kind = SceneDebugShapeKind.Line,
                A = from,
                B = to,
                Color = color,
                Thickness = SafeThickness(thickness)
            });
            return true;
        }

        /// <summary>Adds a rectangle outline command from its bounds.</summary>
        public bool Rect(Bounds2D bounds, Vector4F color, float thickness = 1f)
        {
            if (!Accepts(bounds.Min) || !Accepts(bounds.Max))
            {
                DiscardedCount++;
                return false;
            }

            _commands.Add(new SceneDebugCommand
            {
                Kind = SceneDebugShapeKind.Rect,
                A = bounds.Min,
                B = bounds.Max,
                Color = color,
                Thickness = SafeThickness(thickness)
            });
            return true;
        }

        /// <summary>Adds a circle command.</summary>
        public bool Circle(Vector2F center, float radius, Vector4F color, float thickness = 1f)
        {
            if (!Accepts(center) || float.IsNaN(radius) || float.IsInfinity(radius) || radius <= 0f)
            {
                DiscardedCount++;
                return false;
            }

            _commands.Add(new SceneDebugCommand
            {
                Kind = SceneDebugShapeKind.Circle,
                A = center,
                Radius = radius,
                Color = color,
                Thickness = SafeThickness(thickness)
            });
            return true;
        }

        /// <summary>Adds a short text label command.</summary>
        public bool Text(Vector2F position, string text, Vector4F color)
        {
            if (!Accepts(position) || string.IsNullOrEmpty(text))
            {
                DiscardedCount++;
                return false;
            }

            _commands.Add(new SceneDebugCommand
            {
                Kind = SceneDebugShapeKind.Text,
                A = position,
                Color = color,
                Text = text.Length > 256 ? text.Substring(0, 256) : text
            });
            return true;
        }

        /// <summary>
        /// Acceptses the point
        /// </summary>
        /// <param name="point">The point</param>
        /// <returns>The bool</returns>
        private bool Accepts(Vector2F point)
        {
            if (!IsActive)
            {
                return false;
            }

            return !float.IsNaN(point.X) && !float.IsNaN(point.Y) &&
                   !float.IsInfinity(point.X) && !float.IsInfinity(point.Y);
        }

        /// <summary>
        /// Safes the thickness using the specified thickness
        /// </summary>
        /// <param name="thickness">The thickness</param>
        /// <returns>The float</returns>
        private static float SafeThickness(float thickness) =>
            float.IsNaN(thickness) || float.IsInfinity(thickness) || thickness <= 0f
                ? 1f
                : EngineMathF.Min(thickness, 64f);
    }
}
