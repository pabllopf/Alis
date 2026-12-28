// --------------------------------------------------------------------------
//  File: GameStatistics.cs
//  Alis: INFERNAL PROTOCOL - per-level and campaign combat statistics and score
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.InfernalProtocol
{
    public sealed class GameStatistics
    {
        public int LevelIndex { get; private set; }
        public int Kills { get; private set; }
        public int BossKills { get; private set; }
        public int ShotsFired { get; private set; }
        public int ShotsHit { get; private set; }
        public int WeakPointHits { get; private set; }
        public int Staggers { get; private set; }
        public int GloryKills { get; private set; }
        public int ChainsawKills { get; private set; }
        public int WavesCleared { get; private set; }
        public int Summons { get; private set; }
        public int SecretsFound { get; private set; }
        public int Deaths { get; private set; }
        public float DamageDealt { get; private set; }
        public float DamageTaken { get; private set; }
        public float ArmorFromFlame { get; private set; }
        public float TimeSeconds { get; private set; }
        public float Score { get; private set; }
        public readonly Dictionary<string, int> EventCounts = new Dictionary<string, int>();
        public float Accuracy => ShotsFired > 0 ? GameConfig.Clamp(ShotsHit / (float)ShotsFired, 0f, 1f) : 0f;

        public void ResetLevel(int levelIndex)
        {
            LevelIndex = levelIndex;
            Kills = 0;
            BossKills = 0;
            ShotsFired = 0;
            ShotsHit = 0;
            WeakPointHits = 0;
            Staggers = 0;
            GloryKills = 0;
            ChainsawKills = 0;
            WavesCleared = 0;
            Summons = 0;
            SecretsFound = 0;
            Deaths = 0;
            DamageDealt = 0f;
            DamageTaken = 0f;
            ArmorFromFlame = 0f;
            TimeSeconds = 0f;
            Score = 0f;
            EventCounts.Clear();
        }

        public void RecordShot(bool hit)
        {
            ShotsFired++;
            if (hit) ShotsHit++;
        }

        public void RecordWeakPoint() { WeakPointHits++; }
        public void RecordProjectileHit() { ShotsHit++; }
        public void RecordStagger() { Staggers++; }
        public void RecordWave() { WavesCleared++; }
        public void RecordSummon() { Summons++; }
        public void RecordSecret() { SecretsFound++; }
        public void RecordDeath() { Deaths++; }

        public void RecordDamageTaken(float amount)
        {
            DamageTaken += amount;
        }

        public void RecordArmorFromFlame(float amount)
        {
            ArmorFromFlame += amount;
        }

        public void SetScore(float score) { Score = Math.Max(0f, score); }

        public void RecordEvent(string eventName)
        {
            if (string.IsNullOrEmpty(eventName)) return;
            EventCounts.TryGetValue(eventName, out int count);
            EventCounts[eventName] = count + 1;
        }

        public void RecordKill(Enemy enemy, DamageType type)
        {
            Kills++;
            if (enemy != null && enemy.IsBoss) BossKills++;
            if (type == DamageType.Glory) GloryKills++;
            if (type == DamageType.Chainsaw) ChainsawKills++;
            Score += enemy != null ? enemy.Score : 100;
        }

        public void AddTime(float dt)
        {
            if (dt > 0f) TimeSeconds += dt;
        }

        public void RecordPickup()
        {
            EventCounts.TryGetValue("PICKUP", out int count);
            EventCounts["PICKUP"] = count + 1;
        }

        public void Restore(int levelIndex, int kills, int bossKills, int shots, int hits, int weak, int staggers, int glory,
            int chainsaw, int waves, int summons, int secrets, int deaths, float damageDealt, float damageTaken,
            float armorFromFlame, float timeSeconds, float score)
        {
            LevelIndex = levelIndex;
            Kills = kills; BossKills = bossKills; ShotsFired = shots; ShotsHit = hits; WeakPointHits = weak;
            Staggers = staggers; GloryKills = glory; ChainsawKills = chainsaw; WavesCleared = waves; Summons = summons;
            SecretsFound = secrets; Deaths = deaths; DamageDealt = damageDealt; DamageTaken = damageTaken;
            ArmorFromFlame = armorFromFlame; TimeSeconds = timeSeconds; Score = score;
        }

        public float ComputeFinalScore()
        {
            float total = Score;
            total += Kills * 15f;
            total += WeakPointHits * 25f;
            total += GloryKills * 80f;
            total += ChainsawKills * 70f;
            total += SecretsFound * 250f;
            total += Accuracy * 600f;
            total += Math.Max(0f, 900f - TimeSeconds * 1.5f);
            total -= Deaths * 300f;
            Score = Math.Max(0f, total);
            return Score;
        }
    }

    /// <summary>Persistent campaign unlock and best-result data.</summary>
    public sealed class CampaignProgress
    {
        public bool[] Completed { get; } = new bool[GameConfig.LevelCount];
        public float[] BestTime { get; } = new float[GameConfig.LevelCount];
        public float[] BestScore { get; } = new float[GameConfig.LevelCount];

        public void ResetCampaign()
        {
            for (int i = 0; i < GameConfig.LevelCount; i++)
            {
                Completed[i] = false;
                BestTime[i] = 0f;
                BestScore[i] = 0f;
            }
        }

        public bool IsLevelUnlocked(int index)
        {
            if (index <= 0) return true;
            if (index >= GameConfig.LevelCount) return false;
            return Completed[index - 1] || index <= HighestUnlocked();
        }

        public int HighestUnlocked()
        {
            int highest = 0;
            for (int i = 0; i < GameConfig.LevelCount; i++)
            {
                if (Completed[i] && i + 1 < GameConfig.LevelCount) highest = Math.Max(highest, i + 1);
            }
            return highest;
        }

        public void CompleteLevel(int index, float time, float score)
        {
            if (index < 0 || index >= GameConfig.LevelCount) return;
            Completed[index] = true;
            if (BestTime[index] <= 0f || time < BestTime[index]) BestTime[index] = time;
            if (score > BestScore[index]) BestScore[index] = score;
        }

        public bool AllCompleted
        {
            get
            {
                for (int i = 0; i < GameConfig.LevelCount; i++) if (!Completed[i]) return false;
                return true;
            }
        }

        public IEnumerable<WeaponId> WeaponsAvailableAtLevel(int levelIndex)
        {
            yield return WeaponId.CombatShotgun;
            yield return WeaponId.HeavyAssaultRifle;
            for (int i = 0; i < levelIndex && i < GameConfig.LevelCount; i++)
            {
                LevelDefinition def = LevelManager.GetDefinition(i);
                if (def.HasRewardWeapon) yield return def.RewardWeapon;
            }
        }
    }
}
