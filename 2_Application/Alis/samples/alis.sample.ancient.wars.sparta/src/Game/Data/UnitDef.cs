using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Data-driven definition of a unit.</summary>
    public sealed class UnitDef
    {
        /// <summary>
        /// Gets or sets the value of the id
        /// </summary>
        public string Id { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the name
        /// </summary>
        public LocalizedText Name { get; set; } = new LocalizedText();
        /// <summary>
        /// Gets or sets the value of the faction
        /// </summary>
        public string Faction { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the class
        /// </summary>
        public string Class { get; set; } = "light"; // worker | light | medium | heavy | hero | support | siege
        /// <summary>
        /// Gets or sets the value of the description
        /// </summary>
        public LocalizedText Description { get; set; } = new LocalizedText();
        /// <summary>
        /// Gets or sets the value of the food
        /// </summary>
        public int Food { get; set; }
        /// <summary>
        /// Gets or sets the value of the gold
        /// </summary>
        public int Gold { get; set; }
        /// <summary>
        /// Gets or sets the value of the wood
        /// </summary>
        public int Wood { get; set; }
        /// <summary>
        /// Gets or sets the value of the train seconds
        /// </summary>
        public float TrainSeconds { get; set; }
        /// <summary>
        /// Gets or sets the value of the hp
        /// </summary>
        public float Hp { get; set; }
        /// <summary>
        /// Gets or sets the value of the speed
        /// </summary>
        public float Speed { get; set; }
        /// <summary>
        /// Gets or sets the value of the armor
        /// </summary>
        public float Armor { get; set; }
        /// <summary>
        /// Gets or sets the value of the armor type
        /// </summary>
        public string ArmorType { get; set; } = "light"; // light | medium | heavy
        /// <summary>
        /// Gets or sets the value of the sight
        /// </summary>
        public float Sight { get; set; }
        /// <summary>
        /// Gets or sets the value of the pop
        /// </summary>
        public int Pop { get; set; } = 1;
        /// <summary>
        /// Gets or sets the value of the upkeep
        /// </summary>
        public float Upkeep { get; set; }
        /// <summary>
        /// Gets or sets the value of the carry capacity
        /// </summary>
        public int CarryCapacity { get; set; }
        /// <summary>
        /// Gets or sets the value of the gather rate
        /// </summary>
        public float GatherRate { get; set; }
        /// <summary>
        /// Gets or sets the value of the build power
        /// </summary>
        public float BuildPower { get; set; }
        /// <summary>
        /// Gets or sets the value of the default primary weapon
        /// </summary>
        public string DefaultPrimaryWeapon { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the default secondary weapon
        /// </summary>
        public string DefaultSecondaryWeapon { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the default shield
        /// </summary>
        public string DefaultShield { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the can equip weapons
        /// </summary>
        public bool CanEquipWeapons { get; set; }
        /// <summary>
        /// Gets or sets the value of the can equip shield
        /// </summary>
        public bool CanEquipShield { get; set; }
        /// <summary>
        /// Gets or sets the value of the aura
        /// </summary>
        public float Aura { get; set; }
        /// <summary>
        /// Gets or sets the value of the aura damage multiplier
        /// </summary>
        public float AuraDamageMultiplier { get; set; } = 1f;
        /// <summary>
        /// Gets or sets the value of the is hero
        /// </summary>
        public bool IsHero { get; set; }
        /// <summary>
        /// Gets or sets the value of the ability id
        /// </summary>
        public string AbilityId { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the ability name
        /// </summary>
        public LocalizedText AbilityName { get; set; } = new LocalizedText();
        /// <summary>
        /// Gets or sets the value of the ability cooldown
        /// </summary>
        public float AbilityCooldown { get; set; }
        /// <summary>
        /// Gets or sets the value of the ability duration
        /// </summary>
        public float AbilityDuration { get; set; }
        /// <summary>
        /// Gets or sets the value of the ability radius
        /// </summary>
        public float AbilityRadius { get; set; }
        /// <summary>
        /// Gets or sets the value of the ability multiplier
        /// </summary>
        public float AbilityMultiplier { get; set; } = 1f;
        /// <summary>
        /// Gets or sets the value of the ability effect
        /// </summary>
        public string AbilityEffect { get; set; } = string.Empty; // heal | areaDamage | blindBurn | armorPoison | healSummon
        /// <summary>
        /// Gets or sets the value of the ability value
        /// </summary>
        public float AbilityValue { get; set; }
        /// <summary>
        /// Gets or sets the value of the ability status
        /// </summary>
        public string AbilityStatus { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the ability status value
        /// </summary>
        public float AbilityStatusValue { get; set; }
        /// <summary>
        /// Gets or sets the value of the ability status duration
        /// </summary>
        public float AbilityStatusDuration { get; set; }
        /// <summary>
        /// Gets or sets the value of the ability reveal radius
        /// </summary>
        public float AbilityRevealRadius { get; set; }
        /// <summary>
        /// Gets or sets the value of the ability summon
        /// </summary>
        public string AbilitySummon { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the hero skills
        /// </summary>
        public List<HeroSkillDef> HeroSkills { get; set; } = new List<HeroSkillDef>();
        /// <summary>
        /// Gets or sets the value of the sprite
        /// </summary>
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