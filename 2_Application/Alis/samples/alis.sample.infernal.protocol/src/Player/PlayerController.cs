// --------------------------------------------------------------------------
//  File: PlayerController.cs
//  Alis: INFERNAL PROTOCOL - fast FPS movement, camera, jumps, dash, platforms and shake
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The player input frame
    /// </summary>
    public struct PlayerInputFrame
    {
        /// <summary>
        /// The move forward
        /// </summary>
        public float MoveForward;
        /// <summary>
        /// The strafe
        /// </summary>
        public float Strafe;
        /// <summary>
        /// The jump pressed
        /// </summary>
        public bool JumpPressed;
        /// <summary>
        /// The sprint held
        /// </summary>
        public bool SprintHeld;
        /// <summary>
        /// The dash pressed
        /// </summary>
        public bool DashPressed;
        /// <summary>
        /// The shift dash mode
        /// </summary>
        public bool ShiftDashMode;
    }

    /// <summary>Owns player position, orientation, vertical motion, dash, jump, camera recoil and head bob.</summary>
    public sealed class PlayerController
    {
        /// <summary>
        /// The position
        /// </summary>
        public Vec2 Position;
        /// <summary>
        /// The 
        /// </summary>
        public float Z;
        /// <summary>
        /// The velocity
        /// </summary>
        public float VelocityZ;
        /// <summary>
        /// The yaw
        /// </summary>
        public float Yaw;
        /// <summary>
        /// The pitch
        /// </summary>
        public float Pitch;
        /// <summary>
        /// The horizontal velocity
        /// </summary>
        public Vec2 HorizontalVelocity;
        /// <summary>
        /// The on ground
        /// </summary>
        public bool OnGround = true;
        /// <summary>
        /// The jumps used
        /// </summary>
        public int JumpsUsed;
        /// <summary>
        /// The dash timer
        /// </summary>
        public float DashTimer;
        /// <summary>
        /// The dash cooldown timer
        /// </summary>
        public float DashCooldownTimer;
        /// <summary>
        /// The unit
        /// </summary>
        public Vec2 DashDirection = Vec2.UnitX;
        /// <summary>
        /// The bob phase
        /// </summary>
        public float BobPhase;
        /// <summary>
        /// The bob offset
        /// </summary>
        public float BobOffset;
        /// <summary>
        /// The step distance
        /// </summary>
        public float StepDistance;
        /// <summary>
        /// The shake trauma
        /// </summary>
        public float ShakeTrauma;
        /// <summary>
        /// The shake time
        /// </summary>
        public float ShakeTime;
        /// <summary>
        /// The recoil
        /// </summary>
        public float Recoil;
        /// <summary>
        /// The kick pitch
        /// </summary>
        public float KickPitch;
        /// <summary>
        /// The kick yaw
        /// </summary>
        public float KickYaw;
        /// <summary>
        /// The is dead
        /// </summary>
        public bool IsDead;
        /// <summary>
        /// The death timer
        /// </summary>
        public float DeathTimer;
        /// <summary>
        /// The just jumped
        /// </summary>
        public bool JustJumped;
        /// <summary>
        /// The just dashed
        /// </summary>
        public bool JustDashed;
        /// <summary>
        /// The just landed
        /// </summary>
        public bool JustLanded;
        /// <summary>
        /// Gets the value of the dashing
        /// </summary>
        public bool Dashing => DashTimer > 0f;
        /// <summary>
        /// Gets the value of the dash ready
        /// </summary>
        public bool DashReady => DashCooldownTimer <= 0f && !IsDead;
        /// <summary>
        /// Gets the value of the radius
        /// </summary>
        public float Radius => GameConfig.PlayerRadius;
        /// <summary>
        /// Gets the value of the forward
        /// </summary>
        public Vec2 Forward => PlayerCamera.Forward(Yaw);
        /// <summary>
        /// Gets the value of the right
        /// </summary>
        public Vec2 Right => PlayerCamera.Right(Yaw);
        /// <summary>
        /// Gets the value of the eye z
        /// </summary>
        public float EyeZ => Z + GameConfig.EyeHeight + BobOffset;
        /// <summary>
        /// Gets the value of the effective pitch
        /// </summary>
        public float EffectivePitch => GameConfig.Clamp(Pitch + Recoil + KickPitch, -GameConfig.MaxPitch, GameConfig.MaxPitch);
        /// <summary>
        /// Gets the value of the horizon y
        /// </summary>
        public float HorizonY => PlayerCamera.HorizonY(EffectivePitch);
        /// <summary>
        /// Gets the value of the shake x
        /// </summary>
        public float ShakeX => ShakeTrauma > 0.001f ? (float)Math.Sin(ShakeTime * 67f) * ShakeTrauma * 14f : 0f;
        /// <summary>
        /// Gets the value of the shake y
        /// </summary>
        public float ShakeY => ShakeTrauma > 0.001f ? (float)Math.Cos(ShakeTime * 53f) * ShakeTrauma * 9f : 0f;

        /// <summary>
        /// Resets the position
        /// </summary>
        /// <param name="position">The position</param>
        /// <param name="yaw">The yaw</param>
        public void Reset(Vec2 position, float yaw)
        {
            Position = position;
            Z = 0f;
            VelocityZ = 0f;
            Yaw = yaw;
            Pitch = 0f;
            HorizontalVelocity = Vec2.Zero;
            OnGround = true;
            JumpsUsed = 0;
            DashTimer = 0f;
            DashCooldownTimer = 0f;
            BobPhase = 0f;
            BobOffset = 0f;
            ShakeTrauma = 0f;
            ShakeTime = 0f;
            Recoil = 0f;
            KickPitch = 0f;
            KickYaw = 0f;
            IsDead = false;
            DeathTimer = 0f;
            JustJumped = false;
            JustDashed = false;
            JustLanded = false;
        }

        /// <summary>
        /// Looks the delta x
        /// </summary>
        /// <param name="deltaX">The delta</param>
        /// <param name="deltaY">The delta</param>
        /// <param name="sensitivity">The sensitivity</param>
        public void Look(float deltaX, float deltaY, float sensitivity)
        {
            if (IsDead) return;
            Yaw += deltaX * sensitivity;
            if (Yaw > (float)Math.PI * 2f) Yaw -= (float)Math.PI * 2f;
            if (Yaw < 0f) Yaw += (float)Math.PI * 2f;
            Pitch = GameConfig.Clamp(Pitch - deltaY * sensitivity * 0.75f, -GameConfig.MaxPitch, GameConfig.MaxPitch);
        }

        /// <summary>
        /// Adds the recoil using the specified pitch kick
        /// </summary>
        /// <param name="pitchKick">The pitch kick</param>
        /// <param name="yawKick">The yaw kick</param>
        /// <param name="shake">The shake</param>
        public void AddRecoil(float pitchKick, float yawKick = 0f, float shake = 0.25f)
        {
            KickPitch = GameConfig.Clamp(KickPitch + pitchKick, -0.4f, 0.4f);
            KickYaw += yawKick;
            AddShake(shake);
        }

        /// <summary>
        /// Adds the shake using the specified amount
        /// </summary>
        /// <param name="amount">The amount</param>
        public void AddShake(float amount)
        {
            ShakeTrauma = GameConfig.Clamp(ShakeTrauma + Math.Max(0f, amount), 0f, 1.2f);
        }

        /// <summary>
        /// Adds the damage kick using the specified amount
        /// </summary>
        /// <param name="amount">The amount</param>
        public void AddDamageKick(float amount)
        {
            AddShake(Math.Min(0.9f, amount * 0.035f));
            KickPitch += amount * 0.004f;
            KickYaw += (float)Math.Sin(ShakeTime * 23f) * amount * 0.004f;
        }

        /// <summary>
        /// Updates the timers using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        public void UpdateTimers(float dt)
        {
            if (dt <= 0f) return;
            ShakeTime += dt;
            ShakeTrauma = Math.Max(0f, ShakeTrauma - dt * 1.6f);
            KickPitch += (0f - KickPitch) * Math.Min(1f, dt * 10f);
            KickYaw += (0f - KickYaw) * Math.Min(1f, dt * 10f);
            Recoil += (0f - Recoil) * Math.Min(1f, dt * 12f);
            if (DashCooldownTimer > 0f) DashCooldownTimer = Math.Max(0f, DashCooldownTimer - dt);
            if (DashTimer > 0f) DashTimer = Math.Max(0f, DashTimer - dt);
            if (IsDead) DeathTimer += dt;
        }

        /// <summary>
        /// Updates the map
        /// </summary>
        /// <param name="map">The map</param>
        /// <param name="dt">The dt</param>
        /// <param name="input">The input</param>
        public void Update(WorldMap map, float dt, PlayerInputFrame input)
        {
            if (map == null || dt <= 0f) return;
            JustJumped = false;
            JustDashed = false;
            JustLanded = false;
            UpdateTimers(dt);
            if (IsDead) return;

            Vec2 wish = Forward * input.MoveForward + Right * input.Strafe;
            if (wish.LengthSquared > 1e-6f) wish = wish.Normalized;
            bool wantSprint = input.SprintHeld && !input.ShiftDashMode && input.MoveForward > 0.1f;
            bool dashPressed = input.DashPressed || (input.ShiftDashMode && input.SprintHeld && input.MoveForward > 0.1f && DashCooldownTimer <= 0f && input.DashPressed);
            if (input.DashPressed && DashCooldownTimer <= 0f)
            {
                DashTimer = GameConfig.DashDuration;
                DashCooldownTimer = GameConfig.DashCooldown;
                DashDirection = wish.LengthSquared > 0.01f ? wish.Normalized : Forward;
                JustDashed = true;
            }

            Vec2 moveDelta;
            if (DashTimer > 0f)
            {
                float dashSpeed = GameConfig.DashSpeed * (0.55f + 0.45f * (DashTimer / GameConfig.DashDuration));
                moveDelta = DashDirection * (dashSpeed * dt);
            }
            else
            {
                float speed = wantSprint ? GameConfig.SprintSpeed : GameConfig.MoveSpeed;
                moveDelta = wish * (speed * dt);
            }

            Vec2 before = Position;
            MoveHorizontal(map, moveDelta);

            if (input.JumpPressed)
            {
                if (OnGround)
                {
                    VelocityZ = GameConfig.JumpVelocity;
                    OnGround = false;
                    JumpsUsed = 1;
                    JustJumped = true;
                }
                else if (JumpsUsed < 2)
                {
                    VelocityZ = GameConfig.DoubleJumpVelocity;
                    JumpsUsed = 2;
                    JustJumped = true;
                }
            }

            float ground = map.FloorHeightAt(Position);
            if (!OnGround || VelocityZ > 0f || Z > ground + 0.001f)
            {
                VelocityZ -= GameConfig.Gravity * dt;
                Z += VelocityZ * dt;
                if (Z <= ground && VelocityZ <= 0f)
                {
                    Z = ground;
                    VelocityZ = 0f;
                    if (!OnGround) JustLanded = true;
                    OnGround = true;
                    JumpsUsed = 0;
                }
                else if (Z > ground + 0.03f)
                {
                    OnGround = false;
                }
            }
            else
            {
                Z = ground;
                VelocityZ = 0f;
                OnGround = true;
                JumpsUsed = 0;
            }

            HorizontalVelocity = dt > 0.0001f ? (Position - before) / dt : Vec2.Zero;
            float speedNow = HorizontalVelocity.Length;
            if (OnGround && speedNow > 0.4f)
            {
                BobPhase += dt * (5.5f + speedNow * 1.5f);
                BobOffset = (float)Math.Sin(BobPhase * 2f) * 0.022f * Math.Min(1f, speedNow / GameConfig.MoveSpeed);
                StepDistance += speedNow * dt;
            }
            else
            {
                BobOffset += (0f - BobOffset) * Math.Min(1f, dt * 9f);
            }
        }

        /// <summary>
        /// Moves the horizontal using the specified map
        /// </summary>
        /// <param name="map">The map</param>
        /// <param name="delta">The delta</param>
        private void MoveHorizontal(WorldMap map, Vec2 delta)
        {
            Position = MoveAxis(map, new Vec2(delta.X, 0f));
            Position = MoveAxis(map, new Vec2(0f, delta.Y));
        }

        /// <summary>
        /// Moves the axis using the specified map
        /// </summary>
        /// <param name="map">The map</param>
        /// <param name="delta">The delta</param>
        /// <returns>The next</returns>
        private Vec2 MoveAxis(WorldMap map, Vec2 delta)
        {
            if (delta.LengthSquared < 1e-10f) return Position;
            Vec2 next = Position + delta;
            if (!CanOccupy(map, next)) return Position;
            return next;
        }

        /// <summary>
        /// Cans the occupy using the specified map
        /// </summary>
        /// <param name="map">The map</param>
        /// <param name="p">The </param>
        /// <returns>The bool</returns>
        public bool CanOccupy(WorldMap map, Vec2 p)
        {
            if (!map.IsPositionFree(p, Radius)) return false;
            float floor = map.FloorHeightAt(p);
            return floor <= Z + GameConfig.FloorStepHeight;
        }

        /// <summary>
        /// Kills this instance
        /// </summary>
        public void Kill()
        {
            IsDead = true;
            DeathTimer = 0f;
            HorizontalVelocity = Vec2.Zero;
            VelocityZ = 0f;
        }

        /// <summary>
        /// Adds the impulse using the specified horizontal
        /// </summary>
        /// <param name="horizontal">The horizontal</param>
        /// <param name="vertical">The vertical</param>
        public void AddImpulse(Vec2 horizontal, float vertical)
        {
            Position = MoveWithSafe(map: null);
            VelocityZ += vertical;
            OnGround = false;
        }

        /// <summary>
        /// Moves the with safe using the specified map
        /// </summary>
        /// <param name="map">The map</param>
        /// <returns>The position</returns>
        private Vec2 MoveWithSafe(WorldMap map)
        {
            return Position;
        }
    }
}
