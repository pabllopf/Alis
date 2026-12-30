// --------------------------------------------------------------------------
//  File:EnemyEntity.cs
//  Alis: Tower Defense - Last Bastion - enemy entity, path state and status effects
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.TowerDefense
{
    /// <summary>
    ///     Runtime enemy following a navigation path (or direct flight route for flying enemies)
    ///     toward the Last Bastion. Holds health, status timers, waypoint path and progress metrics
    ///     used by tower targeting.
    /// </summary>
    public sealed class EnemyEntity
    {
        /// <summary>Gets or sets unique runtime id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets enemy archetype.</summary>
        public EnemyKind Kind { get; set; }

        /// <summary>Gets or sets spawn point index used for this enemy.</summary>
        public int SpawnIndex { get; set; }

        /// <summary>Gets or sets world X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets world Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets current health.</summary>
        public float Health { get; set; }

        /// <summary>Gets or sets maximum health.</summary>
        public float MaxHealth { get; set; }

        /// <summary>Gets or sets base movement speed in pixels/second (before wave and slow multipliers).</summary>
        public float BaseSpeed { get; set; }

        /// <summary>Gets or sets wave speed multiplier.</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        /// <summary>Gets or sets wave reward multiplier.</summary>
        public float RewardMultiplier { get; set; } = 1f;

        /// <summary>Gets or sets collision radius in pixels.</summary>
        public float Radius { get; set; } = 7f;

        /// <summary>Gets or sets whether the enemy flies over the terrain.</summary>
        public bool IsFlying { get; set; }

        /// <summary>Gets or sets current state.</summary>
        public EnemyState State { get; set; } = EnemyState.Idle;

        /// <summary>Gets or sets navigation waypoints in world coordinates.</summary>
        public List<Vector2F> Path { get; set; } = new List<Vector2F>();

        /// <summary>Gets or sets index of the next waypoint in <see cref="Path" />.</summary>
        public int PathIndex { get; set; }

        /// <summary>Gets or sets map navigation version this path was computed for.</summary>
        public int PathVersion { get; set; }

        /// <summary>Gets or sets normalized route progress in [0, 1] (1 = at the fortress).</summary>
        public float RouteProgress { get; set; }

        /// <summary>Gets or sets remaining path distance in pixels.</summary>
        public float RemainingDistance { get; set; }

        /// <summary>Gets or sets total path length in pixels.</summary>
        public float RouteTotalLength { get; set; }

        /// <summary>Gets or sets active slow strength in [0, 1].</summary>
        public float SlowFactor { get; set; }

        /// <summary>Gets or sets remaining slow duration seconds.</summary>
        public float SlowTimer { get; set; }

        /// <summary>Gets or sets remaining hit flash seconds.</summary>
        public float HitFlashTimer { get; set; }

        /// <summary>Gets or sets remaining hurt reaction seconds.</summary>
        public float HurtTimer { get; set; }

        /// <summary>Gets or sets remaining fortress attack windup seconds.</summary>
        public float AttackTimer { get; set; }

        /// <summary>Gets or sets base attack duration for this enemy.</summary>
        public float AttackDuration { get; set; } = 0.45f;

        /// <summary>Gets or sets whether base damage has already been applied.</summary>
        public bool AttackApplied { get; set; }

        /// <summary>Gets or sets remaining death animation seconds.</summary>
        public float DeathTimer { get; set; }

        /// <summary>Gets or sets spawn fade-in timer.</summary>
        public float SpawnTimer { get; set; }

        /// <summary>Gets or sets animation clock seconds.</summary>
        public float AnimationTime { get; set; }

        /// <summary>Gets or sets seconds until the next boss roar.</summary>
        public float SpecialTimer { get; set; }

        /// <summary>Gets or sets whether this enemy reached and damaged the fortress.</summary>
        public bool Leaked { get; set; }

        /// <summary>Gets or sets whether kill gold has been awarded.</summary>
        public bool RewardGranted { get; set; }

        /// <summary>Gets or sets last hit direction angle in degrees (visual).</summary>
        public float LastHitAngle { get; set; }

        /// <summary>Gets or sets last damage amount applied (visual).</summary>
        public int LastDamageTaken { get; set; }

        /// <summary>Gets the static enemy definition.</summary>
        public EnemyDef Def => EnemyCatalog.Get(Kind);

        /// <summary>Gets whether the enemy is alive and targetable.</summary>
        public bool IsAlive => Health > 0f && State != EnemyState.Dead;

        /// <summary>Gets whether towers may select this enemy as a target.</summary>
        public bool IsTargetable => IsAlive;

        /// <summary>Gets health ratio in [0, 1].</summary>
        public float HealthRatio => MaxHealth <= 0f ? 0f : Math.Max(0f, Math.Min(1f, Health / MaxHealth));

        /// <summary>Gets current effective move speed including slow and resistances.</summary>
        public float EffectiveSpeed
        {
            get
            {
                float speed = BaseSpeed * SpeedMultiplier;
                if (SlowTimer > 0f && SlowFactor > 0f)
                {
                    float resist = Def.SlowResist;
                    float slow = SlowFactor * (1f - Math.Max(0f, Math.Min(1f, resist)));
                    speed *= 1f - Math.Max(0f, Math.Min(0.8f, slow));
                }

                return Math.Max(1f, speed);
            }
        }

        /// <summary>
        ///     Applies or refreshes a slow without allowing indefinite stacking. Stronger slows
        ///     replace weaker ones; the remaining timer is refreshed up to the configured cap.
        /// </summary>
        /// <param name="factor">Slow strength in [0, 1] before resistance.</param>
        /// <param name="duration">Slow duration seconds.</param>
        public void ApplySlow(float factor, float duration)
        {
            if (factor <= 0f || duration <= 0f || State == EnemyState.Dead)
            {
                return;
            }

            float effective = factor * (1f - Math.Max(0f, Math.Min(1f, Def.SlowResist)));
            if (effective <= 0.01f)
            {
                return;
            }

            if (effective >= SlowFactor || SlowTimer <= 0f)
            {
                SlowFactor = Math.Max(SlowFactor, effective);
            }

            float cappedDuration = Math.Min(TowerConfig.MaxSlowDuration, duration);
            SlowTimer = Math.Max(SlowTimer, cappedDuration);
        }

        /// <summary>Assigns a new waypoint list and computes route length metrics.</summary>
        /// <param name="points">World waypoints.</param>
        /// <param name="navigationVersion">Grid version used to compute the path.</param>
        /// <param name="resetIndex">Whether to restart at the first waypoint.</param>
        public void AssignPath(List<Vector2F> points, int navigationVersion, bool resetIndex = true)
        {
            Path = points ?? new List<Vector2F>();
            PathVersion = navigationVersion;
            if (resetIndex)
            {
                PathIndex = 0;
            }

            float total = 0f;
            for (int i = 1; i < Path.Count; i++)
            {
                total += Distance(Path[i - 1].X, Path[i - 1].Y, Path[i].X, Path[i].Y);
            }

            RouteTotalLength = total;
            UpdateRouteMetrics();
        }

        /// <summary>Recomputes remaining distance and normalized progress from current waypoint state.</summary>
        public void UpdateRouteMetrics()
        {
            if (Path == null || Path.Count == 0 || RouteTotalLength <= 0.0001f)
            {
                RemainingDistance = 0f;
                return;
            }

            int index = Math.Max(0, Math.Min(Path.Count - 1, PathIndex));
            Vector2F next = Path[index];
            float remaining = Distance(X, Y, next.X, next.Y);
            for (int i = index; i < Path.Count - 1; i++)
            {
                remaining += Distance(Path[i].X, Path[i].Y, Path[i + 1].X, Path[i + 1].Y);
            }

            RemainingDistance = remaining;
            RouteProgress = Math.Max(0f, Math.Min(1f, 1f - remaining / RouteTotalLength));
        }

        /// <summary>
        /// Distances the x 1
        /// </summary>
        /// <param name="x1">The </param>
        /// <param name="y1">The </param>
        /// <param name="x2">The </param>
        /// <param name="y2">The </param>
        /// <returns>The float</returns>
        private static float Distance(float x1, float y1, float x2, float y2)
        {
            float dx = x2 - x1;
            float dy = y2 - y1;
            return (float) Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
