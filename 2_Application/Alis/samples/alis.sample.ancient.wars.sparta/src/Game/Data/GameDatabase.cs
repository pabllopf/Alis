//  --------------------------------------------------------------------------
//  File:GameDatabase.cs
//  Alis: Aegean Wars — loads, indexes and validates the data-driven game rules
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Alis.Core.Aspect.Memory;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>
    ///     Immutable-in-practice catalogue of every faction, building, unit, equipment and technology
    ///     plus fast lookups by id. Data comes from the JSON files embedded in the sample assembly.
    /// </summary>
    public sealed class GameDatabase
    {
        /// <summary>
        /// Gets or sets the value of the factions
        /// </summary>
        public List<FactionDef> Factions { get; set; } = new List<FactionDef>();
        /// <summary>
        /// Gets or sets the value of the equipment
        /// </summary>
        public List<EquipmentDef> Equipment { get; set; } = new List<EquipmentDef>();
        /// <summary>
        /// Gets or sets the value of the techs
        /// </summary>
        public List<TechDef> Techs { get; set; } = new List<TechDef>();
        /// <summary>
        /// Gets or sets the value of the buildings
        /// </summary>
        public List<BuildingDef> Buildings { get; set; } = new List<BuildingDef>();
        /// <summary>
        /// Gets or sets the value of the units
        /// </summary>
        public List<UnitDef> Units { get; set; } = new List<UnitDef>();

        /// <summary>
        /// The faction def
        /// </summary>
        private readonly Dictionary<string, FactionDef> _factions = new Dictionary<string, FactionDef>();
        /// <summary>
        /// The equipment def
        /// </summary>
        private readonly Dictionary<string, EquipmentDef> _equipment = new Dictionary<string, EquipmentDef>();
        /// <summary>
        /// The tech def
        /// </summary>
        private readonly Dictionary<string, TechDef> _techs = new Dictionary<string, TechDef>();
        /// <summary>
        /// The building def
        /// </summary>
        private readonly Dictionary<string, BuildingDef> _buildings = new Dictionary<string, BuildingDef>();
        /// <summary>
        /// The unit def
        /// </summary>
        private readonly Dictionary<string, UnitDef> _units = new Dictionary<string, UnitDef>();

        /// <summary>Loads the default database embedded in the sample assembly.</summary>
        /// <returns>A validated database.</returns>
        public static GameDatabase LoadDefault()
        {
            string json = ReadEmbeddedResource("gamedata.json");
            GameDatabase database = FromJson(json);
            database.EnsureValid();
            return database;
        }

        /// <summary>Loads the default mission embedded in the sample assembly.</summary>
        /// <returns>The mission definition.</returns>
        public static MissionDef LoadDefaultMission() => LoadMission("thermopylae");

        /// <summary>Loads a mission by catalog id (thermopylae, persia or egypt).</summary>
        /// <param name="missionId">Mission id from <see cref="Alis.Sample.Ancient.Wars.Sparta.Game.Missions.MissionCatalog" />.</param>
        /// <returns>The mission definition.</returns>
        public static MissionDef LoadMission(string missionId)
        {
            Missions.MissionInfo info = Missions.MissionCatalog.FindTemplate(missionId);
            string file = info != null && !string.IsNullOrEmpty(info.File) ? info.File : "mission_thermopylae.json";
            return MissionFromJson(ReadEmbeddedResource(file));
        }

        /// <summary>Parses a mission definition from JSON.</summary>
        /// <param name="json">The mission JSON document.</param>
        /// <returns>The parsed mission.</returns>
        public static MissionDef MissionFromJson(string json)
        {
            MissionDef mission = GameDataJson.MissionFromJson(json);
            if (mission == null)
            {
                throw new GameDataException("The mission definition is invalid.");
            }

            return mission;
        }

        /// <summary>Parses a game database from JSON.</summary>
        /// <param name="json">The database JSON document.</param>
        /// <returns>The parsed database (not yet validated).</returns>
        public static GameDatabase FromJson(string json)
        {
            return GameDataJson.DatabaseFromJson(json);
        }

        /// <summary>Rebuilds the lookup dictionaries and throws if any validation error exists.</summary>
        public void EnsureValid()
        {
            List<string> errors = Validate();
            if (errors.Count > 0)
            {
                throw new GameDataException("Invalid game data:" + Environment.NewLine + string.Join(Environment.NewLine, errors));
            }
        }

        /// <summary>Rebuilds the lookup tables and returns every validation problem found.</summary>
        /// <returns>An empty list when the database is consistent.</returns>
        public List<string> Validate()
        {
            List<string> errors = new List<string>();
            _factions.Clear();
            _equipment.Clear();
            _techs.Clear();
            _buildings.Clear();
            _units.Clear();

            foreach (FactionDef faction in Factions ?? new List<FactionDef>())
            {
                if (string.IsNullOrWhiteSpace(faction.Id)) errors.Add("Faction without id.");
                else if (!_factions.TryAdd(faction.Id, faction)) errors.Add($"Duplicate faction: {faction.Id}.");
                else CheckLocalized(errors, $"Faction {faction.Id} name", faction.Name);
                if (faction.GatherBonus < 0f || faction.BuildSpeedBonus < 0f)
                    errors.Add($"Faction {faction.Id}: negative passive bonus.");
            }

            foreach (EquipmentDef item in Equipment ?? new List<EquipmentDef>())
            {
                if (string.IsNullOrWhiteSpace(item.Id)) { errors.Add("Equipment without id."); continue; }
                if (!_equipment.TryAdd(item.Id, item)) { errors.Add($"Duplicate equipment: {item.Id}."); continue; }
                if (item.Kind != "weapon" && item.Kind != "shield") errors.Add($"Equipment {item.Id}: kind must be 'weapon' or 'shield'.");
                if (item.Kind == "weapon")
                {
                    if (item.Damage <= 0 && !item.Hidden) errors.Add($"Equipment {item.Id}: damage must be positive.");
                    if (item.Range <= 0) errors.Add($"Equipment {item.Id}: range must be positive.");
                    if (item.Cooldown <= 0) errors.Add($"Equipment {item.Id}: cooldown must be positive.");
                    if (item.DamageType != "slash" && item.DamageType != "pierce" && item.DamageType != "blunt")
                        errors.Add($"Equipment {item.Id}: unknown damage type '{item.DamageType}'.");
                }
                else if (item.ArmorBonus < 0)
                {
                    errors.Add($"Equipment {item.Id}: bonus armour cannot be negative.");
                }

                if (item.CostGold < 0 || item.CostWood < 0 || item.CraftSeconds < 0) errors.Add($"Equipment {item.Id}: negative cost or time.");
                if (!string.IsNullOrEmpty(item.Family) && item.Family != "spear" && item.Family != "sword" &&
                    item.Family != "projectile" && item.Family != "shield" && item.Family != "axe" &&
                    item.Family != "blunt" && item.Family != "siege" && item.Family != "unarmed")
                    errors.Add($"Equipment {item.Id}: unknown family '{item.Family}'.");
                if (!item.Hidden) CheckLocalized(errors, $"Equipment {item.Id} name", item.Name);
            }

            foreach (TechDef tech in Techs ?? new List<TechDef>())
            {
                if (string.IsNullOrWhiteSpace(tech.Id)) { errors.Add("Technology without id."); continue; }
                if (!_techs.TryAdd(tech.Id, tech)) { errors.Add($"Duplicate technology: {tech.Id}."); continue; }
                if (tech.CostGold < 0 || tech.CostWood < 0 || tech.Seconds <= 0) errors.Add($"Technology {tech.Id}: invalid costs or time.");
                CheckLocalized(errors, $"Technology {tech.Id} name", tech.Name);
            }

            foreach (EquipmentDef item in _equipment.Values)
            {
                if (!string.IsNullOrEmpty(item.Tech) && !_techs.ContainsKey(item.Tech)) errors.Add($"Equipment {item.Id}: unknown technology '{item.Tech}'.");
            }

            foreach (TechDef tech in _techs.Values)
            {
                if (!string.IsNullOrEmpty(tech.Unlocks) && !_equipment.ContainsKey(tech.Unlocks)) errors.Add($"Technology {tech.Id}: unlocks unknown equipment '{tech.Unlocks}'.");
                if (string.IsNullOrEmpty(tech.Unlocks) && string.IsNullOrEmpty(tech.Effect)) errors.Add($"Technology {tech.Id}: neither unlocks equipment nor applies an effect.");
                if (!string.IsNullOrEmpty(tech.Effect) && tech.Effect != "armorBonus" && tech.Effect != "gatherMultiplier" &&
                    tech.Effect != "damageMultiplier" && tech.Effect != "rangedDamageMultiplier" && tech.Effect != "speedBonus" &&
                    tech.Effect != "sightBonus" && tech.Effect != "abilityBonus" && tech.Effect != "siegeDamageMultiplier" &&
                    tech.Effect != "buildSpeedBonus" && tech.Effect != "upkeepReduction")
                    errors.Add($"Technology {tech.Id}: unknown effect '{tech.Effect}'.");
                if (!string.IsNullOrEmpty(tech.Faction) && !_factions.ContainsKey(tech.Faction))
                    errors.Add($"Technology {tech.Id}: unknown faction '{tech.Faction}'.");
                if (tech.RequiresTech == tech.Id)
                    errors.Add($"Technology {tech.Id}: cannot require itself.");
            }

            foreach (TechDef tech in _techs.Values)
            {
                if (!string.IsNullOrEmpty(tech.RequiresTech) && !_techs.ContainsKey(tech.RequiresTech))
                    errors.Add($"Technology {tech.Id}: unknown prerequisite technology '{tech.RequiresTech}'.");
            }

            foreach (BuildingDef building in Buildings ?? new List<BuildingDef>())
            {
                if (string.IsNullOrWhiteSpace(building.Id)) { errors.Add("Building without id."); continue; }
                if (!_buildings.TryAdd(building.Id, building)) { errors.Add($"Duplicate building: {building.Id}."); continue; }
                CheckLocalized(errors, $"Building {building.Id} name", building.Name);
                if (!_factions.ContainsKey(building.Faction)) errors.Add($"Building {building.Id}: unknown faction '{building.Faction}'.");
                if (building.Hp <= 0 || building.Width <= 0 || building.Height <= 0) errors.Add($"Building {building.Id}: invalid health or footprint.");
                if (building.Wood < 0 || building.Gold < 0 || building.BuildSeconds < 0) errors.Add($"Building {building.Id}: negative cost or time.");
                if (building.WorkerSlots < 0 || building.StorageBonus < 0 || building.PopCapBonus < 0 || building.Sight < 0) errors.Add($"Building {building.Id}: negative values.");
                if (building.FoodPerWorkerSecond < 0 || building.GoldPerWorkerSecond < 0) errors.Add($"Building {building.Id}: negative production.");
                if (building.WorkerSlots == 0 && (building.FoodPerWorkerSecond > 0 || building.GoldPerWorkerSecond > 0))
                    errors.Add($"Building {building.Id}: produces with workers but has no work slots.");
                if (building.Research && building.WorkerSlots <= 0)
                    errors.Add($"Building {building.Id}: research buildings need worker slots.");
                if (building.StorageBonus > 0 && building.StorageResource != "all" && building.StorageResource != "gold" &&
                    building.StorageResource != "wood" && building.StorageResource != "food" && building.StorageResource != "goldWood")
                    errors.Add($"Building {building.Id}: unknown storage resource '{building.StorageResource}'.");
                if (building.UpgradeCostGold < 0 || building.UpgradeCostWood < 0 || building.UpgradeSeconds < 0)
                    errors.Add($"Building {building.Id}: negative upgrade cost or time.");
                if (building.AuraRadius < 0 || building.AuraDamageMultiplier < 1f)
                    errors.Add($"Building {building.Id}: invalid aura values.");
                if (building.AuraEnemySlow < 0f || building.AuraEnemySlow >= 1f)
                    errors.Add($"Building {building.Id}: enemy slow aura must be in [0, 1).");
                if (building.AuraHealPerSecond < 0f)
                    errors.Add($"Building {building.Id}: negative healing aura.");
                if (building.TrapDamage < 0f || building.TrapRadius < 0f)
                    errors.Add($"Building {building.Id}: negative trap values.");
                if (building.IsTrap && (building.TrapDamage <= 0f || building.TrapRadius <= 0f))
                    errors.Add($"Building {building.Id}: traps need damage and radius.");
                if (building.IsWall && (building.Width != 1 || building.Height != 1))
                    errors.Add($"Building {building.Id}: walls must occupy a single cell.");
                if (building.IsGate && (building.IsWall || building.IsTrap))
                    errors.Add($"Building {building.Id}: gates cannot be walls or traps.");
                if (building.IsGate && building.IsTower)
                    errors.Add($"Building {building.Id}: gates cannot be towers.");
                if (building.IsTower && (building.IsWall || building.IsGate || building.IsTrap || building.Width != 1 || building.Height != 1))
                    errors.Add($"Building {building.Id}: towers must be standalone single-cell structures.");
                if (building.IsTower && (building.GarrisonCapacity <= 0 || building.TowerRange <= 0f ||
                                         building.TowerDamage <= 0f || building.TowerCooldown <= 0f))
                    errors.Add($"Building {building.Id}: towers need positive garrison, range, damage and cooldown.");
                if (!string.IsNullOrEmpty(building.RequiresTech) && !_techs.ContainsKey(building.RequiresTech))
                    errors.Add($"Building {building.Id}: unknown required technology '{building.RequiresTech}'.");
            }

            HashSet<string> heroSkillIds = new HashSet<string>();
            foreach (UnitDef unit in Units ?? new List<UnitDef>())
            {
                if (string.IsNullOrWhiteSpace(unit.Id)) { errors.Add("Unit without id."); continue; }
                if (!_units.TryAdd(unit.Id, unit)) { errors.Add($"Duplicate unit: {unit.Id}."); continue; }
                CheckLocalized(errors, $"Unit {unit.Id} name", unit.Name);
                if (!_factions.ContainsKey(unit.Faction)) errors.Add($"Unit {unit.Id}: unknown faction '{unit.Faction}'.");
                if (unit.Hp <= 0 || unit.Speed <= 0 || unit.TrainSeconds <= 0) errors.Add($"Unit {unit.Id}: invalid health, speed or training time.");
                if (unit.ArmorType != "light" && unit.ArmorType != "medium" && unit.ArmorType != "heavy") errors.Add($"Unit {unit.Id}: unknown armour class '{unit.ArmorType}'.");
                if (unit.Pop < 1) errors.Add($"Unit {unit.Id}: invalid population.");
                if (unit.Food < 0 || unit.Gold < 0 || unit.Wood < 0) errors.Add($"Unit {unit.Id}: negative cost.");
                if (!_equipment.TryGetValue(unit.DefaultPrimaryWeapon, out EquipmentDef primary) || primary.Kind != "weapon")
                    errors.Add($"Unit {unit.Id}: unknown primary weapon '{unit.DefaultPrimaryWeapon}'.");
                if (!string.IsNullOrEmpty(unit.DefaultSecondaryWeapon) && !_equipment.ContainsKey(unit.DefaultSecondaryWeapon))
                    errors.Add($"Unit {unit.Id}: unknown secondary weapon '{unit.DefaultSecondaryWeapon}'.");
                if (!string.IsNullOrEmpty(unit.DefaultShield) && (!_equipment.TryGetValue(unit.DefaultShield, out EquipmentDef shield) || shield.Kind != "shield"))
                    errors.Add($"Unit {unit.Id}: unknown shield '{unit.DefaultShield}'.");
                if (unit.IsHero && string.IsNullOrEmpty(unit.AbilityId)) errors.Add($"Unit {unit.Id}: a hero needs an ability.");
                if (!string.IsNullOrEmpty(unit.AbilityId))
                {
                    CheckLocalized(errors, $"Unit {unit.Id} ability name", unit.AbilityName);
                }

                if (!string.IsNullOrEmpty(unit.AbilityEffect))
                {
                    if (unit.AbilityEffect != "heal" && unit.AbilityEffect != "areaDamage" && unit.AbilityEffect != "blindBurn" &&
                        unit.AbilityEffect != "armorPoison" && unit.AbilityEffect != "healSummon")
                        errors.Add($"Unit {unit.Id}: unknown ability effect '{unit.AbilityEffect}'.");
                    if (unit.AbilityValue <= 0f) errors.Add($"Unit {unit.Id}: ability effect needs a positive value.");
                    if (!string.IsNullOrEmpty(unit.AbilityStatus) &&
                        unit.AbilityStatus != "poison" && unit.AbilityStatus != "burn" && unit.AbilityStatus != "blindness" &&
                        unit.AbilityStatus != "slow" && unit.AbilityStatus != "armorBreak" && unit.AbilityStatus != "damageBuff" &&
                        unit.AbilityStatus != "regen")
                        errors.Add($"Unit {unit.Id}: unknown ability status '{unit.AbilityStatus}'.");
                    if (unit.AbilityEffect == "healSummon" && string.IsNullOrEmpty(unit.AbilitySummon))
                        errors.Add($"Unit {unit.Id}: healSummon needs an AbilitySummon unit.");
                }
                foreach (HeroSkillDef skill in unit.HeroSkills ?? new List<HeroSkillDef>())
                {
                    if (string.IsNullOrWhiteSpace(skill.Id)) { errors.Add($"Unit {unit.Id}: hero skill without id."); continue; }
                    if (!heroSkillIds.Add(skill.Id)) errors.Add($"Unit {unit.Id}: duplicate hero skill '{skill.Id}'.");
                    if (skill.Level < 2) errors.Add($"Unit {unit.Id}: hero skill {skill.Id} must require level 2 or more.");
                    if (skill.Effect != "heroDamage" && skill.Effect != "commandAura" && skill.Effect != "maxHealth" &&
                        skill.Effect != "abilityPower" && skill.Effect != "abilityRadius" && skill.Effect != "abilityCooldown" &&
                        skill.Effect != "armorBonus")
                        errors.Add($"Unit {unit.Id}: hero skill {skill.Id} has unknown effect '{skill.Effect}'.");
                    if (skill.EffectValue <= 0f) errors.Add($"Unit {unit.Id}: hero skill {skill.Id} needs a positive value.");
                    CheckLocalized(errors, $"Hero skill {skill.Id} name", skill.Name);
                    CheckLocalized(errors, $"Hero skill {skill.Id} description", skill.Description);
                }

                if ((unit.HeroSkills?.Count ?? 0) > 0 && !unit.IsHero) errors.Add($"Unit {unit.Id}: only heroes can have hero skills.");
                if (unit.CrewRequired < 0 || unit.TransportCapacity < 0 || unit.WoodPerShot < 0 ||
                    unit.ChargeDamage < 0f || unit.DeathSplashDamage < 0f || unit.DeathSplashRadius < 0f ||
                    unit.GuardAuraRadius < 0f || unit.GuardAuraArmorBonus < 0f ||
                    unit.AbilityZoneRadius < 0f || unit.AbilityZoneDuration < 0f || unit.AbilityZoneHealPerSecond < 0f)
                    errors.Add($"Unit {unit.Id}: negative crew, transport, charge, splash, guard aura or healing zone values.");
                if (unit.DeathSplashDamage > 0f && unit.DeathSplashRadius <= 0f)
                    errors.Add($"Unit {unit.Id}: death splash needs a positive radius.");
                if (unit.SplashDamage < 0f || unit.SplashRadius < 0f)
                    errors.Add($"Unit {unit.Id}: negative projectile splash values.");
                if (unit.SplashDamage > 0f && unit.SplashRadius <= 0f)
                    errors.Add($"Unit {unit.Id}: projectile splash needs a positive radius.");
                if (unit.WoodPerShot > 0 && !unit.IsStationary)
                    errors.Add($"Unit {unit.Id}: wood-consuming weapons must be stationary.");
                if (unit.IsAnimal && unit.IsNaval)
                    errors.Add($"Unit {unit.Id}: animals cannot be ships.");
            }

            foreach (UnitDef unit in _units.Values)
            {
                if (!string.IsNullOrEmpty(unit.AbilitySummon) && !_units.ContainsKey(unit.AbilitySummon))
                    errors.Add($"Unit {unit.Id}: unknown summon unit '{unit.AbilitySummon}'.");
            }

            foreach (BuildingDef building in _buildings.Values)
            {
                if (!string.IsNullOrEmpty(building.UpgradesTo))
                {
                    if (!_buildings.TryGetValue(building.UpgradesTo, out BuildingDef upgraded)) errors.Add($"Building {building.Id}: upgrades to unknown building '{building.UpgradesTo}'.");
                    else
                    {
                        if (upgraded.Faction != building.Faction) errors.Add($"Building {building.Id}: upgrade target belongs to another faction.");
                        if (upgraded.Width != building.Width || upgraded.Height != building.Height) errors.Add($"Building {building.Id}: upgrade target must keep the same footprint.");
                        if (upgraded.Buildable) errors.Add($"Building {building.Id}: upgrade target should not be directly buildable.");
                    }

                    if (building.UpgradeSeconds <= 0f) errors.Add($"Building {building.Id}: upgrade needs a positive time.");
                }

                if (!string.IsNullOrEmpty(building.RequiresBuilding) &&
                    (!_buildings.TryGetValue(building.RequiresBuilding, out BuildingDef required) || required.Faction != building.Faction))
                    errors.Add($"Building {building.Id}: unknown required building '{building.RequiresBuilding}'.");

                foreach (string unitId in building.Trains ?? new List<string>())
                {
                    if (!_units.TryGetValue(unitId, out UnitDef trained)) errors.Add($"Building {building.Id}: trains unknown unit '{unitId}'.");
                    else if (trained.Faction != building.Faction) errors.Add($"Building {building.Id}: trains {unitId} from another faction.");
                }

                if (building.TrainingMode == "ranged" && (building.Trains?.Count ?? 0) > 0 && !_equipment.TryGetValue("short_bow", out _))
                    errors.Add($"Building {building.Id}: ranged training mode without the ranged weapon 'short_bow'.");
            }

            return errors;
        }

        /// <summary>Validates a mission definition against the database and the map rules.</summary>
        /// <param name="mission">Mission to check.</param>
        /// <returns>Every validation problem found (empty when the mission is valid).</returns>
        public List<string> ValidateMission(MissionDef mission)
        {
            List<string> errors = new List<string>();
            if (mission == null)
            {
                errors.Add("Mission definition is null.");
                return errors;
            }

            if (Validate().Count > 0)
            {
                errors.Add("The data catalogue is not valid.");
            }

            CheckLocalized(errors, "Mission name", mission.Name);
            CheckLocalized(errors, "Mission briefing", mission.Briefing);

            int width = mission.Map?.Width ?? 0;
            int height = mission.Map?.Height ?? 0;
            if (width <= 0 || height <= 0 || mission.Map.Tiles == null || mission.Map.Tiles.Count != height)
            {
                errors.Add("The map must declare width, height and one tile row per height.");
                return errors;
            }

            for (int row = 0; row < height; row++)
            {
                string line = mission.Map.Tiles[row] ?? string.Empty;
                if (line.Length != width)
                {
                    errors.Add($"Map row {row} does not have {width} columns.");
                    continue;
                }

                for (int col = 0; col < width; col++)
                {
                    if (". ,#~f".IndexOf(line[col]) < 0)
                    {
                        errors.Add($"Unknown terrain character '{line[col]}' at ({col},{row}).");
                    }
                }
            }

            foreach (NodeDef node in mission.Nodes ?? new List<NodeDef>())
            {
                if (node.Kind != "wood" && node.Kind != "gold" && node.Kind != "hunt") errors.Add($"Node at ({node.Col},{node.Row}) has unknown kind '{node.Kind}'.");
                if (node.Amount <= 0) errors.Add($"Node at ({node.Col},{node.Row}) has no amount.");
                if (node.Col < 0 || node.Row < 0 || node.Col >= width || node.Row >= height) { errors.Add($"Node outside the map at ({node.Col},{node.Row})."); continue; }
                char terrain = mission.Map.Tiles[node.Row][node.Col];
                if (terrain == '#' || terrain == '~') errors.Add($"Node at ({node.Col},{node.Row}) is on blocked terrain.");
            }

            HashSet<int> playerIds = new HashSet<int>();
            foreach (PlayerDef player in mission.Players ?? new List<PlayerDef>())
            {
                if (!_factions.ContainsKey(player.Faction)) errors.Add($"Player {player.Id}: unknown faction '{player.Faction}'.");
                if (!playerIds.Add(player.Id)) errors.Add($"Duplicate player: {player.Id}.");
                if (player.Gold < 0 || player.Wood < 0 || player.Food < 0) errors.Add($"Player {player.Id}: negative starting resources.");
                CheckLocalized(errors, $"Player {player.Id} name", player.Name);
            }

            if (!playerIds.Contains(0)) errors.Add("The mission needs a player 0 (human).");

            foreach (StartBuildingDef start in mission.InitialBuildings ?? new List<StartBuildingDef>())
            {
                if (!_buildings.TryGetValue(start.Def, out BuildingDef def)) { errors.Add($"Unknown starting building '{start.Def}'."); continue; }
                if (!playerIds.Contains(start.Owner)) errors.Add($"Starting building {start.Def}: owner {start.Owner} does not exist.");
                if (start.Col < 0 || start.Row < 0 || start.Col + def.Width > width || start.Row + def.Height > height) { errors.Add($"Starting building {start.Def} is outside the map."); continue; }
                for (int y = start.Row; y < start.Row + def.Height; y++)
                {
                    for (int x = start.Col; x < start.Col + def.Width; x++)
                    {
                        char terrain = mission.Map.Tiles[y][x];
                        if (terrain == '#' || terrain == '~') errors.Add($"Starting building {start.Def} is on blocked terrain at ({x},{y}).");
                    }
                }
            }

            List<StartUnitDef> initialUnits = mission.InitialUnits ?? new List<StartUnitDef>();
            int[] initialCrewCounts = new int[initialUnits.Count];
            int[] initialRiderCounts = new int[initialUnits.Count];
            for (int unitIndex = 0; unitIndex < initialUnits.Count; unitIndex++)
            {
                StartUnitDef start = initialUnits[unitIndex];
                if (!_units.TryGetValue(start.Def, out UnitDef def)) { errors.Add($"Unknown starting unit '{start.Def}'."); continue; }
                if (!playerIds.Contains(start.Owner)) errors.Add($"Starting unit {start.Def}: owner {start.Owner} does not exist.");
                int col = (int) System.MathF.Floor(start.X);
                int row = (int) System.MathF.Floor(start.Y);
                if (col < 0 || row < 0 || col >= width || row >= height) { errors.Add($"Starting unit {start.Def} is outside the map ({start.X},{start.Y})."); continue; }
                char terrain = mission.Map.Tiles[row][col];
                bool blockedStart = def.IsNaval ? terrain != '~' : terrain == '#' || terrain == '~';
                if (blockedStart) errors.Add($"Starting unit {start.Def} is on blocked terrain at ({col},{row}).");
                if (!_factions.ContainsKey(def.Faction))
                {
                    errors.Add($"Starting unit {start.Def}: undefined faction.");
                }

                if (start.CarrierIndex >= 0)
                {
                    if (start.CarrierIndex >= initialUnits.Count || start.CarrierIndex == unitIndex)
                    {
                        errors.Add($"Starting unit {start.Def}: invalid carrier index {start.CarrierIndex}.");
                        continue;
                    }

                    StartUnitDef carrierStart = initialUnits[start.CarrierIndex];
                    if (!_units.TryGetValue(carrierStart.Def, out UnitDef carrier))
                    {
                        errors.Add($"Starting unit {start.Def}: unknown carrier '{carrierStart.Def}'.");
                        continue;
                    }

                    if (carrierStart.Owner != start.Owner)
                    {
                        errors.Add($"Starting unit {start.Def}: carrier owner does not match.");
                    }

                    if (start.AsCrew)
                    {
                        if (!carrier.NeedsCrew || !def.IsWorker)
                        {
                            errors.Add($"Starting unit {start.Def}: carrier '{carrier.Id}' cannot be crewed by this unit.");
                        }

                        initialCrewCounts[start.CarrierIndex]++;
                        if (initialCrewCounts[start.CarrierIndex] > carrier.CrewRequired)
                        {
                            errors.Add($"Starting unit {start.Def}: carrier '{carrier.Id}' has too many initial crew members.");
                        }
                    }
                    else
                    {
                        if (carrier.TransportCapacity <= 0 || def.IsNaval || def.IsStationary || (carrier.IsAnimal && (!def.IsMilitary || def.IsAnimal)))
                        {
                            errors.Add($"Starting unit {start.Def}: cannot start mounted on carrier '{carrier.Id}'.");
                        }

                        initialRiderCounts[start.CarrierIndex]++;
                        if (initialRiderCounts[start.CarrierIndex] > carrier.TransportCapacity)
                        {
                            errors.Add($"Starting unit {start.Def}: carrier '{carrier.Id}' has too many initial riders.");
                        }
                    }
                }
            }

            if (mission.Objectives == null || mission.Objectives.Count == 0)
            {
                errors.Add("The mission does not define any objective.");
            }
            else
            {
                HashSet<string> objectiveIds = new HashSet<string>();
                bool hasWinningPrimary = false;
                foreach (ObjectiveDef objective in mission.Objectives)
                {
                    if (string.IsNullOrWhiteSpace(objective.Id) || !objectiveIds.Add(objective.Id)) errors.Add($"Objective with empty or duplicate id: '{objective.Id}'.");
                    CheckLocalized(errors, $"Objective {objective.Id} text", objective.Text);
                    switch (objective.Kind)
                    {
                        case "DestroyAll":
                        case "ProtectBuilding":
                            if (!_buildings.ContainsKey(objective.Building)) errors.Add($"Objective {objective.Id}: unknown building '{objective.Building}'.");
                            if (!playerIds.Contains(objective.Owner)) errors.Add($"Objective {objective.Id}: owner {objective.Owner} does not exist.");
                            break;
                        case "CollectResource":
                            if (objective.Resource != "gold" && objective.Resource != "wood" && objective.Resource != "food") errors.Add($"Objective {objective.Id}: unknown resource '{objective.Resource}'.");
                            if (objective.Amount <= 0) errors.Add($"Objective {objective.Id}: invalid target amount.");
                            break;
                        case "KillHero":
                            if (string.IsNullOrEmpty(objective.Unit) || !_units.TryGetValue(objective.Unit, out UnitDef target) || !target.IsHero)
                                errors.Add($"Objective {objective.Id}: unknown hero '{objective.Unit}'.");
                            if (objective.Owner < 0 || !playerIds.Contains(objective.Owner)) errors.Add($"Objective {objective.Id}: owner {objective.Owner} does not exist.");
                            break;
                        case "SurviveTime":
                            if (objective.Amount <= 0) errors.Add($"Objective {objective.Id}: invalid survive time.");
                            break;
                        case "Escort":
                            if (string.IsNullOrEmpty(objective.Unit) || !_units.ContainsKey(objective.Unit)) errors.Add($"Objective {objective.Id}: unknown escorted unit '{objective.Unit}'.");
                            if (objective.Col < 0 || objective.Row < 0 || objective.Col >= width || objective.Row >= height) errors.Add($"Objective {objective.Id}: escort area outside the map.");
                            if (objective.Radius <= 0) errors.Add($"Objective {objective.Id}: escort radius must be positive.");
                            break;
                        case "CaptureArea":
                            if (objective.Col < 0 || objective.Row < 0 || objective.Col >= width || objective.Row >= height) errors.Add($"Objective {objective.Id}: capture area outside the map.");
                            if (objective.Radius <= 0) errors.Add($"Objective {objective.Id}: capture radius must be positive.");
                            if (objective.Amount <= 0) errors.Add($"Objective {objective.Id}: capture time must be positive.");
                            break;
                        default:
                            errors.Add($"Objective {objective.Id}: unknown kind '{objective.Kind}'.");
                            break;
                    }

                    if (objective.Primary && objective.Kind != "ProtectBuilding")
                    {
                        hasWinningPrimary = true;
                    }
                }

                if (!hasWinningPrimary) errors.Add("The mission needs at least one primary winning objective.");
                if (!mission.Objectives.Exists(o => o.Kind == "ProtectBuilding")) errors.Add("The mission needs a ProtectBuilding objective to be able to lose.");
            }

            if (mission.Triggers != null)
            {
                HashSet<string> triggerIds = new HashSet<string>();
                foreach (TriggerDef trigger in mission.Triggers)
                {
                    if (string.IsNullOrWhiteSpace(trigger.Id)) { errors.Add("Trigger without id."); continue; }
                    if (!triggerIds.Add(trigger.Id)) errors.Add($"Duplicate trigger: {trigger.Id}.");
                    switch (trigger.Condition)
                    {
                        case "time":
                            if (trigger.Time < 0f) errors.Add($"Trigger {trigger.Id}: negative time.");
                            break;
                        case "areaEntered":
                            if (trigger.Owner < 0 || !playerIds.Contains(trigger.Owner)) errors.Add($"Trigger {trigger.Id}: unknown owner.");
                            if (trigger.Radius <= 0f) errors.Add($"Trigger {trigger.Id}: radius must be positive.");
                            if (trigger.Col < 0 || trigger.Row < 0 || trigger.Col >= width || trigger.Row >= height) errors.Add($"Trigger {trigger.Id}: area outside the map.");
                            break;
                        case "unitKilled":
                            if (string.IsNullOrEmpty(trigger.DefId) || !_units.ContainsKey(trigger.DefId)) errors.Add($"Trigger {trigger.Id}: unknown unit '{trigger.DefId}'.");
                            break;
                        case "buildingDestroyed":
                            if (string.IsNullOrEmpty(trigger.DefId) || !_buildings.ContainsKey(trigger.DefId)) errors.Add($"Trigger {trigger.Id}: unknown building '{trigger.DefId}'.");
                            break;
                        case "objectiveState":
                            if (string.IsNullOrEmpty(trigger.ObjectiveId)) errors.Add($"Trigger {trigger.Id}: objectiveState needs an objective id.");
                            if (trigger.State != "completed" && trigger.State != "failed" && trigger.State != "pending") errors.Add($"Trigger {trigger.Id}: unknown objective state '{trigger.State}'.");
                            break;
                        default:
                            errors.Add($"Trigger {trigger.Id}: unknown condition '{trigger.Condition}'.");
                            break;
                    }

                    switch (trigger.Action)
                    {
                        case "message":
                            CheckLocalized(errors, $"Trigger {trigger.Id} message", trigger.Message);
                            break;
                        case "reward":
                            if (trigger.Reward == null) errors.Add($"Trigger {trigger.Id}: reward action needs a reward.");
                            break;
                        case "spawnUnits":
                            if ((trigger.Units?.Count ?? 0) == 0) errors.Add($"Trigger {trigger.Id}: spawnUnits needs units.");
                            else foreach (string unitId in trigger.Units) if (!_units.ContainsKey(unitId)) errors.Add($"Trigger {trigger.Id}: unknown unit '{unitId}'.");
                            int spawnOwner = trigger.SpawnOwner >= 0 ? trigger.SpawnOwner : trigger.Owner;
                            if (spawnOwner < 0 || !playerIds.Contains(spawnOwner)) errors.Add($"Trigger {trigger.Id}: invalid spawn owner.");
                            if (trigger.SpawnX < 0f || trigger.SpawnY < 0f || trigger.SpawnX >= width || trigger.SpawnY >= height) errors.Add($"Trigger {trigger.Id}: spawn point outside the map.");
                            break;
                        case "addObjective":
                            if (trigger.Objective == null) errors.Add($"Trigger {trigger.Id}: addObjective needs an objective.");
                            else if (string.IsNullOrWhiteSpace(trigger.Objective.Id)) errors.Add($"Trigger {trigger.Id}: added objective needs an id.");
                            else CheckLocalized(errors, $"Trigger {trigger.Id} objective text", trigger.Objective.Text);
                            break;
                        case "completeObjective":
                            if (string.IsNullOrEmpty(trigger.ObjectiveId)) errors.Add($"Trigger {trigger.Id}: completeObjective needs an objective id.");
                            break;
                        case "endMission":
                            break;
                        default:
                            errors.Add($"Trigger {trigger.Id}: unknown action '{trigger.Action}'.");
                            break;
                    }
                }
            }

            if (mission.Weather != "clear" && mission.Weather != "rain" && mission.Weather != "snow" && mission.Weather != "dust")
            {
                errors.Add($"Mission weather '{mission.Weather}' is unknown.");
            }

            List<AiConfig> aiConfigs = new List<AiConfig>();
            if (mission.Ai != null && !string.IsNullOrEmpty(mission.Ai.Barracks))
            {
                aiConfigs.Add(mission.Ai);
            }

            if (mission.Ais != null)
            {
                foreach (AiConfig extra in mission.Ais)
                {
                    if (extra != null && !string.IsNullOrEmpty(extra.Barracks) && !aiConfigs.Contains(extra))
                    {
                        aiConfigs.Add(extra);
                    }
                }
            }

            foreach (AiConfig ai in aiConfigs)
            {
                if (!playerIds.Contains(ai.Owner)) errors.Add($"AI with non-existent owner {ai.Owner}.");
                if (!_buildings.TryGetValue(ai.Barracks, out BuildingDef barracks)) errors.Add($"AI: unknown barracks '{ai.Barracks}'.");
                if (ai.WaveIntervalSeconds <= 0 || ai.WaveBaseSize <= 0) errors.Add("AI: invalid wave configuration.");
                if (ai.Difficulty != "easy" && ai.Difficulty != "normal" && ai.Difficulty != "hard") errors.Add($"AI: unknown difficulty '{ai.Difficulty}'.");
                foreach (string unitId in ai.Composition ?? new List<string>())
                {
                    if (!_units.ContainsKey(unitId)) errors.Add($"AI: unknown unit '{unitId}'.");
                    else if (barracks != null && !barracks.Trains.Contains(unitId)) errors.Add($"AI: unit '{unitId}' is not trained at '{barracks.Id}'.");
                }

                ValidateAiExtraBuilding(errors, "support", ai.SupportBuilding, ai.SupportUnits);
                ValidateAiExtraBuilding(errors, "siege", ai.SiegeBuilding, ai.SiegeUnits);
            }

            return errors;
        }

        /// <summary>
        /// Validates the ai extra building using the specified errors
        /// </summary>
        /// <param name="errors">The errors</param>
        /// <param name="role">The role</param>
        /// <param name="buildingId">The building id</param>
        /// <param name="unitIds">The unit ids</param>
        private void ValidateAiExtraBuilding(List<string> errors, string role, string buildingId, List<string> unitIds)
        {
            if (string.IsNullOrEmpty(buildingId))
            {
                return;
            }

            if (!_buildings.TryGetValue(buildingId, out BuildingDef building))
            {
                errors.Add($"AI: unknown {role} building '{buildingId}'.");
                return;
            }

            foreach (string unitId in unitIds ?? new List<string>())
            {
                if (!_units.ContainsKey(unitId)) errors.Add($"AI: unknown {role} unit '{unitId}'.");
                else if (!building.Trains.Contains(unitId)) errors.Add($"AI: {role} unit '{unitId}' is not trained at '{building.Id}'.");
            }
        }

        /// <summary>Gets a faction by id or throws.</summary>
        public FactionDef Faction(string id) => _factions.TryGetValue(id, out FactionDef value) ? value : throw new GameDataException($"Unknown faction: {id}.");

        /// <summary>Gets a building definition by id or throws.</summary>
        public BuildingDef Building(string id) => _buildings.TryGetValue(id, out BuildingDef value) ? value : throw new GameDataException($"Unknown building: {id}.");

        /// <summary>Gets a unit definition by id or throws.</summary>
        public UnitDef Unit(string id) => _units.TryGetValue(id, out UnitDef value) ? value : throw new GameDataException($"Unknown unit: {id}.");

        /// <summary>Gets an equipment definition by id or throws.</summary>
        public EquipmentDef EquipmentById(string id) => _equipment.TryGetValue(id, out EquipmentDef value) ? value : throw new GameDataException($"Unknown equipment: {id}.");

        /// <summary>Gets a technology definition by id or throws.</summary>
        public TechDef Tech(string id) => _techs.TryGetValue(id, out TechDef value) ? value : throw new GameDataException($"Unknown technology: {id}.");

        /// <summary>Tries to get a faction definition.</summary>
        public bool TryFaction(string id, out FactionDef def)
        {
            if (string.IsNullOrEmpty(id))
            {
                def = null;
                return false;
            }

            return _factions.TryGetValue(id, out def);
        }

        /// <summary>Tries to get a building definition.</summary>
        public bool TryBuilding(string id, out BuildingDef def)
        {
            if (string.IsNullOrEmpty(id))
            {
                def = null;
                return false;
            }

            return _buildings.TryGetValue(id, out def);
        }

        /// <summary>Tries to get a unit definition.</summary>
        public bool TryUnit(string id, out UnitDef def)
        {
            if (string.IsNullOrEmpty(id))
            {
                def = null;
                return false;
            }

            return _units.TryGetValue(id, out def);
        }

        /// <summary>Tries to get an equipment definition.</summary>
        public bool TryEquipment(string id, out EquipmentDef def)
        {
            if (string.IsNullOrEmpty(id))
            {
                def = null;
                return false;
            }

            return _equipment.TryGetValue(id, out def);
        }

        /// <summary>Tries to get a technology definition.</summary>
        public bool TryTech(string id, out TechDef def)
        {
            if (string.IsNullOrEmpty(id))
            {
                def = null;
                return false;
            }

            return _techs.TryGetValue(id, out def);
        }

        /// <summary>Returns the buildable buildings available to a faction, in data order.</summary>
        /// <param name="faction">Faction id.</param>
        /// <returns>Buildable building definitions.</returns>
        public IEnumerable<BuildingDef> BuildableBuildings(string faction)
            => _buildings.Values.Where(b => b.Buildable && b.Faction == faction);

        /// <summary>Returns the equipment shown in the workshop for a faction (hidden items excluded).</summary>
        /// <param name="faction">Faction id.</param>
        /// <param name="excludeUnarmed">True to hide innate weapons such as fists and the ram.</param>
        /// <returns>Visible equipment definitions.</returns>
        public IEnumerable<EquipmentDef> VisibleEquipment(string faction, bool excludeUnarmed = true)
            => _equipment.Values.Where(e => !e.Hidden && (!excludeUnarmed || e.Id != "battering_ram"));

        /// <summary>Reads an embedded JSON resource by file-name suffix.</summary>
        /// <param name="fileName">File name such as gamedata.json.</param>
        /// <returns>The resource content.</returns>
        public static string ReadEmbeddedResource(string fileName)
        {
            try
            {
                using Stream stream = AssetRegistry.GetResourceMemoryStreamByName(fileName);
                using StreamReader reader = new StreamReader(stream);
                return reader.ReadToEnd();
            }
            catch (Exception ex) when (ex is FileNotFoundException || ex is InvalidOperationException || ex is ArgumentException)
            {
                throw new GameDataException($"Embedded resource '{fileName}' was not found.", ex);
            }
        }

        /// <summary>
        /// Checks the localized using the specified errors
        /// </summary>
        /// <param name="errors">The errors</param>
        /// <param name="what">The what</param>
        /// <param name="text">The text</param>
        private static void CheckLocalized(List<string> errors, string what, LocalizedText text)
        {
            if (text != null && !string.IsNullOrEmpty(text.Key))
            {
                if (!Loc.HasKey(text.Key))
                {
                    errors.Add($"{what}: missing translation key '{text.Key}'.");
                }

                return;
            }

            if (text == null || string.IsNullOrWhiteSpace(text.En))
            {
                errors.Add($"{what}: missing English text.");
            }

            if (text == null || string.IsNullOrWhiteSpace(text.Es))
            {
                errors.Add($"{what}: missing Spanish text.");
            }

            if (text == null || string.IsNullOrWhiteSpace(text.Fr))
            {
                errors.Add($"{what}: missing French text.");
            }
        }
    }
}
