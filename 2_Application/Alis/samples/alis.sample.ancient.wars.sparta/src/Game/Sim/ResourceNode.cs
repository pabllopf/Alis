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

        /// <summary>Huntable animal species id for hunt nodes (deer, ibex, boar, gazelle, oryx or ostrich).</summary>
        public string Species = string.Empty;

        /// <summary>Home centre of a wandering animal; movement stays within its ecosystem territory.</summary>
        public Vector2 Home;

        /// <summary>Current wander or flee destination for a huntable animal.</summary>
        public Vector2 MoveTarget;

        /// <summary>Seconds remaining before an idle animal chooses another wander target.</summary>
        public float IdleTimer;

        /// <summary>Current facing angle in radians (used to mirror the animal sprite).</summary>
        public float Facing;

        /// <summary>True when this is a live huntable animal.</summary>
        public bool IsAnimal => IsHunt && !Depleted;

        /// <summary>True while a huntable animal is walking toward its target.</summary>
        public bool IsAnimalMoving => IsHunt && !Depleted && Vector2.DistanceSquared(Center, MoveTarget) > 0.0025f;

        /// <summary>True for gold deposits.</summary>
        public bool IsGold => Kind == "gold";

        /// <summary>True for huntable animals that yield food.</summary>
        public bool IsHunt => Kind == "hunt";
    }
}