//  --------------------------------------------------------------------------
//  File:CampaignTests.cs
//  Tests for campaign chains, unlock logic, distinct maps and the skirmish builder
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Missions
{
    /// <summary>Covers campaign chains, unlock progression, own maps and configurable skirmishes.</summary>
    public class CampaignTests
    {
        /// <summary>Each of the three campaigns exposes four chained missions with matching factions.</summary>
        [Fact]
        public void ShouldExposeFourMissionChainsPerCampaign()
        {
            GameDatabase db = TestWorld.Database();
            for (int campaign = 0; campaign < 3; campaign++)
            {
                List<MissionInfo> chain = MissionCatalog.MissionsForCampaign(campaign);
                Assert.Equal(4, chain.Count);
                Assert.Equal(0, chain[0].Order);
                Assert.Equal(3, chain[3].Order);
                Assert.Equal(FrontEndCatalog.Campaigns[campaign].MissionId, chain[0].Id);
                foreach (MissionInfo info in chain)
                {
                    Assert.Equal(campaign, info.Campaign);
                    Assert.False(string.IsNullOrEmpty(info.File));
                    MissionDef mission = GameDatabase.LoadMission(info.Id);
                    Assert.Empty(db.ValidateMission(mission));
                    Assert.Equal(FrontEndCatalog.FactionIdForCampaign(campaign), mission.Players[0].Faction);
                    Assert.Equal(info.Id, mission.Id);
                }
            }
        }

        /// <summary>Missions unlock sequentially when the previous one is completed.</summary>
        [Fact]
        public void ShouldUnlockNextMissionOnlyAfterPreviousCompletion()
        {
            List<string> completed = new List<string>();
            List<MissionInfo> chain = MissionCatalog.MissionsForCampaign(0);
            Assert.True(MissionCatalog.IsUnlocked(completed, chain[0].Id));
            Assert.False(MissionCatalog.IsUnlocked(completed, chain[1].Id));
            Assert.False(MissionCatalog.IsUnlocked(completed, chain[2].Id));
            Assert.Null(MissionCatalog.PreviousMission(chain[0].Id));
            Assert.Equal(chain[1].Id, MissionCatalog.NextMission(chain[0].Id).Id);

            completed.Add(chain[0].Id);
            Assert.True(MissionCatalog.IsUnlocked(completed, chain[1].Id));
            Assert.False(MissionCatalog.IsUnlocked(completed, chain[2].Id));
            completed.Add(chain[1].Id);
            Assert.True(MissionCatalog.IsUnlocked(completed, chain[2].Id));
            Assert.Equal(chain[3].Id, MissionCatalog.NextMission(chain[2].Id).Id);
            completed.Add(chain[2].Id);
            Assert.True(MissionCatalog.IsUnlocked(completed, chain[3].Id));
            Assert.Null(MissionCatalog.NextMission(chain[3].Id));
        }

        /// <summary>Campaigns and custom maps cover at least five distinct 2D layouts.</summary>
        [Fact]
        public void ShouldUseAtLeastFiveDistinctMapLayouts()
        {
            Assert.True(FrontEndCatalog.DistinctCustomMapCount() >= 5);
            HashSet<string> layouts = new HashSet<string>();
            foreach (MissionInfo info in MissionCatalog.Missions)
            {
                MissionDef mission = GameDatabase.LoadMission(info.Id);
                layouts.Add(mission.Map.Width + "x" + mission.Map.Height + ":" + string.Join("|", mission.Map.Tiles));
            }

            Assert.True(layouts.Count >= 5, $"Expected five distinct layouts but found {layouts.Count}.");
        }

        /// <summary>Skirmish builder creates validated missions up to each map capacity (2-8 players) for every faction.</summary>
        [Fact]
        public void ShouldBuildValidatedSkirmishMissionsUpToMapCapacity()
        {
            GameDatabase db = TestWorld.Database();
            string[] factions = { "lacedaemonians", "persians", "egyptians" };
            string[] templates = FrontEndCatalog.Maps.Select(m => m.MissionId).Distinct().ToArray();
            Assert.True(templates.Length >= 5);

            foreach (string template in templates)
            {
                int capacity = FrontEndCatalog.Maps.Where(m => m.MissionId == template).Max(m => m.Players);
                int maxOpponents = Math.Min(SkirmishBuilder.MaxPlayers - 1, capacity - 1);
                foreach (string faction in factions)
                {
                    for (int opponents = 0; opponents <= maxOpponents; opponents++)
                    {
                        int open = capacity - 1 - opponents;
                        MissionDef mission = SkirmishBuilder.Build(db, template, faction, "hard", opponents, open);
                        Assert.Empty(db.ValidateMission(mission));
                        Assert.Equal(capacity, mission.Players.Count);
                        Assert.Equal(faction, mission.Players[0].Faction);
                        Assert.True(mission.Players[0].Human);
                        Assert.Equal(opponents, mission.Ais.Count);
                        Assert.Equal(opponents, mission.Ais.Select(a => a.Owner).Distinct().Count());
                        Assert.Contains(mission.Objectives, o => o.Kind == "ProtectBuilding" && o.Primary);
                        Assert.Equal(1 + opponents, mission.InitialBuildings.Where(b => b.Def == "acropolis" || b.Def == "tachara" || b.Def == "pharaohs_house").Select(b => b.Owner).Distinct().Count());
                        if (opponents == 0)
                        {
                            Assert.Contains(mission.Objectives, o => o.Kind == "SurviveTime" && o.Primary);
                        }
                        else
                        {
                            Assert.Equal(opponents, mission.Objectives.Count(o => o.Kind == "DestroyAll" && o.Primary));
                        }
                    }
                }
            }
        }

        /// <summary>The nine documented maps expose their original capacities and all seats can be filled with AI.</summary>
        [Fact]
        public void ShouldBuildFullAiBattlesForEveryDocumentedMapCapacity()
        {
            GameDatabase db = TestWorld.Database();
            int[] expectedCapacities = { 8, 8, 6, 4, 4, 4, 2, 2, 2 };
            Assert.Equal(expectedCapacities.Length, FrontEndCatalog.Maps.Length);
            for (int i = 0; i < FrontEndCatalog.Maps.Length; i++)
            {
                CustomMapInfo map = FrontEndCatalog.Maps[i];
                Assert.Equal(expectedCapacities[i], map.Players);
                int opponents = map.Players - 1;
                MissionDef mission = SkirmishBuilder.Build(db, map.MissionId, "lacedaemonians", "normal", opponents, 0,
                    Enumerable.Repeat("persians", opponents).ToArray(), 0, Enumerable.Repeat(0, opponents).ToArray());
                Assert.Empty(db.ValidateMission(mission));
                Assert.Equal(map.Players, mission.Players.Count);
                Assert.Equal(opponents, mission.Ais.Count);
                Assert.Equal(opponents, mission.Objectives.Count(o => o.Kind == "DestroyAll"));
                Assert.Equal(map.Players, mission.InitialBuildings
                    .Where(b => b.Def == "acropolis" || b.Def == "tachara" || b.Def == "pharaohs_house")
                    .Select(b => b.Owner).Distinct().Count());
                for (int owner = 0; owner < map.Players; owner++)
                {
                    Assert.Contains(mission.InitialBuildings, b => b.Owner == owner &&
                        (b.Def == "barracks" || b.Def == "persian_barracks" || b.Def == "egyptian_barracks"));
                }
            }
        }

        /// <summary>Skirmish worlds start with multiple AI directors and run without errors, including eight-player battles.</summary>
        [Fact]
        public void ShouldCreateWorldWithMultipleAiDirectorsForSkirmish()
        {
            GameDatabase db = TestWorld.Database();
            MissionDef mission = SkirmishBuilder.Build(db, "persia_plain", "egyptians", "normal", 2, 1);
            SimWorld world = SimWorld.Create(db, mission, 99UL);

            Assert.Equal(4, world.Players.Count);
            Assert.Equal(2, world.Ais.Count);
            Assert.NotNull(world.Ai);
            Assert.True(world.Players[0].IsHuman);
            Assert.True(world.Buildings.Any(b => b.OwnerId == 0));
            Assert.True(world.Buildings.Any(b => b.OwnerId == 1));
            Assert.True(world.Buildings.Any(b => b.OwnerId == 2));
            TestWorld.Run(world, 3f);
            Assert.False(world.Ended);

            MissionDef eight = SkirmishBuilder.Build(db, "sparta_islands", "lacedaemonians", "normal", 7, 0);
            SimWorld eightWorld = SimWorld.Create(db, eight, 123UL);
            Assert.Equal(8, eightWorld.Players.Count);
            Assert.Equal(7, eightWorld.Ais.Count);
            for (int owner = 0; owner < 8; owner++)
            {
                Assert.Contains(eightWorld.Buildings, b => b.OwnerId == owner && b.Complete);
            }

            TestWorld.Run(eightWorld, 1f);
            Assert.False(eightWorld.Ended);

            MissionDef solo = SkirmishBuilder.Build(db, "thermopylae", "lacedaemonians", "easy", 0, 2);
            SimWorld sandbox = SimWorld.Create(db, solo, 7UL);
            Assert.Empty(sandbox.Ais);
            Assert.Null(sandbox.Ai);
            TestWorld.Run(sandbox, 3f);
            Assert.False(sandbox.Ended);
        }

        /// <summary>Front-end catalog maps every campaign mission to its campaign index.</summary>
        [Fact]
        public void ShouldMapNewMissionsToTheirCampaignIndex()
        {
            Assert.Equal(0, FrontEndCatalog.CampaignIndexForMission("sparta_coast"));
            Assert.Equal(0, FrontEndCatalog.CampaignIndexForMission("sparta_islands"));
            Assert.Equal(1, FrontEndCatalog.CampaignIndexForMission("persia_coast"));
            Assert.Equal(2, FrontEndCatalog.CampaignIndexForMission("egypt_desert"));
            Assert.Equal("lacedaemonians", FrontEndCatalog.FactionIdForCampaign(0));
            Assert.Equal("persians", FrontEndCatalog.FactionIdForCampaign(1));
            Assert.Equal("egyptians", FrontEndCatalog.FactionIdForCampaign(2));
            foreach (CustomMapInfo map in FrontEndCatalog.Maps)
            {
                Assert.False(string.IsNullOrEmpty(map.MissionId));
                Assert.InRange(map.SuggestedFaction, 0, 2);
            }
        }
    }
}
