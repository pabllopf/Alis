using System.Numerics;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Orders units to move or attack-move to a position using a formation.</summary>
    public sealed class MoveCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the unit ids
        /// </summary>
        public int[] UnitIds { get; set; }
        /// <summary>
        /// Gets or sets the value of the destination
        /// </summary>
        public Vector2 Destination { get; set; }
        /// <summary>
        /// Gets or sets the value of the attack move
        /// </summary>
        public bool AttackMove { get; set; }
        /// <summary>
        /// Gets or sets the value of the formation
        /// </summary>
        public Formation Formation { get; set; } = Formation.Line;
        /// <summary>Optional forward direction used to orient the formation; zero derives it from movement.</summary>
        public Vector2 Facing { get; set; }
        /// <summary>True to append this destination after the current move instead of replacing it.</summary>
        public bool Queue { get; set; }
    }
}