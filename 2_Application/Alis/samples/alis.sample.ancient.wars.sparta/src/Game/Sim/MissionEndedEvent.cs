namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>The mission ended with victory or defeat.</summary>
    public sealed class MissionEndedEvent : SimEvent
    {
        /// <summary>
        /// Gets or sets the value of the victory
        /// </summary>
        public bool Victory { get; set; }

        /// <summary>Localization key describing the reason.</summary>
        public string ReasonKey { get; set; } = string.Empty;

        /// <summary>Resolved reason in the active language.</summary>
        public string Reason => Alis.Sample.Ancient.Wars.Sparta.Game.Localization.Loc.T(ReasonKey);
    }
}