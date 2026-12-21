using System.Numerics;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>
    ///     Temporary field healing camp placed by a healer's support ability. Heals allied units
    ///     inside its radius over time and expires after a fixed duration.
    /// </summary>
    public sealed class HealingZone
    {
        /// <summary>Unique entity id used by saves.</summary>
        public int Id;
        /// <summary>Player that deployed the camp.</summary>
        public int OwnerId;
        /// <summary>Centre position in simulation tiles.</summary>
        public Vector2 Pos;
        /// <summary>Healing radius in tiles.</summary>
        public float Radius;
        /// <summary>Seconds left before the camp is packed up.</summary>
        public float TimeLeft;
        /// <summary>Health restored per second to allied units inside the radius.</summary>
        public float HealPerSecond;
    }
}
