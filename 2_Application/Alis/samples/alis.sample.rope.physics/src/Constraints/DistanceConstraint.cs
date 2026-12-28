// --------------------------------------------------------------------------
//  File:DistanceConstraint.cs
//  Alis: ROPEBOUND - Physics Adventure - positional distance constraint
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>
    ///     Position-based distance constraint keeping two endpoints at a rest length. Supports
    ///     full equality constraints (ropes, rigid links) and one-sided maximum-only constraints.
    /// </summary>
    public sealed class DistanceConstraint : PhysicsConstraintBase
    {
        /// <summary>Initializes a distance constraint.</summary>
        public DistanceConstraint(PhysicsEndpoint a, PhysicsEndpoint b, float restLength, float stiffness = 1f,
            bool maxOnly = false)
        {
            A = a ?? throw new ArgumentNullException(nameof(a));
            B = b ?? throw new ArgumentNullException(nameof(b));
            RestLength = Math.Max(0f, restLength);
            Stiffness = Vec.Clamp(stiffness, 0f, 1f);
            MaxOnly = maxOnly;
        }

        /// <summary>Gets first endpoint.</summary>
        public PhysicsEndpoint A { get; }

        /// <summary>Gets second endpoint.</summary>
        public PhysicsEndpoint B { get; }

        /// <summary>Gets or sets target rest length.</summary>
        public float RestLength { get; set; }

        /// <summary>Gets or sets PBD stiffness in [0, 1].</summary>
        public float Stiffness { get; set; }

        /// <summary>Gets or sets whether only over-stretching is corrected.</summary>
        public bool MaxOnly { get; set; }

        /// <summary>Gets whether this constraint is a rope segment (debug grouping).</summary>
        public bool IsRopeSegment { get; set; }

        /// <summary>Gets owning rope id when used by a rope segment.</summary>
        public int RopeId { get; set; }

        /// <summary>Gets last signed length error.</summary>
        public float SignedError { get; private set; }

        /// <summary>Gets constraint kind.</summary>
        public override string Kind => MaxOnly ? "RopeMax" : "Distance";

        /// <summary>Gets whether both endpoints are valid.</summary>
        public override bool IsValid()
        {
            return A.IsValid && B.IsValid;
        }

        /// <summary>Solves one PBD iteration.</summary>
        public override void Solve(float dt)
        {
            Vector2F delta = Vec.Sub(B.Position, A.Position);
            float length = Vec.Length(delta);
            float error = length - RestLength;
            SignedError = error;
            if (MaxOnly && error <= 0f)
            {
                LastError = 0f;
                DebugPointA = A.Position;
                DebugPointB = B.Position;
                return;
            }

            float invSum = A.InverseMass + B.InverseMass;
            if (invSum <= 1e-9f)
            {
                LastError = 0f;
                DebugPointA = A.Position;
                DebugPointB = B.Position;
                return;
            }

            Vector2F dir;
            if (length > 1e-5f)
            {
                dir = Vec.Div(delta, length);
            }
            else
            {
                dir = new Vector2F(((Id & 1) == 0) ? 1f : 0f, ((Id & 1) == 0) ? 0f : 1f);
            }

            float correction = error * Stiffness / invSum;
            Vector2F c = Vec.Mul(dir, correction);
            A.ApplyPositionDelta(Vec.Mul(c, A.InverseMass));
            B.ApplyPositionDelta(Vec.Mul(c, -B.InverseMass));
            LastError = Math.Abs(error) * Stiffness;
            DebugPointA = A.Position;
            DebugPointB = B.Position;
        }
    }
}
