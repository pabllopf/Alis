namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Assigns workers as crew of a siege machine, ship or stationary weapon.</summary>
    public sealed class CrewCommand : SimCommand
    {
        /// <summary>Worker unit ids selected by the player.</summary>
        public int[] UnitIds { get; set; }
        /// <summary>Target machine unit id.</summary>
        public int TargetId { get; set; }
    }
}
