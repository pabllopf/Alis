namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Triggers the active ability of a hero.</summary>
    public sealed class HeroAbilityCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the unit id
        /// </summary>
        public int UnitId { get; set; }
    }
}