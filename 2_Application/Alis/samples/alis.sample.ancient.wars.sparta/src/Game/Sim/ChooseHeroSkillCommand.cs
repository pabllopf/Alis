namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Chooses one of the pending hero skills after leveling up.</summary>
    public sealed class ChooseHeroSkillCommand : SimCommand
    {
        /// <summary>Hero unit id.</summary>
        public int UnitId { get; set; }
        /// <summary>Chosen hero skill id.</summary>
        public string SkillId { get; set; } = string.Empty;
    }
}