using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Data-driven hero skill offered when a hero reaches a level.</summary>
    public sealed class HeroSkillDef
    {
        public string Id { get; set; } = string.Empty;
        public int Level { get; set; } = 2;
        public LocalizedText Name { get; set; } = new LocalizedText();
        public LocalizedText Description { get; set; } = new LocalizedText();
        public string Effect { get; set; } = string.Empty; // heroDamage | commandAura | maxHealth | abilityPower | abilityRadius | abilityCooldown | armorBonus
        public float EffectValue { get; set; }
    }
}