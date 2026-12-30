// --------------------------------------------------------------------------
//  File:TowerGame.Waves.cs
//  Alis: Tower Defense - Last Bastion - wave manager, spawn queue and boss waves
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.TowerDefense
{
    /// <summary>
    /// The tower game class
    /// </summary>
    public sealed partial class TowerGame
    {
        /// <summary>
        /// The spawn order
        /// </summary>
        private struct SpawnOrder
        {
            /// <summary>
            /// The kind
            /// </summary>
            public EnemyKind Kind;
            /// <summary>
            /// The spawn point
            /// </summary>
            public int SpawnPoint;
            /// <summary>
            /// The interval after
            /// </summary>
            public float IntervalAfter;
        }

        /// <summary>
        /// The spawn order
        /// </summary>
        private readonly List<SpawnOrder> _spawnQueue = new List<SpawnOrder>();
        /// <summary>
        /// The wave index
        /// </summary>
        private int _waveIndex;
        /// <summary>
        /// The preparation active
        /// </summary>
        private bool _preparationActive;
        /// <summary>
        /// The preparation timer
        /// </summary>
        private float _preparationTimer;
        /// <summary>
        /// The wave in progress
        /// </summary>
        private bool _waveInProgress;
        /// <summary>
        /// The spawn cursor
        /// </summary>
        private int _spawnCursor;
        /// <summary>
        /// The spawn timer
        /// </summary>
        private float _spawnTimer;
        /// <summary>
        /// The wave health multiplier
        /// </summary>
        private float _waveHealthMultiplier = 1f;
        /// <summary>
        /// The wave speed multiplier
        /// </summary>
        private float _waveSpeedMultiplier = 1f;
        /// <summary>
        /// The wave reward multiplier
        /// </summary>
        private float _waveRewardMultiplier = 1f;
        /// <summary>
        /// The waves cleared
        /// </summary>
        private int _wavesCleared;
        /// <summary>
        /// The all waves complete
        /// </summary>
        private bool _allWavesComplete;

        /// <summary>Gets total number of waves in the campaign.</summary>
        public int TotalWaves => WaveCatalog.Count;

        /// <summary>Gets one-based wave number currently active or preparing.</summary>
        public int WaveNumber => Math.Min(WaveCatalog.Count, _waveIndex + 1);

        /// <summary>Gets current wave definition.</summary>
        public WaveDef CurrentWave => WaveCatalog.Get(_waveIndex);

        /// <summary>Gets number of fully cleared waves.</summary>
        public int WavesCleared => _wavesCleared;

        /// <summary>Gets whether the game is in the preparation countdown between waves.</summary>
        public bool IsPreparing => _preparationActive;

        /// <summary>Gets remaining preparation seconds before automatic wave start.</summary>
        public float PreparationRemaining => Math.Max(0f, _preparationTimer);

        /// <summary>Gets whether a wave is currently spawning or has living enemies.</summary>
        public bool WaveInProgress => _waveInProgress;

        /// <summary>Gets whether all campaign waves have been cleared.</summary>
        public bool AllWavesComplete => _allWavesComplete;

        /// <summary>Gets pending enemies still in the spawn queue.</summary>
        public int PendingSpawnCount => _waveInProgress ? Math.Max(0, _spawnQueue.Count - _spawnCursor) : 0;

        /// <summary>Gets number of living enemies (dead/leaked animations excluded).</summary>
        public int AliveEnemyCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _enemies.Count; i++)
                {
                    if (_enemies[i].IsAlive)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>Gets pending + living enemies for HUD display.</summary>
        public int EnemiesRemaining => PendingSpawnCount + AliveEnemyCount;

        /// <summary>Gets the active boss enemy, or null.</summary>
        public EnemyEntity Boss
        {
            get
            {
                for (int i = 0; i < _enemies.Count; i++)
                {
                    EnemyEntity enemy = _enemies[i];
                    if (enemy.Kind == EnemyKind.Boss && enemy.IsAlive)
                    {
                        return enemy;
                    }
                }

                return null;
            }
        }

        /// <summary>Starts the next wave immediately during the preparation phase.</summary>
        /// <returns>True when a wave started.</returns>
        public bool StartWaveNow()
        {
            if (Screen != TowerScreen.Playing || _allWavesComplete || !_preparationActive)
            {
                return false;
            }

            _preparationTimer = 0f;
            StartWaveInternal();
            return true;
        }

        /// <summary>
        /// Resets the wave state for new run
        /// </summary>
        private void ResetWaveStateForNewRun()
        {
            _waveIndex = 0;
            _preparationActive = true;
            _preparationTimer = WaveCatalog.Get(0).PreparationSeconds;
            _waveInProgress = false;
            _allWavesComplete = false;
            _spawnQueue.Clear();
            _spawnCursor = 0;
            _spawnTimer = 0f;
            _waveHealthMultiplier = 1f;
            _waveSpeedMultiplier = 1f;
            _waveRewardMultiplier = 1f;
            _wavesCleared = 0;
        }

        /// <summary>
        /// Starts the wave internal
        /// </summary>
        private void StartWaveInternal()
        {
            if (_allWavesComplete)
            {
                return;
            }

            WaveDef def = WaveCatalog.Get(_waveIndex);
            _preparationActive = false;
            _preparationTimer = 0f;
            _waveInProgress = true;
            _waveHealthMultiplier = def.HealthMultiplier;
            _waveSpeedMultiplier = def.SpeedMultiplier;
            _waveRewardMultiplier = def.RewardMultiplier;
            _spawnQueue.Clear();
            _spawnCursor = 0;
            _spawnTimer = 0f;
            for (int g = 0; g < def.Groups.Count; g++)
            {
                WaveEnemyGroup group = def.Groups[g];
                for (int i = 0; i < group.Count; i++)
                {
                    _spawnQueue.Add(new SpawnOrder
                    {
                        Kind = group.Kind,
                        SpawnPoint = group.SpawnPoint,
                        IntervalAfter = group.Interval
                    });
                }
            }

            ShowBanner("WAVE " + def.Number + " - " + def.Name, 2.0f);
            QueueSound("sfx_wave_start");
            if (def.HasBoss)
            {
                ShowNotice("BOSS APPROACHES!", 2.6f);
            }
        }

        /// <summary>
        /// Updates the waves using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateWaves(float dt)
        {
            if (_allWavesComplete)
            {
                return;
            }

            if (_preparationActive)
            {
                _preparationTimer -= dt;
                if (_preparationTimer <= 0f)
                {
                    StartWaveInternal();
                }

                return;
            }

            if (!_waveInProgress || _spawnCursor >= _spawnQueue.Count)
            {
                return;
            }

            _spawnTimer -= dt;
            int emitted = 0;
            while (_spawnCursor < _spawnQueue.Count && _spawnTimer <= 0f && emitted < 10)
            {
                SpawnOrder order = _spawnQueue[_spawnCursor];
                _spawnCursor++;
                SpawnEnemyFromSpawn(order.Kind, order.SpawnPoint);
                _spawnTimer += Math.Max(0.12f, order.IntervalAfter);
                emitted++;
            }
        }

        /// <summary>
        /// Checks the wave completion
        /// </summary>
        private void CheckWaveCompletion()
        {
            if (Screen != TowerScreen.Playing || _allWavesComplete || _preparationActive || !_waveInProgress)
            {
                return;
            }

            if (_spawnCursor < _spawnQueue.Count || AliveEnemyCount > 0)
            {
                return;
            }

            WaveDef def = WaveCatalog.Get(_waveIndex);
            _waveInProgress = false;
            _wavesCleared++;
            AddGold(def.CompletionBonus);
            QueueSound("sfx_wave_clear");
            ShowBanner("WAVE " + def.Number + " CLEARED  +" + def.CompletionBonus + " GOLD", 2.0f);
            if (_waveIndex >= WaveCatalog.Count - 1)
            {
                _allWavesComplete = true;
                TriggerVictory();
                return;
            }

            _waveIndex++;
            _preparationActive = true;
            _preparationTimer = WaveCatalog.Get(_waveIndex).PreparationSeconds;
            _spawnQueue.Clear();
            _spawnCursor = 0;
            _spawnTimer = 0f;
        }

        /// <summary>
        /// Spawns the enemy from spawn using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="spawnPoint">The spawn point</param>
        /// <returns>The enemy</returns>
        private EnemyEntity SpawnEnemyFromSpawn(EnemyKind kind, int spawnPoint)
        {
            EnemyDef def = EnemyCatalog.Get(kind);
            GridPoint spawnCell = Map.GetSpawn(spawnPoint);
            float sx = Map.CellCenterX(spawnCell.X);
            float sy = Map.CellCenterY(spawnCell.Y);
            EnemyEntity enemy = new EnemyEntity
            {
                Id = _nextEnemyId++,
                Kind = kind,
                SpawnIndex = Math.Max(0, Math.Min(Map.SpawnPoints.Count - 1, spawnPoint)),
                X = sx,
                Y = sy,
                MaxHealth = (float) Math.Round(def.MaxHealth * _waveHealthMultiplier, 1),
                BaseSpeed = def.MoveSpeed,
                SpeedMultiplier = _waveSpeedMultiplier,
                RewardMultiplier = _waveRewardMultiplier,
                Radius = def.Radius,
                IsFlying = def.IsFlying,
                State = EnemyState.Idle,
                SpawnTimer = 0.22f,
                AnimationTime = 0f,
                AttackDuration = def.AttackDuration,
                SpecialTimer = kind == EnemyKind.Boss ? TowerConfig.BossSpecialInterval : 0f
            };
            enemy.Health = enemy.MaxHealth;
            AssignEnemyPath(enemy, true);
            _enemies.Add(enemy);
            _enemyById[enemy.Id] = enemy;
            _effects.ImpactSpark(enemy.X, enemy.Y, 90f, def.Accent, kind == EnemyKind.Boss ? 1.8f : 0.7f);
            if (kind == EnemyKind.Boss)
            {
                ShowBanner("BOSS - WARLORD OF TARTARUS", 2.2f);
                QueueSound("sfx_boss_roar");
                Shake(4f, 0.32f);
            }

            return enemy;
        }

        /// <summary>
        /// Assigns the enemy path using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="resetIndex">The reset index</param>
        private void AssignEnemyPath(EnemyEntity enemy, bool resetIndex)
        {
            if (enemy.IsFlying)
            {
                List<Vector2F> flyingPath = new List<Vector2F>
                {
                    new Vector2F(enemy.X, enemy.Y),
                    new Vector2F(Map.BaseCenterX, Map.BaseCenterY)
                };
                enemy.AssignPath(flyingPath, Map.NavigationVersion, resetIndex);
                return;
            }

            Map.WorldToCell(enemy.X, enemy.Y, out int startX, out int startY);
            if (!IsCellWalkableForEnemy(startX, startY))
            {
                FindNearestWalkableCell(enemy.X, enemy.Y, out startX, out startY);
            }

            List<Vector2F> path = Map.FindPathToBaseWorld(startX, startY);
            if (path.Count == 0)
            {
                // Defensive fallback; build validation prevents unreachable routes.
                path = new List<Vector2F>
                {
                    new Vector2F(enemy.X, enemy.Y),
                    new Vector2F(Map.CellCenterX(Map.BaseEntrance.X), Map.CellCenterY(Map.BaseEntrance.Y))
                };
            }
            else if (resetIndex && startX == (int) Math.Floor((enemy.X - Map.OriginX) / Map.TileSize) &&
                     startY == (int) Math.Floor((enemy.Y - Map.OriginY) / Map.TileSize))
            {
                // Start from the enemy's current continuous position for smooth corner turns.
                path[0] = new Vector2F(enemy.X, enemy.Y);
            }

            enemy.AssignPath(path, Map.NavigationVersion, resetIndex);
        }

        /// <summary>
        /// Ises the cell walkable for enemy using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        private bool IsCellWalkableForEnemy(int x, int y)
        {
            GridCell cell = Map.GetCell(x, y);
            return cell != null && cell.IsWalkable;
        }

        /// <summary>
        /// Finds the nearest walkable cell using the specified world x
        /// </summary>
        /// <param name="worldX">The world</param>
        /// <param name="worldY">The world</param>
        /// <param name="bestX">The best</param>
        /// <param name="bestY">The best</param>
        private void FindNearestWalkableCell(float worldX, float worldY, out int bestX, out int bestY)
        {
            Map.WorldToCell(worldX, worldY, out int cx, out int cy);
            bestX = Map.BaseEntrance.X;
            bestY = Map.BaseEntrance.Y;
            float bestDist = float.MaxValue;
            for (int radius = 0; radius <= 4; radius++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        int x = cx + dx;
                        int y = cy + dy;
                        GridCell cell = Map.GetCell(x, y);
                        if (cell == null || !cell.IsWalkable)
                        {
                            continue;
                        }

                        float px = Map.CellCenterX(x);
                        float py = Map.CellCenterY(y);
                        float ddx = px - worldX;
                        float ddy = py - worldY;
                        float dist = ddx * ddx + ddy * ddy;
                        if (dist < bestDist)
                        {
                            bestDist = dist;
                            bestX = x;
                            bestY = y;
                        }
                    }
                }

                if (bestDist < float.MaxValue)
                {
                    return;
                }
            }
        }

        /// <summary>Recomputes navigation routes for living ground enemies after a tower change.</summary>
        internal void RefreshEnemyPaths()
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity enemy = _enemies[i];
                if (!enemy.IsAlive || enemy.IsFlying)
                {
                    continue;
                }

                AssignEnemyPath(enemy, true);
            }
        }

        /// <summary>
        /// Spawns the enemy for test using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="spawnPoint">The spawn point</param>
        /// <returns>The enemy entity</returns>
        internal EnemyEntity SpawnEnemyForTest(EnemyKind kind, int spawnPoint = 0)
        {
            return SpawnEnemyFromSpawn(kind, spawnPoint);
        }

        /// <summary>
        /// Spawns the enemy at for test using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="worldX">The world</param>
        /// <param name="worldY">The world</param>
        /// <returns>The enemy</returns>
        internal EnemyEntity SpawnEnemyAtForTest(EnemyKind kind, float worldX, float worldY)
        {
            EnemyEntity enemy = SpawnEnemyFromSpawn(kind, 0);
            enemy.X = worldX;
            enemy.Y = worldY;
            enemy.State = EnemyState.Walking;
            enemy.SpawnTimer = 0f;
            enemy.SpecialTimer = kind == EnemyKind.Boss ? 5f : 0f;
            AssignEnemyPath(enemy, true);
            return enemy;
        }

        /// <summary>
        /// Jumps the to wave for test using the specified wave index
        /// </summary>
        /// <param name="waveIndex">The wave index</param>
        /// <param name="startImmediately">The start immediately</param>
        internal void JumpToWaveForTest(int waveIndex, bool startImmediately)
        {
            _waveIndex = Math.Max(0, Math.Min(WaveCatalog.Count - 1, waveIndex));
            _wavesCleared = _waveIndex;
            _spawnQueue.Clear();
            _spawnCursor = 0;
            _spawnTimer = 0f;
            _waveInProgress = false;
            _allWavesComplete = false;
            _preparationActive = true;
            _preparationTimer = WaveCatalog.Get(_waveIndex).PreparationSeconds;
            if (startImmediately)
            {
                _preparationTimer = 0f;
                StartWaveInternal();
            }
        }

        /// <summary>
        /// Clears the enemies for test
        /// </summary>
        internal void ClearEnemiesForTest()
        {
            _enemies.Clear();
            _enemyById.Clear();
        }

        /// <summary>
        /// Clears the spawn queue for test
        /// </summary>
        internal void ClearSpawnQueueForTest()
        {
            _spawnCursor = _spawnQueue.Count;
        }

        /// <summary>
        /// Clears the projectiles for test
        /// </summary>
        internal void ClearProjectilesForTest()
        {
            _projectiles.Clear();
        }

        /// <summary>
        /// Sets the wave prep for test using the specified seconds
        /// </summary>
        /// <param name="seconds">The seconds</param>
        internal void SetWavePrepForTest(float seconds)
        {
            _preparationActive = true;
            _waveInProgress = false;
            _preparationTimer = seconds;
        }
    }
}
