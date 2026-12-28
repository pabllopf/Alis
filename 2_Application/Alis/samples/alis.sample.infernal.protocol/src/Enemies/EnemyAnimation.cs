// --------------------------------------------------------------------------
//  File: EnemyAnimation.cs
//  Alis: INFERNAL PROTOCOL - state-driven enemy animation sequences
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>Resolves animation state, frame row and timing independently from orientation.</summary>
    public static class EnemyAnimation
    {
        public const int RowIdle = 0;
        public const int RowWalkA = 1;
        public const int RowWalkB = 2;
        public const int RowAttackA = 3;
        public const int RowAttackB = 4;
        public const int RowHit = 5;
        public const int RowStagger = 6;
        public const int RowDeath = 7;

        public static int RowFor(Enemy enemy)
        {
            if (enemy == null) return RowIdle;
            float t = enemy.AnimTime;
            switch (enemy.AnimState)
            {
                case EnemyAnimState.Dying:
                case EnemyAnimState.Dead:
                    return RowDeath;
                case EnemyAnimState.Staggered:
                case EnemyAnimState.Stunned:
                    return RowStagger;
                case EnemyAnimState.Hit:
                    return RowHit;
                case EnemyAnimState.Attack:
                case EnemyAnimState.MeleeAttack:
                case EnemyAnimState.RangedAttack:
                    return ((int)(t * 12f) & 1) == 0 ? RowAttackA : RowAttackB;
                case EnemyAnimState.Burning:
                    return ((int)(t * 8f) & 1) == 0 ? RowWalkA : RowWalkB;
                case EnemyAnimState.Walk:
                    return ((int)(t * 6f) & 1) == 0 ? RowWalkA : RowWalkB;
                case EnemyAnimState.Run:
                    return ((int)(t * 9f) & 1) == 0 ? RowWalkA : RowWalkB;
                default:
                    return RowIdle;
            }
        }

        public static EnemyAnimState ResolveState(Enemy enemy)
        {
            if (enemy == null) return EnemyAnimState.Idle;
            if (enemy.State == EnemyAIState.Dying) return EnemyAnimState.Dying;
            if (enemy.State == EnemyAIState.Dead) return EnemyAnimState.Dead;
            if (enemy.State == EnemyAIState.Staggered) return EnemyAnimState.Staggered;
            if (enemy.State == EnemyAIState.Stunned) return EnemyAnimState.Stunned;
            if (enemy.HitStun > 0f || enemy.HitFlash > 0.55f) return EnemyAnimState.Hit;
            if (enemy.BurnTimer > 0f) return EnemyAnimState.Burning;
            if (enemy.State == EnemyAIState.Attack) return EnemyAnimState.MeleeAttack;
            if (enemy.State == EnemyAIState.RangedAttack) return EnemyAnimState.RangedAttack;
            if (enemy.State == EnemyAIState.Dodge || enemy.State == EnemyAIState.Chase || enemy.State == EnemyAIState.Approach)
            {
                return enemy.Stats != null && enemy.Stats.Speed > 3.2f ? EnemyAnimState.Run : EnemyAnimState.Walk;
            }
            if (enemy.State == EnemyAIState.Patrol) return EnemyAnimState.Walk;
            return EnemyAnimState.Idle;
        }

        public static void Update(Enemy enemy, float dt)
        {
            if (enemy == null) return;
            enemy.AnimTime += dt;
            enemy.AnimState = ResolveState(enemy);
        }
    }
}
