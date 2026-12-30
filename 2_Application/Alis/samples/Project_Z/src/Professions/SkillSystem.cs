// --------------------------------------------------------------------------
//  File:SkillSystem.cs
//  Alis: PROJECT Z - action-driven skill experience and level progression
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The skill system class
    /// </summary>
    public static class SkillSystem
    {
        /// <summary>
        /// The max level
        /// </summary>
        public const int MaxLevel = 10;

        /// <summary>
        /// Xps the for next level using the specified current level
        /// </summary>
        /// <param name="currentLevel">The current level</param>
        /// <returns>The float</returns>
        public static float XpForNextLevel(int currentLevel)
        {
            int level = Math.Max(0, Math.Min(MaxLevel - 1, currentLevel));
            return 80f + level * 55f;
        }

        /// <summary>Adds experience from a real action. Returns the number of levels gained.</summary>
        public static int GainXp(CharacterState c, SkillType skill, float amount)
        {
            if (c == null || c.Skills == null || amount <= 0f) return 0;
            int idx = (int)skill;
            if (idx < 0 || idx >= c.Skills.Levels.Length) return 0;
            if (c.HasTrait(TraitType.GoodMemory)) amount *= 1.15f;
            int levelsGained = 0;
            c.Skills.Xp[idx] += amount;
            while (c.Skills.Levels[idx] < MaxLevel && c.Skills.Xp[idx] >= XpForNextLevel(c.Skills.Levels[idx]))
            {
                c.Skills.Xp[idx] -= XpForNextLevel(c.Skills.Levels[idx]);
                c.Skills.Levels[idx]++;
                levelsGained++;
            }
            if (c.Skills.Levels[idx] >= MaxLevel) c.Skills.Xp[idx] = 0f;
            return levelsGained;
        }

        /// <summary>
        /// Levels the c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="skill">The skill</param>
        /// <returns>The int</returns>
        public static int Level(CharacterState c, SkillType skill)
        {
            if (c == null || c.Skills == null) return 0;
            return c.Skills.Level(skill);
        }

        /// <summary>
        /// Progresses the to next level using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="skill">The skill</param>
        /// <returns>The float</returns>
        public static float ProgressToNextLevel(CharacterState c, SkillType skill)
        {
            if (c == null || c.Skills == null) return 0f;
            int level = c.Skills.Level(skill);
            if (level >= MaxLevel) return 1f;
            return Math.Max(0f, Math.Min(1f, c.Skills.Experience(skill) / XpForNextLevel(level)));
        }

        /// <summary>
        /// Sets the level using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="skill">The skill</param>
        /// <param name="level">The level</param>
        public static void SetLevel(CharacterState c, SkillType skill, int level)
        {
            if (c == null || c.Skills == null) return;
            int idx = (int)skill;
            c.Skills.Levels[idx] = Math.Max(0, Math.Min(MaxLevel, level));
            c.Skills.Xp[idx] = 0f;
        }

        /// <summary>
        /// Bonuses the summary using the specified skill
        /// </summary>
        /// <param name="skill">The skill</param>
        /// <param name="level">The level</param>
        /// <returns>The string</returns>
        public static string BonusSummary(SkillType skill, int level)
        {
            switch (skill)
            {
                case SkillType.Strength: return "+" + (level * 0.45f).ToString("0.0") + " kg carry, +" + (level * 0.035f * 100f).ToString("0") + "% melee damage";
                case SkillType.Endurance: return "+" + (level * 6) + " stamina, +" + (level * 0.2f).ToString("0.0") + " kg carry";
                case SkillType.Speed: return "+" + (level * 1.5f).ToString("0.0") + "% movement speed";
                case SkillType.Melee: return "+" + (level * 4) + "% melee accuracy and damage";
                case SkillType.Firearms: return "+" + (level * 5) + "% aim, faster reload";
                case SkillType.Carpentry: return "Sturdier barricades and faster building";
                case SkillType.Mechanics: return "Better vehicle repairs and hotwiring";
                case SkillType.Electrical: return "Generator efficiency and wiring";
                case SkillType.Cooking: return "Safer meals, more nutrition, less poison risk";
                case SkillType.Farming: return "Better crop yields";
                case SkillType.FirstAid: return "Faster healing and safer treatment";
                case SkillType.Fishing: return "More fish per catch";
                case SkillType.Foraging: return "Better wild food and herb yields";
                default: return "Quieter movement and harder detection";
            }
        }
    }
}
