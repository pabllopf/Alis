using System.Collections.Generic;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Scripted AI configuration for an enemy player.</summary>
    public sealed class AiConfig
    {
        public int Owner { get; set; } = 1;
        public Dictionary<string, float> IncomePerSecond { get; set; } = new Dictionary<string, float>();
        public string Barracks { get; set; } = string.Empty;
        public List<string> Composition { get; set; } = new List<string>();
        public int MaxUnits { get; set; } = 24;
        public int Garrison { get; set; } = 3;
        public float WaveFirstSeconds { get; set; } = 75f;
        public float WaveIntervalSeconds { get; set; } = 55f;
        public int WaveBaseSize { get; set; } = 4;
        public int WaveSizeGrowth { get; set; } = 2;
        public float RallyX { get; set; }
        public float RallyY { get; set; }
        public string Difficulty { get; set; } = "normal"; // easy | normal | hard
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