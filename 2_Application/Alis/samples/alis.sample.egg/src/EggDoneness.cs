namespace Alis.Sample.Egg
{
    /// <summary>
    ///     Identifies how well the egg was cooked when served.
    /// </summary>
    public enum EggDoneness
    {
        /// <summary>Still raw and runny.</summary>
        Raw,

        /// <summary>Set white but undercooked yolk.</summary>
        Undercooked,

        /// <summary>Cooked in the ideal doneness window.</summary>
        Perfect,

        /// <summary>Cooked past the ideal window but not fully burnt.</summary>
        Overcooked,

        /// <summary>Left on the heat too long.</summary>
        Burnt
    }
}