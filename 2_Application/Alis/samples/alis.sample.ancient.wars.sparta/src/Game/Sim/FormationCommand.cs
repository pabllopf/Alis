namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Changes the formation used for subsequent group moves.</summary>
    public sealed class FormationCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the unit ids
        /// </summary>
        public int[] UnitIds { get; set; }
        /// <summary>
        /// Gets or sets the value of the formation
        /// </summary>
        public Formation Formation { get; set; }
    }
}