// --------------------------------------------------------------------------
//  File: DamageSystem.cs
//  Alis: INFERNAL PROTOCOL - armor, weak points, shields, burning, explosions and player damage
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The damage system class
    /// </summary>
    public sealed class DamageSystem
    {
        /// <summary>
        /// Gets or sets the value of the total damage dealt
        /// </summary>
        public float TotalDamageDealt { get; private set; }
        /// <summary>
        /// Gets or sets the value of the total damage taken
        /// </summary>
        public float TotalDamageTaken { get; private set; }
        /// <summary>
        /// Gets or sets the value of the weak point hits
        /// </summary>
        public int WeakPointHits { get; private set; }
        /// <summary>
        /// Gets or sets the value of the explosion hits
        /// </summary>
        public int ExplosionHits { get; private set; }

        /// <summary>
        /// Resets this instance
        /// </summary>
        public void Reset()
        {
            TotalDamageDealt = 0f;
            TotalDamageTaken = 0f;
            WeakPointHits = 0;
            ExplosionHits = 0;
        }

        /// <summary>
        /// Damages the enemy using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="enemy">The enemy</param>
        /// <param name="info">The info</param>
        /// <returns>The result</returns>
        public DamageResult DamageEnemy(InfernalGame game, Enemy enemy, DamageInfo info)
        {
            DamageResult result = new DamageResult();
            if (game == null || enemy == null || info == null || !enemy.IsAlive || info.Amount <= 0f) return result;
            float amount = info.Amount;
            if (info.FromPlayer)
            {
                if (game.Settings.Difficulty == Difficulty.Easy) amount *= 1.15f;
                else if (game.Settings.Difficulty == Difficulty.Hard) amount *= 0.92f;
                else if (game.Settings.Difficulty == Difficulty.UltraNightmare) amount *= 0.84f;
            }

            DamageType type = info.Type;
            bool ignoresArmor = info.IsExplosive || info.IsWeakPoint || type == DamageType.Fire || type == DamageType.Chainsaw || type == DamageType.Glory;
            bool front = Vec2.Dot((info.Origin - enemy.Position).Normalized, Vec2.FromAngle(enemy.Facing)) > 0.22f;
            if (!enemy.IsBoss && enemy.Stats.ArmoredFront && !ignoresArmor && front)
            {
                amount *= 0.34f;
                result.ArmorReduced = true;
                game.Effects.ImpactSpark(info.Origin + (enemy.Position - info.Origin) * 0.7f, enemy.Z + enemy.Height * 0.55f, new Color32(180, 210, 255));
            }

            if (info.IsWeakPoint)
            {
                amount *= 2.05f;
                result.WeakPointHit = true;
                WeakPointHits++;
                game.Statistics?.RecordWeakPoint();
                if (enemy.Kind == EnemyKind.Arachnoid && !enemy.WeaponDestroyed && !enemy.IsBoss)
                {
                    enemy.WeaponHealth -= info.Amount * 1.1f;
                    if (enemy.WeaponHealth <= 0f)
                    {
                        enemy.WeaponDestroyed = true;
                        game.ShowNotification("ARACHNOID CANNON DESTROYED", NotificationSeverity.Positive, 2.4f);
                        game.QueueSound("explosion");
                        game.Effects.Explosion(enemy.Position, enemy.Z + enemy.Height * 0.55f, 1.2f, new Color32(255, 170, 64));
                    }
                }
            }

            if (enemy.Shield > 0f)
            {
                float absorbed = Math.Min(enemy.Shield, amount * 0.55f);
                enemy.Shield = Math.Max(0f, enemy.Shield - absorbed);
                amount -= absorbed;
                result.ShieldBlocked = absorbed > 0.01f;
                game.Effects.ImpactSpark(enemy.Position, enemy.Z + enemy.Height * 0.55f, new Color32(130, 180, 255));
            }

            enemy.Health = Math.Max(0f, enemy.Health - amount);
            enemy.HitFlash = 1f;
            enemy.LastDamageTime = game.Time;
            result.Applied = amount;
            TotalDamageDealt += amount;
            if (info.IsExplosive) ExplosionHits++;

            if (enemy.Health <= 0f)
            {
                enemy.BeginDying();
                result.Killed = true;
                game.OnEnemyKilled(enemy, info);
            }
            else
            {
                float ratio = enemy.Health / enemy.MaxHealth;
                if (!enemy.IsBoss && !enemy.IsStaggered && enemy.StaggerCooldown <= 0f && ratio <= enemy.Stats.StaggerThreshold)
                {
                    enemy.BeginStagger(4.0f);
                    result.Staggered = true;
                    game.CombatDirector.ReleaseAttackToken(enemy);
                    game.Statistics?.RecordStagger();
                    game.Effects.StaggerBurst(enemy.Position, enemy.Z + enemy.Height * 0.55f);
                    game.QueueSound("enemy_hurt");
                }
                else if (!enemy.IsBoss && !enemy.IsStaggered && !enemy.IsStunned && !enemy.IsDying)
                {
                    enemy.State = EnemyAIState.Damaged;
                    enemy.StateTime = 0f;
                    enemy.HitStun = Math.Min(0.12f, 0.06f + amount * 0.001f);
                    enemy.AttackPending = false;
                    game.CombatDirector.ReleaseAttackToken(enemy);
                }
                else if (enemy.IsBoss && !enemy.IsDying)
                {
                    enemy.HitStun = Math.Min(0.05f, 0.025f + amount * 0.0002f);
                    if (enemy.Phase > 1 && enemy.BossKind == BossKind.VoidSovereign && enemy.Shield <= 0f && enemy.Health > 0f)
                    {
                        // shield stays depleted
                    }
                }

                game.Effects.BloodSplash(info.Origin + (enemy.Position - info.Origin) * 0.85f, enemy.Z + enemy.Height * 0.58f, new Color32(160, 22, 26));
                game.Effects.DamageNumber(enemy.Position, enemy.Z + enemy.Height + 0.15f, (int)Math.Round(amount), result.WeakPointHit, result.ArmorReduced);
                game.QueueSound(enemy.IsBoss ? "impact" : "enemy_hurt");
            }

            return result;
        }

        /// <summary>
        /// Damages the player using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="amount">The amount</param>
        /// <param name="type">The type</param>
        /// <param name="origin">The origin</param>
        /// <returns>The lost</returns>
        public float DamagePlayer(InfernalGame game, float amount, DamageType type, Vec2 origin)
        {
            if (game == null || game.Player == null || game.Resources == null) return 0f;
            if (game.Player.IsDead || game.PlayerInvulnerable || game.DebugGodMode || amount <= 0f) return 0f;
            amount *= GameSettings.DifficultyDamageMultiplier(game.Settings.Difficulty);
            if (game.Weapons != null && game.Weapons.ShieldActive)
            {
                amount *= 0.28f;
                game.Effects.ImpactSpark(game.Player.Position, game.Player.Z + 1.1f, new Color32(110, 220, 255));
            }

            float lost = game.Resources.ApplyDamage(amount);
            TotalDamageTaken += amount;
            game.Statistics?.RecordDamageTaken(amount);
            game.Player.AddDamageKick(amount);
            game.Effects.Screen.TriggerDamageFlash(Math.Min(1f, amount / 35f));
            game.QueueSound(lost > 0.01f ? "hurt" : "impact");
            if (game.Resources.IsDead && !game.Player.IsDead)
            {
                game.Player.Kill();
                game.OnPlayerDied();
            }

            return lost;
        }

        /// <summary>
        /// Applies the burn tick using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="enemy">The enemy</param>
        public void ApplyBurnTick(InfernalGame game, Enemy enemy)
        {
            if (game == null || enemy == null || !enemy.IsAlive) return;
            enemy.WasBurning = true;
            float tickDamage = 4.6f;
            DamageInfo info = new DamageInfo
            {
                Amount = tickDamage, Type = DamageType.Fire, FromPlayer = true, Origin = enemy.Position,
                IsWeakPoint = false, IsExplosive = false
            };
            enemy.BurnArmorCarry += tickDamage;
            if (enemy.BurnArmorCarry >= GameConfig.BurningArmorReward)
            {
                enemy.BurnArmorCarry -= GameConfig.BurningArmorReward;
                float gained = game.Resources.AddArmor(2.5f);
                if (gained > 0.01f)
                {
                    game.Effects.ArmorSpark(enemy.Position, enemy.Z + enemy.Height * 0.55f);
                    game.Statistics?.RecordArmorFromFlame(gained);
                }
            }

            DamageEnemy(game, enemy, info);
        }

        /// <summary>
        /// Explodes the game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="position">The position</param>
        /// <param name="z">The </param>
        /// <param name="radius">The radius</param>
        /// <param name="damage">The damage</param>
        /// <param name="fromPlayer">The from player</param>
        /// <param name="type">The type</param>
        public void Explode(InfernalGame game, Vec2 position, float z, float radius, float damage, bool fromPlayer, DamageType type)
        {
            if (game == null || radius <= 0f) return;
            if (fromPlayer)
            {
                for (int i = 0; i < game.Enemies.Enemies.Count; i++)
                {
                    Enemy e = game.Enemies.Enemies[i];
                    if (!e.IsAlive) continue;
                    float dx = e.Position.X - position.X, dy = e.Position.Y - position.Y;
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (dist > radius + e.Radius) continue;
                    float vertical = Math.Abs((e.Z + e.Height * 0.5f) - z);
                    if (vertical > radius + e.Height * 0.7f) continue;
                    float falloff = GameConfig.Clamp(1f - Math.Max(0f, dist - radius * 0.35f) / Math.Max(0.1f, radius * 0.65f), 0.22f, 1f);
                    DamageEnemy(game, e, new DamageInfo
                    {
                        Amount = damage * falloff, Type = type, Origin = position, IsExplosive = true, FromPlayer = true,
                        IsWeakPoint = false, Radius = radius
                    });
                }

                if (game.Player != null && !game.Player.IsDead && !game.PlayerInvulnerable)
                {
                    float selfDist = Vec2.Distance(game.Player.Position, position);
                    if (selfDist < radius * 0.72f)
                    {
                        float falloff = GameConfig.Clamp(1f - selfDist / (radius * 0.72f), 0f, 1f);
                        DamagePlayer(game, damage * 0.12f * falloff, type, position);
                    }
                }
            }
            else if (game.Player != null && !game.Player.IsDead && !game.PlayerInvulnerable)
            {
                float dist = Vec2.Distance(game.Player.Position, position);
                if (dist <= radius + GameConfig.PlayerRadius)
                {
                    float falloff = GameConfig.Clamp(1f - Math.Max(0f, dist - radius * 0.3f) / Math.Max(0.1f, radius * 0.7f), 0.3f, 1f);
                    DamagePlayer(game, damage * falloff, type, position);
                }
            }
        }
    }
}
