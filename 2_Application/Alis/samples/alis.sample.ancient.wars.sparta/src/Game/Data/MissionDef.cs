using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Raw mission descriptor loaded from JSON.</summary>
    public sealed class MissionDef
    {
        public string Id { get; set; } = string.Empty;
        public LocalizedText Name { get; set; } = new LocalizedText();
        public LocalizedText Briefing { get; set; } = new LocalizedText();
        public MapDef Map { get; set; } = new MapDef();
        public List<NodeDef> Nodes { get; set; } = new List<NodeDef>();
        public List<PlayerDef> Players { get; set; } = new List<PlayerDef>();
        public List<StartBuildingDef> InitialBuildings { get; set; } = new List<StartBuildingDef>();
        public List<StartUnitDef> InitialUnits { get; set; } = new List<StartUnitDef>();
        public List<ObjectiveDef> Objectives { get; set; } = new List<ObjectiveDef>();
        public bool DefeatOnHeroDeath { get; set; }
        public List<TriggerDef> Triggers { get; set; } = new List<TriggerDef>();
        public AiConfig Ai { get; set; } = new AiConfig();
        /// <summary>Additional AI players used by skirmish battles; may be empty for campaign missions.</summary>
        public List<AiConfig> Ais { get; set; } = new List<AiConfig>();
        /// <summary>Optional weather state: clear, rain, snow or dust.</summary>
        public string Weather { get; set; } = "clear";
        /// <summary>Normalized wind vector used by fire spread and ship drift helpers.</summary>
        public float WindX { get; set; }
        /// <summary>Normalized wind vector used by fire spread and ship drift helpers.</summary>
        public float WindY { get; set; }
    }
}