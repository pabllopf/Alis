//  --------------------------------------------------------------------------
//  File:TestingGroundsTests.cs
//  Alis Sample RTS - debug-only testing map catalog, roster and sandbox tests
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Sample.Ancient.Wars.Sparta.Game.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Missions
{
    /// <summary>Verifies the Debug-only testing grounds map and its full faction rosters.</summary>
    public class TestingGroundsTests
    {
        /// <summary>
        /// The factions
        /// </summary>
        private static readonly string[] Factions = { "lacedaemonians", "persians", "egyptians" };

        /// <summary>The testing grounds are listed and loadable only when compiled in Debug.</summary>
        [Fact]
        public void TestingGrounds_ShouldOnlyBeAvailableInDebugBuilds()
        {
#if DEBUG
            CustomMapInfo map = FrontEndCatalog.FindMapByTemplate(MissionCatalog.TestingGroundsId);
            Assert.NotNull(map);
            Assert.True(map.IsDebugOnly);
            Assert.False(map.IsSpecial);
            Assert.Equal(8, map.Players);
            Assert.True(map.IsUnlocked(new PlayerProfile()));
            Assert.Contains(FrontEndCatalog.AllMaps, entry => entry.MissionId == MissionCatalog.TestingGroundsId);
            Assert.NotNull(MissionCatalog.FindCustomTemplate(MissionCatalog.TestingGroundsId));
            Assert.True(MissionCatalog.HasTemplate(MissionCatalog.TestingGroundsId));
#else
            Assert.Empty(FrontEndCatalog.DebugMaps);
            Assert.Null(FrontEndCatalog.FindMapByTemplate(MissionCatalog.TestingGroundsId));
            Assert.Null(MissionCatalog.FindCustomTemplate(MissionCatalog.TestingGroundsId));
            Assert.False(MissionCatalog.HasTemplate(MissionCatalog.TestingGroundsId));
            Assert.DoesNotContain(FrontEndCatalog.AllMaps, entry => entry.MissionId == MissionCatalog.TestingGroundsId);
            GameDatabase db = TestWorld.Database();
            MissionDef fallback = SkirmishBuilder.Build(db, MissionCatalog.TestingGroundsId, "lacedaemonians", "normal", 0, 0);
            Assert.Equal("mountain_pass", fallback.Map.MapId);
#endif
        }

        /// <summary>Every playable faction receives all buildings, units and unlocked options on the testing grounds.</summary>
        [Theory]
        [InlineData("lacedaemonians")]
        [InlineData("persians")]
        [InlineData("egyptians")]
        public void TestingGrounds_ShouldStockEveryBuildingUnitAndOptionForEachFaction(string faction)
        {
#if DEBUG
            GameDatabase db = TestWorld.Database();
            MissionDef mission = SkirmishBuilder.Build(db, MissionCatalog.TestingGroundsId, faction, "normal", 0, 0);
            Assert.Empty(db.ValidateMission(mission));
            Assert.Equal(faction, mission.Players[0].Faction);
            Assert.True(mission.Players[0].Human);
            Assert.True(mission.Players[0].Gold >= 5000);
            Assert.True(mission.Players[0].Wood >= 5000);
            Assert.True(mission.Players[0].Food >= 5000);

            HashSet<string> expectedBuildings = new HashSet<string>(db.Buildings.Where(b => b.Faction == faction).Select(b => b.Id));
            List<StartBuildingDef> humanBuildings = mission.InitialBuildings.Where(b => b.Owner == 0).ToList();
            Assert.Equal(expectedBuildings.Count, humanBuildings.Count);
            Assert.True(expectedBuildings.SetEquals(humanBuildings.Select(b => b.Def)));
            Assert.All(humanBuildings.GroupBy(b => b.Def), group => Assert.Single(group));
            const int safeMargin = 6;
            foreach (StartBuildingDef start in humanBuildings)
            {
                BuildingDef def = db.Building(start.Def);
                Assert.True(start.Col >= safeMargin && start.Row >= safeMargin,
                    $"{faction}: {def.Id} is too close to the top/left testing map edge at ({start.Col},{start.Row}).");
                Assert.True(start.Col + def.Width <= mission.Map.Width - safeMargin &&
                            start.Row + def.Height <= mission.Map.Height - safeMargin,
                    $"{faction}: {def.Id} is too close to the bottom/right testing map edge.");
            }

            HashSet<string> expectedUnits = new HashSet<string>(db.Units.Where(u => u.Faction == faction).Select(u => u.Id));
            List<StartUnitDef> humanUnits = mission.InitialUnits.Where(u => u.Owner == 0).ToList();
            Assert.True(expectedUnits.SetEquals(humanUnits.Select(u => u.Def)));
            foreach (StartUnitDef start in humanUnits)
            {
                UnitDef def = db.Unit(start.Def);
                int col = (int) MathF.Floor(start.X);
                int row = (int) MathF.Floor(start.Y);
                char terrain = mission.Map.Tiles[row][col];
                Assert.True(def.IsNaval ? terrain == '~' : terrain == '.' || terrain == ',' || terrain == 'f',
                    $"{faction}: {def.Id} was placed on invalid terrain '{terrain}' at ({col},{row}).");
                Assert.True(col >= safeMargin && row >= safeMargin &&
                            col < mission.Map.Width - safeMargin && row < mission.Map.Height - safeMargin,
                    $"{faction}: {def.Id} is too close to a testing map edge at ({col},{row}).");
            }

            foreach (NodeDef node in mission.Nodes)
            {
                Assert.True(node.Col >= safeMargin && node.Row >= safeMargin &&
                            node.Col < mission.Map.Width - safeMargin && node.Row < mission.Map.Height - safeMargin,
                    $"{faction}: {node.Kind} node is too close to a testing map edge at ({node.Col},{node.Row}).");
            }

            SimWorld world = SimWorld.Create(db, mission, 20261223UL);
            Assert.Equal(expectedBuildings.Count, world.Buildings.Count(b => b.OwnerId == 0 && b.Complete));
            foreach (string buildingId in expectedBuildings)
            {
                Assert.Contains(world.Buildings, b => b.OwnerId == 0 && b.DefId == buildingId && b.Complete);
            }

            foreach (string unitId in expectedUnits)
            {
                Assert.Contains(world.Units, u => u.OwnerId == 0 && u.DefId == unitId && !u.IsDead);
            }

            foreach (Unit crewed in world.Units.Where(u => u.OwnerId == 0 && u.Def.CrewRequired > 0))
            {
                Assert.True(world.HasEnoughCrew(crewed), $"{faction}: {crewed.DefId} should start crewed.");
            }

            PlayerState player = world.Player(0);
            world.UnlockAllContentForTesting(player);
            Assert.Equal(db.Techs.Count, player.Techs.Count);
            Assert.Equal(db.Equipment.Count, player.AvailableEquipment.Count);
            Assert.Equal(db.Equipment.Count, player.CraftedEquipment.Count);
            List<BuildingDef> unlockedBuildings = world.GetUnlockedBuildings(player);
            foreach (BuildingDef buildable in db.BuildableBuildings(faction))
            {
                Assert.Contains(unlockedBuildings, b => b.Id == buildable.Id);
            }

            foreach (string gated in CampaignRewardCatalog.AllGatedUnitIds())
            {
                if (db.Unit(gated).Faction == faction)
                {
                    Assert.True(world.IsUnitUnlocked(player, gated), $"{faction}: {gated} should be unlocked for testing.");
                }
            }

            TestWorld.Run(world, 1f);
            Assert.False(world.Ended);
#endif
        }

        /// <summary>The sandbox lasts effectively forever without opponents, fills all eight seats and stays deterministic.</summary>
        [Fact]
        public void TestingGrounds_ShouldRunEndlessDeterministicSandboxAndFullBattle()
        {
#if DEBUG
            GameDatabase db = TestWorld.Database();
            MissionDef first = SkirmishBuilder.Build(db, MissionCatalog.TestingGroundsId, "persians", "normal", 0, 0);
            MissionDef second = SkirmishBuilder.Build(db, MissionCatalog.TestingGroundsId, "persians", "normal", 0, 0);
            Assert.Empty(db.ValidateMission(first));
            Assert.Equal("map.testing_grounds.name", first.Name.Key);
            ObjectiveDef survive = first.Objectives.Single(o => o.Kind == "SurviveTime" && o.Primary);
            Assert.True(survive.Amount >= 3600f);
            Assert.Equal("skirmish.objective.testing_grounds", survive.Text.Key);

            SimWorld a = SimWorld.Create(db, first, 20261223UL);
            SimWorld b = SimWorld.Create(db, second, 20261223UL);
            TestWorld.Run(a, 2f);
            TestWorld.Run(b, 2f);
            Assert.False(a.Ended);
            Assert.Equal(SimHash.ComputeHex(a), SimHash.ComputeHex(b));

            MissionDef full = SkirmishBuilder.Build(db, MissionCatalog.TestingGroundsId, "lacedaemonians", "hard", 7, 0);
            Assert.Empty(db.ValidateMission(full));
            Assert.Equal(8, full.Players.Count);
            Assert.Equal(7, full.Ais.Count);
            foreach (StartBuildingDef start in full.InitialBuildings)
            {
                BuildingDef def = db.Building(start.Def);
                Assert.True(start.Col >= 4 && start.Row >= 4 &&
                            start.Col + def.Width <= full.Map.Width - 4 && start.Row + def.Height <= full.Map.Height - 4,
                    $"Testing base building {def.Id} is too close to a map edge at ({start.Col},{start.Row}).");
            }
            SimWorld fullWorld = SimWorld.Create(db, full, 99UL);
            TestWorld.Run(fullWorld, 1f);
            Assert.False(fullWorld.Ended);
#endif
        }
    }
}
