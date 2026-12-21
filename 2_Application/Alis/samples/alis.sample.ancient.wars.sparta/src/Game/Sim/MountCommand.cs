namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Mounts units onto an owned animal such as a horse, camel or elephant.</summary>
    public sealed class MountCommand : SimCommand
    {
        /// <summary>Rider unit ids selected by the player.</summary>
        public int[] UnitIds { get; set; }
        /// <summary>Target mount unit id.</summary>
        public int TargetId { get; set; }
    }
}
