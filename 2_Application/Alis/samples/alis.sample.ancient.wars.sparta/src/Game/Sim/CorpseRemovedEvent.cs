namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>A corpse disappeared (decayed or was salvaged).</summary>
    public sealed class CorpseRemovedEvent : SimEvent
    {
        /// <summary>
        /// Gets or sets the value of the corpse id
        /// </summary>
        public int CorpseId { get; set; }
        /// <summary>
        /// Gets or sets the value of the salvaged
        /// </summary>
        public bool Salvaged { get; set; }
        /// <summary>
        /// Gets or sets the value of the by player id
        /// </summary>
        public int ByPlayerId { get; set; }
    }
}