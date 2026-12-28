using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Data-driven definition of a building.</summary>
    public sealed class BuildingDef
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
        /// Gets or sets the value of the description
        /// </summary>
        public LocalizedText Description { get; set; } = new LocalizedText();
        /// <summary>
        /// Gets or sets the value of the wood
        /// </summary>
        public int Wood { get; set; }
        /// <summary>
        /// Gets or sets the value of the gold
        /// </summary>
        public int Gold { get; set; }
        /// <summary>
        /// Gets or sets the value of the build seconds
        /// </summary>
        public float BuildSeconds { get; set; }
        /// <summary>
        /// Gets or sets the value of the hp
        /// </summary>
        public float Hp { get; set; }
        /// <summary>
        /// Gets or sets the value of the width
        /// </summary>
        public int Width { get; set; } = 2;
        /// <summary>
        /// Gets or sets the value of the height
        /// </summary>
        public int Height { get; set; } = 2;
        /// <summary>
        /// Gets or sets the value of the armor
        /// </summary>
        public float Armor { get; set; }
        /// <summary>
        /// Gets or sets the value of the worker slots
        /// </summary>
        public int WorkerSlots { get; set; }
        /// <summary>
        /// Gets or sets the value of the is dropoff
        /// </summary>
        public bool IsDropoff { get; set; }
        /// <summary>
        /// Gets or sets the value of the storage bonus
        /// </summary>
        public int StorageBonus { get; set; }
        /// <summary>
        /// Gets or sets the value of the storage resource
        /// </summary>
        public string StorageResource { get; set; } = "all"; // all | gold | wood | food | goldWood
        /// <summary>
        /// Gets or sets the value of the pop cap bonus
        /// </summary>
        public int PopCapBonus { get; set; }
        /// <summary>
        /// Gets or sets the value of the trains
        /// </summary>
        public List<string> Trains { get; set; } = new List<string>();
        /// <summary>
        /// Gets or sets the value of the training mode
        /// </summary>
        public string TrainingMode { get; set; } = "default"; // default | melee | ranged
        /// <summary>
        /// Gets or sets the value of the research
        /// </summary>
        public bool Research { get; set; }
        /// <summary>
        /// Gets or sets the value of the buildable
        /// </summary>
        public bool Buildable { get; set; }
        /// <summary>
        /// Gets or sets the value of the max count
        /// </summary>
        public int MaxCount { get; set; }
        /// <summary>
        /// Gets or sets the value of the requires gold node
        /// </summary>
        public bool RequiresGoldNode { get; set; }
        /// <summary>
        /// Gets or sets the value of the sight
        /// </summary>
        public float Sight { get; set; }
        /// <summary>
        /// Gets or sets the value of the food per worker second
        /// </summary>
        public float FoodPerWorkerSecond { get; set; }
        /// <summary>
        /// Gets or sets the value of the gold per worker second
        /// </summary>
        public float GoldPerWorkerSecond { get; set; }
        /// <summary>
        /// Gets or sets the value of the upgrades to
        /// </summary>
        public string UpgradesTo { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the upgrade cost gold
        /// </summary>
        public int UpgradeCostGold { get; set; }
        /// <summary>
        /// Gets or sets the value of the upgrade cost wood
        /// </summary>
        public int UpgradeCostWood { get; set; }
        /// <summary>
        /// Gets or sets the value of the upgrade seconds
        /// </summary>
        public float UpgradeSeconds { get; set; }
        /// <summary>
        /// Gets or sets the value of the requires building
        /// </summary>
        public string RequiresBuilding { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the aura radius
        /// </summary>
        public float AuraRadius { get; set; }
        /// <summary>
        /// Gets or sets the value of the aura damage multiplier
        /// </summary>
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