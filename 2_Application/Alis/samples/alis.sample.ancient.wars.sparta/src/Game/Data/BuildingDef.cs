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
    }
}