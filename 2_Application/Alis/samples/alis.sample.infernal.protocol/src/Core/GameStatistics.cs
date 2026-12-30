// --------------------------------------------------------------------------
//  File: GameStatistics.cs
//  Alis: INFERNAL PROTOCOL - per-level and campaign combat statistics and score
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The game statistics class
    /// </summary>
    public sealed class GameStatistics
    {
        /// <summary>
        /// Gets or sets the value of the level index
        /// </summary>
        public int LevelIndex { get; private set; }
        /// <summary>
        /// Gets or sets the value of the kills
        /// </summary>
        public int Kills { get; private set; }
        /// <summary>
        /// Gets or sets the value of the boss kills
        /// </summary>
        public int BossKills { get; private set; }
        /// <summary>
        /// Gets or sets the value of the shots fired
        /// </summary>
        public int ShotsFired { get; private set; }
        /// <summary>
        /// Gets or sets the value of the shots hit
        /// </summary>
        public int ShotsHit { get; private set; }
        /// <summary>
        /// Gets or sets the value of the weak point hits
        /// </summary>
        public int WeakPointHits { get; private set; }
        /// <summary>
        /// Gets or sets the value of the staggers
        /// </summary>
        public int Staggers { get; private set; }
        /// <summary>
        /// Gets or sets the value of the glory kills
        /// </summary>
        public int GloryKills { get; private set; }
        /// <summary>
        /// Gets or sets the value of the chainsaw kills
        /// </summary>
        public int ChainsawKills { get; private set; }
        /// <summary>
        /// Gets or sets the value of the waves cleared
        /// </summary>
        public int WavesCleared { get; private set; }
        /// <summary>
        /// Gets or sets the value of the summons
        /// </summary>
        public int Summons { get; private set; }
        /// <summary>
        /// Gets or sets the value of the secrets found
        /// </summary>
        public int SecretsFound { get; private set; }
        /// <summary>
        /// Gets or sets the value of the deaths
        /// </summary>
        public int Deaths { get; private set; }
        /// <summary>
        /// Gets or sets the value of the damage dealt
        /// </summary>
        public float DamageDealt { get; private set; }
        /// <summary>
        /// Gets or sets the value of the damage taken
        /// </summary>
        public float DamageTaken { get; private set; }
        /// <summary>
        /// Gets or sets the value of the armor from flame
        /// </summary>
        public float ArmorFromFlame { get; private set; }
        /// <summary>
        /// Gets or sets the value of the time seconds
        /// </summary>
        public float TimeSeconds { get; private set; }
        /// <summary>
        /// Gets or sets the value of the score
        /// </summary>
        public float Score { get; private set; }
        /// <summary>
        /// The dictionary
        /// </summary>
        public readonly Dictionary<string, int> EventCounts = new Dictionary<string, int>();
        /// <summary>
        /// Gets the value of the accuracy
        /// </summary>
        public float Accuracy => ShotsFired > 0 ? GameConfig.Clamp(ShotsHit / (float)ShotsFired, 0f, 1f) : 0f;

        /// <summary>
        /// Resets the level using the specified level index
        /// </summary>
        /// <param name="levelIndex">The level index</param>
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

        /// <summary>
        /// Records the shot using the specified hit
        /// </summary>
        /// <param name="hit">The hit</param>
        public void RecordShot(bool hit)
        {
            ShotsFired++;
            if (hit) ShotsHit++;
        }

        /// <summary>
        /// Records the weak point
        /// </summary>
        public void RecordWeakPoint() { WeakPointHits++; }
        /// <summary>
        /// Records the projectile hit
        /// </summary>
        public void RecordProjectileHit() { ShotsHit++; }
        /// <summary>
        /// Records the stagger
        /// </summary>
        public void RecordStagger() { Staggers++; }
        /// <summary>
        /// Records the wave
        /// </summary>
        public void RecordWave() { WavesCleared++; }
        /// <summary>
        /// Records the summon
        /// </summary>
        public void RecordSummon() { Summons++; }
        /// <summary>
        /// Records the secret
        /// </summary>
        public void RecordSecret() { SecretsFound++; }
        /// <summary>
        /// Records the death
        /// </summary>
        public void RecordDeath() { Deaths++; }

        /// <summary>
        /// Records the damage taken using the specified amount
        /// </summary>
        /// <param name="amount">The amount</param>
        public void RecordDamageTaken(float amount)
        {
            DamageTaken += amount;
        }

        /// <summary>
        /// Records the armor from flame using the specified amount
        /// </summary>
        /// <param name="amount">The amount</param>
        public void RecordArmorFromFlame(float amount)
        {
            ArmorFromFlame += amount;
        }

        /// <summary>
        /// Sets the score using the specified score
        /// </summary>
        /// <param name="score">The score</param>
        public void SetScore(float score) { Score = Math.Max(0f, score); }

        /// <summary>
        /// Records the event using the specified event name
        /// </summary>
        /// <param name="eventName">The event name</param>
        public void RecordEvent(string eventName)
        {
            if (string.IsNullOrEmpty(eventName)) return;
            EventCounts.TryGetValue(eventName, out int count);
            EventCounts[eventName] = count + 1;
        }

        /// <summary>
        /// Records the kill using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="type">The type</param>
        public void RecordKill(Enemy enemy, DamageType type)
        {
            Kills++;
            if (enemy != null && enemy.IsBoss) BossKills++;
            if (type == DamageType.Glory) GloryKills++;
            if (type == DamageType.Chainsaw) ChainsawKills++;
            Score += enemy != null ? enemy.Score : 100;
        }

        /// <summary>
        /// Adds the time using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        public void AddTime(float dt)
        {
            if (dt > 0f) TimeSeconds += dt;
        }

        /// <summary>
        /// Records the pickup
        /// </summary>
        public void RecordPickup()
        {
            EventCounts.TryGetValue("PICKUP", out int count);
            EventCounts["PICKUP"] = count + 1;
        }

        /// <summary>
        /// Restores the level index
        /// </summary>
        /// <param name="levelIndex">The level index</param>
        /// <param name="kills">The kills</param>
        /// <param name="bossKills">The boss kills</param>
        /// <param name="shots">The shots</param>
        /// <param name="hits">The hits</param>
        /// <param name="weak">The weak</param>
        /// <param name="staggers">The staggers</param>
        /// <param name="glory">The glory</param>
        /// <param name="chainsaw">The chainsaw</param>
        /// <param name="waves">The waves</param>
        /// <param name="summons">The summons</param>
        /// <param name="secrets">The secrets</param>
        /// <param name="deaths">The deaths</param>
        /// <param name="damageDealt">The damage dealt</param>
        /// <param name="damageTaken">The damage taken</param>
        /// <param name="armorFromFlame">The armor from flame</param>
        /// <param name="timeSeconds">The time seconds</param>
        /// <param name="score">The score</param>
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

        /// <summary>
        /// Computes the final score
        /// </summary>
        /// <returns>The score</returns>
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
        /// <summary>
        /// Gets the value of the completed
        /// </summary>
        public bool[] Completed { get; } = new bool[GameConfig.LevelCount];
        /// <summary>
        /// Gets the value of the best time
        /// </summary>
        public float[] BestTime { get; } = new float[GameConfig.LevelCount];
        /// <summary>
        /// Gets the value of the best score
        /// </summary>
        public float[] BestScore { get; } = new float[GameConfig.LevelCount];

        /// <summary>
        /// Resets the campaign
        /// </summary>
        public void ResetCampaign()
        {
            for (int i = 0; i < GameConfig.LevelCount; i++)
            {
                Completed[i] = false;
                BestTime[i] = 0f;
                BestScore[i] = 0f;
            }
        }

        /// <summary>
        /// Ises the level unlocked using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The bool</returns>
        public bool IsLevelUnlocked(int index)
        {
            if (index <= 0) return true;
            if (index >= GameConfig.LevelCount) return false;
            return Completed[index - 1] || index <= HighestUnlocked();
        }

        /// <summary>
        /// Highests the unlocked
        /// </summary>
        /// <returns>The highest</returns>
        public int HighestUnlocked()
        {
            int highest = 0;
            for (int i = 0; i < GameConfig.LevelCount; i++)
            {
                if (Completed[i] && i + 1 < GameConfig.LevelCount) highest = Math.Max(highest, i + 1);
            }
            return highest;
        }

        /// <summary>
        /// Completes the level using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <param name="time">The time</param>
        /// <param name="score">The score</param>
        public void CompleteLevel(int index, float time, float score)
        {
            if (index < 0 || index >= GameConfig.LevelCount) return;
            Completed[index] = true;
            if (BestTime[index] <= 0f || time < BestTime[index]) BestTime[index] = time;
            if (score > BestScore[index]) BestScore[index] = score;
        }

        /// <summary>
        /// Gets the value of the all completed
        /// </summary>
        public bool AllCompleted
        {
            get
            {
                for (int i = 0; i < GameConfig.LevelCount; i++) if (!Completed[i]) return false;
                return true;
            }
        }

        /// <summary>
        /// Weaponses the available at level using the specified level index
        /// </summary>
        /// <param name="levelIndex">The level index</param>
        /// <returns>An enumerable of weapon id</returns>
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
