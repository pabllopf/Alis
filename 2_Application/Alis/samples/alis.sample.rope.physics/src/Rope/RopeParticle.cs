// --------------------------------------------------------------------------
//  File:RopeParticle.cs
//  Alis: ROPEBOUND - Physics Adventure - rope segment particle
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>Particle belonging to a rope, carrying rope index and pinned-anchor state.</summary>
    public sealed class RopeParticle : PhysicsParticle
    {
        /// <summary>Initializes a rope particle.</summary>
        public RopeParticle(int id, Vector2F position, float mass, int ropeId, int index)
            : base(id, position, mass)
        {
            RopeId = ropeId;
            RopeIndex = index;
            IsRopeParticle = true;
        }

        /// <summary>Gets whether this particle is currently pinned by an anchor binding.</summary>
        public bool Anchored { get; internal set; }

        /// <summary>Gets index of the first segment attached at this particle, or -1.</summary>
        public int SegmentA { get; internal set; } = -1;

        /// <summary>Gets index of the second segment attached at this particle, or -1.</summary>
        public int SegmentB { get; internal set; } = -1;
    }
}
