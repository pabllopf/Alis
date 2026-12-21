namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Dismounts riders from mounts or machines; selecting a mount unloads all riders.</summary>
    public sealed class DismountCommand : SimCommand
    {
        /// <summary>Rider or mount unit ids selected by the player.</summary>
        public int[] UnitIds { get; set; }
    }
}
