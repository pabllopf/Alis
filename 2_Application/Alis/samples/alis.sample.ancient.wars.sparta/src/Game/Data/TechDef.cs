using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Data-driven definition of a technology researched at the workshop.</summary>
    public sealed class TechDef
    {
        public string Id { get; set; } = string.Empty;
        public LocalizedText Name { get; set; } = new LocalizedText();
        public LocalizedText Description { get; set; } = new LocalizedText();
        public int CostGold { get; set; }
        public int CostWood { get; set; }
        public float Seconds { get; set; }
        public string Unlocks { get; set; } = string.Empty;
        public string Effect { get; set; } = string.Empty; // armorBonus | gatherMultiplier | damageMultiplier
        public float EffectValue { get; set; }
    }
}