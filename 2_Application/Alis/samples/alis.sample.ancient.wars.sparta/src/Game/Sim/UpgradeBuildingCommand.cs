namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Starts the upgrade of a completed building to its improved definition.</summary>
    public sealed class UpgradeBuildingCommand : SimCommand
    {
        /// <summary>Building id to upgrade.</summary>
        public int BuildingId { get; set; }
    }
}