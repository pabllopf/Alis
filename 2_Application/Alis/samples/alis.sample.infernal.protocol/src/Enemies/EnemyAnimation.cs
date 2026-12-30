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
        /// <summary>
        /// The row idle
        /// </summary>
        public const int RowIdle = 0;
        /// <summary>
        /// The row walk
        /// </summary>
        public const int RowWalkA = 1;
        /// <summary>
        /// The row walk
        /// </summary>
        public const int RowWalkB = 2;
        /// <summary>
        /// The row attack
        /// </summary>
        public const int RowAttackA = 3;
        /// <summary>
        /// The row attack
        /// </summary>
        public const int RowAttackB = 4;
        /// <summary>
        /// The row hit
        /// </summary>
        public const int RowHit = 5;
        /// <summary>
        /// The row stagger
        /// </summary>
        public const int RowStagger = 6;
        /// <summary>
        /// The row death
        /// </summary>
        public const int RowDeath = 7;

        /// <summary>
        /// Rows the for using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <returns>The int</returns>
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

        /// <summary>
        /// Resolves the state using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <returns>The enemy anim state</returns>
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

        /// <summary>
        /// Updates the enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="dt">The dt</param>
        public static void Update(Enemy enemy, float dt)
        {
            if (enemy == null) return;
            enemy.AnimTime += dt;
            enemy.AnimState = ResolveState(enemy);
        }
    }
}
