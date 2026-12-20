namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Equipment became available for a player.</summary>
    public sealed class EquipmentUnlockedEvent : SimEvent
    {
        /// <summary>
        /// Gets or sets the value of the player id
        /// </summary>
        public int PlayerId { get; set; }
        /// <summary>
        /// Gets or sets the value of the equipment id
        /// </summary>
        public string EquipmentId { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the source
        /// </summary>
        public string Source { get; set; } = string.Empty; // crafted | salvaged | initial
    }
}