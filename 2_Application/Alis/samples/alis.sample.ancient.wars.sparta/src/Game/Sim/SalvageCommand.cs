namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Orders workers to recover equipment from a corpse.</summary>
    public sealed class SalvageCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the unit ids
        /// </summary>
        public int[] UnitIds { get; set; }
        /// <summary>
        /// Gets or sets the value of the corpse id
        /// </summary>
        public int CorpseId { get; set; }
    }
}