using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Data-driven definition of a building.</summary>
    public sealed class BuildingDef
    {
        public string Id { get; set; } = string.Empty;
        public LocalizedText Name { get; set; } = new LocalizedText();
        public string Faction { get; set; } = string.Empty;
        public LocalizedText Description { get; set; } = new LocalizedText();
        public int Wood { get; set; }
        public int Gold { get; set; }
        public float BuildSeconds { get; set; }
        public float Hp { get; set; }
        public int Width { get; set; } = 2;
        public int Height { get; set; } = 2;
        public float Armor { get; set; }
        public int WorkerSlots { get; set; }
        public bool IsDropoff { get; set; }
        public int StorageBonus { get; set; }
        public string StorageResource { get; set; } = "all"; // all | gold | wood | food | goldWood
        public int PopCapBonus { get; set; }
        public List<string> Trains { get; set; } = new List<string>();
        public string TrainingMode { get; set; } = "default"; // default | melee | ranged
        public bool Research { get; set; }
        public bool Buildable { get; set; }
        public int MaxCount { get; set; }
        public bool RequiresGoldNode { get; set; }
        public float Sight { get; set; }
        public float FoodPerWorkerSecond { get; set; }
        public float GoldPerWorkerSecond { get; set; }
        public string UpgradesTo { get; set; } = string.Empty;
        public int UpgradeCostGold { get; set; }
        public int UpgradeCostWood { get; set; }
        public float UpgradeSeconds { get; set; }
        public string RequiresBuilding { get; set; } = string.Empty;
        public float AuraRadius { get; set; }
        public float AuraDamageMultiplier { get; set; } = 1f;
        /// <summary>Fraction of movement speed removed from enemies inside <see cref="AuraRadius" />.</summary>
        public float AuraEnemySlow { get; set; }
        /// <summary>Health restored per second to allied units inside <see cref="AuraRadius" />.</summary>
        public float AuraHealPerSecond { get; set; }
        /// <summary>True for wooden and stone walls that occupy a single cell and block movement.</summary>
        public bool IsWall { get; set; }
        /// <summary>True for gates: they block enemies but let their owner pass through.</summary>
        public bool IsGate { get; set; }
        /// <summary>True for wall towers that replace an own wall cell, garrison units and shoot arrows.</summary>
        public bool IsTower { get; set; }
        /// <summary>Maximum number of units or artillery pieces a tower can garrison.</summary>
        public int GarrisonCapacity { get; set; }
        /// <summary>Attack range in tiles of a garrisoned tower.</summary>
        public float TowerRange { get; set; }
        /// <summary>Base arrow damage of a garrisoned tower.</summary>
        public float TowerDamage { get; set; }
        /// <summary>Seconds between tower volleys.</summary>
        public float TowerCooldown { get; set; } = 1f;
        /// <summary>True for hidden traps that trigger when an enemy walks over them.</summary>
        public bool IsTrap { get; set; }
        /// <summary>Remaining trigger damage of a trap.</summary>
        public float TrapDamage { get; set; }
        /// <summary>Trigger radius in tiles of a trap.</summary>
        public float TrapRadius { get; set; }
        /// <summary>True when fire and burning attacks deal extra damage to the building.</summary>
        public bool FireVulnerable { get; set; }
        /// <summary>True when the footprint must touch a water cell.</summary>
        public bool RequiresCoast { get; set; }
        /// <summary>True when ships can be trained here from any shoreline (Persian coast yards).</summary>
        public bool BuildsShipsOnCoast { get; set; }
        /// <summary>Optional technology required before the building can be placed or upgraded to.</summary>
        public string RequiresTech { get; set; } = string.Empty;
    }
}