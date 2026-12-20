using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Scripted mission trigger: condition evaluated every tick and one optional action.</summary>
    public sealed class TriggerDef
    {
        public string Id { get; set; } = string.Empty;
        public bool Once { get; set; } = true;
        public string Condition { get; set; } = string.Empty; // time | areaEntered | unitKilled | buildingDestroyed | objectiveState
        public float Time { get; set; }
        public int Owner { get; set; } = -1;
        public string DefId { get; set; } = string.Empty;
        public int Col { get; set; }
        public int Row { get; set; }
        public float Radius { get; set; }
        public string ObjectiveId { get; set; } = string.Empty;
        public string State { get; set; } = "completed";
        public int Count { get; set; } = 1;
        public string Action { get; set; } = string.Empty; // spawnUnits | message | reward | addObjective | completeObjective | endMission
        public List<string> Units { get; set; } = new List<string>();
        public int SpawnOwner { get; set; } = -1;
        public float SpawnX { get; set; }
        public float SpawnY { get; set; }
        public LocalizedText Message { get; set; } = new LocalizedText();
        public RewardDef Reward { get; set; }
        public ObjectiveDef Objective { get; set; }
        public bool Victory { get; set; }
        public string ReasonKey { get; set; } = string.Empty;
    }
}