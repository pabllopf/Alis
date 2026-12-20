namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>A building was placed on the map (complete or under construction).</summary>
    public sealed class BuildingPlacedEvent : SimEvent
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
        /// <summary>
        /// Gets or sets the value of the col
        /// </summary>
        public int Col { get; set; }
        /// <summary>
        /// Gets or sets the value of the row
        /// </summary>
        public int Row { get; set; }
        /// <summary>
        /// Gets or sets the value of the complete
        /// </summary>
        public bool Complete { get; set; }
    }
}