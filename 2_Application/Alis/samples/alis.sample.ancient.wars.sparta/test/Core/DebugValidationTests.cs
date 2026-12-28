//  --------------------------------------------------------------------------
//  File:DebugValidationTests.cs
//  Alis Sample RTS - Debug validation checks, panel rendering and quick actions
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Alis.Core.Graphic.Ui;
using Alis.Sample.Ancient.Wars.Sparta.Game;
using Alis.Sample.Ancient.Wars.Sparta.Game.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Core
{
    /// <summary>Verifies the Debug-only validation runner, panel and quick validation actions.</summary>
    [Collection("SaveStoreEnvironment")]
    public class DebugValidationTests
    {
        /// <summary>
        /// The expected check ids
        /// </summary>
        private static readonly string[] ExpectedCheckIds =
        {
            "data", "missions", "factions", "progression", "localization", "wiki", "maps", "testing",
            "determinism", "save", "audio", "input", "graphics", "network", "cinematics"
        };

        /// <summary>
        /// Adds the game using the specified action
        /// </summary>
        /// <param name="action">The action</param>
        private static void WithGame(Action<RtsGame> action)
        {
            string directory = Path.Combine(Path.GetTempPath(), "alis_rts_debug_" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(directory, "profile.json");
            string previousProfile = Environment.GetEnvironmentVariable("ALIS_RTS_PROFILE");
            string previousNoAudio = Environment.GetEnvironmentVariable("ALIS_RTS_NO_AUDIO");
            Language previousLanguage = Loc.Current;
            Environment.SetEnvironmentVariable("ALIS_RTS_PROFILE", path);
            Environment.SetEnvironmentVariable("ALIS_RTS_NO_AUDIO", "1");
            try
            {
                Loc.SetLanguage("en");
                RtsGame game = new RtsGame();
                HudController hud = new HudController(game);
                typeof(RtsGame).GetField("_hud", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(game, hud);
                try
                {
                    action(game);
                }
                finally
                {
                    game.GoToMainMenu();
                }
            }
            finally
            {
                Loc.SetLanguage(previousLanguage);
                Environment.SetEnvironmentVariable("ALIS_RTS_PROFILE", previousProfile);
                Environment.SetEnvironmentVariable("ALIS_RTS_NO_AUDIO", previousNoAudio);
                try { if (Directory.Exists(directory)) Directory.Delete(directory, true); } catch (Exception) { }
            }
        }

        /// <summary>
        /// Attaches the world using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        private static void AttachWorld(RtsGame game)
        {
            GameDatabase database = TestWorld.Database();
            SimWorld world = SimWorld.Create(database, TestWorld.FlatMission(20, 14));
            typeof(RtsGame).GetProperty("World").GetSetMethod(true).Invoke(game, new object[] { world });
            typeof(RtsGame).GetProperty("Database").GetSetMethod(true).Invoke(game, new object[] { database });
            typeof(RtsGame).GetProperty("Camera").GetSetMethod(true).Invoke(game, new object[] { new CameraRig(1280, 720, 20, 14) });
        }

        /// <summary>Every feature check exists and passes in Debug; Release exposes none.</summary>
        [Fact]
        public void DebugValidation_ShouldRunEveryCheckInDebugAndNoneInRelease()
        {
            Assert.Equal(15, DebugValidation.TotalChecks);
            Assert.Equal(ExpectedCheckIds, DebugValidation.CheckIds);
            List<DebugCheckResult> results = DebugValidation.Run(TestWorld.Database());
#if DEBUG
            Assert.Equal(DebugValidation.TotalChecks, results.Count);
            Assert.Equal(DebugValidation.CheckIds, results.Select(result => result.Id).ToArray());
            Assert.All(results, result => Assert.True(result.Passed, result.Id + ": " + result.Detail));
            Assert.All(results, result => Assert.False(string.IsNullOrWhiteSpace(result.Detail)));
#else
            Assert.Empty(results);
#endif
        }

        /// <summary>The Debug panel lists every check, renders its actions and applies quick actions safely.</summary>
        [Fact]
        public void DebugPanel_ShouldRenderChecksAndApplyQuickActions()
        {
            WithGame(game =>
            {
                AttachWorld(game);
                Assert.False(game.DebugPanelVisible);
                game.ToggleDebugPanel();
#if DEBUG
                Assert.True(game.DebugPanelVisible);
                Assert.Equal(DebugValidation.TotalChecks, game.DebugChecks.Count);
                Assert.All(game.DebugChecks, check => Assert.True(check.Passed, check.Id + ": " + check.Detail));
                Assert.False(string.IsNullOrEmpty(game.DebugStatus));

                HudController hud = new HudController(game);
                UiBatch batch = new UiBatch();
                HudFrame frame = new HudFrame
                {
                    ViewportWidth = 1280, ViewportHeight = 720, WindowWidth = 1280, WindowHeight = 720
                };
                hud.Build(batch, frame);
                Assert.Contains(batch.Texts, text => text.Text.Contains(Loc.T("debug.panel.title")));
                Assert.Contains(batch.Texts, text => text.Text.Contains(Loc.T("debug.panel.summary", DebugValidation.TotalChecks, DebugValidation.TotalChecks)));
                foreach (string id in DebugValidation.CheckIds)
                {
                    Assert.Contains(batch.Texts, text => text.Text.Contains(Loc.T("debug.check." + id)));
                }

                Assert.Contains(batch.Texts, text => text.Text.Contains(Loc.T("debug.panel.run")));
                Assert.Contains(batch.Texts, text => text.Text.Contains(Loc.T("debug.panel.unlock")));
                Assert.Contains(batch.Texts, text => text.Text.Contains(Loc.T("debug.panel.close")));

                game.DebugApplyFullContent();
                SimWorld world = game.World;
                PlayerState human = world.Player(world.LocalPlayerId);
                Assert.Equal(world.Db.Techs.Count, human.Techs.Count);
                Assert.Equal(world.Db.Equipment.Count, human.AvailableEquipment.Count);
                Assert.True(human.Gold >= 99999f && human.Wood >= 99999f && human.Food >= 99999f);
                Assert.True(world.IsCellVisibleTo(world.LocalPlayerId, world.Map.Width - 1, world.Map.Height - 1));

                game.DebugFinishBattle(true);
                Assert.True(world.Ended);
                Assert.True(world.Victory);
                Assert.True(world.Mission.IsFinished);

                game.CloseDebugPanel();
                Assert.False(game.DebugPanelVisible);
#else
                Assert.False(game.DebugPanelVisible);
                Assert.Empty(game.DebugChecks);
                game.DebugApplyFullContent();
                game.DebugFinishBattle(true);
                SimWorld world = game.World;
                Assert.False(world.Player(world.LocalPlayerId).Techs.Count > 0 && world.Player(world.LocalPlayerId).Gold >= 99999f);
                Assert.False(world.Ended);
#endif
            });
        }

        /// <summary>Clicking outside the panel closes it and the main menu exposes the Debug toggle only in Debug.</summary>
        [Fact]
        public void DebugPanel_ShouldCloseFromScrimAndExposeMainMenuEntry()
        {
            WithGame(game =>
            {
                AttachWorld(game);
                game.GoToMainMenu();
                HudController hud = new HudController(game);
                UiBatch batch = new UiBatch();
                HudFrame frame = new HudFrame
                {
                    ViewportWidth = 1280, ViewportHeight = 720, WindowWidth = 1280, WindowHeight = 720
                };
                hud.Build(batch, frame);
#if DEBUG
                Assert.Contains(batch.Texts, text => text.Text.Contains(Loc.T("debug.panel.toggle")));
                game.ToggleDebugPanel();
                Assert.True(game.DebugPanelVisible);
                batch = new UiBatch();
                hud.Build(batch, frame);
                Assert.Contains(batch.Texts, text => text.Text.Contains(Loc.T("debug.panel.title")));
                Assert.True(hud.HandleClick(8f, 8f));
                Assert.False(game.DebugPanelVisible);
#else
                Assert.DoesNotContain(batch.Texts, text => text.Text.Contains(Loc.T("debug.panel.toggle")));
                Assert.False(game.DebugPanelVisible);
#endif
            });
        }

        /// <summary>Completing the campaign in Debug unlocks every special map and unit and persists the profile.</summary>
        [Fact]
        public void DebugCompleteCampaignProgress_ShouldUnlockAllRewardsAndPersist()
        {
            WithGame(game =>
            {
                AttachWorld(game);
                game.DebugCompleteCampaignProgress();
#if DEBUG
                Assert.Equal(MissionCatalog.Missions.Count, game.Profile.CompletedMissions.Count);
                for (int i = 0; i < MissionCatalog.Missions.Count; i++)
                {
                    Assert.Equal(MissionStars.Max, game.Profile.MissionBestStars[MissionCatalog.Missions[i].Id]);
                }

                for (int i = 0; i < CampaignRewardCatalog.Campaigns.Length; i++)
                {
                    CampaignRewardInfo reward = CampaignRewardCatalog.Campaigns[i];
                    Assert.True(CampaignProgress.IsCampaignCompleted(game.Profile, reward.CampaignIndex));
                    Assert.True(CampaignProgress.IsSpecialMapUnlocked(game.Profile, reward.SpecialMapId));
                    Assert.True(CampaignProgress.IsUnitUnlocked(game.Profile, reward.SpecialUnitId));
                    Assert.True(CampaignProgress.IsUnitUnlocked(game.Profile, reward.UniqueUnitId));
                }

                PlayerProfile persisted = ProfileStore.Load();
                Assert.Equal(MissionCatalog.Missions.Count, persisted.CompletedMissions.Count);
                Assert.Equal(MissionStars.Max, persisted.MissionBestStars[MissionCatalog.Missions[0].Id]);
#else
                Assert.Empty(game.Profile.CompletedMissions);
#endif
            });
        }
    }
}
