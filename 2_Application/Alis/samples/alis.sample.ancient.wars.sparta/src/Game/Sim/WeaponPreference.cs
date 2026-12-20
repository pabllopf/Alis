namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Manual weapon preference for a unit: automatic by range/damage, primary or secondary.</summary>
    public enum WeaponPreference
    {
        /// <summary>Automatic selection by range and damage.</summary>
        Auto,
        /// <summary>Prefer the primary weapon when it can reach the target.</summary>
        Primary,
        /// <summary>Prefer the secondary weapon when it can reach the target.</summary>
        Secondary
    }
}