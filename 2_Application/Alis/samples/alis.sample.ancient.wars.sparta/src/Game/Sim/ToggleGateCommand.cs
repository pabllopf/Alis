namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Toggles an owned gate between its closed (enemies blocked) and open (everyone passes) states.</summary>
    public sealed class ToggleGateCommand : SimCommand
    {
        /// <summary>Owned gate building id.</summary>
        public int BuildingId { get; set; }
    }
}
