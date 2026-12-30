// --------------------------------------------------------------------------
//  File:RuinsGame.Enemies.cs
//  Alis: Ruins of Tartarus - rounds, enemy AI, boss, shots, pickups and breakables
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;

namespace Alis.Sample.RuinsOfTartarus
{
    /// <summary>
    /// The ruins game class
    /// </summary>
    public sealed partial class RuinsGame
    {
        /// <summary>
        /// Starts the encounter
        /// </summary>
        private void StartEncounter()
        {
            if (_clearedRounds >= TotalRounds || _clearedRounds >= _map.EncounterRooms.Count)
            {
                return;
            }

            _roundActive = true;
            _activeRoom = _map.EncounterRooms[_clearedRounds];
            Wave = _clearedRounds + 1;
            _pendingSpawns.Clear();
            _bannerText = "ROUND " + Wave + "/" + TotalRounds + " - SURVIVE!";
            _bannerTimer = 1.5f;
            QueueSound("Round-001");

            bool bossRound = _dungeonIndex == RuinsDungeonCatalog.Count - 1 && _clearedRounds == TotalRounds - 1;
            HashSet<int> usedCells = new HashSet<int>();
            if (bossRound)
            {
                FindSpawnPoint(_activeRoom, 120f, usedCells, out float bx, out float by);
                AddPendingSpawn(RuinsEnemyKind.Boss, bx, by, 0.65f);
                int addCount = 2;
                for (int i = 0; i < addCount; i++)
                {
                    FindSpawnPoint(_activeRoom, 90f, usedCells, out float ax, out float ay);
                    AddPendingSpawn(i % 2 == 0 ? RuinsEnemyKind.Bat : RuinsEnemyKind.Mushroom, ax, ay, 0.95f + i * 0.3f);
                }

                return;
            }

            int count = 2 + _clearedRounds + _dungeonIndex / 2 + (_dungeonIndex >= 3 ? 1 : 0);
            count = Math.Max(2, Math.Min(7, count));
            List<RuinsEnemyKind> pool = new List<RuinsEnemyKind>();
            for (int i = 0; i < _dungeonDef.EnemyPool.Length; i++)
            {
                if (_dungeonDef.EnemyPool[i] != RuinsEnemyKind.Boss)
                {
                    pool.Add(_dungeonDef.EnemyPool[i]);
                }
            }

            if (pool.Count == 0)
            {
                pool.Add(RuinsEnemyKind.Mushroom);
            }

            for (int i = 0; i < count; i++)
            {
                RuinsEnemyKind kind = pool[(i + _clearedRounds + _dungeonIndex) % pool.Count];
                FindSpawnPoint(_activeRoom, 78f, usedCells, out float sx, out float sy);
                AddPendingSpawn(kind, sx, sy, 0.22f + i * 0.27f);
            }
        }

        /// <summary>
        /// Adds the pending spawn using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="delay">The delay</param>
        private void AddPendingSpawn(RuinsEnemyKind kind, float x, float y, float delay)
        {
            _pendingSpawns.Add(new RuinsPendingSpawn
            {
                Kind = kind,
                X = x,
                Y = y,
                Delay = delay,
                TotalDelay = Math.Max(0.01f, delay)
            });
        }

        /// <summary>
        /// Finds the spawn point using the specified room
        /// </summary>
        /// <param name="room">The room</param>
        /// <param name="avoidPlayerDistance">The avoid player distance</param>
        /// <param name="usedCells">The used cells</param>
        /// <param name="worldX">The world</param>
        /// <param name="worldY">The world</param>
        private void FindSpawnPoint(RuinsRoom room, float avoidPlayerDistance, HashSet<int> usedCells, out float worldX, out float worldY)
        {
            for (int attempt = 0; attempt < 80; attempt++)
            {
                int cellX = room.X + 1 + (int) (NextRandomUInt() % (uint) Math.Max(1, room.Width - 2));
                int cellY = room.Y + 1 + (int) (NextRandomUInt() % (uint) Math.Max(1, room.Height - 2));
                if (cellX >= room.X + room.Width || cellY >= room.Y + room.Height || _map.IsWall(cellX, cellY))
                {
                    continue;
                }

                int key = cellY * GridWidth + cellX;
                if (usedCells.Contains(key))
                {
                    continue;
                }

                float x = BoardX + (cellX + 0.5f) * TileSize;
                float y = BoardY + (cellY + 0.5f) * TileSize;
                float dx = x - PlayerX;
                float dy = y - PlayerY;
                if (dx * dx + dy * dy < avoidPlayerDistance * avoidPlayerDistance)
                {
                    continue;
                }

                usedCells.Add(key);
                worldX = x;
                worldY = y;
                return;
            }

            worldX = room.CenterWorldX + 38f;
            worldY = room.CenterWorldY + 38f;
        }

        /// <summary>
        /// Updates the pending spawns using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdatePendingSpawns(float deltaTime)
        {
            for (int i = _pendingSpawns.Count - 1; i >= 0; i--)
            {
                RuinsPendingSpawn pending = _pendingSpawns[i];
                pending.Delay -= deltaTime;
                if (pending.Delay > 0f)
                {
                    if (NextRandomUInt() % 6 == 0)
                    {
                        Color color = EnemyAccent(pending.Kind);
                        _effects.PortalSparkle(pending.X, pending.Y, color, 0.45f);
                    }

                    continue;
                }

                _pendingSpawns.RemoveAt(i);
                SpawnEnemy(pending.Kind, pending.X, pending.Y);
            }
        }

        /// <summary>
        /// Spawns the enemy using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The enemy</returns>
        private RuinsEnemy SpawnEnemy(RuinsEnemyKind kind, float x, float y)
        {
            int d = _dungeonIndex;
            RuinsEnemy enemy = new RuinsEnemy
            {
                Id = _nextEnemyId++,
                X = x,
                Y = y,
                Kind = kind,
                State = RuinsEnemyState.Chase,
                AnimationTime = (float) (NextRandomUInt() % 628) / 100f,
                AttackCooldown = 0.45f + (NextRandomUInt() % 50) / 100f,
                InvulnerableTimer = 0.12f,
                SpawnTimer = 0.22f
            };

            switch (kind)
            {
                case RuinsEnemyKind.Bat:
                    enemy.MaxHealth = 1 + (d >= 2 ? 1 : 0);
                    enemy.Speed = 152f + d * 7f;
                    enemy.Radius = 11f;
                    enemy.ScoreValue = 12;
                    enemy.ContactDamage = 1;
                    break;
                case RuinsEnemyKind.Eye:
                    enemy.MaxHealth = 2 + d / 3;
                    enemy.Speed = 62f + d * 3f;
                    enemy.Radius = 14f;
                    enemy.ScoreValue = 20;
                    enemy.ContactDamage = 1;
                    break;
                case RuinsEnemyKind.Slime:
                    enemy.MaxHealth = 3 + d / 2;
                    enemy.Speed = 74f + d * 4f;
                    enemy.Radius = 17f;
                    enemy.ScoreValue = 25;
                    enemy.ContactDamage = 1;
                    enemy.CanSplit = true;
                    break;
                case RuinsEnemyKind.Boss:
                    enemy.MaxHealth = 26 + d * 2;
                    enemy.Speed = 56f;
                    enemy.Radius = 34f;
                    enemy.ScoreValue = 500;
                    enemy.ContactDamage = 1;
                    enemy.IsBoss = true;
                    enemy.BossPhase = 1;
                    enemy.BossIntroTimer = 1.05f;
                    enemy.InvulnerableTimer = 1.05f;
                    enemy.AttackCooldown = 0.6f;
                    break;
                default:
                    enemy.MaxHealth = 2 + d / 2;
                    enemy.Speed = 92f + d * 5f;
                    enemy.Radius = 15f;
                    enemy.ScoreValue = 15;
                    enemy.ContactDamage = 1;
                    break;
            }

            enemy.Health = enemy.MaxHealth;
            float dx = PlayerX - enemy.X;
            float dy = PlayerY - enemy.Y;
            float len = (float) Math.Sqrt(dx * dx + dy * dy);
            enemy.FacingX = len > 0.01f ? dx / len : 1f;
            enemy.FacingY = len > 0.01f ? dy / len : 0f;
            _enemies.Add(enemy);
            Color color = EnemyAccent(kind);
            _effects.PortalSparkle(x, y, color, enemy.IsBoss ? 2.4f : 1.2f);
            _effects.Dust(x, y, enemy.IsBoss ? 2.4f : 0.9f);
            if (enemy.IsBoss)
            {
                _bannerText = "THE RUIN WARDEN AWAKENS";
                _bannerTimer = 1.9f;
                QueueSound("Boss-001");
                Shake(7f, 0.4f);
            }
            else
            {
                QueueSound("Enemy-002");
            }

            return enemy;
        }

        /// <summary>
        /// Enemies the accent using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <returns>The color</returns>
        private Color EnemyAccent(RuinsEnemyKind kind)
        {
            switch (kind)
            {
                case RuinsEnemyKind.Bat:
                    return new Color(170, 140, 255, 255);
                case RuinsEnemyKind.Eye:
                    return new Color(110, 220, 255, 255);
                case RuinsEnemyKind.Slime:
                    return new Color(104, 226, 196, 255);
                case RuinsEnemyKind.Boss:
                    return new Color(255, 92, 120, 255);
                default:
                    return new Color(255, 150, 120, 255);
            }
        }

        /// <summary>
        /// Updates the enemies using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateEnemies(float deltaTime)
        {
            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                RuinsEnemy enemy = _enemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                enemy.AnimationTime += deltaTime;
                if (enemy.AttackCooldown > 0f)
                {
                    enemy.AttackCooldown = Math.Max(0f, enemy.AttackCooldown - deltaTime);
                }

                if (enemy.StunTimer > 0f)
                {
                    enemy.StunTimer = Math.Max(0f, enemy.StunTimer - deltaTime);
                }

                if (enemy.HitFlash > 0f)
                {
                    enemy.HitFlash = Math.Max(0f, enemy.HitFlash - deltaTime);
                }

                if (enemy.InvulnerableTimer > 0f)
                {
                    enemy.InvulnerableTimer = Math.Max(0f, enemy.InvulnerableTimer - deltaTime);
                }

                if (enemy.SpawnTimer > 0f)
                {
                    enemy.SpawnTimer = Math.Max(0f, enemy.SpawnTimer - deltaTime);
                }

                if (enemy.IsBoss)
                {
                    UpdateBoss(enemy, deltaTime);
                }
                else if (enemy.StunTimer <= 0f)
                {
                    switch (enemy.Kind)
                    {
                        case RuinsEnemyKind.Bat:
                            UpdateBat(enemy, deltaTime);
                            break;
                        case RuinsEnemyKind.Eye:
                            UpdateEye(enemy, deltaTime);
                            break;
                        case RuinsEnemyKind.Slime:
                            UpdateSlime(enemy, deltaTime);
                            break;
                        default:
                            UpdateMushroom(enemy, deltaTime);
                            break;
                    }
                }

                if (enemy.State == RuinsEnemyState.Dead)
                {
                    continue;
                }

                // Knockback / impulse physics for every enemy.
                if (Math.Abs(enemy.KnockbackX) > 0.1f || Math.Abs(enemy.KnockbackY) > 0.1f)
                {
                    float kx = enemy.X;
                    float ky = enemy.Y;
                    MoveCircle(ref kx, ref ky, enemy.KnockbackX * deltaTime, enemy.KnockbackY * deltaTime,
                        enemy.Radius, enemy.Kind != RuinsEnemyKind.Bat, _roundActive ? _activeRoom : null);
                    enemy.X = kx;
                    enemy.Y = ky;
                    float decay = 1f - Math.Min(1f, 6.5f * deltaTime);
                    enemy.KnockbackX *= decay;
                    enemy.KnockbackY *= decay;
                }

                if (enemy.StunTimer > 0f && enemy.Kind != RuinsEnemyKind.Boss)
                {
                    enemy.State = RuinsEnemyState.Stunned;
                    enemy.VelocityX = 0f;
                    enemy.VelocityY = 0f;
                }
                else if (enemy.State == RuinsEnemyState.Stunned && enemy.StunTimer <= 0f)
                {
                    enemy.State = RuinsEnemyState.Chase;
                }

                // Face the player in the depth plane.
                float pdx = PlayerX - enemy.X;
                float pdy = PlayerY - enemy.Y;
                float pdist = (float) Math.Sqrt(pdx * pdx + pdy * pdy);
                if (pdist > 0.01f && enemy.Kind != RuinsEnemyKind.Boss)
                {
                    enemy.FacingX = pdx / pdist;
                    enemy.FacingY = pdy / pdist;
                }

                if (enemy.Kind != RuinsEnemyKind.Boss)
                {
                    enemy.X = BeatClamp(enemy.X, BoardX + enemy.Radius, BoardX + GridWidth * TileSize - enemy.Radius);
                    enemy.Y = BeatClamp(enemy.Y, BoardY + enemy.Radius, BoardY + GridHeight * TileSize - enemy.Radius);
                }

                if (pdist <= enemy.Radius + PlayerRadius && enemy.StunTimer <= 0f)
                {
                    DamagePlayer(enemy.ContactDamage, enemy.X, enemy.Y);
                    if (Screen != RuinsScreen.Playing)
                    {
                        return;
                    }
                }
            }

            ApplyEnemySeparation();
            _enemies.RemoveAll(e => !e.IsAlive);
        }

        /// <summary>
        /// Applies the enemy separation
        /// </summary>
        private void ApplyEnemySeparation()
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                RuinsEnemy a = _enemies[i];
                if (!a.IsAlive || a.IsBoss)
                {
                    continue;
                }

                for (int j = i + 1; j < _enemies.Count; j++)
                {
                    RuinsEnemy b = _enemies[j];
                    if (!b.IsAlive)
                    {
                        continue;
                    }

                    float dx = b.X - a.X;
                    float dy = b.Y - a.Y;
                    float dist = (float) Math.Sqrt(dx * dx + dy * dy);
                    float min = (a.Radius + b.Radius) * 0.9f;
                    if (dist >= min || dist <= 0.001f)
                    {
                        continue;
                    }

                    float push = (min - dist) * 0.5f;
                    float nx = dx / dist;
                    float ny = dy / dist;
                    float ax = a.X - nx * push;
                    float ay = a.Y - ny * push;
                    float bx = b.X + nx * push;
                    float by = b.Y + ny * push;
                    if (!IsColliding(ax, ay, a.Radius, a.Kind != RuinsEnemyKind.Bat))
                    {
                        a.X = ax;
                        a.Y = ay;
                    }

                    if (!IsColliding(bx, by, b.Radius, b.Kind != RuinsEnemyKind.Bat))
                    {
                        b.X = bx;
                        b.Y = by;
                    }
                }
            }
        }

        /// <summary>
        /// Moves the enemy toward using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="targetX">The target</param>
        /// <param name="targetY">The target</param>
        /// <param name="speed">The speed</param>
        /// <param name="deltaTime">The delta time</param>
        /// <param name="includeObstacles">The include obstacles</param>
        private void MoveEnemyToward(RuinsEnemy enemy, float targetX, float targetY, float speed, float deltaTime,
            bool includeObstacles)
        {
            float dx = targetX - enemy.X;
            float dy = targetY - enemy.Y;
            float len = (float) Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.01f)
            {
                return;
            }

            float vx = dx / len * speed;
            float vy = dy / len * speed;
            float px = enemy.X;
            float py = enemy.Y;
            MoveCircle(ref px, ref py, vx * deltaTime, vy * deltaTime, enemy.Radius, includeObstacles,
                _roundActive ? _activeRoom : null);
            enemy.VelocityX = px - enemy.X;
            enemy.VelocityY = py - enemy.Y;
            enemy.X = px;
            enemy.Y = py;
        }

        /// <summary>
        /// Updates the mushroom using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateMushroom(RuinsEnemy enemy, float deltaTime)
        {
            float dx = PlayerX - enemy.X;
            float dy = PlayerY - enemy.Y;
            float dist = (float) Math.Sqrt(dx * dx + dy * dy);
            if (enemy.State == RuinsEnemyState.Windup)
            {
                enemy.StateTimer -= deltaTime;
                if (enemy.StateTimer <= 0f)
                {
                    enemy.State = RuinsEnemyState.Attack;
                    enemy.StateTimer = 0.26f;
                    float len = Math.Max(0.001f, dist);
                    enemy.VelocityX = dx / len * 260f;
                    enemy.VelocityY = dy / len * 260f;
                    QueueSound("Enemy-001");
                }

                return;
            }

            if (enemy.State == RuinsEnemyState.Attack)
            {
                enemy.StateTimer -= deltaTime;
                float nx = enemy.X;
                float ny = enemy.Y;
                MoveCircle(ref nx, ref ny, enemy.VelocityX * deltaTime, enemy.VelocityY * deltaTime, enemy.Radius, true,
                    _roundActive ? _activeRoom : null);
                enemy.X = nx;
                enemy.Y = ny;
                if (enemy.StateTimer <= 0f)
                {
                    enemy.State = RuinsEnemyState.Recover;
                    enemy.StateTimer = 0.36f;
                    enemy.AttackCooldown = 1.25f;
                }

                return;
            }

            if (enemy.State == RuinsEnemyState.Recover)
            {
                enemy.StateTimer -= deltaTime;
                if (enemy.StateTimer <= 0f)
                {
                    enemy.State = RuinsEnemyState.Chase;
                }

                return;
            }

            if (dist <= 96f && enemy.AttackCooldown <= 0f)
            {
                enemy.State = RuinsEnemyState.Windup;
                enemy.StateTimer = 0.42f;
                enemy.VelocityX = 0f;
                enemy.VelocityY = 0f;
                _effects.PortalSparkle(enemy.X, enemy.Y - 18f, new Color(255, 160, 130, 255), 0.35f);
                return;
            }

            MoveEnemyToward(enemy, PlayerX, PlayerY, enemy.Speed, deltaTime, true);
            enemy.State = RuinsEnemyState.Chase;
        }

        /// <summary>
        /// Updates the bat using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateBat(RuinsEnemy enemy, float deltaTime)
        {
            float dx = PlayerX - enemy.X;
            float dy = PlayerY - enemy.Y;
            float dist = (float) Math.Sqrt(dx * dx + dy * dy);
            if (enemy.State == RuinsEnemyState.Windup)
            {
                enemy.StateTimer -= deltaTime;
                if (enemy.StateTimer <= 0f)
                {
                    enemy.State = RuinsEnemyState.Attack;
                    enemy.StateTimer = 0.3f;
                    float len = Math.Max(0.001f, dist);
                    enemy.VelocityX = dx / len * 330f;
                    enemy.VelocityY = dy / len * 330f;
                    QueueSound("Enemy-002");
                }

                return;
            }

            if (enemy.State == RuinsEnemyState.Attack)
            {
                enemy.StateTimer -= deltaTime;
                float nx = enemy.X;
                float ny = enemy.Y;
                MoveCircle(ref nx, ref ny, enemy.VelocityX * deltaTime, enemy.VelocityY * deltaTime, enemy.Radius, false,
                    _roundActive ? _activeRoom : null);
                enemy.X = nx;
                enemy.Y = ny;
                if (enemy.StateTimer <= 0f)
                {
                    enemy.State = RuinsEnemyState.Recover;
                    enemy.StateTimer = 0.32f;
                    enemy.AttackCooldown = 0.85f;
                }

                return;
            }

            if (enemy.State == RuinsEnemyState.Recover)
            {
                enemy.StateTimer -= deltaTime;
                if (enemy.StateTimer <= 0f)
                {
                    enemy.State = RuinsEnemyState.Chase;
                }

                return;
            }

            if (dist < 96f && enemy.AttackCooldown <= 0f)
            {
                enemy.State = RuinsEnemyState.Windup;
                enemy.StateTimer = 0.24f;
                _effects.PortalSparkle(enemy.X, enemy.Y, new Color(190, 150, 255, 255), 0.35f);
                return;
            }

            float dirLen = Math.Max(0.001f, dist);
            float dirX = dx / dirLen;
            float dirY = dy / dirLen;
            float perpX = -dirY;
            float perpY = dirX;
            float orbit = (float) Math.Sin(enemy.AnimationTime * 6.5f + enemy.Id * 0.7f) * enemy.Speed * 0.62f;
            float vx = dirX * enemy.Speed + perpX * orbit;
            float vy = dirY * enemy.Speed + perpY * orbit;
            float px = enemy.X;
            float py = enemy.Y;
            MoveCircle(ref px, ref py, vx * deltaTime, vy * deltaTime, enemy.Radius, false,
                _roundActive ? _activeRoom : null);
            enemy.VelocityX = vx;
            enemy.VelocityY = vy;
            enemy.X = px;
            enemy.Y = py;
            enemy.State = RuinsEnemyState.Chase;
        }

        /// <summary>
        /// Updates the eye using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateEye(RuinsEnemy enemy, float deltaTime)
        {
            float dx = PlayerX - enemy.X;
            float dy = PlayerY - enemy.Y;
            float dist = (float) Math.Sqrt(dx * dx + dy * dy);
            if (enemy.State == RuinsEnemyState.Windup)
            {
                enemy.StateTimer -= deltaTime;
                if (enemy.StateTimer <= 0f)
                {
                    FireEyeVolley(enemy, dx, dy, dist);
                    enemy.State = RuinsEnemyState.Recover;
                    enemy.StateTimer = 0.32f;
                    enemy.AttackCooldown = 1.7f + (NextRandomUInt() % 50) / 100f - _dungeonIndex * 0.07f;
                }

                return;
            }

            if (enemy.State == RuinsEnemyState.Recover)
            {
                enemy.StateTimer -= deltaTime;
                if (enemy.StateTimer <= 0f)
                {
                    enemy.State = RuinsEnemyState.Chase;
                }

                return;
            }

            if (enemy.AttackCooldown <= 0f && dist < 520f)
            {
                enemy.State = RuinsEnemyState.Windup;
                enemy.StateTimer = 0.44f - Math.Min(0.15f, _dungeonIndex * 0.025f);
                _effects.PortalSparkle(enemy.X, enemy.Y, new Color(100, 220, 255, 255), 0.6f);
                return;
            }

            float targetX = PlayerX;
            float targetY = PlayerY;
            if (dist < 178f)
            {
                targetX = enemy.X - dx;
                targetY = enemy.Y - dy;
            }
            else if (dist < 274f)
            {
                float len = Math.Max(0.001f, dist);
                targetX = enemy.X - dy / len * 70f;
                targetY = enemy.Y + dx / len * 70f;
            }

            MoveEnemyToward(enemy, targetX, targetY, enemy.Speed, deltaTime, false);
            enemy.State = RuinsEnemyState.Chase;
        }

        /// <summary>
        /// Fires the eye volley using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        /// <param name="dist">The dist</param>
        private void FireEyeVolley(RuinsEnemy enemy, float dx, float dy, float dist)
        {
            float baseAngle = (float) Math.Atan2(dy, dx);
            int shots = _dungeonIndex >= 3 ? 3 : 1;
            float spread = 0.22f;
            for (int i = 0; i < shots; i++)
            {
                float angle = baseAngle + (i - (shots - 1) * 0.5f) * spread;
                float speed = 236f + _dungeonIndex * 8f;
                _shots.Add(new RuinsShot
                {
                    X = enemy.X + (float) Math.Cos(angle) * (enemy.Radius + 4f),
                    Y = enemy.Y + (float) Math.Sin(angle) * (enemy.Radius + 4f),
                    Vx = (float) Math.Cos(angle) * speed,
                    Vy = (float) Math.Sin(angle) * speed,
                    Life = 3.6f,
                    Hostile = true,
                    Damage = 1,
                    Radius = 6f,
                    SpriteIndex = 7
                });
            }

            _effects.PortalSparkle(enemy.X, enemy.Y, new Color(110, 220, 255, 255), 0.9f);
            QueueSound("Hit-001");
        }

        /// <summary>
        /// Updates the slime using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateSlime(RuinsEnemy enemy, float deltaTime)
        {
            float dx = PlayerX - enemy.X;
            float dy = PlayerY - enemy.Y;
            float dist = (float) Math.Sqrt(dx * dx + dy * dy);
            float hopDuration = enemy.IsSmall ? 0.32f : 0.4f;
            float hopHeight = enemy.IsSmall ? 14f : 22f;
            if (enemy.State == RuinsEnemyState.Windup)
            {
                enemy.StateTimer -= deltaTime;
                enemy.HopZ = 0f;
                if (enemy.StateTimer <= 0f)
                {
                    enemy.State = RuinsEnemyState.Attack;
                    enemy.StateTimer = hopDuration;
                    enemy.HopClock = 0f;
                    float len = Math.Max(0.001f, dist);
                    float speed = enemy.IsSmall ? 225f : 195f;
                    enemy.VelocityX = dx / len * speed;
                    enemy.VelocityY = dy / len * speed;
                    QueueSound("Enemy-001");
                }

                return;
            }

            if (enemy.State == RuinsEnemyState.Attack)
            {
                enemy.StateTimer -= deltaTime;
                enemy.HopClock += deltaTime;
                float progress = 1f - Math.Max(0f, enemy.StateTimer) / hopDuration;
                enemy.HopZ = (float) Math.Sin(BeatClamp(progress, 0f, 1f) * Math.PI) * hopHeight;
                float nx = enemy.X;
                float ny = enemy.Y;
                MoveCircle(ref nx, ref ny, enemy.VelocityX * deltaTime, enemy.VelocityY * deltaTime, enemy.Radius, true,
                    _roundActive ? _activeRoom : null);
                enemy.X = nx;
                enemy.Y = ny;
                if (enemy.StateTimer <= 0f)
                {
                    enemy.HopZ = 0f;
                    enemy.State = RuinsEnemyState.Recover;
                    enemy.StateTimer = 0.28f;
                    enemy.AttackCooldown = 0.85f;
                    _effects.Dust(enemy.X, enemy.Y, 0.8f);
                }

                return;
            }

            if (enemy.State == RuinsEnemyState.Recover)
            {
                enemy.StateTimer -= deltaTime;
                if (enemy.StateTimer <= 0f)
                {
                    enemy.State = RuinsEnemyState.Chase;
                }

                return;
            }

            if (dist < 230f && enemy.AttackCooldown <= 0f)
            {
                enemy.State = RuinsEnemyState.Windup;
                enemy.StateTimer = enemy.IsSmall ? 0.24f : 0.34f;
                enemy.VelocityX = 0f;
                enemy.VelocityY = 0f;
                return;
            }

            MoveEnemyToward(enemy, PlayerX, PlayerY, enemy.Speed * 0.72f, deltaTime, true);
            enemy.State = RuinsEnemyState.Chase;
        }

        /// <summary>
        /// Updates the boss using the specified boss
        /// </summary>
        /// <param name="boss">The boss</param>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateBoss(RuinsEnemy boss, float deltaTime)
        {
            float dx = PlayerX - boss.X;
            float dy = PlayerY - boss.Y;
            float dist = (float) Math.Sqrt(dx * dx + dy * dy);
            if (dist > 0.01f)
            {
                boss.FacingX = dx / dist;
                boss.FacingY = dy / dist;
            }

            if (boss.BossIntroTimer > 0f)
            {
                boss.BossIntroTimer -= deltaTime;
                boss.InvulnerableTimer = 0.12f;
                boss.VelocityX = 0f;
                boss.VelocityY = 0f;
                if (boss.BossIntroTimer <= 0f)
                {
                    boss.AttackCooldown = 0.45f;
                    boss.State = RuinsEnemyState.Chase;
                    _bannerText = "RUIN WARDEN - PHASE 1";
                    _bannerTimer = 1.3f;
                    QueueSound("Boss-001");
                    Shake(5f, 0.3f);
                }

                return;
            }

            int phase = boss.HealthRatio > 0.66f ? 1 : boss.HealthRatio > 0.33f ? 2 : 3;
            if (phase > boss.BossPhase)
            {
                boss.BossPhase = phase;
                boss.AttackCooldown = 0.3f;
                boss.State = RuinsEnemyState.Recover;
                boss.StateTimer = 0.45f;
                boss.VelocityX = 0f;
                boss.VelocityY = 0f;
                _bannerText = phase == 2 ? "RUIN WARDEN - PHASE 2" : "RUIN WARDEN ENRAGED";
                _bannerTimer = 1.4f;
                QueueSound("Boss-001");
                Shake(phase == 2 ? 7f : 9f, 0.4f);
                _effects.Shockwave(boss.X, boss.Y, phase == 2 ? 90f : 120f, new Color(255, 100, 110, 255));
            }

            if (boss.State == RuinsEnemyState.Windup)
            {
                boss.StateTimer -= deltaTime;
                boss.VelocityX = 0f;
                boss.VelocityY = 0f;
                if (boss.StateTimer <= 0f)
                {
                    ExecuteBossPattern(boss, dx, dy, dist);
                }

                return;
            }

            if (boss.State == RuinsEnemyState.Dash)
            {
                boss.StateTimer -= deltaTime;
                float bx = boss.X;
                float by = boss.Y;
                MoveCircle(ref bx, ref by, boss.VelocityX * deltaTime, boss.VelocityY * deltaTime, boss.Radius, true,
                    _roundActive ? _activeRoom : null);
                bool blocked = Math.Abs(bx - boss.X) < 0.01f && Math.Abs(by - boss.Y) < 0.01f;
                boss.X = bx;
                boss.Y = by;
                if (blocked || boss.StateTimer <= 0f)
                {
                    if (blocked)
                    {
                        _effects.Dust(boss.X, boss.Y, 2f);
                        Shake(5f, 0.18f);
                    }

                    boss.State = RuinsEnemyState.Recover;
                    boss.StateTimer = boss.BossPhase >= 3 ? 0.35f : 0.5f;
                    boss.VelocityX = 0f;
                    boss.VelocityY = 0f;
                    boss.AttackCooldown = boss.BossPhase >= 3 ? 0.48f : boss.BossPhase == 2 ? 0.72f : 0.95f;
                }

                return;
            }

            if (boss.State == RuinsEnemyState.Attack || boss.State == RuinsEnemyState.Recover)
            {
                boss.StateTimer -= deltaTime;
                if (boss.StateTimer <= 0f)
                {
                    boss.State = RuinsEnemyState.Chase;
                }

                return;
            }

            if (boss.AttackCooldown <= 0f)
            {
                RuinsBossPattern pattern = ChooseBossPattern(boss, dist);
                boss.BossPattern = pattern;
                boss.State = RuinsEnemyState.Windup;
                boss.StateTimer = pattern == RuinsBossPattern.Charge ? 0.55f :
                    pattern == RuinsBossPattern.Volley ? 0.5f :
                    pattern == RuinsBossPattern.Slam ? 0.66f : 0.6f;
                boss.StateTimer = Math.Max(0.3f, boss.StateTimer - (boss.BossPhase - 1) * 0.07f);
                _effects.PortalSparkle(boss.X, boss.Y, new Color(255, 90, 110, 255), 1.2f);
                QueueSound("Enemy-001");
                return;
            }

            if (dist > 100f)
            {
                float speed = boss.Speed * (boss.BossPhase == 3 ? 1.55f : boss.BossPhase == 2 ? 1.3f : 1f);
                MoveEnemyToward(boss, PlayerX, PlayerY, speed, deltaTime, true);
            }
            else
            {
                boss.VelocityX = 0f;
                boss.VelocityY = 0f;
            }

            boss.State = RuinsEnemyState.Chase;
        }

        /// <summary>
        /// Chooses the boss pattern using the specified boss
        /// </summary>
        /// <param name="boss">The boss</param>
        /// <param name="dist">The dist</param>
        /// <returns>The pattern</returns>
        private RuinsBossPattern ChooseBossPattern(RuinsEnemy boss, float dist)
        {
            int index = boss.BossPatternIndex++;
            if (boss.BossPhase >= 2 && index % 5 == 4)
            {
                return RuinsBossPattern.Summon;
            }

            RuinsBossPattern pattern;
            int mod = index % 3;
            if (mod == 0)
            {
                pattern = RuinsBossPattern.Charge;
            }
            else if (mod == 1)
            {
                pattern = RuinsBossPattern.Volley;
            }
            else
            {
                pattern = RuinsBossPattern.Slam;
            }

            if (pattern == RuinsBossPattern.Slam && dist > 180f)
            {
                pattern = RuinsBossPattern.Volley;
            }

            return pattern;
        }

        /// <summary>
        /// Executes the boss pattern using the specified boss
        /// </summary>
        /// <param name="boss">The boss</param>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        /// <param name="dist">The dist</param>
        private void ExecuteBossPattern(RuinsEnemy boss, float dx, float dy, float dist)
        {
            switch (boss.BossPattern)
            {
                case RuinsBossPattern.Charge:
                {
                    float len = Math.Max(0.001f, dist);
                    float speed = 330f + boss.BossPhase * 55f;
                    boss.VelocityX = dx / len * speed;
                    boss.VelocityY = dy / len * speed;
                    boss.State = RuinsEnemyState.Dash;
                    boss.StateTimer = 0.52f;
                    _effects.Dust(boss.X, boss.Y, 2.2f);
                    Shake(4f, 0.18f);
                    QueueSound("Enemy-002");
                    break;
                }
                case RuinsBossPattern.Volley:
                {
                    int count = 6 + (boss.BossPhase - 1) * 2;
                    float speed = 185f + boss.BossPhase * 20f;
                    float offset = (boss.BossPatternIndex * 0.4f);
                    for (int i = 0; i < count; i++)
                    {
                        float angle = offset + i * (float) (Math.PI * 2.0 / count);
                        _shots.Add(new RuinsShot
                        {
                            X = boss.X + (float) Math.Cos(angle) * (boss.Radius + 6f),
                            Y = boss.Y + (float) Math.Sin(angle) * (boss.Radius + 6f),
                            Vx = (float) Math.Cos(angle) * speed,
                            Vy = (float) Math.Sin(angle) * speed,
                            Life = 3.8f,
                            Hostile = true,
                            Damage = 1,
                            Radius = 6f,
                            SpriteIndex = 6
                        });
                    }

                    _effects.Shockwave(boss.X, boss.Y, 70f, new Color(255, 120, 140, 255));
                    Shake(5f, 0.2f);
                    QueueSound("Hit-001");
                    boss.State = RuinsEnemyState.Recover;
                    boss.StateTimer = 0.5f;
                    boss.AttackCooldown = boss.BossPhase >= 3 ? 0.5f : boss.BossPhase == 2 ? 0.72f : 0.95f;
                    break;
                }
                case RuinsBossPattern.Slam:
                {
                    float radius = 108f + boss.BossPhase * 18f;
                    if (dist <= radius + PlayerRadius)
                    {
                        DamagePlayer(1, boss.X, boss.Y);
                        if (Screen != RuinsScreen.Playing)
                        {
                            return;
                        }
                    }

                    _effects.Shockwave(boss.X, boss.Y, radius, new Color(255, 140, 96, 255));
                    Shake(8f + boss.BossPhase * 2f, 0.3f);
                    TriggerHitstop(0.04f);
                    QueueSound("Hit-002");
                    boss.State = RuinsEnemyState.Recover;
                    boss.StateTimer = 0.55f;
                    boss.AttackCooldown = boss.BossPhase >= 3 ? 0.5f : boss.BossPhase == 2 ? 0.72f : 0.95f;
                    break;
                }
                default:
                {
                    int adds = boss.BossPhase >= 3 ? 3 : 2;
                    float minX = _activeRoom != null ? _activeRoom.WorldX + 30f : BoardX + 30f;
                    float maxX = _activeRoom != null ? _activeRoom.WorldRight - 30f : ArenaRight - 30f;
                    float minY = _activeRoom != null ? _activeRoom.WorldY + 30f : BoardY + 30f;
                    float maxY = _activeRoom != null ? _activeRoom.WorldBottom - 30f : ArenaBottom - 30f;
                    for (int i = 0; i < adds; i++)
                    {
                        float angle = i * (float) (Math.PI * 2.0 / adds) + boss.AnimationTime;
                        float px = boss.X + (float) Math.Cos(angle) * 74f;
                        float py = boss.Y + (float) Math.Sin(angle) * 54f;
                        px = BeatClamp(px, minX, maxX);
                        py = BeatClamp(py, minY, maxY);
                        AddPendingSpawn(i % 2 == 0 ? RuinsEnemyKind.Mushroom : RuinsEnemyKind.Bat, px, py, 0.1f + i * 0.16f);
                    }

                    _effects.PortalSparkle(boss.X, boss.Y, new Color(255, 100, 120, 255), 1.8f);
                    QueueSound("Enemy-002");
                    boss.State = RuinsEnemyState.Recover;
                    boss.StateTimer = 0.5f;
                    boss.AttackCooldown = boss.BossPhase >= 3 ? 0.5f : 0.72f;
                    break;
                }
            }
        }

        /// <summary>
        /// Updates the shots using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateShots(float deltaTime)
        {
            for (int i = _shots.Count - 1; i >= 0; i--)
            {
                RuinsShot shot = _shots[i];
                shot.Life -= deltaTime;
                if (shot.Life <= 0f || !_map.IsFloorWorld(shot.X, shot.Y))
                {
                    _effects.PortalSparkle(shot.X, shot.Y, shot.Hostile
                        ? new Color(255, 110, 120, 255)
                        : new Color(170, 236, 255, 255), 0.35f);
                    _shots.RemoveAt(i);
                    continue;
                }

                float speed = (float) Math.Sqrt(shot.Vx * shot.Vx + shot.Vy * shot.Vy);
                int steps = Math.Max(1, (int) Math.Ceiling(speed * deltaTime / 7f));
                float stepX = shot.Vx * deltaTime / steps;
                float stepY = shot.Vy * deltaTime / steps;
                bool removed = false;
                for (int s = 0; s < steps; s++)
                {
                    float nx = shot.X + stepX;
                    float ny = shot.Y + stepY;
                    if (IsColliding(nx, ny, shot.Radius, true))
                    {
                        _effects.PortalSparkle(shot.X, shot.Y, shot.Hostile
                            ? new Color(255, 110, 120, 255)
                            : new Color(170, 236, 255, 255), 0.5f);
                        _shots.RemoveAt(i);
                        removed = true;
                        break;
                    }

                    shot.X = nx;
                    shot.Y = ny;
                    if (shot.Hostile)
                    {
                        float pdx = PlayerX - shot.X;
                        float pdy = PlayerY - shot.Y;
                        float hitDist = shot.Radius + PlayerRadius;
                        if (pdx * pdx + pdy * pdy <= hitDist * hitDist)
                        {
                            DamagePlayer(shot.Damage, shot.X, shot.Y);
                            _shots.RemoveAt(i);
                            removed = true;
                            break;
                        }
                    }
                    else
                    {
                        bool hit = false;
                        for (int e = 0; e < _enemies.Count; e++)
                        {
                            RuinsEnemy enemy = _enemies[e];
                            if (!enemy.IsAlive)
                            {
                                continue;
                            }

                            float edx = enemy.X - shot.X;
                            float edy = enemy.Y - shot.Y;
                            float hitDist = shot.Radius + enemy.Radius;
                            if (edx * edx + edy * edy > hitDist * hitDist)
                            {
                                continue;
                            }

                            float angle = (float) (Math.Atan2(shot.Vy, shot.Vx) * 180.0 / Math.PI);
                            DamageEnemy(enemy, shot.Damage, 140f, angle, false, null);
                            hit = true;
                            break;
                        }

                        if (!hit)
                        {
                            for (int b = 0; b < _map.Breakables.Count; b++)
                            {
                                RuinsBreakable breakable = _map.Breakables[b];
                                if (!breakable.Alive)
                                {
                                    continue;
                                }

                                float bdx = breakable.X - shot.X;
                                float bdy = breakable.Y - shot.Y;
                                float hitDist = shot.Radius + breakable.Radius;
                                if (bdx * bdx + bdy * bdy <= hitDist * hitDist)
                                {
                                    DamageBreakable(breakable, shot.Damage);
                                    hit = true;
                                    break;
                                }
                            }
                        }

                        if (hit)
                        {
                            _shots.RemoveAt(i);
                            removed = true;
                            break;
                        }
                    }
                }

                if (removed || Screen != RuinsScreen.Playing)
                {
                    if (Screen != RuinsScreen.Playing)
                    {
                        return;
                    }
                }
            }
        }

        /// <summary>
        /// Updates the pickups using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdatePickups(float deltaTime)
        {
            for (int i = _pickups.Count - 1; i >= 0; i--)
            {
                RuinsPickup pickup = _pickups[i];
                pickup.Age += deltaTime;
                if (!pickup.IsActive)
                {
                    _pickups.RemoveAt(i);
                    continue;
                }

                float dx = PlayerX - pickup.X;
                float dy = PlayerY - pickup.Y;
                float dist = (float) Math.Sqrt(dx * dx + dy * dy);
                if (dist < 108f && dist > 0.1f)
                {
                    float pull = (1f - dist / 108f) * 520f;
                    pickup.Vx += dx / dist * pull * deltaTime;
                    pickup.Vy += dy / dist * pull * deltaTime;
                }

                pickup.Vx *= 1f - Math.Min(1f, 3.5f * deltaTime);
                pickup.Vy *= 1f - Math.Min(1f, 3.5f * deltaTime);
                float nx = pickup.X + pickup.Vx * deltaTime;
                float ny = pickup.Y + pickup.Vy * deltaTime;
                if (!IsColliding(nx, ny, 8f, true))
                {
                    pickup.X = nx;
                    pickup.Y = ny;
                }
                else
                {
                    pickup.Vx = 0f;
                    pickup.Vy = 0f;
                }

                if (dist <= 30f)
                {
                    CollectPickup(pickup);
                    _pickups.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Collects the pickup using the specified pickup
        /// </summary>
        /// <param name="pickup">The pickup</param>
        private void CollectPickup(RuinsPickup pickup)
        {
            pickup.Collected = true;
            if (pickup.Kind == RuinsPickupKind.Heart)
            {
                Health = Math.Min(MaxHealth, Health + 1);
                _effects.FloatingText(PlayerX, PlayerY - 26f, "+1 HP", new Color(150, 255, 180, 255), 1f, 0.75f);
            }
            else if (pickup.Kind == RuinsPickupKind.Potion)
            {
                Potions++;
                _effects.FloatingText(PlayerX, PlayerY - 26f, "+1 POTION", new Color(255, 170, 220, 255), 1f, 0.8f);
            }
            else
            {
                AddScore(10);
                _effects.FloatingText(PlayerX, PlayerY - 26f, "+10", new Color(255, 228, 130, 255), 0.9f, 0.65f);
            }

            _effects.PortalSparkle(pickup.X, pickup.Y, new Color(255, 232, 170, 255), 0.7f);
            QueueSound("Take-001");
        }

        /// <summary>
        /// Spawns the pickup using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="scatter">The scatter</param>
        /// <returns>The pickup</returns>
        private RuinsPickup SpawnPickup(RuinsPickupKind kind, float x, float y, bool scatter = true)
        {
            RuinsPickup pickup = new RuinsPickup
            {
                X = x,
                Y = y,
                Kind = kind,
                Lifetime = 24f
            };
            if (scatter)
            {
                float angle = (float) (NextRandomUInt() % 628) / 100f;
                float speed = 40f + NextRandomUInt() % 60;
                pickup.Vx = (float) Math.Cos(angle) * speed;
                pickup.Vy = (float) Math.Sin(angle) * speed;
            }

            _pickups.Add(pickup);
            return pickup;
        }

        /// <summary>
        /// Updates the breakables using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateBreakables(float deltaTime)
        {
            for (int i = 0; i < _map.Breakables.Count; i++)
            {
                RuinsBreakable breakable = _map.Breakables[i];
                if (breakable.HitFlash > 0f)
                {
                    breakable.HitFlash = Math.Max(0f, breakable.HitFlash - deltaTime);
                }
            }
        }

        /// <summary>
        /// Clears the encounter
        /// </summary>
        private void ClearEncounter()
        {
            RuinsRoom room = _activeRoom;
            _roundActive = false;
            _activeRoom = null;
            _clearedRounds++;
            Wave = Math.Min(TotalRounds, _clearedRounds + 1);
            _hitComboHits = 0;
            _hitComboTimer = 0f;
            if (room != null)
            {
                float cx = room.CenterWorldX;
                float cy = room.CenterWorldY;
                SpawnPickup(RuinsPickupKind.Heart, cx, cy, false);
                SpawnPickup(RuinsPickupKind.Coin, cx - 17f, cy + 9f, true);
                SpawnPickup(RuinsPickupKind.Coin, cx + 17f, cy - 8f, true);
                _effects.Shockwave(cx, cy, 74f, _dungeonDef.Accent);
            }

            QueueSound("Accept-001");
            if (_clearedRounds >= TotalRounds)
            {
                _exitOpen = true;
                _bannerText = "ALL ROUNDS CLEARED - THE EXIT PORTAL IS OPEN!";
                _bannerTimer = 2.4f;
                QueueSound("Portal-001");
                Shake(4f, 0.3f);
                _effects.Shockwave(_map.ExitWorldX, _map.ExitWorldY, 86f, new Color(255, 224, 140, 255));
            }
            else
            {
                _bannerText = "ROUND CLEARED - FIND THE NEXT CHAMBER";
                _bannerTimer = 2.4f;
            }
        }

        /// <summary>
        /// Adds the enemy using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="health">The health</param>
        /// <param name="speed">The speed</param>
        internal void AddEnemy(float x, float y, int health = 2, float speed = 95f)
        {
            RuinsEnemy enemy = new RuinsEnemy
            {
                Id = _nextEnemyId++,
                X = x,
                Y = y,
                Kind = RuinsEnemyKind.Mushroom,
                Health = health,
                MaxHealth = Math.Max(1, health),
                Speed = speed,
                Radius = 15f,
                ScoreValue = 15
            };
            _enemies.Add(enemy);
        }

        /// <summary>
        /// Adds the pickup for test using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        internal void AddPickupForTest(RuinsPickupKind kind, float x, float y)
        {
            SpawnPickup(kind, x, y, false);
        }

        /// <summary>
        /// Adds the enemy for test using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="health">The health</param>
        /// <returns>The enemy</returns>
        internal RuinsEnemy AddEnemyForTest(RuinsEnemyKind kind, float x, float y, int? health = null)
        {
            RuinsEnemy enemy = SpawnEnemy(kind, x, y);
            enemy.SpawnTimer = 0f;
            enemy.InvulnerableTimer = 0f;
            enemy.BossIntroTimer = 0f;
            enemy.AttackCooldown = 0f;
            if (health.HasValue)
            {
                enemy.MaxHealth = Math.Max(1, health.Value);
                enemy.Health = enemy.MaxHealth;
            }

            return enemy;
        }

        /// <summary>
        /// Hits the breakable for test using the specified breakable
        /// </summary>
        /// <param name="breakable">The breakable</param>
        /// <param name="damage">The damage</param>
        /// <returns>The bool</returns>
        internal bool HitBreakableForTest(RuinsBreakable breakable, int damage)
        {
            return DamageBreakable(breakable, damage);
        }

        /// <summary>
        /// Damages the enemy for test using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="damage">The damage</param>
        /// <returns>The bool</returns>
        internal bool DamageEnemyForTest(RuinsEnemy enemy, int damage)
        {
            return DamageEnemy(enemy, damage, 0f, 0f, false, null);
        }
    }
}
