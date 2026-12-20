using System.Numerics;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Timed visibility pulse created by scrying/support abilities.</summary>
    public sealed class VisibilityPulse
    {
        /// <summary>Player that receives the vision.</summary>
        public int OwnerId;
        /// <summary>Centre of the pulse in simulation coordinates.</summary>
        public Vector2 Center;
        /// <summary>Vision radius in tiles.</summary>
        public float Radius;
        /// <summary>Simulation time at which the pulse expires.</summary>
        public float ExpireTime;
    }
}