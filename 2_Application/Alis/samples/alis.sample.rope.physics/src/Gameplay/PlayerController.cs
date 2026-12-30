// --------------------------------------------------------------------------
//  File:PlayerController.cs
//  Alis: ROPEBOUND - Physics Adventure - ROPE character controller and state machine
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>
    ///     Input/state controller for the ROPE explorer. Applies force-based movement, jumping,
    ///     swinging, climbing, pushing and damage reactions to a real physics body, and exposes a
    ///     deterministic state machine plus animation timing.
    /// </summary>
    public sealed class PlayerController
    {
        /// <summary>
        /// The rope event
        /// </summary>
        private readonly List<RopeEvent> _events = new List<RopeEvent>();
        /// <summary>
        /// The last input
        /// </summary>
        private float _lastInputX;
        /// <summary>
        /// The last input
        /// </summary>
        private float _lastInputY;
        /// <summary>
        /// The run held
        /// </summary>
        private bool _runHeld;
        /// <summary>
        /// The previously grounded
        /// </summary>
        private bool _previouslyGrounded;
        /// <summary>
        /// The jumped this step
        /// </summary>
        private bool _jumpedThisStep;
        /// <summary>
        /// The pre step velocity
        /// </summary>
        private Vector2F _preStepVelocity;
        /// <summary>
        /// The landing impact speed
        /// </summary>
        private float _landingImpactSpeed;
        /// <summary>
        /// The step timer
        /// </summary>
        private float _stepTimer;

        /// <summary>Initializes the player controller.</summary>
        public PlayerController(PhysicsBody body, GrabSystem grab)
        {
            Body = body ?? throw new ArgumentNullException(nameof(body));
            Grab = grab ?? throw new ArgumentNullException(nameof(grab));
            Health = RopeConfig.MaxHealth;
            State = PlayerState.Idle;
        }

        /// <summary>Gets physics body.</summary>
        public PhysicsBody Body { get; }

        /// <summary>Gets grab system.</summary>
        public GrabSystem Grab { get; }

        /// <summary>Gets current state.</summary>
        public PlayerState State { get; private set; }

        /// <summary>Gets previous state.</summary>
        public PlayerState PreviousState { get; private set; } = PlayerState.Idle;

        /// <summary>Gets seconds in current state.</summary>
        public float StateTime { get; private set; }

        /// <summary>Gets animation time accumulated while active.</summary>
        public float AnimationTime { get; private set; }

        /// <summary>Gets facing direction (+1 right, -1 left).</summary>
        public int Facing { get; private set; } = 1;

        /// <summary>Gets current health (0..MaxHealth).</summary>
        public int Health { get; private set; }

        /// <summary>Gets maximum health.</summary>
        public int MaxHealth => RopeConfig.MaxHealth;

        /// <summary>Gets whether player is dead.</summary>
        public bool IsDead => Health <= 0;

        /// <summary>Gets whether body is on ground from latest physics step.</summary>
        public bool IsGrounded => Body.IsGrounded;

        /// <summary>Gets/sets invulnerability timer.</summary>
        public float InvulnerableTimer { get; set; }

        /// <summary>Gets/sets hurt stagger timer.</summary>
        public float HurtTimer { get; set; }

        /// <summary>Gets/sets death timer.</summary>
        public float DeadTimer { get; set; }

        /// <summary>Gets/sets jump buffer timer.</summary>
        public float JumpBufferTimer { get; set; }

        /// <summary>Gets coyote time remaining.</summary>
        public float CoyoteTimer { get; private set; }

        /// <summary>Gets landing recovery timer.</summary>
        public float LandTimer { get; private set; }

        /// <summary>Gets release animation timer.</summary>
        public float ReleaseTimer { get; private set; }

        /// <summary>Gets push animation timer.</summary>
        public float PushTimer { get; private set; }

        /// <summary>Gets landing impact speed stored for effects.</summary>
        public float LastLandingImpactSpeed => _landingImpactSpeed;

        /// <summary>Gets last horizontal input.</summary>
        public float LastInputX => _lastInputX;

        /// <summary>Gets last vertical input.</summary>
        public float LastInputY => _lastInputY;

        /// <summary>Adds jump request to input buffer.</summary>
        public void RequestJump()
        {
            JumpBufferTimer = RopeConfig.JumpBufferTime;
        }

        /// <summary>Starts the brief Release state animation.</summary>
        public void BeginReleaseState()
        {
            ReleaseTimer = RopeConfig.ReleaseStateTime;
        }

        /// <summary>Sets push animation timer and event.</summary>
        public void NotifyPush()
        {
            PushTimer = 0.24f;
            AddEvent(RopeEvent.Push);
        }

        /// <summary>Adds an event to the pending queue.</summary>
        private void AddEvent(RopeEvent evt)
        {
            if (_events.Count < 64)
            {
                _events.Add(evt);
            }
        }

        /// <summary>Drains pending controller events.</summary>
        public List<RopeEvent> DrainEvents()
        {
            List<RopeEvent> copy = new List<RopeEvent>(_events);
            _events.Clear();
            return copy;
        }

        /// <summary>Clears pending events.</summary>
        public void ClearEvents()
        {
            _events.Clear();
        }

        /// <summary>Pre-physics step: timers, jump, grab input forces and swing pumping.</summary>
        public void BeforePhysics(PhysicsWorld world, float moveX, float moveY, bool runHeld, float dt)
        {
            if (world == null || dt <= 0f)
            {
                return;
            }

            moveX = Vec.Clamp(moveX, -1f, 1f);
            moveY = Vec.Clamp(moveY, -1f, 1f);
            _lastInputX = moveX;
            _lastInputY = moveY;
            _runHeld = runHeld;
            _jumpedThisStep = false;
            _previouslyGrounded = Body.IsGrounded;
            _preStepVelocity = Body.GetVelocity(dt);
            AnimationTime += dt;

            if (InvulnerableTimer > 0f)
            {
                InvulnerableTimer = Math.Max(0f, InvulnerableTimer - dt);
            }

            if (HurtTimer > 0f)
            {
                HurtTimer = Math.Max(0f, HurtTimer - dt);
            }

            if (DeadTimer > 0f)
            {
                DeadTimer = Math.Max(0f, DeadTimer - dt);
            }

            if (LandTimer > 0f)
            {
                LandTimer = Math.Max(0f, LandTimer - dt);
            }

            if (ReleaseTimer > 0f)
            {
                ReleaseTimer = Math.Max(0f, ReleaseTimer - dt);
            }

            if (PushTimer > 0f)
            {
                PushTimer = Math.Max(0f, PushTimer - dt);
            }

            if (JumpBufferTimer > 0f)
            {
                JumpBufferTimer = Math.Max(0f, JumpBufferTimer - dt);
            }

            Grab.Validate();
            if (IsDead)
            {
                return;
            }

            bool grounded = Body.IsGrounded;
            if (grounded)
            {
                CoyoteTimer = RopeConfig.CoyoteTime;
            }
            else
            {
                CoyoteTimer = Math.Max(0f, CoyoteTimer - dt);
            }

            if (!IsDead && HurtTimer <= 0f && JumpBufferTimer > 0f)
            {
                if (Grab.IsGrabbing)
                {
                    Vector2F velocity = Body.GetVelocity(dt);
                    Grab.Release();
                    ReleaseTimer = RopeConfig.ReleaseStateTime;
                    Vector2F boosted = Vec.Add(velocity, new Vector2F(moveX * 95f, -RopeConfig.JumpSpeed * 0.78f));
                    Body.SetVelocity(Vec.ClampLength(boosted, RopeConfig.MaxSpeed), dt);
                    JumpBufferTimer = 0f;
                    _jumpedThisStep = true;
                    AddEvent(RopeEvent.RopeRelease);
                    AddEvent(RopeEvent.Jump);
                }
                else if (grounded || CoyoteTimer > 0f)
                {
                    Vector2F velocity = Body.GetVelocity(dt);
                    Body.SetVelocity(new Vector2F(velocity.X, Math.Min(velocity.Y, -RopeConfig.JumpSpeed)), dt);
                    JumpBufferTimer = 0f;
                    CoyoteTimer = 0f;
                    LandTimer = 0f;
                    _jumpedThisStep = true;
                    AddEvent(RopeEvent.Jump);
                }
            }

            if (IsDead || HurtTimer > 0f)
            {
                return;
            }

            if (Grab.IsGrabbing)
            {
                Grab.Climb(moveY, dt);
                if (Math.Abs(moveX) > 0.05f)
                {
                    Facing = moveX > 0f ? 1 : -1;
                    Body.AddForce(new Vector2F(moveX * RopeConfig.SwingPumpAcceleration * Body.Mass, 0f));
                }

                if (Body.IsGrounded && Math.Abs(moveX) > 0.1f)
                {
                    // Grounded rope pull/drag transfers force through the grip constraint.
                    Body.AddForce(new Vector2F(moveX * 260f * Body.Mass, 0f));
                }
                else if (Body.IsGrounded && Math.Abs(moveX) <= 0.05f)
                {
                    // Brake sliding along the ground so holding a rope at rest stays stable.
                    Vector2F groundedVelocity = Body.GetVelocity(dt);
                    float brake = Vec.Clamp(-groundedVelocity.X / Math.Max(dt, 1e-4f),
                        -RopeConfig.GroundAcceleration, RopeConfig.GroundAcceleration);
                    if (Math.Abs(brake) > 0.01f)
                    {
                        Body.AddForce(new Vector2F(brake * Body.Mass, 0f));
                    }
                }
            }
            else
            {
                if (Math.Abs(moveX) > 0.05f)
                {
                    Facing = moveX > 0f ? 1 : -1;
                }

                float targetVx = moveX * (runHeld ? RopeConfig.RunSpeed : RopeConfig.WalkSpeed);
                Vector2F velocity = Body.GetVelocity(dt);
                float maxAccel = grounded ? RopeConfig.GroundAcceleration : RopeConfig.AirAcceleration;
                float desiredAccel = (targetVx - velocity.X) / Math.Max(dt, 1e-4f);
                desiredAccel = Vec.Clamp(desiredAccel, -maxAccel, maxAccel);
                if (Math.Abs(desiredAccel) > 0.01f)
                {
                    Body.AddForce(new Vector2F(desiredAccel * Body.Mass, 0f));
                }
            }
        }

        /// <summary>Post-physics step: landing detection, state transitions and body tilt.</summary>
        public void AfterPhysics(PhysicsWorld world, float dt)
        {
            if (world == null || dt <= 0f)
            {
                return;
            }

            PlayerState oldState = State;
            if (IsDead)
            {
                State = PlayerState.Dead;
                ApplyTiltToBody(dt);
                UpdateStateTimer(oldState, dt);
                return;
            }

            if (HurtTimer > 0f)
            {
                State = PlayerState.Hurt;
                ApplyTiltToBody(dt);
                UpdateStateTimer(oldState, dt);
                return;
            }

            GripConstraint grip = Grab.CurrentConstraint;
            bool grabbing = Grab.IsGrabbing && grip != null && grip.IsValid();
            bool grounded = Body.IsGrounded;
            if (!grounded && _previouslyGrounded && _preStepVelocity.Y > 0f)
            {
                // Body left ground without jumping: no landing event yet.
            }

            if (!_previouslyGrounded && grounded && !_jumpedThisStep)
            {
                float impact = Math.Max(0f, _preStepVelocity.Y);
                if (impact > 70f)
                {
                    LandTimer = RopeConfig.LandStateTime;
                    _landingImpactSpeed = impact;
                    AddEvent(RopeEvent.Land);
                }
            }

            Vector2F velocity = Body.GetVelocity(dt);
            if (grabbing)
            {
                if (Grab.ClimbedThisStep)
                {
                    State = PlayerState.Climb;
                }
                else if (grounded && Math.Abs(_lastInputX) > 0.1f)
                {
                    State = PlayerState.Pull;
                }
                else if (Vec.Length(velocity) > 24f || Math.Abs(_lastInputX) > 0.1f || Math.Abs(velocity.X) > 14f)
                {
                    State = PlayerState.Swing;
                }
                else
                {
                    State = PlayerState.Grab;
                }
            }
            else if (ReleaseTimer > 0f && !grounded)
            {
                State = PlayerState.Release;
            }
            else if (!grounded)
            {
                State = velocity.Y < -8f ? PlayerState.Jump : PlayerState.Fall;
            }
            else if (LandTimer > 0f)
            {
                State = PlayerState.Land;
            }
            else if (PushTimer > 0f)
            {
                State = PlayerState.Push;
            }
            else if (Math.Abs(velocity.X) > RopeConfig.WalkSpeed * 1.12f && _runHeld)
            {
                State = PlayerState.Run;
            }
            else if (Math.Abs(velocity.X) > 6f)
            {
                State = PlayerState.Walk;
            }
            else
            {
                State = PlayerState.Idle;
            }

            if (grounded && Math.Abs(velocity.X) > 22f && HurtTimer <= 0f)
            {
                _stepTimer -= dt;
                if (_stepTimer <= 0f)
                {
                    _stepTimer = _runHeld ? 0.22f : 0.31f;
                    AddEvent(RopeEvent.Step);
                }
            }
            else
            {
                _stepTimer = 0f;
            }

            ApplyTiltToBody(dt);
            UpdateStateTimer(oldState, dt);
        }

        /// <summary>Applies damage with invulnerability, knockback and hurt/death state.</summary>
        public bool TakeHit(PhysicsWorld world, int damage, Vector2F sourcePoint)
        {
            if (IsDead || damage <= 0 || InvulnerableTimer > 0f)
            {
                return false;
            }

            Health = Math.Max(0, Health - damage);
            InvulnerableTimer = RopeConfig.InvulnerableTime;
            HurtTimer = 0.35f;
            Grab.Release();
            Vector2F dir = Vec.Sub(Body.Position, sourcePoint);
            if (Vec.LengthSquared(dir) < 1e-6f)
            {
                dir = new Vector2F(-Facing, -0.5f);
            }

            dir = Vec.Normalize(dir);
            float dt = world != null && world.CurrentStepDt > 0f ? world.CurrentStepDt : RopeConfig.FixedDeltaTime;
            Body.ApplyImpulse(Vec.Mul(dir, 220f * Body.Mass), dt);
            AddEvent(RopeEvent.Hurt);
            if (Health <= 0)
            {
                Kill(world);
            }

            return true;
        }

        /// <summary>Kills the player immediately (hazards, void or lethal damage).</summary>
        public bool Kill(PhysicsWorld world)
        {
            if (State == PlayerState.Dead)
            {
                return false;
            }

            Health = 0;
            State = PlayerState.Dead;
            DeadTimer = 0f;
            Grab.Release();
            AddEvent(RopeEvent.Death);
            _ = world;
            return true;
        }

        /// <summary>Resets player body, health and state at a respawn point.</summary>
        public void RespawnAt(PhysicsWorld world, Vector2F position)
        {
            Grab.Release();
            Body.State = BodyState.Active;
            Body.Collidable = true;
            Body.Position = position;
            Body.PreviousPosition = position;
            Body.Angle = 0f;
            Body.PreviousAngle = 0f;
            Body.Force = Vec.Zero;
            Body.Stop();
            Health = RopeConfig.MaxHealth;
            PreviousState = PlayerState.Idle;
            State = PlayerState.Idle;
            StateTime = 0f;
            InvulnerableTimer = RopeConfig.InvulnerableTime;
            HurtTimer = 0f;
            DeadTimer = 0f;
            LandTimer = 0f;
            ReleaseTimer = 0f;
            PushTimer = 0f;
            JumpBufferTimer = 0f;
            CoyoteTimer = 0f;
            _jumpedThisStep = false;
            _previouslyGrounded = false;
            _stepTimer = 0f;
            _events.Clear();
            _ = world;
        }

        /// <summary>
        /// Applies the tilt to body using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void ApplyTiltToBody(float dt)
        {
            if (Grab.IsGrabbing && Grab.CurrentConstraint != null && Grab.CurrentConstraint.IsValid())
            {
                Vector2F grip = Grab.GetCurrentGripPoint();
                Vector2F delta = Vec.Sub(Body.Position, grip);
                float tilt = (float) Math.Atan2(delta.X, Math.Max(8f, delta.Y));
                tilt = Vec.Clamp(tilt * 0.72f, -0.95f, 0.95f);
                Body.Angle = tilt;
                Body.PreviousAngle = tilt;
            }
            else if (Math.Abs(Body.Angle) > 0.002f)
            {
                float damp = Vec.Clamp(1f - 14f * dt, 0f, 1f);
                Body.Angle *= damp;
                Body.PreviousAngle = Body.Angle;
            }
        }

        /// <summary>
        /// Updates the state timer using the specified old state
        /// </summary>
        /// <param name="oldState">The old state</param>
        /// <param name="dt">The dt</param>
        private void UpdateStateTimer(PlayerState oldState, float dt)
        {
            if (State != oldState)
            {
                PreviousState = oldState;
                StateTime = 0f;
            }
            else
            {
                StateTime += dt;
            }
        }
    }
}
