// --------------------------------------------------------------------------
//  File:PhysicsWorld.cs
//  Alis: ROPEBOUND - Physics Adventure - fixed-step PBD physics world
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Diagnostics;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>
    ///     Sample-local 2D physics world: Verlet particles, PBD rigid/dynamic bodies, static
    ///     colliders, gravity zones, constraints, ropes and collision resolution. Runs with a
    ///     fixed step supplied by the game accumulator and stays independent from ALIS core.
    /// </summary>
    public sealed class PhysicsWorld
    {
        /// <summary>
        /// The physics particle
        /// </summary>
        private readonly List<PhysicsParticle> _particles = new List<PhysicsParticle>();
        /// <summary>
        /// The physics body
        /// </summary>
        private readonly List<PhysicsBody> _bodies = new List<PhysicsBody>();
        /// <summary>
        /// The static collider
        /// </summary>
        private readonly List<StaticCollider> _colliders = new List<StaticCollider>();
        /// <summary>
        /// The gravity zone
        /// </summary>
        private readonly List<GravityZone> _gravityZones = new List<GravityZone>();
        /// <summary>
        /// The stopwatch
        /// </summary>
        private readonly Stopwatch _stopwatch = new Stopwatch();
        /// <summary>
        /// The next particle id
        /// </summary>
        private int _nextParticleId = 1;
        /// <summary>
        /// The next body id
        /// </summary>
        private int _nextBodyId = 1;
        /// <summary>
        /// The next collider id
        /// </summary>
        private int _nextColliderId = 1;
        /// <summary>
        /// The fixed delta time
        /// </summary>
        private float _stepDt = RopeConfig.FixedDeltaTime;
        /// <summary>
        /// The default solver iterations
        /// </summary>
        private int _solverIterations = RopeConfig.DefaultSolverIterations;
        /// <summary>
        /// The default gravity
        /// </summary>
        private Vector2F _gravity = new Vector2F(0f, RopeConfig.DefaultGravity);

        /// <summary>Initializes the physics world and its constraint/collision systems.</summary>
        public PhysicsWorld()
        {
            Constraints = new ConstraintSolver();
            Collisions = new CollisionSystem(this);
        }

        /// <summary>Gets all physics particles (including rope particles).</summary>
        public IReadOnlyList<PhysicsParticle> Particles => _particles;

        /// <summary>Gets all dynamic/kinematic bodies.</summary>
        public IReadOnlyList<PhysicsBody> Bodies => _bodies;

        /// <summary>Gets all static colliders.</summary>
        public IReadOnlyList<StaticCollider> Colliders => _colliders;

        /// <summary>Gets gravity zones.</summary>
        public IReadOnlyList<GravityZone> GravityZones => _gravityZones;

        /// <summary>Gets constraint solver.</summary>
        public ConstraintSolver Constraints { get; }

        /// <summary>Gets collision system.</summary>
        public CollisionSystem Collisions { get; }

        /// <summary>Gets or sets optional rope manager attached to the world.</summary>
        public RopeManager Ropes { get; set; }

        /// <summary>Gets or sets global gravity acceleration (pixels/s^2, y down).</summary>
        public Vector2F Gravity
        {
            get => _gravity;
            set => _gravity = Vec.IsFinite(value) ? Vec.ClampLength(value, 4000f) : Vec.Zero;
        }

        /// <summary>Gets or sets solver iterations (clamped 1..16).</summary>
        public int SolverIterations
        {
            get => _solverIterations;
            set => _solverIterations = Vec.ClampInt(value, RopeConfig.MinSolverIterations,
                RopeConfig.MaxSolverIterations);
        }

        /// <summary>Gets total simulated time in seconds.</summary>
        public float Time { get; private set; }

        /// <summary>Gets current fixed step seconds.</summary>
        public float CurrentStepDt => _stepDt;

        /// <summary>Gets last step duration in milliseconds (debug/performance).</summary>
        public double LastStepMilliseconds { get; private set; }

        /// <summary>Gets number of collision resolutions in last step.</summary>
        public int LastCollisionCount => Collisions.LastCollisionCount;

        /// <summary>Gets contacts collected during the last step.</summary>
        public IReadOnlyList<PhysicsContact> LastContacts => Collisions.Contacts;

        /// <summary>Creates and registers a physics particle.</summary>
        public PhysicsParticle AddParticle(Vector2F position, float mass, bool pinned = false, float radius = 1.6f)
        {
            if (_particles.Count >= RopeConfig.MaxParticles)
            {
                return null;
            }

            Vector2F safe = Vec.Safe(position, Vec.Zero);
            PhysicsParticle particle = new PhysicsParticle(_nextParticleId++, safe, mass)
            {
                Pinned = pinned,
                CollisionRadius = Math.Max(0.4f, radius)
            };
            _particles.Add(particle);
            return particle;
        }

        /// <summary>Creates and registers a rope particle with rope identity metadata.</summary>
        public RopeParticle AddRopeParticle(Vector2F position, float mass, int ropeId, int index, float radius = 1.6f)
        {
            if (_particles.Count >= RopeConfig.MaxParticles)
            {
                return null;
            }

            Vector2F safe = Vec.Safe(position, Vec.Zero);
            RopeParticle particle = new RopeParticle(_nextParticleId++, safe, mass, ropeId, index)
            {
                CollisionRadius = Math.Max(0.4f, radius),
                IsRopeParticle = true,
                RopeId = ropeId,
                RopeIndex = index
            };
            _particles.Add(particle);
            return particle;
        }

        /// <summary>Removes a particle from the simulation.</summary>
        public bool RemoveParticle(PhysicsParticle particle)
        {
            if (particle == null)
            {
                return false;
            }

            bool removed = _particles.Remove(particle);
            if (removed)
            {
                Constraints.RemoveInvalid();
            }

            return removed;
        }

        /// <summary>Registers a preconstructed body if capacity allows.</summary>
        public bool AddBody(PhysicsBody body)
        {
            if (body == null || _bodies.Count >= RopeConfig.MaxBodies || _bodies.Contains(body))
            {
                return false;
            }

            _bodies.Add(body);
            return true;
        }

        /// <summary>Creates and registers a body with common defaults.</summary>
        public PhysicsBody CreateBody(BodyKind kind, BodyShape shape, Vector2F position, float width, float height,
            float mass)
        {
            if (_bodies.Count >= RopeConfig.MaxBodies)
            {
                return null;
            }

            PhysicsBody body = new PhysicsBody(_nextBodyId++, kind, shape, Vec.Safe(position, Vec.Zero), mass)
            {
                HalfWidth = Math.Max(1f, width * 0.5f),
                HalfHeight = Math.Max(1f, height * 0.5f),
                Radius = Math.Max(1f, Math.Max(width, height) * 0.5f),
                Friction = 0.65f,
                Restitution = 0.08f,
                LinearDamping = 0.1f,
                AngularDamping = 1.2f,
                State = BodyState.Active,
                KinematicOrigin = Vec.Safe(position, Vec.Zero)
            };
            _bodies.Add(body);
            return body;
        }

        /// <summary>Removes a body and invalidates related constraints/ropes.</summary>
        public bool RemoveBody(PhysicsBody body)
        {
            if (body == null)
            {
                return false;
            }

            bool removed = _bodies.Remove(body);
            body.MarkBroken();
            for (int i = 0; i < _bodies.Count; i++)
            {
                if (_bodies[i].SupportBody == body)
                {
                    _bodies[i].SupportBody = null;
                }
            }

            Ropes?.OnBodyRemoved(body);
            Constraints.RemoveInvalid();
            return removed;
        }

        /// <summary>Creates and registers a static AABB collider.</summary>
        public StaticCollider AddStaticCollider(Aabb bounds, string ownerId = null, PlatformStyle style = PlatformStyle.Stone)
        {
            StaticCollider collider = new StaticCollider(_nextColliderId++, bounds)
            {
                OwnerId = ownerId ?? string.Empty,
                Style = style
            };
            _colliders.Add(collider);
            return collider;
        }

        /// <summary>Removes a static collider.</summary>
        public bool RemoveStaticCollider(StaticCollider collider)
        {
            return collider != null && _colliders.Remove(collider);
        }

        /// <summary>Adds a directional gravity zone.</summary>
        public GravityZone AddGravityZone(Aabb bounds, Vector2F gravity)
        {
            GravityZone zone = new GravityZone(bounds, Vec.IsFinite(gravity) ? gravity : Vec.Zero);
            _gravityZones.Add(zone);
            return zone;
        }

        /// <summary>Returns the gravity vector active at a world position.</summary>
        public Vector2F GetGravityAt(Vector2F position)
        {
            for (int i = 0; i < _gravityZones.Count; i++)
            {
                GravityZone zone = _gravityZones[i];
                if (zone.Enabled && zone.Bounds.Contains(position))
                {
                    return zone.Gravity;
                }
            }

            return _gravity;
        }

        /// <summary>Resets the whole world.</summary>
        public void Clear()
        {
            Ropes?.Clear();
            _particles.Clear();
            _bodies.Clear();
            _colliders.Clear();
            _gravityZones.Clear();
            Constraints.Clear();
            _nextParticleId = 1;
            _nextBodyId = 1;
            _nextColliderId = 1;
            Time = 0f;
            _stepDt = RopeConfig.FixedDeltaTime;
            LastStepMilliseconds = 0;
        }

        /// <summary>Steps the physics world by dt seconds using fixed-step PBD.</summary>
        /// <param name="dt">Fixed timestep seconds.</param>
        public void Step(float dt)
        {
            if (dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt))
            {
                return;
            }

            dt = Math.Min(dt, RopeConfig.MaxFrameDelta);
            _stepDt = dt;
            Time += dt;
            _stopwatch.Restart();

            // Store render previous state before prediction.
            for (int i = 0; i < _particles.Count; i++)
            {
                _particles[i].RenderPreviousPosition = _particles[i].Position;
            }

            for (int i = 0; i < _bodies.Count; i++)
            {
                PhysicsBody body = _bodies[i];
                body.RenderPreviousPosition = body.Position;
                body.RenderPreviousAngle = body.Angle;
                body.KinematicDelta = Vec.Zero;
            }

            UpdateKinematics();
            Collisions.BeginStep(dt);

            for (int i = 0; i < _particles.Count; i++)
            {
                PhysicsParticle p = _particles[i];
                p.Integrate(dt, GetGravityAt(p.Position));
            }

            for (int i = 0; i < _bodies.Count; i++)
            {
                PhysicsBody body = _bodies[i];
                if (body.State == BodyState.Frozen)
                {
                    if (!body.HasKinematicMotion)
                    {
                        body.PreviousPosition = body.Position;
                        body.PreviousAngle = body.Angle;
                        body.LastVelocity = Vec.Zero;
                    }

                    body.Force = Vec.Zero;
                    body.Torque = 0f;
                    continue;
                }

                body.Integrate(dt, GetGravityAt(body.Position));
            }

            Sanitize(dt);
            int iterations = _solverIterations;
            for (int iter = 0; iter < iterations; iter++)
            {
                Constraints.Solve(dt);
                Collisions.Solve(dt);
            }

            Sanitize(dt);
            Ropes?.AfterPhysicsStep(dt);
            _stopwatch.Stop();
            LastStepMilliseconds = _stopwatch.Elapsed.TotalMilliseconds;
        }

        /// <summary>Applies a linear impulse to a body at the current step duration.</summary>
        public void ApplyImpulse(PhysicsBody body, Vector2F impulse)
        {
            if (body == null)
            {
                return;
            }

            body.ApplyImpulse(impulse, _stepDt > 1e-7f ? _stepDt : RopeConfig.FixedDeltaTime);
        }

        /// <summary>Applies a linear + angular impulse to a body at a world point.</summary>
        public void ApplyImpulseAt(PhysicsBody body, Vector2F impulse, Vector2F worldPoint)
        {
            if (body == null)
            {
                return;
            }

            body.ApplyImpulseAt(impulse, worldPoint, _stepDt > 1e-7f ? _stepDt : RopeConfig.FixedDeltaTime);
        }

        /// <summary>
        /// Updates the kinematics
        /// </summary>
        private void UpdateKinematics()
        {
            for (int i = 0; i < _bodies.Count; i++)
            {
                PhysicsBody body = _bodies[i];
                if (body.State != BodyState.Frozen || !body.HasKinematicMotion)
                {
                    continue;
                }

                Vector2F oldPos = body.Position;
                float nextOffset = (float) Math.Sin(Time * body.KinematicSpeed + body.KinematicPhase) *
                                   body.KinematicAmplitude;
                // Position is derived from the origin plus current oscillation so kinematic bodies never drift.
                Vector2F newPos = Vec.Add(body.KinematicOrigin, Vec.Mul(Vec.Normalize(body.KinematicAxis), nextOffset));
                if (!Vec.IsFinite(newPos))
                {
                    newPos = oldPos;
                }

                Vector2F delta = Vec.Sub(newPos, oldPos);
                body.KinematicDelta = delta;
                body.PreviousPosition = oldPos;
                body.Position = newPos;
                body.PreviousAngle = body.Angle;
                body.LastVelocity = _stepDt > 1e-7f ? Vec.Div(delta, _stepDt) : Vec.Zero;

                if (Vec.LengthSquared(delta) > 1e-12f)
                {
                    for (int k = 0; k < _bodies.Count; k++)
                    {
                        PhysicsBody passenger = _bodies[k];
                        if (passenger != body && passenger.SupportBody == body && passenger.State == BodyState.Active)
                        {
                            passenger.Position = Vec.Add(passenger.Position, delta);
                            passenger.PreviousPosition = Vec.Add(passenger.PreviousPosition, delta);
                        }
                    }
                }

            }
        }

        /// <summary>
        /// Sanitizes the dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void Sanitize(float dt)
        {
            float maxDisp = RopeConfig.MaxSpeed * dt * 3f;
            for (int i = 0; i < _particles.Count; i++)
            {
                PhysicsParticle p = _particles[i];
                p.Position = Vec.Safe(p.Position, Vec.Safe(p.PreviousPosition, Vec.Zero));
                p.PreviousPosition = Vec.Safe(p.PreviousPosition, p.Position);
                Vector2F disp = Vec.Sub(p.Position, p.PreviousPosition);
                if (Vec.LengthSquared(disp) > maxDisp * maxDisp)
                {
                    p.PreviousPosition = Vec.Sub(p.Position, Vec.ClampLength(disp, maxDisp));
                }

                if (Math.Abs(p.Position.X) > 100000f || Math.Abs(p.Position.Y) > 100000f)
                {
                    p.Position = Vec.Zero;
                    p.PreviousPosition = Vec.Zero;
                }

                p.LastVelocity = dt > 1e-7f ? Vec.Div(Vec.Sub(p.Position, p.PreviousPosition), dt) : Vec.Zero;
            }

            for (int i = 0; i < _bodies.Count; i++)
            {
                PhysicsBody b = _bodies[i];
                b.Position = Vec.Safe(b.Position, Vec.Safe(b.PreviousPosition, Vec.Zero));
                b.PreviousPosition = Vec.Safe(b.PreviousPosition, b.Position);
                if (float.IsNaN(b.Angle) || float.IsInfinity(b.Angle))
                {
                    b.Angle = float.IsNaN(b.PreviousAngle) || float.IsInfinity(b.PreviousAngle) ? 0f : b.PreviousAngle;
                }

                Vector2F disp = Vec.Sub(b.Position, b.PreviousPosition);
                if (Vec.LengthSquared(disp) > maxDisp * maxDisp)
                {
                    b.PreviousPosition = Vec.Sub(b.Position, Vec.ClampLength(disp, maxDisp));
                }

                if (Math.Abs(b.Position.X) > 100000f || Math.Abs(b.Position.Y) > 100000f)
                {
                    b.Position = Vec.Zero;
                    b.PreviousPosition = Vec.Zero;
                }

                b.LastVelocity = dt > 1e-7f ? Vec.Div(Vec.Sub(b.Position, b.PreviousPosition), dt) : Vec.Zero;
                b.Force = Vec.Zero;
                b.Torque = 0f;
            }
        }
    }
}
