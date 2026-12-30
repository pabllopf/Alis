// --------------------------------------------------------------------------
//  File:TargetingSystem.cs
//  Alis: Tower Defense - Last Bastion - tower target selection and lightning chaining
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.TowerDefense
{
    /// <summary>
    ///     Pure targeting helpers shared by all towers. Supports First (closest to finishing the
    ///     route), Last, Closest and Strongest priorities, air-target filtering and lightning chain
    ///     selection.
    /// </summary>
    public static class TargetingSystem
    {
        /// <summary>Selects the best valid target in range for a tower.</summary>
        /// <param name="tower">Tower selecting a target.</param>
        /// <param name="enemies">Candidate enemies.</param>
        /// <returns>Best enemy or null.</returns>
        public static EnemyEntity SelectTarget(TowerEntity tower, IReadOnlyList<EnemyEntity> enemies)
        {
            if (tower == null || enemies == null)
            {
                return null;
            }

            TowerStats stats = tower.Stats;
            float rangeSq = stats.Range * stats.Range;
            EnemyEntity best = null;
            float bestDistanceSq = 0f;
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyEntity enemy = enemies[i];
                if (!IsValidTarget(enemy, stats))
                {
                    continue;
                }

                float dx = enemy.X - tower.WorldX;
                float dy = enemy.Y - tower.WorldY;
                float distSq = dx * dx + dy * dy;
                if (distSq > rangeSq)
                {
                    continue;
                }

                if (best == null)
                {
                    best = enemy;
                    bestDistanceSq = distSq;
                    continue;
                }

                if (IsBetter(enemy, distSq, best, bestDistanceSq, tower.Targeting))
                {
                    best = enemy;
                    bestDistanceSq = distSq;
                }
            }

            return best;
        }

        /// <summary>Checks whether an enemy is alive, in flight rules and within range.</summary>
        /// <param name="enemy">Candidate.</param>
        /// <param name="stats">Tower stats.</param>
        /// <returns>True when valid and in range.</returns>
        public static bool IsInRange(EnemyEntity enemy, TowerStats stats, float towerX, float towerY)
        {
            if (!IsValidTarget(enemy, stats))
            {
                return false;
            }

            float dx = enemy.X - towerX;
            float dy = enemy.Y - towerY;
            return dx * dx + dy * dy <= stats.Range * stats.Range;
        }

        /// <summary>Builds the ordered chain of targets for a lightning strike.</summary>
        /// <param name="tower">Lightning tower.</param>
        /// <param name="first">Primary target.</param>
        /// <param name="enemies">All enemies.</param>
        /// <param name="maxTargets">Maximum total targets including primary.</param>
        /// <param name="chainRange">Maximum distance between consecutive jumps.</param>
        /// <returns>Ordered chain (first may be null).</returns>
        public static List<EnemyEntity> SelectChainTargets(TowerEntity tower, EnemyEntity first,
            IReadOnlyList<EnemyEntity> enemies, int maxTargets, float chainRange)
        {
            List<EnemyEntity> chain = new List<EnemyEntity>();
            if (tower == null || enemies == null || first == null || maxTargets <= 0)
            {
                return chain;
            }

            TowerStats stats = tower.Stats;
            chain.Add(first);
            float rangeSq = chainRange * chainRange;
            while (chain.Count < maxTargets)
            {
                EnemyEntity last = chain[chain.Count - 1];
                EnemyEntity next = null;
                float bestDistSq = float.MaxValue;
                for (int i = 0; i < enemies.Count; i++)
                {
                    EnemyEntity candidate = enemies[i];
                    if (!IsValidTarget(candidate, stats) || Contains(chain, candidate))
                    {
                        continue;
                    }

                    float dx = candidate.X - last.X;
                    float dy = candidate.Y - last.Y;
                    float distSq = dx * dx + dy * dy;
                    if (distSq > rangeSq)
                    {
                        continue;
                    }

                    if (distSq < bestDistSq - 0.0001f ||
                        (distSq <= bestDistSq + 0.0001f && next != null && candidate.Id < next.Id))
                    {
                        bestDistSq = distSq;
                        next = candidate;
                    }
                }

                if (next == null)
                {
                    break;
                }

                chain.Add(next);
            }

            return chain;
        }

        /// <summary>
        /// Ises the valid target using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="stats">The stats</param>
        /// <returns>The bool</returns>
        private static bool IsValidTarget(EnemyEntity enemy, TowerStats stats)
        {
            if (enemy == null || !enemy.IsTargetable)
            {
                return false;
            }

            return !enemy.IsFlying || stats.CanTargetAir;
        }

        /// <summary>
        /// Ises the better using the specified candidate
        /// </summary>
        /// <param name="candidate">The candidate</param>
        /// <param name="candidateDistSq">The candidate dist sq</param>
        /// <param name="current">The current</param>
        /// <param name="currentDistSq">The current dist sq</param>
        /// <param name="mode">The mode</param>
        /// <returns>The bool</returns>
        private static bool IsBetter(EnemyEntity candidate, float candidateDistSq, EnemyEntity current,
            float currentDistSq, TargetingMode mode)
        {
            switch (mode)
            {
                case TargetingMode.Last:
                    if (candidate.RouteProgress < current.RouteProgress - 0.0001f)
                    {
                        return true;
                    }

                    if (candidate.RouteProgress > current.RouteProgress + 0.0001f)
                    {
                        return false;
                    }

                    break;
                case TargetingMode.Closest:
                    if (candidateDistSq < currentDistSq - 0.0001f)
                    {
                        return true;
                    }

                    if (candidateDistSq > currentDistSq + 0.0001f)
                    {
                        return false;
                    }

                    break;
                case TargetingMode.Strongest:
                    if (candidate.Health > current.Health + 0.0001f)
                    {
                        return true;
                    }

                    if (candidate.Health < current.Health - 0.0001f)
                    {
                        return false;
                    }

                    break;
                default:
                    if (candidate.RouteProgress > current.RouteProgress + 0.0001f)
                    {
                        return true;
                    }

                    if (candidate.RouteProgress < current.RouteProgress - 0.0001f)
                    {
                        return false;
                    }

                    break;
            }

            // Deterministic tie-break: lower id wins.
            return candidate.Id < current.Id;
        }

        /// <summary>
        /// Containses the list
        /// </summary>
        /// <param name="list">The list</param>
        /// <param name="enemy">The enemy</param>
        /// <returns>The bool</returns>
        private static bool Contains(List<EnemyEntity> list, EnemyEntity enemy)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == enemy)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
