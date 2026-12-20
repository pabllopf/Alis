namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>A technology finished researching.</summary>
    public sealed class TechResearchedEvent : SimEvent
    {
        /// <summary>
        /// Gets or sets the value of the player id
        /// </summary>
        public int PlayerId { get; set; }
        /// <summary>
        /// Gets or sets the value of the tech id
        /// </summary>
        public string TechId { get; set; } = string.Empty;
    }
}