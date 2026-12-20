using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Data-driven definition of a unit.</summary>
    public sealed class UnitDef
    {
        public string Id { get; set; } = string.Empty;
        public LocalizedText Name { get; set; } = new LocalizedText();
        public string Faction { get; set; } = string.Empty;
        public string Class { get; set; } = "light"; // worker | light | medium | heavy | hero | support | siege
        public LocalizedText Description { get; set; } = new LocalizedText();
        public int Food { get; set; }
        public int Gold { get; set; }
        public int Wood { get; set; }
        public float TrainSeconds { get; set; }
        public float Hp { get; set; }
        public float Speed { get; set; }
        public float Armor { get; set; }
        public string ArmorType { get; set; } = "light"; // light | medium | heavy
        public float Sight { get; set; }
        public int Pop { get; set; } = 1;
        public float Upkeep { get; set; }
        public int CarryCapacity { get; set; }
        public float GatherRate { get; set; }
        public float BuildPower { get; set; }
        public string DefaultPrimaryWeapon { get; set; } = string.Empty;
        public string DefaultSecondaryWeapon { get; set; } = string.Empty;
        public string DefaultShield { get; set; } = string.Empty;
        public bool CanEquipWeapons { get; set; }
        public bool CanEquipShield { get; set; }
        public float Aura { get; set; }
        public float AuraDamageMultiplier { get; set; } = 1f;
        public bool IsHero { get; set; }
        public string AbilityId { get; set; } = string.Empty;
        public LocalizedText AbilityName { get; set; } = new LocalizedText();
        public float AbilityCooldown { get; set; }
        public float AbilityDuration { get; set; }
        public float AbilityRadius { get; set; }
        public float AbilityMultiplier { get; set; } = 1f;
        public string AbilityEffect { get; set; } = string.Empty; // heal | areaDamage | blindBurn | armorPoison | healSummon
        public float AbilityValue { get; set; }
        public string AbilityStatus { get; set; } = string.Empty;
        public float AbilityStatusValue { get; set; }
        public float AbilityStatusDuration { get; set; }
        public float AbilityRevealRadius { get; set; }
        public string AbilitySummon { get; set; } = string.Empty;
        public List<HeroSkillDef> HeroSkills { get; set; } = new List<HeroSkillDef>();
        public string Sprite { get; set; } = string.Empty;

        /// <summary>True for workers that gather resources and construct buildings.</summary>
        public bool IsWorker => Class == "worker";

        /// <summary>True for units that can receive attack orders and stances.</summary>
        public bool IsMilitary => Class != "worker";
    }
}