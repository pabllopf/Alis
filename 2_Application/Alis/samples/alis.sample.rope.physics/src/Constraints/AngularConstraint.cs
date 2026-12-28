// --------------------------------------------------------------------------
//  File:AngularConstraint.cs
//  Alis: ROPEBOUND - Physics Adventure - angular limit constraint
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>
    ///     Limits the relative rotation between two bodies, or the absolute rotation of a single
    ///     body, inside a configurable angular range around a reference angle.
    /// </summary>
    public sealed class AngularConstraint : PhysicsConstraintBase
    {
        /// <summary>Creates an angular constraint.</summary>
        /// <param name="bodyA">Primary body.</param>
        /// <param name="bodyB">Secondary body, or null for absolute angle limits.</param>
        /// <param name="referenceAngle">Neutral reference angle in radians (relative when bodyB is set).</param>
        /// <param name="minAngle">Lower allowed offset in radians.</param>
        /// <param name="maxAngle">Upper allowed offset in radians.</param>
        /// <param name="stiffness">Correction stiffness in [0, 1].</param>
        public AngularConstraint(PhysicsBody bodyA, PhysicsBody bodyB, float referenceAngle, float minAngle,
            float maxAngle, float stiffness = 1f)
        {
            BodyA = bodyA ?? throw new ArgumentNullException(nameof(bodyA));
            BodyB = bodyB;
            ReferenceAngle = referenceAngle;
            MinAngle = Math.Min(minAngle, maxAngle);
            MaxAngle = Math.Max(minAngle, maxAngle);
            Stiffness = Vec.Clamp(stiffness, 0f, 1f);
        }

        /// <summary>Gets primary body.</summary>
        public PhysicsBody BodyA { get; }

        /// <summary>Gets optional secondary body.</summary>
        public PhysicsBody BodyB { get; }

        /// <summary>Gets or sets reference angle.</summary>
        public float ReferenceAngle { get; set; }

        /// <summary>Gets or sets minimum offset.</summary>
        public float MinAngle { get; set; }

        /// <summary>Gets or sets maximum offset.</summary>
        public float MaxAngle { get; set; }

        /// <summary>Gets or sets correction stiffness.</summary>
        public float Stiffness { get; set; }

        /// <summary>Gets constraint kind.</summary>
        public override string Kind => "Angular";

        /// <summary>Gets validity.</summary>
        public override bool IsValid()
        {
            return BodyA != null && !BodyA.IsBroken && (BodyB == null || !BodyB.IsBroken);
        }

        /// <summary>Solves one angular limit iteration.</summary>
        public override void Solve(float dt)
        {
            DebugPointA = BodyA.Position;
            DebugPointB = BodyB != null ? BodyB.Position : BodyA.Position;
            if (BodyA.State != BodyState.Active && (BodyB == null || BodyB.State != BodyState.Active))
            {
                LastError = 0f;
                return;
            }

            float current = BodyB != null ? BodyB.Angle - BodyA.Angle : BodyA.Angle;
            float relative = current - ReferenceAngle;
            float error = 0f;
            if (relative < MinAngle)
            {
                error = MinAngle - relative;
            }
            else if (relative > MaxAngle)
            {
                error = MaxAngle - relative;
            }

            LastError = Math.Abs(error) * Stiffness;
            if (Math.Abs(error) < 1e-7f)
            {
                return;
            }

            float invA = BodyA.State == BodyState.Active ? BodyA.InverseInertia : 0f;
            float invB = BodyB != null && BodyB.State == BodyState.Active ? BodyB.InverseInertia : 0f;
            float invSum = invA + invB;
            if (BodyB == null)
            {
                // For a single body its absolute angle is limited directly.
                BodyA.ApplyAngleDelta(error * Stiffness);
                return;
            }

            if (invSum <= 1e-9f)
            {
                return;
            }

            float delta = error * Stiffness / invSum;
            BodyA.ApplyAngleDelta(-delta * invA);
            BodyB.ApplyAngleDelta(delta * invB);
        }
    }
}
