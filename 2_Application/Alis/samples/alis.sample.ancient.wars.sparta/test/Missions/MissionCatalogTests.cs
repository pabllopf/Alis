//  --------------------------------------------------------------------------
//  File:MissionCatalogTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Linq;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Missions
{
    /// <summary>Tests the embedded mission catalog and playable faction data.</summary>
    public class MissionCatalogTests
    {
        /// <summary>Every catalog mission loads, validates and has a human main building with workers and heroes.</summary>
        [Fact]
        public void ShouldLoadAndValidateEveryCatalogMissionWhenEmbedded()
        {
            GameDatabase database = TestWorld.Database();
            Assert.Equal(12, MissionCatalog.Missions.Count);

            foreach (MissionInfo info in MissionCatalog.Missions)
            {
                MissionDef mission = GameDatabase.LoadMission(info.Id);
                Assert.Empty(database.ValidateMission(mission));
                Assert.True(mission.Players[0].Human);
                Assert.NotEmpty(mission.Players[0].Name.En);
                Assert.NotEmpty(mission.Players[0].Name.Es);
                Assert.NotEmpty(info.Name.En);
                Assert.NotEmpty(info.Name.Es);
                StartBuildingDef main = mission.InitialBuildings.First(b => b.Owner == 0);
                BuildingDef mainDef = database.Building(main.Def);
                Assert.False(mainDef.Buildable);
                Assert.True(mainDef.IsDropoff);
                Assert.Contains(mainDef.Trains, id => database.Unit(id).IsWorker);
                Assert.Contains(mainDef.Trains, id => database.Unit(id).IsHero);
            }
        }

        /// <summary>The three factions expose complete buildable rosters, workers, heroes and support units.</summary>
        [Fact]
        public void ShouldExposePlayableRostersForAllThreeFactions()
        {
            GameDatabase database = TestWorld.Database();
            foreach (string faction in new[] { "lacedemonios", "persas", "egipcios" })
            {
                Assert.NotEmpty(database.BuildableBuildings(faction));
                Assert.Contains(database.Units, u => u.Faction == faction && u.IsWorker);
                Assert.Contains(database.Units, u => u.Faction == faction && u.IsHero && u.HeroSkills.Count > 0);
                Assert.Contains(database.Units, u => u.Faction == faction && !string.IsNullOrEmpty(u.AbilityEffect));
                Assert.Equal(1, database.Buildings.Count(b => b.Faction == faction && b.Research && b.WorkerSlots >= 2));
            }

            Assert.Equal(3, database.Faction("egipcios").Name.En == "Egyptians" ? 3 : 0);
            Assert.Equal(4, database.Building("oasis").WorkerSlots);
            Assert.Equal(2, database.Building("redil").WorkerSlots);
            Assert.Equal(3, database.Building("refineria").WorkerSlots);
            Assert.True(database.Building("cuartel_persa").Buildable);
            Assert.Equal("pantera", database.Unit("sacerdotisa_de_bast").AbilitySummon);
        }
        /// <summary>Documented worker slots, support assignments and base classes match the encyclopedia.</summary>
        [Fact]
        public void ShouldMatchDocumentedCapacitiesSupportAssignmentsAndClasses()
        {
            GameDatabase database = TestWorld.Database();

            Assert.Equal(3, database.Building("granja").WorkerSlots);
            Assert.Equal(4, database.Building("tamiz_de_oro").WorkerSlots);
            Assert.Equal(2, database.Building("redil").WorkerSlots);
            Assert.Equal(3, database.Building("refineria").WorkerSlots);
            Assert.Equal(4, database.Building("oasis").WorkerSlots);

            Assert.Equal("lacedemonios", database.Unit("misterio").Faction);
            Assert.Contains("misterio", database.Building("oraculo").Trains);
            Assert.Equal("persas", database.Unit("sanador").Faction);
            Assert.Contains("sanador", database.Building("choza_del_sanador").Trains);
            Assert.Equal(new[] { "acolito_de_fuego" }, database.Building("templo_persa").Trains);

            Assert.Equal("Spartiate", database.Unit("perieco").Name.En);
            Assert.Equal("Espartiata", database.Unit("perieco").Name.Es);
            Assert.Equal("egipcios", database.Unit("mighty_nadsez").Faction);
            Assert.Contains("mighty_nadsez", database.Building("cuartel_egipcio").Trains);
        }

    }
}
