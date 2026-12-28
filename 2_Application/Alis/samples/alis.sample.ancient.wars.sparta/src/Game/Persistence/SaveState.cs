//  --------------------------------------------------------------------------
//  File:SaveState.cs
//  Versioned, AOT-safe serializable snapshot of a full SimWorld state
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Ai;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Persistence
{
    /// <summary>Top-level save file with metadata and simulation state.</summary>
    public sealed class SaveFile
    {
        /// <summary>Format version written by this build.</summary>
        public int Version { get; set; } = SaveFormat.Version;
        /// <summary>Slot metadata used by the load screen.</summary>
        public SaveMetadata Metadata { get; set; } = new SaveMetadata();
        /// <summary>Simulation snapshot.</summary>
        public SaveState State { get; set; } = new SaveState();
    }

    /// <summary>Save format constants.</summary>
    public static class SaveFormat
    {
        /// <summary>Current JSON save version.</summary>
        public const int Version = 1;
    }

    /// <summary>Metadata stored with every save file.</summary>
    public sealed class SaveMetadata
    {
        /// <summary>Format version recorded in metadata.</summary>
        public int Version { get; set; } = SaveFormat.Version;
        /// <summary>Mission catalog id, or "skirmish" for generated battles.</summary>
        public string MissionId { get; set; } = "thermopylae";
        /// <summary>Template map mission id for skirmishes.</summary>
        public string SkirmishTemplate { get; set; } = string.Empty;
        /// <summary>Human faction id for skirmishes.</summary>
        public string SkirmishFaction { get; set; } = string.Empty;
        /// <summary>Difficulty id for skirmishes.</summary>
        public string SkirmishDifficulty { get; set; } = "normal";
        /// <summary>AI opponent count for skirmishes.</summary>
        public int SkirmishOpponents { get; set; }
        /// <summary>Open slot count for skirmishes.</summary>
        public int SkirmishOpenSlots { get; set; }
        /// <summary>Comma-separated per-opponent faction ids for skirmishes (empty for defaults).</summary>
        public string SkirmishOpponentFactions { get; set; } = string.Empty;
        /// <summary>Simulated world time in seconds.</summary>
        public float WorldTime { get; set; }
        /// <summary>Stable simulation hash when saved.</summary>
        public string SimHash { get; set; } = string.Empty;
        /// <summary>UTC timestamp when saved.</summary>
        public string SavedAt { get; set; } = string.Empty;
        /// <summary>Player-assigned display name for the save slot.</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>True for generated skirmish battles.</summary>
        public bool IsSkirmish => MissionId == "skirmish";
    }

    /// <summary>Complete deterministic simulation state.</summary>
    public sealed class SaveState
    {
        /// <summary>
        /// Gets or sets the value of the tick
        /// </summary>
        public int Tick { get; set; }
        /// <summary>
        /// Gets or sets the value of the time
        /// </summary>
        public float Time { get; set; }
        /// <summary>
        /// Gets or sets the value of the next id
        /// </summary>
        public int NextId { get; set; }
        /// <summary>
        /// Gets or sets the value of the rng state
        /// </summary>
        public ulong RngState { get; set; }
        /// <summary>
        /// Gets or sets the value of the human player id
        /// </summary>
        public int HumanPlayerId { get; set; }
        /// <summary>
        /// Gets or sets the value of the ended
        /// </summary>
        public bool Ended { get; set; }
        /// <summary>
        /// Gets or sets the value of the victory
        /// </summary>
        public bool Victory { get; set; }
        /// <summary>
        /// Gets or sets the value of the path budget
        /// </summary>
        public int PathBudget { get; set; }
        /// <summary>
        /// Gets or sets the value of the players
        /// </summary>
        public List<PlayerSave> Players { get; set; } = new List<PlayerSave>();
        /// <summary>
        /// Gets or sets the value of the units
        /// </summary>
        public List<UnitSave> Units { get; set; } = new List<UnitSave>();
        /// <summary>
        /// Gets or sets the value of the buildings
        /// </summary>
        public List<BuildingSave> Buildings { get; set; } = new List<BuildingSave>();
        /// <summary>
        /// Gets or sets the value of the nodes
        /// </summary>
        public List<NodeSave> Nodes { get; set; } = new List<NodeSave>();
        /// <summary>
        /// Gets or sets the value of the corpses
        /// </summary>
        public List<CorpseSave> Corpses { get; set; } = new List<CorpseSave>();
        /// <summary>
        /// Gets or sets the value of the pulses
        /// </summary>
        public List<PulseSave> Pulses { get; set; } = new List<PulseSave>();
        /// <summary>
        /// Gets or sets the value of the healing zones
        /// </summary>
        public List<HealingZoneSave> HealingZones { get; set; } = new List<HealingZoneSave>();
        /// <summary>Base64 raw visibility grids indexed by player id.</summary>
        public List<string> VisibilityData { get; set; } = new List<string>();
        /// <summary>
        /// Gets or sets the value of the path requests
        /// </summary>
        public List<PathRequestSnapshot> PathRequests { get; set; } = new List<PathRequestSnapshot>();
        /// <summary>
        /// Gets or sets the value of the unit deaths
        /// </summary>
        public List<KeyCountSave> UnitDeaths { get; set; } = new List<KeyCountSave>();
        /// <summary>
        /// Gets or sets the value of the building destructions
        /// </summary>
        public List<KeyCountSave> BuildingDestructions { get; set; } = new List<KeyCountSave>();
        /// <summary>
        /// Gets or sets the value of the mission
        /// </summary>
        public MissionSave Mission { get; set; } = new MissionSave();
        /// <summary>
        /// Gets or sets the value of the ais
        /// </summary>
        public List<AiDirectorState> Ais { get; set; } = new List<AiDirectorState>();
    }

    /// <summary>Serialized player state.</summary>
    public sealed class PlayerSave
    {
        /// <summary>
        /// Gets or sets the value of the id
        /// </summary>
        public int Id { get; set; }
        /// <summary>
        /// Gets or sets the value of the name
        /// </summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the faction
        /// </summary>
        public string Faction { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the is human
        /// </summary>
        public bool IsHuman { get; set; }
        /// <summary>
        /// Gets or sets the value of the team
        /// </summary>
        public int Team { get; set; }
        /// <summary>
        /// Gets or sets the value of the gold
        /// </summary>
        public float Gold { get; set; }
        /// <summary>
        /// Gets or sets the value of the wood
        /// </summary>
        public float Wood { get; set; }
        /// <summary>
        /// Gets or sets the value of the food
        /// </summary>
        public float Food { get; set; }
        /// <summary>
        /// Gets or sets the value of the total gold collected
        /// </summary>
        public float TotalGoldCollected { get; set; }
        /// <summary>
        /// Gets or sets the value of the total wood collected
        /// </summary>
        public float TotalWoodCollected { get; set; }
        /// <summary>
        /// Gets or sets the value of the total food collected
        /// </summary>
        public float TotalFoodCollected { get; set; }
        /// <summary>
        /// Gets or sets the value of the starvation timer
        /// </summary>
        public float StarvationTimer { get; set; }
        /// <summary>
        /// Gets or sets the value of the starving
        /// </summary>
        public bool Starving { get; set; }
        /// <summary>
        /// Gets or sets the value of the hunger alerted
        /// </summary>
        public bool HungerAlerted { get; set; }
        /// <summary>
        /// Gets or sets the value of the defeated
        /// </summary>
        public bool Defeated { get; set; }
        /// <summary>
        /// Gets or sets the value of the last storage warning time
        /// </summary>
        public float LastStorageWarningTime { get; set; }
        /// <summary>
        /// Gets or sets the value of the auto salvage
        /// </summary>
        public bool AutoSalvage { get; set; }
        /// <summary>
        /// Gets or sets the value of the auto repair
        /// </summary>
        public bool AutoRepair { get; set; }
        /// <summary>
        /// Gets or sets the value of the armor bonus
        /// </summary>
        public float ArmorBonus { get; set; }
        /// <summary>
        /// Gets or sets the value of the gather multiplier
        /// </summary>
        public float GatherMultiplier { get; set; }
        /// <summary>
        /// Gets or sets the value of the damage multiplier
        /// </summary>
        public float DamageMultiplier { get; set; }
        /// <summary>
        /// Gets or sets the value of the ranged damage multiplier
        /// </summary>
        public float RangedDamageMultiplier { get; set; }
        /// <summary>
        /// Gets or sets the value of the siege damage multiplier
        /// </summary>
        public float SiegeDamageMultiplier { get; set; }
        /// <summary>
        /// Gets or sets the value of the speed bonus
        /// </summary>
        public float SpeedBonus { get; set; }
        /// <summary>
        /// Gets or sets the value of the sight bonus
        /// </summary>
        public float SightBonus { get; set; }
        /// <summary>
        /// Gets or sets the value of the ability bonus
        /// </summary>
        public float AbilityBonus { get; set; }
        /// <summary>
        /// Gets or sets the value of the build speed bonus
        /// </summary>
        public float BuildSpeedBonus { get; set; }
        /// <summary>
        /// Gets or sets the value of the upkeep reduction
        /// </summary>
        public float UpkeepReduction { get; set; }
        /// <summary>
        /// Gets or sets the value of the techs
        /// </summary>
        public List<string> Techs { get; set; } = new List<string>();
        /// <summary>
        /// Gets or sets the value of the available equipment
        /// </summary>
        public List<string> AvailableEquipment { get; set; } = new List<string>();
        /// <summary>
        /// Gets or sets the value of the crafted equipment
        /// </summary>
        public List<string> CraftedEquipment { get; set; } = new List<string>();
        /// <summary>
        /// Gets or sets the value of the unlocked units
        /// </summary>
        public List<string> UnlockedUnits { get; set; } = new List<string>();
        /// <summary>
        /// Gets or sets the value of the loot stock
        /// </summary>
        public List<KeyCountSave> LootStock { get; set; } = new List<KeyCountSave>();
        /// <summary>
        /// Gets or sets the value of the fallen heroes
        /// </summary>
        public List<string> FallenHeroes { get; set; } = new List<string>();
    }

    /// <summary>Serialized status effect.</summary>
    public sealed class StatusSave
    {
        /// <summary>
        /// Gets or sets the value of the kind
        /// </summary>
        public int Kind { get; set; }
        /// <summary>
        /// Gets or sets the value of the time left
        /// </summary>
        public float TimeLeft { get; set; }
        /// <summary>
        /// Gets or sets the value of the magnitude
        /// </summary>
        public float Magnitude { get; set; }
        /// <summary>
        /// Gets or sets the value of the source owner id
        /// </summary>
        public int SourceOwnerId { get; set; }
    }

    /// <summary>Serialized unit state.</summary>
    public sealed class UnitSave
    {
        /// <summary>
        /// Gets or sets the value of the id
        /// </summary>
        public int Id { get; set; }
        /// <summary>
        /// Gets or sets the value of the owner id
        /// </summary>
        public int OwnerId { get; set; }
        /// <summary>
        /// Gets or sets the value of the def id
        /// </summary>
        public string DefId { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the pos x
        /// </summary>
        public float PosX { get; set; }
        /// <summary>
        /// Gets or sets the value of the pos y
        /// </summary>
        public float PosY { get; set; }
        /// <summary>
        /// Gets or sets the value of the prev pos x
        /// </summary>
        public float PrevPosX { get; set; }
        /// <summary>
        /// Gets or sets the value of the prev pos y
        /// </summary>
        public float PrevPosY { get; set; }
        /// <summary>
        /// Gets or sets the value of the facing
        /// </summary>
        public float Facing { get; set; }
        /// <summary>
        /// Gets or sets the value of the formation facing
        /// </summary>
        public float FormationFacing { get; set; }
        /// <summary>
        /// Gets or sets the value of the has formation facing
        /// </summary>
        public bool HasFormationFacing { get; set; }
        /// <summary>
        /// Gets or sets the value of the hp
        /// </summary>
        public float Hp { get; set; }
        /// <summary>
        /// Gets or sets the value of the max hp
        /// </summary>
        public float MaxHp { get; set; }
        /// <summary>
        /// Gets or sets the value of the state
        /// </summary>
        public int State { get; set; }
        /// <summary>
        /// Gets or sets the value of the order
        /// </summary>
        public int Order { get; set; }
        /// <summary>
        /// Gets or sets the value of the destination x
        /// </summary>
        public float DestinationX { get; set; }
        /// <summary>
        /// Gets or sets the value of the destination y
        /// </summary>
        public float DestinationY { get; set; }
        /// <summary>
        /// Gets or sets the value of the target id
        /// </summary>
        public int TargetId { get; set; }
        /// <summary>
        /// Gets or sets the value of the path
        /// </summary>
        public List<int> Path { get; set; } = new List<int>();
        /// <summary>
        /// Gets or sets the value of the has path
        /// </summary>
        public bool HasPath { get; set; }
        /// <summary>
        /// Gets or sets the value of the path index
        /// </summary>
        public int PathIndex { get; set; }
        /// <summary>
        /// Gets or sets the value of the direct move
        /// </summary>
        public bool DirectMove { get; set; }
        /// <summary>
        /// Gets or sets the value of the path pending
        /// </summary>
        public bool PathPending { get; set; }
        /// <summary>
        /// Gets or sets the value of the path target x
        /// </summary>
        public float PathTargetX { get; set; }
        /// <summary>
        /// Gets or sets the value of the path target y
        /// </summary>
        public float PathTargetY { get; set; }
        /// <summary>
        /// Gets or sets the value of the formation
        /// </summary>
        public int Formation { get; set; }
        /// <summary>
        /// Gets or sets the value of the attack cooldown
        /// </summary>
        public float AttackCooldown { get; set; }
        /// <summary>
        /// Gets or sets the value of the attack timer
        /// </summary>
        public float AttackTimer { get; set; }
        /// <summary>
        /// Gets or sets the value of the attack windup
        /// </summary>
        public float AttackWindup { get; set; }
        /// <summary>
        /// Gets or sets the value of the acquisition timer
        /// </summary>
        public float AcquisitionTimer { get; set; }
        /// <summary>
        /// Gets or sets the value of the retaliate timer
        /// </summary>
        public float RetaliateTimer { get; set; }
        /// <summary>
        /// Gets or sets the value of the last attacker id
        /// </summary>
        public int LastAttackerId { get; set; }
        /// <summary>
        /// Gets or sets the value of the carry amount
        /// </summary>
        public float CarryAmount { get; set; }
        /// <summary>
        /// Gets or sets the value of the carry node id
        /// </summary>
        public int CarryNodeId { get; set; }
        /// <summary>
        /// Gets or sets the value of the return node id
        /// </summary>
        public int ReturnNodeId { get; set; }
        /// <summary>
        /// Gets or sets the value of the returning cargo
        /// </summary>
        public bool ReturningCargo { get; set; }
        /// <summary>
        /// Gets or sets the value of the work building id
        /// </summary>
        public int WorkBuildingId { get; set; }
        /// <summary>
        /// Gets or sets the value of the gather timer
        /// </summary>
        public float GatherTimer { get; set; }
        /// <summary>
        /// Gets or sets the value of the build timer
        /// </summary>
        public float BuildTimer { get; set; }
        /// <summary>
        /// Gets or sets the value of the loadout primary
        /// </summary>
        public string LoadoutPrimary { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the loadout secondary
        /// </summary>
        public string LoadoutSecondary { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the loadout shield
        /// </summary>
        public string LoadoutShield { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the is retraining
        /// </summary>
        public bool IsRetraining { get; set; }
        /// <summary>
        /// Gets or sets the value of the retrain remaining
        /// </summary>
        public float RetrainRemaining { get; set; }
        /// <summary>
        /// Gets or sets the value of the retrain total
        /// </summary>
        public float RetrainTotal { get; set; }
        /// <summary>
        /// Gets or sets the value of the retrain loadout primary
        /// </summary>
        public string RetrainLoadoutPrimary { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the retrain loadout secondary
        /// </summary>
        public string RetrainLoadoutSecondary { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the retrain loadout shield
        /// </summary>
        public string RetrainLoadoutShield { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the retrain building id
        /// </summary>
        public int RetrainBuildingId { get; set; } = -1;
        /// <summary>
        /// Gets or sets the value of the weapon preference
        /// </summary>
        public int WeaponPreference { get; set; }
        /// <summary>
        /// Gets or sets the value of the statuses
        /// </summary>
        public List<StatusSave> Statuses { get; set; } = new List<StatusSave>();
        /// <summary>
        /// Gets or sets the value of the queued move x
        /// </summary>
        public List<float> QueuedMoveX { get; set; } = new List<float>();
        /// <summary>
        /// Gets or sets the value of the queued move y
        /// </summary>
        public List<float> QueuedMoveY { get; set; } = new List<float>();
        /// <summary>
        /// Gets or sets the value of the stance
        /// </summary>
        public int Stance { get; set; }
        /// <summary>
        /// Gets or sets the value of the anchor x
        /// </summary>
        public float AnchorX { get; set; }
        /// <summary>
        /// Gets or sets the value of the anchor y
        /// </summary>
        public float AnchorY { get; set; }
        /// <summary>
        /// Gets or sets the value of the has anchor
        /// </summary>
        public bool HasAnchor { get; set; }
        /// <summary>
        /// Gets or sets the value of the buff damage multiplier
        /// </summary>
        public float BuffDamageMultiplier { get; set; }
        /// <summary>
        /// Gets or sets the value of the buff damage until
        /// </summary>
        public float BuffDamageUntil { get; set; }
        /// <summary>
        /// Gets or sets the value of the ability cooldown left
        /// </summary>
        public float AbilityCooldownLeft { get; set; }
        /// <summary>
        /// Gets or sets the value of the ability buff until
        /// </summary>
        public float AbilityBuffUntil { get; set; }
        /// <summary>
        /// Gets or sets the value of the ability buff multiplier
        /// </summary>
        public float AbilityBuffMultiplier { get; set; }
        /// <summary>
        /// Gets or sets the value of the xp
        /// </summary>
        public float Xp { get; set; }
        /// <summary>
        /// Gets or sets the value of the level
        /// </summary>
        public int Level { get; set; }
        /// <summary>
        /// Gets or sets the value of the veteran level
        /// </summary>
        public int VeteranLevel { get; set; }
        /// <summary>
        /// Gets or sets the value of the veterancy xp
        /// </summary>
        public float VeterancyXp { get; set; }
        /// <summary>
        /// Gets or sets the value of the pending skill picks
        /// </summary>
        public int PendingSkillPicks { get; set; }
        /// <summary>
        /// Gets or sets the value of the learned hero skills
        /// </summary>
        public List<string> LearnedHeroSkills { get; set; } = new List<string>();
        /// <summary>
        /// Gets or sets the value of the skill damage bonus
        /// </summary>
        public float SkillDamageBonus { get; set; }
        /// <summary>
        /// Gets or sets the value of the skill aura bonus
        /// </summary>
        public float SkillAuraBonus { get; set; }
        /// <summary>
        /// Gets or sets the value of the skill aura radius
        /// </summary>
        public float SkillAuraRadius { get; set; }
        /// <summary>
        /// Gets or sets the value of the skill armor bonus
        /// </summary>
        public float SkillArmorBonus { get; set; }
        /// <summary>
        /// Gets or sets the value of the skill ability radius bonus
        /// </summary>
        public float SkillAbilityRadiusBonus { get; set; }
        /// <summary>
        /// Gets or sets the value of the skill cooldown reduction
        /// </summary>
        public float SkillCooldownReduction { get; set; }
        /// <summary>
        /// Gets or sets the value of the skill ability power bonus
        /// </summary>
        public float SkillAbilityPowerBonus { get; set; }
        /// <summary>
        /// Gets or sets the value of the anim phase
        /// </summary>
        public float AnimPhase { get; set; }
        /// <summary>
        /// Gets or sets the value of the hit flash
        /// </summary>
        public float HitFlash { get; set; }
        /// <summary>
        /// Gets or sets the value of the is dead
        /// </summary>
        public bool IsDead { get; set; }
        /// <summary>
        /// Gets or sets the value of the boarded in
        /// </summary>
        public int BoardedIn { get; set; }
        /// <summary>
        /// Gets or sets the value of the passengers
        /// </summary>
        public List<int> Passengers { get; set; } = new List<int>();
        /// <summary>
        /// Gets or sets the value of the crew of
        /// </summary>
        public int CrewOf { get; set; }
        /// <summary>
        /// Gets or sets the value of the crew unit ids
        /// </summary>
        public List<int> CrewUnitIds { get; set; } = new List<int>();
        /// <summary>
        /// Gets or sets the value of the garrison building id
        /// </summary>
        public int GarrisonBuildingId { get; set; } = -1;
        /// <summary>
        /// Gets or sets the value of the charge travel
        /// </summary>
        public float ChargeTravel { get; set; }
    }

    /// <summary>Serialized production queue entry.</summary>
    public sealed class QueueSave
    {
        /// <summary>
        /// Gets or sets the value of the kind
        /// </summary>
        public int Kind { get; set; }
        /// <summary>
        /// Gets or sets the value of the def id
        /// </summary>
        public string DefId { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the remaining
        /// </summary>
        public float Remaining { get; set; }
        /// <summary>
        /// Gets or sets the value of the total
        /// </summary>
        public float Total { get; set; }
        /// <summary>
        /// Gets or sets the value of the has custom loadout
        /// </summary>
        public bool HasCustomLoadout { get; set; }
        /// <summary>
        /// Gets or sets the value of the loadout primary
        /// </summary>
        public string LoadoutPrimary { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the loadout secondary
        /// </summary>
        public string LoadoutSecondary { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the loadout shield
        /// </summary>
        public string LoadoutShield { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the refund gold
        /// </summary>
        public int RefundGold { get; set; }
        /// <summary>
        /// Gets or sets the value of the refund wood
        /// </summary>
        public int RefundWood { get; set; }
        /// <summary>
        /// Gets or sets the value of the refund food
        /// </summary>
        public int RefundFood { get; set; }
        /// <summary>
        /// Gets or sets the value of the stock pieces
        /// </summary>
        public List<string> StockPieces { get; set; } = new List<string>();
    }

    /// <summary>Serialized building state.</summary>
    public sealed class BuildingSave
    {
        /// <summary>
        /// Gets or sets the value of the id
        /// </summary>
        public int Id { get; set; }
        /// <summary>
        /// Gets or sets the value of the owner id
        /// </summary>
        public int OwnerId { get; set; }
        /// <summary>
        /// Gets or sets the value of the def id
        /// </summary>
        public string DefId { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the base def id
        /// </summary>
        public string BaseDefId { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the upgrading to
        /// </summary>
        public string UpgradingTo { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the upgrade remaining
        /// </summary>
        public float UpgradeRemaining { get; set; }
        /// <summary>
        /// Gets or sets the value of the upgrade total
        /// </summary>
        public float UpgradeTotal { get; set; }
        /// <summary>
        /// Gets or sets the value of the col
        /// </summary>
        public int Col { get; set; }
        /// <summary>
        /// Gets or sets the value of the row
        /// </summary>
        public int Row { get; set; }
        /// <summary>
        /// Gets or sets the value of the hp
        /// </summary>
        public float Hp { get; set; }
        /// <summary>
        /// Gets or sets the value of the max hp
        /// </summary>
        public float MaxHp { get; set; }
        /// <summary>
        /// Gets or sets the value of the complete
        /// </summary>
        public bool Complete { get; set; }
        /// <summary>
        /// Gets or sets the value of the build progress
        /// </summary>
        public float BuildProgress { get; set; }
        /// <summary>
        /// Gets or sets the value of the workers
        /// </summary>
        public List<int> Workers { get; set; } = new List<int>();
        /// <summary>
        /// Gets or sets the value of the queue
        /// </summary>
        public List<QueueSave> Queue { get; set; } = new List<QueueSave>();
        /// <summary>
        /// Gets or sets the value of the has rally
        /// </summary>
        public bool HasRally { get; set; }
        /// <summary>
        /// Gets or sets the value of the rally x
        /// </summary>
        public float RallyX { get; set; }
        /// <summary>
        /// Gets or sets the value of the rally y
        /// </summary>
        public float RallyY { get; set; }
        /// <summary>
        /// Gets or sets the value of the gold node id
        /// </summary>
        public int GoldNodeId { get; set; }
        /// <summary>
        /// Gets or sets the value of the under attack alerted
        /// </summary>
        public bool UnderAttackAlerted { get; set; }
        /// <summary>
        /// Gets or sets the value of the burn time
        /// </summary>
        public float BurnTime { get; set; }
        /// <summary>
        /// Gets or sets the value of the is dead
        /// </summary>
        public bool IsDead { get; set; }
        /// <summary>
        /// Gets or sets the value of the gate open
        /// </summary>
        public bool GateOpen { get; set; }
        /// <summary>
        /// Gets or sets the value of the attack cooldown
        /// </summary>
        public float AttackCooldown { get; set; }
        /// <summary>
        /// Gets or sets the value of the garrison
        /// </summary>
        public List<int> Garrison { get; set; } = new List<int>();
    }

    /// <summary>Serialized resource node.</summary>
    public sealed class NodeSave
    {
        /// <summary>
        /// Gets or sets the value of the id
        /// </summary>
        public int Id { get; set; }
        /// <summary>
        /// Gets or sets the value of the kind
        /// </summary>
        public string Kind { get; set; } = "wood";
        /// <summary>
        /// Gets or sets the value of the col
        /// </summary>
        public int Col { get; set; }
        /// <summary>
        /// Gets or sets the value of the row
        /// </summary>
        public int Row { get; set; }
        /// <summary>
        /// Gets or sets the value of the amount
        /// </summary>
        public float Amount { get; set; }
        /// <summary>
        /// Gets or sets the value of the max amount
        /// </summary>
        public float MaxAmount { get; set; }
        /// <summary>
        /// Gets or sets the value of the depleted
        /// </summary>
        public bool Depleted { get; set; }
        /// <summary>
        /// Gets or sets the value of the covered
        /// </summary>
        public bool Covered { get; set; }
        /// <summary>
        /// Gets or sets the value of the reserved by
        /// </summary>
        public int ReservedBy { get; set; }
        /// <summary>
        /// Gets or sets the value of the species
        /// </summary>
        public string Species { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the pos x
        /// </summary>
        public float PosX { get; set; }
        /// <summary>
        /// Gets or sets the value of the pos y
        /// </summary>
        public float PosY { get; set; }
        /// <summary>
        /// Gets or sets the value of the home x
        /// </summary>
        public float HomeX { get; set; }
        /// <summary>
        /// Gets or sets the value of the home y
        /// </summary>
        public float HomeY { get; set; }
        /// <summary>
        /// Gets or sets the value of the target x
        /// </summary>
        public float TargetX { get; set; }
        /// <summary>
        /// Gets or sets the value of the target y
        /// </summary>
        public float TargetY { get; set; }
        /// <summary>
        /// Gets or sets the value of the idle timer
        /// </summary>
        public float IdleTimer { get; set; }
        /// <summary>
        /// Gets or sets the value of the facing
        /// </summary>
        public float Facing { get; set; }
    }

    /// <summary>Serialized corpse.</summary>
    public sealed class CorpseSave
    {
        /// <summary>
        /// Gets or sets the value of the id
        /// </summary>
        public int Id { get; set; }
        /// <summary>
        /// Gets or sets the value of the pos x
        /// </summary>
        public float PosX { get; set; }
        /// <summary>
        /// Gets or sets the value of the pos y
        /// </summary>
        public float PosY { get; set; }
        /// <summary>
        /// Gets or sets the value of the victim owner id
        /// </summary>
        public int VictimOwnerId { get; set; }
        /// <summary>
        /// Gets or sets the value of the loadout primary
        /// </summary>
        public string LoadoutPrimary { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the loadout secondary
        /// </summary>
        public string LoadoutSecondary { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the loadout shield
        /// </summary>
        public string LoadoutShield { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the time left
        /// </summary>
        public float TimeLeft { get; set; }
        /// <summary>
        /// Gets or sets the value of the removed
        /// </summary>
        public bool Removed { get; set; }
    }

    /// <summary>Serialized temporary healing camp.</summary>
    public sealed class HealingZoneSave
    {
        /// <summary>
        /// Gets or sets the value of the id
        /// </summary>
        public int Id { get; set; }
        /// <summary>
        /// Gets or sets the value of the owner id
        /// </summary>
        public int OwnerId { get; set; }
        /// <summary>
        /// Gets or sets the value of the pos x
        /// </summary>
        public float PosX { get; set; }
        /// <summary>
        /// Gets or sets the value of the pos y
        /// </summary>
        public float PosY { get; set; }
        /// <summary>
        /// Gets or sets the value of the radius
        /// </summary>
        public float Radius { get; set; }
        /// <summary>
        /// Gets or sets the value of the time left
        /// </summary>
        public float TimeLeft { get; set; }
        /// <summary>
        /// Gets or sets the value of the heal per second
        /// </summary>
        public float HealPerSecond { get; set; }
    }

    /// <summary>Serialized visibility pulse.</summary>
    public sealed class PulseSave
    {
        /// <summary>
        /// Gets or sets the value of the owner id
        /// </summary>
        public int OwnerId { get; set; }
        /// <summary>
        /// Gets or sets the value of the center x
        /// </summary>
        public float CenterX { get; set; }
        /// <summary>
        /// Gets or sets the value of the center y
        /// </summary>
        public float CenterY { get; set; }
        /// <summary>
        /// Gets or sets the value of the radius
        /// </summary>
        public float Radius { get; set; }
        /// <summary>
        /// Gets or sets the value of the expire time
        /// </summary>
        public float ExpireTime { get; set; }
    }

    /// <summary>Serialized key/count pair used for dictionaries.</summary>
    public sealed class KeyCountSave
    {
        /// <summary>
        /// Gets or sets the value of the key
        /// </summary>
        public string Key { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the count
        /// </summary>
        public int Count { get; set; }
    }

    /// <summary>Serialized mission runtime state.</summary>
    public sealed class MissionSave
    {
        /// <summary>
        /// Gets or sets the value of the objective ids
        /// </summary>
        public List<string> ObjectiveIds { get; set; } = new List<string>();
        /// <summary>
        /// Gets or sets the value of the objective states
        /// </summary>
        public List<int> ObjectiveStates { get; set; } = new List<int>();
        /// <summary>
        /// Gets or sets the value of the objective progress
        /// </summary>
        public List<float> ObjectiveProgress { get; set; } = new List<float>();
        /// <summary>
        /// Gets or sets the value of the trigger fired
        /// </summary>
        public List<bool> TriggerFired { get; set; } = new List<bool>();
        /// <summary>
        /// Gets or sets the value of the finished
        /// </summary>
        public bool Finished { get; set; }
        /// <summary>
        /// Gets or sets the value of the victory
        /// </summary>
        public bool Victory { get; set; }
        /// <summary>
        /// Gets or sets the value of the end reason key
        /// </summary>
        public string EndReasonKey { get; set; } = string.Empty;
    }
}
