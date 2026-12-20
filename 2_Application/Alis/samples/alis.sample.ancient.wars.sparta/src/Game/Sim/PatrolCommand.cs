using System.Numerics;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Orders units to patrol back and forth between their current position and a destination.</summary>
    public sealed class PatrolCommand : SimCommand
    {
        /// <summary>Unit ids.</summary>
        public int[] UnitIds { get; set; }
        /// <summary>Destination of the patrol leg.</summary>
        public Vector2 Destination { get; set; }
    }
}