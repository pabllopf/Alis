namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Orders units to attack a specific entity (unit or building).</summary>
    public sealed class AttackCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the unit ids
        /// </summary>
        public int[] UnitIds { get; set; }
        /// <summary>
        /// Gets or sets the value of the target id
        /// </summary>
        public int TargetId { get; set; }
    }
}