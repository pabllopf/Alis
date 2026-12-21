using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Raw player descriptor.</summary>
    public sealed class PlayerDef
    {
        public int Id { get; set; }
        public LocalizedText Name { get; set; } = new LocalizedText();
        public string Faction { get; set; } = string.Empty;
        public bool Human { get; set; }
        /// <summary>Optional alliance team number; 0 means free-for-all, players sharing a positive team are allies.</summary>
        public int Team { get; set; }
        public int Gold { get; set; }
        public int Wood { get; set; }
        public int Food { get; set; }
    }
}