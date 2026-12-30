// --------------------------------------------------------------------------
//  File: CombatDirector.cs
//  Alis: INFERNAL PROTOCOL - arena waves, door locks, spawn pressure and attack slots
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The combat director class
    /// </summary>
    public sealed class CombatDirector
    {
        /// <summary>
        /// The dictionary
        /// </summary>
        private readonly Dictionary<int, float> _rangedTokens = new Dictionary<int, float>();
        /// <summary>
        /// The dictionary
        /// </summary>
        private readonly Dictionary<int, float> _meleeTokens = new Dictionary<int, float>();
        /// <summary>
        /// Gets the value of the is combat active
        /// </summary>
        public bool IsCombatActive => ActiveArena != null;
        /// <summary>
        /// Gets or sets the value of the active arena
        /// </summary>
        public ArenaDefinition ActiveArena { get; private set; }
        /// <summary>
        /// Gets or sets the value of the active wave number
        /// </summary>
        public int ActiveWaveNumber { get; private set; }
        /// <summary>
        /// Gets or sets the value of the total arenas
        /// </summary>
        public int TotalArenas { get; private set; }
        /// <summary>
        /// Gets or sets the value of the completed arenas
        /// </summary>
        public int CompletedArenas { get; private set; }
        /// <summary>
        /// Gets or sets the value of the spawned enemies
        /// </summary>
        public int SpawnedEnemies { get; private set; }
        /// <summary>
        /// Gets or sets the value of the wave timer
        /// </summary>
        public float WaveTimer { get; private set; }
        /// <summary>
        /// Gets or sets the value of the combat time
        /// </summary>
        public float CombatTime { get; private set; }
        /// <summary>
        /// Gets or sets the value of the combat pressure
        /// </summary>
        public float CombatPressure { get; private set; }
        /// <summary>
        /// Gets the value of the ranged token count
        /// </summary>
        public int RangedTokenCount => _rangedTokens.Count;
        /// <summary>
        /// Gets the value of the melee token count
        /// </summary>
        public int MeleeTokenCount => _meleeTokens.Count;
        /// <summary>
        /// Gets the value of the current arena name
        /// </summary>
        public string CurrentArenaName => ActiveArena != null ? ActiveArena.Name : string.Empty;

        /// <summary>
        /// Resets the for level using the specified level
        /// </summary>
        /// <param name="level">The level</param>
        public void ResetForLevel(LevelRuntime level)
        {
            ActiveArena = null;
            ActiveWaveNumber = 0;
            _arenaList = level != null ? level.Arenas : null;
            TotalArenas = level != null ? level.Arenas.Count : 0;
            CompletedArenas = 0;
            SpawnedEnemies = 0;
            WaveTimer = 0f;
            CombatTime = 0f;
            CombatPressure = 0f;
            _rangedTokens.Clear();
            _meleeTokens.Clear();
        }

        /// <summary>
        /// Marks the arena completed using the specified arena
        /// </summary>
        /// <param name="arena">The arena</param>
        public void MarkArenaCompleted(ArenaDefinition arena)
        {
            if (arena == null) return;
            arena.Completed = true;
            arena.Active = false;
            SyncCompletedArenas();
        }

        /// <summary>
        /// Syncs the completed arenas
        /// </summary>
        public void SyncCompletedArenas()
        {
            CompletedArenas = 0;
            if (_arenaList == null) return;
            for (int i = 0; i < _arenaList.Count; i++)
            {
                if (_arenaList[i].Completed) { _arenaList[i].Active = false; CompletedArenas++; }
            }
        }

        /// <summary>
        /// The arena list
        /// </summary>
        private List<ArenaDefinition> _arenaList;

        /// <summary>
        /// Sets the arena list using the specified arenas
        /// </summary>
        /// <param name="arenas">The arenas</param>
        public void SetArenaList(List<ArenaDefinition> arenas)
        {
            _arenaList = arenas;
        }

        /// <summary>
        /// Starts the arena using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="arena">The arena</param>
        /// <returns>The bool</returns>
        public bool StartArena(InfernalGame game, ArenaDefinition arena)
        {
            if (game == null || arena == null || arena.Completed || ActiveArena != null) return false;
            ActiveArena = arena;
            arena.Active = true;
            arena.CurrentWave = 0;
            ActiveWaveNumber = 0;
            WaveTimer = 0.55f;
            CombatTime = 0f;
            _rangedTokens.Clear();
            _meleeTokens.Clear();
            foreach (int doorId in arena.DoorIds)
            {
                if (doorId >= 0 && doorId < game.Map.Doors.Count) game.Map.Doors[doorId].Lock();
            }

            game.QueueSound("door");
            game.QueueSound("growl");
            game.ShowNotification("ARENA LOCKED  //  " + arena.Name, NotificationSeverity.Danger, 2.8f);
            game.Player.AddShake(0.22f);
            game.Statistics?.RecordEvent("ARENA_START");
            if (arena.IsBossArena)
            {
                Vec2 bossPos = arena.Center;
                if (!game.Map.IsPositionFree(bossPos, 1.25f)) bossPos = arena.SpawnPoints.Count > 0 ? arena.SpawnPoints[0] : arena.Center;
                game.Bosses.SpawnBoss(game, arena.Boss, bossPos, 0.9f);
                arena.CurrentWave = arena.Waves.Count;
                ActiveWaveNumber = arena.Waves.Count;
            }

            return true;
        }

        /// <summary>
        /// Updates the game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="dt">The dt</param>
        public void Update(InfernalGame game, float dt)
        {
            if (game == null || dt <= 0f) return;
            UpdateTokens(dt);
            if (game.Player == null || game.Player.IsDead)
            {
                CombatPressure = 0f;
                return;
            }

            if (ActiveArena == null)
            {
                if (game.Level == null) return;
                for (int i = 0; i < game.Level.Arenas.Count; i++)
                {
                    ArenaDefinition arena = game.Level.Arenas[i];
                    if (!arena.Completed && !arena.Active && arena.Contains(game.Player.Position))
                    {
                        StartArena(game, arena);
                        break;
                    }
                }

                return;
            }

            CombatTime += dt;
            int alive = game.Enemies.AliveCount;
            CombatPressure = GameConfig.Clamp(alive / (5f + game.Level.Definition.Index), 0f, 1f);
            if (ActiveArena.IsBossArena)
            {
                if (game.Bosses.ActiveBoss == null && alive == 0 && CombatTime > 1.8f)
                {
                    ClearArena(game);
                }

                return;
            }

            WaveTimer -= dt;
            if (alive == 0)
            {
                if (ActiveArena.CurrentWave < ActiveArena.Waves.Count)
                {
                    if (WaveTimer <= 0f)
                    {
                        SpawnNextWave(game, ActiveArena);
                    }
                }
                else if (CombatTime > 0.55f)
                {
                    ClearArena(game);
                }
            }
        }

        /// <summary>
        /// Spawns the next wave using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="arena">The arena</param>
        private void SpawnNextWave(InfernalGame game, ArenaDefinition arena)
        {
            if (arena.CurrentWave >= arena.Waves.Count || arena.SpawnPoints.Count == 0) return;
            WaveDefinition wave = arena.Waves[arena.CurrentWave];
            arena.CurrentWave++;
            ActiveWaveNumber = arena.CurrentWave;
            int spawned = 0;
            for (int i = 0; i < wave.Count && game.Enemies.Enemies.Count < GameConfig.MaxEnemies; i++)
            {
                Vec2 pos = arena.SpawnPoints[(SpawnedEnemies + i) % arena.SpawnPoints.Count];
                if (!game.Map.IsPositionFree(pos, 0.4f))
                {
                    pos = NavigationSystem.GridCenter(NavigationSystem.NearestWalkable(game.Map, pos));
                }

                float facing = (float)Math.Atan2(game.Player.Position.Y - pos.Y, game.Player.Position.X - pos.X);
                Enemy e = game.Enemies.Spawn(wave.Kind, pos, facing, 0.42f + i * 0.08f);
                if (e != null)
                {
                    e.State = EnemyAIState.Chase;
                    game.Effects.SpawnPortal(pos, 1.5f);
                    spawned++;
                }
            }

            if (spawned > 0)
            {
                game.QueueSound("growl");
                game.Statistics?.RecordWave();
            }

            WaveTimer = 0.65f;
        }

        /// <summary>
        /// Clears the arena using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        private void ClearArena(InfernalGame game)
        {
            ArenaDefinition arena = ActiveArena;
            if (arena == null) return;
            arena.Active = false;
            arena.Completed = true;
            foreach (int doorId in arena.DoorIds)
            {
                if (doorId >= 0 && doorId < game.Map.Doors.Count) game.Map.Doors[doorId].Unlock();
            }

            CompletedArenas++;
            _rangedTokens.Clear();
            _meleeTokens.Clear();
            ActiveArena = null;
            CombatTime = 0f;
            CombatPressure = 0f;
            WaveTimer = 0f;
            game.QueueSound("door");
            game.QueueSound("level_complete");
            game.ShowNotification("ARENA SECURED  //  " + arena.Name, NotificationSeverity.Positive, 3.0f);
            game.OnArenaCleared(arena);
            if (CompletedArenas >= TotalArenas && game.Level != null && game.Level.ExitPortal != null)
            {
                game.Level.ExitPortal.Active = true;
                game.ShowNotification("EXTRACTION GATE UNLOCKED", NotificationSeverity.Positive, 3.2f);
            }
        }

        /// <summary>
        /// Requests the attack token using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="ranged">The ranged</param>
        /// <returns>The bool</returns>
        public bool RequestAttackToken(Enemy enemy, bool ranged)
        {
            if (enemy == null) return false;
            if (enemy.AttackSlotHeld) return true;
            if (!ranged && _meleeTokens.Count >= (enemy.IsBoss ? 2 : 2)) return false;
            int rangedCap = ActiveArena != null && ActiveArena.IsBossArena ? 3 : 2;
            if (ranged && _rangedTokens.Count >= rangedCap) return false;
            Dictionary<int, float> dict = ranged ? _rangedTokens : _meleeTokens;
            dict[enemy.RuntimeId] = 1.9f;
            enemy.AttackSlotHeld = true;
            enemy.AttackSlotRequestedRanged = ranged;
            return true;
        }

        /// <summary>
        /// Releases the attack token using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        public void ReleaseAttackToken(Enemy enemy)
        {
            if (enemy == null) return;
            _rangedTokens.Remove(enemy.RuntimeId);
            _meleeTokens.Remove(enemy.RuntimeId);
            enemy.AttackSlotHeld = false;
        }

        /// <summary>
        /// Updates the tokens using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateTokens(float dt)
        {
            if (_rangedTokens.Count == 0 && _meleeTokens.Count == 0) return;
            TickTokens(_rangedTokens, dt);
            TickTokens(_meleeTokens, dt);
        }

        /// <summary>
        /// Ticks the tokens using the specified tokens
        /// </summary>
        /// <param name="tokens">The tokens</param>
        /// <param name="dt">The dt</param>
        private static void TickTokens(Dictionary<int, float> tokens, float dt)
        {
            if (tokens.Count == 0) return;
            List<int> remove = null;
            foreach (KeyValuePair<int, float> pair in tokens)
            {
                if (pair.Value - dt <= 0f)
                {
                    if (remove == null) remove = new List<int>();
                    remove.Add(pair.Key);
                }
            }

            if (remove != null) for (int i = 0; i < remove.Count; i++) tokens.Remove(remove[i]);
            List<int> keys = new List<int>(tokens.Keys);
            for (int i = 0; i < keys.Count; i++) tokens[keys[i]] -= dt;
        }

        /// <summary>
        /// Objectives the text using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <returns>The string</returns>
        public string ObjectiveText(InfernalGame game)
        {
            if (ActiveArena != null) return "ELIMINATE HOSTILES  //  " + ActiveArena.Name;
            if (game != null && game.Level != null && CompletedArenas >= TotalArenas) return "REACH THE EXTRACTION GATE";
            if (game != null && game.Level != null)
            {
                for (int i = 0; i < game.Level.Arenas.Count; i++)
                {
                    if (!game.Level.Arenas[i].Completed) return "ENTER ARENA  //  " + game.Level.Arenas[i].Name;
                }
            }

            return "SURVIVE THE PROTOCOL";
        }
    }
}
