using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Raw mission objective descriptor.</summary>
    public sealed class ObjectiveDef
    {
        /// <summary>
        /// Gets or sets the value of the id
        /// </summary>
        public string Id { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the primary
        /// </summary>
        public bool Primary { get; set; }
        /// <summary>
        /// Gets or sets the value of the kind
        /// </summary>
        public string Kind { get; set; } = string.Empty; // DestroyAll | CollectResource | ProtectBuilding | KillHero | SurviveTime | Escort | CaptureArea
        /// <summary>
        /// Gets or sets the value of the building
        /// </summary>
        public string Building { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the unit
        /// </summary>
        public string Unit { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the owner
        /// </summary>
        public int Owner { get; set; }
        /// <summary>
        /// Gets or sets the value of the col
        /// </summary>
        public int Col { get; set; }
        /// <summary>
        /// Gets or sets the value of the row
        /// </summary>
        public int Row { get; set; }
        /// <summary>
        /// Gets or sets the value of the radius
        /// </summary>
        public float Radius { get; set; }
        /// <summary>
        /// Gets or sets the value of the resource
        /// </summary>
        public string Resource { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the amount
        /// </summary>
        public float Amount { get; set; }
        /// <summary>
        /// Gets or sets the value of the sequential
        /// </summary>
        public bool Sequential { get; set; }
        /// <summary>
        /// Gets or sets the value of the text
        /// </summary>
        public LocalizedText Text { get; set; } = new LocalizedText();
        /// <summary>
        /// Gets or sets the value of the reward
        /// </summary>
        public RewardDef Reward { get; set; }
    }
}