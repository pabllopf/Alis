namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Orders workers to chop a wood node.</summary>
    public sealed class GatherCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the unit ids
        /// </summary>
        public int[] UnitIds { get; set; }
        /// <summary>
        /// Gets or sets the value of the node id
        /// </summary>
        public int NodeId { get; set; }
    }
}