using System.Numerics;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>A building was destroyed and removed from the map.</summary>
    public sealed class BuildingDestroyedEvent : SimEvent
    {
        /// <summary>
        /// Gets or sets the value of the building id
        /// </summary>
        public int BuildingId { get; set; }
        /// <summary>
        /// Gets or sets the value of the def id
        /// </summary>
        public string DefId { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the owner id
        /// </summary>
        public int OwnerId { get; set; }
        /// <summary>
        /// Gets or sets the value of the center
        /// </summary>
        public Vector2 Center { get; set; }
        /// <summary>
        /// Gets or sets the value of the width
        /// </summary>
        public int Width { get; set; }
        /// <summary>
        /// Gets or sets the value of the height
        /// </summary>
        public int Height { get; set; }
    }
}