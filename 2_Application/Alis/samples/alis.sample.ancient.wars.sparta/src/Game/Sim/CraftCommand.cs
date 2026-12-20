namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Queues the one-time crafting of a piece of equipment.</summary>
    public sealed class CraftCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the building id
        /// </summary>
        public int BuildingId { get; set; }
        /// <summary>
        /// Gets or sets the value of the equipment id
        /// </summary>
        public string EquipmentId { get; set; }
    }
}