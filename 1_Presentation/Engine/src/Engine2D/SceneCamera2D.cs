using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Engine2D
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

        /// <summary>Gets or sets the dead-zone rectangle size in world units around the camera center.</summary>
        public Vector2F DeadZoneSize { get; set; }

        /// <summary>Gets or sets the look-ahead time in seconds based on the follow target velocity.</summary>
        public float LookAheadTime { get; set; }

        /// <summary>Gets or sets the maximum look-ahead distance in world units.</summary>
        public float MaxLookAhead { get; set; } = 120f;

        /// <summary>Gets or sets the current camera trauma in [0, 1] used by deterministic screen shake.</summary>
        public float Trauma { get; set; }

        /// <summary>Gets or sets how fast trauma decays per second during shake.</summary>
        public float ShakeDecay { get; set; } = 1.5f;

        /// <summary>Gets or sets the maximum shake offset in world units at full trauma.</summary>
        public float ShakeMaxOffset { get; set; } = 20f;

        /// <summary>Gets or sets the minimum allowed zoom.</summary>
        public float MinZoom { get; set; } = 0.02f;

        /// <summary>Gets or sets the maximum allowed zoom.</summary>
        public float MaxZoom { get; set; } = 16f;

        /// <summary>Gets or sets whether the camera center snaps to screen pixels.</summary>
        public bool PixelSnap { get; set; }

        /// <summary>Adds trauma to the camera shake accumulator clamped to [0, 1].</summary>
        public void AddTrauma(float amount)
        {
            if (float.IsNaN(amount) || float.IsInfinity(amount) || amount <= 0f)
            {
                return;
            }

            Trauma = EngineMath.Clamp((float.IsNaN(Trauma) ? 0f : Trauma) + amount, 0f, 1f);
        }

        /// <summary>Creates a deep copy of the camera settings.</summary>
        public SceneCamera2D Clone() => new SceneCamera2D
        {
            Enabled = Enabled,
            Position = Position,
            Zoom = Zoom,
            FollowObjectId = FollowObjectId,
            FollowOffset = FollowOffset,
            Smoothing = Smoothing,
            ClampToWorld = ClampToWorld,
            DeadZoneSize = DeadZoneSize,
            LookAheadTime = LookAheadTime,
            MaxLookAhead = MaxLookAhead,
            Trauma = Trauma,
            ShakeDecay = ShakeDecay,
            ShakeMaxOffset = ShakeMaxOffset,
            MinZoom = MinZoom,
            MaxZoom = MaxZoom,
            PixelSnap = PixelSnap
        };
    }
}
