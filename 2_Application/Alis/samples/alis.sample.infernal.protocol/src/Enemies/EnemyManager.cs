// --------------------------------------------------------------------------
//  File: EnemyManager.cs
//  Alis: INFERNAL PROTOCOL - enemy spawning, scheduling, burning, summons and cleanup
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The enemy manager class
    /// </summary>
    public sealed class EnemyManager
    {
        /// <summary>
        /// The enemy
        /// </summary>
        private readonly List<Enemy> _enemies = new List<Enemy>();
        /// <summary>
        /// The next id
        /// </summary>
        private int _nextId = 1;
        /// <summary>
        /// The frame
        /// </summary>
        private long _frame;
        /// <summary>
        /// Gets the value of the enemies
        /// </summary>
        public IReadOnlyList<Enemy> Enemies => _enemies;
        /// <summary>
        /// Gets the value of the active enemies
        /// </summary>
        public IReadOnlyList<Enemy> ActiveEnemies => _enemies;
        /// <summary>
        /// Gets the value of the alive count
        /// </summary>
        public int AliveCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _enemies.Count; i++) if (_enemies[i].IsAlive) count++;
                return count;
            }
        }

        /// <summary>
        /// Gets the value of the alive non boss count
        /// </summary>
        public int AliveNonBossCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _enemies.Count; i++)
                {
                    Enemy e = _enemies[i];
                    if (e.IsAlive && !e.IsBoss) count++;
                }
                return count;
            }
        }

        /// <summary>
        /// Gets or sets the value of the total spawned
        /// </summary>
        public int TotalSpawned { get; private set; }
        /// <summary>
        /// Gets or sets the value of the far updates skipped
        /// </summary>
        public int FarUpdatesSkipped { get; private set; }
        /// <summary>
        /// Gets or sets the value of the active boss
        /// </summary>
        public Enemy ActiveBoss { get; private set; }

        /// <summary>
        /// Resets this instance
        /// </summary>
        public void Reset()
        {
            _enemies.Clear();
            _nextId = 1;
            _frame = 0;
            TotalSpawned = 0;
            FarUpdatesSkipped = 0;
            ActiveBoss = null;
        }

        /// <summary>
        /// Spawns the kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="position">The position</param>
        /// <param name="facing">The facing</param>
        /// <param name="spawnDelay">The spawn delay</param>
        /// <param name="fromSummon">The from summon</param>
        /// <returns>The </returns>
        public Enemy Spawn(EnemyKind kind, Vec2 position, float facing = 0f, float spawnDelay = 0f, bool fromSummon = false)
        {
            if (_enemies.Count >= GameConfig.MaxEnemies) return null;
            EnemyStats stats = EnemyDatabase.Get(kind);
            Enemy e = new Enemy
            {
                RuntimeId = _nextId++,
                Kind = kind,
                BossKind = BossKind.None,
                IsBoss = false,
                Stats = stats,
                Position = position,
                Facing = facing,
                Radius = stats.Radius,
                Width = stats.Width,
                Height = stats.Height,
                MaxHealth = stats.Health,
                Health = stats.Health,
                State = spawnDelay > 0f ? EnemyAIState.Idle : EnemyAIState.Chase,
                AnimState = EnemyAnimState.Idle,
                SpawnTimer = spawnDelay,
                Active = spawnDelay <= 0f,
                Score = stats.Score,
                WeaponHealth = stats.HasWeapon ? 48f : 0f,
                Shield = kind == EnemyKind.DreadLord ? 80f : 0f,
                MaxShield = kind == EnemyKind.DreadLord ? 80f : 0f,
                Z = 0f,
                AttackCooldown = 0.4f + 0.15f * (_nextId % 4),
                SpecialCooldown = 1.4f + 0.3f * (_nextId % 3),
                SummonCooldown = 3.0f,
                IdleWanderTimer = 1.5f
            };
            e.Z = 0f;
            _enemies.Add(e);
            TotalSpawned++;
            return e;
        }

        /// <summary>
        /// Spawns the boss using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="kind">The kind</param>
        /// <param name="position">The position</param>
        /// <param name="spawnDelay">The spawn delay</param>
        /// <returns>The </returns>
        public Enemy SpawnBoss(InfernalGame game, BossKind kind, Vec2 position, float spawnDelay = 0.8f)
        {
            if (_enemies.Count >= GameConfig.MaxEnemies) return null;
            BossStats stats = EnemyDatabase.GetBoss(kind);
            float health = stats.Health * (0.85f + 0.12f * (int)game.Settings.Difficulty);
            Enemy e = new Enemy
            {
                RuntimeId = _nextId++,
                Kind = EnemyKind.DreadLord,
                BossKind = kind,
                IsBoss = true,
                BossStats = stats,
                Stats = EnemyDatabase.Get(EnemyKind.DreadLord),
                Position = position,
                Facing = (float)Math.Atan2(game.Player.Position.Y - position.Y, game.Player.Position.X - position.X),
                Radius = stats.Radius,
                Width = stats.Width,
                Height = stats.Height,
                MaxHealth = health,
                Health = health,
                State = EnemyAIState.Idle,
                AnimState = EnemyAnimState.Idle,
                SpawnTimer = spawnDelay,
                Active = spawnDelay <= 0f,
                Score = stats.Score,
                Phase = 1,
                Shield = 0f,
                MaxShield = 0f,
                AttackCooldown = 1.2f,
                SpecialCooldown = 2.2f,
                Z = game.Map != null ? game.Map.FloorHeightAt(position) : 0f
            };
            _enemies.Add(e);
            TotalSpawned++;
            ActiveBoss = e;
            return e;
        }

        /// <summary>
        /// Gets the by id using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The enemy</returns>
        public Enemy GetById(int id)
        {
            for (int i = 0; i < _enemies.Count; i++) if (_enemies[i].RuntimeId == id) return _enemies[i];
            return null;
        }

        /// <summary>
        /// Nearests the alive using the specified position
        /// </summary>
        /// <param name="position">The position</param>
        /// <param name="maxDistance">The max distance</param>
        /// <returns>The best</returns>
        public Enemy NearestAlive(Vec2 position, float maxDistance)
        {
            Enemy best = null;
            float bestDist = maxDistance;
            for (int i = 0; i < _enemies.Count; i++)
            {
                Enemy e = _enemies[i];
                if (!e.IsAlive) continue;
                float d = Vec2.Distance(position, e.Position);
                if (d < bestDist) { bestDist = d; best = e; }
            }
            return best;
        }

        /// <summary>
        /// Nearests the staggered using the specified position
        /// </summary>
        /// <param name="position">The position</param>
        /// <param name="range">The range</param>
        /// <param name="forward">The forward</param>
        /// <param name="requireAim">The require aim</param>
        /// <returns>The best</returns>
        public Enemy NearestStaggered(Vec2 position, float range, Vec2 forward, bool requireAim)
        {
            Enemy best = null;
            float bestDist = range;
            for (int i = 0; i < _enemies.Count; i++)
            {
                Enemy e = _enemies[i];
                if (!e.IsAlive || !e.IsStaggered || e.IgnoreGlory) continue;
                float d = Vec2.Distance(position, e.Position);
                if (d > bestDist) continue;
                if (requireAim && d > 1.25f)
                {
                    Vec2 to = (e.Position - position).Normalized;
                    if (Vec2.Dot(to, forward) < 0.20f) continue;
                }
                bestDist = d;
                best = e;
            }
            return best;
        }

        /// <summary>
        /// Updates the game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="dt">The dt</param>
        public void Update(InfernalGame game, float dt)
        {
            if (game == null || dt <= 0f) return;
            _frame++;
            Vec2 playerPos = game.Player != null ? game.Player.Position : Vec2.Zero;
            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                Enemy e = _enemies[i];
                e.Age += dt;
                if (e.HitFlash > 0f) e.HitFlash = Math.Max(0f, e.HitFlash - dt * 3.2f);
                if (e.HitStun > 0f) e.HitStun = Math.Max(0f, e.HitStun - dt);
                if (e.PhaseBannerTimer > 0f) e.PhaseBannerTimer = Math.Max(0f, e.PhaseBannerTimer - dt);
                if (e.State == EnemyAIState.Dying)
                {
                    e.DeathTimer += dt;
                    EnemyAnimation.Update(e, dt);
                    if (e.DeathTimer >= 1.55f) e.State = EnemyAIState.Dead;
                    continue;
                }

                if (e.State == EnemyAIState.Dead)
                {
                    e.DeathTimer += dt;
                    if (e.DeathTimer >= 2.2f) _enemies.RemoveAt(i);
                    continue;
                }

                if (e.SpawnTimer > 0f)
                {
                    e.SpawnTimer -= dt;
                    if (e.SpawnTimer <= 0f)
                    {
                        e.Active = true;
                        if (e.State == EnemyAIState.Idle || e.IsBoss) e.State = EnemyAIState.Chase;
                        game.Effects.SpawnPortal(e.Position, e.Height);
                    }

                    EnemyAnimation.Update(e, dt);
                    continue;
                }

                if (e.BurnTimer > 0f)
                {
                    e.BurnTimer = Math.Max(0f, e.BurnTimer - dt);
                    e.BurnTick -= dt;
                    if (e.BurnTick <= 0f)
                    {
                        e.BurnTick = 0.35f;
                        game.DamageSystem.ApplyBurnTick(game, e);
                    }
                }

                if (e.IsBoss)
                {
                    EnemyAI.Update(e, game, dt);
                }
                else
                {
                    float dist = Vec2.Distance(e.Position, playerPos);
                    bool near = dist < 18f;
                    if (near || ((_frame + e.RuntimeId) % 3) == 0)
                    {
                        EnemyAI.Update(e, game, dt);
                    }
                    else
                    {
                        FarUpdatesSkipped++;
                    }
                }

                if (e.State != EnemyAIState.Dying && e.State != EnemyAIState.Dead)
                {
                    if (e.Stats != null && e.Stats.Flying && !e.IsBoss && e.SpawnTimer <= 0f)
                    {
                        e.Z = game.Map.FloorHeightAt(e.Position) + 0.68f + (float)Math.Sin(e.Age * 2.8f + e.RuntimeId) * 0.12f;
                    }
                    else if (e.SpawnTimer <= 0f)
                    {
                        e.Z = game.Map.FloorHeightAt(e.Position);
                    }
                }

                EnemyAnimation.Update(e, dt);
                e.RefreshOrientation(playerPos);
            }

            if (ActiveBoss != null)
            {
                if (!ActiveBoss.IsAlive && ActiveBoss.DeathTimer > 1.8f)
                {
                    ActiveBoss = null;
                }
            }
        }

        /// <summary>
        /// Separates this instance
        /// </summary>
        public void Separate()
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                Enemy a = _enemies[i];
                if (!a.IsAlive) continue;
                for (int j = i + 1; j < _enemies.Count; j++)
                {
                    Enemy b = _enemies[j];
                    if (!b.IsAlive) continue;
                    Vec2 delta = b.Position - a.Position;
                    float dist = delta.Length;
                    float min = (a.Radius + b.Radius) * 0.78f;
                    if (dist < min && dist > 0.001f)
                    {
                        Vec2 push = delta / dist * ((min - dist) * 0.35f);
                        if (!a.IsBoss) a.Position = a.Position - push;
                        if (!b.IsBoss) b.Position = b.Position + push;
                    }
                }
            }
        }

        /// <summary>
        /// Summons the minions using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="summoner">The summoner</param>
        /// <returns>The spawned</returns>
        public int SummonMinions(InfernalGame game, Enemy summoner)
        {
            if (game == null || summoner == null || !summoner.IsAlive) return 0;
            int spawned = 0;
            int cap = Math.Min(GameConfig.MaxEnemies, 8);
            if (_enemies.Count >= cap) return 0;
            float baseAngle = summoner.Age * 1.7f;
            for (int i = 0; i < 2 && _enemies.Count < cap; i++)
            {
                float angle = baseAngle + i * 2.3f;
                Vec2 pos = summoner.Position + Vec2.FromAngle(angle) * (summoner.Radius + 1.35f);
                if (!game.Map.IsPositionFree(pos, 0.4f) || game.Map.FloorHeightAt(pos) > 0.15f)
                {
                    pos = summoner.Position + Vec2.FromAngle(angle + 1.2f) * 1.1f;
                    if (!game.Map.IsPositionFree(pos, 0.4f)) continue;
                }

                EnemyKind kind = game.Level != null && game.Level.Definition.Index >= 4 && (summoner.RuntimeId + i) % 2 == 0
                    ? EnemyKind.Imp : EnemyKind.HellWalker;
                Enemy minion = Spawn(kind, pos, 0f, 0.45f, true);
                if (minion != null)
                {
                    minion.State = EnemyAIState.Chase;
                    game.Effects.SpawnPortal(pos, 1.4f);
                    spawned++;
                }
            }

            if (spawned > 0)
            {
                game.QueueSound("growl");
                game.ShowNotification("SUMMONER CALLS REINFORCEMENTS", NotificationSeverity.Warning, 2.2f);
                game.Statistics?.RecordSummon();
            }

            return spawned;
        }

        /// <summary>
        /// Kills the all
        /// </summary>
        public void KillAll()
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                Enemy e = _enemies[i];
                if (e.IsAlive)
                {
                    e.Health = 0f;
                    e.BeginDying();
                }
            }
        }
    }
}
