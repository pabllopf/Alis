using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Raw player descriptor.</summary>
    public sealed class PlayerDef
    {
        /// <summary>
        /// Gets or sets the value of the id
        /// </summary>
        public int Id { get; set; }
        /// <summary>
        /// Gets or sets the value of the name
        /// </summary>
        public LocalizedText Name { get; set; } = new LocalizedText();
        /// <summary>
        /// Gets or sets the value of the faction
        /// </summary>
        public string Faction { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the human
        /// </summary>
        public bool Human { get; set; }
        /// <summary>Optional alliance team number; 0 means free-for-all, players sharing a positive team are allies.</summary>
        public int Team { get; set; }
        /// <summary>
        /// Gets or sets the value of the gold
        /// </summary>
        public int Gold { get; set; }
        /// <summary>
        /// Gets or sets the value of the wood
        /// </summary>
        public int Wood { get; set; }
        /// <summary>
        /// Gets or sets the value of the food
        /// </summary>
        public int Food { get; set; }
    }
}