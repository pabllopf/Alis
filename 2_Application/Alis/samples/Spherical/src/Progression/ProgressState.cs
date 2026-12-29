// --------------------------------------------------------------------------
//  File:ProgressState.cs
//  Alis: SPHERICAL - persistent progress, level records, statistics, achievements, settings and custom levels
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Spherical
{
    public sealed class LevelProgress
    {
        public bool Unlocked;
        public int Stars;
        public float BestTime = -1f;
        public int BestOrbs;
        public int BestKeys;
        public int BestGolden;
        public int SecretsFound;
        public int Attempts;
        public int Completions;
        public bool ChallengeCompleted;
    }

    public sealed class ProgressState
    {
        public int Version = SphericalConstants.SaveVersion;
        public Dictionary<string, LevelProgress> Levels = new Dictionary<string, LevelProgress>(StringComparer.Ordinal);
        public HashSet<string> Achievements = new HashSet<string>(StringComparer.Ordinal);
        public HashSet<string> UnlockedWorlds = new HashSet<string>(StringComparer.Ordinal);
        public HashSet<string> CompletedChallenges = new HashSet<string>(StringComparer.Ordinal);
        public SphericalSettings Settings = new SphericalSettings();
        public List<SphericalLevelDef> CustomLevels = new List<SphericalLevelDef>();
        public float TotalPlaySeconds;
        public int TotalRestarts;
        public int TotalDeaths;
        public int TotalOrbs;
        public int TotalGolden;
        public int TotalKeys;
        public int TotalSecrets;
        public int TotalCompletions;
        public string LastLevelId = string.Empty;
        public int LastMode = 0;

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

        public LevelProgress Get(string levelId)
        {
            if (string.IsNullOrEmpty(levelId)) levelId = "w1_01";
            if (!Levels.TryGetValue(levelId, out LevelProgress lp)) { lp = new LevelProgress(); Levels[levelId] = lp; }
            return lp;
        }

        public bool IsLevelUnlocked(string levelId) => Get(levelId).Unlocked;

        public bool IsWorldUnlocked(WorldTheme theme) => UnlockedWorlds == null || UnlockedWorlds.Contains(theme.ToString());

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
