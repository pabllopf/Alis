namespace Alis.Sample.Egg
{
    /// <summary>
    ///     Identifies the special kitchen order active during a round.
    /// </summary>
    public enum EggOrder
    {
        /// <summary>Standard cooking round without extra modifiers.</summary>
        Standard,

        /// <summary>Perfect eggs pay an extra 50% bonus.</summary>
        Golden,

        /// <summary>Rush order with a countdown timer and perfect time bonus.</summary>
        Rush,

        /// <summary>Harvest special where collected ingredients are worth more.</summary>
        Harvest
    }

    /// <summary>
    ///     Identifies one collectible kitchen ingredient.
    /// </summary>
    public enum EggIngredientKind
    {
        /// <summary>Salt shaker.</summary>
        Salt,

        /// <summary>Pepper grinder.</summary>
        Pepper,

        /// <summary>Chili pepper.</summary>
        Chili,

        /// <summary>Fresh herb sprig.</summary>
        Herb
    }

    /// <summary>
    ///     One ingredient that appears on the counter and can be collected by moving the pan over it.
    /// </summary>
    public sealed class EggIngredient
    {
        /// <summary>Gets or sets the ingredient kind.</summary>
        public EggIngredientKind Kind { get; set; }

        /// <summary>Gets or sets the center X coordinate.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets the center Y coordinate.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets elapsed visible seconds.</summary>
        public float Age { get; set; }

        /// <summary>Gets or sets remaining visible seconds.</summary>
        public float Lifetime { get; set; } = 5.8f;

        /// <summary>Gets remaining lifetime seconds.</summary>
        public float Remaining => Lifetime - Age;
    }
}
