namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Uses the active support ability of a unit (heal, area damage, statuses or summon).</summary>
    public sealed class UseAbilityCommand : SimCommand
    {
        /// <summary>Caster unit id.</summary>
        public int UnitId { get; set; }
    }
}