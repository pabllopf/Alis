using System.Numerics;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Sets the rally point of a production building.</summary>
    public sealed class RallyCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the building id
        /// </summary>
        public int BuildingId { get; set; }
        /// <summary>
        /// Gets or sets the value of the destination
        /// </summary>
        public Vector2 Destination { get; set; }
    }
}