namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Orders workers to repair a damaged building with wood.</summary>
    public sealed class RepairCommand : SimCommand
    {
        /// <summary>Worker unit ids.</summary>
        public int[] UnitIds { get; set; }
        /// <summary>Damaged building id.</summary>
        public int BuildingId { get; set; }
    }
}