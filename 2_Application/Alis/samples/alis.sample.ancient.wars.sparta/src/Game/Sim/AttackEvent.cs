using System.Numerics;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>An attack landed (or a projectile was launched) between two entities.</summary>
    public sealed class AttackEvent : SimEvent
    {
        /// <summary>
        /// Gets or sets the value of the attacker id
        /// </summary>
        public int AttackerId { get; set; }
        /// <summary>
        /// Gets or sets the value of the attacker owner id
        /// </summary>
        public int AttackerOwnerId { get; set; }
        /// <summary>
        /// Gets or sets the value of the from
        /// </summary>
        public Vector2 From { get; set; }
        /// <summary>
        /// Gets or sets the value of the to
        /// </summary>
        public Vector2 To { get; set; }
        /// <summary>
        /// Gets or sets the value of the ranged
        /// </summary>
        public bool Ranged { get; set; }
        /// <summary>
        /// Gets or sets the value of the damage
        /// </summary>
        public float Damage { get; set; }
        /// <summary>
        /// Gets or sets the value of the killed
        /// </summary>
        public bool Killed { get; set; }
        /// <summary>
        /// Gets or sets the value of the target is building
        /// </summary>
        public bool TargetIsBuilding { get; set; }
        /// <summary>True when the attack was a fire torch thrown at a building or wall.</summary>
        public bool Torch { get; set; }
        /// <summary>
        /// Gets or sets the value of the target is hero
        /// </summary>
        public bool TargetIsHero { get; set; }
        /// <summary>
        /// Gets or sets the value of the target id
        /// </summary>
        public int TargetId { get; set; }
        /// <summary>
        /// Gets or sets the value of the damage type
        /// </summary>
        public string DamageType { get; set; } = string.Empty;
    }
}