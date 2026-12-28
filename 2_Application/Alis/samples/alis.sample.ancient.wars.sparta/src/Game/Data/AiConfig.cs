using System.Collections.Generic;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Scripted AI configuration for an enemy player.</summary>
    public sealed class AiConfig
    {
        /// <summary>
        /// Gets or sets the value of the owner
        /// </summary>
        public int Owner { get; set; } = 1;
        /// <summary>
        /// Gets or sets the value of the income per second
        /// </summary>
        public Dictionary<string, float> IncomePerSecond { get; set; } = new Dictionary<string, float>();
        /// <summary>
        /// Gets or sets the value of the barracks
        /// </summary>
        public string Barracks { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the composition
        /// </summary>
        public List<string> Composition { get; set; } = new List<string>();
        /// <summary>
        /// Gets or sets the value of the max units
        /// </summary>
        public int MaxUnits { get; set; } = 24;
        /// <summary>
        /// Gets or sets the value of the garrison
        /// </summary>
        public int Garrison { get; set; } = 3;
        /// <summary>
        /// Gets or sets the value of the wave first seconds
        /// </summary>
        public float WaveFirstSeconds { get; set; } = 75f;
        /// <summary>
        /// Gets or sets the value of the wave interval seconds
        /// </summary>
        public float WaveIntervalSeconds { get; set; } = 55f;
        /// <summary>
        /// Gets or sets the value of the wave base size
        /// </summary>
        public int WaveBaseSize { get; set; } = 4;
        /// <summary>
        /// Gets or sets the value of the wave size growth
        /// </summary>
        public int WaveSizeGrowth { get; set; } = 2;
        /// <summary>
        /// Gets or sets the value of the rally x
        /// </summary>
        public float RallyX { get; set; }
        /// <summary>
        /// Gets or sets the value of the rally y
        /// </summary>
        public float RallyY { get; set; }
        /// <summary>
        /// Gets or sets the value of the difficulty
        /// </summary>
        public string Difficulty { get; set; } = "normal"; // easy | normal | hard
        /// <summary>
        /// Gets or sets the value of the economic mode
        /// </summary>
        public bool EconomicMode { get; set; }
        /// <summary>Optional support-building id the AI constructs for support units (empty disables).</summary>
        public string SupportBuilding { get; set; } = string.Empty;
        /// <summary>Support unit ids trained at <see cref="SupportBuilding" />.</summary>
        public List<string> SupportUnits { get; set; } = new List<string>();
        /// <summary>Optional siege-workshop id the AI constructs for machines (empty disables).</summary>
        public string SiegeBuilding { get; set; } = string.Empty;
        /// <summary>Siege unit ids trained at <see cref="SiegeBuilding" />.</summary>
        public List<string> SiegeUnits { get; set; } = new List<string>();
    }
}