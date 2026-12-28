using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Scripted mission trigger: condition evaluated every tick and one optional action.</summary>
    public sealed class TriggerDef
    {
        /// <summary>
        /// Gets or sets the value of the id
        /// </summary>
        public string Id { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the once
        /// </summary>
        public bool Once { get; set; } = true;
        /// <summary>
        /// Gets or sets the value of the condition
        /// </summary>
        public string Condition { get; set; } = string.Empty; // time | areaEntered | unitKilled | buildingDestroyed | objectiveState
        /// <summary>
        /// Gets or sets the value of the time
        /// </summary>
        public float Time { get; set; }
        /// <summary>
        /// Gets or sets the value of the owner
        /// </summary>
        public int Owner { get; set; } = -1;
        /// <summary>
        /// Gets or sets the value of the def id
        /// </summary>
        public string DefId { get; set; } = string.Empty;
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
        /// Gets or sets the value of the objective id
        /// </summary>
        public string ObjectiveId { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the state
        /// </summary>
        public string State { get; set; } = "completed";
        /// <summary>
        /// Gets or sets the value of the count
        /// </summary>
        public int Count { get; set; } = 1;
        /// <summary>
        /// Gets or sets the value of the action
        /// </summary>
        public string Action { get; set; } = string.Empty; // spawnUnits | message | reward | addObjective | completeObjective | endMission
        /// <summary>
        /// Gets or sets the value of the units
        /// </summary>
        public List<string> Units { get; set; } = new List<string>();
        /// <summary>
        /// Gets or sets the value of the spawn owner
        /// </summary>
        public int SpawnOwner { get; set; } = -1;
        /// <summary>
        /// Gets or sets the value of the spawn x
        /// </summary>
        public float SpawnX { get; set; }
        /// <summary>
        /// Gets or sets the value of the spawn y
        /// </summary>
        public float SpawnY { get; set; }
        /// <summary>
        /// Gets or sets the value of the message
        /// </summary>
        public LocalizedText Message { get; set; } = new LocalizedText();
        /// <summary>
        /// Gets or sets the value of the reward
        /// </summary>
        public RewardDef Reward { get; set; }
        /// <summary>
        /// Gets or sets the value of the objective
        /// </summary>
        public ObjectiveDef Objective { get; set; }
        /// <summary>
        /// Gets or sets the value of the victory
        /// </summary>
        public bool Victory { get; set; }
        /// <summary>
        /// Gets or sets the value of the reason key
        /// </summary>
        public string ReasonKey { get; set; } = string.Empty;
    }
}