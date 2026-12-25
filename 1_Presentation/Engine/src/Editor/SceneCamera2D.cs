using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Serializable 2D gameplay camera settings.
    /// </summary>
    public sealed class SceneCamera2D
    {
        /// <summary>Gets or sets whether the gameplay camera is active.</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>Gets or sets the camera center in world space.</summary>
        public Vector2F Position { get; set; } = new Vector2F(640f, 360f);

        /// <summary>Gets or sets the zoom in logical pixels per world unit.</summary>
        public float Zoom { get; set; } = 0.5f;

        /// <summary>Gets or sets the optional object identifier to follow.</summary>
        public int FollowObjectId { get; set; }

        /// <summary>Gets or sets the follow offset from the target object.</summary>
        public Vector2F FollowOffset { get; set; }

        /// <summary>Gets or sets the exponential follow smoothing speed.</summary>
        public float Smoothing { get; set; } = 5f;

        /// <summary>Gets or sets whether the camera is clamped inside the world bounds.</summary>
        public bool ClampToWorld { get; set; } = true;

        /// <summary>Creates a deep copy of the camera settings.</summary>
        public SceneCamera2D Clone() => new SceneCamera2D
        {
            Enabled = Enabled,
            Position = Position,
            Zoom = Zoom,
            FollowObjectId = FollowObjectId,
            FollowOffset = FollowOffset,
            Smoothing = Smoothing,
            ClampToWorld = ClampToWorld
        };
    }
}
