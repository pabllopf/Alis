using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Data-driven definition of a weapon or shield.</summary>
    public sealed class EquipmentDef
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
        /// Gets or sets the value of the kind
        /// </summary>
        public string Kind { get; set; } = "weapon"; // weapon | shield
        /// <summary>
        /// Gets or sets the value of the description
        /// </summary>
        public LocalizedText Description { get; set; } = new LocalizedText();
        /// <summary>
        /// Gets or sets the value of the damage
        /// </summary>
        public float Damage { get; set; }
        /// <summary>
        /// Gets or sets the value of the damage type
        /// </summary>
        public string DamageType { get; set; } = "pierce"; // slash | pierce | blunt
        /// <summary>
        /// Gets or sets the value of the range
        /// </summary>
        public float Range { get; set; }
        /// <summary>
        /// Gets or sets the value of the cooldown
        /// </summary>
        public float Cooldown { get; set; } = 1f;
        /// <summary>
        /// Gets or sets the value of the vs building
        /// </summary>
        public float VsBuilding { get; set; } = 0.4f;
        /// <summary>
        /// Gets or sets the value of the ranged
        /// </summary>
        public bool Ranged { get; set; }
        /// <summary>
        /// Gets or sets the value of the two handed
        /// </summary>
        public bool TwoHanded { get; set; }
        /// <summary>
        /// Gets or sets the value of the value
        /// </summary>
        public int Value { get; set; }
        /// <summary>
        /// Gets or sets the value of the armor bonus
        /// </summary>
        public float ArmorBonus { get; set; }
        /// <summary>
        /// Gets or sets the value of the initial
        /// </summary>
        public bool Initial { get; set; }
        /// <summary>
        /// Gets or sets the value of the hidden
        /// </summary>
        public bool Hidden { get; set; }
        /// <summary>
        /// Gets or sets the value of the tech
        /// </summary>
        public string Tech { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the cost gold
        /// </summary>
        public int CostGold { get; set; }
        /// <summary>
        /// Gets or sets the value of the cost wood
        /// </summary>
        public int CostWood { get; set; }
        /// <summary>
        /// Gets or sets the value of the craft seconds
        /// </summary>
        public float CraftSeconds { get; set; }
        /// <summary>Documented weapon family: spear, sword, projectile, axe, blunt, siege or shield.</summary>
        public string Family { get; set; } = string.Empty;

        /// <summary>True when this piece must be unlocked by research and crafted once at the workshop.</summary>
        public bool NeedsCrafting => !Initial && !string.IsNullOrEmpty(Tech);
    }
}