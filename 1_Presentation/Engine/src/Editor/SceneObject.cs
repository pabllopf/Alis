using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     A drawable 2D object in a scene.
    /// </summary>
    public sealed class SceneObject
    {
        /// <summary>
        ///     Gets or sets the unique object identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        ///     Gets or sets the display name.
        /// </summary>
        public string Name { get; set; } = "GameObject";

        /// <summary>
        ///     Gets or sets whether the object is active.
        /// </summary>
        public bool Active { get; set; } = true;

        /// <summary>
        ///     Gets or sets whether the object is visible.
        /// </summary>
        public bool Visible { get; set; } = true;

        /// <summary>
        ///     Gets or sets whether the object is locked in the editor.
        /// </summary>
        public bool Locked { get; set; }

        /// <summary>
        ///     Gets or sets the logical layer.
        /// </summary>
        public int Layer { get; set; }

        /// <summary>
        ///     Gets or sets the sort order.
        /// </summary>
        public int Order { get; set; }

        /// <summary>
        ///     Gets or sets the shape kind.
        /// </summary>
        public SceneShapeKind Shape { get; set; } = SceneShapeKind.Rectangle;

        /// <summary>
        ///     Gets or sets the world-space position.
        /// </summary>
        public Vector2F Position { get; set; }

        /// <summary>
        ///     Gets or sets the rotation in degrees.
        /// </summary>
        public float Rotation { get; set; }

        /// <summary>
        ///     Gets or sets the local scale.
        /// </summary>
        public Vector2F Scale { get; set; } = new Vector2F(1f, 1f);

        /// <summary>
        ///     Gets or sets the local shape size in world units.
        /// </summary>
        public Vector2F Size { get; set; } = new Vector2F(100f, 100f);

        /// <summary>
        ///     Gets or sets the RGBA fill color.
        /// </summary>
        public Vector4F Color { get; set; } = new Vector4F(0.3f, 0.62f, 0.92f, 1f);

        /// <summary>
        ///     Gets or sets the corner radius for rounded rectangles and capsules.
        /// </summary>
        public float CornerRadius { get; set; }

        /// <summary>
        ///     Gets or sets whether the object participates in 2D physics.
        /// </summary>
        public bool PhysicsEnabled { get; set; }

        /// <summary>
        ///     Gets or sets whether the object is static in the physics simulation.
        /// </summary>
        public bool Static { get; set; }

        /// <summary>
        ///     Gets or sets the linear velocity.
        /// </summary>
        public Vector2F Velocity { get; set; }

        /// <summary>
        ///     Gets or sets the angular velocity in degrees per second.
        /// </summary>
        public float AngularVelocity { get; set; }

        /// <summary>
        ///     Gets or sets the gravity scale.
        /// </summary>
        public float GravityScale { get; set; } = 1f;

        /// <summary>
        ///     Gets or sets the bounce factor.
        /// </summary>
        public float Restitution { get; set; } = 0.25f;

        /// <summary>
        ///     Gets or sets the surface friction factor.
        /// </summary>
        public float Friction { get; set; } = 0.5f;

        /// <summary>
        ///     Gets or sets the tag.
        /// </summary>
        public string Tag { get; set; } = "Untagged";

        /// <summary>
        ///     Creates a deep copy of the object.
        /// </summary>
        public SceneObject Clone() => new SceneObject
        {
            Id = Id,
            Name = Name,
            Active = Active,
            Visible = Visible,
            Locked = Locked,
            Layer = Layer,
            Order = Order,
            Shape = Shape,
            Position = Position,
            Rotation = Rotation,
            Scale = Scale,
            Size = Size,
            Color = Color,
            CornerRadius = CornerRadius,
            PhysicsEnabled = PhysicsEnabled,
            Static = Static,
            Velocity = Velocity,
            AngularVelocity = AngularVelocity,
            GravityScale = GravityScale,
            Restitution = Restitution,
            Friction = Friction,
            Tag = Tag
        };
    }
}
