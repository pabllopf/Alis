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

        /// <summary>Machine operators needed before the unit can move or fight (0 for ordinary units).</summary>
        public int CrewRequired { get; set; }
        /// <summary>Units that can ride inside this transport, mount, ship or siege tower.</summary>
        public int TransportCapacity { get; set; }
        /// <summary>True for ships that navigate water cells and can only be built on a coast.</summary>
        public bool IsNaval { get; set; }
        /// <summary>True for fixed weapons that cannot move and need a crew to fire.</summary>
        public bool IsStationary { get; set; }
        /// <summary>True for mounts and beasts of burden that carry riders.</summary>
        public bool IsAnimal { get; set; }
        /// <summary>Wood consumed per shot by stationary bolt throwers (0 for other units).</summary>
        public int WoodPerShot { get; set; }
        /// <summary>Damage dealt by a charge attack when the unit attacks after moving (0 disables).</summary>
        public float ChargeDamage { get; set; }
        /// <summary>Area damage applied around the impact of ranged siege projectiles (0 disables).</summary>
        public float SplashDamage { get; set; }
        /// <summary>Radius in tiles of the projectile splash, which may also hurt allies.</summary>
        public float SplashRadius { get; set; }
        /// <summary>Area damage applied to nearby units when this beast dies (elephants).</summary>
        public float DeathSplashDamage { get; set; }
        /// <summary>Radius in tiles of the death splash.</summary>
        public float DeathSplashRadius { get; set; }
        /// <summary>True for siege towers and ladders that ignore walls when moving.</summary>
        public bool CanCrossWalls { get; set; }
        /// <summary>True when the unit can be captured by the enemy while unmanned.</summary>
        public bool Captureable { get; set; }
        /// <summary>Radius in tiles of a passive armour aura projected by a crewed station (stationary shields).</summary>
        public float GuardAuraRadius { get; set; }
        /// <summary>Extra armour fraction granted to allied units inside <see cref="GuardAuraRadius" />.</summary>
        public float GuardAuraArmorBonus { get; set; }
        /// <summary>Optional radius in tiles of a temporary healing camp placed by a support ability (0 disables).</summary>
        public float AbilityZoneRadius { get; set; }
        /// <summary>Lifetime in seconds of the deployed healing camp.</summary>
        public float AbilityZoneDuration { get; set; }
        /// <summary>Health restored per second by the deployed healing camp.</summary>
        public float AbilityZoneHealPerSecond { get; set; }

        /// <summary>True when the unit is a machine or ship that needs a crew to operate.</summary>
        public bool NeedsCrew => CrewRequired > 0;
        /// <summary>True when the unit can transport other units.</summary>
        public bool IsTransport => TransportCapacity > 0;

        /// <summary>True for workers that gather resources and construct buildings.</summary>
        public bool IsWorker => Class == "worker";

        /// <summary>True for units that can receive attack orders and stances.</summary>
        public bool IsMilitary => Class != "worker";
    }
}