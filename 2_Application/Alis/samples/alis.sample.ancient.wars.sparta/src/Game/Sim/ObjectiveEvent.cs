namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>An objective changed state.</summary>
    public sealed class ObjectiveEvent : SimEvent
    {
        /// <summary>
        /// Gets or sets the value of the objective id
        /// </summary>
        public string ObjectiveId { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the state
        /// </summary>
        public ObjectiveState State { get; set; }
        /// <summary>
        /// Gets or sets the value of the text
        /// </summary>
        public string Text { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the primary
        /// </summary>
        public bool Primary { get; set; }
    }
}