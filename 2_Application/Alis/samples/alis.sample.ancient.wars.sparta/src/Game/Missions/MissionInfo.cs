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

        /// <summary>Zero-based campaign index (0 Lacedaemonians, 1 Persians, 2 Egyptians).</summary>
        public int Campaign { get; set; }

        /// <summary>Zero-based position inside the campaign chain.</summary>
        public int Order { get; set; }

        /// <summary>Embedded JSON file name loaded by the database.</summary>
        public string File { get; set; } = string.Empty;
    }
}