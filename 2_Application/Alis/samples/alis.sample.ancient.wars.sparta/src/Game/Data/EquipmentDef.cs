using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Data-driven definition of a weapon or shield.</summary>
    public sealed class EquipmentDef
    {
        public string Id { get; set; } = string.Empty;
        public LocalizedText Name { get; set; } = new LocalizedText();
        public string Kind { get; set; } = "weapon"; // weapon | shield
        public LocalizedText Description { get; set; } = new LocalizedText();
        public float Damage { get; set; }
        public string DamageType { get; set; } = "pierce"; // slash | pierce | blunt
        public float Range { get; set; }
        public float Cooldown { get; set; } = 1f;
        public float VsBuilding { get; set; } = 0.4f;
        public bool Ranged { get; set; }
        public bool TwoHanded { get; set; }
        public int Value { get; set; }
        public float ArmorBonus { get; set; }
        public bool Initial { get; set; }
        public bool Hidden { get; set; }
        public string Tech { get; set; } = string.Empty;
        public int CostGold { get; set; }
        public int CostWood { get; set; }
        public float CraftSeconds { get; set; }
        /// <summary>Documented weapon family: spear, sword, projectile, axe, blunt, siege or shield.</summary>
        public string Family { get; set; } = string.Empty;

        /// <summary>True when this piece must be unlocked by research and crafted once at the workshop.</summary>
        public bool NeedsCrafting => !Initial && !string.IsNullOrEmpty(Tech);
    }
}