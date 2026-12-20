using System.Numerics;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>A corpse appeared on the battlefield with recoverable equipment.</summary>
    public sealed class CorpseSpawnedEvent : SimEvent
    {
        /// <summary>
        /// Gets or sets the value of the corpse id
        /// </summary>
        public int CorpseId { get; set; }
        /// <summary>
        /// Gets or sets the value of the pos
        /// </summary>
        public Vector2 Pos { get; set; }
    }
}