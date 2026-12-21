using System;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Equipment currently carried by a unit. Empty strings mean an empty slot.</summary>
    public struct Loadout : IEquatable<Loadout>
    {
        /// <summary>Weapon id used as primary attack.</summary>
        public string Primary;

        /// <summary>Weapon id used as secondary attack (optional).</summary>
        public string Secondary;

        /// <summary>Shield id (optional).</summary>
        public string Shield;

        /// <summary>Creates a loadout with the given slot values.</summary>
        public Loadout(string primary, string secondary, string shield)
        {
            Primary = primary ?? string.Empty;
            Secondary = secondary ?? string.Empty;
            Shield = shield ?? string.Empty;
        }

        /// <summary>True when a secondary weapon is equipped.</summary>
        public bool HasSecondary => !string.IsNullOrEmpty(Secondary);

        /// <summary>True when a shield is equipped.</summary>
        public bool HasShield => !string.IsNullOrEmpty(Shield);

        /// <inheritdoc />
        public bool Equals(Loadout other) => Primary == other.Primary && Secondary == other.Secondary && Shield == other.Shield;

        /// <inheritdoc />
        public override bool Equals(object obj) => obj is Loadout other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() => HashCode.Combine(Primary, Secondary, Shield);

        /// <summary>Returns a readable summary such as "long_spear + short_bow + aspis".</summary>
        public override string ToString()
        {
            string text = Primary ?? string.Empty;
            if (HasSecondary) text += " + " + Secondary;
            if (HasShield) text += " + " + Shield;
            return text;
        }
    }
}