namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Assigns workers to the slots of a farm or gold mine.</summary>
    public sealed class AssignWorkerCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the unit ids
        /// </summary>
        public int[] UnitIds { get; set; }
        /// <summary>
        /// Gets or sets the value of the building id
        /// </summary>
        public int BuildingId { get; set; }
    }
}