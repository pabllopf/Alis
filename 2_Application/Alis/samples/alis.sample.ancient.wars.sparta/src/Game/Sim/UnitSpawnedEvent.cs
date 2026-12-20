using System.Numerics;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>A unit entered the world.</summary>
    public sealed class UnitSpawnedEvent : SimEvent
    {
        /// <summary>
        /// Gets or sets the value of the unit id
        /// </summary>
        public int UnitId { get; set; }
        /// <summary>
        /// Gets or sets the value of the def id
        /// </summary>
        public string DefId { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the owner id
        /// </summary>
        public int OwnerId { get; set; }
        /// <summary>
        /// Gets or sets the value of the pos
        /// </summary>
        public Vector2 Pos { get; set; }
        /// <summary>
        /// Gets or sets the value of the from queue
        /// </summary>
        public bool FromQueue { get; set; }
    }
}