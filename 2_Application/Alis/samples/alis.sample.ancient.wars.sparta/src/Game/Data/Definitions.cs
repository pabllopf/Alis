//  --------------------------------------------------------------------------
//  File:Definitions.cs
//  Alis: Guerras del Egeo — data definitions deserialized from Assets/Data/*.json
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Data-driven definition of a playable faction.</summary>
    public sealed class FactionDef
    {
        public string Id { get; set; } = string.Empty;
        public LocalizedText Name { get; set; } = new LocalizedText();
        public string Color { get; set; } = "#FFFFFF";
        public LocalizedText Motto { get; set; } = new LocalizedText();
        public LocalizedText Description { get; set; } = new LocalizedText();
    }

    /// <summary>Data-driven definition of a weapon or shield.</summary>
    public sealed class EquipmentDef
    {
        public string Id { get; set; } = string.Empty;
        public LocalizedText Name { get; set; } = new LocalizedText();
        public string Kind { get; set; } = "weapon"; // weapon | shield
        public LocalizedText Description { get; set; } = new LocalizedText();
        public float Damage { get; set; }
        public string DamageType { get; set; } = "pierce"; // slash | pierce | blunt
        public float Range { get; set; }
        public float Cooldown { get; set; } = 1f;
        public float VsBuilding { get; set; } = 0.4f;
        public bool Ranged { get; set; }
        public bool TwoHanded { get; set; }
        public int Value { get; set; }
        public float ArmorBonus { get; set; }
        public bool Initial { get; set; }
        public bool Hidden { get; set; }
        public string Tech { get; set; } = string.Empty;
        public int CostGold { get; set; }
        public int CostWood { get; set; }
        public float CraftSeconds { get; set; }

        /// <summary>True when this piece must be unlocked by research and crafted once at the workshop.</summary>
        public bool NeedsCrafting => !Initial && !string.IsNullOrEmpty(Tech);
    }

    /// <summary>Data-driven definition of a technology researched at the workshop.</summary>
    public sealed class TechDef
    {
        public string Id { get; set; } = string.Empty;
        public LocalizedText Name { get; set; } = new LocalizedText();
        public LocalizedText Description { get; set; } = new LocalizedText();
        public int CostGold { get; set; }
        public int CostWood { get; set; }
        public float Seconds { get; set; }
        public string Unlocks { get; set; } = string.Empty;
        public string Effect { get; set; } = string.Empty; // armorBonus | gatherMultiplier | damageMultiplier
        public float EffectValue { get; set; }
    }

    /// <summary>Data-driven definition of a building.</summary>
    public sealed class BuildingDef
    {
        public string Id { get; set; } = string.Empty;
        public LocalizedText Name { get; set; } = new LocalizedText();
        public string Faction { get; set; } = string.Empty;
        public LocalizedText Description { get; set; } = new LocalizedText();
        public int Wood { get; set; }
        public int Gold { get; set; }
        public float BuildSeconds { get; set; }
        public float Hp { get; set; }
        public int Width { get; set; } = 2;
        public int Height { get; set; } = 2;
        public float Armor { get; set; }
        public int WorkerSlots { get; set; }
        public bool IsDropoff { get; set; }
        public int StorageBonus { get; set; }
        public string StorageResource { get; set; } = "all"; // all | gold | wood | food | goldWood
        public int PopCapBonus { get; set; }
        public List<string> Trains { get; set; } = new List<string>();
        public string TrainingMode { get; set; } = "default"; // default | melee | ranged
        public bool Research { get; set; }
        public bool Buildable { get; set; }
        public int MaxCount { get; set; }
        public bool RequiresGoldNode { get; set; }
        public float Sight { get; set; }
        public float FoodPerWorkerSecond { get; set; }
        public float GoldPerWorkerSecond { get; set; }
        public string UpgradesTo { get; set; } = string.Empty;
        public int UpgradeCostGold { get; set; }
        public int UpgradeCostWood { get; set; }
        public float UpgradeSeconds { get; set; }
        public string RequiresBuilding { get; set; } = string.Empty;
        public float AuraRadius { get; set; }
        public float AuraDamageMultiplier { get; set; } = 1f;
    }

    /// <summary>Data-driven hero skill offered when a hero reaches a level.</summary>
    public sealed class HeroSkillDef
    {
        public string Id { get; set; } = string.Empty;
        public int Level { get; set; } = 2;
        public LocalizedText Name { get; set; } = new LocalizedText();
        public LocalizedText Description { get; set; } = new LocalizedText();
        public string Effect { get; set; } = string.Empty; // heroDamage | commandAura | maxHealth
        public float EffectValue { get; set; }
    }

    /// <summary>Data-driven definition of a unit.</summary>
    public sealed class UnitDef
    {
        public string Id { get; set; } = string.Empty;
        public LocalizedText Name { get; set; } = new LocalizedText();
        public string Faction { get; set; } = string.Empty;
        public string Class { get; set; } = "light"; // worker | light | medium | heavy | hero | support | siege
        public LocalizedText Description { get; set; } = new LocalizedText();
        public int Food { get; set; }
        public int Gold { get; set; }
        public int Wood { get; set; }
        public float TrainSeconds { get; set; }
        public float Hp { get; set; }
        public float Speed { get; set; }
        public float Armor { get; set; }
        public string ArmorType { get; set; } = "light"; // light | medium | heavy
        public float Sight { get; set; }
        public int Pop { get; set; } = 1;
        public float Upkeep { get; set; }
        public int CarryCapacity { get; set; }
        public float GatherRate { get; set; }
        public float BuildPower { get; set; }
        public string DefaultPrimaryWeapon { get; set; } = string.Empty;
        public string DefaultSecondaryWeapon { get; set; } = string.Empty;
        public string DefaultShield { get; set; } = string.Empty;
        public bool CanEquipWeapons { get; set; }
        public bool CanEquipShield { get; set; }
        public float Aura { get; set; }
        public float AuraDamageMultiplier { get; set; } = 1f;
        public bool IsHero { get; set; }
        public string AbilityId { get; set; } = string.Empty;
        public LocalizedText AbilityName { get; set; } = new LocalizedText();
        public float AbilityCooldown { get; set; }
        public float AbilityDuration { get; set; }
        public float AbilityRadius { get; set; }
        public float AbilityMultiplier { get; set; } = 1f;
        public string AbilityEffect { get; set; } = string.Empty; // heal | areaDamage | blindBurn | armorPoison | healSummon
        public float AbilityValue { get; set; }
        public string AbilityStatus { get; set; } = string.Empty;
        public float AbilityStatusValue { get; set; }
        public float AbilityStatusDuration { get; set; }
        public float AbilityRevealRadius { get; set; }
        public string AbilitySummon { get; set; } = string.Empty;
        public List<HeroSkillDef> HeroSkills { get; set; } = new List<HeroSkillDef>();
        public string Sprite { get; set; } = string.Empty;

        /// <summary>True for workers that gather resources and construct buildings.</summary>
        public bool IsWorker => Class == "worker";

        /// <summary>True for units that can receive attack orders and stances.</summary>
        public bool IsMilitary => Class != "worker";
    }

    /// <summary>Raw mission map descriptor.</summary>
    public sealed class MapDef
    {
        public int Width { get; set; }
        public int Height { get; set; }
        public int TileSize { get; set; } = 32;
        public int ChunkSize { get; set; } = 8;
        public List<string> Tiles { get; set; } = new List<string>();
    }

    /// <summary>Raw resource node descriptor.</summary>
    public sealed class NodeDef
    {
        public string Kind { get; set; } = "wood"; // wood | gold
        public int Col { get; set; }
        public int Row { get; set; }
        public int Amount { get; set; }
    }

    /// <summary>Raw player descriptor.</summary>
    public sealed class PlayerDef
    {
        public int Id { get; set; }
        public LocalizedText Name { get; set; } = new LocalizedText();
        public string Faction { get; set; } = string.Empty;
        public bool Human { get; set; }
        public int Gold { get; set; }
        public int Wood { get; set; }
        public int Food { get; set; }
    }

    /// <summary>Raw initial building descriptor.</summary>
    public sealed class StartBuildingDef
    {
        public string Def { get; set; } = string.Empty;
        public int Owner { get; set; }
        public int Col { get; set; }
        public int Row { get; set; }
    }

    /// <summary>Raw initial unit descriptor.</summary>
    public sealed class StartUnitDef
    {
        public string Def { get; set; } = string.Empty;
        public int Owner { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
    }

    /// <summary>Reward granted when a secondary objective is completed.</summary>
    public sealed class RewardDef
    {
        public int Gold { get; set; }
        public int Wood { get; set; }
        public int Food { get; set; }
    }

    /// <summary>Raw mission objective descriptor.</summary>
    public sealed class ObjectiveDef
    {
        public string Id { get; set; } = string.Empty;
        public bool Primary { get; set; }
        public string Kind { get; set; } = string.Empty; // DestroyAll | CollectResource | ProtectBuilding | KillHero | SurviveTime | Escort | CaptureArea
        public string Building { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public int Owner { get; set; }
        public int Col { get; set; }
        public int Row { get; set; }
        public float Radius { get; set; }
        public string Resource { get; set; } = string.Empty;
        public float Amount { get; set; }
        public bool Sequential { get; set; }
        public LocalizedText Text { get; set; } = new LocalizedText();
        public RewardDef Reward { get; set; }
    }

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
    }
}
