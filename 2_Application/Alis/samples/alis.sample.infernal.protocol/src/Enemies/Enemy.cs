// --------------------------------------------------------------------------
//  File: Enemy.cs
//  Alis: INFERNAL PROTOCOL - enemy runtime state, boss state and animation data
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.InfernalProtocol
{
    public sealed class Enemy
    {
        public int RuntimeId;
        public EnemyKind Kind;
        public BossKind BossKind;
        public bool IsBoss;
        public EnemyStats Stats;
        public BossStats BossStats;
        public string Name => IsBoss ? BossStats.Name : Stats.Name;
        public string Sheet => IsBoss ? BossStats.Sheet : Stats.Sheet;
        public Vec2 Position;
        public float Z;
        public float Facing;
        public float Radius;
        public float Width;
        public float Height;
        public float Health;
        public float MaxHealth;
        public EnemyAIState State = EnemyAIState.Idle;
        public EnemyAnimState AnimState = EnemyAnimState.Idle;
        public float StateTime;
        public float AnimTime;
        public float AttackCooldown;
        public float AttackWindup;
        public bool AttackPending;
        public bool AttackSlotHeld;
        public bool AttackSlotRequestedRanged;
        public float StaggerTimer;
        public float StaggerCooldown;
        public float StunTimer;
        public float BurnTimer;
        public float BurnTick;
        public float BurnArmorCarry;
        public float HitFlash;
        public float DodgeTimer;
        public Vec2 DodgeDir;
        public float RepathTimer;
        public List<GridPos> Path = new List<GridPos>();
        public int PathIndex;
        public float SummonCooldown;
        public float SpecialCooldown;
        public float DeathTimer;
        public float SpawnTimer;
        public float Age;
        public float HitStun;
        public int Score;
        public EnemyOrientation Orientation = EnemyOrientation.Front;
        public float WeaponHealth;
        public bool WeaponDestroyed;
        public float Shield;
        public float MaxShield;
        public int Phase = 1;
        public bool PhaseAnnounced;
        public float IdleWanderTimer;
        public Vec2 IdleTarget;
        public bool Active;
        public bool WasBurning;
        public float ChargeTimer;
        public Vec2 ChargeDirection;
        public float TeleportCooldown;
        public float PhaseBannerTimer;
        public float LastDamageTime;
        public EnemyOrientation LastRenderedOrientation;
        public float LastAnimationRow;

        public bool IsAlive => Health > 0f && State != EnemyAIState.Dying && State != EnemyAIState.Dead;
        public bool IsDying => State == EnemyAIState.Dying;
        public bool IsDead => State == EnemyAIState.Dead;
        public bool IsStaggered => State == EnemyAIState.Staggered;
        public bool IsStunned => State == EnemyAIState.Stunned;
        public bool IsRanged => !IsBoss && Stats.Ranged && !(Stats.HasWeapon && WeaponDestroyed);
        public bool IgnoreGlory => IsBoss || IsDead || IsDying;
        public float HealthRatio => MaxHealth > 0f ? GameConfig.Clamp(Health / MaxHealth, 0f, 1f) : 0f;
        public float BaseZ => IsBoss ? Z : Z;

        public bool CollidesWith(Vec2 point, float z, float radius)
        {
            if (!IsAlive) return false;
            float dx = point.X - Position.X, dy = point.Y - Position.Y;
            float r = Radius + radius;
            if (dx * dx + dy * dy > r * r) return false;
            return z >= Z - 0.25f && z <= Z + Height + 0.25f;
        }

        public void RefreshOrientation(Vec2 viewerPosition)
        {
            Orientation = EnemyOrientationSystem.Compute(Facing, Position, viewerPosition);
        }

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

        public void BeginStun(float duration)
        {
            State = EnemyAIState.Stunned;
            AnimState = EnemyAnimState.Stunned;
            StunTimer = duration;
            StateTime = 0f;
            AttackPending = false;
        }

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
