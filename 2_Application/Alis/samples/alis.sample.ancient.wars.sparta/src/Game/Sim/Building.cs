using System.Collections.Generic;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>A building instance living in the simulation.</summary>
    public sealed class Building
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The owner id
        /// </summary>
        public int OwnerId;
        /// <summary>
        /// The empty
        /// </summary>
        public string DefId = string.Empty;
        /// <summary>Original definition id when spawned; survives building upgrades for objective matching.</summary>
        public string BaseDefId = string.Empty;
        /// <summary>
        /// The def
        /// </summary>
        public BuildingDef Def;

        /// <summary>Target definition id while an upgrade is in progress, or empty.</summary>
        public string UpgradingTo = string.Empty;

        /// <summary>Seconds left before the current upgrade completes.</summary>
        public float UpgradeRemaining;

        /// <summary>Total duration of the current upgrade (for progress bars).</summary>
        public float UpgradeTotal;

        /// <summary>Top-left footprint cell.</summary>
        public int Col;
        /// <summary>
        /// The row
        /// </summary>
        public int Row;

        /// <summary>Centre of the footprint in simulation coordinates.</summary>
        public Vector2 Center;

        /// <summary>
        /// The hp
        /// </summary>
        public float Hp;
        /// <summary>
        /// The max hp
        /// </summary>
        public float MaxHp;
        /// <summary>
        /// The complete
        /// </summary>
        public bool Complete;
        /// <summary>
        /// The build progress
        /// </summary>
        public float BuildProgress;

        /// <summary>Worker ids assigned to this building (farms and mines).</summary>
        public List<int> Workers = new List<int>();

        /// <summary>Production, research and crafting queue. Only the head progresses.</summary>
        public List<QueueItem> Queue = new List<QueueItem>();

        /// <summary>
        /// The has rally
        /// </summary>
        public bool HasRally;
        /// <summary>
        /// The rally
        /// </summary>
        public float RallyX;
        /// <summary>
        /// The rally
        /// </summary>
        public float RallyY;

        /// <summary>For gold mines: the resource node id they sit on.</summary>
        public int GoldNodeId = -1;

        /// <summary>Alerts the HUD once when the building is first damaged.</summary>
        public bool UnderAttackAlerted;

        /// <summary>Seconds of active fire remaining (0 when not burning).</summary>
        public float BurnTime;

        /// <summary>True when the structure is burning and gradually losing health.</summary>
        public bool IsBurning => BurnTime > 0f;

        /// <summary>True while a gate is open to every unit; closed gates block enemies but let owners and allies pass.</summary>
        public bool GateOpen;

        /// <summary>Seconds until the next arrow volley for a garrisoned wall tower.</summary>
        public float AttackCooldown;

        /// <summary>Unit ids stationed inside a wall tower.</summary>
        public List<int> Garrison = new List<int>();

        /// <summary>
        /// The is dead
        /// </summary>
        public bool IsDead;

        /// <summary>Gets the building width in cells.</summary>
        public int Width => Def.Width;

        /// <summary>Gets the building height in cells.</summary>
        public int Height => Def.Height;

        /// <summary>Gets the health fraction in [0, 1].</summary>
        public float HealthFraction => MaxHp > 0 ? SimMath.Clamp(Hp / MaxHp, 0f, 1f) : 0f;

        /// <summary>Returns true when the simulation x coordinate is inside the footprint.</summary>
        public bool ContainsCell(int col, int row) => col >= Col && col < Col + Width && row >= Row && row < Row + Height;
    }
}