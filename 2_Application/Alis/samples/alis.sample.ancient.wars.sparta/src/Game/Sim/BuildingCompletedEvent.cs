namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>A construction site finished and became functional.</summary>
    public sealed class BuildingCompletedEvent : SimEvent
    {
        /// <summary>
        /// Gets or sets the value of the building id
        /// </summary>
        public int BuildingId { get; set; }
        /// <summary>
        /// Gets or sets the value of the def id
        /// </summary>
        public string DefId { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the owner id
        /// </summary>
        public int OwnerId { get; set; }
    }
}