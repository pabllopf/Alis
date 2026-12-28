using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Data-driven hero skill offered when a hero reaches a level.</summary>
    public sealed class HeroSkillDef
    {
        /// <summary>
        /// Gets or sets the value of the id
        /// </summary>
        public string Id { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the level
        /// </summary>
        public int Level { get; set; } = 2;
        /// <summary>
        /// Gets or sets the value of the name
        /// </summary>
        public LocalizedText Name { get; set; } = new LocalizedText();
        /// <summary>
        /// Gets or sets the value of the description
        /// </summary>
        public LocalizedText Description { get; set; } = new LocalizedText();
        /// <summary>
        /// Gets or sets the value of the effect
        /// </summary>
        public string Effect { get; set; } = string.Empty; // heroDamage | commandAura | maxHealth | abilityPower | abilityRadius | abilityCooldown | armorBonus
        /// <summary>
        /// Gets or sets the value of the effect value
        /// </summary>
        public float EffectValue { get; set; }
    }
}