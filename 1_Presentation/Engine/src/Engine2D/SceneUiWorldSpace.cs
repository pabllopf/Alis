using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     World-space UI adapter that maps a logical <see cref="SceneUiCanvas" /> onto a world rectangle
    ///     attached to a host object and routes world pointer coordinates into canvas events.
    /// </summary>
    public sealed class SceneUiWorldCanvas
    {
        /// <summary>Initializes a world-space UI surface with its own logical canvas.</summary>
        public SceneUiWorldCanvas(Vector2F worldSize, float pixelsPerUnit = 1f)
        {
            WorldSize = worldSize.X > 0f && worldSize.Y > 0f
                ? worldSize
                : new Vector2F(200f, 100f);
            PixelsPerUnit = pixelsPerUnit > 0.0001f ? pixelsPerUnit : 1f;
            Canvas = new SceneUiCanvas(new Vector2F(WorldSize.X * PixelsPerUnit, WorldSize.Y * PixelsPerUnit));
        }

        /// <summary>Gets the logical canvas rendered into world space.</summary>
        public SceneUiCanvas Canvas { get; }

        /// <summary>Gets or sets the anchor host object identifier for diagnostics and gameplay bindings.</summary>
        public int HostObjectId { get; set; }

        /// <summary>Gets or sets the world-space rectangle size covered by the canvas.</summary>
        public Vector2F WorldSize { get; private set; }

        /// <summary>Gets or sets the canvas pixels per world unit scale.</summary>
        public float PixelsPerUnit { get; set; }

        /// <summary>Gets or sets the offset from the host position to the canvas top-left corner.</summary>
        public Vector2F WorldOffset { get; set; }

        /// <summary>Gets or sets whether world coordinates are mirrored horizontally.</summary>
        public bool FlipX { get; set; }

        /// <summary>Gets or sets whether world coordinates are mirrored vertically.</summary>
        public bool FlipY { get; set; }

        /// <summary>Updates the world size and resizes the logical canvas accordingly.</summary>
        public void SetWorldSize(Vector2F worldSize)
        {
            if (worldSize.X <= 0f || worldSize.Y <= 0f || float.IsNaN(worldSize.X) || float.IsNaN(worldSize.Y))
            {
                return;
            }

            WorldSize = worldSize;
            Canvas.SetCanvasSize(new Vector2F(worldSize.X * PixelsPerUnit, worldSize.Y * PixelsPerUnit));
        }

        /// <summary>Gets the world-space bounds for the given host position.</summary>
        public Bounds2D GetWorldBounds(Vector2F hostPosition)
        {
            Vector2F min = new Vector2F(hostPosition.X + WorldOffset.X, hostPosition.Y + WorldOffset.Y);
            return new Bounds2D(min, new Vector2F(min.X + WorldSize.X, min.Y + WorldSize.Y));
        }

        /// <summary>Converts a world point into logical canvas coordinates.</summary>
        public Vector2F WorldToCanvas(Vector2F world, Vector2F hostPosition)
        {
            Vector2F min = new Vector2F(hostPosition.X + WorldOffset.X, hostPosition.Y + WorldOffset.Y);
            float x = (world.X - min.X) * PixelsPerUnit;
            float y = (world.Y - min.Y) * PixelsPerUnit;
            if (FlipX)
            {
                x = Canvas.CanvasSize.X - x;
            }

            if (FlipY)
            {
                y = Canvas.CanvasSize.Y - y;
            }

            return new Vector2F(x, y);
        }

        /// <summary>Converts a logical canvas point back into world coordinates.</summary>
        public Vector2F CanvasToWorld(Vector2F canvas, Vector2F hostPosition)
        {
            float x = canvas.X;
            float y = canvas.Y;
            if (FlipX)
            {
                x = Canvas.CanvasSize.X - x;
            }

            if (FlipY)
            {
                y = Canvas.CanvasSize.Y - y;
            }

            Vector2F min = new Vector2F(hostPosition.X + WorldOffset.X, hostPosition.Y + WorldOffset.Y);
            return new Vector2F(min.X + x / PixelsPerUnit, min.Y + y / PixelsPerUnit);
        }

        /// <summary>Dispatches a world-space pointer down event.</summary>
        public SceneUiDispatchResult PointerDown(Vector2F world, Vector2F hostPosition, int button = 0)
        {
            return Canvas.PointerDown(CreatePointerEvent(world, hostPosition, button));
        }

        /// <summary>Dispatches a world-space pointer up event.</summary>
        public SceneUiDispatchResult PointerUp(Vector2F world, Vector2F hostPosition, int button = 0)
        {
            return Canvas.PointerUp(CreatePointerEvent(world, hostPosition, button));
        }

        /// <summary>Dispatches a world-space pointer move event.</summary>
        public SceneUiDispatchResult PointerMove(Vector2F world, Vector2F hostPosition, int button = 0)
        {
            return Canvas.PointerMove(CreatePointerEvent(world, hostPosition, button));
        }

        /// <summary>Dispatches a world-space wheel event.</summary>
        public SceneUiDispatchResult PointerWheel(Vector2F world, Vector2F hostPosition, float delta)
        {
            return Canvas.PointerWheel(WorldToCanvas(world, hostPosition), delta);
        }

        /// <summary>
        /// Creates the pointer event using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="hostPosition">The host position</param>
        /// <param name="button">The button</param>
        /// <returns>The scene ui pointer event</returns>
        private SceneUiPointerEvent CreatePointerEvent(Vector2F world, Vector2F hostPosition, int button)
        {
            return new SceneUiPointerEvent
            {
                Position = WorldToCanvas(world, hostPosition),
                Button = button
            };
        }
    }
}
