// --------------------------------------------------------------------------
//  File: Enemy.cs
//  Alis: INFERNAL PROTOCOL - enemy runtime state, boss state and animation data
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The enemy class
    /// </summary>
    public sealed class Enemy
    {
        /// <summary>
        /// The runtime id
        /// </summary>
        public int RuntimeId;
        /// <summary>
        /// The kind
        /// </summary>
        public EnemyKind Kind;
        /// <summary>
        /// The boss kind
        /// </summary>
        public BossKind BossKind;
        /// <summary>
        /// The is boss
        /// </summary>
        public bool IsBoss;
        /// <summary>
        /// The stats
        /// </summary>
        public EnemyStats Stats;
        /// <summary>
        /// The boss stats
        /// </summary>
        public BossStats BossStats;
        /// <summary>
        /// Gets the value of the name
        /// </summary>
        public string Name => IsBoss ? BossStats.Name : Stats.Name;
        /// <summary>
        /// Gets the value of the sheet
        /// </summary>
        public string Sheet => IsBoss ? BossStats.Sheet : Stats.Sheet;
        /// <summary>
        /// The position
        /// </summary>
        public Vec2 Position;
        /// <summary>
        /// The 
        /// </summary>
        public float Z;
        /// <summary>
        /// The facing
        /// </summary>
        public float Facing;
        /// <summary>
        /// The radius
        /// </summary>
        public float Radius;
        /// <summary>
        /// The width
        /// </summary>
        public float Width;
        /// <summary>
        /// The height
        /// </summary>
        public float Height;
        /// <summary>
        /// The health
        /// </summary>
        public float Health;
        /// <summary>
        /// The max health
        /// </summary>
        public float MaxHealth;
        /// <summary>
        /// The idle
        /// </summary>
        public EnemyAIState State = EnemyAIState.Idle;
        /// <summary>
        /// The idle
        /// </summary>
        public EnemyAnimState AnimState = EnemyAnimState.Idle;
        /// <summary>
        /// The state time
        /// </summary>
        public float StateTime;
        /// <summary>
        /// The anim time
        /// </summary>
        public float AnimTime;
        /// <summary>
        /// The attack cooldown
        /// </summary>
        public float AttackCooldown;
        /// <summary>
        /// The attack windup
        /// </summary>
        public float AttackWindup;
        /// <summary>
        /// The attack pending
        /// </summary>
        public bool AttackPending;
        /// <summary>
        /// The attack slot held
        /// </summary>
        public bool AttackSlotHeld;
        /// <summary>
        /// The attack slot requested ranged
        /// </summary>
        public bool AttackSlotRequestedRanged;
        /// <summary>
        /// The stagger timer
        /// </summary>
        public float StaggerTimer;
        /// <summary>
        /// The stagger cooldown
        /// </summary>
        public float StaggerCooldown;
        /// <summary>
        /// The stun timer
        /// </summary>
        public float StunTimer;
        /// <summary>
        /// The burn timer
        /// </summary>
        public float BurnTimer;
        /// <summary>
        /// The burn tick
        /// </summary>
        public float BurnTick;
        /// <summary>
        /// The burn armor carry
        /// </summary>
        public float BurnArmorCarry;
        /// <summary>
        /// The hit flash
        /// </summary>
        public float HitFlash;
        /// <summary>
        /// The dodge timer
        /// </summary>
        public float DodgeTimer;
        /// <summary>
        /// The dodge dir
        /// </summary>
        public Vec2 DodgeDir;
        /// <summary>
        /// The repath timer
        /// </summary>
        public float RepathTimer;
        /// <summary>
        /// The grid pos
        /// </summary>
        public List<GridPos> Path = new List<GridPos>();
        /// <summary>
        /// The path index
        /// </summary>
        public int PathIndex;
        /// <summary>
        /// The summon cooldown
        /// </summary>
        public float SummonCooldown;
        /// <summary>
        /// The special cooldown
        /// </summary>
        public float SpecialCooldown;
        /// <summary>
        /// The death timer
        /// </summary>
        public float DeathTimer;
        /// <summary>
        /// The spawn timer
        /// </summary>
        public float SpawnTimer;
        /// <summary>
        /// The age
        /// </summary>
        public float Age;
        /// <summary>
        /// The hit stun
        /// </summary>
        public float HitStun;
        /// <summary>
        /// The score
        /// </summary>
        public int Score;
        /// <summary>
        /// The front
        /// </summary>
        public EnemyOrientation Orientation = EnemyOrientation.Front;
        /// <summary>
        /// The weapon health
        /// </summary>
        public float WeaponHealth;
        /// <summary>
        /// The weapon destroyed
        /// </summary>
        public bool WeaponDestroyed;
        /// <summary>
        /// The shield
        /// </summary>
        public float Shield;
        /// <summary>
        /// The max shield
        /// </summary>
        public float MaxShield;
        /// <summary>
        /// The phase
        /// </summary>
        public int Phase = 1;
        /// <summary>
        /// The phase announced
        /// </summary>
        public bool PhaseAnnounced;
        /// <summary>
        /// The idle wander timer
        /// </summary>
        public float IdleWanderTimer;
        /// <summary>
        /// The idle target
        /// </summary>
        public Vec2 IdleTarget;
        /// <summary>
        /// The active
        /// </summary>
        public bool Active;
        /// <summary>
        /// The was burning
        /// </summary>
        public bool WasBurning;
        /// <summary>
        /// The charge timer
        /// </summary>
        public float ChargeTimer;
        /// <summary>
        /// The charge direction
        /// </summary>
        public Vec2 ChargeDirection;
        /// <summary>
        /// The teleport cooldown
        /// </summary>
        public float TeleportCooldown;
        /// <summary>
        /// The phase banner timer
        /// </summary>
        public float PhaseBannerTimer;
        /// <summary>
        /// The last damage time
        /// </summary>
        public float LastDamageTime;
        /// <summary>
        /// The last rendered orientation
        /// </summary>
        public EnemyOrientation LastRenderedOrientation;
        /// <summary>
        /// The last animation row
        /// </summary>
        public float LastAnimationRow;

        /// <summary>
        /// Gets the value of the is alive
        /// </summary>
        public bool IsAlive => Health > 0f && State != EnemyAIState.Dying && State != EnemyAIState.Dead;
        /// <summary>
        /// Gets the value of the is dying
        /// </summary>
        public bool IsDying => State == EnemyAIState.Dying;
        /// <summary>
        /// Gets the value of the is dead
        /// </summary>
        public bool IsDead => State == EnemyAIState.Dead;
        /// <summary>
        /// Gets the value of the is staggered
        /// </summary>
        public bool IsStaggered => State == EnemyAIState.Staggered;
        /// <summary>
        /// Gets the value of the is stunned
        /// </summary>
        public bool IsStunned => State == EnemyAIState.Stunned;
        /// <summary>
        /// Gets the value of the is ranged
        /// </summary>
        public bool IsRanged => !IsBoss && Stats.Ranged && !(Stats.HasWeapon && WeaponDestroyed);
        /// <summary>
        /// Gets the value of the ignore glory
        /// </summary>
        public bool IgnoreGlory => IsBoss || IsDead || IsDying;
        /// <summary>
        /// Gets the value of the health ratio
        /// </summary>
        public float HealthRatio => MaxHealth > 0f ? GameConfig.Clamp(Health / MaxHealth, 0f, 1f) : 0f;
        /// <summary>
        /// Gets the value of the base z
        /// </summary>
        public float BaseZ => IsBoss ? Z : Z;

        /// <summary>
        /// Collideses the with using the specified point
        /// </summary>
        /// <param name="point">The point</param>
        /// <param name="z">The </param>
        /// <param name="radius">The radius</param>
        /// <returns>The bool</returns>
        public bool CollidesWith(Vec2 point, float z, float radius)
        {
            if (!IsAlive) return false;
            float dx = point.X - Position.X, dy = point.Y - Position.Y;
            float r = Radius + radius;
            if (dx * dx + dy * dy > r * r) return false;
            return z >= Z - 0.25f && z <= Z + Height + 0.25f;
        }

        /// <summary>
        /// Refreshes the orientation using the specified viewer position
        /// </summary>
        /// <param name="viewerPosition">The viewer position</param>
        public void RefreshOrientation(Vec2 viewerPosition)
        {
            Orientation = EnemyOrientationSystem.Compute(Facing, Position, viewerPosition);
        }

        /// <summary>
        /// Begins the stagger using the specified duration
        /// </summary>
        /// <param name="duration">The duration</param>
        public void BeginStagger(float duration)
        {
            State = EnemyAIState.Staggered;
            AnimState = EnemyAnimState.Staggered;
            StaggerTimer = duration;
            StateTime = 0f;
            AttackPending = false;
            AttackWindup = 0f;
            Path.Clear();
            PathIndex = 0;
        }

        /// <summary>
        /// Begins the stun using the specified duration
        /// </summary>
        /// <param name="duration">The duration</param>
        public void BeginStun(float duration)
        {
            State = EnemyAIState.Stunned;
            AnimState = EnemyAnimState.Stunned;
            StunTimer = duration;
            StateTime = 0f;
            AttackPending = false;
        }

        /// <summary>
        /// Begins the dying
        /// </summary>
        public void BeginDying()
        {
            State = EnemyAIState.Dying;
            AnimState = EnemyAnimState.Dying;
            DeathTimer = 0f;
            AttackPending = false;
            Path.Clear();
        }
    }
}
