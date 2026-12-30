// --------------------------------------------------------------------------
//  File:BeatGame.Player.cs
//  Alis: NEON RAMPAGE - Ryan's controls, combo chain, dash, jump, block, grab escape
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;

namespace Alis.Sample.BeatEmUp
{
    /// <summary>
    /// The beat game class
    /// </summary>
    public sealed partial class BeatGame
    {
        /// <summary>
        /// The dash invulnerable
        /// </summary>
        private bool _dashInvulnerable;

        /// <summary>
        /// Updates the player using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        /// <param name="input">The input</param>
        private void UpdatePlayer(float deltaTime, PlayerInput input)
        {
            if (Player.AwaitingRespawn)
            {
                Player.Animation.Update(deltaTime);
                return;
            }

            Player.Energy = Math.Min(Player.MaxEnergy, Player.Energy + 4f * deltaTime);
            if (Player.DashCooldown > 0f)
            {
                Player.DashCooldown = Math.Max(0f, Player.DashCooldown - deltaTime);
            }

            if (Player.ChainWindow > 0f)
            {
                Player.ChainWindow = Math.Max(0f, Player.ChainWindow - deltaTime);
                if (Player.ChainWindow <= 0f && Player.State != FighterState.Attacking)
                {
                    Player.ChainStep = 0;
                }
            }

            if (Player.BufferTimer > 0f)
            {
                Player.BufferTimer = Math.Max(0f, Player.BufferTimer - deltaTime);
                if (Player.BufferTimer <= 0f)
                {
                    Player.LightBuffered = false;
                    Player.HeavyBuffered = false;
                }
            }

            if (Player.State == FighterState.Dead)
            {
                Player.Animation.Update(deltaTime);
                return;
            }

            if (Player.State == FighterState.Grabbed)
            {
                Player.Animation.Update(deltaTime);
                if (input.LightPressed || input.HeavyPressed || input.JumpPressed)
                {
                    Player.GrabTimer = Math.Max(0f, Player.GrabTimer - 0.24f);
                    Effects.AddFloatingText(Player.X, Player.Y, 168f, "MASH!", new Color(255, 232, 150, 255), 0.9f, 0.3f);
                }

                Player.UpdatePhysics(deltaTime);
                return;
            }

            if (Player.State == FighterState.Hurt || Player.State == FighterState.Stunned ||
                Player.State == FighterState.Knockback || Player.State == FighterState.Airborne ||
                Player.State == FighterState.Recovering || Player.State == FighterState.Falling && Player.Z <= 0f)
            {
                UpdatePlayerReactionState(deltaTime);
                return;
            }

            if (Player.State == FighterState.Attacking)
            {
                Player.LightBuffered |= input.LightPressed;
                Player.HeavyBuffered |= input.HeavyPressed;
                if (input.LightPressed || input.HeavyPressed)
                {
                    Player.BufferTimer = 0.3f;
                }

                UpdatePlayerAttack(deltaTime, input);
                return;
            }

            if (Player.State == FighterState.Dashing)
            {
                if (input.LightPressed || input.HeavyPressed)
                {
                    Player.LightBuffered = true;
                    Player.BufferTimer = 0.25f;
                }

                UpdatePlayerDash(deltaTime);
                return;
            }

            if (Player.State == FighterState.Jumping)
            {
                UpdatePlayerJump(deltaTime, input);
                return;
            }

            // Neutral / Moving / Blocking / Falling from a jump.
            if (Player.Z > 0f || Player.State == FighterState.Falling)
            {
                UpdatePlayerJump(deltaTime, input);
                return;
            }

            if (input.BlockHeld && Player.State != FighterState.Dashing)
            {
                if (Player.State != FighterState.Blocking)
                {
                    FaceNearestEnemy(260f);
                    Player.State = FighterState.Blocking;
                    Player.IsBlocking = true;
                    Player.PlayAnimation(AnimationId.Block, true);
                }

                Player.LightBuffered = false;
                Player.HeavyBuffered = false;
                Player.Animation.Update(deltaTime);
                Player.UpdatePhysics(deltaTime);
                return;
            }

            if (Player.State == FighterState.Blocking && !input.BlockHeld)
            {
                Player.IsBlocking = false;
                Player.State = FighterState.Neutral;
                Player.PlayAnimation(AnimationId.Idle);
            }

            // Action edges.
            if (input.DashPressed && TryStartDash(input))
            {
                Player.Animation.Update(deltaTime);
                DrainPlayerAnimationEvents();
                Player.UpdatePhysics(deltaTime);
                return;
            }

            if (input.JumpPressed && TryStartJump())
            {
                Player.Animation.Update(deltaTime);
                Player.UpdatePhysics(deltaTime);
                return;
            }

            if (input.HeavyPressed)
            {
                if (input.MoveY < -0.5f)
                {
                    if (TryStartPlayerAttack(AttackId.PlayerUppercut))
                    {
                        return;
                    }
                }
                else if (TryStartPlayerAttack(AttackId.PlayerHeavy))
                {
                    return;
                }
            }

            if (input.LightPressed)
            {
                AttackId next = Player.ChainWindow > 0f && Player.ChainStep > 0 && Player.ChainStep < 3
                    ? (Player.ChainStep == 1 ? AttackId.PlayerLight2 : AttackId.PlayerLight3)
                    : AttackId.PlayerLight1;
                if (TryStartPlayerAttack(next))
                {
                    return;
                }
            }

            if (input.InteractPressed)
            {
                HandlePlayerInteract();
            }

            // Locomotion.
            float mx = input.MoveX;
            float my = input.MoveY;
            float len = (float) Math.Sqrt(mx * mx + my * my);
            bool moving = len > 0.01f;
            if (moving)
            {
                float scale = 1f / Math.Max(1f, len);
                float runFactor = input.RunHeld ? 1.35f : 1f;
                Player.X += mx * scale * Player.Speed * runFactor * deltaTime;
                Player.Y += my * scale * Player.DepthSpeed * deltaTime;
                if (Math.Abs(mx) > 0.01f)
                {
                    Player.Facing = mx > 0f ? 1 : -1;
                }

                Player.State = FighterState.Moving;
                if (input.RunHeld && Math.Abs(mx) > 0.1f)
                {
                    Player.PlayAnimation(AnimationId.Run);
                }
                else
                {
                    Player.PlayAnimation(AnimationId.Walk);
                }
            }
            else
            {
                Player.State = FighterState.Neutral;
                Player.PlayAnimation(AnimationId.Idle);
            }

            Player.Animation.Update(deltaTime);
            DrainPlayerAnimationEvents();
            Player.UpdatePhysics(deltaTime);
        }

        /// <summary>
        /// Updates the player reaction state using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdatePlayerReactionState(float deltaTime)
        {
            Player.Animation.Update(deltaTime);
            Player.UpdatePhysics(deltaTime);
            if (Player.JustLanded)
            {
                Effects.EmitDust(Player.X, Player.Y, 1.3f);
                EnqueueSound("sfx_fall", 0.65f);
            }

            if (Player.State == FighterState.Falling && Player.Z <= 0f)
            {
                Player.EnterReaction(FighterState.Recovering, 0.35f, AnimationId.GetUp);
                EnqueueSound("sfx_getup", 0.55f);
                Effects.EmitDust(Player.X, Player.Y, 1.1f);
            }
        }

        /// <summary>
        /// Updates the player attack using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        /// <param name="input">The input</param>
        private void UpdatePlayerAttack(float deltaTime, PlayerInput input)
        {
            Player.Animation.Update(deltaTime);
            DrainPlayerAnimationEvents();

            if (Player.Z > 0f || Player.VelocityZ > 0f)
            {
                Player.UpdatePhysics(deltaTime);
                if (Player.JustLanded)
                {
                    Effects.EmitDust(Player.X, Player.Y, 1.2f);
                    EnqueueSound("sfx_fall", 0.5f);
                    if (Player.CurrentAttack != null && Player.CurrentAttack.Id == AttackId.PlayerJumpAttack)
                    {
                        Player.CancelAttack();
                        Player.State = FighterState.Neutral;
                        Player.PlayAnimation(AnimationId.Idle, true);
                        return;
                    }
                }
            }
            else
            {
                Player.UpdatePhysics(deltaTime);
            }

            if (Player.CurrentAttack == null)
            {
                return;
            }

            AttackId id = Player.CurrentAttack.Id;
            bool chainWindowOpen = false;
            if (id == AttackId.PlayerLight1 || id == AttackId.PlayerLight2)
            {
                chainWindowOpen = Player.Animation.Frame >= 2;
            }
            else if (id == AttackId.PlayerLight3)
            {
                chainWindowOpen = Player.Animation.Frame >= 4;
            }
            else if (id == AttackId.PlayerHeavy || id == AttackId.PlayerUppercut)
            {
                chainWindowOpen = Player.Animation.Frame >= Player.CurrentAttack.ActiveEndFrame;
            }

            if (chainWindowOpen)
            {
                if (id == AttackId.PlayerLight3 && Player.HeavyBuffered)
                {
                    Player.HeavyBuffered = false;
                    Player.BufferTimer = 0f;
                    if (TryStartPlayerAttack(AttackId.PlayerHeavy))
                    {
                        return;
                    }
                }

                if ((id == AttackId.PlayerLight1 || id == AttackId.PlayerLight2) && Player.LightBuffered)
                {
                    Player.LightBuffered = false;
                    Player.BufferTimer = 0f;
                    AttackId next = Player.ChainStep == 1 ? AttackId.PlayerLight2 : AttackId.PlayerLight3;
                    if (TryStartPlayerAttack(next))
                    {
                        return;
                    }
                }
            }

            if (!Player.Animation.Finished)
            {
                return;
            }

            if (Player.LightBuffered && id != AttackId.PlayerLight3)
            {
                Player.LightBuffered = false;
                Player.BufferTimer = 0f;
                AttackId next = Player.ChainStep == 1 ? AttackId.PlayerLight2 : Player.ChainStep == 2 ? AttackId.PlayerLight3 : AttackId.PlayerLight1;
                if (TryStartPlayerAttack(next))
                {
                    return;
                }
            }

            if (Player.HeavyBuffered)
            {
                Player.HeavyBuffered = false;
                Player.BufferTimer = 0f;
                if (TryStartPlayerAttack(AttackId.PlayerHeavy))
                {
                    return;
                }
            }

            Player.CancelAttack();
            Player.State = FighterState.Neutral;
            Player.PlayAnimation(AnimationId.Idle, true);
        }

        /// <summary>
        /// Updates the player dash using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdatePlayerDash(float deltaTime)
        {
            Player.Animation.Update(deltaTime);
            DrainPlayerAnimationEvents();
            Player.UpdatePhysics(deltaTime);
            if (Player.LightBuffered || Player.HeavyBuffered)
            {
                Player.LightBuffered = false;
                Player.HeavyBuffered = false;
                Player.BufferTimer = 0f;
                AttackId dashAttack = AttackId.PlayerDashAttack;
                AttackDefinition attack = AttackCatalog.Get(dashAttack);
                Player.BeginAttack(attack);
                Player.LastAttack = dashAttack;
                Player.VelocityX = Player.Facing * 380f;
                Player.ChainStep = 0;
                Player.ChainWindow = 0f;
                return;
            }

            if (Player.Animation.Finished)
            {
                Player.State = FighterState.Neutral;
                Player.PlayAnimation(AnimationId.Idle, true);
            }
        }

        /// <summary>
        /// Updates the player jump using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        /// <param name="input">The input</param>
        private void UpdatePlayerJump(float deltaTime, PlayerInput input)
        {
            if (Player.State != FighterState.Falling)
            {
                Player.State = FighterState.Jumping;
            }

            float mx = input.MoveX;
            if (Math.Abs(mx) > 0.01f)
            {
                Player.X += mx * Player.Speed * 0.75f * deltaTime;
                Player.Facing = mx > 0f ? 1 : -1;
            }

            if (input.LightPressed || input.HeavyPressed)
            {
                AttackDefinition jumpAttack = AttackCatalog.Get(AttackId.PlayerJumpAttack);
                Player.BeginAttack(jumpAttack);
                Player.LastAttack = AttackId.PlayerJumpAttack;
                Player.ChainStep = 0;
                Player.ChainWindow = 0f;
                Player.Animation.Update(deltaTime);
                DrainPlayerAnimationEvents();
                Player.UpdatePhysics(deltaTime);
                return;
            }

            if (Player.State == FighterState.Jumping)
            {
                Player.PlayAnimation(AnimationId.Jump);
            }
            else
            {
                Player.PlayAnimation(AnimationId.Fall);
            }

            Player.Animation.Update(deltaTime);
            Player.UpdatePhysics(deltaTime);
            if (Player.JustLanded || (Player.Z <= 0f && Player.VelocityZ <= 0f && !Player.Animation.Finished))
            {
                if (Player.Z <= 0f)
                {
                    Player.State = FighterState.Neutral;
                    Player.VelocityZ = 0f;
                    Effects.EmitDust(Player.X, Player.Y, 1.4f);
                    EnqueueSound("sfx_fall", 0.55f);
                    Player.PlayAnimation(AnimationId.Idle, true);
                }
            }
        }

        /// <summary>
        /// Tries the start dash using the specified input
        /// </summary>
        /// <param name="input">The input</param>
        /// <returns>The bool</returns>
        private bool TryStartDash(PlayerInput input)
        {
            if (Player.DashCooldown > 0f)
            {
                return false;
            }

            if (Player.Energy < 12f)
            {
                Effects.AddFloatingText(Player.X, Player.Y, 150f, "NO ENERGY", new Color(140, 190, 255, 255), 0.9f, 0.5f);
                return false;
            }

            Player.Energy -= 12f;
            Player.DashCooldown = 0.62f;
            float direction = Math.Abs(input.MoveX) > 0.1f ? Math.Sign(input.MoveX) : Player.Facing;
            if (direction == 0f)
            {
                direction = 1f;
            }

            Player.Facing = direction > 0f ? 1 : -1;
            Player.DashDirection = direction;
            Player.VelocityX = direction * 620f;
            Player.VelocityY = 0f;
            Player.State = FighterState.Dashing;
            Player.IsBlocking = false;
            Player.CancelAttack();
            Player.PlayAnimation(AnimationId.Dash, true);
            EnqueueSound("sfx_dash", 0.75f);
            Effects.EmitDashTrail(Player.X, Player.Y, Player.Facing, new Color(90, 230, 255, 255));
            return true;
        }

        /// <summary>
        /// Tries the start jump
        /// </summary>
        /// <returns>The bool</returns>
        private bool TryStartJump()
        {
            if (Player.Z > 0f || Player.State == FighterState.Dashing)
            {
                return false;
            }

            Player.State = FighterState.Jumping;
            Player.Z = 1f;
            Player.VelocityZ = 485f;
            Player.PlayAnimation(AnimationId.Jump, true);
            Effects.EmitDust(Player.X, Player.Y, 0.9f);
            EnqueueSound("sfx_jump", 0.65f);
            return true;
        }

        /// <summary>
        /// Tries the start player attack using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The bool</returns>
        private bool TryStartPlayerAttack(AttackId id)
        {
            AttackDefinition attack = AttackCatalog.Get(id);
            if (Player.Energy < attack.EnergyCost)
            {
                Effects.AddFloatingText(Player.X, Player.Y, 150f, "NO ENERGY", new Color(140, 190, 255, 255), 0.9f, 0.5f);
                return false;
            }

            FaceNearestEnemy(170f);
            Player.Energy = Math.Max(0f, Player.Energy - attack.EnergyCost);
            Player.IsBlocking = false;
            Player.LightBuffered = false;
            Player.HeavyBuffered = false;
            Player.BufferTimer = 0f;
            Player.LastAttack = id;
            if (id == AttackId.PlayerLight1)
            {
                Player.ChainStep = 1;
                Player.ChainWindow = 0.7f;
            }
            else if (id == AttackId.PlayerLight2)
            {
                Player.ChainStep = 2;
                Player.ChainWindow = 0.7f;
            }
            else if (id == AttackId.PlayerLight3)
            {
                Player.ChainStep = 3;
                Player.ChainWindow = 0.75f;
            }
            else
            {
                Player.ChainStep = 0;
                Player.ChainWindow = 0f;
            }

            if (!Player.BeginAttack(attack))
            {
                return false;
            }

            DrainPlayerAnimationEvents();
            return true;
        }

        /// <summary>
        /// Faces the nearest enemy using the specified max distance
        /// </summary>
        /// <param name="maxDistance">The max distance</param>
        private void FaceNearestEnemy(float maxDistance)
        {
            Enemy nearest = Coordinator.FindNearestEnemy(Player.X, Player.Y, maxDistance);
            if (nearest != null)
            {
                Player.Facing = nearest.X >= Player.X ? 1 : -1;
            }
        }

        /// <summary>
        /// Drains the player animation events
        /// </summary>
        private void DrainPlayerAnimationEvents()
        {
            List<string> events = Player.Animation.DrainEvents();
            for (int i = 0; i < events.Count; i++)
            {
                HandlePlayerAnimationEvent(events[i]);
            }
        }

        /// <summary>
        /// Handles the player animation event using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        private void HandlePlayerAnimationEvent(string name)
        {
            switch (name)
            {
                case "HitboxOn":
                    Player.SetHitboxActive(true);
                    break;
                case "HitboxOff":
                    Player.SetHitboxActive(false);
                    break;
                case "Lunge":
                    if (Player.CurrentAttack != null)
                    {
                        float impulse = Player.CurrentAttack.Id == AttackId.PlayerHeavy ? 300f :
                            Player.CurrentAttack.Id == AttackId.PlayerDashAttack ? 340f :
                            Player.CurrentAttack.Id == AttackId.PlayerLight3 ? 220f : 150f;
                        Player.VelocityX = Player.Facing * impulse;
                    }

                    break;
                case "InvulnOn":
                    _dashInvulnerable = true;
                    Player.InvulnerableTimer = Math.Max(Player.InvulnerableTimer, 0.22f);
                    break;
                case "InvulnOff":
                    if (_dashInvulnerable && Player.InvulnerableTimer <= 0.23f)
                    {
                        Player.InvulnerableTimer = 0f;
                    }

                    _dashInvulnerable = false;
                    break;
                case "DashTrail":
                    Effects.EmitDashTrail(Player.X, Player.Y, Player.Facing, new Color(90, 230, 255, 255));
                    break;
                case "Footstep":
                    Effects.EmitDust(Player.X, Player.Y, 0.45f);
                    break;
                case "Swing":
                    if (Player.CurrentAttack != null)
                    {
                        EnqueueSound(Player.CurrentAttack.SwingSound, 0.35f);
                    }

                    break;
            }
        }

        /// <summary>
        /// Handles the player interact
        /// </summary>
        private void HandlePlayerInteract()
        {
            if (Player.HeldProp != null)
            {
                ReleaseHeldProp(true);
                return;
            }

            Prop nearest = null;
            float best = 78f * 78f;
            for (int i = 0; i < _props.Count; i++)
            {
                Prop prop = _props[i];
                if (!prop.Alive || prop.Held || prop.Thrown)
                {
                    continue;
                }

                float dx = prop.X - Player.X;
                float dy = prop.Y - Player.Y;
                float distance = dx * dx + dy * dy;
                if (distance <= best)
                {
                    best = distance;
                    nearest = prop;
                }
            }

            if (nearest != null)
            {
                nearest.Held = true;
                nearest.Z = 92f;
                Player.HeldProp = nearest;
                EnqueueSound("sfx_pickup", 0.55f);
                Effects.AddFloatingText(Player.X, Player.Y, 160f, "PICK UP!", new Color(180, 250, 255, 255), 0.9f, 0.55f);
            }
        }

        /// <summary>
        /// Releases the held prop using the specified throw it
        /// </summary>
        /// <param name="throwIt">The throw it</param>
        private void ReleaseHeldProp(bool throwIt)
        {
            Prop prop = Player.HeldProp;
            if (prop == null)
            {
                return;
            }

            Player.HeldProp = null;
            if (prop.Held && prop.Alive)
            {
                if (throwIt)
                {
                    float depthVelocity = 0f;
                    Enemy target = Coordinator.FindNearestEnemy(Player.X, Player.Y, 520f);
                    if (target != null && Player.Facing * (target.X - Player.X) > 0f)
                    {
                        float travelTime = Math.Max(0.08f, Math.Abs(target.X - Player.X) / 720f);
                        depthVelocity = BeatGeometry.Clamp((target.Y - prop.Y) / travelTime, -280f, 280f);
                    }

                    prop.Launch(Player.Facing, 720f, depthVelocity);
                    Player.ThrowStarted = true;
                    EnqueueSound("sfx_throw", 0.75f);
                    Effects.EmitDust(Player.X, Player.Y, 0.7f);
                }
                else
                {
                    prop.Held = false;
                    prop.Z = 0f;
                }
            }
            else
            {
                prop.Held = false;
                prop.Z = 0f;
            }
        }

        /// <summary>
        /// Updates the grab state using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateGrabState(float deltaTime)
        {
            if (Player.State != FighterState.Grabbed)
            {
                return;
            }

            Player.GrabTimer -= deltaTime;
            bool grabberGone = Player.GrabbedBy == null || !Player.GrabbedBy.IsAlive;
            if (Player.GrabTimer > 0f && !grabberGone)
            {
                return;
            }

            Enemy grappler = Player.GrabbedBy as Enemy;
            Player.GrabbedBy = null;
            Player.State = FighterState.Neutral;
            Player.IsBlocking = false;
            if (grappler != null)
            {
                grappler.IsGrabbing = false;
                grappler.EnterNeutral();
                grappler.RetreatTimer = 0.8f;
                grappler.AttackCooldown = 1.1f;
                grappler.AiState = EnemyAiState.Retreat;
            }

            if (!grabberGone)
            {
                ApplyPlayerHit(10, KnockbackType.Medium, 260f, 0f, grappler != null && Player.X >= grappler.X ? 1 : -1, false, "GRAPPLED!");
            }
        }
    }
}
