namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Queues a unit in a production building.</summary>
    public sealed class TrainUnitCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the building id
        /// </summary>
        public int BuildingId { get; set; }
        /// <summary>
        /// Gets or sets the value of the unit def id
        /// </summary>
        public string UnitDefId { get; set; }

        /// <summary>Optional explicit loadout chosen in the unit designer; null uses the building's default.</summary>
        public Loadout? Loadout { get; set; }
    }
}