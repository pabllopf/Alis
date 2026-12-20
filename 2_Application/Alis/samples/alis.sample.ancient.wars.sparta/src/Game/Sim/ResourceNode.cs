using System.Numerics;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>A harvestable map node (tree or gold deposit).</summary>
    public sealed class ResourceNode
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The kind
        /// </summary>
        public string Kind = "wood"; // wood | gold
        /// <summary>
        /// The col
        /// </summary>
        public int Col;
        /// <summary>
        /// The row
        /// </summary>
        public int Row;
        /// <summary>
        /// The amount
        /// </summary>
        public float Amount;
        /// <summary>
        /// The max amount
        /// </summary>
        public float MaxAmount;
        /// <summary>
        /// The depleted
        /// </summary>
        public bool Depleted;
        /// <summary>
        /// The center
        /// </summary>
        public Vector2 Center;

        /// <summary>True when a gold mine building sits on this deposit.</summary>
        public bool Covered;
        /// <summary>
        /// The reserved by
        /// </summary>
        public int ReservedBy = -1; // worker id currently chopping, informational

        /// <summary>True for gold deposits.</summary>
        public bool IsGold => Kind == "gold";

        /// <summary>True for huntable animals that yield food.</summary>
        public bool IsHunt => Kind == "hunt";
    }
}