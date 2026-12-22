//  --------------------------------------------------------------------------
//  File:MissionCatalogTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Linq;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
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
                Assert.NotEmpty(mission.Players[0].Name.Resolve(Language.English));
                Assert.NotEmpty(mission.Players[0].Name.Resolve(Language.Spanish));
                Assert.NotEmpty(mission.Players[0].Name.Resolve(Language.French));
                Assert.True(info.Name.HasAllTranslations);
                Assert.NotEmpty(info.Name.Resolve(Language.English));
                Assert.NotEmpty(info.Name.Resolve(Language.Spanish));
                Assert.NotEmpty(info.Name.Resolve(Language.French));
                StartBuildingDef main = mission.InitialBuildings.First(b => b.Owner == 0);
                BuildingDef mainDef = database.Building(main.Def);
                Assert.False(mainDef.Buildable);
                Assert.True(mainDef.IsDropoff);
                Assert.Contains(mainDef.Trains, id => database.Unit(id).IsWorker);
                Assert.Contains(mainDef.Trains, id => database.Unit(id).IsHero);
            }
        }


        /// <summary>Every campaign enemy base is fortified with walls, a gate and traps and validates.</summary>
        [Fact]
        public void ShouldFortifyEnemyBasesInAllCampaignMissions()
        {
            GameDatabase database = TestWorld.Database();
            foreach (MissionInfo info in MissionCatalog.Missions)
            {
                MissionDef mission = GameDatabase.LoadMission(info.Id);
                Assert.Empty(database.ValidateMission(mission));
                var walls = mission.InitialBuildings.FindAll(b => b.Owner == 1 && database.Building(b.Def).IsWall);
                Assert.True(walls.Count >= 8, $"{info.Id}: expected a fortification ring but found {walls.Count} walls.");
                Assert.Contains(mission.InitialBuildings, b => b.Owner == 1 && database.Building(b.Def).IsGate);
                Assert.Contains(mission.InitialBuildings, b => b.Owner == 1 && database.Building(b.Def).IsTrap);
            }
        }

        /// <summary>Skirmish maps fortify AI bases and still build validated worlds with up to eight players.</summary>
        [Fact]
        public void ShouldFortifySkirmishAiBasesAtEveryMapCapacity()
        {
            GameDatabase database = TestWorld.Database();
            MissionDef duel = SkirmishBuilder.Build(database, "thermopylae", "lacedaemonians", "normal", 1, 0);
            Assert.Contains(duel.InitialBuildings, b => b.Owner == 1 && database.Building(b.Def).IsGate);
            Assert.True(duel.InitialBuildings.FindAll(b => b.Owner == 1 && database.Building(b.Def).IsWall).Count >= 8);
            Assert.Empty(database.ValidateMission(duel));

            foreach (CustomMapInfo map in FrontEndCatalog.Maps)
            {
                int opponents = map.Players - 1;
                if (opponents < 1)
                {
                    continue;
                }

                MissionDef mission = SkirmishBuilder.Build(database, map.MissionId, "lacedaemonians", "normal", opponents, 0);
                Assert.Empty(database.ValidateMission(mission));
                Assert.Contains(mission.InitialBuildings, b => b.Owner == 1 && database.Building(b.Def).IsGate);
                Assert.True(mission.InitialBuildings.FindAll(b => b.Owner == 1 && database.Building(b.Def).IsWall).Count >= 8,
                    $"{map.MissionId}: AI base should keep walls even at full capacity.");
            }
        }

        /// <summary>The three factions expose complete buildable rosters, workers, heroes and support units.</summary>
        [Fact]
        public void ShouldExposePlayableRostersForAllThreeFactions()
        {
            GameDatabase database = TestWorld.Database();
            foreach (string faction in new[] { "lacedaemonians", "persians", "egyptians" })
            {
                Assert.NotEmpty(database.BuildableBuildings(faction));
                Assert.Contains(database.Units, u => u.Faction == faction && u.IsWorker);
                Assert.Contains(database.Units, u => u.Faction == faction && u.IsHero && u.HeroSkills.Count > 0);
                Assert.Contains(database.Units, u => u.Faction == faction && !string.IsNullOrEmpty(u.AbilityEffect));
                Assert.Equal(1, database.Buildings.Count(b => b.Faction == faction && b.Research && b.WorkerSlots >= 2));
            }

            Assert.Equal(3, database.Faction("egyptians").Name.En == "Egyptians" ? 3 : 0);
            Assert.Equal(4, database.Building("oasis").WorkerSlots);
            Assert.Equal(2, database.Building("sheepfold").WorkerSlots);
            Assert.Equal(3, database.Building("gold_refinery").WorkerSlots);
            Assert.True(database.Building("persian_barracks").Buildable);
            Assert.Equal("sacred_panther", database.Unit("priestess_of_bastet").AbilitySummon);
        }
        /// <summary>Documented worker slots, support assignments and base classes match the encyclopedia.</summary>
        [Fact]
        public void ShouldMatchDocumentedCapacitiesSupportAssignmentsAndClasses()
        {
            GameDatabase database = TestWorld.Database();

            Assert.Equal(3, database.Building("farm").WorkerSlots);
            Assert.Equal(4, database.Building("gold_sieve").WorkerSlots);
            Assert.Equal(2, database.Building("sheepfold").WorkerSlots);
            Assert.Equal(3, database.Building("gold_refinery").WorkerSlots);
            Assert.Equal(4, database.Building("oasis").WorkerSlots);

            Assert.Equal("lacedaemonians", database.Unit("mystery").Faction);
            Assert.Contains("mystery", database.Building("oracle").Trains);
            Assert.Equal("persians", database.Unit("healer").Faction);
            Assert.Contains("healer", database.Building("healers_hut").Trains);
            Assert.Equal(new[] { "fire_acolyte" }, database.Building("persian_ritual_hall").Trains);

            Assert.Equal("Spartiate", database.Unit("spartiate").Name.En);
            Assert.Equal("Espartiata", database.Unit("spartiate").Name.Es);
            Assert.Equal("egyptians", database.Unit("mighty_nadsez").Faction);
            Assert.Contains("mighty_nadsez", database.Building("egyptian_barracks").Trains);
        }

    }
}
