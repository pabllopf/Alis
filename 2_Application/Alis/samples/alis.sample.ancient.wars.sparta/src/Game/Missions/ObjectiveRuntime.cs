using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Missions
{
    /// <summary>Mutable runtime state of one mission objective.</summary>
    public sealed class ObjectiveRuntime
    {
        /// <summary>
        /// The def
        /// </summary>
        public ObjectiveDef Def;
        /// <summary>
        /// The pending
        /// </summary>
        public ObjectiveState State = ObjectiveState.Pending;
        /// <summary>
        /// The progress
        /// </summary>
        public float Progress;
    }
}