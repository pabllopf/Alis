// --------------------------------------------------------------------------
//  File: BossManager.cs
//  Alis: INFERNAL PROTOCOL - active boss tracking, phase state and HUD values
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The boss manager class
    /// </summary>
    public sealed class BossManager
    {
        /// <summary>
        /// Gets or sets the value of the active boss
        /// </summary>
        public Enemy ActiveBoss { get; private set; }
        /// <summary>
        /// Gets or sets the value of the active kind
        /// </summary>
        public BossKind ActiveKind { get; private set; } = BossKind.None;
        /// <summary>
        /// Gets the value of the is boss active
        /// </summary>
        public bool IsBossActive => ActiveBoss != null && ActiveBoss.IsAlive;
        /// <summary>
        /// Gets the value of the boss name
        /// </summary>
        public string BossName => ActiveBoss != null ? ActiveBoss.Name : string.Empty;
        /// <summary>
        /// Gets the value of the weak point label
        /// </summary>
        public string WeakPointLabel => ActiveBoss != null ? ActiveBoss.BossStats.WeakPoint : string.Empty;
        /// <summary>
        /// Gets the value of the phase
        /// </summary>
        public int Phase => ActiveBoss != null ? ActiveBoss.Phase : 0;
        /// <summary>
        /// Gets the value of the health ratio
        /// </summary>
        public float HealthRatio => ActiveBoss != null ? ActiveBoss.HealthRatio : 0f;
        /// <summary>
        /// Gets or sets the value of the total boss kills
        /// </summary>
        public int TotalBossKills { get; private set; }

        /// <summary>
        /// Resets this instance
        /// </summary>
        public void Reset()
        {
            ActiveBoss = null;
            ActiveKind = BossKind.None;
            TotalBossKills = 0;
        }

        /// <summary>
        /// Spawns the boss using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="kind">The kind</param>
        /// <param name="position">The position</param>
        /// <param name="spawnDelay">The spawn delay</param>
        /// <returns>The boss</returns>
        public Enemy SpawnBoss(InfernalGame game, BossKind kind, Vec2 position, float spawnDelay = 0.8f)
        {
            Enemy boss = game.Enemies.SpawnBoss(game, kind, position, spawnDelay);
            ActiveBoss = boss;
            ActiveKind = kind;
            if (boss != null)
            {
                game.QueueSound("boss_roar");
                game.ShowNotification(boss.Name + " AWAKENS", NotificationSeverity.Danger, 3.5f);
                game.Player.AddShake(0.35f);
            }

            return boss;
        }

        /// <summary>
        /// Updates the game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="dt">The dt</param>
        public void Update(InfernalGame game, float dt)
        {
            if (ActiveBoss == null) return;
            if (!ActiveBoss.IsAlive)
            {
                if (ActiveBoss.DeathTimer > 1.4f)
                {
                    TotalBossKills++;
                    game.ShowNotification(BossName + " DESTROYED", NotificationSeverity.Positive, 3.2f);
                    ActiveBoss = null;
                    ActiveKind = BossKind.None;
                }

            }
        }

        /// <summary>
        /// Clears this instance
        /// </summary>
        public void Clear()
        {
            ActiveBoss = null;
            ActiveKind = BossKind.None;
        }
    }
}
