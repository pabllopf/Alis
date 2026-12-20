using System.Numerics;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>An area damage or support ability resolved around a centre.</summary>
    public sealed class AreaDamageEvent : SimEvent
    {
        /// <summary>Caster unit id.</summary>
        public int CasterId { get; set; }
        /// <summary>Centre of the effect in simulation coordinates.</summary>
        public Vector2 Center { get; set; }
        /// <summary>Effect radius in tiles.</summary>
        public float Radius { get; set; }
        /// <summary>Raw damage or magnitude of the effect.</summary>
        public float Damage { get; set; }
        /// <summary>Number of targets affected.</summary>
        public int AffectedCount { get; set; }
    }
}