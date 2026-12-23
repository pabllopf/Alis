//  --------------------------------------------------------------------------
//  File:CampaignTests.cs
//  Tests for campaign chains, unlock logic, distinct maps and the skirmish builder
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Sample.Ancient.Wars.Sparta.Game.Core;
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

        /// <summary>Campaigns and custom maps cover twelve distinct 2D layouts with unique terrain.</summary>
        [Fact]
        public void ShouldUseAtLeastFiveDistinctMapLayouts()
        {
            Assert.Equal(GameBuild.IsDebug ? 13 : 12, FrontEndCatalog.DistinctCustomMapCount());
            HashSet<string> layouts = new HashSet<string>();
            HashSet<string> mapIds = new HashSet<string>();
            foreach (MissionInfo info in MissionCatalog.Missions)
            {
                MissionDef mission = GameDatabase.LoadMission(info.Id);
                layouts.Add(mission.Map.Width + "x" + mission.Map.Height + ":" + string.Join("|", mission.Map.Tiles));
                mapIds.Add(mission.Map.MapId);
            }

            Assert.Equal(12, layouts.Count);
            Assert.Equal(12, mapIds.Count);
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

        /// <summary>Multiplayer skirmishes place every human and AI seat on all maps with shared or hostile teams.</summary>
        [Fact]
        public void ShouldBuildMultiHumanSkirmishesForEveryMap()
        {
            GameDatabase db = TestWorld.Database();
            string[] factions = { "lacedaemonians", "persians", "egyptians" };
            for (int mapIndex = 0; mapIndex < FrontEndCatalog.Maps.Length; mapIndex++)
            {
                CustomMapInfo map = FrontEndCatalog.Maps[mapIndex];
                int humans = Math.Min(4, map.Players);
                int ai = map.Players >= 6 ? 2 : 0;
                if (map.Players == 8)
                {
                    ai = 4;
                }

                List<SkirmishSeat> seats = new List<SkirmishSeat>();
                for (int i = 0; i < humans; i++)
                {
                    seats.Add(new SkirmishSeat
                    {
                        OwnerId = i,
                        Name = "Human " + (i + 1),
                        FactionId = factions[i % factions.Length],
                        Team = i < Math.Min(2, humans) ? 1 : 2,
                        IsHuman = true
                    });
                }

                for (int i = 0; i < ai; i++)
                {
                    int owner = humans + i;
                    seats.Add(new SkirmishSeat
                    {
                        OwnerId = owner,
                        FactionId = factions[(owner + 1) % factions.Length],
                        Team = 2,
                        IsAi = true
                    });
                }

                MissionDef mission = SkirmishBuilder.BuildMultiplayer(db, map.MissionId, mapIndex % 2 == 0 ? "normal" : "hard", seats);
                Assert.Empty(db.ValidateMission(mission));
                Assert.Equal(seats.Count, mission.Players.Count);
                Assert.Equal(ai, mission.Ais.Count);
                Assert.Equal(ai, mission.Ais.Select(a => a.Owner).Distinct().Count());
                Assert.Equal(Math.Min(2, humans), mission.Objectives.Count(o => o.Kind == "ProtectBuilding" && o.Primary));
                Assert.Equal(seats.Count - Math.Min(2, humans), mission.Objectives.Count(o => o.Kind == "DestroyAll" && o.Primary));
                Assert.Contains(mission.Objectives, o => !o.Primary && o.Kind == "CollectResource" && o.Resource == "gold");
                Assert.Equal(seats.Count, mission.InitialBuildings
                    .Where(b => b.Def == "acropolis" || b.Def == "tachara" || b.Def == "pharaohs_house")
                    .Select(b => b.Owner).Distinct().Count());
                for (int owner = 0; owner < seats.Count; owner++)
                {
                    Assert.Contains(mission.InitialBuildings, b => b.Owner == owner &&
                        (b.Def == "barracks" || b.Def == "persian_barracks" || b.Def == "egyptian_barracks"));
                }

                SimWorld first = SimWorld.Create(db, mission, 777UL);
                SimWorld second = SimWorld.Create(db, mission, 777UL);
                Assert.Equal(seats.Count, first.Players.Count);
                Assert.Equal(ai, first.Ais.Count);
                first.SetLocalPlayer(seats[Math.Min(1, seats.Count - 1)].OwnerId);
                Assert.Equal(seats[Math.Min(1, seats.Count - 1)].OwnerId, first.LocalPlayerId);
                Assert.Equal(0, first.HumanPlayerId);
                first.StepMany(3);
                second.StepMany(3);
                Assert.Equal(SimHash.ComputeHex(first), SimHash.ComputeHex(second));
            }
        }

        /// <summary>Four humans and allied-only battles handle team objectives and local victory perspective.</summary>
        [Fact]
        public void ShouldBuildFourHumanBattleAndAlliedObjectives()
        {
            GameDatabase db = TestWorld.Database();
            SkirmishSeat[] coOp =
            {
                new SkirmishSeat { OwnerId = 0, Name = "Host", FactionId = "lacedaemonians", Team = 1, IsHuman = true },
                new SkirmishSeat { OwnerId = 1, Name = "Guest 1", FactionId = "persians", Team = 1, IsHuman = true },
                new SkirmishSeat { OwnerId = 2, Name = "Guest 2", FactionId = "egyptians", Team = 1, IsHuman = true },
                new SkirmishSeat { OwnerId = 3, Name = "Guest 3", FactionId = "lacedaemonians", Team = 1, IsHuman = true }
            };
            MissionDef coOpMission = SkirmishBuilder.BuildMultiplayer(db, "sparta_islands", "normal", coOp);
            Assert.Empty(db.ValidateMission(coOpMission));
            Assert.Equal(4, coOpMission.Objectives.Count(o => o.Kind == "ProtectBuilding" && o.Primary));
            Assert.Contains(coOpMission.Objectives, o => o.Kind == "SurviveTime" && o.Primary);
            Assert.Empty(coOpMission.Ais);
            SimWorld world = SimWorld.Create(db, coOpMission, 42UL);
            for (int owner = 0; owner < 4; owner++)
            {
                Assert.True(world.Players[owner].IsHuman);
                world.SetLocalPlayer(owner);
                Assert.Equal(owner, world.LocalPlayerId);
                Assert.False(world.LocalVictory);
            }

            world.SetLocalPlayer(1);
            Assert.Throws<ArgumentOutOfRangeException>(() => world.SetLocalPlayer(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => world.SetLocalPlayer(99));
            TestWorld.Run(world, 1f);
            Assert.False(world.Ended);

            SkirmishSeat[] duel =
            {
                new SkirmishSeat { OwnerId = 0, Name = "Host", FactionId = "lacedaemonians", Team = 1, IsHuman = true },
                new SkirmishSeat { OwnerId = 1, Name = "Rival", FactionId = "persians", Team = 2, IsHuman = true }
            };
            MissionDef duelMission = SkirmishBuilder.BuildMultiplayer(db, "thermopylae", "easy", duel);
            Assert.Empty(db.ValidateMission(duelMission));
            Assert.Single(duelMission.Objectives.Where(o => o.Kind == "ProtectBuilding" && o.Primary));
            Assert.Single(duelMission.Objectives.Where(o => o.Kind == "DestroyAll" && o.Primary));
            Assert.DoesNotContain(duelMission.Objectives, o => o.Kind == "SurviveTime");

            SkirmishSeat[] freeForAll =
            {
                new SkirmishSeat { OwnerId = 0, Name = "Host", FactionId = "egyptians", Team = 0, IsHuman = true },
                new SkirmishSeat { OwnerId = 1, Name = "Guest", FactionId = "persians", Team = 0, IsHuman = true }
            };
            MissionDef freeMission = SkirmishBuilder.BuildMultiplayer(db, "sparta_islands", "normal", freeForAll);
            Assert.Empty(db.ValidateMission(freeMission));
            Assert.Single(freeMission.Objectives.Where(o => o.Kind == "ProtectBuilding" && o.Primary));
            Assert.Single(freeMission.Objectives.Where(o => o.Kind == "DestroyAll" && o.Primary));
            Assert.DoesNotContain(freeMission.Objectives, o => o.Kind == "SurviveTime");
        }

        /// <summary>Multiplayer builder validates database, seats, owner ids, faction and human requirements.</summary>
        [Fact]
        public void ShouldValidateMultiplayerBuilderArguments()
        {
            GameDatabase db = TestWorld.Database();
            SkirmishSeat human = new SkirmishSeat { OwnerId = 0, Name = "Host", FactionId = "lacedaemonians", IsHuman = true };
            Assert.Throws<ArgumentNullException>(() => SkirmishBuilder.BuildMultiplayer(null, "sparta_islands", "normal", new[] { human }));
            Assert.Throws<ArgumentException>(() => SkirmishBuilder.BuildMultiplayer(db, "sparta_islands", "normal", null));
            Assert.Throws<ArgumentException>(() => SkirmishBuilder.BuildMultiplayer(db, "sparta_islands", "normal", Array.Empty<SkirmishSeat>()));
            Assert.Throws<ArgumentException>(() => SkirmishBuilder.BuildMultiplayer(db, "sparta_islands", "normal", new SkirmishSeat[] { null }));
            SkirmishSeat[] tooMany = new SkirmishSeat[SkirmishBuilder.MaxPlayers + 1];
            for (int i = 0; i < tooMany.Length; i++)
            {
                tooMany[i] = new SkirmishSeat { OwnerId = i, FactionId = "lacedaemonians", IsHuman = i == 0 };
            }

            Assert.Throws<ArgumentException>(() => SkirmishBuilder.BuildMultiplayer(db, "sparta_islands", "normal", tooMany));
            SkirmishSeat[] nonContiguous =
            {
                new SkirmishSeat { OwnerId = 0, FactionId = "lacedaemonians", IsHuman = true },
                new SkirmishSeat { OwnerId = 2, FactionId = "persians", IsAi = true }
            };
            Assert.Throws<ArgumentException>(() => SkirmishBuilder.BuildMultiplayer(db, "sparta_islands", "normal", nonContiguous));
            SkirmishSeat[] duplicateOwners =
            {
                new SkirmishSeat { OwnerId = 0, FactionId = "lacedaemonians", IsHuman = true },
                new SkirmishSeat { OwnerId = 0, FactionId = "persians", IsAi = true }
            };
            Assert.Throws<ArgumentException>(() => SkirmishBuilder.BuildMultiplayer(db, "sparta_islands", "normal", duplicateOwners));
            SkirmishSeat[] noHuman = { new SkirmishSeat { OwnerId = 0, FactionId = "persians", IsAi = true } };
            Assert.Throws<ArgumentException>(() => SkirmishBuilder.BuildMultiplayer(db, "sparta_islands", "normal", noHuman));
            SkirmishSeat[] badFaction =
            {
                new SkirmishSeat { OwnerId = 0, FactionId = "atlanteans", IsHuman = true }
            };
            Assert.Throws<ArgumentException>(() => SkirmishBuilder.BuildMultiplayer(db, "sparta_islands", "normal", badFaction));

            // Unknown map template falls back to the default while difficulty normalizes.
            SkirmishSeat[] defaults =
            {
                new SkirmishSeat { OwnerId = 0, FactionId = "", Team = -5, IsHuman = true },
                new SkirmishSeat { OwnerId = 1, FactionId = "persians", Team = 2, IsAi = true }
            };
            MissionDef fallback = SkirmishBuilder.BuildMultiplayer(db, "unknown-map", "impossible", defaults);
            Assert.Empty(db.ValidateMission(fallback));
            Assert.Equal(1, fallback.Ais.Count);
            Assert.Equal("normal", fallback.Ais[0].Difficulty);
            Assert.Equal(0, fallback.Players[0].Team);
            Assert.Equal("lacedaemonians", fallback.Players[0].Faction);
            Assert.Equal("persians", fallback.Players[1].Faction);

            // Maximum eight-seat mission fills a large map with one human and seven AI seats.
            List<SkirmishSeat> full = new List<SkirmishSeat>();
            for (int i = 0; i < SkirmishBuilder.MaxPlayers; i++)
            {
                full.Add(new SkirmishSeat
                {
                    OwnerId = i,
                    Name = i == 0 ? "Host" : string.Empty,
                    FactionId = i % 3 == 0 ? "lacedaemonians" : i % 3 == 1 ? "persians" : "egyptians",
                    Team = i == 0 ? 1 : 2,
                    IsHuman = i == 0,
                    IsAi = i > 0
                });
            }

            MissionDef eight = SkirmishBuilder.BuildMultiplayer(db, "egypt_desert", "hard", full);
            Assert.Empty(db.ValidateMission(eight));
            Assert.Equal(8, eight.Players.Count);
            Assert.Equal(7, eight.Ais.Count);
            Assert.Equal(7, eight.Objectives.Count(o => o.Kind == "DestroyAll"));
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
