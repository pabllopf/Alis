namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Raw initial unit descriptor.</summary>
    public sealed class StartUnitDef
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
        /// Gets or sets the value of the x
        /// </summary>
        public float X { get; set; }
        /// <summary>
        /// Gets or sets the value of the y
        /// </summary>
        public float Y { get; set; }
        /// <summary>Zero-based index in <c>InitialUnits</c> of the mount, chariot or machine carrying/crewing this unit, or -1.</summary>
        public int CarrierIndex { get; set; } = -1;
        /// <summary>True when this unit starts attached as an operator/crew member of its carrier instead of as a rider/passenger.</summary>
        public bool AsCrew { get; set; }
    }
}