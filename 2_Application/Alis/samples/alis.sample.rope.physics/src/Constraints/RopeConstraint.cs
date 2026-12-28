// --------------------------------------------------------------------------
//  File:RopeConstraint.cs
//  Alis: ROPEBOUND - Physics Adventure - maximum-distance rope constraint
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>Limits the maximum (and optionally minimum) distance between two endpoints.</summary>
    public sealed class RopeConstraint : PhysicsConstraintBase
    {
        /// <summary>Initializes a rope limit constraint.</summary>
        public RopeConstraint(PhysicsEndpoint a, PhysicsEndpoint b, float maxLength, float minLength = 0f,
            float stiffness = 1f)
        {
            A = a ?? throw new ArgumentNullException(nameof(a));
            B = b ?? throw new ArgumentNullException(nameof(b));
            MaxLength = Math.Max(0f, maxLength);
            MinLength = Math.Max(0f, minLength);
            Stiffness = Vec.Clamp(stiffness, 0f, 1f);
        }

        /// <summary>Gets first endpoint.</summary>
        public PhysicsEndpoint A { get; }

        /// <summary>Gets second endpoint.</summary>
        public PhysicsEndpoint B { get; }

        /// <summary>Gets or sets maximum length.</summary>
        public float MaxLength { get; set; }

        /// <summary>Gets or sets minimum length.</summary>
        public float MinLength { get; set; }

        /// <summary>Gets or sets stiffness.</summary>
        public float Stiffness { get; set; }

        /// <summary>Gets constraint kind.</summary>
        public override string Kind => "Rope";

        /// <summary>Gets validity.</summary>
        public override bool IsValid()
        {
            return A.IsValid && B.IsValid;
        }

        /// <summary>Solves one PBD iteration.</summary>
        public override void Solve(float dt)
        {
            Vector2F delta = Vec.Sub(B.Position, A.Position);
            float length = Vec.Length(delta);
            float error = 0f;
            if (length > MaxLength)
            {
                error = length - MaxLength;
            }
            else if (length < MinLength)
            {
                error = length - MinLength;
            }

            LastError = Math.Abs(error);
            DebugPointA = A.Position;
            DebugPointB = B.Position;
            if (Math.Abs(error) < 1e-6f)
            {
                return;
            }

            float invSum = A.InverseMass + B.InverseMass;
            if (invSum <= 1e-9f)
            {
                return;
            }

            Vector2F dir = length > 1e-5f ? Vec.Div(delta, length) : Vec.UnitX;
            Vector2F c = Vec.Mul(dir, error * Stiffness / invSum);
            A.ApplyPositionDelta(Vec.Mul(c, A.InverseMass));
            B.ApplyPositionDelta(Vec.Mul(c, -B.InverseMass));
        }
    }
}
