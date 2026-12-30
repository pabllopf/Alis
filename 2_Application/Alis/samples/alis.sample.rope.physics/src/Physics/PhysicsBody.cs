// --------------------------------------------------------------------------
//  File:PhysicsBody.cs
//  Alis: ROPEBOUND - Physics Adventure - dynamic/kinematic rigid body
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>
    ///     A 2D physics body with mass, position, Verlet/PBD velocity, rotation, shape collision,
    ///     friction/restitution and support for kinematic moving platforms and rope anchors.
    /// </summary>
    public sealed class PhysicsBody
    {
        /// <summary>
        /// The mass
        /// </summary>
        private float _mass = 1f;
        /// <summary>
        /// The half width
        /// </summary>
        private float _halfWidth = 8f;
        /// <summary>
        /// The half height
        /// </summary>
        private float _halfHeight = 8f;
        /// <summary>
        /// The radius
        /// </summary>
        private float _radius = 8f;

        /// <summary>Initializes a dynamic body at a position.</summary>
        public PhysicsBody(int id, BodyKind kind, BodyShape shape, Vector2F position, float mass)
        {
            Id = id;
            Kind = kind;
            Shape = shape;
            Position = position;
            PreviousPosition = position;
            RenderPreviousPosition = position;
            SetMass(mass);
            State = BodyState.Active;
        }

        /// <summary>Gets stable body id.</summary>
        public int Id { get; }

        /// <summary>Gets or sets display/debug name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets body archetype.</summary>
        public BodyKind Kind { get; set; }

        /// <summary>Gets or sets collision primitive shape.</summary>
        public BodyShape Shape { get; set; }

        /// <summary>Gets or sets simulation state.</summary>
        public BodyState State { get; set; } = BodyState.Active;

        /// <summary>Gets or sets world center position.</summary>
        public Vector2F Position { get; set; }

        /// <summary>Gets or sets previous position for implicit velocity.</summary>
        public Vector2F PreviousPosition { get; set; }

        /// <summary>Gets or sets previous render position for interpolation.</summary>
        public Vector2F RenderPreviousPosition { get; set; }

        /// <summary>Gets or sets rotation in radians.</summary>
        public float Angle { get; set; }

        /// <summary>Gets or sets previous rotation in radians.</summary>
        public float PreviousAngle { get; set; }

        /// <summary>Gets or sets previous render rotation in radians.</summary>
        public float RenderPreviousAngle { get; set; }

        /// <summary>Gets rotation in degrees.</summary>
        public float AngleDegrees => Angle * 180f / (float) Math.PI;

        /// <summary>Gets or sets mass in simulation units.</summary>
        public float Mass
        {
            get => _mass;
            set => SetMass(value);
        }

        /// <summary>Gets inverse mass (zero when frozen/kinematic or broken).</summary>
        public float InverseMass => State == BodyState.Active && _mass > 1e-6f ? 1f / _mass : 0f;

        /// <summary>Gets inverse rotational inertia.</summary>
        public float InverseInertia { get; private set; }

        /// <summary>Gets or sets half-width for box shapes.</summary>
        public float HalfWidth
        {
            get => _halfWidth;
            set
            {
                _halfWidth = Math.Max(0.5f, value);
                RecalculateInertia();
            }
        }

        /// <summary>Gets or sets half-height for box shapes.</summary>
        public float HalfHeight
        {
            get => _halfHeight;
            set
            {
                _halfHeight = Math.Max(0.5f, value);
                RecalculateInertia();
            }
        }

        /// <summary>Gets or sets radius for circle shapes.</summary>
        public float Radius
        {
            get => _radius;
            set
            {
                _radius = Math.Max(0.5f, value);
                RecalculateInertia();
            }
        }

        /// <summary>Gets or sets linear velocity damping per second.</summary>
        public float LinearDamping { get; set; } = 0.1f;

        /// <summary>Gets or sets angular velocity damping per second.</summary>
        public float AngularDamping { get; set; } = 1.2f;

        /// <summary>Gets or sets surface friction coefficient in [0, 1].</summary>
        public float Friction { get; set; } = 0.65f;

        /// <summary>Gets or sets bounce restitution in [0, 1].</summary>
        public float Restitution { get; set; }

        /// <summary>Gets or sets gravity scale multiplier.</summary>
        public float GravityScale { get; set; } = 1f;

        /// <summary>Gets or sets accumulated force for the next fixed step.</summary>
        public Vector2F Force { get; set; }

        /// <summary>Gets or sets accumulated torque for the next fixed step.</summary>
        public float Torque { get; set; }

        /// <summary>Gets whether the body is kinematic/frozen (infinite mass).</summary>
        public bool IsKinematic => State == BodyState.Frozen;

        /// <summary>Gets whether the body is broken.</summary>
        public bool IsBroken => State == BodyState.Broken;

        /// <summary>Gets or sets whether this body can be damaged/broken by hard impacts.</summary>
        public bool Breakable { get; set; }

        /// <summary>Gets or sets remaining hit points for breakable bodies.</summary>
        public float Health { get; set; } = 1f;

        /// <summary>Gets or sets maximum hit points.</summary>
        public float MaxHealth { get; set; } = 1f;

        /// <summary>Gets or sets impact speed required to damage this body.</summary>
        public float BreakImpactSpeed { get; set; } = 260f;

        /// <summary>Gets or sets gameplay tag (e.g. crate, counterweight, player, gate, bridge).</summary>
        public string Tag { get; set; } = string.Empty;

        /// <summary>Gets or sets whether this body participates in collisions.</summary>
        public bool Collidable { get; set; } = true;

        /// <summary>Gets or sets whether the player can push this body with E.</summary>
        public bool Pushable { get; set; } = true;

        /// <summary>Gets or sets whether this body counts as rope anchor target.</summary>
        public bool Anchorable { get; set; } = true;

        /// <summary>Gets or sets whether rope particles ignore collisions with this body (used while grabbing).</summary>
        public bool IgnoreRopeCollisions { get; set; }

        /// <summary>Gets kinematic origin for moving platforms.</summary>
        public Vector2F KinematicOrigin { get; set; }

        /// <summary>Gets or sets kinematic movement axis (unit vector).</summary>
        public Vector2F KinematicAxis { get; set; } = Vec.UnitX;

        /// <summary>Gets or sets kinematic oscillation amplitude in pixels.</summary>
        public float KinematicAmplitude { get; set; }

        /// <summary>Gets or sets kinematic angular frequency (radians/second).</summary>
        public float KinematicSpeed { get; set; }

        /// <summary>Gets or sets kinematic phase offset.</summary>
        public float KinematicPhase { get; set; }

        /// <summary>Gets movement delta during the current fixed step.</summary>
        public Vector2F KinematicDelta { get; set; }

        /// <summary>Gets whether kinematic oscillation is enabled.</summary>
        public bool HasKinematicMotion { get; set; }

        /// <summary>Gets or sets contact normal from latest fixed step.</summary>
        public Vector2F LastContactNormal { get; set; }

        /// <summary>Gets or sets number of contacts in latest fixed step.</summary>
        public int ContactCount { get; set; }

        /// <summary>Gets or sets whether body is resting on a surface.</summary>
        public bool IsGrounded { get; set; }

        /// <summary>Gets or sets body the body is currently supported by (for moving platforms).</summary>
        public PhysicsBody SupportBody { get; set; }

        /// <summary>Gets or sets last velocity in pixels per second.</summary>
        public Vector2F LastVelocity { get; set; }

        /// <summary>Gets safe AABB bounds of the body.</summary>
        public Aabb Bounds
        {
            get
            {
                if (Shape == BodyShape.Circle)
                {
                    return new Aabb(Position.X - _radius, Position.Y - _radius, Position.X + _radius,
                        Position.Y + _radius);
                }

                return new Aabb(Position.X - _halfWidth, Position.Y - _halfHeight, Position.X + _halfWidth,
                    Position.Y + _halfHeight);
            }
        }

        /// <summary>Sets mass safely and recalculates inertia.</summary>
        /// <param name="value">Mass.</param>
        public void SetMass(float value)
        {
            _mass = Vec.Clamp(value, RopeConfig.MinMass, RopeConfig.MaxMass);
            RecalculateInertia();
        }

        /// <summary>Returns implicit linear velocity in pixels per second.</summary>
        public Vector2F GetVelocity(float dt)
        {
            return dt > 1e-7f ? Vec.Div(Vec.Sub(Position, PreviousPosition), dt) : Vec.Zero;
        }

        /// <summary>Gets implicit angular velocity in radians per second.</summary>
        public float GetAngularVelocity(float dt)
        {
            return dt > 1e-7f ? (Angle - PreviousAngle) / dt : 0f;
        }

        /// <summary>Sets implicit linear velocity through the Verlet anchor.</summary>
        public void SetVelocity(Vector2F velocity, float dt)
        {
            if (dt <= 1e-7f || State != BodyState.Active)
            {
                return;
            }

            PreviousPosition = Vec.Sub(Position, Vec.Mul(velocity, dt));
        }

        /// <summary>Sets implicit angular velocity through the previous angle.</summary>
        public void SetAngularVelocity(float radiansPerSecond, float dt)
        {
            if (dt <= 1e-7f || State != BodyState.Active)
            {
                return;
            }

            PreviousAngle = Angle - radiansPerSecond * dt;
        }

        /// <summary>Applies a linear impulse.</summary>
        public void ApplyImpulse(Vector2F impulse, float dt)
        {
            if (InverseMass <= 0f || !Vec.IsFinite(impulse))
            {
                return;
            }

            Vector2F velocity = GetVelocity(dt);
            velocity = Vec.Add(velocity, Vec.Mul(impulse, InverseMass));
            velocity = Vec.ClampLength(velocity, RopeConfig.MaxSpeed);
            SetVelocity(velocity, dt);
        }

        /// <summary>Applies linear and angular impulse at a world point.</summary>
        public void ApplyImpulseAt(Vector2F impulse, Vector2F worldPoint, float dt)
        {
            if (InverseMass <= 0f || !Vec.IsFinite(impulse))
            {
                return;
            }

            ApplyImpulse(impulse, dt);
            Vector2F r = Vec.Sub(worldPoint, Position);
            float angular = Vec.Cross(r, impulse) * InverseInertia;
            SetAngularVelocity(GetAngularVelocity(dt) + angular, dt);
        }

        /// <summary>Adds a force to be integrated at the next fixed step.</summary>
        public void AddForce(Vector2F force)
        {
            if (Vec.IsFinite(force) && State == BodyState.Active)
            {
                Force = Vec.Add(Force, force);
            }
        }

        /// <summary>Adds an angular impulse.</summary>
        public void ApplyAngularImpulse(float impulse, float dt)
        {
            if (InverseMass <= 0f)
            {
                return;
            }

            SetAngularVelocity(GetAngularVelocity(dt) + impulse * InverseInertia, dt);
        }

        /// <summary>Integrates gravity, forces and damping into the predicted state.</summary>
        public void Integrate(float dt, Vector2F gravity)
        {
            if (State == BodyState.Frozen)
            {
                PreviousPosition = Position;
                PreviousAngle = Angle;
                Force = Vec.Zero;
                Torque = 0f;
                LastVelocity = KinematicDelta * (dt > 1e-7f ? 1f / dt : 0f);
                return;
            }

            if (State != BodyState.Active)
            {
                PreviousPosition = Position;
                PreviousAngle = Angle;
                Force = Vec.Zero;
                Torque = 0f;
                LastVelocity = Vec.Zero;
                return;
            }

            if (!Vec.IsFinite(Position))
            {
                Position = Vec.IsFinite(PreviousPosition) ? PreviousPosition : Vec.Zero;
            }

            if (!Vec.IsFinite(PreviousPosition))
            {
                PreviousPosition = Position;
            }

            if (float.IsNaN(Angle) || float.IsInfinity(Angle))
            {
                Angle = float.IsNaN(PreviousAngle) || float.IsInfinity(PreviousAngle) ? 0f : PreviousAngle;
            }

            if (float.IsNaN(PreviousAngle) || float.IsInfinity(PreviousAngle))
            {
                PreviousAngle = Angle;
            }

            Vector2F oldPos = Position;
            float oldAngle = Angle;
            Vector2F velocityStep = Vec.Sub(Position, PreviousPosition);
            velocityStep = Vec.Mul(velocityStep, Vec.Clamp(1f - LinearDamping * dt, 0f, 1f));
            Vector2F accel = Vec.Mul(gravity, GravityScale);
            accel = Vec.Add(accel, Vec.Mul(Force, InverseMass));
            Vector2F next = Vec.Add(Position, Vec.Add(velocityStep, Vec.Mul(accel, dt * dt)));
            Vector2F displacement = Vec.Sub(next, Position);
            float maxStep = RopeConfig.MaxSpeed * dt;
            if (Vec.LengthSquared(displacement) > maxStep * maxStep)
            {
                next = Vec.Add(Position, Vec.ClampLength(displacement, maxStep));
            }

            if (!Vec.IsFinite(next))
            {
                next = oldPos;
                velocityStep = Vec.Zero;
            }

            PreviousPosition = Position;
            Position = next;
            Force = Vec.Zero;

            float angularStep = Vec.Clamp(Angle - PreviousAngle, -6f, 6f);
            angularStep *= Vec.Clamp(1f - AngularDamping * dt, 0f, 1f);
            float angularAccel = Torque * InverseInertia;
            PreviousAngle = Angle;
            Angle += angularStep + angularAccel * dt * dt;
            if (float.IsNaN(Angle) || float.IsInfinity(Angle))
            {
                Angle = oldAngle;
            }

            Torque = 0f;
            LastVelocity = dt > 1e-7f ? Vec.Div(Vec.Sub(Position, PreviousPosition), dt) : Vec.Zero;
        }

        /// <summary>Applies a positional correction to the body center.</summary>
        public void ApplyPositionDelta(Vector2F delta)
        {
            if (State != BodyState.Active || !Vec.IsFinite(delta))
            {
                return;
            }

            Position = Vec.Add(Position, delta);
        }

        /// <summary>Applies a positional angular correction.</summary>
        public void ApplyAngleDelta(float delta)
        {
            if (State != BodyState.Active || float.IsNaN(delta) || float.IsInfinity(delta))
            {
                return;
            }

            Angle += delta;
        }

        /// <summary>Converts a body-local point to world coordinates using rotation.</summary>
        public Vector2F LocalToWorld(Vector2F local)
        {
            return Vec.Add(Position, Vec.Rotate(local, Angle));
        }

        /// <summary>Converts a world point to body-local coordinates.</summary>
        public Vector2F WorldToLocal(Vector2F world)
        {
            return Vec.Rotate(Vec.Sub(world, Position), -Angle);
        }

        /// <summary>Returns whether a point overlaps this body's current bounds.</summary>
        public bool ContainsPoint(Vector2F point)
        {
            if (Shape == BodyShape.Circle)
            {
                return Vec.DistanceSquared(point, Position) <= _radius * _radius;
            }

            return Bounds.Contains(point);
        }

        /// <summary>Creates an endpoint attached to this body at a local offset.</summary>
        public PhysicsEndpoint AsEndpoint(Vector2F localOffset)
        {
            return PhysicsEndpoint.ForBody(this, localOffset);
        }

        /// <summary>Marks the body broken and removes its dynamic mass.</summary>
        public void MarkBroken()
        {
            State = BodyState.Broken;
            Collidable = false;
            PreviousPosition = Position;
        }

        /// <summary>Returns interpolated render position.</summary>
        public Vector2F GetRenderPosition(float alpha)
        {
            return Vec.Lerp(RenderPreviousPosition, Position, Vec.Clamp(alpha, 0f, 1f));
        }

        /// <summary>Returns interpolated render angle.</summary>
        public float GetRenderAngle(float alpha)
        {
            return RenderPreviousAngle + (Angle - RenderPreviousAngle) * Vec.Clamp(alpha, 0f, 1f);
        }

        /// <summary>Resets implicit velocity.</summary>
        public void Stop()
        {
            PreviousPosition = Position;
            PreviousAngle = Angle;
        }

        /// <summary>
        /// Recalculates the inertia
        /// </summary>
        private void RecalculateInertia()
        {
            float inertia;
            if (Shape == BodyShape.Circle)
            {
                float r = Math.Max(0.5f, _radius);
                inertia = 0.5f * _mass * r * r;
            }
            else
            {
                float w = Math.Max(1f, _halfWidth * 2f);
                float h = Math.Max(1f, _halfHeight * 2f);
                inertia = _mass * (w * w + h * h) / 12f;
            }

            InverseInertia = inertia > 1e-6f ? 1f / inertia : 0f;
        }
    }
}
