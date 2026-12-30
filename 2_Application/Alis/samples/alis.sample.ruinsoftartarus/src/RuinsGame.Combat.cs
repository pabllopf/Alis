// --------------------------------------------------------------------------
//  File:RuinsGame.Combat.cs
//  Alis: Ruins of Tartarus - damage resolution, death effects, splitting and loot
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Definition;

namespace Alis.Sample.RuinsOfTartarus
{
    /// <summary>
    /// The ruins game class
    /// </summary>
    public sealed partial class RuinsGame
    {
        /// <summary>
        /// Damages the enemy using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="damage">The damage</param>
        /// <param name="knockback">The knockback</param>
        /// <param name="angleDegrees">The angle degrees</param>
        /// <param name="heavy">The heavy</param>
        /// <param name="label">The label</param>
        /// <returns>The bool</returns>
        private bool DamageEnemy(RuinsEnemy enemy, int damage, float knockback, float angleDegrees, bool heavy,
            string label)
        {
            if (enemy == null || !enemy.IsAlive || enemy.InvulnerableTimer > 0f || damage <= 0)
            {
                return false;
            }

            int applied = damage;
            enemy.Health = Math.Max(0, enemy.Health - applied);
            enemy.HitFlash = 0.14f;
            float radians = angleDegrees * 0.01745329f;
            float resist = enemy.IsBoss ? 0.22f : 1f;
            float impulse = knockback * resist;
            enemy.KnockbackX += (float) Math.Cos(radians) * impulse;
            enemy.KnockbackY += (float) Math.Sin(radians) * impulse;
            if (!enemy.IsBoss)
            {
                enemy.StunTimer = Math.Max(enemy.StunTimer, heavy ? 0.28f : 0.12f);
                enemy.State = RuinsEnemyState.Stunned;
            }

            Color accent = EnemyAccent(enemy.Kind);
            _effects.HitSpark(enemy.X, enemy.Y, angleDegrees, enemy.IsBoss ? 1.7f : 1.1f, accent);
            if (!string.IsNullOrEmpty(label))
            {
                _effects.FloatingText(enemy.X, enemy.Y - 26f, label, new Color(255, 226, 140, 255), 1.05f, 0.55f);
            }

            _hitComboHits++;
            _hitComboTimer = 2.2f;
            if (!enemy.IsAlive)
            {
                HandleEnemyDeath(enemy, angleDegrees);
            }
            else
            {
                QueueSound(enemy.IsBoss ? "Hit-002" : "Hit-001");
                if (enemy.IsBoss)
                {
                    Shake(5f, 0.16f);
                }
            }

            return true;
        }

        /// <summary>
        /// Handles the enemy death using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="angleDegrees">The angle degrees</param>
        private void HandleEnemyDeath(RuinsEnemy enemy, float angleDegrees)
        {
            enemy.State = RuinsEnemyState.Dead;
            enemy.Health = 0;
            enemy.VelocityX = 0f;
            enemy.VelocityY = 0f;
            enemy.KnockbackX = 0f;
            enemy.KnockbackY = 0f;
            AddScore(enemy.ScoreValue);
            _effects.FloatingText(enemy.X, enemy.Y - 18f, "+" + enemy.ScoreValue, new Color(255, 230, 150, 255), 0.95f,
                0.72f);
            Color accent = EnemyAccent(enemy.Kind);
            _effects.DeathBurst(enemy.X, enemy.Y, accent, enemy.IsBoss ? 3.2f : enemy.IsSmall ? 0.75f : 1.35f);
            QueueSound(enemy.IsBoss ? "Boss-001" : "Enemy-001");

            if (enemy.IsBoss)
            {
                Shake(14f, 0.65f);
                TriggerHitstop(0.12f);
                _effects.Shockwave(enemy.X, enemy.Y, 190f, new Color(255, 110, 126, 255));
                _bannerText = "THE RUIN WARDEN FALLS";
                _bannerTimer = 2.6f;
                SpawnPickup(RuinsPickupKind.Heart, enemy.X, enemy.Y - 10f, true);
                SpawnPickup(RuinsPickupKind.Potion, enemy.X - 26f, enemy.Y + 6f, true);
                for (int i = 0; i < 5; i++)
                {
                    SpawnPickup(RuinsPickupKind.Coin, enemy.X, enemy.Y, true);
                }
            }
            else
            {
                if (enemy.CanSplit && !enemy.SplitSpawned && !enemy.IsSmall)
                {
                    enemy.SplitSpawned = true;
                    SpawnSplitSlime(enemy.X - 14f, enemy.Y + 6f, angleDegrees + 90f);
                    SpawnSplitSlime(enemy.X + 14f, enemy.Y - 6f, angleDegrees - 90f);
                }

                float roll = NextRandomFloat();
                SpawnPickup(RuinsPickupKind.Coin, enemy.X, enemy.Y, true);
                if (enemy.Kind == RuinsEnemyKind.Eye && roll < 0.30f)
                {
                    SpawnPickup(RuinsPickupKind.Heart, enemy.X, enemy.Y, true);
                }
                else if (roll > 0.93f)
                {
                    SpawnPickup(RuinsPickupKind.Potion, enemy.X, enemy.Y, true);
                }

                Shake(enemy.IsSmall ? 1.5f : 2.4f, 0.1f);
            }
        }

        /// <summary>
        /// Spawns the split slime using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="angleDegrees">The angle degrees</param>
        private void SpawnSplitSlime(float x, float y, float angleDegrees)
        {
            RuinsEnemy small = new RuinsEnemy
            {
                Id = _nextEnemyId++,
                X = x,
                Y = y,
                Kind = RuinsEnemyKind.Slime,
                IsSmall = true,
                CanSplit = false,
                SplitSpawned = true,
                MaxHealth = 1,
                Health = 1,
                Speed = 165f,
                Radius = 10f,
                ScoreValue = 8,
                State = RuinsEnemyState.Chase,
                StateTimer = 0f,
                AttackCooldown = 0.35f,
                AnimationTime = 0f,
                SpawnTimer = 0.18f,
                InvulnerableTimer = 0.1f,
                FacingX = 1f,
                FacingY = 0f
            };
            float radians = angleDegrees * 0.01745329f;
            small.VelocityX = (float) Math.Cos(radians) * 110f;
            small.VelocityY = (float) Math.Sin(radians) * 110f;
            _enemies.Add(small);
            _effects.PortalSparkle(x, y, new Color(104, 226, 196, 255), 0.8f);
        }

        /// <summary>
        /// Damages the breakable using the specified breakable
        /// </summary>
        /// <param name="breakable">The breakable</param>
        /// <param name="damage">The damage</param>
        /// <returns>The bool</returns>
        private bool DamageBreakable(RuinsBreakable breakable, int damage)
        {
            if (breakable == null || !breakable.Alive || damage <= 0)
            {
                return false;
            }

            breakable.Health = Math.Max(0, breakable.Health - damage);
            breakable.HitFlash = 0.12f;
            _effects.HitSpark(breakable.X, breakable.Y, 45f, 0.8f, new Color(214, 186, 140, 255));
            QueueSound("Hit-001");
            if (breakable.Health > 0)
            {
                return true;
            }

            breakable.Alive = false;
            AddScore(breakable.ScoreValue);
            _effects.DeathBurst(breakable.X, breakable.Y, new Color(206, 172, 128, 255), 1.2f);
            _effects.FloatingText(breakable.X, breakable.Y - 20f, "+" + breakable.ScoreValue,
                new Color(255, 230, 150, 255), 0.9f, 0.65f);
            _effects.Dust(breakable.X, breakable.Y, 1.4f);
            if (breakable.DropKind.HasValue)
            {
                SpawnPickup(breakable.DropKind.Value, breakable.X, breakable.Y, true);
            }

            QueueSound("Spend-001");
            return true;
        }
    }
}
