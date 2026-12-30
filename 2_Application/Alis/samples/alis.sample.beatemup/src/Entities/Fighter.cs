// --------------------------------------------------------------------------
//  File:Fighter.cs
//  Alis: NEON RAMPAGE - shared combatant state, stats, hurtbox and physics
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Shapes.Rectangle;

namespace Alis.Sample.BeatEmUp
{
    /// <summary>
    ///     Base class for every combatant. Owns health, energy, state, animation controller,
    ///     hurtbox/body collider data, invulnerability and knockback physics.
    /// </summary>
    public abstract class Fighter
    {
        /// <summary>
        /// The next id
        /// </summary>
        private static int _nextId = 1;

        /// <summary>Initializes common defaults.</summary>
        protected Fighter()
        {
            Id = _nextId++;
        }

        /// <summary>Gets the unique runtime identifier.</summary>
        public int Id { get; }

        /// <summary>Gets or sets the display name.</summary>
        public string Name { get; set; } = "Fighter";

        /// <summary>Gets or sets feet X in world space.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets feet Y (depth) in world space.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets height above the floor (positive is up).</summary>
        public float Z { get; set; }

        /// <summary>Gets or sets horizontal velocity in pixels per second.</summary>
        public float VelocityX { get; set; }

        /// <summary>Gets or sets depth velocity in pixels per second.</summary>
        public float VelocityY { get; set; }

        /// <summary>Gets or sets vertical velocity in pixels per second (positive is up).</summary>
        public float VelocityZ { get; set; }

        /// <summary>Gets or sets facing direction (+1 right, -1 left).</summary>
        public int Facing { get; set; } = 1;

        /// <summary>Gets or sets whether this fighter is controlled by the player.</summary>
        public bool IsPlayer { get; set; }

        /// <summary>Gets or sets the combat state.</summary>
        public FighterState State { get; set; } = FighterState.Neutral;

        /// <summary>Gets or sets current health.</summary>
        public float Health { get; set; } = 100f;

        /// <summary>Gets or sets maximum health.</summary>
        public float MaxHealth { get; set; } = 100f;

        /// <summary>Gets or sets current energy (player) or unused resource.</summary>
        public float Energy { get; set; } = 100f;

        /// <summary>Gets or sets maximum energy.</summary>
        public float MaxEnergy { get; set; } = 100f;

        /// <summary>Gets or sets strength used in damage calculation.</summary>
        public float Strength { get; set; } = 10f;

        /// <summary>Gets or sets flat defense reducing incoming damage.</summary>
        public float Defense { get; set; }

        /// <summary>Gets or sets horizontal movement speed in pixels per second.</summary>
        public float Speed { get; set; } = 220f;

        /// <summary>Gets or sets depth movement speed in pixels per second.</summary>
        public float DepthSpeed { get; set; } = 150f;

        /// <summary>Gets or sets knockback resistance multiplier (0..1).</summary>
        public float KnockbackResistance { get; set; } = 1f;

        /// <summary>Gets or sets hurtbox width.</summary>
        public float HurtboxWidth { get; set; } = 46f;

        /// <summary>Gets or sets hurtbox height.</summary>
        public float HurtboxHeight { get; set; } = 120f;

        /// <summary>Gets or sets body collider radius used for separation.</summary>
        public float BodyRadius { get; set; } = 24f;

        /// <summary>Gets or sets remaining invulnerability seconds.</summary>
        public float InvulnerableTimer { get; set; }

        /// <summary>Gets or sets remaining hit flash seconds.</summary>
        public float HitFlashTimer { get; set; }

        /// <summary>Gets or sets remaining timed state seconds.</summary>
        public float StateTimer { get; set; }

        /// <summary>Gets or sets remaining stun seconds.</summary>
        public float StunTimer { get; set; }

        /// <summary>Gets or sets whether the fighter is holding block.</summary>
        public bool IsBlocking { get; set; }

        /// <summary>Gets or sets whether an attack hitbox is currently active (driven by frame events).</summary>
        public bool HitboxActive { get; set; }

        /// <summary>Gets or sets the active attack definition.</summary>
        public AttackDefinition CurrentAttack { get; set; }

        /// <summary>Gets the set of enemy target ids already hit by the current attack instance.</summary>
        public HashSet<int> AttackHitTargets { get; } = new HashSet<int>();

        /// <summary>Gets the set of prop ids already hit by the current attack instance.</summary>
        public HashSet<int> AttackHitProps { get; } = new HashSet<int>();

        /// <summary>Gets the animation controller.</summary>
        public AnimationController Animation { get; } = new AnimationController();

        /// <summary>Gets or sets the animation set assigned to this fighter.</summary>
        public FighterAnimationSet Animations { get; set; }

        /// <summary>Gets or sets whether the fighter currently has super armor during a windup.</summary>
        public bool SuperArmor { get; set; }

        /// <summary>Gets or sets whether the fighter just landed during the last physics step.</summary>
        public bool JustLanded { get; set; }

        /// <summary>Gets whether the fighter is the boss archetype.</summary>
        public virtual bool IsBoss => false;

        /// <summary>Gets whether the fighter is alive.</summary>
        public bool IsAlive => State != FighterState.Dead && Health > 0f;

        /// <summary>Gets health as a normalized ratio.</summary>
        public float HealthRatio => MaxHealth <= 0f ? 0f : Math.Max(0f, Math.Min(1f, Health / MaxHealth));

        /// <summary>Gets whether the fighter is currently invulnerable.</summary>
        public bool IsInvulnerable => InvulnerableTimer > 0f || State == FighterState.Dead;

        /// <summary>Gets whether the fighter is in an action state that should ignore movement input.</summary>
        public bool IsActionLocked
        {
            get
            {
                return State == FighterState.Attacking || State == FighterState.Hurt ||
                       State == FighterState.Stunned || State == FighterState.Knockback ||
                       State == FighterState.Airborne || State == FighterState.Falling ||
                       State == FighterState.Recovering || State == FighterState.Grabbed ||
                       State == FighterState.Dead || State == FighterState.Dashing;
            }
        }

        /// <summary>Gets the world-space hurtbox rectangle including vertical height.</summary>
        public RectangleF Hurtbox => new RectangleF(X - HurtboxWidth * 0.5f, Y - HurtboxHeight - Z,
            HurtboxWidth, HurtboxHeight);

        /// <summary>Gets the world-space hitbox of the current attack, or an empty rectangle.</summary>
        public RectangleF ActiveHitbox
        {
            get
            {
                if (!HitboxActive || CurrentAttack == null)
                {
                    return new RectangleF(0f, 0f, 0f, 0f);
                }

                return CurrentAttack.GetHitbox(X, Y, Z, Facing);
            }
        }

        /// <summary>Gets the hurt animation for this fighter type.</summary>
        public AnimationId HurtAnimation => IsPlayer ? AnimationId.Hurt : IsBoss ? AnimationId.BossHurt : AnimationId.EnemyHurt;

        /// <summary>Gets the knockback animation for this fighter type.</summary>
        public AnimationId KnockbackAnimation => IsPlayer ? AnimationId.Knockback : IsBoss ? AnimationId.BossKnockback : AnimationId.EnemyKnockback;

        /// <summary>Gets the fall animation for this fighter type.</summary>
        public AnimationId FallAnimation => IsPlayer ? AnimationId.Fall : IsBoss ? AnimationId.BossKnockback : AnimationId.EnemyFall;

        /// <summary>Gets the get-up animation for this fighter type.</summary>
        public AnimationId GetUpAnimation => IsPlayer ? AnimationId.GetUp : AnimationId.EnemyGetUp;

        /// <summary>Gets the base idle animation for this fighter type.</summary>
        public AnimationId IdleAnimation => IsPlayer ? AnimationId.Idle : IsBoss ? AnimationId.BossIdle : AnimationId.EnemyIdle;

        /// <summary>Gets the base walk animation for this fighter type.</summary>
        public AnimationId WalkAnimation => IsPlayer ? AnimationId.Walk : IsBoss ? AnimationId.BossWalk : AnimationId.EnemyWalk;

        /// <summary>Gets center X of the body collider.</summary>
        public float BodyX => X;

        /// <summary>Gets center Y of the body collider in the depth plane.</summary>
        public float BodyY => Y;

        /// <summary>Gets the body collider radius.</summary>
        public float BodyR => BodyRadius;

        /// <summary>Plays an animation clip respecting priorities.</summary>
        /// <param name="id">Animation identifier.</param>
        /// <param name="force">True to bypass priority.</param>
        /// <returns>True when the clip is current.</returns>
        public bool PlayAnimation(AnimationId id, bool force = false)
        {
            if (Animations == null || !Animations.Has(id))
            {
                return false;
            }

            return Animation.Play(Animations.Get(id), force);
        }

        /// <summary>Begins an attack: configures state, clears hit targets and starts the attack clip.</summary>
        /// <param name="attack">Attack definition.</param>
        /// <returns>True when the attack animation started.</returns>
        public bool BeginAttack(AttackDefinition attack)
        {
            if (attack == null || !IsAlive)
            {
                return false;
            }

            CurrentAttack = attack;
            HitboxActive = false;
            AttackHitTargets.Clear();
            AttackHitProps.Clear();
            State = FighterState.Attacking;
            IsBlocking = false;
            if (!PlayAnimation(attack.Animation, true))
            {
                return false;
            }

            return true;
        }

        /// <summary>Handles an animation event that toggles the active hitbox.</summary>
        /// <param name="active">True to open the hitbox and reset targets; false to close it.</param>
        public void SetHitboxActive(bool active)
        {
            HitboxActive = active;
            if (active)
            {
                AttackHitTargets.Clear();
                AttackHitProps.Clear();
            }
        }

        /// <summary>Cancels any active attack without changing state.</summary>
        public void CancelAttack()
        {
            HitboxActive = false;
            CurrentAttack = null;
            AttackHitTargets.Clear();
            AttackHitProps.Clear();
        }

        /// <summary>
        ///     Applies damage, block reduction, hit flash and the appropriate reaction state
        ///     (hurt, stun, knockback or launch). Does not emit particles or sounds.
        /// </summary>
        /// <param name="rawDamage">Raw damage before defense/block.</param>
        /// <param name="knockback">Knockback class.</param>
        /// <param name="force">Horizontal knockback impulse.</param>
        /// <param name="launchForce">Vertical launch impulse.</param>
        /// <param name="attackerFacing">Attacker facing direction used to push the defender.</param>
        /// <param name="isGrab">True when the hit is a grab (bypasses block).</param>
        /// <returns>Damage outcome summary.</returns>
        public DamageOutcome ReceiveDamage(int rawDamage, KnockbackType knockback, float force, float launchForce,
            int attackerFacing, bool isGrab)
        {
            DamageOutcome outcome = new DamageOutcome();
            if (!IsAlive || IsInvulnerable)
            {
                return outcome;
            }

            float damage = Math.Max(1f, rawDamage - Defense * 0.5f);
            bool blocking = IsBlocking && !isGrab && State == FighterState.Blocking;
            if (blocking)
            {
                damage = Math.Max(1f, (float) Math.Ceiling(damage * 0.2f));
                outcome.Blocked = true;
                if (knockback == KnockbackType.Heavy)
                {
                    knockback = KnockbackType.Medium;
                    force *= 0.65f;
                }
                else
                {
                    knockback = KnockbackType.Light;
                    force *= 0.5f;
                }
            }

            int finalDamage = Math.Max(1, (int) Math.Round(damage));
            Health -= finalDamage;
            outcome.Damage = finalDamage;
            HitFlashTimer = 0.18f;

            if (Health <= 0f)
            {
                Health = 0f;
                outcome.Killed = true;
                EnterDeath();
                return outcome;
            }

            if (!blocking && SuperArmor && knockback != KnockbackType.Launch)
            {
                return outcome;
            }

            int direction = attackerFacing >= 0 ? 1 : -1;
            if (blocking && knockback != KnockbackType.Heavy && knockback != KnockbackType.Launch)
            {
                VelocityX = direction * force * 0.5f;
                return outcome;
            }

            ApplyKnockback(knockback, direction, force, launchForce, out bool knockedDown, out bool launched);
            outcome.KnockedDown = knockedDown;
            outcome.Launched = launched;
            return outcome;
        }

        /// <summary>Applies a knockback response scaled by resistance.</summary>
        /// <param name="type">Knockback class.</param>
        /// <param name="direction">+1 or -1 horizontal direction.</param>
        /// <param name="force">Horizontal impulse.</param>
        /// <param name="launchForce">Vertical impulse.</param>
        /// <param name="knockedDown">Receives whether the target was knocked down.</param>
        /// <param name="launched">Receives whether the target was launched.</param>
        public void ApplyKnockback(KnockbackType type, int direction, float force, float launchForce,
            out bool knockedDown, out bool launched)
        {
            knockedDown = false;
            launched = false;
            CancelAttack();
            IsBlocking = false;
            float resistance = Math.Max(0f, Math.Min(1f, KnockbackResistance));
            float scaledForce = force * resistance;

            switch (type)
            {
                case KnockbackType.None:
                    break;
                case KnockbackType.Light:
                    VelocityX = direction * scaledForce;
                    if (State != FighterState.Airborne && State != FighterState.Knockback)
                    {
                        EnterReaction(FighterState.Hurt, 0.22f, HurtAnimation);
                    }

                    break;
                case KnockbackType.Medium:
                    VelocityX = direction * scaledForce;
                    if (State != FighterState.Airborne && State != FighterState.Knockback)
                    {
                        EnterReaction(FighterState.Stunned, 0.38f, HurtAnimation);
                    }

                    break;
                case KnockbackType.Heavy:
                    VelocityX = direction * scaledForce;
                    if (resistance <= 0.5f)
                    {
                        EnterReaction(FighterState.Stunned, 0.45f, HurtAnimation);
                    }
                    else
                    {
                        knockedDown = true;
                        EnterReaction(FighterState.Knockback, 0.42f, KnockbackAnimation);
                    }

                    break;
                case KnockbackType.Launch:
                    if (resistance <= 0.35f)
                    {
                        VelocityX = direction * scaledForce;
                        EnterReaction(FighterState.Stunned, 0.45f, HurtAnimation);
                    }
                    else
                    {
                        launched = true;
                        knockedDown = true;
                        VelocityX = direction * scaledForce;
                        VelocityZ = launchForce * Math.Max(0.45f, resistance);
                        if (Z <= 0f)
                        {
                            Z = 1f;
                        }

                        State = FighterState.Airborne;
                        StateTimer = 0f;
                        IsBlocking = false;
                        PlayAnimation(FallAnimation, true);
                    }

                    break;
            }
        }

        /// <summary>Enters a short timed reaction state.</summary>
        /// <param name="state">Reaction state.</param>
        /// <param name="duration">Duration in seconds.</param>
        /// <param name="clip">Animation to play.</param>
        public void EnterReaction(FighterState state, float duration, AnimationId clip)
        {
            CancelAttack();
            IsBlocking = false;
            State = state;
            StateTimer = duration;
            StunTimer = state == FighterState.Stunned ? duration : 0f;
            PlayAnimation(clip, true);
        }

        /// <summary>Transitions to the dead state with absolute animation priority.</summary>
        public void EnterDeath()
        {
            CancelAttack();
            IsBlocking = false;
            State = FighterState.Dead;
            StateTimer = 0f;
            VelocityX = 0f;
            VelocityY = 0f;
            VelocityZ = 0f;
            if (IsPlayer)
            {
                PlayAnimation(AnimationId.Death, true);
            }
            else
            {
                PlayAnimation(IsBoss ? AnimationId.BossDead : AnimationId.EnemyDead, true);
            }
        }

        /// <summary>Returns to neutral state and idle animation.</summary>
        public void EnterNeutral()
        {
            CancelAttack();
            IsBlocking = false;
            State = FighterState.Neutral;
            StateTimer = 0f;
            StunTimer = 0f;
            if (IsAlive)
            {
                PlayAnimation(IdleAnimation);
            }
        }

        /// <summary>
        ///     Advances invulnerability, flash, vertical physics and reaction timers. The caller
        ///     is responsible for clipping X/Y to stage and arena bounds.
        /// </summary>
        /// <param name="deltaTime">Frame seconds.</param>
        public void UpdatePhysics(float deltaTime)
        {
            JustLanded = false;
            if (InvulnerableTimer > 0f)
            {
                InvulnerableTimer = Math.Max(0f, InvulnerableTimer - deltaTime);
            }

            if (HitFlashTimer > 0f)
            {
                HitFlashTimer = Math.Max(0f, HitFlashTimer - deltaTime);
            }

            if (StateTimer > 0f)
            {
                StateTimer -= deltaTime;
            }

            if (Z > 0f || VelocityZ > 0f || State == FighterState.Airborne || State == FighterState.Falling)
            {
                VelocityZ -= BeatConfig.Gravity * deltaTime;
                Z += VelocityZ * deltaTime;
                if (Z <= 0f)
                {
                    Z = 0f;
                    VelocityZ = 0f;
                    JustLanded = true;
                    if (IsAlive)
                    {
                        if (State == FighterState.Airborne || State == FighterState.Falling)
                        {
                            if (KnockbackResistance <= 0.5f)
                            {
                                EnterReaction(FighterState.Recovering, 0.4f, GetUpAnimation);
                            }
                            else
                            {
                                State = FighterState.Falling;
                                StateTimer = 0.25f;
                                PlayAnimation(FallAnimation, true);
                            }
                        }
                    }
                }
                else if (VelocityZ < 0f && State == FighterState.Airborne)
                {
                    State = FighterState.Falling;
                    PlayAnimation(FallAnimation, true);
                }
            }

            if (State == FighterState.Falling && StateTimer <= 0f && Z <= 0f)
            {
                EnterReaction(FighterState.Recovering, 0.28f, GetUpAnimation);
                InvulnerableTimer = Math.Max(InvulnerableTimer, 0.35f);
            }

            if (Math.Abs(VelocityX) > 0.01f)
            {
                X += VelocityX * deltaTime;
                float friction = State == FighterState.Dashing ? 3.5f : State == FighterState.Knockback || State == FighterState.Airborne ? 1.6f : 7f;
                VelocityX -= VelocityX * Math.Min(1f, friction * deltaTime);
                if (Math.Abs(VelocityX) < 4f)
                {
                    VelocityX = 0f;
                }
            }

            if (Math.Abs(VelocityY) > 0.01f)
            {
                Y += VelocityY * deltaTime;
                VelocityY -= VelocityY * Math.Min(1f, 6f * deltaTime);
            }

            if (State == FighterState.Knockback && StateTimer <= 0f)
            {
                State = FighterState.Falling;
                StateTimer = 0.3f;
                PlayAnimation(FallAnimation, true);
            }
            else if ((State == FighterState.Hurt || State == FighterState.Stunned ||
                      State == FighterState.Recovering) && StateTimer <= 0f)
            {
                EnterNeutral();
            }
        }
    }
}
