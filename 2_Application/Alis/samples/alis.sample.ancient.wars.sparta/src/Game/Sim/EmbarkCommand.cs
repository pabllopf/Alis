namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Embark units onto a transport ship, chariot or siege tower.</summary>
    public sealed class EmbarkCommand : SimCommand
    {
        /// <summary>Passenger unit ids selected by the player.</summary>
        public int[] UnitIds { get; set; }
        /// <summary>Target transport unit id.</summary>
        public int TargetId { get; set; }
    }
}
