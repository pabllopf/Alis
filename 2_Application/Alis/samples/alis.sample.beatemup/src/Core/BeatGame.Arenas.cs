// --------------------------------------------------------------------------
//  File:BeatGame.Arenas.cs
//  Alis: NEON RAMPAGE - arena triggers, locked waves, transitions and victory
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Definition;

namespace Alis.Sample.BeatEmUp
{
    /// <summary>
    /// The beat game class
    /// </summary>
    public sealed partial class BeatGame
    {
        /// <summary>
        /// The wave waiting
        /// </summary>
        private bool _waveWaiting;

        /// <summary>
        /// Updates the arena progress using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateArenaProgress(float deltaTime)
        {
            UpdatePendingSpawns(deltaTime);
            if (!ArenaActive)
            {
                int nextIndex = CurrentArenaIndex + 1;
                if (nextIndex < CurrentLevel.Arenas.Count)
                {
                    ArenaDef next = CurrentLevel.Arenas[nextIndex];
                    if (Player.IsAlive && !Player.AwaitingRespawn && Player.X >= next.TriggerX)
                    {
                        StartArena(nextIndex);
                    }
                }

                return;
            }

            ArenaDef arena = ActiveArena;
            if (arena == null)
            {
                return;
            }

            int alive = CountAliveEnemies();
            if (_pendingSpawns.Count > 0 || alive > 0)
            {
                return;
            }

            if (_waveWaiting)
            {
                _waveDelayTimer -= deltaTime;
                if (_waveDelayTimer > 0f)
                {
                    return;
                }

                _waveWaiting = false;
                CurrentWaveIndex++;
                if (CurrentWaveIndex < arena.Waves.Count)
                {
                    SpawnWave(CurrentWaveIndex);
                }
                else
                {
                    CompleteArena(arena);
                }

                return;
            }

            if (CurrentWaveIndex + 1 < arena.Waves.Count)
            {
                _waveWaiting = true;
                _waveDelayTimer = 0.8f;
                _bannerText = "WAVE CLEARED";
                _bannerTimer = 0.9f;
                return;
            }

            CompleteArena(arena);
        }

        /// <summary>
        /// Updates the pending spawns using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdatePendingSpawns(float deltaTime)
        {
            for (int i = _pendingSpawns.Count - 1; i >= 0; i--)
            {
                PendingSpawn pending = _pendingSpawns[i];
                pending.Delay -= deltaTime;
                if (pending.Delay > 0f)
                {
                    continue;
                }

                _pendingSpawns.RemoveAt(i);
                SpawnEnemy(pending.Kind, pending.X, pending.Y, pending.Side);
            }
        }

        /// <summary>
        /// Counts the alive enemies
        /// </summary>
        /// <returns>The count</returns>
        private int CountAliveEnemies()
        {
            int count = 0;
            for (int i = 0; i < _enemies.Count; i++)
            {
                if (_enemies[i].IsAlive && _enemies[i].State != FighterState.Dead)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// Starts the arena using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        private void StartArena(int index)
        {
            ArenaDef arena = CurrentLevel.Arenas[index];
            CurrentArenaIndex = index;
            ArenaActive = true;
            CurrentWaveIndex = 0;
            _pendingSpawns.Clear();
            _waveWaiting = false;
            _waveDelayTimer = 0f;
            Camera.MinX = arena.CameraX;
            Camera.MaxX = arena.CameraX;
            _bannerText = "ENCOUNTER: " + arena.Name;
            _bannerTimer = 1.9f;
            EnqueueSound("sfx_combat_start", 0.85f);
            Camera.Shake(2.5f, 0.22f);
            SpawnWave(0);
        }

        /// <summary>
        /// Spawns the wave using the specified wave index
        /// </summary>
        /// <param name="waveIndex">The wave index</param>
        private void SpawnWave(int waveIndex)
        {
            ArenaDef arena = ActiveArena;
            if (arena == null || waveIndex < 0 || waveIndex >= arena.Waves.Count)
            {
                return;
            }

            WaveDef wave = arena.Waves[waveIndex];
            _bannerText = "WAVE " + (waveIndex + 1) + "/" + arena.Waves.Count;
            _bannerTimer = 1.15f;
            for (int i = 0; i < wave.Spawns.Count; i++)
            {
                EnemySpawnDef spawn = wave.Spawns[i];
                float x = spawn.Side < 0
                    ? arena.LockMinX + spawn.EdgeOffset
                    : arena.LockMaxX - spawn.EdgeOffset;
                float y = BeatGeometry.Clamp(BeatConfig.LaneCenter + spawn.LaneOffset,
                    BeatConfig.LaneTop + 16f, BeatConfig.LaneBottom - 16f);
                _pendingSpawns.Add(new PendingSpawn
                {
                    Kind = spawn.Kind,
                    X = x,
                    Y = y,
                    Delay = Math.Max(0f, spawn.Delay),
                    Side = spawn.Side
                });
            }
        }

        /// <summary>
        /// Completes the arena using the specified arena
        /// </summary>
        /// <param name="arena">The arena</param>
        private void CompleteArena(ArenaDef arena)
        {
            ArenaActive = false;
            _waveWaiting = false;
            _pendingSpawns.Clear();
            Coordinator.ResetTokens();
            Camera.MinX = 0f;
            Camera.MaxX = MaxCameraX;

            int bonus = 300 + CurrentLevel.Number * 100;
            Score += bonus;
            Effects.AddFloatingText(Player.X, Player.Y, 172f, "ARENA CLEARED +" + bonus,
                new Color(255, 232, 150, 255), 1.15f, 1.1f);
            EnqueueSound("sfx_ui_confirm", 0.75f);

            bool lastArena = CurrentArenaIndex >= CurrentLevel.Arenas.Count - 1;
            if (lastArena)
            {
                if (CurrentLevelIndex >= LevelCatalog.All.Count - 1)
                {
                    TriggerVictory();
                }
                else
                {
                    Player.Health = Math.Min(Player.MaxHealth, Player.Health + 20f);
                    Player.PlayAnimation(AnimationId.Victory, true);
                    Screen = BeatScreen.LevelComplete;
                    if (LevelCompleteMenu.Count > 0)
                    {
                        LevelCompleteMenu.Select(0);
                    }
                }

                return;
            }

            _bannerText = "ARENA CLEARED - GO!";
            _bannerTimer = 1.7f;
            _goPromptTimer = 2.6f;
        }

        /// <summary>
        /// Triggers the victory
        /// </summary>
        private void TriggerVictory()
        {
            if (_victoryTriggered)
            {
                return;
            }

            _victoryTriggered = true;
            Player.PlayAnimation(AnimationId.Victory, true);
            Effects.EmitShockwave(Player.X, Player.Y, 180f, new Color(255, 224, 128, 255));
            Camera.Shake(4f, 0.35f);
            Screen = BeatScreen.Victory;
            if (VictoryMenu.Count > 0)
            {
                VictoryMenu.Select(0);
            }
        }
    }
}
