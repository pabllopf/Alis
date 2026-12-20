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
    }
}