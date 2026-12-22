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

        /// <summary>Star rating earned in this mission (0 on defeat, up to 3).</summary>
        public int Stars { get; set; }

        /// <summary>Number of mission tasks completed when the mission ended.</summary>
        public int CompletedTasks { get; set; }

        /// <summary>Total number of mission tasks used for the rating.</summary>
        public int TotalTasks { get; set; }

        /// <summary>Resolved reason in the active language.</summary>
        public string Reason => Alis.Sample.Ancient.Wars.Sparta.Game.Localization.Loc.T(ReasonKey);
    }
}