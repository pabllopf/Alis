// --------------------------------------------------------------------------
//  File:SurvivalGame.World.cs
//  Alis: WILDERNESS - The Last Survivor - chunk streaming, spawning and day/night events
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.Survival
{
    /// <summary>
    /// The survival game class
    /// </summary>
    public sealed partial class SurvivalGame
    {
        /// <summary>
        /// Ons the chunk loaded using the specified chunk
        /// </summary>
        /// <param name="chunk">The chunk</param>
        private void OnChunkLoaded(ChunkState chunk)
        {
            for (int i = 0; i < chunk.Resources.Count; i++)
            {
                ResourceNode node = chunk.Resources[i];
                node.Active = true;
                if (_resourceOverrides.TryGetValue(node.Id, out SavedResource saved))
                {
                    node.YieldsRemaining = Math.Max(0, Math.Min(node.MaxYields, saved.YieldsRemaining));
                    node.RespawnTimer = Math.Max(0f, saved.RespawnTimer);
                }

                if (!_activeResourceById.ContainsKey(node.Id))
                {
                    _activeResourceById[node.Id] = node;
                    _activeResources.Add(node);
                }
            }

            for (int i = 0; i < chunk.Animals.Count; i++)
            {
                AnimalEntity animal = chunk.Animals[i];
                if (animal.State == AnimalState.Dead)
                {
                    continue;
                }

                animal.Active = true;
                if (!_activeAnimals.Contains(animal))
                {
                    _activeAnimals.Add(animal);
                }
            }

            RefreshDynamicBlockedTiles();
        }

        /// <summary>
        /// Ons the chunk unloaded using the specified chunk
        /// </summary>
        /// <param name="chunk">The chunk</param>
        private void OnChunkUnloaded(ChunkState chunk)
        {
            for (int i = _activeResources.Count - 1; i >= 0; i--)
            {
                ResourceNode node = _activeResources[i];
                if (node.ChunkX == chunk.Cx && node.ChunkY == chunk.Cy)
                {
                    node.Active = false;
                    if (!string.IsNullOrEmpty(node.Id))
                    {
                        _activeResourceById.Remove(node.Id);
                    }

                    _activeResources.RemoveAt(i);
                }
            }

            for (int i = _activeAnimals.Count - 1; i >= 0; i--)
            {
                AnimalEntity animal = _activeAnimals[i];
                if (animal.ChunkX == chunk.Cx && animal.ChunkY == chunk.Cy)
                {
                    animal.Active = false;
                    _activeAnimals.RemoveAt(i);
                }
            }

            RefreshDynamicBlockedTiles();
        }

        /// <summary>
        /// Updates the chunks
        /// </summary>
        private void UpdateChunks()
        {
            _chunks.RefreshAround(_player.X, _player.Y, OnChunkLoaded, OnChunkUnloaded);
            UpdateDiscovery();
        }

        /// <summary>
        /// Marks the current chunk discovered
        /// </summary>
        private void MarkCurrentChunkDiscovered()
        {
            int cx = Math.Max(0, Math.Min(_chunks.ChunkCount - 1,
                (int) Math.Floor(_player.X / SurvivalConfig.ChunkPixels)));
            int cy = Math.Max(0, Math.Min(_chunks.ChunkCount - 1,
                (int) Math.Floor(_player.Y / SurvivalConfig.ChunkPixels)));
            _discoveredChunks.Add(_chunks.Key(cx, cy));
            _discoveredBiomes.Add(CurrentBiome);
        }

        /// <summary>
        /// Updates the discovery
        /// </summary>
        private void UpdateDiscovery()
        {
            MarkCurrentChunkDiscovered();
            for (int i = 0; i < _map.PointsOfInterest.Count; i++)
            {
                PointOfInterest poi = _map.PointsOfInterest[i];
                if (poi.Discovered)
                {
                    continue;
                }

                float dx = poi.X - _player.X;
                float dy = poi.Y - _player.Y;
                if (dx * dx + dy * dy <= 220f * 220f)
                {
                    poi.Discovered = true;
                    ShowNotice("DISCOVERED: " + poi.Kind, 1.8f);
                }
            }
        }

        /// <summary>Returns whether a chunk has been discovered by the player.</summary>
        /// <param name="cx">Chunk X.</param>
        /// <param name="cy">Chunk Y.</param>
        /// <returns>True when discovered.</returns>
        public bool IsChunkDiscovered(int cx, int cy)
        {
            return _discoveredChunks.Contains(_chunks.Key(cx, cy));
        }

        /// <summary>Returns whether a biome has been discovered.</summary>
        /// <param name="biome">Biome.</param>
        /// <returns>True when discovered.</returns>
        public bool IsBiomeDiscovered(BiomeType biome)
        {
            return _discoveredBiomes.Contains(biome);
        }

        /// <summary>
        /// Handles the clock transitions
        /// </summary>
        private void HandleClockTransitions()
        {
            TimePhase phase = _clock.Phase;
            if (_clock.DayNumber > _lastDay)
            {
                _daysSurvived = Math.Max(_daysSurvived, _clock.DayNumber - 1);
                _lastDay = _clock.DayNumber;
                ShowBanner("DAY " + _clock.DayNumber + "  -  YOU SURVIVED THE NIGHT", 2.3f);
            }

            if (phase != _lastPhase)
            {
                _lastPhase = phase;
                switch (phase)
                {
                    case TimePhase.Sunset:
                        ShowBanner("SUNSET  -  NIGHT IS COMING", 2.1f);
                        QueueSound("creature");
                        break;
                    case TimePhase.Night:
                        ShowBanner("NIGHT FALLS  -  CREATURES STIR", 2.3f);
                        _enemySpawnTimer = Math.Min(_enemySpawnTimer, 1.4f);
                        QueueSound("creature");
                        break;
                    case TimePhase.Dawn:
                        ShowBanner("DAWN BREAKS", 2.1f);
                        break;
                    case TimePhase.Day:
                        _daysSurvived = Math.Max(_daysSurvived, _clock.DayNumber - 1);
                        break;
                }
            }

            // Rain extinguishes exposed campfires and produces a clear notice.
            if (_weather.IsRaining && _weather.RainIntensity > 0.25f)
            {
                bool extinguishedAny = false;
                for (int i = 0; i < _structures.Count; i++)
                {
                    StructureEntity structure = _structures[i];
                    if (structure.Kind == StructureKind.Campfire && structure.Lit)
                    {
                        structure.Lit = false;
                        extinguishedAny = true;
                        _effects.SmokePuff(structure.X, structure.Y - 4f, 6);
                    }
                }

                if (extinguishedAny)
                {
                    ShowNotice("RAIN EXTINGUISHED CAMPFIRES - RELIGHT WITH WOOD", 2.8f);
                    QueueSound("fire");
                }
            }

            _lastRainIntensity = _weather.RainIntensity;
        }

        /// <summary>
        /// Updates the sleep using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateSleep(float deltaTime)
        {
            _player.SleepTimer -= deltaTime;
            UpdateTimersUnscaled(0f);
            if (_player.SleepTimer > 0f)
            {
                return;
            }

            _clock.SleepUntilMorning();
            _daysSurvived = Math.Max(_daysSurvived, _clock.DayNumber - 1);
            _lastPhase = _clock.Phase;
            _lastDay = _clock.DayNumber;
            _player.EndSleep();
            _player.Energy = SurvivalConfig.MaxEnergy;
            _player.SetHealth(_player.Health + 20f);
            _player.Hunger = Math.Max(0f, _player.Hunger - 8f);
            _player.Thirst = Math.Max(0f, _player.Thirst - 6f);
            ShowBanner("DAY " + _clock.DayNumber + "  -  RESTED AT CAMP", 2.4f);
            QueueSound("sleep");
        }

        /// <summary>
        /// Updates the ambient using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateAmbient(float deltaTime)
        {
            _ambientTimer -= deltaTime;
            if (_ambientTimer > 0f)
            {
                return;
            }

            _ambientTimer = 0.17f;
            for (int i = 0; i < _structures.Count; i++)
            {
                StructureEntity structure = _structures[i];
                if (!structure.IsLitLight)
                {
                    continue;
                }

                float dx = structure.X - _player.X;
                float dy = structure.Y - _player.Y;
                if (dx * dx + dy * dy > 420f * 420f)
                {
                    continue;
                }

                if (structure.Kind == StructureKind.Campfire)
                {
                    _effects.FireMote(structure.X + (NextRandomFloat() - 0.5f) * 5f,
                        structure.Y - 5f, new Color(255, 196, 96, 220));
                }
                else if (NextRandomInt(3) == 0)
                {
                    _effects.FireMote(structure.X, structure.Y - 8f, new Color(255, 170, 76, 190));
                }
            }

            int tx = (int) Math.Floor(_player.X / _map.TileSize);
            int ty = (int) Math.Floor(_player.Y / _map.TileSize);
            int sampleX = tx + NextRandomInt(15) - 7;
            int sampleY = ty + NextRandomInt(11) - 5;
            TileType tile = _map.GetTile(sampleX, sampleY);
            float wx = _map.TileCenterX(sampleX);
            float wy = _map.TileCenterY(sampleY);
            if (tile == TileType.Water || tile == TileType.ShallowWater)
            {
                _effects.WaterSplash(wx + (NextRandomFloat() - 0.5f) * 8f, wy + (NextRandomFloat() - 0.5f) * 8f);
            }
            else if (_clock.IsNight && NextRandomInt(2) == 0)
            {
                BiomeType biome = _map.GetBiome(sampleX, sampleY);
                Color color = biome == BiomeType.DarkSwamp ? new Color(178, 128, 255, 190) :
                    biome == BiomeType.AncientRuins ? new Color(140, 242, 255, 180) :
                    biome == BiomeType.RockyMountains ? new Color(190, 228, 255, 160) :
                    new Color(230, 244, 150, 170);
                _effects.AmbientMote(wx, wy, color);
            }
            else if (NextRandomInt(3) == 0)
            {
                _effects.AmbientMote(wx, wy, new Color(240, 232, 150, 120));
            }
        }

        /// <summary>
        /// Nexts the random int using the specified max exclusive
        /// </summary>
        /// <param name="maxExclusive">The max exclusive</param>
        /// <returns>The int</returns>
        private int NextRandomInt(int maxExclusive)
        {
            return maxExclusive <= 0 ? 0 : _rng.Range(0, maxExclusive);
        }

        /// <summary>
        /// Updates the enemy spawning using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateEnemySpawning(float deltaTime)
        {
            if (!_clock.IsDuskOrNight)
            {
                _enemySpawnTimer = Math.Max(_enemySpawnTimer, 2.2f);
                return;
            }

            int maxEnemies = SurvivalConfig.MaxActiveEnemies + Math.Min(4, _clock.DayNumber - 1);
            if (_enemies.Count >= maxEnemies)
            {
                return;
            }

            _enemySpawnTimer -= deltaTime;
            if (_enemySpawnTimer > 0f)
            {
                return;
            }

            float minInterval = Math.Max(1.7f, 4.2f - _clock.DayNumber * 0.15f);
            _enemySpawnTimer = minInterval + NextRandomFloat() * 2.2f;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                float angle = NextRandomFloat() * (float) (Math.PI * 2.0);
                float dist = 150f + NextRandomFloat() * 150f;
                float sx = _player.X + (float) Math.Cos(angle) * dist;
                float sy = _player.Y + (float) Math.Sin(angle) * dist;
                if (sx < 24f || sy < 24f || sx > _map.PixelWidth - 24f || sy > _map.PixelHeight - 24f)
                {
                    continue;
                }

                TileType tile = _map.GetTileAtWorld(sx, sy);
                if (!SurvivalWorldMap.IsWalkableTile(tile) || tile == TileType.ShallowWater || _map.GetTileAtWorld(sx, sy) == TileType.Water)
                {
                    continue;
                }

                if (IsSolidAtPoint(sx, sy, 10f))
                {
                    continue;
                }

                BiomeType biome = _map.GetBiomeAtWorld(sx, sy);
                bool nearCave = IsNearCave(sx, sy);
                EnemyKind kind = ChooseEnemyKind(biome, nearCave);
                EnemyEntity enemy = SpawnEnemy(kind, sx, sy, true);
                _effects.AmbientMote(sx, sy - 4f, new Color(186, 116, 255, 230));
                if (enemy != null && NextRandomInt(2) == 0)
                {
                    QueueSound("creature");
                }

                return;
            }
        }

        /// <summary>
        /// Ises the near cave using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        private bool IsNearCave(float x, float y)
        {
            for (int i = 0; i < _map.PointsOfInterest.Count; i++)
            {
                PointOfInterest poi = _map.PointsOfInterest[i];
                if (poi.Kind != "CAVE")
                {
                    continue;
                }

                float dx = poi.X - x;
                float dy = poi.Y - y;
                if (dx * dx + dy * dy <= 90f * 90f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Chooses the enemy kind using the specified biome
        /// </summary>
        /// <param name="biome">The biome</param>
        /// <param name="nearCave">The near cave</param>
        /// <returns>The enemy kind</returns>
        private EnemyKind ChooseEnemyKind(BiomeType biome, bool nearCave)
        {
            float r = NextRandomFloat();
            if (nearCave && r < 0.35f)
            {
                return EnemyKind.CaveMonster;
            }

            int day = _clock.DayNumber;
            bool ruinBonus = biome == BiomeType.AncientRuins;
            if (ruinBonus && day >= 2 && r < 0.25f)
            {
                return EnemyKind.DarkKnight;
            }

            switch (biome)
            {
                case BiomeType.DarkSwamp:
                    if (r < 0.35f) return EnemyKind.ShadowSlime;
                    if (r < 0.58f) return EnemyKind.ForestGoblin;
                    if (r < 0.86f) return EnemyKind.NightWolf;
                    return EnemyKind.CaveMonster;
                case BiomeType.RockyMountains:
                    if (r < 0.26f) return EnemyKind.ShadowSlime;
                    if (r < 0.44f) return EnemyKind.ForestGoblin;
                    if (r < 0.78f) return EnemyKind.NightWolf;
                    if (r < 0.9f) return EnemyKind.DarkKnight;
                    return EnemyKind.CaveMonster;
                case BiomeType.AncientRuins:
                    if (r < 0.2f) return EnemyKind.ShadowSlime;
                    if (r < 0.45f) return EnemyKind.ForestGoblin;
                    if (r < 0.7f) return EnemyKind.NightWolf;
                    if (r < 0.94f) return EnemyKind.DarkKnight;
                    return EnemyKind.CaveMonster;
                case BiomeType.SandyBeach:
                    if (r < 0.45f) return EnemyKind.ShadowSlime;
                    if (r < 0.72f) return EnemyKind.ForestGoblin;
                    return EnemyKind.NightWolf;
                default:
                    if (r < 0.28f) return EnemyKind.ShadowSlime;
                    if (r < 0.62f) return EnemyKind.ForestGoblin;
                    if (r < 0.96f) return EnemyKind.NightWolf;
                    return EnemyKind.DarkKnight;
            }
        }

        /// <summary>Spawns a hostile creature at a world position.</summary>
        /// <param name="kind">Enemy kind.</param>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="spawnedAtNight">Whether night spawn flag is set.</param>
        /// <returns>Created enemy.</returns>
        public EnemyEntity SpawnEnemy(EnemyKind kind, float x, float y, bool spawnedAtNight = false)
        {
            EnemyDef def = EnemyCatalog.Get(kind);
            EnemyEntity enemy = new EnemyEntity
            {
                Id = _nextEnemyId++,
                Kind = kind,
                X = x,
                Y = y,
                HomeX = x,
                HomeY = y,
                PatrolX = x,
                PatrolY = y,
                Health = def.MaxHealth,
                MaxHealth = def.MaxHealth,
                State = EnemyState.Idle,
                StateTimer = 0.5f + NextRandomFloat() * 1.0f,
                Facing = FacingDirection.Down,
                AnimationTime = NextRandomFloat() * 4f,
                SpawnedAtNight = spawnedAtNight
            };
            _enemies.Add(enemy);
            return enemy;
        }

        /// <summary>
        /// Updates the auto save using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateAutoSave(float deltaTime)
        {
            if (!AutoSaveEnabled || string.IsNullOrEmpty(SaveFilePath))
            {
                return;
            }

            _autoSaveTimer += deltaTime;
            if (_autoSaveTimer >= AutoSaveInterval)
            {
                _autoSaveTimer = 0f;
                SaveGame(true);
            }
        }
    }
}
