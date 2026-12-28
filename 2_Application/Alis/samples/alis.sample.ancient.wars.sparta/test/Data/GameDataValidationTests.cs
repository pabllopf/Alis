//  --------------------------------------------------------------------------
//  File:GameDataValidationTests.cs
//  Alis Sample RTS - catalogue and mission validation branch tests
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Data
{
    /// <summary>Exercises every rule family in <see cref="GameDatabase.Validate" /> and <see cref="GameDatabase.ValidateMission" />.</summary>
    public class GameDataValidationTests
    {
        /// <summary>
        /// Databases
        /// </summary>
        /// <returns>The game database</returns>
        private static GameDatabase Database() => GameDatabase.LoadDefault();

        /// <summary>
        /// Valids the mission
        /// </summary>
        /// <returns>The mission def</returns>
        private static MissionDef ValidMission() => TestWorld.FlatMission(20, 14);

        /// <summary>
        /// Hases the error using the specified errors
        /// </summary>
        /// <param name="errors">The errors</param>
        /// <param name="fragment">The fragment</param>
        /// <returns>The bool</returns>
        private static bool HasError(List<string> errors, string fragment)
        {
            return errors.Any(e => e.Contains(fragment, StringComparison.Ordinal));
        }

        /// <summary>Faction, equipment and technology validation report malformed definitions and references.</summary>
        [Fact]
        public void Validate_ShouldReportFactionEquipmentAndTechnologyProblems()
        {
            GameDatabase db = Database();
            db.Factions.Add(new FactionDef { Id = string.Empty, Name = new LocalizedText() });
            db.Factions.Add(new FactionDef { Id = "lacedaemonians", Name = new LocalizedText("Dup", "Dup", "Dup"), GatherBonus = -1f, BuildSpeedBonus = -1f });
            db.Factions.Add(new FactionDef { Id = "athens", Name = new LocalizedText("Athens", string.Empty, "Athènes") });
            db.Equipment.Add(new EquipmentDef { Id = string.Empty });
            db.Equipment.Add(new EquipmentDef { Id = "short_spear" });
            db.Equipment.Add(new EquipmentDef
            {
                Id = "bad_equipment",
                Kind = "tool",
                Name = new LocalizedText("Bad", "Mal", "Mauvais"),
                CostGold = -1,
                CostWood = -1,
                CraftSeconds = -1,
                Family = "laser",
                Tech = "missing_tech"
            });
            db.Equipment.Add(new EquipmentDef
            {
                Id = "bad_weapon",
                Kind = "weapon",
                Damage = 0f,
                Range = 0f,
                Cooldown = 0f,
                DamageType = "plasma",
                Name = new LocalizedText("Bad", "Mal", "Mauvais")
            });
            db.Equipment.Add(new EquipmentDef
            {
                Id = "bad_shield",
                Kind = "shield",
                ArmorBonus = -0.1f,
                Name = new LocalizedText("Shield", "Escudo", "Bouclier")
            });
            db.Techs.Add(new TechDef { Id = string.Empty });
            db.Techs.Add(new TechDef { Id = "discipline" });
            db.Techs.Add(new TechDef
            {
                Id = "bad_cost_tech",
                CostGold = -1,
                CostWood = -1,
                Seconds = 0f,
                Name = new LocalizedText("Bad", "Mal", "Mauvais")
            });
            db.Techs.Add(new TechDef
            {
                Id = "bad_tech",
                Unlocks = "missing_item",
                Effect = "unknownEffect",
                Faction = "missing_faction",
                RequiresTech = "bad_tech",
                Seconds = 1f,
                Name = new LocalizedText("Bad", "Mal", "Mauvais")
            });
            db.Techs.Add(new TechDef
            {
                Id = "empty_tech",
                Seconds = 1f,
                Name = new LocalizedText("Empty", "Vacío", "Vide")
            });
            db.Techs.Add(new TechDef
            {
                Id = "prereq_tech",
                RequiresTech = "missing_prereq",
                Effect = "armorBonus",
                EffectValue = 0.1f,
                Seconds = 1f,
                Name = new LocalizedText("Prereq", "Requisito", "Prérequis")
            });

            List<string> errors = db.Validate();

            Assert.True(HasError(errors, "Faction without id."));
            Assert.True(HasError(errors, "Duplicate faction: lacedaemonians."));
            Assert.True(HasError(errors, "Faction lacedaemonians: negative passive bonus."));
            Assert.True(HasError(errors, "Faction athens name: missing Spanish text."));
            Assert.True(HasError(errors, "Equipment without id."));
            Assert.True(HasError(errors, "Duplicate equipment: short_spear."));
            Assert.True(HasError(errors, "Equipment bad_equipment: kind must be 'weapon' or 'shield'."));
            Assert.True(HasError(errors, "Equipment bad_equipment: negative cost or time."));
            Assert.True(HasError(errors, "Equipment bad_equipment: unknown family 'laser'."));
            Assert.True(HasError(errors, "Equipment bad_equipment: unknown technology 'missing_tech'."));
            Assert.True(HasError(errors, "Equipment bad_weapon: damage must be positive."));
            Assert.True(HasError(errors, "Equipment bad_weapon: range must be positive."));
            Assert.True(HasError(errors, "Equipment bad_weapon: cooldown must be positive."));
            Assert.True(HasError(errors, "Equipment bad_weapon: unknown damage type 'plasma'."));
            Assert.True(HasError(errors, "Equipment bad_shield: bonus armour cannot be negative."));
            Assert.True(HasError(errors, "Technology without id."));
            Assert.True(HasError(errors, "Duplicate technology: discipline."));
            Assert.True(HasError(errors, "Technology bad_cost_tech: invalid costs or time."));
            Assert.False(HasError(errors, "Technology discipline name"));
            Assert.True(HasError(errors, "Technology bad_tech: unlocks unknown equipment 'missing_item'."));
            Assert.True(HasError(errors, "Technology bad_tech: unknown effect 'unknownEffect'."));
            Assert.True(HasError(errors, "Technology bad_tech: unknown faction 'missing_faction'."));
            Assert.True(HasError(errors, "Technology bad_tech: cannot require itself."));
            Assert.True(HasError(errors, "Technology empty_tech: neither unlocks equipment nor applies an effect."));
            Assert.True(HasError(errors, "Technology prereq_tech: unknown prerequisite technology 'missing_prereq'."));

            // Existing discipline has a Spanish text so the original entry remains valid; the duplicate one lacks it,
            // but duplicate ids are skipped before the localized check.
            Assert.DoesNotContain(errors, e => e.Contains("Technology discipline name"));
        }

        /// <summary>Building validation covers costs, footprints, production, auras, traps, upgrades and training links.</summary>
        [Fact]
        public void Validate_ShouldReportBuildingProblems()
        {
            GameDatabase db = Database();
            db.Buildings.Add(new BuildingDef { Id = string.Empty });
            db.Buildings.Add(new BuildingDef { Id = "acropolis", Faction = "lacedaemonians", Name = new LocalizedText("Dup", "Dup", "Dup") });
            db.Buildings.Add(new BuildingDef
            {
                Id = "bad_building",
                Faction = "missing_faction",
                Name = new LocalizedText("", "", ""),
                Hp = 0f,
                Width = 0,
                Height = 0,
                Gold = -1,
                Wood = -1,
                BuildSeconds = -1f,
                WorkerSlots = -1,
                StorageBonus = 1,
                PopCapBonus = -1,
                Sight = -1f,
                FoodPerWorkerSecond = -1f,
                GoldPerWorkerSecond = -1f,
                StorageResource = "mana",
                UpgradeCostGold = -1,
                UpgradeCostWood = -1,
                UpgradeSeconds = -1f,
                AuraRadius = -1f,
                AuraDamageMultiplier = 0.5f,
                AuraEnemySlow = 1f,
                AuraHealPerSecond = -1f,
                TrapDamage = -1f,
                TrapRadius = -1f,
                RequiresTech = "missing_tech",
                RequiresBuilding = "missing_building"
            });
            db.Buildings.Add(new BuildingDef
            {
                Id = "bad_production",
                Faction = "lacedaemonians",
                Name = new LocalizedText("Farm", "Granja", "Ferme"),
                Hp = 10f,
                Width = 1,
                Height = 1,
                WorkerSlots = 0,
                FoodPerWorkerSecond = 1f,
                Research = true,
                RequiresBuilding = "tachara"
            });
            db.Buildings.Add(new BuildingDef
            {
                Id = "bad_trap",
                Faction = "lacedaemonians",
                Name = new LocalizedText("Trap", "Trampa", "Piège"),
                Hp = 10f,
                Width = 1,
                Height = 1,
                IsTrap = true,
                TrapDamage = 0f,
                TrapRadius = 0f
            });
            db.Buildings.Add(new BuildingDef
            {
                Id = "bad_wall",
                Faction = "lacedaemonians",
                Name = new LocalizedText("Wall", "Muro", "Mur"),
                Hp = 10f,
                Width = 2,
                Height = 1,
                IsWall = true
            });
            db.Buildings.Add(new BuildingDef
            {
                Id = "bad_gate",
                Faction = "lacedaemonians",
                Name = new LocalizedText("Gate", "Puerta", "Porte"),
                Hp = 10f,
                Width = 1,
                Height = 1,
                IsGate = true,
                IsTrap = true,
                UpgradesTo = "missing_upgrade",
                UpgradeSeconds = 0f
            });
            db.Buildings.Add(new BuildingDef
            {
                Id = "bad_tower",
                Faction = "lacedaemonians",
                Name = new LocalizedText("Tower", "Torre", "Tour"),
                Hp = 10f,
                Width = 2,
                Height = 1,
                IsTower = true,
                GarrisonCapacity = 0,
                TowerRange = 0f,
                TowerDamage = 0f,
                TowerCooldown = 0f
            });
            db.Buildings.Add(new BuildingDef
            {
                Id = "bad_training",
                Faction = "lacedaemonians",
                Name = new LocalizedText("School", "Escuela", "École"),
                Hp = 10f,
                Width = 1,
                Height = 1,
                TrainingMode = "ranged",
                Trains = new List<string> { "missing_unit", "immortal" },
                RequiresBuilding = "acropolis"
            });
            db.Buildings.Add(new BuildingDef
            {
                Id = "bad_upgrade",
                Faction = "lacedaemonians",
                Name = new LocalizedText("Upgrade", "Mejora", "Amélioration"),
                Hp = 10f,
                Width = 1,
                Height = 1,
                UpgradeSeconds = 1f,
                UpgradesTo = "barracks",
                Trains = new List<string>()
            });

            List<string> errors = db.Validate();

            Assert.True(HasError(errors, "Building without id."));
            Assert.True(HasError(errors, "Duplicate building: acropolis."));
            Assert.True(HasError(errors, "Building bad_building: unknown faction 'missing_faction'."));
            Assert.True(HasError(errors, "Building bad_building name: missing English text."));
            Assert.True(HasError(errors, "Building bad_building: invalid health or footprint."));
            Assert.True(HasError(errors, "Building bad_building: negative cost or time."));
            Assert.True(HasError(errors, "Building bad_building: negative values."));
            Assert.True(HasError(errors, "Building bad_building: negative production."));
            Assert.True(HasError(errors, "Building bad_building: unknown storage resource 'mana'."));
            Assert.True(HasError(errors, "Building bad_building: negative upgrade cost or time."));
            Assert.True(HasError(errors, "Building bad_building: invalid aura values."));
            Assert.True(HasError(errors, "Building bad_building: enemy slow aura must be in [0, 1)."));
            Assert.True(HasError(errors, "Building bad_building: negative healing aura."));
            Assert.True(HasError(errors, "Building bad_building: negative trap values."));
            Assert.True(HasError(errors, "Building bad_building: unknown required technology 'missing_tech'."));
            Assert.True(HasError(errors, "Building bad_building: unknown required building 'missing_building'."));
            Assert.True(HasError(errors, "Building bad_production: produces with workers but has no work slots."));
            Assert.True(HasError(errors, "Building bad_production: research buildings need worker slots."));
            Assert.True(HasError(errors, "Building bad_production: unknown required building 'tachara'."));
            Assert.True(HasError(errors, "Building bad_trap: traps need damage and radius."));
            Assert.True(HasError(errors, "Building bad_wall: walls must occupy a single cell."));
            Assert.True(HasError(errors, "Building bad_gate: gates cannot be walls or traps."));
            Assert.True(HasError(errors, "Building bad_tower: towers must be standalone single-cell structures."));
            Assert.True(HasError(errors, "Building bad_tower: towers need positive garrison, range, damage and cooldown."));
            Assert.True(HasError(errors, "Building bad_gate: upgrades to unknown building 'missing_upgrade'."));
            Assert.True(HasError(errors, "Building bad_gate: upgrade needs a positive time."));
            Assert.True(HasError(errors, "Building bad_training: trains unknown unit 'missing_unit'."));
            Assert.True(HasError(errors, "Building bad_training: trains immortal from another faction."));
            Assert.True(HasError(errors, "Building bad_upgrade: upgrade target must keep the same footprint."));
            Assert.True(HasError(errors, "Building bad_upgrade: upgrade target should not be directly buildable."));
        }

        /// <summary>Unit validation covers costs, weapons, abilities, hero skills, crew and special movement values.</summary>
        [Fact]
        public void Validate_ShouldReportUnitProblems()
        {
            GameDatabase db = Database();
            db.Units.Add(new UnitDef { Id = string.Empty });
            db.Units.Add(new UnitDef { Id = "hoplite", Faction = "lacedaemonians", Name = new LocalizedText("Dup", "Dup", "Dup") });
            db.Units.Add(new UnitDef
            {
                Id = "bad_unit",
                Faction = "missing_faction",
                Name = new LocalizedText("", "", ""),
                Hp = 0f,
                Speed = 0f,
                TrainSeconds = 0f,
                ArmorType = "paper",
                Pop = 0,
                Food = -1,
                Gold = -1,
                Wood = -1,
                DefaultPrimaryWeapon = "missing_weapon",
                DefaultSecondaryWeapon = "missing_secondary",
                DefaultShield = "missing_shield",
                IsHero = true,
                AbilityId = "ability",
                AbilityName = new LocalizedText("A", "A", "A"),
                AbilityEffect = "teleport",
                AbilityValue = 0f,
                AbilityStatus = "frozen",
                CrewRequired = -1,
                TransportCapacity = -1,
                WoodPerShot = -1,
                ChargeDamage = -1f,
                DeathSplashDamage = 1f,
                DeathSplashRadius = 0f,
                SplashDamage = 1f,
                SplashRadius = 0f,
                GuardAuraRadius = -1f,
                GuardAuraArmorBonus = -1f,
                AbilityZoneRadius = -1f,
                AbilityZoneDuration = -1f,
                AbilityZoneHealPerSecond = -1f
            });
            db.Units.Add(new UnitDef
            {
                Id = "bad_abilities",
                Faction = "lacedaemonians",
                Name = new LocalizedText("Bad abilities", "Malas habilidades", "Mauvaises capacités"),
                Hp = 10f,
                Speed = 1f,
                TrainSeconds = 1f,
                ArmorType = "light",
                Pop = 1,
                DefaultPrimaryWeapon = "pelta",
                DefaultSecondaryWeapon = "short_spear",
                DefaultShield = "short_spear",
                AbilityEffect = "healSummon",
                AbilityValue = 1f,
                AbilityStatus = null,
                AbilitySummon = "missing_summon",
                WoodPerShot = 1,
                HeroSkills = new List<HeroSkillDef>
                {
                    new HeroSkillDef { Id = string.Empty, Level = 2, Effect = "maxHealth", EffectValue = 1f, Name = new LocalizedText(), Description = new LocalizedText() },
                    new HeroSkillDef { Id = "skill_bad", Level = 1, Effect = "flight", EffectValue = 0f, Name = new LocalizedText(), Description = new LocalizedText() }
                }
            });
            db.Units.Add(new UnitDef
            {
                Id = "skill_duplicate",
                Faction = "lacedaemonians",
                Name = new LocalizedText("Skill duplicate", "Habilidad duplicada", "Compétence en double"),
                Hp = 10f,
                Speed = 1f,
                TrainSeconds = 1f,
                ArmorType = "light",
                Pop = 1,
                DefaultPrimaryWeapon = "fists",
                IsHero = true,
                AbilityId = "ability",
                AbilityName = new LocalizedText("Ability", "Habilidad", "Capacité"),
                HeroSkills = new List<HeroSkillDef>
                {
                    new HeroSkillDef { Id = "skill_bad", Level = 2, Effect = "heroDamage", EffectValue = 0.1f, Name = new LocalizedText("S", "S", "S"), Description = new LocalizedText("D", "D", "D") }
                }
            });
            db.Units.Add(new UnitDef
            {
                Id = "heal_no_summon",
                Faction = "lacedaemonians",
                Name = new LocalizedText("Missing summon", "Invocación ausente", "Invocation absente"),
                Hp = 10f,
                Speed = 1f,
                TrainSeconds = 1f,
                ArmorType = "light",
                Pop = 1,
                DefaultPrimaryWeapon = "fists",
                AbilityEffect = "healSummon",
                AbilityValue = 1f
            });
            db.Units.Add(new UnitDef
            {
                Id = "animal_ship",
                Faction = "lacedaemonians",
                Name = new LocalizedText("Animal ship", "Nave animal", "Navire animal"),
                Hp = 10f,
                Speed = 1f,
                TrainSeconds = 1f,
                ArmorType = "light",
                Pop = 1,
                DefaultPrimaryWeapon = "fists",
                IsAnimal = true,
                IsNaval = true
            });

            List<string> errors = db.Validate();

            Assert.True(HasError(errors, "Unit without id."));
            Assert.True(HasError(errors, "Duplicate unit: hoplite."));
            Assert.True(HasError(errors, "Unit bad_unit: unknown faction 'missing_faction'."));
            Assert.True(HasError(errors, "Unit bad_unit name: missing English text."));
            Assert.True(HasError(errors, "Unit bad_unit: invalid health, speed or training time."));
            Assert.True(HasError(errors, "Unit bad_unit: unknown armour class 'paper'."));
            Assert.True(HasError(errors, "Unit bad_unit: invalid population."));
            Assert.True(HasError(errors, "Unit bad_unit: negative cost."));
            Assert.True(HasError(errors, "Unit bad_unit: unknown primary weapon 'missing_weapon'."));
            Assert.True(HasError(errors, "Unit bad_unit: unknown secondary weapon 'missing_secondary'."));
            Assert.True(HasError(errors, "Unit bad_unit: unknown shield 'missing_shield'."));
            Assert.True(HasError(errors, "Unit bad_unit: unknown ability effect 'teleport'."));
            Assert.True(HasError(errors, "Unit bad_unit: ability effect needs a positive value."));
            Assert.True(HasError(errors, "Unit bad_unit: unknown ability status 'frozen'."));
            Assert.True(HasError(errors, "Unit bad_unit: negative crew, transport, charge, splash, guard aura or healing zone values."));
            Assert.True(HasError(errors, "Unit bad_unit: death splash needs a positive radius."));
            Assert.True(HasError(errors, "Unit bad_unit: projectile splash needs a positive radius."));
            Assert.True(HasError(errors, "Unit bad_abilities: unknown primary weapon 'pelta'."));
            Assert.True(HasError(errors, "Unit bad_abilities: unknown shield 'short_spear'."));
            Assert.True(HasError(errors, "Unit heal_no_summon: healSummon needs an AbilitySummon unit."));
            Assert.True(HasError(errors, "Unit bad_abilities: wood-consuming weapons must be stationary."));
            Assert.True(HasError(errors, "Unit bad_abilities: hero skill without id."));
            Assert.True(HasError(errors, "Unit bad_abilities: hero skill skill_bad must require level 2 or more."));
            Assert.True(HasError(errors, "Unit bad_abilities: hero skill skill_bad has unknown effect 'flight'."));
            Assert.True(HasError(errors, "Unit bad_abilities: hero skill skill_bad needs a positive value."));
            Assert.True(HasError(errors, "Hero skill skill_bad name: missing English text."));
            Assert.True(HasError(errors, "Unit skill_duplicate: duplicate hero skill 'skill_bad'."));
            Assert.False(HasError(errors, "Unit skill_duplicate: only heroes can have hero skills."));
            Assert.True(HasError(errors, "Unit animal_ship: animals cannot be ships."));
            Assert.True(HasError(errors, "Unit bad_abilities: unknown summon unit 'missing_summon'."));
            Assert.False(HasError(errors, "Unit bad_unit: only heroes can have hero skills."));
        }

        /// <summary>Database lookups throw GameDataException and optional/fallback queries behave safely.</summary>
        [Fact]
        public void GameDatabase_ShouldHandleFallbackQueriesAndFailures()
        {
            GameDatabase db = Database();
            Assert.Equal(MissionCatalog.DefaultId, GameDatabase.LoadMission("unknown_mission").Id);
            Assert.Equal(MissionCatalog.DefaultId, GameDatabase.LoadDefaultMission().Id);
            GameDataException missingResource = Assert.Throws<GameDataException>(() => GameDatabase.ReadEmbeddedResource("missing.json"));
            Assert.Contains("missing.json", missingResource.Message);
            Assert.Throws<GameDataException>(() => GameDatabase.MissionFromJson("[]"));
            MissionDef emptyMission = GameDatabase.MissionFromJson("{}");
            Assert.NotNull(emptyMission);
            Assert.NotEmpty(db.ValidateMission(emptyMission));
            Assert.Empty(GameDatabase.FromJson("[]").Factions);
            Assert.Empty(GameDatabase.FromJson("[]").Validate());

            Assert.Throws<GameDataException>(() => db.Faction("missing"));
            Assert.Throws<GameDataException>(() => db.Building("missing"));
            Assert.Throws<GameDataException>(() => db.Unit("missing"));
            Assert.Throws<GameDataException>(() => db.EquipmentById("missing"));
            Assert.Throws<GameDataException>(() => db.Tech("missing"));

            Assert.False(db.TryFaction(null, out _));
            Assert.False(db.TryFaction(string.Empty, out _));
            Assert.False(db.TryBuilding(null, out _));
            Assert.False(db.TryUnit(null, out _));
            Assert.False(db.TryEquipment(null, out _));
            Assert.False(db.TryTech(null, out _));
            Assert.True(db.TryFaction("persians", out FactionDef persians));
            Assert.Equal("persians", persians.Id);
            Assert.All(db.BuildableBuildings("persians"), b => Assert.Equal("persians", b.Faction));
            Assert.All(db.BuildableBuildings("persians"), b => Assert.True(b.Buildable));
            Assert.All(db.VisibleEquipment("lacedaemonians"), e => Assert.False(e.Hidden));
            Assert.NotEmpty(db.VisibleEquipment("persians"));

            db.Factions.Clear();
            Assert.Throws<GameDataException>(() => db.EnsureValid());
        }

        /// <summary>Mission validation accepts the valid test mission and reports map, node, player and starting entity errors.</summary>
        [Fact]
        public void ValidateMission_ShouldReportMapNodePlayerAndStartProblems()
        {
            GameDatabase db = Database();
            Assert.Empty(db.ValidateMission(ValidMission()));
            Assert.Contains("Mission definition is null.", db.ValidateMission(null));

            List<string> badData = db.ValidateMission(ValidMission());
            Assert.Empty(badData);
            GameDatabase invalidDb = Database();
            invalidDb.Factions.Clear();
            Assert.Contains("The data catalogue is not valid.", invalidDb.ValidateMission(ValidMission()));

            MissionDef mission = ValidMission();
            mission.Name = new LocalizedText("", "Solo", "");
            mission.Briefing = new LocalizedText("Brief", "Informe", "Briefing");
            mission.Map = null;
            List<string> errors = db.ValidateMission(mission);
            Assert.Contains(errors, e => e.Contains("Mission name: missing English text."));
            Assert.Contains(errors, e => e.Contains("Mission name: missing French text."));
            Assert.Contains(errors, e => e.Contains("The map must declare width, height"));

            mission = ValidMission();
            mission.Map.Tiles[0] = "?";
            errors = db.ValidateMission(mission);
            Assert.Contains(errors, e => e.Contains("Map row 0 does not have"));
            mission = ValidMission();
            mission.Map.Tiles[0] = "?" + new string('.', mission.Map.Width - 1);
            Assert.Contains(db.ValidateMission(mission), e => e.Contains("Unknown terrain character '?'"));

            mission = ValidMission();
            mission.Nodes.Add(new NodeDef { Kind = "iron", Col = 1, Row = 1, Amount = 0 });
            mission.Nodes.Add(new NodeDef { Kind = "wood", Col = -1, Row = 0, Amount = 5 });
            mission.Nodes.Add(new NodeDef { Kind = "wood", Col = 0, Row = 0, Amount = 5 });
            errors = db.ValidateMission(mission);
            Assert.Contains(errors, e => e.Contains("unknown kind 'iron'"));
            Assert.Contains(errors, e => e.Contains("has no amount."));
            Assert.Contains(errors, e => e.Contains("Node outside the map"));
            Assert.Contains(errors, e => e.Contains("on blocked terrain.") == false);

            mission = ValidMission();
            mission.Players.Add(new PlayerDef { Id = 0, Name = new LocalizedText("", "Dup", "Dup"), Faction = "missing_faction", Gold = -1, Wood = -1, Food = -1 });
            errors = db.ValidateMission(mission);
            Assert.Contains(errors, e => e.Contains("Player 0: unknown faction 'missing_faction'."));
            Assert.Contains(errors, e => e.Contains("Duplicate player: 0."));
            Assert.Contains(errors, e => e.Contains("Player 0: negative starting resources."));
            Assert.Contains(errors, e => e.Contains("Player 0 name: missing English text."));

            mission = ValidMission();
            mission.Players[0].Id = 2;
            Assert.Contains(db.ValidateMission(mission), e => e.Contains("The mission needs a player 0"));

            mission = ValidMission();
            mission.Map.Tiles[0] = "#" + new string('.', mission.Map.Width - 1);
            mission.InitialBuildings.Add(new StartBuildingDef { Def = "missing", Owner = 0, Col = 0, Row = 0 });
            mission.InitialBuildings.Add(new StartBuildingDef { Def = "acropolis", Owner = 9, Col = 0, Row = 0 });
            mission.InitialBuildings.Add(new StartBuildingDef { Def = "acropolis", Owner = 0, Col = 19, Row = 0 });
            mission.InitialBuildings.Add(new StartBuildingDef { Def = "barracks", Owner = 0, Col = 0, Row = 0 });
            errors = db.ValidateMission(mission);
            Assert.Contains(errors, e => e.Contains("Unknown starting building 'missing'."));
            Assert.Contains(errors, e => e.Contains("owner 9 does not exist."));
            Assert.Contains(errors, e => e.Contains("outside the map."));
            Assert.Contains(errors, e => e.Contains("on blocked terrain"));

            mission = ValidMission();
            mission.Map.Tiles[2] = "#" + new string('.', mission.Map.Width - 1);
            mission.InitialUnits.Add(new StartUnitDef { Def = "missing", Owner = 0, X = 1f, Y = 1f });
            mission.InitialUnits.Add(new StartUnitDef { Def = "hoplite", Owner = 9, X = 1f, Y = 1f });
            mission.InitialUnits.Add(new StartUnitDef { Def = "hoplite", Owner = 0, X = -5f, Y = 1f });
            mission.InitialUnits.Add(new StartUnitDef { Def = "hoplite", Owner = 0, X = 0.5f, Y = 2.5f });
            errors = db.ValidateMission(mission);
            Assert.Contains(errors, e => e.Contains("Unknown starting unit 'missing'."));
            Assert.Contains(errors, e => e.Contains("owner 9 does not exist."));
            Assert.Contains(errors, e => e.Contains("is outside the map"));
            Assert.Contains(errors, e => e.Contains("is on blocked terrain"));
        }

        /// <summary>Mission validation accepts starting ships on water while rejecting ships on land and land units on water.</summary>
        [Fact]
        public void ValidateMission_ShouldRequireNavalStartsOnWaterAndLandStartsOnLand()
        {
            GameDatabase db = Database();
            MissionDef mission = ValidMission();
            mission.Map.Tiles[2] = "~" + new string('.', mission.Map.Width - 1);
            mission.InitialUnits.Clear();
            mission.InitialUnits.Add(new StartUnitDef { Def = "bireme", Owner = 0, X = 0.5f, Y = 2.5f });
            Assert.DoesNotContain(db.ValidateMission(mission), e => e.Contains("blocked terrain"));

            mission.InitialUnits.Clear();
            mission.InitialUnits.Add(new StartUnitDef { Def = "hoplite", Owner = 0, X = 0.5f, Y = 2.5f });
            Assert.Contains(db.ValidateMission(mission), e => e.Contains("is on blocked terrain"));

            mission.InitialUnits.Clear();
            mission.InitialUnits.Add(new StartUnitDef { Def = "bireme", Owner = 0, X = 1.5f, Y = 2.5f });
            Assert.Contains(db.ValidateMission(mission), e => e.Contains("is on blocked terrain"));
        }

        /// <summary>Mission validation covers objective kinds, uniqueness, primary rules and localization.</summary>
        [Fact]
        public void ValidateMission_ShouldReportObjectiveProblems()
        {
            GameDatabase db = Database();
            MissionDef mission = ValidMission();
            mission.Objectives.Clear();
            Assert.Contains(db.ValidateMission(mission), e => e.Contains("does not define any objective."));

            mission.Objectives.Add(new ObjectiveDef { Id = "", Kind = "DestroyAll", Building = "missing", Owner = 9, Text = new LocalizedText() });
            mission.Objectives.Add(new ObjectiveDef { Id = "dup", Kind = "ProtectBuilding", Building = "missing", Owner = 9, Text = new LocalizedText("A", "A", "A") });
            mission.Objectives.Add(new ObjectiveDef { Id = "dup", Kind = "CollectResource", Resource = "mana", Amount = 0, Primary = true, Text = new LocalizedText("A", "A", "A") });
            mission.Objectives.Add(new ObjectiveDef { Id = "kill", Kind = "KillHero", Unit = "missing", Owner = 9, Text = new LocalizedText("A", "A", "A") });
            mission.Objectives.Add(new ObjectiveDef { Id = "kill2", Kind = "KillHero", Unit = "hoplite", Owner = 0, Text = new LocalizedText("A", "A", "A") });
            mission.Objectives.Add(new ObjectiveDef { Id = "survive", Kind = "SurviveTime", Amount = 0, Text = new LocalizedText("A", "A", "A") });
            mission.Objectives.Add(new ObjectiveDef { Id = "escort", Kind = "Escort", Unit = "missing", Col = 99, Row = 0, Radius = 0, Text = new LocalizedText("A", "A", "A") });
            mission.Objectives.Add(new ObjectiveDef { Id = "capture", Kind = "CaptureArea", Col = -1, Row = 0, Radius = 0, Amount = 0, Text = new LocalizedText("A", "A", "A") });
            mission.Objectives.Add(new ObjectiveDef { Id = "unknown", Kind = "Teleport", Text = new LocalizedText("A", "A", "A") });

            List<string> errors = db.ValidateMission(mission);
            Assert.Contains(errors, e => e.Contains("Objective with empty or duplicate id: ''."));
            Assert.Contains(errors, e => e.Contains("Objective with empty or duplicate id: 'dup'."));
            Assert.Contains(errors, e => e.Contains("Objective  text: missing English text."));
            Assert.Contains(errors, e => e.Contains("Objective : unknown building 'missing'."));
            Assert.Contains(errors, e => e.Contains("Objective : owner 9 does not exist."));
            Assert.Contains(errors, e => e.Contains("unknown resource 'mana'."));
            Assert.Contains(errors, e => e.Contains("invalid target amount."));
            Assert.Contains(errors, e => e.Contains("Objective kill: unknown hero 'missing'."));
            Assert.Contains(errors, e => e.Contains("Objective kill: owner 9 does not exist."));
            Assert.Contains(errors, e => e.Contains("Objective kill2: unknown hero 'hoplite'."));
            Assert.Contains(errors, e => e.Contains("Objective survive: invalid survive time."));
            Assert.Contains(errors, e => e.Contains("Objective escort: unknown escorted unit 'missing'."));
            Assert.Contains(errors, e => e.Contains("Objective escort: escort area outside the map."));
            Assert.Contains(errors, e => e.Contains("Objective escort: escort radius must be positive."));
            Assert.Contains(errors, e => e.Contains("Objective capture: capture area outside the map."));
            Assert.Contains(errors, e => e.Contains("Objective capture: capture radius must be positive."));
            Assert.Contains(errors, e => e.Contains("Objective capture: capture time must be positive."));
            Assert.Contains(errors, e => e.Contains("Objective unknown: unknown kind 'Teleport'."));

            MissionDef noLoss = ValidMission();
            noLoss.Objectives.RemoveAll(o => o.Kind == "ProtectBuilding");
            errors = db.ValidateMission(noLoss);
            Assert.Contains(errors, e => e.Contains("needs a ProtectBuilding objective"));

            MissionDef noWin = ValidMission();
            noWin.Objectives.RemoveAll(o => o.Kind == "DestroyAll");
            Assert.Contains(db.ValidateMission(noWin), e => e.Contains("needs at least one primary winning objective."));
        }

        /// <summary>Mission validation covers triggers, weather and general/AI configuration branches.</summary>
        [Fact]
        public void ValidateMission_ShouldReportTriggerWeatherAndAiProblems()
        {
            GameDatabase db = Database();
            MissionDef mission = ValidMission();
            mission.Weather = "lava";
            mission.Triggers = new List<TriggerDef>
            {
                new TriggerDef { Id = "", Condition = "time", Time = -1f, Action = "message", Message = new LocalizedText() },
                new TriggerDef { Id = "negtime", Condition = "time", Time = -2f, Action = "message", Message = new LocalizedText("Hi", "Hola", "Salut") },
                new TriggerDef { Id = "dup", Condition = "time", Time = 1f, Action = "message", Message = new LocalizedText("Hi", "Hola", "Salut") },
                new TriggerDef { Id = "dup", Condition = "areaEntered", Owner = 9, Radius = 0f, Col = -1, Row = 0, Action = "unknown" },
                new TriggerDef { Id = "kill", Condition = "unitKilled", DefId = "missing", Action = "reward", Reward = null },
                new TriggerDef { Id = "building", Condition = "buildingDestroyed", DefId = "missing", Action = "spawnUnits", Units = new List<string>(), SpawnOwner = 9, SpawnX = -1f, SpawnY = 0f },
                new TriggerDef { Id = "spawn", Condition = "objectiveState", ObjectiveId = "", State = "weird", Action = "spawnUnits", Units = new List<string> { "missing" }, SpawnOwner = 0, SpawnX = 1f, SpawnY = 1f },
                new TriggerDef { Id = "condition", Condition = "unknown", Action = "addObjective", Objective = null },
                new TriggerDef { Id = "objective", Condition = "time", Time = 0f, Action = "addObjective", Objective = new ObjectiveDef { Id = "", Text = new LocalizedText() } },
                new TriggerDef { Id = "complete", Condition = "time", Time = 0f, Action = "completeObjective", ObjectiveId = "" },
                new TriggerDef { Id = "end", Condition = "time", Time = 0f, Action = "endMission" }
            };
            mission.Ais = new List<AiConfig>
            {
                new AiConfig { Owner = 9, Barracks = "missing", WaveIntervalSeconds = 0f, WaveBaseSize = 0, Difficulty = "nightmare", Composition = new List<string> { "missing" } },
                new AiConfig { Owner = 1, Barracks = "barracks", Composition = new List<string> { "immortal" }, WaveIntervalSeconds = 10f, WaveBaseSize = 1, Difficulty = "normal", SupportBuilding = "missing_support", SupportUnits = new List<string>(), SiegeBuilding = "barracks", SiegeUnits = new List<string> { "missing_unit" } },
                new AiConfig { Owner = 1, Barracks = "barracks", Composition = null, WaveIntervalSeconds = 10f, WaveBaseSize = 1, Difficulty = "normal", SupportBuilding = "missing_support", SupportUnits = new List<string> { "missing_support_unit" }, SiegeBuilding = "barracks", SiegeUnits = new List<string> { "immortal" } }
            };
            mission.Ai = new AiConfig { Owner = 1, Barracks = "barracks", WaveIntervalSeconds = 5f, WaveBaseSize = 1, Difficulty = "normal", Composition = new List<string>() };

            List<string> errors = db.ValidateMission(mission);

            Assert.Contains(errors, e => e.Contains("Trigger without id."));
            Assert.Contains(errors, e => e.Contains("Duplicate trigger: dup."));
            Assert.Contains(errors, e => e.Contains("Trigger negtime: negative time."));
            Assert.Contains(errors, e => e.Contains("Trigger dup: unknown owner."));
            Assert.Contains(errors, e => e.Contains("Trigger dup: radius must be positive."));
            Assert.Contains(errors, e => e.Contains("Trigger dup: area outside the map."));
            Assert.Contains(errors, e => e.Contains("Trigger dup: unknown action 'unknown'."));
            Assert.Contains(errors, e => e.Contains("Trigger kill: unknown unit 'missing'."));
            Assert.Contains(errors, e => e.Contains("Trigger kill: reward action needs a reward."));
            Assert.Contains(errors, e => e.Contains("Trigger building: unknown building 'missing'."));
            Assert.Contains(errors, e => e.Contains("Trigger building: spawnUnits needs units."));
            Assert.Contains(errors, e => e.Contains("Trigger building: invalid spawn owner."));
            Assert.Contains(errors, e => e.Contains("Trigger building: spawn point outside the map."));
            Assert.Contains(errors, e => e.Contains("Trigger spawn: objectiveState needs an objective id."));
            Assert.Contains(errors, e => e.Contains("Trigger spawn: unknown objective state 'weird'."));
            Assert.Contains(errors, e => e.Contains("Trigger spawn: unknown unit 'missing'."));
            Assert.Contains(errors, e => e.Contains("Trigger condition: unknown condition 'unknown'."));
            Assert.Contains(errors, e => e.Contains("Trigger condition: addObjective needs an objective."));
            Assert.Contains(errors, e => e.Contains("Trigger objective: added objective needs an id."));
            Assert.Contains(errors, e => e.Contains("Trigger complete: completeObjective needs an objective id."));
            Assert.Contains(errors, e => e.Contains("Mission weather 'lava' is unknown."));
            Assert.Contains(errors, e => e.Contains("AI with non-existent owner 9."));
            Assert.Contains(errors, e => e.Contains("AI: unknown barracks 'missing'."));
            Assert.Contains(errors, e => e.Contains("AI: invalid wave configuration."));
            Assert.Contains(errors, e => e.Contains("AI: unknown difficulty 'nightmare'."));
            Assert.Contains(errors, e => e.Contains("AI: unknown unit 'missing'."));
            Assert.Contains(errors, e => e.Contains("AI: unit 'immortal' is not trained at 'barracks'."));
            Assert.Contains(errors, e => e.Contains("AI: unknown support building 'missing_support'."));
            Assert.False(errors.Any(e => e.Contains("AI: unknown support unit 'missing_support_unit'.")));
            Assert.Contains(errors, e => e.Contains("AI: unknown siege unit 'missing_unit'."));
            Assert.Contains(errors, e => e.Contains("AI: siege unit 'immortal' is not trained at 'barracks'."));
        }

        /// <summary>AI extra building validation reports unknown buildings and units trained elsewhere.</summary>
        [Fact]
        public void ValidateMission_ShouldValidateAiSupportAndSiegeBuildings()
        {
            GameDatabase db = Database();
            MissionDef mission = ValidMission();
            mission.Ai = new AiConfig
            {
                Owner = 1,
                Barracks = "barracks",
                WaveIntervalSeconds = 10f,
                WaveBaseSize = 1,
                Difficulty = "normal",
                SupportBuilding = "acropolis",
                SupportUnits = new List<string> { "mystery" },
                SiegeBuilding = "missing_siege",
                SiegeUnits = new List<string> { "missing_siege_unit" }
            };
            mission.Ais = new List<AiConfig>
            {
                new AiConfig
                {
                    Owner = 1,
                    Barracks = "barracks",
                    WaveIntervalSeconds = 10f,
                    WaveBaseSize = 1,
                    Difficulty = "normal",
                    SupportBuilding = "oracle",
                    SupportUnits = new List<string> { "missing_oracle_unit" },
                    SiegeBuilding = "barracks",
                    SiegeUnits = new List<string> { "immortal", "missing_siege_unit" }
                }
            };
            List<string> errors = db.ValidateMission(mission);

            Assert.Contains(errors, e => e.Contains("AI: support unit 'mystery' is not trained at 'acropolis'."));
            Assert.Contains(errors, e => e.Contains("AI: unknown siege building 'missing_siege'."));
            Assert.Contains(errors, e => e.Contains("AI: unknown siege unit 'missing_siege_unit'."));
            Assert.Contains(errors, e => e.Contains("AI: unknown support unit 'missing_oracle_unit'."));
            Assert.Contains(errors, e => e.Contains("AI: siege unit 'immortal' is not trained at 'barracks'."));
        }
    }
}
