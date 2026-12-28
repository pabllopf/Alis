namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Raw initial building descriptor.</summary>
    public sealed class StartBuildingDef
    {
        /// <summary>
        /// Gets or sets the value of the def
        /// </summary>
        public string Def { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the owner
        /// </summary>
        public int Owner { get; set; }
        /// <summary>
        /// Gets or sets the value of the col
        /// </summary>
        public int Col { get; set; }
        /// <summary>
        /// Gets or sets the value of the row
        /// </summary>
        public int Row { get; set; }
    }
}