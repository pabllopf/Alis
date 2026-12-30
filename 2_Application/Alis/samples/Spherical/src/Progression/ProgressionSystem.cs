// --------------------------------------------------------------------------
//  File:ProgressionSystem.cs
//  Alis: SPHERICAL - star rating, medals, achievements and progress updates
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Spherical
{
    /// <summary>
    /// The achievement def class
    /// </summary>
    public sealed class AchievementDef
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
    }

    /// <summary>
    /// The achievement catalog class
    /// </summary>
    public static class AchievementCatalog
    {
        /// <summary>
        /// The description
        /// </summary>
        public static readonly AchievementDef[] All =
        {
            new AchievementDef { Id = "first_completion", Name = "First Roll", Description = "Complete your first level." },
            new AchievementDef { Id = "world1", Name = "Valley Wanderer", Description = "Complete all Green Valley levels." },
            new AchievementDef { Id = "world2", Name = "Factory Breaker", Description = "Complete all Industrial Complex levels." },
            new AchievementDef { Id = "world3", Name = "Ice Breaker", Description = "Complete all Frozen Domain levels." },
            new AchievementDef { Id = "world4", Name = "Circuit Runner", Description = "Complete all Magnetic Lab levels." },
            new AchievementDef { Id = "world5", Name = "Core Survivor", Description = "Complete all Gravity Core levels." },
            new AchievementDef { Id = "campaign", Name = "Spherical Master", Description = "Complete all 50 campaign levels." },
            new AchievementDef { Id = "orb_collector", Name = "Orb Collector", Description = "Collect 25 Energy Orbs." },
            new AchievementDef { Id = "golden_hunter", Name = "Golden Hunter", Description = "Collect 5 Golden Spheres." },
            new AchievementDef { Id = "key_keeper", Name = "Key Keeper", Description = "Find 10 Hidden Keys." },
            new AchievementDef { Id = "secret_seeker", Name = "Secret Seeker", Description = "Discover 15 Secret Chambers." },
            new AchievementDef { Id = "three_stars", Name = "Perfectionist", Description = "Earn three stars on any level." },
            new AchievementDef { Id = "speed_demon", Name = "Speed Demon", Description = "Beat a level's gold time." },
            new AchievementDef { Id = "challenge_runner", Name = "Challenge Runner", Description = "Complete any Challenge Mode trial." },
            new AchievementDef { Id = "editor", Name = "Level Architect", Description = "Create and test a custom level." }
        };

        /// <summary>
        /// Gets the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The achievement def</returns>
        public static AchievementDef Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return null;
        }
    }

    /// <summary>
    /// The star rating class
    /// </summary>
    public static class StarRating
    {
        /// <summary>
        /// Calculates the level
        /// </summary>
        /// <param name="level">The level</param>
        /// <param name="result">The result</param>
        /// <returns>The int</returns>
        public static int Calculate(SphericalLevelDef level, SphericalRunResult result)
        {
            if (result == null || !result.Completed) return 0;
            float score = 0f;
            // Time: up to 1.0
            if (result.TimeSeconds <= level.GoldTime) score += 1.0f;
            else if (result.TimeSeconds <= level.ParTime) score += 0.5f;
            // Clean execution: up to 1.0
            if (result.Restarts == 0 && result.Failures == 0) score += 1.0f;
            else if (result.Restarts <= 1 && result.Failures <= 2) score += 0.5f;
            // Optional collectibles: up to 1.0
            int totalOptional = result.TotalOrbs + result.TotalGolden + result.TotalKeys;
            if (totalOptional == 0) score += 1.0f;
            else
            {
                float ratio = (result.Orbs + result.GoldenSpheres + result.Keys) / (float)totalOptional;
                if (ratio >= 0.75f) score += 1.0f; else if (ratio >= 0.4f) score += 0.5f;
            }
            // Secrets: up to 0.5
            if (result.TotalSecrets == 0 || result.SecretsFound >= result.TotalSecrets) score += 0.5f;
            int stars = score >= 2.7f ? 3 : score >= 1.0f ? 2 : 1;
            return Math.Max(1, Math.Min(3, stars));
        }
    }

    /// <summary>
    /// The progression system class
    /// </summary>
    public static class ProgressionSystem
    {
        /// <summary>
        /// Applies the result using the specified state
        /// </summary>
        /// <param name="state">The state</param>
        /// <param name="level">The level</param>
        /// <param name="result">The result</param>
        /// <param name="challenge">The challenge</param>
        /// <param name="mode">The mode</param>
        /// <returns>The stars</returns>
        public static int ApplyResult(ProgressState state, SphericalLevelDef level, SphericalRunResult result, ChallengeDef challenge = null, GameMode mode = GameMode.Campaign)
        {
            if (state == null || level == null || result == null) return 0;
            state.EnsureDefaults();
            LevelProgress lp = state.Get(level.Id);
            lp.Attempts++;
            state.TotalPlaySeconds += result.TimeSeconds;
            state.TotalRestarts += result.Restarts;
            state.TotalDeaths += result.Deaths + result.Failures;
            state.TotalOrbs = Math.Max(state.TotalOrbs, 0);
            if (!result.Completed) return 0;
            lp.Completions++; lp.Unlocked = true;
            state.TotalCompletions++;
            int stars = StarRating.Calculate(level, result);
            result.Stars = stars;
            if (stars > lp.Stars) lp.Stars = stars;
            if (lp.BestTime <= 0f || result.TimeSeconds < lp.BestTime) { result.NewBestTime = true; lp.BestTime = result.TimeSeconds; }
            if (result.Orbs > lp.BestOrbs) { state.TotalOrbs += result.Orbs - lp.BestOrbs; lp.BestOrbs = result.Orbs; }
            if (result.Keys > lp.BestKeys) { state.TotalKeys += result.Keys - lp.BestKeys; lp.BestKeys = result.Keys; }
            if (result.GoldenSpheres > lp.BestGolden) { state.TotalGolden += result.GoldenSpheres - lp.BestGolden; lp.BestGolden = result.GoldenSpheres; }
            if (result.SecretsFound > lp.SecretsFound) { state.TotalSecrets += result.SecretsFound - lp.SecretsFound; lp.SecretsFound = result.SecretsFound; }
            if (challenge != null) { lp.ChallengeCompleted = true; state.CompletedChallenges.Add(challenge.Id); Unlock(state, "challenge_runner"); }
            // Unlock the next campaign level and world.
            if (level.CampaignIndex >= 1 && level.CampaignIndex < SphericalConstants.TotalCampaignLevels)
            {
                SphericalLevelDef next = LevelCatalog.Get(level.CampaignIndex + 1);
                if (next != null) { state.Get(next.Id).Unlocked = true; state.UnlockedWorlds.Add(next.Theme.ToString()); }
            }
            state.LastLevelId = level.Id;
            state.LastMode = (int)mode;
            EvaluateAchievements(state, level, result);
            return stars;
        }

        /// <summary>
        /// Evaluates the achievements using the specified state
        /// </summary>
        /// <param name="state">The state</param>
        /// <param name="level">The level</param>
        /// <param name="result">The result</param>
        public static void EvaluateAchievements(ProgressState state, SphericalLevelDef level, SphericalRunResult result)
        {
            if (state.TotalCompletions >= 1) Unlock(state, "first_completion");
            if (result.Stars >= 3) Unlock(state, "three_stars");
            if (result.TimeSeconds <= level.GoldTime) Unlock(state, "speed_demon");
            if (state.TotalOrbs >= 25) Unlock(state, "orb_collector");
            if (state.TotalGolden >= 5) Unlock(state, "golden_hunter");
            if (state.TotalKeys >= 10) Unlock(state, "key_keeper");
            if (state.TotalSecrets >= 15) Unlock(state, "secret_seeker");
            CheckWorld(state, WorldTheme.GreenValley, "world1");
            CheckWorld(state, WorldTheme.IndustrialComplex, "world2");
            CheckWorld(state, WorldTheme.FrozenDomain, "world3");
            CheckWorld(state, WorldTheme.MagneticLab, "world4");
            CheckWorld(state, WorldTheme.GravityCore, "world5");
            int completed = 0;
            for (int i = 1; i <= SphericalConstants.TotalCampaignLevels; i++)
            {
                SphericalLevelDef d = LevelCatalog.Get(i);
                if (d != null && state.Levels.TryGetValue(d.Id, out LevelProgress lp) && lp.Completions > 0) completed++;
            }
            if (completed >= SphericalConstants.TotalCampaignLevels) Unlock(state, "campaign");
        }

        /// <summary>
        /// Checks the world using the specified state
        /// </summary>
        /// <param name="state">The state</param>
        /// <param name="theme">The theme</param>
        /// <param name="achievement">The achievement</param>
        private static void CheckWorld(ProgressState state, WorldTheme theme, string achievement)
        {
            List<SphericalLevelDef> levels = LevelCatalog.ForWorld(theme);
            for (int i = 0; i < levels.Count; i++)
            {
                if (!state.Levels.TryGetValue(levels[i].Id, out LevelProgress lp) || lp.Completions <= 0) return;
            }
            if (levels.Count > 0) Unlock(state, achievement);
        }

        /// <summary>
        /// Unlocks the state
        /// </summary>
        /// <param name="state">The state</param>
        /// <param name="id">The id</param>
        /// <returns>The bool</returns>
        public static bool Unlock(ProgressState state, string id)
        {
            if (state == null || string.IsNullOrEmpty(id)) return false;
            return state.Achievements.Add(id);
        }

        /// <summary>
        /// Totals the stars using the specified state
        /// </summary>
        /// <param name="state">The state</param>
        /// <returns>The sum</returns>
        public static int TotalStars(ProgressState state)
        {
            if (state?.Levels == null) return 0;
            int sum = 0;
            foreach (KeyValuePair<string, LevelProgress> kv in state.Levels) sum += Math.Max(0, Math.Min(3, kv.Value.Stars));
            return sum;
        }
    }
}
