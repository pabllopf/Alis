namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Changes an equipment slot (primary, secondary, shield) of the given units.</summary>
    public sealed class EquipCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the unit ids
        /// </summary>
        public int[] UnitIds { get; set; }
        /// <summary>
        /// Gets or sets the value of the slot
        /// </summary>
        public string Slot { get; set; }
        /// <summary>
        /// Gets or sets the value of the equipment id
        /// </summary>
        public string EquipmentId { get; set; }
    }
}