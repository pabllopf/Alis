// --------------------------------------------------------------------------
//  File:PhysicsEndpoint.cs
//  Alis: ROPEBOUND - Physics Adventure - generic constraint endpoint
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>
    ///     Unified endpoint abstraction for constraints: a physics particle, a local point on a
    ///     rigid body, or a fixed world point. All positional/velocity corrections flow through
    ///     inverse mass so static endpoints never move.
    /// </summary>
    public sealed class PhysicsEndpoint
    {
        /// <summary>
        /// The static position
        /// </summary>
        private Vector2F _staticPosition;

        /// <summary>
        /// Initializes a new instance of the <see cref="PhysicsEndpoint"/> class
        /// </summary>
        private PhysicsEndpoint()
        {
        }

        /// <summary>Gets optional particle endpoint.</summary>
        public PhysicsParticle Particle { get; private set; }

        /// <summary>Gets optional body endpoint.</summary>
        public PhysicsBody Body { get; private set; }

        /// <summary>Gets local offset on body endpoint.</summary>
        public Vector2F LocalOffset { get; private set; }

        /// <summary>Gets whether this endpoint is fixed in world space.</summary>
        public bool IsStatic { get; private set; }

        /// <summary>Gets optional label for debug rendering.</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Gets world position of the endpoint.</summary>
        public Vector2F Position
        {
            get
            {
                if (Particle != null)
                {
                    return Particle.Position;
                }

                if (Body != null)
                {
                    return Body.LocalToWorld(LocalOffset);
                }

                return _staticPosition;
            }
        }

        /// <summary>Gets inverse mass (zero for static/frozen endpoints).</summary>
        public float InverseMass
        {
            get
            {
                if (Particle != null)
                {
                    return Particle.InverseMass;
                }

                if (Body != null)
                {
                    return Body.InverseMass;
                }

                return 0f;
            }
        }

        /// <summary>Gets endpoint validity (no broken body/broken body references).</summary>
        public bool IsValid
        {
            get
            {
                if (Particle != null)
                {
                    return true;
                }

                if (Body != null)
                {
                    return !Body.IsBroken;
                }

                return IsStatic;
            }
        }

        /// <summary>Creates a particle endpoint.</summary>
        public static PhysicsEndpoint ForParticle(PhysicsParticle particle, string label = null)
        {
            return new PhysicsEndpoint
            {
                Particle = particle,
                Label = label ?? "p" + particle.Id
            };
        }

        /// <summary>Creates a body-local endpoint.</summary>
        public static PhysicsEndpoint ForBody(PhysicsBody body, Vector2F localOffset, string label = null)
        {
            return new PhysicsEndpoint
            {
                Body = body,
                LocalOffset = localOffset,
                Label = label ?? "b" + body.Id
            };
        }

        /// <summary>Creates a fixed world endpoint.</summary>
        public static PhysicsEndpoint ForStatic(Vector2F position, string label = "static")
        {
            return new PhysicsEndpoint
            {
                IsStatic = true,
                _staticPosition = position,
                Label = label
            };
        }

        /// <summary>Sets a fixed endpoint's world position.</summary>
        public void SetStaticPosition(Vector2F position)
        {
            if (IsStatic)
            {
                _staticPosition = position;
            }
        }

        /// <summary>Gets velocity in pixels per second for a step.</summary>
        public Vector2F GetVelocity(float dt)
        {
            if (Particle != null)
            {
                return Particle.GetVelocity(dt);
            }

            if (Body != null)
            {
                Vector2F r = Vec.Rotate(LocalOffset, Body.Angle);
                Vector2F v = Body.GetVelocity(dt);
                float omega = Body.GetAngularVelocity(dt);
                return Vec.Add(v, new Vector2F(-omega * r.Y, omega * r.X));
            }

            return Vec.Zero;
        }

        /// <summary>Applies positional correction weighted by inverse mass; caller passes lambda-scaled delta.</summary>
        public void ApplyPositionDelta(Vector2F delta)
        {
            if (!Vec.IsFinite(delta))
            {
                return;
            }

            if (Particle != null)
            {
                Particle.ApplyPositionDelta(delta);
            }
            else if (Body != null)
            {
                Body.ApplyPositionDelta(delta);
            }
        }

        /// <summary>Applies angular positional correction if this endpoint is on a body.</summary>
        public void ApplyAngleDelta(float delta)
        {
            if (Body != null)
            {
                Body.ApplyAngleDelta(delta);
            }
        }

        /// <summary>Returns position plus a delta without mutating the endpoint.</summary>
        public Vector2F PositionOffset(Vector2F delta)
        {
            return Vec.Add(Position, delta);
        }
    }
}
