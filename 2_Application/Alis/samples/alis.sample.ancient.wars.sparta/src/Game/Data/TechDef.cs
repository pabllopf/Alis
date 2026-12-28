using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Data-driven definition of a technology researched at the workshop.</summary>
    public sealed class TechDef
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
        /// Gets or sets the value of the description
        /// </summary>
        public LocalizedText Description { get; set; } = new LocalizedText();
        /// <summary>
        /// Gets or sets the value of the cost gold
        /// </summary>
        public int CostGold { get; set; }
        /// <summary>
        /// Gets or sets the value of the cost wood
        /// </summary>
        public int CostWood { get; set; }
        /// <summary>
        /// Gets or sets the value of the seconds
        /// </summary>
        public float Seconds { get; set; }
        /// <summary>
        /// Gets or sets the value of the unlocks
        /// </summary>
        public string Unlocks { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the effect
        /// </summary>
        public string Effect { get; set; } = string.Empty; // armorBonus | gatherMultiplier | damageMultiplier
        /// <summary>
        /// Gets or sets the value of the effect value
        /// </summary>
        public float EffectValue { get; set; }
        /// <summary>Faction id restricted to this technology, or empty when every faction can research it.</summary>
        public string Faction { get; set; } = string.Empty;
        /// <summary>Technology id that must be researched first, or empty.</summary>
        public string RequiresTech { get; set; } = string.Empty;
    }
}