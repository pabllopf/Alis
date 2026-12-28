//  --------------------------------------------------------------------------
//  File:CampaignStarsTests.cs
//  Alis Sample RTS - campaign stars, rewards, special maps and gated units
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using System.Linq;
using Alis.Sample.Ancient.Wars.Sparta.Game.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Missions
{
    /// <summary>Tests mission star ratings, profile progression and campaign reward unlocks.</summary>
    public class CampaignStarsTests
    {
        /// <summary>
        /// Objectives the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="primary">The primary</param>
        /// <param name="kind">The kind</param>
        /// <param name="state">The state</param>
        /// <param name="building">The building</param>
        /// <param name="owner">The owner</param>
        /// <returns>The objective runtime</returns>
        private static ObjectiveRuntime Objective(string id, bool primary, string kind, ObjectiveState state, string building = "", int owner = 0)
        {
            return new ObjectiveRuntime
            {
                Def = new ObjectiveDef { Id = id, Primary = primary, Kind = kind, Building = building, Owner = owner },
                State = state
            };
        }

        /// <summary>
        /// Rewards the mission
        /// </summary>
        /// <returns>The mission</returns>
        private static MissionDef RewardMission()
        {
            MissionDef mission = TestWorld.FlatMission();
            mission.InitialBuildings.RemoveAll(b => b.Owner == 1);
            mission.Objectives.Clear();
            mission.Objectives.Add(new ObjectiveDef
            {
                Id = "take_camp",
                Primary = true,
                Kind = "DestroyAll",
                Building = "tachara",
                Owner = 1,
                Text = new LocalizedText("Take the camp", "Toma el campamento", "Prendre le camp")
            });
            mission.Objectives.Add(new ObjectiveDef
            {
                Id = "hold_home",
                Primary = true,
                Kind = "ProtectBuilding",
                Building = "acropolis",
                Owner = 0,
                Text = new LocalizedText("Hold home", "Defiende el hogar", "Défendre le foyer")
            });
            mission.Objectives.Add(new ObjectiveDef
            {
                Id = "war_chest",
                Primary = false,
                Kind = "CollectResource",
                Resource = "gold",
                Amount = 1f,
                Owner = 0,
                Text = new LocalizedText("Gather gold", "Reúne oro", "Récolter de l’or")
            });
            return mission;
        }

        /// <summary>Stars follow completed tasks: full completion is 3, partial victory fewer, defeat zero.</summary>
        [Fact]
        public void MissionStars_ShouldRewardCompletedTasksUpToMaximum()
        {
            ObjectiveRuntime[] allPendingThreeDestroy =
            {
                Objective("a", true, "DestroyAll", ObjectiveState.Pending),
                Objective("b", true, "DestroyAll", ObjectiveState.Pending),
                Objective("c", false, "CollectResource", ObjectiveState.Pending)
            };
            Assert.Equal(0, MissionStars.Evaluate(false, allPendingThreeDestroy));
            Assert.Equal(1, MissionStars.Evaluate(true, allPendingThreeDestroy));

            allPendingThreeDestroy[0].State = ObjectiveState.Completed;
            Assert.Equal(1, MissionStars.Evaluate(true, allPendingThreeDestroy));
            Assert.Equal(1, MissionStars.CompletedTasks(true, allPendingThreeDestroy));

            allPendingThreeDestroy[1].State = ObjectiveState.Completed;
            Assert.Equal(2, MissionStars.Evaluate(true, allPendingThreeDestroy));

            allPendingThreeDestroy[2].State = ObjectiveState.Completed;
            Assert.Equal(3, MissionStars.Evaluate(true, allPendingThreeDestroy));
            Assert.Equal(3, MissionStars.Max);
            Assert.Equal("***", MissionStars.Glyphs(3));
            Assert.Equal("*--", MissionStars.Glyphs(1));
            Assert.Equal("---", MissionStars.Glyphs(0));
        }

        /// <summary>A surviving ProtectBuilding counts as fulfilled, so a victory without the secondary earns 2 stars.</summary>
        [Fact]
        public void MissionStars_ShouldCountSurvivingProtectionAndAwardEventRating()
        {
            ObjectiveRuntime[] objectives =
            {
                Objective("take_camp", true, "DestroyAll", ObjectiveState.Completed),
                Objective("hold_home", true, "ProtectBuilding", ObjectiveState.Pending, "acropolis"),
                Objective("war_chest", false, "CollectResource", ObjectiveState.Pending)
            };
            Assert.Equal(2, MissionStars.CompletedTasks(true, objectives));
            Assert.Equal(2, MissionStars.Evaluate(true, objectives));
            objectives[2].State = ObjectiveState.Completed;
            Assert.Equal(3, MissionStars.Evaluate(true, objectives));

            GameDatabase db = TestWorld.Database();
            SimWorld withoutSecondary = SimWorld.Create(db, RewardMission(), 11UL);
            withoutSecondary.DrainEvents();
            Assert.True(TestWorld.RunUntil(withoutSecondary, () => withoutSecondary.Ended, 1f));
            MissionEndedEvent partial = withoutSecondary.DrainEvents().OfType<MissionEndedEvent>().Single();
            Assert.True(partial.Victory);
            Assert.Equal(2, partial.Stars);
            Assert.Equal(2, partial.CompletedTasks);
            Assert.Equal(3, partial.TotalTasks);
            Assert.Equal(2, withoutSecondary.Mission.Stars);

            SimWorld withSecondary = SimWorld.Create(db, RewardMission(), 11UL);
            withSecondary.Player(0).TotalGoldCollected = 5f;
            withSecondary.DrainEvents();
            Assert.True(TestWorld.RunUntil(withSecondary, () => withSecondary.Ended, 1f));
            MissionEndedEvent perfect = withSecondary.DrainEvents().OfType<MissionEndedEvent>().Single();
            Assert.Equal(3, perfect.Stars);
            Assert.Equal(3, perfect.CompletedTasks);
        }

        /// <summary>Only a mission with at least one star unlocks the next mission in its campaign.</summary>
        [Fact]
        public void MissionCatalog_ShouldGateNextMissionOnAtLeastOneStar()
        {
            List<MissionInfo> chain = MissionCatalog.MissionsForCampaign(0);
            PlayerProfile profile = new PlayerProfile();
            Assert.True(MissionCatalog.IsUnlocked(profile, chain[0].Id));
            Assert.False(MissionCatalog.IsUnlocked(profile, chain[1].Id));

            profile.CompletedMissions.Add(chain[0].Id);
            profile.MissionBestStars[chain[0].Id] = 0;
            Assert.False(CampaignProgress.HasAtLeastOneStar(profile, chain[0].Id));
            Assert.False(MissionCatalog.IsUnlocked(profile, chain[1].Id));

            CampaignUnlockResult first = CampaignProgress.RecordVictory(profile, chain[0].Id, 1);
            Assert.Equal(1, first.BestStars);
            Assert.Equal(chain[1].Id, first.NextMissionId);
            Assert.True(MissionCatalog.IsUnlocked(profile, chain[1].Id));

            CampaignUnlockResult improved = CampaignProgress.RecordVictory(profile, chain[0].Id, 3);
            Assert.Equal(3, improved.BestStars);
            Assert.Equal(3, CampaignProgress.BestStars(profile, chain[0].Id));
            Assert.Null(improved.NextMissionId);

            CampaignUnlockResult replay = CampaignProgress.RecordVictory(profile, chain[0].Id, 1);
            Assert.Equal(3, replay.BestStars);
            Assert.Equal(3, CampaignProgress.BestStars(profile, chain[0].Id));
            Assert.Equal(1, profile.CompletedMissions.Count(id => id == chain[0].Id));
        }

        /// <summary>Completing a campaign unlocks its special map and special unit, leaving other campaigns locked.</summary>
        [Fact]
        public void CampaignProgress_ShouldUnlockSpecialMapAndUnitOnCampaignCompletion()
        {
            PlayerProfile profile = new PlayerProfile();
            List<MissionInfo> chain = MissionCatalog.MissionsForCampaign(0);
            CampaignUnlockResult last = null;
            for (int i = 0; i < chain.Count; i++)
            {
                last = CampaignProgress.RecordVictory(profile, chain[i].Id, i == chain.Count - 1 ? 2 : 1);
                if (i < chain.Count - 1)
                {
                    Assert.False(last.CampaignJustCompleted);
                    Assert.Empty(last.UnlockedSpecialMapIds);
                    Assert.Empty(last.UnlockedSpecialUnitIds);
                }
            }

            Assert.NotNull(last);
            Assert.True(last.CampaignJustCompleted);
            Assert.Contains("special_hot_gates", last.UnlockedSpecialMapIds);
            Assert.Contains("spartan_royal_guard", last.UnlockedSpecialUnitIds);
            Assert.Empty(last.UnlockedUniqueUnitIds);
            Assert.True(CampaignProgress.IsCampaignCompleted(profile, 0));
            Assert.False(CampaignProgress.IsCampaignCompleted(profile, 1));
            Assert.True(FrontEndCatalog.SpecialMaps[0].IsUnlocked(profile));
            Assert.False(FrontEndCatalog.SpecialMaps[1].IsUnlocked(profile));
            Assert.False(FrontEndCatalog.SpecialMaps[2].IsUnlocked(profile));
            Assert.True(CampaignProgress.IsSpecialMapUnlocked(profile, "special_hot_gates"));
            Assert.False(CampaignProgress.IsSpecialMapUnlocked(profile, "special_royal_road"));
            Assert.True(CampaignProgress.IsUnitUnlocked(profile, "spartan_royal_guard"));
            Assert.False(CampaignProgress.IsUnitUnlocked(profile, "persian_royal_cavalry"));
            Assert.False(CampaignProgress.IsUnitUnlocked(profile, "spartan_myrmidon"));
            Assert.Equal(new[] { "spartan_royal_guard" }, CampaignProgress.UnlockedUnitIds(profile));
        }

        /// <summary>Earning 3 stars in every campaign mission unlocks one unique unit per faction.</summary>
        [Fact]
        public void CampaignProgress_ShouldUnlockUniqueUnitsOnlyWhenEveryMissionHasThreeStars()
        {
            PlayerProfile profile = new PlayerProfile();
            for (int i = 0; i < MissionCatalog.Missions.Count - 1; i++)
            {
                CampaignProgress.RecordVictory(profile, MissionCatalog.Missions[i].Id, 3);
            }

            Assert.False(CampaignProgress.AreAllMissionsPerfect(profile));
            Assert.DoesNotContain(CampaignProgress.UnlockedUnitIds(profile), id => CampaignRewardCatalog.IsUniqueUnit(id));

            CampaignUnlockResult last = CampaignProgress.RecordVictory(profile, MissionCatalog.Missions[MissionCatalog.Missions.Count - 1].Id, 3);
            Assert.True(last.AllMissionsPerfectJustCompleted);
            Assert.Equal(3, last.UnlockedUniqueUnitIds.Count);
            foreach (CampaignRewardInfo reward in CampaignRewardCatalog.Campaigns)
            {
                Assert.Contains(reward.UniqueUnitId, last.UnlockedUniqueUnitIds);
                Assert.True(CampaignProgress.IsUnitUnlocked(profile, reward.UniqueUnitId));
                Assert.True(CampaignProgress.IsUnitUnlocked(profile, reward.SpecialUnitId));
                Assert.True(CampaignProgress.IsSpecialMapUnlocked(profile, reward.SpecialMapId));
            }

            List<string> unlocked = CampaignProgress.UnlockedUnitIds(profile);
            Assert.Equal(6, unlocked.Count);
            Assert.Equal(6, unlocked.Distinct().Count());
            Assert.Equal(36, CampaignProgress.TotalStars(profile));
            Assert.True(CampaignProgress.AreAllMissionsPerfect(profile));
        }

        /// <summary>Reward units exist per faction, are trained in the barracks and each special map builds valid skirmishes.</summary>
        [Fact]
        public void CampaignRewards_ShouldMapToValidatedUnitsMapsAndTemplates()
        {
            GameDatabase db = TestWorld.Database();
            Assert.Equal(3, CampaignRewardCatalog.Campaigns.Length);
            string[] barracks = { "barracks", "persian_barracks", "egyptian_barracks" };
            for (int i = 0; i < CampaignRewardCatalog.Campaigns.Length; i++)
            {
                CampaignRewardInfo reward = CampaignRewardCatalog.Campaigns[i];
                string faction = FrontEndCatalog.FactionIdForCampaign(i);
                UnitDef special = db.Unit(reward.SpecialUnitId);
                UnitDef unique = db.Unit(reward.UniqueUnitId);
                Assert.Equal(faction, special.Faction);
                Assert.Equal(faction, unique.Faction);
                Assert.Contains(special.Id, db.Building(barracks[i]).Trains);
                Assert.Contains(unique.Id, db.Building(barracks[i]).Trains);
                Assert.True(CampaignRewardCatalog.IsGatedUnit(special.Id));
                Assert.True(CampaignRewardCatalog.IsGatedUnit(unique.Id));
                Assert.True(CampaignRewardCatalog.IsUniqueUnit(unique.Id));
                Assert.False(CampaignRewardCatalog.IsUniqueUnit(special.Id));
                Assert.False(CampaignRewardCatalog.IsGatedUnit("hoplite"));
            }

            Assert.Equal(3, MissionCatalog.SpecialTemplates.Count);
            Assert.Equal(GameBuild.IsDebug ? 10 : 9, MissionCatalog.CustomTemplates.Count);
            Assert.Equal(GameBuild.IsDebug ? 13 : 12, FrontEndCatalog.AllMaps.Length);
            Assert.Equal(GameBuild.IsDebug ? 13 : 12, FrontEndCatalog.DistinctCustomMapCount());
            foreach (CustomMapInfo map in FrontEndCatalog.SpecialMaps)
            {
                Assert.True(map.IsSpecial);
                Assert.NotNull(MissionCatalog.FindSpecialTemplate(map.MissionId));
                MissionDef template = GameDatabase.LoadMission(map.MissionId);
                Assert.Empty(db.ValidateMission(template));
                Assert.True(template.Name.HasAllTranslations);
                Assert.True(template.Briefing.HasAllTranslations);
                MissionDef skirmish = SkirmishBuilder.Build(db, map.MissionId, "lacedaemonians", "normal", map.Players - 1, 0);
                Assert.Empty(db.ValidateMission(skirmish));
                Assert.Equal(map.Players, skirmish.Players.Count);
            }
        }

        /// <summary>Locked reward units cannot be trained until unlocked, and unlocks survive save/load deterministically.</summary>
        [Fact]
        public void SimWorld_ShouldGateRewardUnitsAndPersistUnlocks()
        {
            GameDatabase db = TestWorld.Database();
            SimWorld world = TestWorld.Create();
            PlayerState player = world.Player(0);
            player.Gold = 1000;
            player.Wood = 1000;
            player.Food = 1000;
            Building barracks = world.SpawnBuilding("barracks", 0, 8, 5, true);
            Assert.False(world.IsUnitUnlocked(player, "spartan_royal_guard"));
            Assert.True(world.IsUnitUnlocked(player, "hoplite"));

            world.Enqueue(new TrainUnitCommand { PlayerId = 0, BuildingId = barracks.Id, UnitDefId = "spartan_royal_guard" });
            world.Step();
            Assert.Empty(barracks.Queue);
            Assert.Contains(world.DrainEvents().OfType<AlertEvent>(), alert => alert.Key == "alert.unit_locked");

            Assert.True(world.UnlockUnitForPlayer(player, "spartan_royal_guard"));
            Assert.False(world.UnlockUnitForPlayer(player, "spartan_royal_guard"));
            Assert.False(world.UnlockUnitForPlayer(player, "persian_royal_cavalry"));
            world.Enqueue(new TrainUnitCommand { PlayerId = 0, BuildingId = barracks.Id, UnitDefId = "spartan_royal_guard" });
            world.Step();
            Assert.Single(barracks.Queue);

            Assert.True(world.UnlockUnitForPlayer(player, "spartan_myrmidon"));
            string json = SaveStore.SaveToJson(world, new SaveMetadata { MissionId = "test" }, out string hash);
            SimWorld loaded = SaveStore.LoadFromJson(json, db, out _);
            Assert.Equal(hash, SimHash.ComputeHex(loaded));
            Assert.True(loaded.IsUnitUnlocked(loaded.Player(0), "spartan_royal_guard"));
            Assert.True(loaded.IsUnitUnlocked(loaded.Player(0), "spartan_myrmidon"));

            int added = world.UnlockAllContentForTesting(player);
            Assert.True(added > 0);
            Assert.True(world.IsUnitUnlocked(player, "spartan_myrmidon"));
            Assert.Equal(0, world.UnlockAllContentForTesting(player));
        }
    }
}
