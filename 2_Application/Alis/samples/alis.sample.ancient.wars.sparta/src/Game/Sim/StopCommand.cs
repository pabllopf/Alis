namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Orders units to stop and forget their current order.</summary>
    public sealed class StopCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the unit ids
        /// </summary>
        public int[] UnitIds { get; set; }
    }
}