namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Changes the combat stance of the given units.</summary>
    public sealed class StanceCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the unit ids
        /// </summary>
        public int[] UnitIds { get; set; }
        /// <summary>
        /// Gets or sets the value of the stance
        /// </summary>
        public Stance Stance { get; set; }
    }
}