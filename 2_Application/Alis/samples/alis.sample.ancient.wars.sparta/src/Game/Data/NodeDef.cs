namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Raw resource node descriptor.</summary>
    public sealed class NodeDef
    {
        /// <summary>
        /// Gets or sets the value of the kind
        /// </summary>
        public string Kind { get; set; } = "wood"; // wood | gold
        /// <summary>
        /// Gets or sets the value of the col
        /// </summary>
        public int Col { get; set; }
        /// <summary>
        /// Gets or sets the value of the row
        /// </summary>
        public int Row { get; set; }
        /// <summary>
        /// Gets or sets the value of the amount
        /// </summary>
        public int Amount { get; set; }
    }
}