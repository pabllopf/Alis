namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>A timed status was applied to a unit by an ability or attack.</summary>
    public sealed class StatusAppliedEvent : SimEvent
    {
        /// <summary>Affected unit id.</summary>
        public int UnitId { get; set; }
        /// <summary>Status kind applied.</summary>
        public StatusKind Kind { get; set; }
        /// <summary>Duration in seconds.</summary>
        public float Duration { get; set; }
        /// <summary>Magnitude of the status.</summary>
        public float Magnitude { get; set; }
        /// <summary>Owner of the source unit.</summary>
        public int SourceOwnerId { get; set; }
    }
}