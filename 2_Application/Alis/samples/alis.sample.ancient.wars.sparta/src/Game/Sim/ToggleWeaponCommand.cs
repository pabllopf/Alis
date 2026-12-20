namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Cycles the manual weapon preference (auto, primary, secondary) of the given units.</summary>
    public sealed class ToggleWeaponCommand : SimCommand
    {
        /// <summary>Units whose weapon preference is cycled.</summary>
        public int[] UnitIds { get; set; }
    }
}