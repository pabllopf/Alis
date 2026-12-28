// --------------------------------------------------------------------------
//  File:RogueAbility.cs
//  Alis: Rogue sample - active abilities and cooldown definitions
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.Rogue
{
    /// <summary>Active abilities usable by the hero.</summary>
    public enum RogueAbilityKind
    {
        /// <summary>Area attack around the hero.</summary>
        Whirlwind,

        /// <summary>Projectile fired toward the facing direction.</summary>
        ShadowBolt,

        /// <summary>Short dash with brief invulnerability.</summary>
        Blink
    }

    /// <summary>Static definition of one active ability.</summary>
    public sealed class RogueAbilityDef
    {
        /// <summary>Gets or sets the ability kind.</summary>
        public RogueAbilityKind Kind { get; set; }

        /// <summary>Gets or sets the name localization key.</summary>
        public string NameKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the description localization key.</summary>
        public string DescKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the keyboard shortcut label.</summary>
        public string KeyHint { get; set; } = string.Empty;

        /// <summary>Gets or sets the energy cost.</summary>
        public int EnergyCost { get; set; }

        /// <summary>Gets or sets the base cooldown in seconds.</summary>
        public float Cooldown { get; set; }

        /// <summary>Gets the localized ability name.</summary>
        public string DisplayName => RogueLoc.T(NameKey);

        /// <summary>Gets the localized ability description.</summary>
        public string Description => RogueLoc.T(DescKey);
    }

    /// <summary>Catalog of active abilities.</summary>
    public static class RogueAbilityCatalog
    {
        /// <summary>All active abilities indexed by <see cref="RogueAbilityKind" />.</summary>
        public static readonly RogueAbilityDef[] All =
        {
            new RogueAbilityDef
            {
                Kind = RogueAbilityKind.Whirlwind,
                NameKey = "ability.whirlwind.name",
                DescKey = "ability.whirlwind.desc",
                KeyHint = "Q",
                EnergyCost = 25,
                Cooldown = 4f
            },
            new RogueAbilityDef
            {
                Kind = RogueAbilityKind.ShadowBolt,
                NameKey = "ability.shadowbolt.name",
                DescKey = "ability.shadowbolt.desc",
                KeyHint = "R",
                EnergyCost = 18,
                Cooldown = 2.5f
            },
            new RogueAbilityDef
            {
                Kind = RogueAbilityKind.Blink,
                NameKey = "ability.blink.name",
                DescKey = "ability.blink.desc",
                KeyHint = "F",
                EnergyCost = 15,
                Cooldown = 3f
            }
        };

        /// <summary>Gets the definition of an ability kind.</summary>
        /// <param name="kind">Ability kind.</param>
        /// <returns>Ability definition.</returns>
        public static RogueAbilityDef Get(RogueAbilityKind kind)
        {
            int index = (int) kind;
            if (index < 0 || index >= All.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(kind));
            }

            return All[index];
        }
    }
}
