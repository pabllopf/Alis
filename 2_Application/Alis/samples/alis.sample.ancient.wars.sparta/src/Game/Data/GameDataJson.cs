//  --------------------------------------------------------------------------
//  File:GameDataJson.cs
//  Alis: Aegean Wars — AOT-safe JSON parsing for rules and missions
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using Alis.Core.Aspect.Data.Json;
using Alis.Sample.Ancient.Wars.Sparta.Game.Core;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>
    ///     Parses the JSON data definitions with <see cref="JsonDocument" /> instead of the
    ///     reflection-based serializer. Missing properties keep the default values declared by the POCOs.
    /// </summary>
    internal static class GameDataJson
    {
        /// <summary>Parses a game database document.</summary>
        /// <param name="json">Database JSON text.</param>
        /// <returns>The parsed database, or an empty database for a null document.</returns>
        internal static GameDatabase DatabaseFromJson(string json)
        {
            using JsonDocument document = JsonDocument.Parse(json, JsonRead.DocumentOptions);
            JsonElement root = document.RootElement;
            GameDatabase database = new GameDatabase();
            if (root.ValueKind != JsonValueKind.Object)
            {
                return database;
            }

            database.Factions = ParseList(root, "factions", ParseFaction);
            database.Equipment = ParseList(root, "equipment", ParseEquipment);
            database.Techs = ParseList(root, "techs", ParseTech);
            database.Buildings = ParseList(root, "buildings", ParseBuilding);
            database.Units = ParseList(root, "units", ParseUnit);
            return database;
        }

        /// <summary>Parses a mission definition document.</summary>
        /// <param name="json">Mission JSON text.</param>
        /// <returns>The parsed mission, or null when the root is not an object.</returns>
        internal static MissionDef MissionFromJson(string json)
        {
            using JsonDocument document = JsonDocument.Parse(json, JsonRead.DocumentOptions);
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            MissionDef mission = new MissionDef();
            mission.Id = JsonRead.StringValue(root, "id", mission.Id);
            mission.Name = JsonRead.LocalizedValue(root, "name");
            mission.Briefing = JsonRead.LocalizedValue(root, "briefing");
            if (JsonRead.TryGetObject(root, "map", out JsonElement map))
            {
                mission.Map = ParseMap(map);
            }

            mission.Nodes = ParseList(root, "nodes", ParseNode);
            mission.Players = ParseList(root, "players", ParsePlayer);
            mission.InitialBuildings = ParseList(root, "initialBuildings", ParseStartBuilding);
            mission.InitialUnits = ParseList(root, "initialUnits", ParseStartUnit);
            mission.Objectives = ParseList(root, "objectives", ParseObjective);
            mission.DefeatOnHeroDeath = JsonRead.BoolValue(root, "defeatOnHeroDeath", mission.DefeatOnHeroDeath);
            mission.Triggers = ParseList(root, "triggers", ParseTrigger);
            mission.Weather = JsonRead.StringValue(root, "weather", mission.Weather);
            mission.WindX = JsonRead.FloatValue(root, "windX", mission.WindX);
            mission.WindY = JsonRead.FloatValue(root, "windY", mission.WindY);
            if (JsonRead.TryGetObject(root, "ai", out JsonElement ai))
            {
                mission.Ai = ParseAi(ai);
            }

            mission.Ais = ParseList(root, "ais", ParseAi);
            return mission;
        }

        /// <summary>
        /// Parses the list using the specified parent
        /// </summary>
        /// <typeparam name="T">The </typeparam>
        /// <param name="parent">The parent</param>
        /// <param name="name">The name</param>
        /// <param name="parser">The parser</param>
        /// <returns>The result</returns>
        private static List<T> ParseList<T>(JsonElement parent, string name, System.Func<JsonElement, T> parser)
        {
            List<T> result = new List<T>();
            if (!JsonRead.TryGet(parent, name, out JsonElement array) || array.ValueKind != JsonValueKind.Array)
            {
                return result;
            }

            foreach (JsonElement item in array.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.Object)
                {
                    result.Add(parser(item));
                }
            }

            return result;
        }

        /// <summary>
        /// Parses the faction using the specified element
        /// </summary>
        /// <param name="element">The element</param>
        /// <returns>The def</returns>
        private static FactionDef ParseFaction(JsonElement element)
        {
            FactionDef def = new FactionDef();
            def.Id = JsonRead.StringValue(element, "id", def.Id);
            def.Name = JsonRead.LocalizedValue(element, "name");
            def.Color = JsonRead.StringValue(element, "color", def.Color);
            def.Motto = JsonRead.LocalizedValue(element, "motto");
            def.Description = JsonRead.LocalizedValue(element, "description");
            def.GatherBonus = JsonRead.FloatValue(element, "gatherBonus", def.GatherBonus);
            def.BuildSpeedBonus = JsonRead.FloatValue(element, "buildSpeedBonus", def.BuildSpeedBonus);
            return def;
        }

        /// <summary>
        /// Parses the equipment using the specified element
        /// </summary>
        /// <param name="element">The element</param>
        /// <returns>The def</returns>
        private static EquipmentDef ParseEquipment(JsonElement element)
        {
            EquipmentDef def = new EquipmentDef();
            def.Id = JsonRead.StringValue(element, "id", def.Id);
            def.Name = JsonRead.LocalizedValue(element, "name");
            def.Kind = JsonRead.StringValue(element, "kind", def.Kind);
            def.Description = JsonRead.LocalizedValue(element, "description");
            def.Damage = JsonRead.FloatValue(element, "damage", def.Damage);
            def.DamageType = JsonRead.StringValue(element, "damageType", def.DamageType);
            def.Range = JsonRead.FloatValue(element, "range", def.Range);
            def.Cooldown = JsonRead.FloatValue(element, "cooldown", def.Cooldown);
            def.VsBuilding = JsonRead.FloatValue(element, "vsBuilding", def.VsBuilding);
            def.Ranged = JsonRead.BoolValue(element, "ranged", def.Ranged);
            def.TwoHanded = JsonRead.BoolValue(element, "twoHanded", def.TwoHanded);
            def.Value = JsonRead.IntValue(element, "value", def.Value);
            def.ArmorBonus = JsonRead.FloatValue(element, "armorBonus", def.ArmorBonus);
            def.Initial = JsonRead.BoolValue(element, "initial", def.Initial);
            def.Hidden = JsonRead.BoolValue(element, "hidden", def.Hidden);
            def.Tech = JsonRead.StringValue(element, "tech", def.Tech);
            def.CostGold = JsonRead.IntValue(element, "costGold", def.CostGold);
            def.CostWood = JsonRead.IntValue(element, "costWood", def.CostWood);
            def.CraftSeconds = JsonRead.FloatValue(element, "craftSeconds", def.CraftSeconds);
            def.Family = JsonRead.StringValue(element, "family", def.Family);
            return def;
        }

        /// <summary>
        /// Parses the tech using the specified element
        /// </summary>
        /// <param name="element">The element</param>
        /// <returns>The def</returns>
        private static TechDef ParseTech(JsonElement element)
        {
            TechDef def = new TechDef();
            def.Id = JsonRead.StringValue(element, "id", def.Id);
            def.Name = JsonRead.LocalizedValue(element, "name");
            def.Description = JsonRead.LocalizedValue(element, "description");
            def.CostGold = JsonRead.IntValue(element, "costGold", def.CostGold);
            def.CostWood = JsonRead.IntValue(element, "costWood", def.CostWood);
            def.Seconds = JsonRead.FloatValue(element, "seconds", def.Seconds);
            def.Unlocks = JsonRead.StringValue(element, "unlocks", def.Unlocks);
            def.Effect = JsonRead.StringValue(element, "effect", def.Effect);
            def.EffectValue = JsonRead.FloatValue(element, "effectValue", def.EffectValue);
            def.Faction = JsonRead.StringValue(element, "faction", def.Faction);
            def.RequiresTech = JsonRead.StringValue(element, "requiresTech", def.RequiresTech);
            return def;
        }

        /// <summary>
        /// Parses the building using the specified element
        /// </summary>
        /// <param name="element">The element</param>
        /// <returns>The def</returns>
        private static BuildingDef ParseBuilding(JsonElement element)
        {
            BuildingDef def = new BuildingDef();
            def.Id = JsonRead.StringValue(element, "id", def.Id);
            def.Name = JsonRead.LocalizedValue(element, "name");
            def.Faction = JsonRead.StringValue(element, "faction", def.Faction);
            def.Description = JsonRead.LocalizedValue(element, "description");
            def.Wood = JsonRead.IntValue(element, "wood", def.Wood);
            def.Gold = JsonRead.IntValue(element, "gold", def.Gold);
            def.BuildSeconds = JsonRead.FloatValue(element, "buildSeconds", def.BuildSeconds);
            def.Hp = JsonRead.FloatValue(element, "hp", def.Hp);
            def.Width = JsonRead.IntValue(element, "width", def.Width);
            def.Height = JsonRead.IntValue(element, "height", def.Height);
            def.Armor = JsonRead.FloatValue(element, "armor", def.Armor);
            def.WorkerSlots = JsonRead.IntValue(element, "workerSlots", def.WorkerSlots);
            def.IsDropoff = JsonRead.BoolValue(element, "isDropoff", def.IsDropoff);
            def.StorageBonus = JsonRead.IntValue(element, "storageBonus", def.StorageBonus);
            def.StorageResource = JsonRead.StringValue(element, "storageResource", def.StorageResource);
            def.PopCapBonus = JsonRead.IntValue(element, "popCapBonus", def.PopCapBonus);
            def.Trains = JsonRead.StringList(element, "trains");
            def.TrainingMode = JsonRead.StringValue(element, "trainingMode", def.TrainingMode);
            def.Research = JsonRead.BoolValue(element, "research", def.Research);
            def.Buildable = JsonRead.BoolValue(element, "buildable", def.Buildable);
            def.MaxCount = JsonRead.IntValue(element, "maxCount", def.MaxCount);
            def.RequiresGoldNode = JsonRead.BoolValue(element, "requiresGoldNode", def.RequiresGoldNode);
            def.Sight = JsonRead.FloatValue(element, "sight", def.Sight);
            def.FoodPerWorkerSecond = JsonRead.FloatValue(element, "foodPerWorkerSecond", def.FoodPerWorkerSecond);
            def.GoldPerWorkerSecond = JsonRead.FloatValue(element, "goldPerWorkerSecond", def.GoldPerWorkerSecond);
            def.UpgradesTo = JsonRead.StringValue(element, "upgradesTo", def.UpgradesTo);
            def.UpgradeCostGold = JsonRead.IntValue(element, "upgradeCostGold", def.UpgradeCostGold);
            def.UpgradeCostWood = JsonRead.IntValue(element, "upgradeCostWood", def.UpgradeCostWood);
            def.UpgradeSeconds = JsonRead.FloatValue(element, "upgradeSeconds", def.UpgradeSeconds);
            def.RequiresBuilding = JsonRead.StringValue(element, "requiresBuilding", def.RequiresBuilding);
            def.AuraRadius = JsonRead.FloatValue(element, "auraRadius", def.AuraRadius);
            def.AuraDamageMultiplier = JsonRead.FloatValue(element, "auraDamageMultiplier", def.AuraDamageMultiplier);
            def.AuraEnemySlow = JsonRead.FloatValue(element, "auraEnemySlow", def.AuraEnemySlow);
            def.AuraHealPerSecond = JsonRead.FloatValue(element, "auraHealPerSecond", def.AuraHealPerSecond);
            def.IsWall = JsonRead.BoolValue(element, "isWall", def.IsWall);
            def.IsGate = JsonRead.BoolValue(element, "isGate", def.IsGate);
            def.IsTower = JsonRead.BoolValue(element, "isTower", def.IsTower);
            def.GarrisonCapacity = JsonRead.IntValue(element, "garrisonCapacity", def.GarrisonCapacity);
            def.TowerRange = JsonRead.FloatValue(element, "towerRange", def.TowerRange);
            def.TowerDamage = JsonRead.FloatValue(element, "towerDamage", def.TowerDamage);
            def.TowerCooldown = JsonRead.FloatValue(element, "towerCooldown", def.TowerCooldown);
            def.IsTrap = JsonRead.BoolValue(element, "isTrap", def.IsTrap);
            def.TrapDamage = JsonRead.FloatValue(element, "trapDamage", def.TrapDamage);
            def.TrapRadius = JsonRead.FloatValue(element, "trapRadius", def.TrapRadius);
            def.FireVulnerable = JsonRead.BoolValue(element, "fireVulnerable", def.FireVulnerable);
            def.RequiresCoast = JsonRead.BoolValue(element, "requiresCoast", def.RequiresCoast);
            def.BuildsShipsOnCoast = JsonRead.BoolValue(element, "buildsShipsOnCoast", def.BuildsShipsOnCoast);
            def.RequiresTech = JsonRead.StringValue(element, "requiresTech", def.RequiresTech);
            return def;
        }

        /// <summary>
        /// Parses the unit using the specified element
        /// </summary>
        /// <param name="element">The element</param>
        /// <returns>The def</returns>
        private static UnitDef ParseUnit(JsonElement element)
        {
            UnitDef def = new UnitDef();
            def.Id = JsonRead.StringValue(element, "id", def.Id);
            def.Name = JsonRead.LocalizedValue(element, "name");
            def.Faction = JsonRead.StringValue(element, "faction", def.Faction);
            def.Class = JsonRead.StringValue(element, "class", def.Class);
            def.Description = JsonRead.LocalizedValue(element, "description");
            def.Food = JsonRead.IntValue(element, "food", def.Food);
            def.Gold = JsonRead.IntValue(element, "gold", def.Gold);
            def.Wood = JsonRead.IntValue(element, "wood", def.Wood);
            def.TrainSeconds = JsonRead.FloatValue(element, "trainSeconds", def.TrainSeconds);
            def.Hp = JsonRead.FloatValue(element, "hp", def.Hp);
            def.Speed = JsonRead.FloatValue(element, "speed", def.Speed);
            def.Armor = JsonRead.FloatValue(element, "armor", def.Armor);
            def.ArmorType = JsonRead.StringValue(element, "armorType", def.ArmorType);
            def.Sight = JsonRead.FloatValue(element, "sight", def.Sight);
            def.Pop = JsonRead.IntValue(element, "pop", def.Pop);
            def.Upkeep = JsonRead.FloatValue(element, "upkeep", def.Upkeep);
            def.CarryCapacity = JsonRead.IntValue(element, "carryCapacity", def.CarryCapacity);
            def.GatherRate = JsonRead.FloatValue(element, "gatherRate", def.GatherRate);
            def.BuildPower = JsonRead.FloatValue(element, "buildPower", def.BuildPower);
            def.DefaultPrimaryWeapon = JsonRead.StringValue(element, "defaultPrimaryWeapon", def.DefaultPrimaryWeapon);
            def.DefaultSecondaryWeapon = JsonRead.StringValue(element, "defaultSecondaryWeapon", def.DefaultSecondaryWeapon);
            def.DefaultShield = JsonRead.StringValue(element, "defaultShield", def.DefaultShield);
            def.CanEquipWeapons = JsonRead.BoolValue(element, "canEquipWeapons", def.CanEquipWeapons);
            def.CanEquipShield = JsonRead.BoolValue(element, "canEquipShield", def.CanEquipShield);
            def.Aura = JsonRead.FloatValue(element, "aura", def.Aura);
            def.AuraDamageMultiplier = JsonRead.FloatValue(element, "auraDamageMultiplier", def.AuraDamageMultiplier);
            def.IsHero = JsonRead.BoolValue(element, "isHero", def.IsHero);
            def.AbilityId = JsonRead.StringValue(element, "abilityId", def.AbilityId);
            def.AbilityName = JsonRead.LocalizedValue(element, "abilityName");
            def.AbilityCooldown = JsonRead.FloatValue(element, "abilityCooldown", def.AbilityCooldown);
            def.AbilityDuration = JsonRead.FloatValue(element, "abilityDuration", def.AbilityDuration);
            def.AbilityRadius = JsonRead.FloatValue(element, "abilityRadius", def.AbilityRadius);
            def.AbilityMultiplier = JsonRead.FloatValue(element, "abilityMultiplier", def.AbilityMultiplier);
            def.AbilityEffect = JsonRead.StringValue(element, "abilityEffect", def.AbilityEffect);
            def.AbilityValue = JsonRead.FloatValue(element, "abilityValue", def.AbilityValue);
            def.AbilityStatus = JsonRead.StringValue(element, "abilityStatus", def.AbilityStatus);
            def.AbilityStatusValue = JsonRead.FloatValue(element, "abilityStatusValue", def.AbilityStatusValue);
            def.AbilityStatusDuration = JsonRead.FloatValue(element, "abilityStatusDuration", def.AbilityStatusDuration);
            def.AbilityRevealRadius = JsonRead.FloatValue(element, "abilityRevealRadius", def.AbilityRevealRadius);
            def.AbilitySummon = JsonRead.StringValue(element, "abilitySummon", def.AbilitySummon);
            def.HeroSkills = ParseList(element, "heroSkills", ParseHeroSkill);
            def.Sprite = JsonRead.StringValue(element, "sprite", def.Sprite);
            def.CrewRequired = JsonRead.IntValue(element, "crewRequired", def.CrewRequired);
            def.TransportCapacity = JsonRead.IntValue(element, "transportCapacity", def.TransportCapacity);
            def.IsNaval = JsonRead.BoolValue(element, "isNaval", def.IsNaval);
            def.IsStationary = JsonRead.BoolValue(element, "isStationary", def.IsStationary);
            def.IsAnimal = JsonRead.BoolValue(element, "isAnimal", def.IsAnimal);
            def.WoodPerShot = JsonRead.IntValue(element, "woodPerShot", def.WoodPerShot);
            def.ChargeDamage = JsonRead.FloatValue(element, "chargeDamage", def.ChargeDamage);
            def.SplashDamage = JsonRead.FloatValue(element, "splashDamage", def.SplashDamage);
            def.SplashRadius = JsonRead.FloatValue(element, "splashRadius", def.SplashRadius);
            def.DeathSplashDamage = JsonRead.FloatValue(element, "deathSplashDamage", def.DeathSplashDamage);
            def.DeathSplashRadius = JsonRead.FloatValue(element, "deathSplashRadius", def.DeathSplashRadius);
            def.CanCrossWalls = JsonRead.BoolValue(element, "canCrossWalls", def.CanCrossWalls);
            def.Captureable = JsonRead.BoolValue(element, "captureable", def.Captureable);
            def.GuardAuraRadius = JsonRead.FloatValue(element, "guardAuraRadius", def.GuardAuraRadius);
            def.GuardAuraArmorBonus = JsonRead.FloatValue(element, "guardAuraArmorBonus", def.GuardAuraArmorBonus);
            def.AbilityZoneRadius = JsonRead.FloatValue(element, "abilityZoneRadius", def.AbilityZoneRadius);
            def.AbilityZoneDuration = JsonRead.FloatValue(element, "abilityZoneDuration", def.AbilityZoneDuration);
            def.AbilityZoneHealPerSecond = JsonRead.FloatValue(element, "abilityZoneHealPerSecond", def.AbilityZoneHealPerSecond);
            return def;
        }

        /// <summary>
        /// Parses the hero skill using the specified element
        /// </summary>
        /// <param name="element">The element</param>
        /// <returns>The def</returns>
        private static HeroSkillDef ParseHeroSkill(JsonElement element)
        {
            HeroSkillDef def = new HeroSkillDef();
            def.Id = JsonRead.StringValue(element, "id", def.Id);
            def.Level = JsonRead.IntValue(element, "level", def.Level);
            def.Name = JsonRead.LocalizedValue(element, "name");
            def.Description = JsonRead.LocalizedValue(element, "description");
            def.Effect = JsonRead.StringValue(element, "effect", def.Effect);
            def.EffectValue = JsonRead.FloatValue(element, "effectValue", def.EffectValue);
            return def;
        }

        /// <summary>
        /// Parses the map using the specified element
        /// </summary>
        /// <param name="element">The element</param>
        /// <returns>The def</returns>
        private static MapDef ParseMap(JsonElement element)
        {
            MapDef def = new MapDef();
            def.Width = JsonRead.IntValue(element, "width", def.Width);
            def.Height = JsonRead.IntValue(element, "height", def.Height);
            def.TileSize = JsonRead.IntValue(element, "tileSize", def.TileSize);
            def.ChunkSize = JsonRead.IntValue(element, "chunkSize", def.ChunkSize);
            def.MapId = JsonRead.StringValue(element, "mapId", def.MapId);
            def.Tiles = JsonRead.StringList(element, "tiles");
            return def;
        }

        /// <summary>
        /// Parses the node using the specified element
        /// </summary>
        /// <param name="element">The element</param>
        /// <returns>The def</returns>
        private static NodeDef ParseNode(JsonElement element)
        {
            NodeDef def = new NodeDef();
            def.Kind = JsonRead.StringValue(element, "kind", def.Kind);
            def.Col = JsonRead.IntValue(element, "col", def.Col);
            def.Row = JsonRead.IntValue(element, "row", def.Row);
            def.Amount = JsonRead.IntValue(element, "amount", def.Amount);
            return def;
        }

        /// <summary>
        /// Parses the player using the specified element
        /// </summary>
        /// <param name="element">The element</param>
        /// <returns>The def</returns>
        private static PlayerDef ParsePlayer(JsonElement element)
        {
            PlayerDef def = new PlayerDef();
            def.Id = JsonRead.IntValue(element, "id", def.Id);
            def.Name = JsonRead.LocalizedValue(element, "name");
            def.Faction = JsonRead.StringValue(element, "faction", def.Faction);
            def.Human = JsonRead.BoolValue(element, "human", def.Human);
            def.Team = JsonRead.IntValue(element, "team", def.Team);
            def.Gold = JsonRead.IntValue(element, "gold", def.Gold);
            def.Wood = JsonRead.IntValue(element, "wood", def.Wood);
            def.Food = JsonRead.IntValue(element, "food", def.Food);
            return def;
        }

        /// <summary>
        /// Parses the start building using the specified element
        /// </summary>
        /// <param name="element">The element</param>
        /// <returns>The def</returns>
        private static StartBuildingDef ParseStartBuilding(JsonElement element)
        {
            StartBuildingDef def = new StartBuildingDef();
            def.Def = JsonRead.StringValue(element, "def", def.Def);
            def.Owner = JsonRead.IntValue(element, "owner", def.Owner);
            def.Col = JsonRead.IntValue(element, "col", def.Col);
            def.Row = JsonRead.IntValue(element, "row", def.Row);
            return def;
        }

        /// <summary>
        /// Parses the start unit using the specified element
        /// </summary>
        /// <param name="element">The element</param>
        /// <returns>The def</returns>
        private static StartUnitDef ParseStartUnit(JsonElement element)
        {
            StartUnitDef def = new StartUnitDef();
            def.Def = JsonRead.StringValue(element, "def", def.Def);
            def.Owner = JsonRead.IntValue(element, "owner", def.Owner);
            def.X = JsonRead.FloatValue(element, "x", def.X);
            def.Y = JsonRead.FloatValue(element, "y", def.Y);
            def.CarrierIndex = JsonRead.IntValue(element, "carrierIndex", def.CarrierIndex);
            def.AsCrew = JsonRead.BoolValue(element, "asCrew", def.AsCrew);
            return def;
        }

        /// <summary>
        /// Parses the objective using the specified element
        /// </summary>
        /// <param name="element">The element</param>
        /// <returns>The def</returns>
        private static ObjectiveDef ParseObjective(JsonElement element)
        {
            ObjectiveDef def = new ObjectiveDef();
            def.Id = JsonRead.StringValue(element, "id", def.Id);
            def.Primary = JsonRead.BoolValue(element, "primary", def.Primary);
            def.Kind = JsonRead.StringValue(element, "kind", def.Kind);
            def.Building = JsonRead.StringValue(element, "building", def.Building);
            def.Unit = JsonRead.StringValue(element, "unit", def.Unit);
            def.Owner = JsonRead.IntValue(element, "owner", def.Owner);
            def.Col = JsonRead.IntValue(element, "col", def.Col);
            def.Row = JsonRead.IntValue(element, "row", def.Row);
            def.Radius = JsonRead.FloatValue(element, "radius", def.Radius);
            def.Resource = JsonRead.StringValue(element, "resource", def.Resource);
            def.Amount = JsonRead.FloatValue(element, "amount", def.Amount);
            def.Sequential = JsonRead.BoolValue(element, "sequential", def.Sequential);
            def.Text = JsonRead.LocalizedValue(element, "text");
            def.Reward = ReadOptional(element, "reward", ParseReward);
            return def;
        }

        /// <summary>
        /// Parses the trigger using the specified element
        /// </summary>
        /// <param name="element">The element</param>
        /// <returns>The def</returns>
        private static TriggerDef ParseTrigger(JsonElement element)
        {
            TriggerDef def = new TriggerDef();
            def.Id = JsonRead.StringValue(element, "id", def.Id);
            def.Once = JsonRead.BoolValue(element, "once", def.Once);
            def.Condition = JsonRead.StringValue(element, "condition", def.Condition);
            def.Time = JsonRead.FloatValue(element, "time", def.Time);
            def.Owner = JsonRead.IntValue(element, "owner", def.Owner);
            def.DefId = JsonRead.StringValue(element, "defId", def.DefId);
            def.Col = JsonRead.IntValue(element, "col", def.Col);
            def.Row = JsonRead.IntValue(element, "row", def.Row);
            def.Radius = JsonRead.FloatValue(element, "radius", def.Radius);
            def.ObjectiveId = JsonRead.StringValue(element, "objectiveId", def.ObjectiveId);
            def.State = JsonRead.StringValue(element, "state", def.State);
            def.Count = JsonRead.IntValue(element, "count", def.Count);
            def.Action = JsonRead.StringValue(element, "action", def.Action);
            def.Units = JsonRead.StringList(element, "units");
            def.SpawnOwner = JsonRead.IntValue(element, "spawnOwner", def.SpawnOwner);
            def.SpawnX = JsonRead.FloatValue(element, "spawnX", def.SpawnX);
            def.SpawnY = JsonRead.FloatValue(element, "spawnY", def.SpawnY);
            def.Message = JsonRead.LocalizedValue(element, "message");
            def.Reward = ReadOptional(element, "reward", ParseReward);
            def.Objective = ReadOptional(element, "objective", ParseObjective);
            def.Victory = JsonRead.BoolValue(element, "victory", def.Victory);
            def.ReasonKey = JsonRead.StringValue(element, "reasonKey", def.ReasonKey);
            return def;
        }

        /// <summary>
        /// Parses the reward using the specified element
        /// </summary>
        /// <param name="element">The element</param>
        /// <returns>The def</returns>
        private static RewardDef ParseReward(JsonElement element)
        {
            RewardDef def = new RewardDef();
            def.Gold = JsonRead.IntValue(element, "gold", def.Gold);
            def.Wood = JsonRead.IntValue(element, "wood", def.Wood);
            def.Food = JsonRead.IntValue(element, "food", def.Food);
            return def;
        }

        /// <summary>
        /// Parses the ai using the specified element
        /// </summary>
        /// <param name="element">The element</param>
        /// <returns>The def</returns>
        private static AiConfig ParseAi(JsonElement element)
        {
            AiConfig def = new AiConfig();
            def.Owner = JsonRead.IntValue(element, "owner", def.Owner);
            def.IncomePerSecond.Clear();
            if (JsonRead.TryGet(element, "incomePerSecond", out JsonElement income) && income.ValueKind == JsonValueKind.Object)
            {
                foreach (JsonProperty pair in income.EnumerateObject())
                {
                    if (pair.Value.ValueKind == JsonValueKind.Number)
                    {
                        def.IncomePerSecond[pair.Name] = (float) pair.Value.GetDouble();
                    }
                }
            }

            def.Barracks = JsonRead.StringValue(element, "barracks", def.Barracks);
            def.Composition = JsonRead.StringList(element, "composition");
            def.MaxUnits = JsonRead.IntValue(element, "maxUnits", def.MaxUnits);
            def.Garrison = JsonRead.IntValue(element, "garrison", def.Garrison);
            def.WaveFirstSeconds = JsonRead.FloatValue(element, "waveFirstSeconds", def.WaveFirstSeconds);
            def.WaveIntervalSeconds = JsonRead.FloatValue(element, "waveIntervalSeconds", def.WaveIntervalSeconds);
            def.WaveBaseSize = JsonRead.IntValue(element, "waveBaseSize", def.WaveBaseSize);
            def.WaveSizeGrowth = JsonRead.IntValue(element, "waveSizeGrowth", def.WaveSizeGrowth);
            def.RallyX = JsonRead.FloatValue(element, "rallyX", def.RallyX);
            def.RallyY = JsonRead.FloatValue(element, "rallyY", def.RallyY);
            def.Difficulty = JsonRead.StringValue(element, "difficulty", def.Difficulty);
            def.EconomicMode = JsonRead.BoolValue(element, "economicMode", def.EconomicMode);
            def.SupportBuilding = JsonRead.StringValue(element, "supportBuilding", def.SupportBuilding);
            def.SupportUnits = JsonRead.StringList(element, "supportUnits");
            def.SiegeBuilding = JsonRead.StringValue(element, "siegeBuilding", def.SiegeBuilding);
            def.SiegeUnits = JsonRead.StringList(element, "siegeUnits");
            return def;
        }

        /// <summary>
        /// Reads the optional using the specified element
        /// </summary>
        /// <typeparam name="T">The </typeparam>
        /// <param name="element">The element</param>
        /// <param name="name">The name</param>
        /// <param name="parser">The parser</param>
        /// <returns>The</returns>
        private static T ReadOptional<T>(JsonElement element, string name, System.Func<JsonElement, T> parser) where T : class
        {
            if (!JsonRead.TryGet(element, name, out JsonElement value) || value.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            return parser(value);
        }
    }
}
