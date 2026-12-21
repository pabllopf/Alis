using System.Numerics;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>An unmanned machine, ship or animal changed owner through capture.</summary>
    public sealed class UnitCapturedEvent : SimEvent
    {
        /// <summary>Captured unit id.</summary>
        public int UnitId { get; set; }
        /// <summary>Definition id of the captured unit.</summary>
        public string DefId { get; set; } = string.Empty;
        /// <summary>Previous owner id.</summary>
        public int FromOwnerId { get; set; }
        /// <summary>New owner id.</summary>
        public int ToOwnerId { get; set; }
        /// <summary>Position where the capture happened.</summary>
        public Vector2 Pos { get; set; }
    }
}
