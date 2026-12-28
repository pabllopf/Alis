// --------------------------------------------------------------------------
//  File: PlayerController.cs
//  Alis: INFERNAL PROTOCOL - fast FPS movement, camera, jumps, dash, platforms and shake
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.InfernalProtocol
{
    public struct PlayerInputFrame
    {
        public float MoveForward;
        public float Strafe;
        public bool JumpPressed;
        public bool SprintHeld;
        public bool DashPressed;
        public bool ShiftDashMode;
    }

    /// <summary>Owns player position, orientation, vertical motion, dash, jump, camera recoil and head bob.</summary>
    public sealed class PlayerController
    {
        public Vec2 Position;
        public float Z;
        public float VelocityZ;
        public float Yaw;
        public float Pitch;
        public Vec2 HorizontalVelocity;
        public bool OnGround = true;
        public int JumpsUsed;
        public float DashTimer;
        public float DashCooldownTimer;
        public Vec2 DashDirection = Vec2.UnitX;
        public float BobPhase;
        public float BobOffset;
        public float StepDistance;
        public float ShakeTrauma;
        public float ShakeTime;
        public float Recoil;
        public float KickPitch;
        public float KickYaw;
        public bool IsDead;
        public float DeathTimer;
        public bool JustJumped;
        public bool JustDashed;
        public bool JustLanded;
        public bool Dashing => DashTimer > 0f;
        public bool DashReady => DashCooldownTimer <= 0f && !IsDead;
        public float Radius => GameConfig.PlayerRadius;
        public Vec2 Forward => PlayerCamera.Forward(Yaw);
        public Vec2 Right => PlayerCamera.Right(Yaw);
        public float EyeZ => Z + GameConfig.EyeHeight + BobOffset;
        public float EffectivePitch => GameConfig.Clamp(Pitch + Recoil + KickPitch, -GameConfig.MaxPitch, GameConfig.MaxPitch);
        public float HorizonY => PlayerCamera.HorizonY(EffectivePitch);
        public float ShakeX => ShakeTrauma > 0.001f ? (float)Math.Sin(ShakeTime * 67f) * ShakeTrauma * 14f : 0f;
        public float ShakeY => ShakeTrauma > 0.001f ? (float)Math.Cos(ShakeTime * 53f) * ShakeTrauma * 9f : 0f;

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

        public void Look(float deltaX, float deltaY, float sensitivity)
        {
            if (IsDead) return;
            Yaw += deltaX * sensitivity;
            if (Yaw > (float)Math.PI * 2f) Yaw -= (float)Math.PI * 2f;
            if (Yaw < 0f) Yaw += (float)Math.PI * 2f;
            Pitch = GameConfig.Clamp(Pitch - deltaY * sensitivity * 0.75f, -GameConfig.MaxPitch, GameConfig.MaxPitch);
        }

        public void AddRecoil(float pitchKick, float yawKick = 0f, float shake = 0.25f)
        {
            KickPitch = GameConfig.Clamp(KickPitch + pitchKick, -0.4f, 0.4f);
            KickYaw += yawKick;
            AddShake(shake);
        }

        public void AddShake(float amount)
        {
            ShakeTrauma = GameConfig.Clamp(ShakeTrauma + Math.Max(0f, amount), 0f, 1.2f);
        }

        public void AddDamageKick(float amount)
        {
            AddShake(Math.Min(0.9f, amount * 0.035f));
            KickPitch += amount * 0.004f;
            KickYaw += (float)Math.Sin(ShakeTime * 23f) * amount * 0.004f;
        }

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

        private void MoveHorizontal(WorldMap map, Vec2 delta)
        {
            Position = MoveAxis(map, new Vec2(delta.X, 0f));
            Position = MoveAxis(map, new Vec2(0f, delta.Y));
        }

        private Vec2 MoveAxis(WorldMap map, Vec2 delta)
        {
            if (delta.LengthSquared < 1e-10f) return Position;
            Vec2 next = Position + delta;
            if (!CanOccupy(map, next)) return Position;
            return next;
        }

        public bool CanOccupy(WorldMap map, Vec2 p)
        {
            if (!map.IsPositionFree(p, Radius)) return false;
            float floor = map.FloorHeightAt(p);
            return floor <= Z + GameConfig.FloorStepHeight;
        }

        public void Kill()
        {
            IsDead = true;
            DeathTimer = 0f;
            HorizontalVelocity = Vec2.Zero;
            VelocityZ = 0f;
        }

        public void AddImpulse(Vec2 horizontal, float vertical)
        {
            Position = MoveWithSafe(map: null);
            VelocityZ += vertical;
            OnGround = false;
        }

        private Vec2 MoveWithSafe(WorldMap map)
        {
            return Position;
        }
    }
}
