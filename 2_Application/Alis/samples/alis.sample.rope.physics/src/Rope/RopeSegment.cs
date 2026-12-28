// --------------------------------------------------------------------------
//  File:RopeSegment.cs
//  Alis: ROPEBOUND - Physics Adventure - rope segment geometry and constraint view
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>Connects two consecutive rope particles and exposes length/tension diagnostics.</summary>
    public sealed class RopeSegment
    {
        /// <summary>Initializes a rope segment.</summary>
        public RopeSegment(int index, PhysicsParticle a, PhysicsParticle b, DistanceConstraint constraint)
        {
            Index = index;
            A = a;
            B = b;
            Constraint = constraint;
        }

        /// <summary>Gets segment index.</summary>
        public int Index { get; }

        /// <summary>Gets first particle.</summary>
        public PhysicsParticle A { get; }

        /// <summary>Gets second particle.</summary>
        public PhysicsParticle B { get; }

        /// <summary>Gets segment distance constraint.</summary>
        public DistanceConstraint Constraint { get; }

        /// <summary>Gets rest length.</summary>
        public float RestLength => Constraint.RestLength;

        /// <summary>Gets current distance.</summary>
        public float CurrentLength => Vec.Distance(A.Position, B.Position);

        /// <summary>Gets signed length error.</summary>
        public float Error => CurrentLength - RestLength;

        /// <summary>Gets unit direction from A to B.</summary>
        public Vector2F Direction
        {
            get
            {
                Vector2F delta = Vec.Sub(B.Position, A.Position);
                return Vec.Normalize(delta);
            }
        }

        /// <summary>Gets segment midpoint.</summary>
        public Vector2F Midpoint => Vec.Lerp(A.Position, B.Position, 0.5f);
    }
}
