// --------------------------------------------------------------------------
//  File:GravityZone.cs
//  Alis: ROPEBOUND - Physics Adventure - local gravity zone and contact data
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>Axis-aligned region overriding world gravity with a custom vector.</summary>
    public sealed class GravityZone
    {
        /// <summary>Initializes a gravity zone.</summary>
        /// <param name="bounds">Region bounds.</param>
        /// <param name="gravity">Gravity vector inside the region.</param>
        public GravityZone(Aabb bounds, Vector2F gravity)
        {
            Bounds = bounds;
            Gravity = gravity;
        }

        /// <summary>Gets or sets region bounds.</summary>
        public Aabb Bounds { get; set; }

        /// <summary>Gets or sets gravity vector inside the region.</summary>
        public Vector2F Gravity { get; set; }

        /// <summary>Gets or sets whether zone is active.</summary>
        public bool Enabled { get; set; } = true;
    }

    /// <summary>Contact record produced by collision resolution for debug, sound and gameplay.</summary>
    public sealed class PhysicsContact
    {
        /// <summary>Gets or sets dynamic body involved, or null.</summary>
        public PhysicsBody Body { get; set; }

        /// <summary>Gets or sets particle involved, or null.</summary>
        public PhysicsParticle Particle { get; set; }

        /// <summary>Gets or sets other body involved, or null.</summary>
        public PhysicsBody OtherBody { get; set; }

        /// <summary>Gets or sets static collider involved, or null.</summary>
        public StaticCollider Collider { get; set; }

        /// <summary>Gets or sets contact normal pointing out of the obstacle.</summary>
        public Vector2F Normal { get; set; }

        /// <summary>Gets or sets penetration depth before correction.</summary>
        public float Penetration { get; set; }

        /// <summary>Gets or sets contact position.</summary>
        public Vector2F Point { get; set; }

        /// <summary>Gets or sets relative impact speed in pixels per second.</summary>
        public float ImpactSpeed { get; set; }
    }
}
