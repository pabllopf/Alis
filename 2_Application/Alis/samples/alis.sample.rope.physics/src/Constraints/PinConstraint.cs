// --------------------------------------------------------------------------
//  File:PinConstraint.cs
//  Alis: ROPEBOUND - Physics Adventure - anchor pin constraint
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>
    ///     Pins an endpoint to a target endpoint. A static target acts as a world pin; a dynamic
    ///     target (moving anchor or object) exchanges positional corrections by inverse mass.
    /// </summary>
    public sealed class PinConstraint : PhysicsConstraintBase
    {
        /// <summary>Initializes a pin constraint.</summary>
        public PinConstraint(PhysicsEndpoint pinned, PhysicsEndpoint target, float stiffness = 1f)
        {
            Pinned = pinned ?? throw new ArgumentNullException(nameof(pinned));
            Target = target ?? throw new ArgumentNullException(nameof(target));
            Stiffness = Vec.Clamp(stiffness, 0f, 1f);
        }

        /// <summary>Gets pinned endpoint.</summary>
        public PhysicsEndpoint Pinned { get; }

        /// <summary>Gets target endpoint (static or dynamic).</summary>
        public PhysicsEndpoint Target { get; set; }

        /// <summary>Gets or sets stiffness.</summary>
        public float Stiffness { get; set; }

        /// <summary>Gets constraint kind.</summary>
        public override string Kind => "Pin";

        /// <summary>Gets whether endpoints are valid.</summary>
        public override bool IsValid()
        {
            return Pinned.IsValid && Target.IsValid;
        }

        /// <summary>Solves one PBD iteration.</summary>
        public override void Solve(float dt)
        {
            Vector2F error = Vec.Sub(Target.Position, Pinned.Position);
            LastError = Vec.Length(error);
            DebugPointA = Pinned.Position;
            DebugPointB = Target.Position;
            float invSum = Pinned.InverseMass + Target.InverseMass;
            if (invSum <= 1e-9f)
            {
                return;
            }

            float factor = Stiffness / invSum;
            Pinned.ApplyPositionDelta(Vec.Mul(error, factor * Pinned.InverseMass));
            Target.ApplyPositionDelta(Vec.Mul(error, -factor * Target.InverseMass));
        }
    }
}
