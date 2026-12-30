// --------------------------------------------------------------------------
//  File:BeatGame.TestHooks.cs
//  Alis: NEON RAMPAGE - internal deterministic setup helpers for unit tests
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.BeatEmUp
{
    /// <summary>
    /// The beat game class
    /// </summary>
    public sealed partial class BeatGame
    {
        /// <summary>Adds an enemy directly for deterministic tests.</summary>
        /// <param name="kind">Enemy archetype.</param>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <returns>Created enemy.</returns>
        internal Enemy AddTestEnemy(EnemyKind kind, float x, float y)
        {
            Enemy enemy = SpawnEnemy(kind, x, y, x >= Player.X ? 1 : -1);
            enemy.AttackCooldown = 999f;
            enemy.AiTimer = 999f;
            if (enemy is Boss boss)
            {
                boss.PatternTimer = 999f;
                boss.IntroTimer = 0f;
                boss.IntroStarted = false;
                _bossIntroActive = false;
            }

            enemy.AiState = EnemyAiState.Approach;
            return enemy;
        }

        /// <summary>Removes all enemies and releases tokens.</summary>
        internal void ClearEnemiesForTest()
        {
            _enemies.Clear();
            _pendingSpawns.Clear();
            Coordinator.ResetTokens();
        }

        /// <summary>Defeats every alive enemy and processes rewards.</summary>
        internal void KillAllEnemiesForTest()
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                Enemy enemy = _enemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                enemy.EnterDeath();
                HandleEnemyDefeated(enemy);
            }

            Coordinator.ResetTokens();
        }

        /// <summary>Loads a zone directly and enters gameplay for tests.</summary>
        /// <param name="index">Zero-based zone index.</param>
        internal void LoadLevelForTest(int index)
        {
            LoadLevel(index, true);
            Screen = BeatScreen.Playing;
        }

        /// <summary>Forces an enemy attack for deterministic combat tests.</summary>
        /// <param name="enemy">Enemy that attacks.</param>
        /// <param name="attackId">Attack to start.</param>
        internal void BeginEnemyAttackForTest(Enemy enemy, AttackId attackId)
        {
            enemy.AttackCooldown = 0f;
            BeginEnemyAttack(enemy, attackId);
        }

        /// <summary>Applies an incoming hit to the player for blocking/damage tests.</summary>
        /// <param name="rawDamage">Raw damage.</param>
        /// <param name="knockback">Knockback class.</param>
        /// <param name="force">Horizontal force.</param>
        /// <param name="launchForce">Launch force.</param>
        /// <param name="attackerFacing">Attack facing direction.</param>
        /// <param name="isHeavy">Whether the hit is heavy.</param>
        internal void ApplyPlayerHitForTest(int rawDamage, KnockbackType knockback, float force, float launchForce,
            int attackerFacing, bool isHeavy)
        {
            ApplyPlayerHit(rawDamage, knockback, force, launchForce, attackerFacing, isHeavy, null);
        }

        /// <summary>Adds a pickup directly for pickup tests.</summary>
        /// <param name="kind">Pickup kind.</param>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        internal void AddPickupForTest(PickupKind kind, float x, float y)
        {
            _pickups.Add(new Pickup(kind, x, y));
        }

        /// <summary>Sets the current screen for headless rendering tests.</summary>
        /// <param name="screen">Screen to activate.</param>
        internal void SetScreenForTest(BeatScreen screen)
        {
            Screen = screen;
        }

        /// <summary>Starts a specific arena directly for arena tests.</summary>
        /// <param name="index">Arena index.</param>
        internal void StartArenaForTest(int index)
        {
            StartArena(index);
        }

        /// <summary>Clears pending delayed spawns for deterministic arena tests.</summary>
        internal void ClearPendingSpawnsForTest()
        {
            _pendingSpawns.Clear();
        }

        /// <summary>Removes all props for clean combat tests.</summary>
        internal void ClearPropsForTest()
        {
            _props.Clear();
        }
    }
}
