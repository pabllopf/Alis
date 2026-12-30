// --------------------------------------------------------------------------
//  File:SphereController.cs
//  Alis: SPHERICAL - player sphere movement, jumping, abilities, rotation and landing feedback
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Spherical
{
    /// <summary>
    /// The sphere controller class
    /// </summary>
    public sealed class SphereController
    {
        /// <summary>
        /// Gets or sets the value of the def
        /// </summary>
        public SphereDef Def { get; private set; } = SphereCatalog.Get(SphereType.Normal);
        /// <summary>
        /// Gets the value of the type
        /// </summary>
        public SphereType Type => Def.Type;
        /// <summary>
        /// Gets or sets the value of the body
        /// </summary>
        public PhysicsBody Body { get; private set; }
        /// <summary>
        /// Gets or sets the value of the roll angle
        /// </summary>
        public float RollAngle { get; private set; }
        /// <summary>
        /// Gets or sets the value of the roll visual speed
        /// </summary>
        public float RollVisualSpeed { get; private set; }
        /// <summary>
        /// Gets or sets the value of the squash
        /// </summary>
        public float Squash { get; private set; }
        /// <summary>
        /// The magnet polarity
        /// </summary>
        public float MagnetPolarity = 1f;
        /// <summary>
        /// The magnet pulse
        /// </summary>
        public float MagnetPulse;
        /// <summary>
        /// The energy charge
        /// </summary>
        public float EnergyCharge = 100f;
        /// <summary>
        /// The energy phasing
        /// </summary>
        public bool EnergyPhasing;
        /// <summary>
        /// The coyote timer
        /// </summary>
        public float CoyoteTimer;
        /// <summary>
        /// The jump buffer
        /// </summary>
        public float JumpBuffer;
        /// <summary>
        /// The jump hold timer
        /// </summary>
        public float JumpHoldTimer;
        /// <summary>
        /// The was grounded
        /// </summary>
        public bool WasGrounded;
        /// <summary>
        /// The last land speed
        /// </summary>
        public float LastLandSpeed;
        /// <summary>
        /// The air time
        /// </summary>
        public float AirTime;
        /// <summary>
        /// The jumps
        /// </summary>
        public int Jumps;
        /// <summary>
        /// The bounce count
        /// </summary>
        public int BounceCount;
        /// <summary>
        /// The last ground friction
        /// </summary>
        public float LastGroundFriction = 0.6f;
        /// <summary>
        /// The spherical event
        /// </summary>
        public readonly List<SphericalEvent> Events = new List<SphericalEvent>();

        /// <summary>
        /// Initializes a new instance of the <see cref="SphereController"/> class
        /// </summary>
        /// <param name="body">The body</param>
        /// <param name="type">The type</param>
        public SphereController(PhysicsBody body, SphereType type)
        {
            Body = body;
            SetType(type);
        }

        /// <summary>
        /// Sets the type using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        public void SetType(SphereType type)
        {
            Def = SphereCatalog.Get(type);
            if (Body != null)
            {
                Body.Material = type == SphereType.Ice ? MaterialType.Ice : type == SphereType.Bouncy ? MaterialType.Rubber : type == SphereType.Magnetic ? MaterialType.Magnetic : MaterialType.Metal;
                Body.Radius = Def.Radius;
                Body.CollisionRadius = Def.Radius;
                Body.Area = (float)Math.PI * Def.Radius * Def.Radius;
                Body.SetMass(Def.Mass);
                Body.Friction = MaterialCatalog.Get(Body.Material).Friction;
                Body.FrictionScale = Def.FrictionScale;
                Body.Restitution = Def.Restitution;
                Body.RollingScale = type == SphereType.Ice ? 0.02f : type == SphereType.Normal ? 1.2f : type == SphereType.Bouncy ? 0.75f : type == SphereType.Heavy ? 1.45f : type == SphereType.Energy ? 0.7f : 1f;
                Body.GravityScale = Def.GravityScale;
                Body.Magnetic = Def.MagneticAbility;
                Body.LinearDamping = 0.002f;
            }
        }

        /// <summary>
        /// Resets the x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="vx">The vx</param>
        /// <param name="vy">The vy</param>
        public void Reset(float x, float y, float vx = 0f, float vy = 0f)
        {
            if (Body == null) return;
            Body.X = x; Body.Y = y; Body.PrevX = x; Body.PrevY = y; Body.VX = vx; Body.VY = vy;
            Body.Grounded = false; Body.SupportBody = null; Body.IgnoreBody = null;
            RollAngle = 0f; RollVisualSpeed = 0f; Squash = 0f; EnergyCharge = 100f; EnergyPhasing = false;
            CoyoteTimer = 0.12f; JumpBuffer = 0f; JumpHoldTimer = 0f; WasGrounded = false; AirTime = 0f; LastLandSpeed = 0f;
            MagnetPolarity = 1f; MagnetPulse = 0f;
        }

        /// <summary>
        /// Steps the dt
        /// </summary>
        /// <param name="dt">The dt</param>
        /// <param name="input">The input</param>
        /// <param name="world">The world</param>
        /// <param name="settings">The settings</param>
        public void Step(float dt, SphericalInput input, PhysicsWorld world, ControlSettings settings)
        {
            if (Body == null) return;
            settings = settings ?? new ControlSettings();
            Events.Clear();
            // Landing feedback from previous physics step.
            if (Body.Grounded && !WasGrounded)
            {
                LastLandSpeed = Math.Abs(Body.VY);
                if (LastLandSpeed > 130f)
                {
                    Events.Add(new SphericalEvent { Type = SphericalEventType.Land, X = Body.X, Y = Body.Y, Value = LastLandSpeed });
                    if (Def.Type == SphereType.Bouncy) Squash = Math.Min(1f, LastLandSpeed / 700f);
                    else Squash = Math.Min(0.55f, LastLandSpeed / 900f);
                    if (Body.GroundMaterial == MaterialType.Gel) Squash = Math.Max(Squash, 0.65f);
                }
            }
            if (Body.Grounded)
            {
                CoyoteTimer = 0.11f;
                AirTime = 0f;
                WasGrounded = true;
            }
            else
            {
                CoyoteTimer = Math.Max(0f, CoyoteTimer - dt);
                AirTime += dt;
                if (WasGrounded) WasGrounded = false;
            }
            if (Squash > 0f) Squash = Math.Max(0f, Squash - dt * 3.2f);

            float move = SphericalMath.Clamp(input.MoveX * settings.Sensitivity, -1f, 1f);
            WorldVec g = world != null ? world.GravityFor(Body, Body.X, Body.Y) : new WorldVec(0f, SphericalConstants.DefaultGravity);
            float gm = (float)Math.Sqrt(g.X * g.X + g.Y * g.Y);
            float gx = gm > 1f ? g.X / gm : 0f, gy = gm > 1f ? g.Y / gm : 1f;
            // Tangent to gravity: side gravity turns left/right into vertical rolling along walls.
            float tx, ty;
            if (Math.Abs(gx) > Math.Abs(gy)) { tx = 0f; ty = gx > 0f ? -1f : 1f; }
            else { tx = 1f; ty = 0f; }
            float tangentSpeed = Body.VX * tx + Body.VY * ty;
            MaterialDef groundMat = MaterialCatalog.Get(Body.GroundMaterial);
            LastGroundFriction = groundMat.Friction * Def.FrictionScale;
            float accelScale = settings.AccelerationScale * Def.Acceleration;
            float maxSpeed = Def.MaxSpeed * settings.MaxSpeedScale;
            bool lowTraction = Def.Type == SphereType.Ice || groundMat.Type == MaterialType.Ice;
            if (Body.Grounded)
            {
                float grip = SphericalMath.Clamp(groundMat.Friction * Def.FrictionScale * 1.35f, 0.16f, 1f);
                if (lowTraction) grip = Math.Min(grip, 0.34f);
                if (groundMat.Adhesive) grip = Math.Min(1f, grip + 0.15f);
                float accel = accelScale * grip;
                if (lowTraction && move * tangentSpeed < 0f) accel *= 0.58f;
                if (Math.Abs(move) > 0.01f)
                {
                    if (tangentSpeed * move < maxSpeed || move * tangentSpeed < 0f)
                    {
                        Body.AX += tx * move * accel;
                        Body.AY += ty * move * accel;
                    }
                }
                if (input.BrakeHeld && Math.Abs(tangentSpeed) > 1f)
                {
                    float brake = accelScale * (lowTraction ? 0.28f : 0.95f);
                    Body.AX -= tx * Math.Sign(tangentSpeed) * brake;
                    Body.AY -= ty * Math.Sign(tangentSpeed) * brake;
                }
            }
            else
            {
                float air = accelScale * Def.AirControl * settings.AirControlScale;
                if (Math.Abs(move) > 0.01f)
                {
                    if (tangentSpeed * move < maxSpeed || move * tangentSpeed < 0f)
                    {
                        Body.AX += tx * move * air;
                        Body.AY += ty * move * air;
                    }
                }
            }

            // Jump with coyote time, buffering and variable hold (relative to local gravity).
            if (input.JumpPressed) JumpBuffer = 0.18f;
            else JumpBuffer = Math.Max(0f, JumpBuffer - dt);
            if (JumpBuffer > 0f && CoyoteTimer > 0f)
            {
                float impulse = Def.JumpImpulse * settings.JumpScale;
                // Remove velocity into the jump direction so jumps are consistent on slopes.
                float along = Body.VX * gx + Body.VY * gy;
                if (along > 0f) { Body.VX -= gx * along; Body.VY -= gy * along; }
                Body.VX -= gx * impulse; Body.VY -= gy * impulse;
                Body.Grounded = false; CoyoteTimer = 0f; JumpBuffer = 0f; JumpHoldTimer = input.JumpHeld ? 0.17f : 0f; Jumps++;
                Events.Add(new SphericalEvent { Type = SphericalEventType.Jump, X = Body.X, Y = Body.Y, Value = impulse });
            }
            if (JumpHoldTimer > 0f)
            {
                if (input.JumpHeld)
                {
                    // Counter a portion of gravity for a higher held jump.
                    float localG = gm > 1f ? gm : defGravity(world);
                    Body.AX -= gx * localG * 0.36f;
                    Body.AY -= gy * localG * 0.36f;
                    JumpHoldTimer -= dt;
                }
                else
                {
                    JumpHoldTimer = 0f;
                    float upward = -(Body.VX * gx + Body.VY * gy);
                    if (upward > 0f) { Body.VX -= gx * upward * 0.42f; Body.VY -= gy * upward * 0.42f; }
                }
            }

            ApplyAbilities(dt, input, world);
            // Rotation linked to real displacement, with gradual stop.
            float spinVel = Body.VX * tx + Body.VY * ty;
            float targetSpin = (Body.Grounded ? spinVel : spinVel * 0.35f) / Math.Max(1f, Body.Radius);
            RollVisualSpeed = SphericalMath.MoveTowards(RollVisualSpeed, targetSpin, dt * 26f);
            RollAngle += RollVisualSpeed * dt * (180f / (float)Math.PI);
            if (RollAngle > 360f) RollAngle -= 360f; else if (RollAngle < -360f) RollAngle += 360f;
            if (MagnetPulse > 0f) MagnetPulse = Math.Max(0f, MagnetPulse - dt * 3f);
        }

        /// <summary>
        /// Defs the gravity using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <returns>The float</returns>
        private static float defGravity(PhysicsWorld world)
        {
            if (world == null) return SphericalConstants.DefaultGravity;
            return (float)Math.Sqrt(world.GravityX * world.GravityX + world.GravityY * world.GravityY);
        }

        /// <summary>
        /// Applies the abilities using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        /// <param name="input">The input</param>
        /// <param name="world">The world</param>
        private void ApplyAbilities(float dt, SphericalInput input, PhysicsWorld world)
        {
            if (world == null) return;
            if (Def.MagneticAbility)
            {
                if (input.InteractPressed)
                {
                    MagnetPolarity = -MagnetPolarity;
                    MagnetPulse = 1f;
                    Events.Add(new SphericalEvent { Type = SphericalEventType.Mechanism, X = Body.X, Y = Body.Y, Value = MagnetPolarity, Text = MagnetPolarity > 0f ? "Magnet attract" : "Magnet repel" });
                }
                const float radius = 205f;
                for (int i = 0; i < world.Bodies.Count; i++)
                {
                    PhysicsBody other = world.Bodies[i];
                    if (other == Body || other.IsStatic || !other.IsDynamic || !other.Enabled) continue;
                    if (!other.Magnetic && other.Material != MaterialType.Metal && other.Material != MaterialType.Magnetic) continue;
                    float dx = Body.X - other.X, dy = Body.Y - other.Y;
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (dist > radius || dist < 0.01f) continue;
                    float strength = 5200f * (1f - dist / radius);
                    float massScale = Math.Max(0.55f, other.InvMass * 1.4f);
                    float nx = dx / dist, ny = dy / dist;
                    other.AX += nx * strength * MagnetPolarity * massScale;
                    other.AY += ny * strength * MagnetPolarity * massScale;
                }
                // Magnetic ball clings to magnetic surfaces.
                if (Body.Grounded && Body.GroundMaterial == MaterialType.Magnetic)
                {
                    float cap = 430f;
                    float sp = (float)Math.Sqrt(Body.VX * Body.VX + Body.VY * Body.VY);
                    if (sp > cap) { float k = cap / sp; Body.VX *= k; Body.VY *= k; }
                }
            }
            if (Def.ConductsEnergy)
            {
                if (EnergyPhasing) EnergyCharge = Math.Max(0f, EnergyCharge - 28f * dt);
                else if (Body.Grounded && (Body.GroundMaterial == MaterialType.Metal || Body.GroundMaterial == MaterialType.Magnetic)) EnergyCharge = Math.Min(100f, EnergyCharge + 18f * dt);
                else EnergyCharge = Math.Min(100f, EnergyCharge + 4f * dt);
            }
        }
    }
}
