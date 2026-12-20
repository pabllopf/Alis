using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Missions
{
    /// <summary>Entry of the playable mission catalog.</summary>
    public sealed class MissionInfo
    {
        /// <summary>Stable mission id used by loading and environment variables.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Localized mission title.</summary>
        public LocalizedText Name { get; set; } = new LocalizedText();

        /// <summary>Localized one-line description shown in the mission menu.</summary>
        public LocalizedText Description { get; set; } = new LocalizedText();
    }
}