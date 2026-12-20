namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Cancels one entry of a production/research/crafting queue and refunds its cost.</summary>
    public sealed class CancelQueueCommand : SimCommand
    {
        /// <summary>Building that owns the queue.</summary>
        public int BuildingId { get; set; }
        /// <summary>Zero-based queue index.</summary>
        public int QueueIndex { get; set; }
    }
}