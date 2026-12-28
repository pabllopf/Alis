using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Raw mission descriptor loaded from JSON.</summary>
    public sealed class MissionDef
    {
        /// <summary>
        /// Gets or sets the value of the id
        /// </summary>
        public string Id { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the name
        /// </summary>
        public LocalizedText Name { get; set; } = new LocalizedText();
        /// <summary>
        /// Gets or sets the value of the briefing
        /// </summary>
        public LocalizedText Briefing { get; set; } = new LocalizedText();
        /// <summary>
        /// Gets or sets the value of the map
        /// </summary>
        public MapDef Map { get; set; } = new MapDef();
        /// <summary>
        /// Gets or sets the value of the nodes
        /// </summary>
        public List<NodeDef> Nodes { get; set; } = new List<NodeDef>();
        /// <summary>
        /// Gets or sets the value of the players
        /// </summary>
        public List<PlayerDef> Players { get; set; } = new List<PlayerDef>();
        /// <summary>
        /// Gets or sets the value of the initial buildings
        /// </summary>
        public List<StartBuildingDef> InitialBuildings { get; set; } = new List<StartBuildingDef>();
        /// <summary>
        /// Gets or sets the value of the initial units
        /// </summary>
        public List<StartUnitDef> InitialUnits { get; set; } = new List<StartUnitDef>();
        /// <summary>
        /// Gets or sets the value of the objectives
        /// </summary>
        public List<ObjectiveDef> Objectives { get; set; } = new List<ObjectiveDef>();
        /// <summary>
        /// Gets or sets the value of the defeat on hero death
        /// </summary>
        public bool DefeatOnHeroDeath { get; set; }
        /// <summary>
        /// Gets or sets the value of the triggers
        /// </summary>
        public List<TriggerDef> Triggers { get; set; } = new List<TriggerDef>();
        /// <summary>
        /// Gets or sets the value of the ai
        /// </summary>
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