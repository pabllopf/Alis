// --------------------------------------------------------------------------
//  File:RigidConstraint.cs
//  Alis: ROPEBOUND - Physics Adventure - rigid attachment constraint
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>
    ///     Approximates a rigid attachment between local anchor points of two bodies, keeping
    ///     their relative world position and (optionally) relative rotation locked.
    /// </summary>
    public sealed class RigidConstraint : PhysicsConstraintBase
    {
        /// <summary>Initializes a rigid constraint.</summary>
        public RigidConstraint(PhysicsBody bodyA, PhysicsBody bodyB, Vector2F localAnchorA, Vector2F localAnchorB,
            bool keepRelativeAngle = true, float stiffness = 1f)
        {
            BodyA = bodyA ?? throw new ArgumentNullException(nameof(bodyA));
            BodyB = bodyB ?? throw new ArgumentNullException(nameof(bodyB));
            LocalAnchorA = localAnchorA;
            LocalAnchorB = localAnchorB;
            KeepRelativeAngle = keepRelativeAngle;
            Stiffness = Vec.Clamp(stiffness, 0f, 1f);
            ReferenceRelativeAngle = bodyB.Angle - bodyA.Angle;
        }

        /// <summary>Gets body A.</summary>
        public PhysicsBody BodyA { get; }

        /// <summary>Gets body B.</summary>
        public PhysicsBody BodyB { get; }

        /// <summary>Gets local anchor on body A.</summary>
        public Vector2F LocalAnchorA { get; set; }

        /// <summary>Gets local anchor on body B.</summary>
        public Vector2F LocalAnchorB { get; set; }

        /// <summary>Gets or sets whether relative rotation is locked.</summary>
        public bool KeepRelativeAngle { get; set; }

        /// <summary>Gets or sets reference relative angle.</summary>
        public float ReferenceRelativeAngle { get; set; }

        /// <summary>Gets or sets stiffness.</summary>
        public float Stiffness { get; set; }

        /// <summary>Gets constraint kind.</summary>
        public override string Kind => "Rigid";

        /// <summary>Gets validity.</summary>
        public override bool IsValid()
        {
            return BodyA != null && BodyB != null && !BodyA.IsBroken && !BodyB.IsBroken;
        }

        /// <summary>Solves rigid positional and angular relationship.</summary>
        public override void Solve(float dt)
        {
            Vector2F worldA = BodyA.LocalToWorld(LocalAnchorA);
            Vector2F worldB = BodyB.LocalToWorld(LocalAnchorB);
            DebugPointA = worldA;
            DebugPointB = worldB;
            Vector2F error = Vec.Sub(worldA, worldB);
            float invSum = BodyA.InverseMass + BodyB.InverseMass;
            if (invSum > 1e-9f)
            {
                float factor = Stiffness / invSum;
                BodyA.ApplyPositionDelta(Vec.Mul(error, factor * BodyA.InverseMass));
                BodyB.ApplyPositionDelta(Vec.Mul(error, -factor * BodyB.InverseMass));
            }

            LastError = Vec.Length(error) * Stiffness;
            if (KeepRelativeAngle)
            {
                float invA = BodyA.State == BodyState.Active ? BodyA.InverseInertia : 0f;
                float invB = BodyB.State == BodyState.Active ? BodyB.InverseInertia : 0f;
                float invSumAng = invA + invB;
                if (invSumAng > 1e-9f)
                {
                    float relative = BodyB.Angle - BodyA.Angle;
                    float angleError = relative - ReferenceRelativeAngle;
                    float angular = angleError * Stiffness / invSumAng;
                    BodyA.ApplyAngleDelta(angular * invA);
                    BodyB.ApplyAngleDelta(-angular * invB);
                    LastError += Math.Abs(angleError) * Stiffness;
                }
            }
        }
    }
}
