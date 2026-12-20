//  --------------------------------------------------------------------------
//  File:SimEntities.cs
//  Alis Sample RTS - mutable simulation entities and player state
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Kinds of items that can wait in a building production queue.</summary>
    public enum QueueKind
    {
        /// <summary>
        /// The unit queue kind
        /// </summary>
        Unit,
        /// <summary>
        /// The tech queue kind
        /// </summary>
        Tech,
        /// <summary>
        /// The craft queue kind
        /// </summary>
        Craft
    }

    /// <summary>One entry of a building production/research/craft queue.</summary>
    public sealed class QueueItem
    {
        /// <summary>Kind of work performed by this entry.</summary>
        public QueueKind Kind { get; set; }

        /// <summary>Unit, technology or equipment id depending on <see cref="Kind" />.</summary>
        public string DefId { get; set; } = string.Empty;

        /// <summary>Seconds left before completion.</summary>
        public float Remaining { get; set; }

        /// <summary>Total seconds of the task, used for progress bars.</summary>
        public float Total { get; set; }

        /// <summary>True when the unit was designed with an explicit loadout.</summary>
        public bool HasCustomLoadout { get; set; }

        /// <summary>Loadout chosen in the unit designer (used when <see cref="HasCustomLoadout" /> is true).</summary>
        public Loadout Loadout { get; set; }

        /// <summary>Gold refunded if this queue entry is cancelled.</summary>
        public int RefundGold { get; set; }
        /// <summary>Wood refunded if this queue entry is cancelled.</summary>
        public int RefundWood { get; set; }
        /// <summary>Food refunded if this queue entry is cancelled.</summary>
        public int RefundFood { get; set; }
        /// <summary>Loot stock pieces consumed for this entry and restored on cancellation.</summary>
        public string[] StockPieces { get; set; }

        /// <summary>Creates a queue entry.</summary>
        public QueueItem(QueueKind kind, string defId, float total)
        {
            Kind = kind;
            DefId = defId;
            Total = total;
            Remaining = total;
        }
    }

    /// <summary>A unit instance living in the simulation.</summary>
    public sealed class Unit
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
        /// <summary>
        /// The def
        /// </summary>
        public UnitDef Def;

        /// <summary>Current position in simulation coordinates (X right, Y down, 1 unit = 1 tile).</summary>
        public Vector2 Pos;

        /// <summary>Position at the previous tick, used for render interpolation and facing.</summary>
        public Vector2 PrevPos;

        /// <summary>Facing angle in radians (0 = +X / right).</summary>
        public float Facing;

        /// <summary>
        /// The hp
        /// </summary>
        public float Hp;
        /// <summary>
        /// The max hp
        /// </summary>
        public float MaxHp;
        /// <summary>
        /// The idle
        /// </summary>
        public UnitState State = UnitState.Idle;
        /// <summary>
        /// The none
        /// </summary>
        public UnitOrder Order = UnitOrder.None;
        /// <summary>
        /// The destination
        /// </summary>
        public Vector2 Destination;
        /// <summary>
        /// The target id
        /// </summary>
        public int TargetId = -1;

        // Path-following
        /// <summary>
        /// The path
        /// </summary>
        public List<int> Path;
        /// <summary>
        /// The path index
        /// </summary>
        public int PathIndex;
        /// <summary>
        /// The has path
        /// </summary>
        public bool HasPath;
        /// <summary>
        /// The direct move
        /// </summary>
        public bool DirectMove;
        /// <summary>
        /// The path pending
        /// </summary>
        public bool PathPending;
        /// <summary>
        /// The path target
        /// </summary>
        public Vector2 PathTarget;

        /// <summary>Formation preference used for the next group move.</summary>
        public Formation Formation = Formation.Line;

        // Combat
        /// <summary>
        /// The attack cooldown
        /// </summary>
        public float AttackCooldown;
        /// <summary>
        /// The attack timer
        /// </summary>
        public float AttackTimer;
        /// <summary>
        /// The attack windup
        /// </summary>
        public float AttackWindup; // > 0 briefly after an attack, used for presentation only
        /// <summary>
        /// The acquisition timer
        /// </summary>
        public float AcquisitionTimer;
        /// <summary>
        /// The retaliate timer
        /// </summary>
        public float RetaliateTimer;
        /// <summary>
        /// The last attacker id
        /// </summary>
        public int LastAttackerId = -1;

        // Gathering / building
        /// <summary>
        /// The carry amount
        /// </summary>
        public float CarryAmount;
        /// <summary>
        /// The carry node id
        /// </summary>
        public int CarryNodeId = -1;
        /// <summary>
        /// The return node id
        /// </summary>
        public int ReturnNodeId = -1;
        /// <summary>
        /// The returning cargo
        /// </summary>
        public bool ReturningCargo;
        /// <summary>
        /// The work building id
        /// </summary>
        public int WorkBuildingId = -1;
        /// <summary>
        /// The gather timer
        /// </summary>
        public float GatherTimer;
        /// <summary>
        /// The build timer
        /// </summary>
        public float BuildTimer;

        // Equipment and stances
        /// <summary>
        /// The loadout
        /// </summary>
        public Loadout Loadout;
        /// <summary>Manual weapon choice used in combat (Auto by default).</summary>
        public WeaponPreference WeaponPreference = WeaponPreference.Auto;
        /// <summary>Active timed statuses (poison, burn, blindness, buffs and debuffs).</summary>
        public List<StatusEffect> Statuses = new List<StatusEffect>();
        /// <summary>Destinations queued with Shift+right-click after the current move.</summary>
        public List<Vector2> QueuedMoves = new List<Vector2>();
        /// <summary>
        /// The defensive
        /// </summary>
        public Stance Stance = Stance.Defensive;
        /// <summary>
        /// The anchor
        /// </summary>
        public Vector2 Anchor;
        /// <summary>
        /// The has anchor
        /// </summary>
        public bool HasAnchor;

        // Buffs and abilities
        /// <summary>
        /// The buff damage multiplier
        /// </summary>
        public float BuffDamageMultiplier = 1f;
        /// <summary>
        /// The buff damage until
        /// </summary>
        public float BuffDamageUntil;
        /// <summary>
        /// The ability cooldown left
        /// </summary>
        public float AbilityCooldownLeft;
        /// <summary>
        /// The ability buff until
        /// </summary>
        public float AbilityBuffUntil;
        /// <summary>
        /// The ability buff multiplier
        /// </summary>
        public float AbilityBuffMultiplier = 1f;

        // Hero progression
        /// <summary>
        /// The xp
        /// </summary>
        public float Xp;
        /// <summary>
        /// The level
        /// </summary>
        public int Level = 1;
        /// <summary>Veterancy rank of ordinary warriors (1-3).</summary>
        public int VeteranLevel = 1;
        /// <summary>Accumulated veterancy experience for ordinary warriors.</summary>
        public float VeterancyXp;
        /// <summary>Number of hero skill picks earned by leveling up and not chosen yet.</summary>
        public int PendingSkillPicks;
        /// <summary>Hero skill ids already chosen by this hero.</summary>
        public List<string> LearnedHeroSkills = new List<string>();
        /// <summary>Permanent damage bonus fraction granted by chosen hero skills.</summary>
        public float SkillDamageBonus;
        /// <summary>Command aura damage bonus fraction granted to nearby allies.</summary>
        public float SkillAuraBonus;
        /// <summary>Radius in tiles of the command aura (0 when the hero has none).</summary>
        public float SkillAuraRadius;

        // Presentation helpers kept by the simulation for determinism
        /// <summary>
        /// The anim phase
        /// </summary>
        public float AnimPhase;
        /// <summary>
        /// The hit flash
        /// </summary>
        public float HitFlash;
        /// <summary>
        /// The is dead
        /// </summary>
        public bool IsDead;

        /// <summary>Current health fraction in [0, 1].</summary>
        public float HealthFraction => MaxHp > 0 ? SimMath.Clamp(Hp / MaxHp, 0f, 1f) : 0f;

        /// <summary>True when the unit is a worker.</summary>
        public bool IsWorker => Def != null && Def.IsWorker;

        /// <summary>True when the unit can fight (anything except workers in MVP).</summary>
        public bool IsCombatant => Def != null && Def.IsMilitary;
    }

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

    /// <summary>A harvestable map node (tree or gold deposit).</summary>
    public sealed class ResourceNode
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The kind
        /// </summary>
        public string Kind = "wood"; // wood | gold
        /// <summary>
        /// The col
        /// </summary>
        public int Col;
        /// <summary>
        /// The row
        /// </summary>
        public int Row;
        /// <summary>
        /// The amount
        /// </summary>
        public float Amount;
        /// <summary>
        /// The max amount
        /// </summary>
        public float MaxAmount;
        /// <summary>
        /// The depleted
        /// </summary>
        public bool Depleted;
        /// <summary>
        /// The center
        /// </summary>
        public Vector2 Center;

        /// <summary>True when a gold mine building sits on this deposit.</summary>
        public bool Covered;
        /// <summary>
        /// The reserved by
        /// </summary>
        public int ReservedBy = -1; // worker id currently chopping, informational

        /// <summary>True for gold deposits.</summary>
        public bool IsGold => Kind == "gold";

        /// <summary>True for huntable animals that yield food.</summary>
        public bool IsHunt => Kind == "hunt";
    }

    /// <summary>Equipment left behind by a dead unit, recoverable by workers.</summary>
    public sealed class Corpse
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The pos
        /// </summary>
        public Vector2 Pos;
        /// <summary>
        /// The victim owner id
        /// </summary>
        public int VictimOwnerId;
        /// <summary>
        /// The loadout
        /// </summary>
        public Loadout Loadout;
        /// <summary>
        /// The corpse decay seconds
        /// </summary>
        public float TimeLeft = SimConstants.CorpseDecaySeconds;
        /// <summary>
        /// The removed
        /// </summary>
        public bool Removed;
    }

    /// <summary>Per-player resources, unlocks and economic modifiers.</summary>
    public sealed class PlayerState
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Faction = string.Empty;
        /// <summary>
        /// The is human
        /// </summary>
        public bool IsHuman;

        /// <summary>
        /// The gold
        /// </summary>
        public float Gold;
        /// <summary>
        /// The wood
        /// </summary>
        public float Wood;
        /// <summary>
        /// The food
        /// </summary>
        public float Food;

        /// <summary>Salvaged loot pieces per equipment id, consumed when designing or equipping units.</summary>
        public readonly Dictionary<string, int> LootStock = new Dictionary<string, int>();

        /// <summary>Ids of this player's heroes that have died and can be revived.</summary>
        public readonly HashSet<string> FallenHeroes = new HashSet<string>();

        /// <summary>Returns how many salvaged copies of an equipment piece are in stock.</summary>
        /// <param name="equipmentId">Equipment id.</param>
        /// <returns>Number of copies available.</returns>
        public int LootStockOf(string equipmentId)
        {
            if (string.IsNullOrEmpty(equipmentId))
            {
                return 0;
            }

            return LootStock.TryGetValue(equipmentId, out int count) ? count : 0;
        }

        /// <summary>Cumulative resources gathered, harvested or produced (used by objectives).</summary>
        public float TotalGoldCollected;
        /// <summary>
        /// The total wood collected
        /// </summary>
        public float TotalWoodCollected;
        /// <summary>
        /// The total food collected
        /// </summary>
        public float TotalFoodCollected;

        /// <summary>
        /// The starvation timer
        /// </summary>
        public float StarvationTimer;
        /// <summary>
        /// The starving
        /// </summary>
        public bool Starving;
        /// <summary>
        /// The hunger alerted
        /// </summary>
        public bool HungerAlerted;
        /// <summary>
        /// The defeated
        /// </summary>
        public bool Defeated;
        /// <summary>
        /// The last storage warning time
        /// </summary>
        public float LastStorageWarningTime = -100f;

        /// <summary>
        /// The hash set
        /// </summary>
        public readonly HashSet<string> Techs = new HashSet<string>();
        /// <summary>
        /// The hash set
        /// </summary>
        public readonly HashSet<string> AvailableEquipment = new HashSet<string>();
        /// <summary>
        /// The hash set
        /// </summary>
        public readonly HashSet<string> CraftedEquipment = new HashSet<string>();

        // Passive technology modifiers
        /// <summary>
        /// The armor bonus
        /// </summary>
        public float ArmorBonus;
        /// <summary>
        /// The gather multiplier
        /// </summary>
        public float GatherMultiplier = 1f;
        /// <summary>
        /// The damage multiplier
        /// </summary>
        public float DamageMultiplier = 1f;

        /// <summary>When true, idle workers automatically recover nearby corpses.</summary>
        public bool AutoSalvage;

        /// <summary>When true, idle workers automatically repair nearby damaged buildings.</summary>
        public bool AutoRepair;

        /// <summary>Available equipment for the given slot, in a stable display order.</summary>
        /// <param name="slot">primary, secondary or shield.</param>
        /// <param name="database">Game database used to order and describe items.</param>
        /// <returns>List of equipment ids available for the slot.</returns>
        public List<string> AvailableForSlot(string slot, GameDatabase database)
        {
            List<string> result = new List<string>();
            foreach (EquipmentDef item in database.Equipment)
            {
                if (item.Hidden || (!AvailableEquipment.Contains(item.Id) && LootStockOf(item.Id) <= 0))
                {
                    continue;
                }

                if (slot == "shield" && item.Kind == "shield")
                {
                    result.Add(item.Id);
                }
                else if (slot != "shield" && item.Kind == "weapon")
                {
                    if (slot == "primary" || item.Id != "punos")
                    {
                        result.Add(item.Id);
                    }
                }
            }

            return result;
        }
    }
}
