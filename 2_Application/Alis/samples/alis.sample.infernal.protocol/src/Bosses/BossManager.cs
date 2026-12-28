// --------------------------------------------------------------------------
//  File: BossManager.cs
//  Alis: INFERNAL PROTOCOL - active boss tracking, phase state and HUD values
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.InfernalProtocol
{
    public sealed class BossManager
    {
        public Enemy ActiveBoss { get; private set; }
        public BossKind ActiveKind { get; private set; } = BossKind.None;
        public bool IsBossActive => ActiveBoss != null && ActiveBoss.IsAlive;
        public string BossName => ActiveBoss != null ? ActiveBoss.Name : string.Empty;
        public string WeakPointLabel => ActiveBoss != null ? ActiveBoss.BossStats.WeakPoint : string.Empty;
        public int Phase => ActiveBoss != null ? ActiveBoss.Phase : 0;
        public float HealthRatio => ActiveBoss != null ? ActiveBoss.HealthRatio : 0f;
        public int TotalBossKills { get; private set; }

        public void Reset()
        {
            ActiveBoss = null;
            ActiveKind = BossKind.None;
            TotalBossKills = 0;
        }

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

        public void Clear()
        {
            ActiveBoss = null;
            ActiveKind = BossKind.None;
        }
    }
}
