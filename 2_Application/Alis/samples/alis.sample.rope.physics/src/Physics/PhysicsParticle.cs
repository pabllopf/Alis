// --------------------------------------------------------------------------
//  File:PhysicsParticle.cs
//  Alis: ROPEBOUND - Physics Adventure - Verlet/PBD simulation particle
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>
    ///     Point mass simulated with Verlet integration and position-based constraint corrections.
    ///     The position delta from <see cref="PreviousPosition" /> is the implicit velocity used by
    ///     constraints, collisions and rope grips.
    /// </summary>
    public class PhysicsParticle
    {
        /// <summary>
        /// The mass
        /// </summary>
        private float _mass = 1f;

        /// <summary>Initializes a particle at a position.</summary>
        /// <param name="id">Stable particle id.</param>
        /// <param name="position">Initial world position.</param>
        /// <param name="mass">Mass in kilograms-like simulation units.</param>
        public PhysicsParticle(int id, Vector2F position, float mass)
        {
            Id = id;
            Position = position;
            PreviousPosition = position;
            RenderPreviousPosition = position;
            SetMass(mass);
        }

        /// <summary>Gets stable particle id.</summary>
        public int Id { get; }

        /// <summary>Gets or sets world position.</summary>
        public Vector2F Position { get; set; }

        /// <summary>Gets or sets position before the current Verlet prediction step.</summary>
        public Vector2F PreviousPosition { get; set; }

        /// <summary>Gets or sets position before the latest fixed step, used for render interpolation.</summary>
        public Vector2F RenderPreviousPosition { get; set; }

        /// <summary>Gets or sets mass; clamped to a safe minimum.</summary>
        public float Mass
        {
            get => _mass;
            set => SetMass(value);
        }

        /// <summary>Gets inverse mass (zero when pinned).</summary>
        public float InverseMass => Pinned ? 0f : _mass > 1e-6f ? 1f / _mass : 0f;

        /// <summary>Gets whether the particle is fixed in space.</summary>
        public bool Pinned { get; set; }

        /// <summary>Gets or sets collision radius for rope/particle collision checks.</summary>
        public float CollisionRadius { get; set; } = 1.6f;

        /// <summary>Gets or sets velocity damping per second.</summary>
        public float Damping { get; set; }

        /// <summary>Gets or sets whether this particle collides with static level geometry.</summary>
        public bool CollidesWithWorld { get; set; } = true;

        /// <summary>Gets or sets whether this particle collides with physical bodies.</summary>
        public bool CollidesWithBodies { get; set; } = true;

        /// <summary>Gets or sets whether the particle belongs to a rope.</summary>
        public bool IsRopeParticle { get; set; }

        /// <summary>Gets or sets owning rope id, or zero.</summary>
        public int RopeId { get; set; }

        /// <summary>Gets or sets index within its rope, or -1.</summary>
        public int RopeIndex { get; set; } = -1;

        /// <summary>Gets or sets accumulated force for the next fixed step.</summary>
        public Vector2F Force { get; set; }

        /// <summary>Gets or sets last collision normal for debug rendering.</summary>
        public Vector2F LastCollisionNormal { get; set; }

        /// <summary>Gets or sets contact count in the latest fixed step.</summary>
        public int ContactCount { get; set; }

        /// <summary>Gets or sets the last velocity in pixels per second.</summary>
        public Vector2F LastVelocity { get; set; }

        /// <summary>Sets mass safely.</summary>
        /// <param name="value">Mass value.</param>
        public void SetMass(float value)
        {
            _mass = Vec.Clamp(value, RopeConfig.MinMass, RopeConfig.MaxMass);
        }

        /// <summary>Returns current implicit velocity in pixels per second.</summary>
        /// <param name="dt">Fixed step seconds.</param>
        /// <returns>Velocity.</returns>
        public Vector2F GetVelocity(float dt)
        {
            return dt > 1e-7f ? Vec.Div(Vec.Sub(Position, PreviousPosition), dt) : Vec.Zero;
        }

        /// <summary>Sets implicit velocity by adjusting the previous position.</summary>
        /// <param name="velocity">Target velocity in pixels per second.</param>
        /// <param name="dt">Fixed step seconds.</param>
        public void SetVelocity(Vector2F velocity, float dt)
        {
            if (dt <= 1e-7f || Pinned)
            {
                return;
            }

            PreviousPosition = Vec.Sub(Position, Vec.Mul(velocity, dt));
        }

        /// <summary>Applies a velocity impulse (mass-scaled) by moving the Verlet anchor.</summary>
        /// <param name="impulse">Impulse vector (mass * velocity).</param>
        /// <param name="dt">Fixed step seconds.</param>
        public void ApplyImpulse(Vector2F impulse, float dt)
        {
            if (Pinned || InverseMass <= 0f || !Vec.IsFinite(impulse))
            {
                return;
            }

            Vector2F velocity = GetVelocity(dt);
            Vector2F next = Vec.Add(velocity, Vec.Mul(impulse, InverseMass));
            next = Vec.ClampLength(next, RopeConfig.MaxSpeed);
            SetVelocity(next, dt);
        }

        /// <summary>Adds a force for the next fixed step.</summary>
        /// <param name="force">Force vector (mass * acceleration).</param>
        public void AddForce(Vector2F force)
        {
            if (Vec.IsFinite(force))
            {
                Force = Vec.Add(Force, force);
            }
        }

        /// <summary>Integrates gravity and forces into the predicted position.</summary>
        /// <param name="dt">Fixed step seconds.</param>
        /// <param name="gravity">Gravity acceleration for this particle.</param>
        public void Integrate(float dt, Vector2F gravity)
        {
            if (!Vec.IsFinite(Position))
            {
                Position = Vec.IsFinite(PreviousPosition) ? PreviousPosition : Vec.Zero;
            }

            if (!Vec.IsFinite(PreviousPosition))
            {
                PreviousPosition = Position;
            }

            Vector2F old = Position;
            if (Pinned)
            {
                PreviousPosition = Position;
                Force = Vec.Zero;
                LastVelocity = Vec.Zero;
                return;
            }

            Vector2F velocityStep = Vec.Sub(Position, PreviousPosition);
            float damp = Vec.Clamp(1f - Damping * dt, 0f, 1f);
            velocityStep = Vec.Mul(velocityStep, damp);
            Vector2F accel = gravity;
            if (InverseMass > 0f)
            {
                accel = Vec.Add(accel, Vec.Mul(Force, InverseMass));
            }

            Vector2F next = Vec.Add(Position, Vec.Add(velocityStep, Vec.Mul(accel, dt * dt)));
            Vector2F displacement = Vec.Sub(next, Position);
            float maxStep = RopeConfig.MaxSpeed * dt;
            if (Vec.LengthSquared(displacement) > maxStep * maxStep)
            {
                displacement = Vec.ClampLength(displacement, maxStep);
                next = Vec.Add(Position, displacement);
            }

            if (!Vec.IsFinite(next))
            {
                next = old;
                velocityStep = Vec.Zero;
            }

            PreviousPosition = Position;
            Position = next;
            Force = Vec.Zero;
            LastVelocity = dt > 1e-7f ? Vec.Div(Vec.Sub(Position, PreviousPosition), dt) : Vec.Zero;
        }

        /// <summary>Applies a positional correction from constraints/collisions.</summary>
        /// <param name="delta">Position change.</param>
        public void ApplyPositionDelta(Vector2F delta)
        {
            if (Pinned || !Vec.IsFinite(delta))
            {
                return;
            }

            Position = Vec.Add(Position, delta);
        }

        /// <summary>Resets implicit velocity to zero.</summary>
        public void Stop()
        {
            PreviousPosition = Position;
        }
    }
}
