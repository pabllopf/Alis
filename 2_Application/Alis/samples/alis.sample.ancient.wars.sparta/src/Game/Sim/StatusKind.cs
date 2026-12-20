namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Kinds of timed statuses a support ability or area attack can apply.</summary>
    public enum StatusKind
    {
        /// <summary>Deals damage over time.</summary>
        Poison,
        /// <summary>Deals fire damage over time.</summary>
        Burn,
        /// <summary>The unit cannot attack or acquire targets.</summary>
        Blindness,
        /// <summary>Reduces movement speed by the magnitude fraction.</summary>
        Slow,
        /// <summary>Reduces armour by the magnitude fraction.</summary>
        ArmorBreak,
        /// <summary>Increases outgoing damage by the magnitude fraction.</summary>
        DamageBuff,
        /// <summary>Restores health over time at the magnitude per second.</summary>
        Regen
    }
}