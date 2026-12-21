//  --------------------------------------------------------------------------
//  File:GameDataTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using System.Linq;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Data
{
    /// <summary>Validates the embedded game rules and mission data files.</summary>
    public class GameDataTests
    {
        /// <summary>The default database loads and has no validation errors.</summary>
        [Fact]
        public void ShouldLoadDefaultDatabaseWhenAssemblyContainsEmbeddedData()
        {
            GameDatabase database = GameDatabase.LoadDefault();

            Assert.Equal(3, database.Factions.Count);
            Assert.Equal(16, database.Equipment.Count);
            Assert.Equal(14, database.Techs.Count);
            Assert.Equal(67, database.Buildings.Count);
            Assert.Equal(61, database.Units.Count);
            Assert.Empty(database.Validate());
        }

        /// <summary>The Lacedemonian roster exposes the MVP buildings and units by id.</summary>
        [Fact]
        public void ShouldResolveVeteranDefinitionsWhenLookedUpById()
        {
            GameDatabase database = GameDatabase.LoadDefault();

            Assert.Equal("Acropolis", database.Building("acropolis").Name.En);
            Assert.Equal("Acrópolis", database.Building("acropolis").Name.Es);
            Assert.Equal("Spartiate", database.Unit("perieco").Name.En);
            Assert.Equal("Espartiata", database.Unit("perieco").Name.Es);
            Assert.Equal("Hoplite", database.Unit("hoplita").Name.En);
            Assert.Equal("Hoplita", database.Unit("hoplita").Name.Es);
            Assert.Equal("Battle Cry!", database.Unit("leonidas").AbilityName.En);
            Assert.Equal("¡Arenga!", database.Unit("leonidas").AbilityName.Es);
            Assert.Equal(4, database.Building("acropolis").Width);
            Assert.True(database.Building("mina").RequiresGoldNode);
            Assert.Equal(3, database.Building("mina").WorkerSlots);
            Assert.Equal("lacedemonios", database.Unit("hoplita").Faction);
            Assert.True(database.Unit("leonidas").IsHero);
            Assert.Equal("arenga", database.Unit("leonidas").AbilityId);
            Assert.Equal("arco", database.Unit("arquero_persa").DefaultPrimaryWeapon);
            Assert.Equal("hacha", database.Tech("forja_hachas").Unlocks);
            Assert.Equal("blunt", database.EquipmentById("hacha").DamageType);
            Assert.False(database.EquipmentById("hacha").Initial);
            Assert.True(database.EquipmentById("hacha").NeedsCrafting);
            Assert.True(database.EquipmentById("lanza").Initial);
            Assert.False(database.EquipmentById("lanza").NeedsCrafting);
        }

        /// <summary>Every building trains only units of its own faction and every unit has a valid weapon.</summary>
        [Fact]
        public void ShouldReferenceOnlyExistingDefinitionsWhenValidatingDefaultData()
        {
            GameDatabase database = GameDatabase.LoadDefault();

            foreach (BuildingDef building in database.Buildings)
            {
                foreach (string unitId in building.Trains)
                {
                    UnitDef unit = database.Units.Single(u => u.Id == unitId);
                    Assert.Equal(building.Faction, unit.Faction);
                }
            }

            foreach (UnitDef unit in database.Units)
            {
                EquipmentDef primary = database.Equipment.Single(e => e.Id == unit.DefaultPrimaryWeapon);
                Assert.Equal("weapon", primary.Kind);
                Assert.True(primary.Damage > 0f);
            }
        }

        /// <summary>Buildable buildings are offered by faction through the query helper.</summary>
        [Fact]
        public void ShouldReturnOnlyBuildableBuildingsWhenQueryingFaction()
        {
            GameDatabase database = GameDatabase.LoadDefault();

            List<BuildingDef> lacedemonian = database.BuildableBuildings("lacedemonios").ToList();

            Assert.Equal(20, lacedemonian.Count);
            Assert.DoesNotContain(lacedemonian, b => b.Id == "acropolis");
            Assert.DoesNotContain(lacedemonian, b => b.Id == "tachara");
            Assert.All(lacedemonian, b => Assert.Equal("lacedemonios", b.Faction));
        }

        /// <summary>Validation reports duplicate ids instead of silently overwriting them.</summary>
        [Fact]
        public void ShouldReportDuplicateFactionWhenValidating()
        {
            GameDatabase database = GameDatabase.LoadDefault();
            database.Factions.Add(new FactionDef { Id = "persas", Name = new LocalizedText("Copy", "Copia") });

            List<string> errors = database.Validate();

            Assert.Contains(errors, e => e.Contains("Duplicate faction"));
        }

        /// <summary>Validation reports buildings that train unknown units.</summary>
        [Fact]
        public void ShouldReportUnknownTrainedUnitWhenValidating()
        {
            GameDatabase database = GameDatabase.LoadDefault();
            database.Buildings.Single(b => b.Id == "cuartel").Trains.Add("unidad_fantasma");

            List<string> errors = database.Validate();

            Assert.Contains(errors, e => e.Contains("trains unknown unit"));
        }

        /// <summary>Validation reports invalid combat values and unknown damage types.</summary>
        [Theory]
        [InlineData(0f, "slash")]
        [InlineData(10f, "fuego")]
        public void ShouldReportInvalidWeaponWhenValidating(float damage, string damageType)
        {
            GameDatabase database = GameDatabase.LoadDefault();
            EquipmentDef weapon = database.Equipment.Single(e => e.Id == "espada");
            weapon.Damage = damage;
            weapon.DamageType = damageType;

            List<string> errors = database.Validate();

            Assert.NotEmpty(errors);
        }

        /// <summary>Validation reports a technology with no unlock and no effect.</summary>
        [Fact]
        public void ShouldReportEmptyTechWhenValidating()
        {
            GameDatabase database = GameDatabase.LoadDefault();
            TechDef tech = database.Techs.Single(t => t.Id == "logistica");
            tech.Effect = string.Empty;

            List<string> errors = database.Validate();

            Assert.Contains(errors, e => e.Contains("neither unlocks equipment nor applies an effect"));
        }

        /// <summary>The embedded mission loads and passes every map and objective validation.</summary>
        [Fact]
        public void ShouldLoadDefaultMissionWhenAssemblyContainsIt()
        {
            GameDatabase database = GameDatabase.LoadDefault();
            MissionDef mission = GameDatabase.LoadDefaultMission();

            List<string> errors = database.ValidateMission(mission);

            Assert.Empty(errors);
            Assert.Equal(48, mission.Map.Width);
            Assert.Equal(40, mission.Map.Height);
            Assert.Equal(3, mission.InitialBuildings.Count);
            Assert.True(mission.InitialUnits.Count > 10);
            Assert.Equal(3, mission.Objectives.Count);
            Assert.Equal(14, mission.Nodes.FindAll(n => n.Kind == "wood").Count);
            Assert.Equal(3, mission.Nodes.FindAll(n => n.Kind == "gold").Count);
            Assert.Equal(5, mission.Nodes.FindAll(n => n.Kind == "hunt").Count);
            Assert.Equal("cuartel_persa", mission.Ai.Barracks);
        }

        /// <summary>The mission validation reports objective and map problems.</summary>
        [Fact]
        public void ShouldReportMissionProblemsWhenDefinitionIsBroken()
        {
            GameDatabase database = GameDatabase.LoadDefault();
            MissionDef mission = GameDatabase.LoadDefaultMission();
            mission.InitialBuildings.Clear();
            mission.Objectives.Add(new ObjectiveDef { Id = "mala", Kind = "Unknown", Text = new LocalizedText("x", "x") });
            mission.Nodes.Add(new NodeDef { Kind = "wood", Col = 500, Row = 500, Amount = 10 });
            mission.Players[0].Faction = "desconocida";

            List<string> errors = database.ValidateMission(mission);

            Assert.Contains(errors, e => e.Contains("unknown kind"));
            Assert.Contains(errors, e => e.Contains("Node outside the map"));
            Assert.Contains(errors, e => e.Contains("unknown faction"));
        }

        /// <summary>Validation reports units with a negative cost.</summary>
        [Fact]
        public void ShouldReportNegativeCostWhenValidating()
        {
            GameDatabase database = GameDatabase.LoadDefault();
            database.Units.Single(u => u.Id == "hoplita").Food = -5;

            List<string> errors = database.Validate();

            Assert.Contains(errors, e => e.Contains("negative cost"));
        }
    }
}
