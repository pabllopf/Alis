namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Disembarks passengers from a transport; selecting the transport unloads everyone.</summary>
    public sealed class DisembarkCommand : SimCommand
    {
        /// <summary>Passenger or transport unit ids selected by the player.</summary>
        public int[] UnitIds { get; set; }
    }
}
