// --------------------------------------------------------------------------
//  File:RogueUpgrade.cs
//  Alis: Rogue sample - level-up upgrades and relic modifiers
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.Rogue
{
    /// <summary>
    ///     One passive upgrade offered after a level-up.
    /// </summary>
    public sealed class RogueUpgradeDef
    {
        /// <summary>Gets or sets the stable upgrade identifier.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the name localization key.</summary>
        public string NameKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the description localization key.</summary>
        public string DescKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the max health bonus.</summary>
        public int MaxHealth { get; set; }

        /// <summary>Gets or sets the attack bonus.</summary>
        public int Attack { get; set; }

        /// <summary>Gets or sets the defense bonus.</summary>
        public int Defense { get; set; }

        /// <summary>Gets or sets the movement speed bonus in percent.</summary>
        public int SpeedPercent { get; set; }

        /// <summary>Gets or sets the max energy bonus.</summary>
        public int MaxEnergy { get; set; }

        /// <summary>Gets or sets the critical chance bonus in percentage points.</summary>
        public int CritPercent { get; set; }

        /// <summary>Gets or sets the lifesteal bonus in percent.</summary>
        public int LifestealPercent { get; set; }

        /// <summary>Gets or sets the bonus potion healing.</summary>
        public int PotionPower { get; set; }

        /// <summary>Gets or sets the extra potions granted immediately.</summary>
        public int PotionCount { get; set; }

        /// <summary>Gets or sets the cooldown reduction in percent.</summary>
        public int CooldownReductionPercent { get; set; }

        /// <summary>Gets or sets the ability damage bonus in percent.</summary>
        public int AbilityPowerPercent { get; set; }

        /// <summary>Gets or sets the gold gain bonus in percent.</summary>
        public int GoldBonusPercent { get; set; }

        /// <summary>Gets or sets the ability area bonus in percent.</summary>
        public int AreaPercent { get; set; }

        /// <summary>Gets or sets the energy regeneration bonus in percent.</summary>
        public int EnergyRegenPercent { get; set; }

        /// <summary>Gets the localized upgrade name.</summary>
        public string DisplayName => RogueLoc.T(NameKey);

        /// <summary>Gets the localized upgrade description.</summary>
        public string Description => RogueLoc.T(DescKey);
    }

    /// <summary>Catalog of passive upgrades and deterministic choice rolling.</summary>
    public static class RogueUpgradeCatalog
    {
        /// <summary>All upgrades available in the game.</summary>
        public static readonly IReadOnlyList<RogueUpgradeDef> All = new[]
        {
            new RogueUpgradeDef
            {
                Id = "vital_heart", NameKey = "upgrade.vital_heart.name", DescKey = "upgrade.vital_heart.desc",
                MaxHealth = 4
            },
            new RogueUpgradeDef
            {
                Id = "honed_edge", NameKey = "upgrade.honed_edge.name", DescKey = "upgrade.honed_edge.desc",
                Attack = 2
            },
            new RogueUpgradeDef
            {
                Id = "iron_skin", NameKey = "upgrade.iron_skin.name", DescKey = "upgrade.iron_skin.desc",
                Defense = 1, MaxHealth = 2
            },
            new RogueUpgradeDef
            {
                Id = "swift_boots", NameKey = "upgrade.swift_boots.name", DescKey = "upgrade.swift_boots.desc",
                SpeedPercent = 8
            },
            new RogueUpgradeDef
            {
                Id = "deep_reservoir", NameKey = "upgrade.deep_reservoir.name", DescKey = "upgrade.deep_reservoir.desc",
                MaxEnergy = 25, EnergyRegenPercent = 15
            },
            new RogueUpgradeDef
            {
                Id = "eagle_eye", NameKey = "upgrade.eagle_eye.name", DescKey = "upgrade.eagle_eye.desc",
                CritPercent = 8
            },
            new RogueUpgradeDef
            {
                Id = "bloodthirst", NameKey = "upgrade.bloodthirst.name", DescKey = "upgrade.bloodthirst.desc",
                LifestealPercent = 5
            },
            new RogueUpgradeDef
            {
                Id = "alchemist", NameKey = "upgrade.alchemist.name", DescKey = "upgrade.alchemist.desc",
                PotionPower = 3, PotionCount = 1
            },
            new RogueUpgradeDef
            {
                Id = "battle_focus", NameKey = "upgrade.battle_focus.name", DescKey = "upgrade.battle_focus.desc",
                CooldownReductionPercent = 15
            },
            new RogueUpgradeDef
            {
                Id = "arcane_fury", NameKey = "upgrade.arcane_fury.name", DescKey = "upgrade.arcane_fury.desc",
                AbilityPowerPercent = 25
            },
            new RogueUpgradeDef
            {
                Id = "gilded_luck", NameKey = "upgrade.gilded_luck.name", DescKey = "upgrade.gilded_luck.desc",
                GoldBonusPercent = 25
            },
            new RogueUpgradeDef
            {
                Id = "wide_arc", NameKey = "upgrade.wide_arc.name", DescKey = "upgrade.wide_arc.desc",
                AreaPercent = 25
            }
        };

        /// <summary>Rolls distinct upgrade choices for a level-up prompt.</summary>
        /// <param name="count">Number of choices to return.</param>
        /// <param name="random">Random generator, passed by reference.</param>
        /// <returns>Distinct upgrade definitions.</returns>
        public static List<RogueUpgradeDef> RollChoices(int count, ref RogueRandom random)
        {
            List<RogueUpgradeDef> pool = new List<RogueUpgradeDef>(All);
            List<RogueUpgradeDef> chosen = new List<RogueUpgradeDef>();
            int target = count < 0 ? 0 : count;
            while (chosen.Count < target && pool.Count > 0)
            {
                int index = random.Range(0, pool.Count);
                chosen.Add(pool[index]);
                pool.RemoveAt(index);
            }

            return chosen;
        }
    }
}
