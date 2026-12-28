// --------------------------------------------------------------------------
//  File:SpringConstraint.cs
//  Alis: ROPEBOUND - Physics Adventure - elastic spring constraint
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>Soft positional spring with configurable rest length, stiffness and velocity damping.</summary>
    public sealed class SpringConstraint : PhysicsConstraintBase
    {
        /// <summary>Initializes a spring constraint.</summary>
        public SpringConstraint(PhysicsEndpoint a, PhysicsEndpoint b, float restLength, float stiffness = 0.35f,
            float damping = 0.1f)
        {
            A = a ?? throw new ArgumentNullException(nameof(a));
            B = b ?? throw new ArgumentNullException(nameof(b));
            RestLength = Math.Max(0f, restLength);
            Stiffness = Vec.Clamp(stiffness, 0f, 1f);
            Damping = Vec.Clamp(damping, 0f, 1f);
            LastDistance = RestLength;
        }

        /// <summary>Gets first endpoint.</summary>
        public PhysicsEndpoint A { get; }

        /// <summary>Gets second endpoint.</summary>
        public PhysicsEndpoint B { get; }

        /// <summary>Gets or sets rest length.</summary>
        public float RestLength { get; set; }

        /// <summary>Gets or sets spring stiffness in [0, 1].</summary>
        public float Stiffness { get; set; }

        /// <summary>Gets or sets velocity damping in [0, 1].</summary>
        public float Damping { get; set; }

        /// <summary>Gets current endpoint distance measured during last solve.</summary>
        public float LastDistance { get; private set; }

        /// <summary>Gets constraint kind.</summary>
        public override string Kind => "Spring";

        /// <summary>Gets validity.</summary>
        public override bool IsValid()
        {
            return A.IsValid && B.IsValid;
        }

        /// <summary>Solves one PBD spring iteration.</summary>
        public override void Solve(float dt)
        {
            Vector2F delta = Vec.Sub(B.Position, A.Position);
            float length = Vec.Length(delta);
            LastDistance = length;
            float invSum = A.InverseMass + B.InverseMass;
            if (invSum <= 1e-9f)
            {
                LastError = 0f;
                DebugPointA = A.Position;
                DebugPointB = B.Position;
                return;
            }

            Vector2F dir = length > 1e-5f ? Vec.Div(delta, length) : Vec.UnitX;
            float error = length - RestLength;
            float correction = error * Stiffness / invSum;
            Vector2F c = Vec.Mul(dir, correction);

            if (Damping > 0f && dt > 1e-7f)
            {
                Vector2F relativeVelocity = Vec.Sub(B.GetVelocity(dt), A.GetVelocity(dt));
                float normalVelocity = Vec.Dot(relativeVelocity, dir);
                float dampCorrection = normalVelocity * Damping * dt * 0.5f / invSum;
                c = Vec.Add(c, Vec.Mul(dir, dampCorrection));
            }

            A.ApplyPositionDelta(Vec.Mul(c, A.InverseMass));
            B.ApplyPositionDelta(Vec.Mul(c, -B.InverseMass));
            LastError = Math.Abs(error) * Stiffness;
            DebugPointA = A.Position;
            DebugPointB = B.Position;
        }
    }
}
