// --------------------------------------------------------------------------
//  File:ProgressState.cs
//  Alis: SPHERICAL - persistent progress, level records, statistics, achievements, settings and custom levels
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Spherical
{
    /// <summary>
    /// The level progress class
    /// </summary>
    public sealed class LevelProgress
    {
        /// <summary>
        /// The unlocked
        /// </summary>
        public bool Unlocked;
        /// <summary>
        /// The stars
        /// </summary>
        public int Stars;
        /// <summary>
        /// The best time
        /// </summary>
        public float BestTime = -1f;
        /// <summary>
        /// The best orbs
        /// </summary>
        public int BestOrbs;
        /// <summary>
        /// The best keys
        /// </summary>
        public int BestKeys;
        /// <summary>
        /// The best golden
        /// </summary>
        public int BestGolden;
        /// <summary>
        /// The secrets found
        /// </summary>
        public int SecretsFound;
        /// <summary>
        /// The attempts
        /// </summary>
        public int Attempts;
        /// <summary>
        /// The completions
        /// </summary>
        public int Completions;
        /// <summary>
        /// The challenge completed
        /// </summary>
        public bool ChallengeCompleted;
    }

    /// <summary>
    /// The progress state class
    /// </summary>
    public sealed class ProgressState
    {
        /// <summary>
        /// The save version
        /// </summary>
        public int Version = SphericalConstants.SaveVersion;
        /// <summary>
        /// The ordinal
        /// </summary>
        public Dictionary<string, LevelProgress> Levels = new Dictionary<string, LevelProgress>(StringComparer.Ordinal);
        /// <summary>
        /// The ordinal
        /// </summary>
        public HashSet<string> Achievements = new HashSet<string>(StringComparer.Ordinal);
        /// <summary>
        /// The ordinal
        /// </summary>
        public HashSet<string> UnlockedWorlds = new HashSet<string>(StringComparer.Ordinal);
        /// <summary>
        /// The ordinal
        /// </summary>
        public HashSet<string> CompletedChallenges = new HashSet<string>(StringComparer.Ordinal);
        /// <summary>
        /// The spherical settings
        /// </summary>
        public SphericalSettings Settings = new SphericalSettings();
        /// <summary>
        /// The spherical level def
        /// </summary>
        public List<SphericalLevelDef> CustomLevels = new List<SphericalLevelDef>();
        /// <summary>
        /// The total play seconds
        /// </summary>
        public float TotalPlaySeconds;
        /// <summary>
        /// The total restarts
        /// </summary>
        public int TotalRestarts;
        /// <summary>
        /// The total deaths
        /// </summary>
        public int TotalDeaths;
        /// <summary>
        /// The total orbs
        /// </summary>
        public int TotalOrbs;
        /// <summary>
        /// The total golden
        /// </summary>
        public int TotalGolden;
        /// <summary>
        /// The total keys
        /// </summary>
        public int TotalKeys;
        /// <summary>
        /// The total secrets
        /// </summary>
        public int TotalSecrets;
        /// <summary>
        /// The total completions
        /// </summary>
        public int TotalCompletions;
        /// <summary>
        /// The empty
        /// </summary>
        public string LastLevelId = string.Empty;
        /// <summary>
        /// The last mode
        /// </summary>
        public int LastMode = 0;

        /// <summary>
        /// Ensures the defaults
        /// </summary>
        public void EnsureDefaults()
        {
            if (Levels == null) Levels = new Dictionary<string, LevelProgress>(StringComparer.Ordinal);
            if (Achievements == null) Achievements = new HashSet<string>(StringComparer.Ordinal);
            if (UnlockedWorlds == null) UnlockedWorlds = new HashSet<string>(StringComparer.Ordinal);
            if (CompletedChallenges == null) CompletedChallenges = new HashSet<string>(StringComparer.Ordinal);
            if (Settings == null) Settings = new SphericalSettings();
            Settings.Sanitize();
            if (CustomLevels == null) CustomLevels = new List<SphericalLevelDef>();
            UnlockedWorlds.Add(WorldTheme.GreenValley.ToString());
            LevelProgress first = Get("w1_01");
            if (!first.Unlocked) first.Unlocked = true;
        }

        /// <summary>
        /// Gets the level id
        /// </summary>
        /// <param name="levelId">The level id</param>
        /// <returns>The lp</returns>
        public LevelProgress Get(string levelId)
        {
            if (string.IsNullOrEmpty(levelId)) levelId = "w1_01";
            if (!Levels.TryGetValue(levelId, out LevelProgress lp)) { lp = new LevelProgress(); Levels[levelId] = lp; }
            return lp;
        }

        /// <summary>
        /// Ises the level unlocked using the specified level id
        /// </summary>
        /// <param name="levelId">The level id</param>
        /// <returns>The bool</returns>
        public bool IsLevelUnlocked(string levelId) => Get(levelId).Unlocked;

        /// <summary>
        /// Ises the world unlocked using the specified theme
        /// </summary>
        /// <param name="theme">The theme</param>
        /// <returns>The bool</returns>
        public bool IsWorldUnlocked(WorldTheme theme) => UnlockedWorlds == null || UnlockedWorlds.Contains(theme.ToString());

        /// <summary>
        /// Completions the percent
        /// </summary>
        /// <returns>The float</returns>
        public float CompletionPercent()
        {
            int total = SphericalConstants.TotalCampaignLevels;
            int completed = 0; int stars = 0;
            for (int i = 1; i <= total; i++)
            {
                SphericalLevelDef def = LevelCatalog.Get(i);
                if (def == null) continue;
                if (Levels.TryGetValue(def.Id, out LevelProgress lp)) { if (lp.Completions > 0) completed++; stars += lp.Stars; }
            }
            if (total == 0) return 0f;
            return Math.Min(100f, (completed / (float)total) * 80f + (stars / (float)(total * 3)) * 20f);
        }
    }
}
