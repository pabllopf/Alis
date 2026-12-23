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
        public int Tick { get; set; }
        public float Time { get; set; }
        public int NextId { get; set; }
        public ulong RngState { get; set; }
        public int HumanPlayerId { get; set; }
        public bool Ended { get; set; }
        public bool Victory { get; set; }
        public int PathBudget { get; set; }
        public List<PlayerSave> Players { get; set; } = new List<PlayerSave>();
        public List<UnitSave> Units { get; set; } = new List<UnitSave>();
        public List<BuildingSave> Buildings { get; set; } = new List<BuildingSave>();
        public List<NodeSave> Nodes { get; set; } = new List<NodeSave>();
        public List<CorpseSave> Corpses { get; set; } = new List<CorpseSave>();
        public List<PulseSave> Pulses { get; set; } = new List<PulseSave>();
        public List<HealingZoneSave> HealingZones { get; set; } = new List<HealingZoneSave>();
        /// <summary>Base64 raw visibility grids indexed by player id.</summary>
        public List<string> VisibilityData { get; set; } = new List<string>();
        public List<PathRequestSnapshot> PathRequests { get; set; } = new List<PathRequestSnapshot>();
        public List<KeyCountSave> UnitDeaths { get; set; } = new List<KeyCountSave>();
        public List<KeyCountSave> BuildingDestructions { get; set; } = new List<KeyCountSave>();
        public MissionSave Mission { get; set; } = new MissionSave();
        public List<AiDirectorState> Ais { get; set; } = new List<AiDirectorState>();
    }

    /// <summary>Serialized player state.</summary>
    public sealed class PlayerSave
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Faction { get; set; } = string.Empty;
        public bool IsHuman { get; set; }
        public int Team { get; set; }
        public float Gold { get; set; }
        public float Wood { get; set; }
        public float Food { get; set; }
        public float TotalGoldCollected { get; set; }
        public float TotalWoodCollected { get; set; }
        public float TotalFoodCollected { get; set; }
        public float StarvationTimer { get; set; }
        public bool Starving { get; set; }
        public bool HungerAlerted { get; set; }
        public bool Defeated { get; set; }
        public float LastStorageWarningTime { get; set; }
        public bool AutoSalvage { get; set; }
        public bool AutoRepair { get; set; }
        public float ArmorBonus { get; set; }
        public float GatherMultiplier { get; set; }
        public float DamageMultiplier { get; set; }
        public float RangedDamageMultiplier { get; set; }
        public float SiegeDamageMultiplier { get; set; }
        public float SpeedBonus { get; set; }
        public float SightBonus { get; set; }
        public float AbilityBonus { get; set; }
        public float BuildSpeedBonus { get; set; }
        public float UpkeepReduction { get; set; }
        public List<string> Techs { get; set; } = new List<string>();
        public List<string> AvailableEquipment { get; set; } = new List<string>();
        public List<string> CraftedEquipment { get; set; } = new List<string>();
        public List<string> UnlockedUnits { get; set; } = new List<string>();
        public List<KeyCountSave> LootStock { get; set; } = new List<KeyCountSave>();
        public List<string> FallenHeroes { get; set; } = new List<string>();
    }

    /// <summary>Serialized status effect.</summary>
    public sealed class StatusSave
    {
        public int Kind { get; set; }
        public float TimeLeft { get; set; }
        public float Magnitude { get; set; }
        public int SourceOwnerId { get; set; }
    }

    /// <summary>Serialized unit state.</summary>
    public sealed class UnitSave
    {
        public int Id { get; set; }
        public int OwnerId { get; set; }
        public string DefId { get; set; } = string.Empty;
        public float PosX { get; set; }
        public float PosY { get; set; }
        public float PrevPosX { get; set; }
        public float PrevPosY { get; set; }
        public float Facing { get; set; }
        public float FormationFacing { get; set; }
        public bool HasFormationFacing { get; set; }
        public float Hp { get; set; }
        public float MaxHp { get; set; }
        public int State { get; set; }
        public int Order { get; set; }
        public float DestinationX { get; set; }
        public float DestinationY { get; set; }
        public int TargetId { get; set; }
        public List<int> Path { get; set; } = new List<int>();
        public bool HasPath { get; set; }
        public int PathIndex { get; set; }
        public bool DirectMove { get; set; }
        public bool PathPending { get; set; }
        public float PathTargetX { get; set; }
        public float PathTargetY { get; set; }
        public int Formation { get; set; }
        public float AttackCooldown { get; set; }
        public float AttackTimer { get; set; }
        public float AttackWindup { get; set; }
        public float AcquisitionTimer { get; set; }
        public float RetaliateTimer { get; set; }
        public int LastAttackerId { get; set; }
        public float CarryAmount { get; set; }
        public int CarryNodeId { get; set; }
        public int ReturnNodeId { get; set; }
        public bool ReturningCargo { get; set; }
        public int WorkBuildingId { get; set; }
        public float GatherTimer { get; set; }
        public float BuildTimer { get; set; }
        public string LoadoutPrimary { get; set; } = string.Empty;
        public string LoadoutSecondary { get; set; } = string.Empty;
        public string LoadoutShield { get; set; } = string.Empty;
        public bool IsRetraining { get; set; }
        public float RetrainRemaining { get; set; }
        public float RetrainTotal { get; set; }
        public string RetrainLoadoutPrimary { get; set; } = string.Empty;
        public string RetrainLoadoutSecondary { get; set; } = string.Empty;
        public string RetrainLoadoutShield { get; set; } = string.Empty;
        public int RetrainBuildingId { get; set; } = -1;
        public int WeaponPreference { get; set; }
        public List<StatusSave> Statuses { get; set; } = new List<StatusSave>();
        public List<float> QueuedMoveX { get; set; } = new List<float>();
        public List<float> QueuedMoveY { get; set; } = new List<float>();
        public int Stance { get; set; }
        public float AnchorX { get; set; }
        public float AnchorY { get; set; }
        public bool HasAnchor { get; set; }
        public float BuffDamageMultiplier { get; set; }
        public float BuffDamageUntil { get; set; }
        public float AbilityCooldownLeft { get; set; }
        public float AbilityBuffUntil { get; set; }
        public float AbilityBuffMultiplier { get; set; }
        public float Xp { get; set; }
        public int Level { get; set; }
        public int VeteranLevel { get; set; }
        public float VeterancyXp { get; set; }
        public int PendingSkillPicks { get; set; }
        public List<string> LearnedHeroSkills { get; set; } = new List<string>();
        public float SkillDamageBonus { get; set; }
        public float SkillAuraBonus { get; set; }
        public float SkillAuraRadius { get; set; }
        public float SkillArmorBonus { get; set; }
        public float SkillAbilityRadiusBonus { get; set; }
        public float SkillCooldownReduction { get; set; }
        public float SkillAbilityPowerBonus { get; set; }
        public float AnimPhase { get; set; }
        public float HitFlash { get; set; }
        public bool IsDead { get; set; }
        public int BoardedIn { get; set; }
        public List<int> Passengers { get; set; } = new List<int>();
        public int CrewOf { get; set; }
        public List<int> CrewUnitIds { get; set; } = new List<int>();
        public int GarrisonBuildingId { get; set; } = -1;
        public float ChargeTravel { get; set; }
    }

    /// <summary>Serialized production queue entry.</summary>
    public sealed class QueueSave
    {
        public int Kind { get; set; }
        public string DefId { get; set; } = string.Empty;
        public float Remaining { get; set; }
        public float Total { get; set; }
        public bool HasCustomLoadout { get; set; }
        public string LoadoutPrimary { get; set; } = string.Empty;
        public string LoadoutSecondary { get; set; } = string.Empty;
        public string LoadoutShield { get; set; } = string.Empty;
        public int RefundGold { get; set; }
        public int RefundWood { get; set; }
        public int RefundFood { get; set; }
        public List<string> StockPieces { get; set; } = new List<string>();
    }

    /// <summary>Serialized building state.</summary>
    public sealed class BuildingSave
    {
        public int Id { get; set; }
        public int OwnerId { get; set; }
        public string DefId { get; set; } = string.Empty;
        public string BaseDefId { get; set; } = string.Empty;
        public string UpgradingTo { get; set; } = string.Empty;
        public float UpgradeRemaining { get; set; }
        public float UpgradeTotal { get; set; }
        public int Col { get; set; }
        public int Row { get; set; }
        public float Hp { get; set; }
        public float MaxHp { get; set; }
        public bool Complete { get; set; }
        public float BuildProgress { get; set; }
        public List<int> Workers { get; set; } = new List<int>();
        public List<QueueSave> Queue { get; set; } = new List<QueueSave>();
        public bool HasRally { get; set; }
        public float RallyX { get; set; }
        public float RallyY { get; set; }
        public int GoldNodeId { get; set; }
        public bool UnderAttackAlerted { get; set; }
        public float BurnTime { get; set; }
        public bool IsDead { get; set; }
        public bool GateOpen { get; set; }
        public float AttackCooldown { get; set; }
        public List<int> Garrison { get; set; } = new List<int>();
    }

    /// <summary>Serialized resource node.</summary>
    public sealed class NodeSave
    {
        public int Id { get; set; }
        public string Kind { get; set; } = "wood";
        public int Col { get; set; }
        public int Row { get; set; }
        public float Amount { get; set; }
        public float MaxAmount { get; set; }
        public bool Depleted { get; set; }
        public bool Covered { get; set; }
        public int ReservedBy { get; set; }
        public string Species { get; set; } = string.Empty;
        public float PosX { get; set; }
        public float PosY { get; set; }
        public float HomeX { get; set; }
        public float HomeY { get; set; }
        public float TargetX { get; set; }
        public float TargetY { get; set; }
        public float IdleTimer { get; set; }
        public float Facing { get; set; }
    }

    /// <summary>Serialized corpse.</summary>
    public sealed class CorpseSave
    {
        public int Id { get; set; }
        public float PosX { get; set; }
        public float PosY { get; set; }
        public int VictimOwnerId { get; set; }
        public string LoadoutPrimary { get; set; } = string.Empty;
        public string LoadoutSecondary { get; set; } = string.Empty;
        public string LoadoutShield { get; set; } = string.Empty;
        public float TimeLeft { get; set; }
        public bool Removed { get; set; }
    }

    /// <summary>Serialized temporary healing camp.</summary>
    public sealed class HealingZoneSave
    {
        public int Id { get; set; }
        public int OwnerId { get; set; }
        public float PosX { get; set; }
        public float PosY { get; set; }
        public float Radius { get; set; }
        public float TimeLeft { get; set; }
        public float HealPerSecond { get; set; }
    }

    /// <summary>Serialized visibility pulse.</summary>
    public sealed class PulseSave
    {
        public int OwnerId { get; set; }
        public float CenterX { get; set; }
        public float CenterY { get; set; }
        public float Radius { get; set; }
        public float ExpireTime { get; set; }
    }

    /// <summary>Serialized key/count pair used for dictionaries.</summary>
    public sealed class KeyCountSave
    {
        public string Key { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    /// <summary>Serialized mission runtime state.</summary>
    public sealed class MissionSave
    {
        public List<string> ObjectiveIds { get; set; } = new List<string>();
        public List<int> ObjectiveStates { get; set; } = new List<int>();
        public List<float> ObjectiveProgress { get; set; } = new List<float>();
        public List<bool> TriggerFired { get; set; } = new List<bool>();
        public bool Finished { get; set; }
        public bool Victory { get; set; }
        public string EndReasonKey { get; set; } = string.Empty;
    }
}
