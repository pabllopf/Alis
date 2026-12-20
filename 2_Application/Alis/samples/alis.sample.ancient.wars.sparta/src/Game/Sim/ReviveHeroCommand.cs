namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Revives a fallen hero at the player's main building for a cost.</summary>
    public sealed class ReviveHeroCommand : SimCommand
    {
        /// <summary>Hero unit definition id.</summary>
        public string UnitDefId { get; set; } = string.Empty;
    }
}