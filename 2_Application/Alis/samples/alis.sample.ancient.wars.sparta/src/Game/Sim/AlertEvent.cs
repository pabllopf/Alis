using System.Numerics;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>A short message for the HUD alert feed.</summary>
    public sealed class AlertEvent : SimEvent
    {
        /// <summary>Localization key of the message.</summary>
        public string Key { get; set; } = string.Empty;
        /// <summary>Optional format arguments (localized data values and numbers).</summary>
        public object[] Args { get; set; } = System.Array.Empty<object>();
        /// <summary>Resolved message in the active language at read time.</summary>
        public string Text => Alis.Sample.Ancient.Wars.Sparta.Game.Localization.Loc.T(Key, Args);
        /// <summary>
        /// Gets or sets the value of the kind
        /// </summary>
        public AlertKind Kind { get; set; } = AlertKind.Info;
        /// <summary>
        /// Gets or sets the value of the has world position
        /// </summary>
        public bool HasWorldPosition { get; set; }
        /// <summary>
        /// Gets or sets the value of the world position
        /// </summary>
        public Vector2 WorldPosition { get; set; }
    }
}