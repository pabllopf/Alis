namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Orders workers to hunt an animal node for food.</summary>
    public sealed class HuntCommand : SimCommand
    {
        /// <summary>Worker unit ids.</summary>
        public int[] UnitIds { get; set; }
        /// <summary>Hunt node id.</summary>
        public int NodeId { get; set; }
    }
}