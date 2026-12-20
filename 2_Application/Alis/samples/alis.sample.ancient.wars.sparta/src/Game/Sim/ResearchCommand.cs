namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Queues a technology in a research building.</summary>
    public sealed class ResearchCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the building id
        /// </summary>
        public int BuildingId { get; set; }
        /// <summary>
        /// Gets or sets the value of the tech id
        /// </summary>
        public string TechId { get; set; }
    }
}