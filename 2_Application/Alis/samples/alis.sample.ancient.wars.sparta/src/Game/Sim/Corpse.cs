using System.Numerics;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Equipment left behind by a dead unit, recoverable by workers.</summary>
    public sealed class Corpse
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The pos
        /// </summary>
        public Vector2 Pos;
        /// <summary>
        /// The victim owner id
        /// </summary>
        public int VictimOwnerId;
        /// <summary>
        /// The loadout
        /// </summary>
        public Loadout Loadout;
        /// <summary>
        /// The corpse decay seconds
        /// </summary>
        public float TimeLeft = SimConstants.CorpseDecaySeconds;
        /// <summary>
        /// The removed
        /// </summary>
        public bool Removed;
    }
}