//  --------------------------------------------------------------------------
//  File:RtsGameStateTests.cs
//  Alis Sample RTS - headless state-machine tests for menus, options and wiki history
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Threading;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Ecs.Systems.Configuration;
using Alis.Core.Ecs.Systems.Scope;
using Alis.Core.Graphic.Ui;
using Alis.Sample.Ancient.Wars.Sparta.Game;
using Alis.Sample.Ancient.Wars.Sparta.Game.Ai;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Multiplayer;
using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Game.Wiki;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Presentation
{
    /// <summary>Exercises game director navigation, lobby, options and wiki methods without rendering.</summary>
    [Collection("SaveStoreEnvironment")]
    public class RtsGameStateTests
    {
        /// <summary>
        /// Adds the game using the specified action
        /// </summary>
        /// <param name="action">The action</param>
        private static void WithGame(Action<RtsGame> action)
        {
            string directory = Path.Combine(Path.GetTempPath(), "alis_rts_state_" + Guid.NewGuid().ToString("N"));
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
                typeof(RtsGame).GetField("_hud", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(game, new HudController(game));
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
        /// Frees the port
        /// </summary>
        /// <returns>The port</returns>
        private static int FreePort()
        {
            using System.Net.Sockets.TcpListener listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
            listener.Start();
            int port = ((System.Net.IPEndPoint) listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }

        /// <summary>
        /// Pumps the games until using the specified condition
        /// </summary>
        /// <param name="condition">The condition</param>
        /// <param name="timeoutMs">The timeout ms</param>
        /// <param name="games">The games</param>
        private static void PumpGamesUntil(Func<bool> condition, int timeoutMs, params RtsGame[] games)
        {
            DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (DateTime.UtcNow < deadline)
            {
                for (int i = 0; i < games.Length; i++)
                {
                    games[i].UpdateMultiplayerNetwork();
                }

                if (condition())
                {
                    return;
                }

                Thread.Sleep(5);
            }

            for (int i = 0; i < games.Length; i++)
            {
                games[i].UpdateMultiplayerNetwork();
            }

            Assert.True(condition(), "Timed out waiting for RtsGame network state.");
        }


        /// <summary>Player-facing crew and disembark commands operate on the current selection.</summary>
        [Fact]
        public void PlayerCrewAndDisembarkCommands_ShouldApplyToSelectedUnits()
        {
            WithGame(game =>
            {
                SimWorld world = TestWorld.Create(TestWorld.FlatMission(20, 14));
                typeof(RtsGame).GetProperty("World").GetSetMethod(true).Invoke(game, new object[] { world });
                Unit catapult = TestWorld.AddUnit(world, "catapult", 0, 12.5f, 7.5f);
                Unit workerOne = TestWorld.AddUnit(world, "helot", 0, 5.5f, 7.5f);
                Unit workerTwo = TestWorld.AddUnit(world, "helot", 0, 5.5f, 8.5f);
                game.Selection.SetUnits(new[] { catapult.Id }, false);
                game.IssueCrewForSelected();
                world.Step();
                Assert.True(TestWorld.RunUntil(world, () => catapult.CrewCount == 2, 14f), "Selected machine must receive the nearest free workers.");

                Unit horse = TestWorld.AddUnit(world, "horse", 0, 9.5f, 5.5f);
                Unit rider = TestWorld.AddUnit(world, "hoplite", 0, 9.5f, 6.0f);
                world.Enqueue(new MountCommand { PlayerId = 0, UnitIds = new[] { rider.Id }, TargetId = horse.Id });
                world.Step();
                Assert.Equal(1, horse.Passengers.Count);
                game.Selection.SetUnits(new[] { horse.Id }, false);
                game.IssueDisembarkSelected();
                world.Step();
                Assert.Empty(horse.Passengers);
                Assert.Equal(-1, rider.BoardedIn);
            });
        }

        /// <summary>Main menu, campaign selection, custom game setup and credits navigate and wrap safely.</summary>
        [Fact]
        public void FrontEndScreens_ShouldNavigateAndClampSelections()
        {
            WithGame(game =>
            {
                game.GoToMainMenu();
                Assert.Equal(GameScreen.MainMenu, game.Screen);
                Assert.True(game.Paused);

                game.OpenCampaignSelect();
                Assert.Equal(GameScreen.FactionSelect, game.Screen);
                game.CycleFactionSelection(1);
                Assert.Equal(2, game.SelectedCampaign);
                game.CycleFactionSelection(1);
                Assert.Equal(1, game.SelectedCampaign);
                game.CycleFactionSelection(1);
                Assert.Equal(0, game.SelectedCampaign);
                game.CycleFactionSelection(-1);
                Assert.Equal(1, game.SelectedCampaign);
                game.ChooseFaction(0);
                Assert.Equal(GameScreen.CampaignSelect, game.Screen);
                Assert.Equal(0, game.SelectedCampaign);
                Assert.Equal("thermopylae", game.SelectedMissionId);

                game.SelectCampaign(1);
                Assert.Equal(1, game.SelectedCampaign);
                Assert.Equal("persia", game.SelectedMissionId);
                game.SelectCampaign(99);
                Assert.Equal(0, game.SelectedCampaign);
                Assert.Equal("thermopylae", game.SelectedMissionId);
                game.SelectCampaign(-1);
                Assert.Equal(2, game.SelectedCampaign);
                Assert.Equal("egypt", game.SelectedMissionId);

                game.SelectCampaignMission("sparta_coast");
                Assert.Equal("egypt", game.SelectedMissionId);
                game.SelectCampaignMission("unknown");
                Assert.Equal("egypt", game.SelectedMissionId);
                game.SelectCampaignMission("egypt_desert");
#if DEBUG
                Assert.Equal("egypt_desert", game.SelectedMissionId);
#else
                Assert.Equal("egypt", game.SelectedMissionId);
                Assert.NotEmpty(game.FrontEndStatus);
#endif
                game.CycleCampaign(1);
                Assert.Equal(0, game.SelectedCampaign);

                game.GoBackFromFrontEnd();
                Assert.Equal(GameScreen.MainMenu, game.Screen);

                game.OpenCustomGame();
                Assert.Equal(GameScreen.CustomGame, game.Screen);
                Assert.Equal(0, game.SelectedMap);
                Assert.Equal(1, game.CustomOpponentCount);
                Assert.Equal(0, game.CustomOpenSlots);
                game.SelectCustomMap(1);
                Assert.Equal(1, game.SelectedMap);
                Assert.Equal(2, game.CustomFactionIndex);
                game.CycleCustomFaction(1);
                Assert.Equal(0, game.CustomFactionIndex);
                game.CycleCustomFaction(-1);
                Assert.Equal(2, game.CustomFactionIndex);
                game.CycleCustomTeam();
                Assert.Equal(2, game.CustomTeam);
                game.CycleCustomTeam();
                Assert.Equal(3, game.CustomTeam);
                game.CycleCustomTeam();
                Assert.Equal(4, game.CustomTeam);
                game.CycleCustomTeam();
                Assert.Equal(1, game.CustomTeam);
                game.CycleCustomColor();
                Assert.Equal(1, game.CustomColorIndex);
                game.CycleCustomOpponents(1);
                Assert.Equal(2, game.CustomOpponentCount);
                game.CycleCustomOpenSlots(1);
                Assert.Equal(1, game.CustomOpenSlots);
                game.CycleCustomOpponentFaction(0, 1);
                Assert.Equal(2, game.CustomOpponentFaction(0));
                game.CycleCustomOpponentFaction(99, 1);
                Assert.InRange(game.CustomOpponentFaction(5), 0, 2);
                game.CycleCustomOpponentColour(0, 1);
                Assert.Equal(2, game.CustomOpponentColour(0));
                game.CycleCustomOpponentTeam(0, 1);
                Assert.Equal(3, game.CustomOpponentTeam(0));
                game.CycleCustomOpponentTeam(6, 1);
                Assert.Equal(3, game.CustomOpponentTeam(6));
                Assert.InRange(game.CustomOpponentColour(-1), 0, 2);
                Assert.InRange(game.CustomOpponentTeam(99), 1, 4);

                game.OpenCredits();
                Assert.Equal(GameScreen.Credits, game.Screen);
                game.GoBackFromFrontEnd();
                Assert.Equal(GameScreen.MainMenu, game.Screen);

                game.OpenLoadGame();
                Assert.Equal(GameScreen.LoadGame, game.Screen);
                game.GoBackFromFrontEnd();
                Assert.Equal(GameScreen.MainMenu, game.Screen);

                game.OpenOptions();
                Assert.Equal(GameScreen.Options, game.Screen);
                game.GoBackFromFrontEnd();
                Assert.Equal(GameScreen.MainMenu, game.Screen);
            });
        }

        /// <summary>The mission menu opens the faction selector first and preserves main-menu/game return paths.</summary>
        [Fact]
        public void FactionSelector_ShouldPrecedeCampaignMissionMenuAndReturnSafely()
        {
            WithGame(game =>
            {
                game.GoToMainMenu();
                game.OpenCampaignSelect();
                Assert.Equal(GameScreen.FactionSelect, game.Screen);
                Assert.Equal(0, game.SelectedCampaign);
                Assert.Equal("thermopylae", game.SelectedMissionId);
                game.ChooseFaction(2);
                Assert.Equal(GameScreen.CampaignSelect, game.Screen);
                Assert.Equal(2, game.SelectedCampaign);
                Assert.Equal("egypt", game.SelectedMissionId);
                game.GoBackFromFrontEnd();
                Assert.Equal(GameScreen.MainMenu, game.Screen);

                game.OpenCampaignSelect();
                game.ChooseFaction(99);
                Assert.Equal(GameScreen.CampaignSelect, game.Screen);
                Assert.Equal(0, game.SelectedCampaign);
                Assert.Equal("thermopylae", game.SelectedMissionId);

                game.OpenCampaignSelectFromGame();
                Assert.Equal(GameScreen.FactionSelect, game.Screen);
                Assert.Equal(0, game.SelectedCampaign);
                game.ChooseFaction(1);
                Assert.Equal(GameScreen.CampaignSelect, game.Screen);
                Assert.Equal(1, game.SelectedCampaign);
                Assert.Equal("persia", game.SelectedMissionId);
                game.GoBackFromFrontEnd();
                Assert.Equal(GameScreen.InGame, game.Screen);
                Assert.True(game.PauseMenuVisible);
                Assert.True(game.Paused);

                game.GoToMainMenu();
                game.OpenCampaignSelect();
                game.ToggleMissionMenu();
                Assert.Equal(GameScreen.MainMenu, game.Screen);
            });
        }

        /// <summary>Options adjust, clamp, persist and reset every profile field safely.</summary>
        [Fact]
        public void Options_ShouldAdjustClampPersistAndResetProfile()
        {
            WithGame(game =>
            {
                game.GoToMainMenu();
                Assert.Equal(ConsoleKey.Spacebar, game.GetKeyBinding("pause"));
                game.CycleDifficulty(1);
                Assert.Equal("hard", game.Profile.Difficulty);
                game.CycleDifficulty(-1);
                Assert.Equal("normal", game.Profile.Difficulty);

                game.OpenOptions();
                game.SetOptionsTab(1);
                Assert.Equal(1, game.OptionsTab);
                game.SetOptionsTab(1);
                game.SetOptionsTab(-1);
                Assert.Equal(5, game.OptionsTab);
                game.SetOptionsTab(6);
                Assert.Equal(0, game.OptionsTab);

                game.AdjustMasterVolume(0.2f);
                Assert.Equal(1f, game.Profile.MasterVolume, 3);
                game.AdjustMasterVolume(-2f);
                Assert.Equal(0f, game.Profile.MasterVolume, 3);
                game.AdjustMusicVolume(-0.2f);
                Assert.Equal(0.6f, game.Profile.MusicVolume, 3);
                game.AdjustAmbienceVolume(0.1f);
                Assert.Equal(0.85f, game.Profile.AmbienceVolume, 3);
                game.AdjustSfxVolume(0.1f);
                Assert.Equal(0.9f, game.Profile.SfxVolume, 3);
                game.AdjustVoicesVolume(-0.05f);
                Assert.Equal(0.8f, game.Profile.VoicesVolume, 3);
                game.ToggleMute();
                Assert.True(game.Profile.Muted);
                game.ToggleMusicMute();
                game.ToggleAmbienceMute();
                game.ToggleSfxMute();
                game.ToggleVoicesMute();
                Assert.True(game.Profile.MusicMuted);
                Assert.True(game.Profile.AmbienceMuted);
                Assert.True(game.Profile.SfxMuted);
                Assert.True(game.Profile.VoicesMuted);

                game.AdjustBrightness(2f);
                Assert.Equal(1.4f, game.Profile.Brightness, 3);
                game.AdjustBrightness(-5f);
                Assert.Equal(0.6f, game.Profile.Brightness, 3);
                game.AdjustCameraPanSpeed(2f);
                Assert.Equal(2f, game.Profile.CameraPanSpeed, 3);
                game.AdjustCameraPanSpeed(-3f);
                Assert.Equal(0.5f, game.Profile.CameraPanSpeed, 3);
                game.AdjustCameraKeySpeed(0.25f);
                Assert.Equal(1.25f, game.Profile.CameraKeySpeed, 3);
                game.AdjustMouseSensitivity(-2f);
                Assert.Equal(0.5f, game.Profile.MouseSensitivity, 3);
                game.AdjustContrast(9f);
                Assert.Equal(1.3f, game.Profile.Contrast, 3);
                game.ToggleHealthBars();
                Assert.True(game.Profile.AlwaysShowHealthBars);

                game.CycleQuality();
                Assert.Equal("medium", game.Profile.Quality);
                Assert.Equal("medium", game.Profile.ShadowsQuality);
                game.CycleQuality();
                Assert.Equal("low", game.Profile.Quality);
                game.CycleQuality();
                Assert.Equal("high", game.Profile.Quality);
                game.CycleResolution();
                Assert.Equal("1366x768", game.Profile.Resolution);
                Assert.False(game.Profile.Windowed);
                game.Context = new Context(new Setting());
                Assert.Equal(60, game.Profile.FpsLimit);
                Assert.Equal(60.0, game.Context.Setting.Graphic.TargetFrames, 3);
                game.CycleFpsLimit(1);
                Assert.Equal(120, game.Profile.FpsLimit);
                Assert.Equal(120.0, game.Context.Setting.Graphic.TargetFrames, 3);
                Assert.Equal(120, ProfileStore.Load().FpsLimit);
                game.CycleFpsLimit(1);
                Assert.Equal(30, game.Profile.FpsLimit);
                Assert.Equal(30.0, game.Context.Setting.Graphic.TargetFrames, 3);
                game.CycleFpsLimit(-1);
                Assert.Equal(120, game.Profile.FpsLimit);
                game.ToggleWindowMode();
                Assert.True(game.Profile.Windowed);
                Assert.True(ProfileStore.Load().Windowed);
                game.ToggleWindowMode();
                Assert.False(game.Profile.Windowed);
                Assert.False(ProfileStore.Load().Windowed);
                game.CycleShadowsQuality();
                game.CycleTerrainTextureQuality();
                game.CycleObjectTextureQuality();
                game.CycleActorTextureQuality();
                Assert.Equal("custom", game.Profile.Quality);
                game.ToggleWaterReflections();
                game.ToggleWaterRefraction();
                game.ToggleDynamicLights();
                game.ToggleFootprints();
                game.ToggleParticlesEnabled();
                Assert.False(game.Profile.WaterReflections);
                Assert.False(game.Profile.WaterRefraction);
                Assert.False(game.Profile.DynamicLights);
                Assert.False(game.Profile.Footprints);
                Assert.False(game.Profile.ParticlesEnabled);
                game.CycleNetworkAdapter();
                Assert.Equal("Ethernet", game.Profile.NetworkAdapter);
                game.CycleNetworkAdapter();
                Assert.Equal("Wi-Fi", game.Profile.NetworkAdapter);
                game.CycleNetworkAdapter();
                Assert.Equal("Auto", game.Profile.NetworkAdapter);
                game.CycleNetworkPort();
                Assert.Equal(2302, game.Profile.NetworkPort);
                game.CycleNetworkPort();
                Assert.Equal(7777, game.Profile.NetworkPort);
                game.CycleNetworkPort();
                Assert.Equal(47624, game.Profile.NetworkPort);

                ConsoleKey beforeKey = game.GetKeyBinding("pause");
                game.CycleKeyBinding("pause");
                Assert.NotEqual(beforeKey, game.GetKeyBinding("pause"));
                game.AdjustUiScale(0.05f);
                Assert.Equal(1.05f, game.Profile.UiScale, 3);
                game.ToggleTutorialHints();
                game.ToggleAutoSaveOnVictory();
                game.TogglePauseOnFocusLost();
                Assert.False(game.Profile.ShowTutorialHints);
                Assert.True(game.Profile.AutoSaveOnVictory);
                Assert.False(game.Profile.PauseOnFocusLost);

                PlayerProfile persisted = ProfileStore.Load();
                Assert.Equal(0.6f, persisted.Brightness, 3);
                Assert.Equal(1.3f, persisted.Contrast, 3);
                Assert.Equal("medium", persisted.ShadowsQuality);
                Assert.Equal("medium", persisted.TerrainTextureQuality);
                Assert.Equal("medium", persisted.ObjectTextureQuality);
                Assert.Equal("medium", persisted.ActorTextureQuality);
                Assert.Equal("custom", persisted.Quality);

                game.ResetOptions();
                Assert.Equal("en", game.Profile.Language);
                Assert.Equal("normal", game.Profile.Difficulty);
                Assert.False(game.Profile.AlwaysShowHealthBars);
                Assert.Equal(1f, game.Profile.Brightness, 3);
                Assert.Equal(1f, game.Profile.Contrast, 3);
                Assert.Equal(1f, game.Profile.CameraPanSpeed, 3);
                Assert.Equal(1f, game.Profile.CameraKeySpeed, 3);
                Assert.Equal(1f, game.Profile.MouseSensitivity, 3);
                Assert.Equal("high", game.Profile.Quality);
                Assert.Equal("1280x720", game.Profile.Resolution);
                Assert.False(game.Profile.Windowed);
                Assert.Equal(60, game.Profile.FpsLimit);
                Assert.Equal(60.0, game.Context.Setting.Graphic.TargetFrames, 3);
                game.Context = null;
                Assert.Equal("high", game.Profile.ShadowsQuality);
                Assert.True(game.Profile.WaterReflections);
                Assert.True(game.Profile.WaterRefraction);
                Assert.True(game.Profile.DynamicLights);
                Assert.True(game.Profile.Footprints);
                Assert.True(game.Profile.ParticlesEnabled);
                Assert.Equal("high", game.Profile.TerrainTextureQuality);
                Assert.Equal("Auto", game.Profile.NetworkAdapter);
                Assert.Equal(47624, game.Profile.NetworkPort);
                Assert.Equal(0.9f, game.Profile.MasterVolume, 3);
                Assert.Equal(0.8f, game.Profile.MusicVolume, 3);
                Assert.Equal(0.75f, game.Profile.AmbienceVolume, 3);
                Assert.Equal(0.8f, game.Profile.SfxVolume, 3);
                Assert.Equal(0.85f, game.Profile.VoicesVolume, 3);
                Assert.False(game.Profile.Muted);
                Assert.False(game.Profile.MusicMuted);
                Assert.Equal(1f, game.Profile.UiScale, 3);
                Assert.True(game.Profile.ShowTutorialHints);
                Assert.False(game.Profile.AutoSaveOnVictory);
                Assert.True(game.Profile.PauseOnFocusLost);
                Assert.Equal(ConsoleKey.Spacebar, game.GetKeyBinding("pause"));
                Assert.Equal(KeyBindingCatalog.Actions.Length, game.Profile.KeyBindings.Count);
            });
        }

        /// <summary>Campaign objectives can be hidden or shown at will and the choice persists in the profile.</summary>
        [Fact]
        public void ObjectivesHud_ShouldTogglePersistAndResetVisibility()
        {
            WithGame(game =>
            {
                Assert.True(game.ObjectivesHudVisible);
                Assert.True(game.Profile.ShowObjectivesHud);

                game.ToggleObjectivesHud();
                Assert.False(game.ObjectivesHudVisible);
                Assert.False(game.Profile.ShowObjectivesHud);
                Assert.False(ProfileStore.Load().ShowObjectivesHud);

                game.ToggleObjectivesHud();
                Assert.True(game.ObjectivesHudVisible);
                Assert.True(game.Profile.ShowObjectivesHud);

                game.ToggleObjectivesHud();
                game.ResetOptions();
                Assert.True(game.ObjectivesHudVisible);
                Assert.True(ProfileStore.Load().ShowObjectivesHud);
            });
        }

        /// <summary>Gameplay tips can be hidden or shown at will and the choice persists in the profile.</summary>
        [Fact]
        public void TutorialHints_ShouldTogglePersistAndResetVisibility()
        {
            WithGame(game =>
            {
                Assert.True(game.TutorialHintsVisible);
                Assert.True(game.Profile.ShowTutorialHints);

                game.ToggleTutorialHints();
                Assert.False(game.TutorialHintsVisible);
                Assert.False(game.Profile.ShowTutorialHints);
                Assert.False(ProfileStore.Load().ShowTutorialHints);

                game.ToggleTutorialHints();
                Assert.True(game.TutorialHintsVisible);
                Assert.True(game.Profile.ShowTutorialHints);

                game.ToggleTutorialHints();
                game.ResetOptions();
                Assert.True(game.TutorialHintsVisible);
                Assert.True(ProfileStore.Load().ShowTutorialHints);
            });
        }

        /// <summary>Multiplayer lobby actions, language switching and speed toggles update model state.</summary>
        [Fact]
        public void LobbyLanguageAndToggles_ShouldUpdateState()
        {
            WithGame(game =>
            {
                game.ToggleMinimapTerrain();
                game.ToggleMinimapColorMode();
                game.ToggleBottomHud();
                Assert.False(game.MinimapShowTerrain);
                Assert.True(game.MinimapAllyColors);
                Assert.True(game.BottomHudHidden);
                game.ToggleHelp();
                game.ToggleDebug();
                Assert.True(game.HelpVisible);
                Assert.True(game.DebugVisible);
                Assert.Equal(1, game.Speed);
                game.CycleSpeed();
                Assert.Equal(2, game.Speed);
                game.CycleSpeed();
                Assert.Equal(4, game.Speed);
                game.CycleSpeed();
                Assert.Equal(1, game.Speed);
                game.SetSpeed(2);
                Assert.Equal(2, game.Speed);
                game.SetSpeed(3);
                Assert.Equal(2, game.Speed);
                game.CycleBuildingCommandPage(1);
                Assert.Equal(1, game.BuildingCommandPage);
                game.CycleBuildingCommandPage(-5);
                Assert.Equal(0, game.BuildingCommandPage);
                game.LobbyToggleReady();
                Assert.Equal(LobbyMode.Browser, game.Lobby.Mode);

                int port = FreePort();
                game.OpenMultiplayer();
                Assert.Equal(GameScreen.Multiplayer, game.Screen);
                Assert.Contains("ws://0.0.0.0:", game.MultiplayerHostAddressInput.Text);
                Assert.Contains("ws://127.0.0.1:", game.MultiplayerJoinAddressInput.Text);
                game.LobbyOpenCreate();
                Assert.Equal(LobbyMode.Create, game.Lobby.Mode);
                game.MultiplayerNameInput.SetText("My Room");
                game.MultiplayerHostAddressInput.SetText("ws://127.0.0.1:" + port);
                game.LobbyCreateFromInput();
                Assert.Equal(LobbyMode.Room, game.Lobby.Mode);
                Assert.Equal("My Room", game.Lobby.GameName);
                Assert.Single(game.Lobby.Players);
                Assert.NotNull(game.NetworkSession);
                Assert.True(game.NetworkSession.IsHost);
                Assert.Equal(game.Lobby.Players[0].Id, game.NetworkSession.LocalPlayerId);
                game.LobbyAddAi();
                game.LobbyAddAi();
                Assert.Equal(3, game.Lobby.Players.Count);
                game.LobbyAddAi();
                Assert.Equal(4, game.Lobby.Players.Count);
                Assert.False(game.Lobby.AddAi(8));
                game.LobbyRemoveAi();
                Assert.Equal(3, game.Lobby.Players.Count);
                game.LobbyCycleFaction(0, 1);
                game.LobbyCycleColour(0, 1);
                game.LobbyCycleTeam(0, 1);
                Assert.Equal(1, game.Lobby.Players[0].FactionIndex);
                Assert.Equal(1, game.Lobby.Players[0].ColourIndex);
                Assert.Equal(2, game.Lobby.Players[0].Team);
                game.LobbyCycleMap(1);
                Assert.Equal(1, game.Lobby.SelectedMap);
                game.MultiplayerChatInput.SetText("Hello room");
                game.LobbySendChat();
                Assert.True(game.MultiplayerChatInput.IsEmpty);
                Assert.Contains("Hello room", game.Lobby.Chat.Last());
                game.LobbyToggleReady();
                game.LobbyToggleReady();
                game.LobbyBackToBrowser();
                Assert.Equal(LobbyMode.Browser, game.Lobby.Mode);
                Assert.Null(game.NetworkSession);
                game.LobbyOpenJoin();
                Assert.Equal(LobbyMode.Join, game.Lobby.Mode);
                game.LobbyBackToBrowser();
                game.GoBackFromFrontEnd();
                Assert.Equal(GameScreen.MainMenu, game.Screen);

                Assert.Equal("en", Loc.CurrentCode);
                game.ToggleLanguage();
                Assert.Equal("es", game.Profile.Language);
                Assert.Equal("es", Loc.CurrentCode);
                PlayerProfile persisted = ProfileStore.Load();
                Assert.Equal("es", persisted.Language);
                game.OpenMultiplayer();
                game.LobbyOpenCreate();
                game.MultiplayerHostAddressInput.SetText("ws://127.0.0.1:" + FreePort());
                game.LobbyCreateFromInput();
                Assert.Equal(LobbyMode.Room, game.Lobby.Mode);
                game.GoToMainMenu();
                Assert.Equal(GameScreen.MainMenu, game.Screen);
                Assert.True(game.Paused);
            });
        }

        /// <summary>Two game instances host and join a real loopback room through the lobby screens.</summary>
        [Fact]
        public void NetworkLobby_ShouldHostJoinChatReadyAndLeaveBetweenGames()
        {
            WithGame(host =>
            {
                int port = FreePort();
                host.OpenMultiplayer();
                host.Profile.ProfileName = "Host";
                host.Lobby.SetLocalName("Host");
                host.LobbyOpenCreate();
                host.MultiplayerNameInput.SetText("Cross Room");
                host.MultiplayerHostAddressInput.SetText("ws://127.0.0.1:" + port);
                host.LobbyCreateFromInput();
                Assert.Equal(LobbyMode.Room, host.Lobby.Mode);

                WithGame(guest =>
                {
                    guest.Profile.ProfileName = "Guest";
                    guest.Profile.NetworkPort = port;
                    guest.OpenMultiplayer();
                    guest.MultiplayerJoinAddressInput.SetText("ws://127.0.0.1:" + port);
                    guest.LobbyOpenJoin();
                    Assert.Equal(LobbyMode.Join, guest.Lobby.Mode);
                    PumpGamesUntil(() => guest.Lobby.Sessions.Count == 1, 5000, host, guest);
                    Assert.Equal("Cross Room", guest.Lobby.Sessions[0].Name);
                    Assert.True(guest.Lobby.Sessions[0].CanJoin);
                    guest.LobbySelectSession(0);
                    guest.LobbyJoinSelected();
                    PumpGamesUntil(() => guest.Lobby.Mode == LobbyMode.Room && host.Lobby.Players.Count == 2, 5000, host, guest);
                    Assert.False(guest.Lobby.IsHost);
                    Assert.Equal(1, guest.Lobby.LocalPlayerIndex);
                    Assert.Equal("ws://127.0.0.1:" + port, guest.MultiplayerJoinAddressInput.Text);
                    guest.LobbyCycleFaction(99, 1);
                    guest.LobbyCycleFaction(1, 1);
                    PumpGamesUntil(() => host.Lobby.Players[1].FactionIndex == 2, 5000, host, guest);
                    guest.LobbyToggleReady();
                    PumpGamesUntil(() => guest.Lobby.Players[1].Ready && host.Lobby.Players[1].Ready && host.Lobby.CanStart, 5000, host, guest);
                    guest.MultiplayerChatInput.SetText("Hello host");
                    guest.LobbySendChat();
                    PumpGamesUntil(() => host.Lobby.Chat.Any(line => line.Contains("Guest: Hello host")) &&
                                         guest.Lobby.Chat.Any(line => line.Contains("Guest: Hello host")), 5000, host, guest);
                    host.MultiplayerChatInput.SetText("Hello guest");
                    host.LobbySendChat();
                    PumpGamesUntil(() => guest.Lobby.Chat.Any(line => line.Contains("Host: Hello guest")), 5000, host, guest);
                    guest.LobbyAddAi();
                    guest.LobbyRemoveAi();
                    guest.LobbyBackToBrowser();
                    Assert.Equal(LobbyMode.Browser, guest.Lobby.Mode);
                    PumpGamesUntil(() => host.Lobby.Players.Count == 1, 5000, host);
                    Assert.Contains(host.Lobby.Chat, line => line.Contains("Guest") && line.Contains("left"));
                });
            });
        }

        /// <summary>Invalid addresses, missing sessions and host disconnects update front-end status safely.</summary>
        [Fact]
        public void NetworkLobby_ShouldValidateAddressesAndReportHostDisconnect()
        {
            WithGame(host =>
            {
                int port = FreePort();
                host.OpenMultiplayer();
                host.LobbyOpenCreate();
                host.MultiplayerHostAddressInput.SetText("ftp://invalid");
                host.LobbyCreateFromInput();
                Assert.Equal(LobbyMode.Create, host.Lobby.Mode);
                Assert.Equal(Loc.T("mp.invalid_address"), host.FrontEndStatus);
                Assert.Null(host.NetworkSession);
                host.MultiplayerHostAddressInput.SetText("ws://127.0.0.1:" + port);
                host.MultiplayerNameInput.SetText("Close Test");
                host.LobbyCreateFromInput();
                Assert.Equal(LobbyMode.Room, host.Lobby.Mode);
                host.LobbyToggleReady();
                host.LobbyStartGame();
                Assert.Equal(LobbyMode.Room, host.Lobby.Mode);
                Assert.Equal(Loc.T("mp.not_ready"), host.FrontEndStatus);
                host.LobbyToggleReady();

                WithGame(guest =>
                {
                    guest.Profile.NetworkPort = port;
                    guest.OpenMultiplayer();
                    guest.MultiplayerJoinAddressInput.SetText("ftp://invalid");
                    guest.LobbyOpenJoin();
                    Assert.Equal(LobbyMode.Join, guest.Lobby.Mode);
                    Assert.Equal(Loc.T("mp.invalid_address"), guest.FrontEndStatus);
                    Assert.Empty(guest.Lobby.Sessions);
                    guest.LobbyJoinSelected();
                    Assert.Equal(Loc.T("mp.no_games"), guest.FrontEndStatus);
                    guest.MultiplayerJoinAddressInput.SetText("ws://127.0.0.1:" + port);
                    guest.LobbyRefresh();
                    PumpGamesUntil(() => guest.Lobby.Sessions.Count == 1, 5000, host, guest);
                    guest.LobbySelectSession(0);
                    guest.LobbyJoinSelected();
                    PumpGamesUntil(() => guest.Lobby.Mode == LobbyMode.Room && host.Lobby.Players.Count == 2, 5000, host, guest);
                    host.GoToMainMenu();
                    PumpGamesUntil(() => guest.Lobby.Mode == LobbyMode.Browser && guest.NetworkSession == null, 5000, guest);
                    Assert.Equal(Loc.T("mp.disconnected"), guest.FrontEndStatus);
                });
            });
        }

        /// <summary>Custom game setup allows up to the documented map capacity (eight players on Waterway/Thirst).</summary>
        [Fact]
        public void CustomGame_ShouldAllowUpToMapCapacityAndClampOnMapChange()
        {
            WithGame(game =>
            {
                game.OpenCustomGame();
                Assert.Equal(0, game.SelectedMap);
                Assert.Equal(1, game.CustomOpponentCount);
                Assert.Equal(0, game.CustomOpenSlots);
                for (int i = 0; i < 6; i++)
                {
                    game.CycleCustomOpponents(1);
                }

                Assert.Equal(7, game.CustomOpponentCount);
                Assert.Equal(0, game.CustomOpenSlots);
                game.CycleCustomOpponents(1);
                Assert.Equal(0, game.CustomOpponentCount);
                game.CycleCustomOpenSlots(-1);
                Assert.Equal(7, game.CustomOpenSlots);
                game.CycleCustomOpenSlots(1);
                Assert.Equal(0, game.CustomOpenSlots);
                game.CycleCustomOpponents(-1);
                Assert.Equal(7, game.CustomOpponentCount);
                game.CycleCustomOpponentFaction(6, 1);
                game.CycleCustomOpponentColour(6, 1);
                game.CycleCustomOpponentTeam(6, 1);
                Assert.InRange(game.CustomOpponentFaction(6), 0, 2);
                Assert.InRange(game.CustomOpponentColour(6), 0, 2);
                Assert.InRange(game.CustomOpponentTeam(6), 1, 4);

                game.SelectCustomMap(2); // Six Roads has six seats (five AI opponents).
                Assert.Equal(5, game.CustomOpponentCount);
                game.CycleCustomOpponents(1);
                Assert.Equal(0, game.CustomOpponentCount);
                game.CycleCustomOpenSlots(-1);
                Assert.Equal(5, game.CustomOpenSlots);

                game.SelectCustomMap(6); // Over the River has two seats (one AI opponent).
                Assert.Equal(0, game.CustomOpponentCount);
                Assert.Equal(1, game.CustomOpenSlots);
                game.CycleCustomOpenSlots(1);
                Assert.Equal(0, game.CustomOpenSlots);
                game.CycleCustomOpponents(1);
                Assert.Equal(1, game.CustomOpponentCount);
                game.CycleCustomOpenSlots(1);
                Assert.Equal(0, game.CustomOpenSlots);
            });
        }

        /// <summary>The custom battle screen renders a tactical map preview, resource legend and player bases that follow the configured seats.</summary>
        [Fact]
        public void CustomGame_ShouldRenderTacticalMapPreviewAndRefreshLegend()
        {
            WithGame(game =>
            {
                GameDatabase db = TestWorld.Database();
                SimWorld world = SimWorld.Create(db, TestWorld.FlatMission(20, 14));
                typeof(RtsGame).GetProperty("World").GetSetMethod(true).Invoke(game, new object[] { world });
                typeof(RtsGame).GetProperty("Database").GetSetMethod(true).Invoke(game, new object[] { db });
                game.OpenCustomGame();
                HudController hud = new HudController(game);
                UiBatch batch = new UiBatch();
                HudFrame frame = new HudFrame
                {
                    ViewportWidth = 1280, ViewportHeight = 720, WindowWidth = 1280, WindowHeight = 720
                };

                hud.Build(batch, frame);
                Assert.Contains(batch.Texts, t => t.Text.Contains(Loc.T("custom.resources_title")));
                Assert.Contains(batch.Texts, t => t.Text.Contains(Loc.T("custom.bases_title")));
                Assert.Contains(batch.Texts, t => t.Text.Contains(Loc.T("custom.base_you")));
                Assert.Contains(batch.Texts, t => t.Text.Contains(Loc.T("custom.ai_row", 1)));
                Assert.True(batch.Rects.Count > 120);

                game.CycleCustomOpponents(1);
                batch = new UiBatch();
                hud.Build(batch, frame);
                Assert.Contains(batch.Texts, t => t.Text.Contains(Loc.T("custom.ai_row", 2)));
            });
        }

        /// <summary>The custom battle preview renders textured terrain, chunk grid, rulers, scale and resource icons.</summary>
        [Fact]
        public void CustomGame_MapPreview_ShouldRenderTerrainDetailsScaleAndResourceIcons()
        {
            WithGame(game =>
            {
                GameDatabase db = TestWorld.Database();
                SimWorld world = SimWorld.Create(db, TestWorld.FlatMission(20, 14));
                typeof(RtsGame).GetProperty("World").GetSetMethod(true).Invoke(game, new object[] { world });
                typeof(RtsGame).GetProperty("Database").GetSetMethod(true).Invoke(game, new object[] { db });
                game.OpenCustomGame();
                game.SelectCustomMap(2); // Six Roads: 48x40
                HudController hud = new HudController(game);
                UiBatch batch = new UiBatch();
                HudFrame frame = new HudFrame
                {
                    ViewportWidth = 1280, ViewportHeight = 720, WindowWidth = 1280, WindowHeight = 720
                };

                hud.Build(batch, frame);
                Assert.Contains(batch.Texts, t => t.Text.Contains(Loc.T("custom.map_size", 48, 40)));
                Assert.Contains(batch.Texts, t => t.Text.Contains(Loc.T("custom.map_scale", 8)));
                Assert.True(batch.Rects.Count > 600, "Detailed map preview should draw terrain texture, grid and markers: " + batch.Rects.Count);
                Assert.True(batch.Images.Count >= 3, "Legend should use the wood, gold and food resource icons.");

                game.SelectCustomMap(6); // Over the River: 40x32
                batch = new UiBatch();
                hud.Build(batch, frame);
                Assert.Contains(batch.Texts, t => t.Text.Contains(Loc.T("custom.map_size", 40, 32)));
            });
        }

        /// <summary>Debug builds list the debug-only testing grounds and allow choosing every playable faction.</summary>
        [Fact]
        public void CustomGame_DebugTestingGrounds_ShouldAllowEveryFaction()
        {
            WithGame(game =>
            {
                game.OpenCustomGame();
#if DEBUG
                int testingIndex = -1;
                for (int i = 0; i < FrontEndCatalog.MapCount; i++)
                {
                    if (FrontEndCatalog.MapAt(i).IsDebugOnly)
                    {
                        testingIndex = i;
                        break;
                    }
                }

                Assert.True(testingIndex >= 0);
                game.SelectCustomMap(testingIndex);
                Assert.Equal(testingIndex, game.SelectedMap);
                Assert.True(game.IsMapUnlocked(testingIndex));

                HashSet<int> factions = new HashSet<int>();
                for (int i = 0; i < FrontEndCatalog.Campaigns.Length; i++)
                {
                    factions.Add(game.CustomFactionIndex);
                    game.CycleCustomFaction(1);
                }

                Assert.Equal(3, factions.Count);
                Assert.Equal(new[] { 0, 1, 2 }, factions.OrderBy(index => index).ToArray());

                GameDatabase db = TestWorld.Database();
                SimWorld world = SimWorld.Create(db, TestWorld.FlatMission(20, 14));
                typeof(RtsGame).GetProperty("World").GetSetMethod(true).Invoke(game, new object[] { world });
                typeof(RtsGame).GetProperty("Database").GetSetMethod(true).Invoke(game, new object[] { db });
                HudController hud = new HudController(game);
                UiBatch batch = new UiBatch();
                HudFrame frame = new HudFrame
                {
                    ViewportWidth = 1280, ViewportHeight = 720, WindowWidth = 1280, WindowHeight = 720
                };

                hud.Build(batch, frame);
                Assert.Contains(batch.Texts, t => t.Text.Contains(Loc.T("custom.debug_tag")));
                Assert.Contains(batch.Texts, t => t.Text.Contains(Loc.T("map.testing_grounds.name")));
                Assert.Contains(batch.Texts, t => t.Text.Contains(Loc.T("custom.map_debug_note")));
#else
                Assert.Empty(FrontEndCatalog.DebugMaps);
                Assert.DoesNotContain(Enumerable.Range(0, FrontEndCatalog.MapCount), i => FrontEndCatalog.MapAt(i).IsDebugOnly);
#endif
            });
        }

        /// <summary>Campaign stars persist in the profile, gate special maps and reset with progress.</summary>
        [Fact]
        public void CampaignStarsAndSpecialMaps_ShouldFollowProfileProgress()
        {
            WithGame(game =>
            {
                Assert.Equal(0, game.BestStarsForMission("thermopylae"));
                game.OpenCustomGame();
                game.SelectCustomMap(9);
#if DEBUG
                Assert.Equal(9, game.SelectedMap);
#else
                Assert.Equal(0, game.SelectedMap);
                Assert.NotEmpty(game.FrontEndStatus);
#endif
                game.Profile.MissionBestStars["thermopylae"] = 2;
                game.Profile.CompletedMissions.Add("thermopylae");
                Assert.Equal(2, game.BestStarsForMission("thermopylae"));
                game.ResetProfileProgress();
                Assert.True(game.ConfirmDialogVisible);
                Assert.Equal(2, game.BestStarsForMission("thermopylae"));
                game.CancelConfirmation();
                Assert.False(game.ConfirmDialogVisible);
                Assert.Equal(2, game.BestStarsForMission("thermopylae"));
                game.ResetProfileProgress();
                game.AcceptConfirmation();
                Assert.Equal(0, game.BestStarsForMission("thermopylae"));
                Assert.Empty(game.Profile.MissionBestStars);
                Assert.Empty(ProfileStore.Load().MissionBestStars);
            });
        }

        /// <summary>HUD cursor resolution changes the pointer icon over world orders and HUD action buttons.</summary>
        [Fact]
        public void Hud_ShouldResolveContextualCursorIconsOverWorldAndHud()
        {
            WithGame(game =>
            {
                MissionDef mission = TestWorld.FlatMission(20, 14);
                TestWorld.AddWoodNode(mission, 5, 6);
                SimWorld world = SimWorld.Create(TestWorld.Database(), mission);
                typeof(RtsGame).GetProperty("World").GetSetMethod(true).Invoke(game, new object[] { world });
                typeof(RtsGame).GetProperty("Database").GetSetMethod(true).Invoke(game, new object[] { world.Db });
                typeof(RtsGame).GetProperty("Camera").GetSetMethod(true).Invoke(game, new object[] { new CameraRig(1280, 720, 20, 14) });
                Unit worker = TestWorld.AddUnit(world, "helot", 0, 5.5f, 5.5f);
                Unit soldier = TestWorld.AddUnit(world, "hoplite", 0, 6.5f, 5.5f);
                Building wall = world.SpawnBuilding("stone_wall", 1, 8, 6, true);
                Building storehouse = world.SpawnBuilding("storehouse", 0, 6, 9, true);
                storehouse.Hp = storehouse.MaxHp * 0.5f;
                world.UpdateVisibility();
                game.Selection.SetUnits(new[] { worker.Id }, false);
                HudController hud = new HudController(game);
                UiBatch batch = new UiBatch();
                HudFrame frame = new HudFrame
                {
                    ViewportWidth = 1280, ViewportHeight = 720, WindowWidth = 1280, WindowHeight = 720,
                    HasPointer = true, PointerX = 640f, PointerY = 300f, PointerSim = new System.Numerics.Vector2(5.5f, 6.5f)
                };

                hud.Build(batch, frame);
                Assert.Equal("axe", hud.CurrentCursorIcon);

                // Enemy targets do not turn a helot's pointer into an attack icon.
                frame.PointerSim = new System.Numerics.Vector2(wall.Center.X, wall.Center.Y);
                hud.Build(batch, frame);
                Assert.Equal(string.Empty, hud.CurrentCursorIcon);

                frame.PointerSim = new System.Numerics.Vector2(storehouse.Center.X, storehouse.Center.Y);
                hud.Build(batch, frame);
                Assert.Equal("repair", hud.CurrentCursorIcon);

                frame.PointerSim = new System.Numerics.Vector2(2.5f, 12.5f);
                hud.Build(batch, frame);
                Assert.Equal("move", hud.CurrentCursorIcon);

                // Military-only selections keep the default pointer arrow too.
                game.Selection.SetUnits(new[] { soldier.Id }, false);
                frame.PointerSim = new System.Numerics.Vector2(2.5f, 12.5f);
                hud.Build(batch, frame);
                Assert.Equal(string.Empty, hud.CurrentCursorIcon);
                game.Selection.SetUnits(new[] { worker.Id }, false);

                // HUD/UI regions always keep the default arrow, never an action icon.
                frame.PointerX = 60f;
                frame.PointerY = 15f;
                hud.Build(batch, frame);
                Assert.Equal(string.Empty, hud.CurrentCursorIcon);
                frame.PointerX = 80f;
                frame.PointerY = 15f;
                hud.Build(batch, frame);
                Assert.Equal(string.Empty, hud.CurrentCursorIcon);
                // HUD bar backgrounds (not just buttons) also keep the default arrow.
                frame.PointerX = 300f;
                frame.PointerY = 15f;
                hud.Build(batch, frame);
                Assert.Equal(string.Empty, hud.CurrentCursorIcon);
                frame.PointerX = 640f;
                frame.PointerY = 690f;
                hud.Build(batch, frame);
                Assert.Equal(string.Empty, hud.CurrentCursorIcon);
                Assert.True(batch.Images.Count > 0);
                Assert.Equal(20f, batch.Images[batch.Images.Count - 1].Width, 3);
                Assert.Equal(20f, batch.Images[batch.Images.Count - 1].Height, 3);

                // Front-end menus also keep the default arrow over buttons.
                game.GoToMainMenu();
                frame.PointerX = 1000f;
                frame.PointerY = 160f;
                hud.Build(batch, frame);
                Assert.Equal(string.Empty, hud.CurrentCursorIcon);
                Assert.Equal(20f, batch.Images[batch.Images.Count - 1].Width, 3);
            });
        }

        /// <summary>Destructive actions request confirmation before leaving or discarding a running battle.</summary>
        [Fact]
        public void ConfirmationDialogs_ShouldGuardLeavingAndDiscardingBattle()
        {
            WithGame(game =>
            {
                SimWorld world = SimWorld.Create(TestWorld.Database(), TestWorld.FlatMission(20, 14));
                world.UpdateVisibility();
                typeof(RtsGame).GetProperty("World").GetSetMethod(true).Invoke(game, new object[] { world });
                typeof(RtsGame).GetProperty("Database").GetSetMethod(true).Invoke(game, new object[] { world.Db });
                typeof(RtsGame).GetProperty("Camera").GetSetMethod(true).Invoke(game, new object[] { new CameraRig(1280, 720, 20, 14) });
                Assert.True(game.HasUnfinishedBattle);

                game.ReturnToMainMenu();
                Assert.True(game.ConfirmDialogVisible);
                Assert.Equal(GameScreen.InGame, game.Screen);
                Assert.Equal(Loc.T("confirm.abandon_message"), game.ConfirmDialogMessage);
                game.CancelConfirmation();
                Assert.False(game.ConfirmDialogVisible);
                Assert.Equal(GameScreen.InGame, game.Screen);

                game.RestartMission();
                Assert.True(game.ConfirmDialogVisible);
                Assert.Equal(Loc.T("confirm.restart_message"), game.ConfirmDialogMessage);
                game.CancelConfirmation();
                Assert.Equal(GameScreen.InGame, game.Screen);

                game.OpenCampaignSelectFromGame();
                Assert.True(game.ConfirmDialogVisible);
                Assert.Equal(GameScreen.InGame, game.Screen);
                game.AcceptConfirmation();
                Assert.False(game.ConfirmDialogVisible);
                Assert.Equal(GameScreen.FactionSelect, game.Screen);
                game.GoBackFromFrontEnd();
                Assert.Equal(GameScreen.InGame, game.Screen);
                Assert.True(game.PauseMenuVisible);

                game.ExitGame();
                Assert.True(game.ConfirmDialogVisible);
                Assert.Equal(Loc.T("confirm.exit_battle_message"), game.ConfirmDialogMessage);
                HudController hud = new HudController(game);
                UiBatch batch = new UiBatch();
                hud.Build(batch, new HudFrame { ViewportWidth = 1280, ViewportHeight = 720, WindowWidth = 1280, WindowHeight = 720 });
                Assert.Contains(batch.Texts, t => t.Text == Loc.T("confirm.exit_title"));
                Assert.Contains(batch.Texts, t => t.Text == Loc.T("confirm.cancel"));
                // Modal popups use a fully opaque panel fill and a strong dark scrim over the battlefield.
                Assert.Contains(batch.Rects, r => r.Color.Equals(UiTheme.InkSolid) && r.Color.A == 255);
                Assert.Contains(batch.Rects, r => r.Width >= 1280f && r.Height >= 720f && r.Color.A >= 220);
                Assert.True(hud.HandleClick(10f, 10f));
                Assert.False(game.ConfirmDialogVisible);
                Assert.Equal(GameScreen.InGame, game.Screen);

                game.ReturnToMainMenu();
                game.AcceptConfirmation();
                Assert.Equal(GameScreen.MainMenu, game.Screen);
                game.ExitGame();
                Assert.True(game.ConfirmDialogVisible);
                Assert.Equal(Loc.T("confirm.exit_message"), game.ConfirmDialogMessage);
                game.CancelConfirmation();
                Assert.False(game.ConfirmDialogVisible);
            });
        }

        /// <summary>Save, load and delete actions ask before overwriting or losing a battle, and in-game options hide window changes.</summary>
        [Fact]
        public void ConfirmationDialogs_AndInGameOptions_ShouldGuardSavesAndHideWindowControls()
        {
            string dir = Path.Combine(Path.GetTempPath(), "alis_confirm_save_" + Guid.NewGuid().ToString("N"));
            string previous = Environment.GetEnvironmentVariable("ALIS_RTS_SAVE_DIR");
            Environment.SetEnvironmentVariable("ALIS_RTS_SAVE_DIR", dir);
            try
            {
                WithGame(game =>
                {
                    GameDatabase db = TestWorld.Database();
                    SimWorld world = SimWorld.Create(db, TestWorld.FlatMission(20, 14));
                    typeof(RtsGame).GetProperty("World").GetSetMethod(true).Invoke(game, new object[] { world });
                    typeof(RtsGame).GetProperty("Database").GetSetMethod(true).Invoke(game, new object[] { db });
                    Assert.True(SaveStore.Save(1, world, new SaveMetadata { MissionId = "test", Name = "Existing" }, out string error), error);

                    game.SaveGameToSlot(1);
                    Assert.True(game.ConfirmDialogVisible);
                    Assert.Equal(Loc.T("confirm.overwrite_save_message", 1), game.ConfirmDialogMessage);
                    game.CancelConfirmation();
                    Assert.Equal("Existing", SaveStore.SlotInfo(1).Name);

                    game.OpenLoadGame();
                    Assert.Equal(GameScreen.LoadGame, game.Screen);
                    Assert.True(game.LoadGameSlot(1) == false);
                    Assert.True(game.ConfirmDialogVisible);
                    Assert.Equal(Loc.T("confirm.load_slot_message", 1), game.ConfirmDialogMessage);
                    game.CancelConfirmation();
                    Assert.Equal(GameScreen.LoadGame, game.Screen);

                    game.DeleteSaveSlot(1);
                    Assert.True(game.ConfirmDialogVisible);
                    Assert.Equal(Loc.T("confirm.delete_save_message", 1), game.ConfirmDialogMessage);
                    game.CancelConfirmation();
                    Assert.True(SaveStore.SlotInfo(1).Exists);
                    game.DeleteSaveSlot(1);
                    game.AcceptConfirmation();
                    Assert.False(SaveStore.SlotInfo(1).Exists);
                    game.GoBackFromFrontEnd();
                    Assert.Equal(GameScreen.InGame, game.Screen);

                    game.Profile.Resolution = "1600x900";
                    game.Profile.Windowed = true;
                    game.OpenOptions();
                    Assert.True(game.OptionsOpenedFromGame);
                    HudController hud = new HudController(game);
                    UiBatch batch = new UiBatch();
                    HudFrame frame = new HudFrame { ViewportWidth = 1280, ViewportHeight = 720, WindowWidth = 1280, WindowHeight = 720 };
                    hud.Build(batch, frame);
                    Assert.DoesNotContain(batch.Texts, t => t.Text == Loc.T("options.resolution"));
                    Assert.DoesNotContain(batch.Texts, t => t.Text == Loc.T("options.display_mode"));
                    Assert.DoesNotContain(batch.Texts, t => t.Text == Loc.T("options.network"));
                    Assert.Contains(batch.Texts, t => t.Text.Contains(Loc.T("options.in_game_window_note")));
                    Assert.Contains(batch.Texts, t => t.Text == Loc.T("options.quality"));
                    Assert.Contains(batch.Texts, t => t.Text == Loc.T("options.fps_limit"));
                    Assert.Contains(batch.Texts, t => t.Text == "60 FPS");
                    game.CycleFpsLimit(1);
                    Assert.Equal(120, game.Profile.FpsLimit);
                    batch = new UiBatch();
                    hud.Build(batch, frame);
                    Assert.Contains(batch.Texts, t => t.Text == "120 FPS");
                    Assert.Contains(batch.Texts, t => t.Text.Contains(Loc.T("options.fps_applied", 120)));
                    game.ResetOptions();
                    Assert.Equal(60, game.Profile.FpsLimit);
                    Assert.Equal("1600x900", game.Profile.Resolution);
                    Assert.True(game.Profile.Windowed);
                    game.GoBackFromFrontEnd();
                    Assert.Equal(GameScreen.InGame, game.Screen);
                    Assert.True(game.PauseMenuVisible);

                    game.GoToMainMenu();
                    game.OpenOptions();
                    Assert.False(game.OptionsOpenedFromGame);
                    batch = new UiBatch();
                    hud.Build(batch, frame);
                    Assert.Contains(batch.Texts, t => t.Text == Loc.T("options.resolution"));
                    Assert.Contains(batch.Texts, t => t.Text == Loc.T("options.display_mode"));
                    Assert.Contains(batch.Texts, t => t.Text == Loc.T("options.network"));
                    Assert.Contains(batch.Texts, t => t.Text == Loc.T("options.fps_limit"));
                });
            }
            finally
            {
                Environment.SetEnvironmentVariable("ALIS_RTS_SAVE_DIR", previous);
                try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch (Exception) { }
            }
        }

        /// <summary>The helot build grid shows unlocked and locked structures with unique icons, refreshes after prerequisites and blocks locked clicks.</summary>
        [Fact]
        public void Hud_BuildPalette_ShouldUseUnlockedBuildingIconsAndRefreshWhenUnlocked()
        {
            WithGame(game =>
            {
                MissionDef mission = TestWorld.FlatMission(20, 14);
                SimWorld world = SimWorld.Create(TestWorld.Database(), mission);
                typeof(RtsGame).GetProperty("World").GetSetMethod(true).Invoke(game, new object[] { world });
                typeof(RtsGame).GetProperty("Database").GetSetMethod(true).Invoke(game, new object[] { world.Db });
                typeof(RtsGame).GetProperty("Camera").GetSetMethod(true).Invoke(game, new object[] { new CameraRig(1280, 720, 20, 14) });
                Unit worker = TestWorld.AddUnit(world, "helot", 0, 5.5f, 5.5f);
                world.UpdateVisibility();
                game.Selection.SetUnits(new[] { worker.Id }, false);
                HudController hud = new HudController(game);
                UiBatch batch = new UiBatch();
                HudFrame frame = new HudFrame
                {
                    ViewportWidth = 1280, ViewportHeight = 720, WindowWidth = 1280, WindowHeight = 720,
                    HasPointer = true, PointerX = 1180f, PointerY = 640f
                };

                List<string> initial = world.GetUnlockedBuildings(world.Player(0)).Select(b => b.Id).ToList();
                Assert.True(initial.Count >= 8);
                hud.Build(batch, frame);
                Assert.Equal(string.Empty, hud.CurrentCursorIcon);

                List<string> allBuildings = world.Db.BuildableBuildings("lacedaemonians").Select(b => b.Id).ToList();
                string firstLocked = allBuildings.First(id => !initial.Contains(id));
                frame.PointerX = 1080f;
                frame.PointerY = 682f;
                hud.Build(batch, frame);
                Assert.Equal(string.Empty, hud.CurrentCursorIcon);
                Assert.Contains(batch.Texts, t => t.Text.Contains(Loc.T("hud.cost_locked")));
                Assert.True(hud.HandleClick(1080f, 682f));
                Assert.Null(game.PlacingDefId);
                frame.PointerX = 1180f;
                frame.PointerY = 640f;

                Building storehouse = world.SpawnBuilding("storehouse", 0, 6, 9, true);
                storehouse.Complete = true;
                storehouse.Hp = storehouse.MaxHp;
                List<string> unlocked = world.GetUnlockedBuildings(world.Player(0)).Select(b => b.Id).ToList();
                Assert.Contains("granary", unlocked);
                Assert.NotEqual(initial[6], unlocked[6]);
                hud.Build(batch, frame);
                Assert.Equal(string.Empty, hud.CurrentCursorIcon);
            });
        }

        /// <summary>Training and research grids render each unit preview and technology icon with weapon badges.</summary>
        [Fact]
        public void Hud_TrainingAndResearchGrids_ShouldUseCustomUnitAndTechIconArtwork()
        {
            WithGame(game =>
            {
                GameDatabase db = TestWorld.Database();
                SimWorld world = SimWorld.Create(db, TestWorld.FlatMission(20, 14));
                typeof(RtsGame).GetProperty("World").GetSetMethod(true).Invoke(game, new object[] { world });
                typeof(RtsGame).GetProperty("Database").GetSetMethod(true).Invoke(game, new object[] { db });
                typeof(RtsGame).GetProperty("Camera").GetSetMethod(true).Invoke(game, new object[] { new CameraRig(1280, 720, 20, 14) });
                HudController hud = new HudController(game);
                HudFrame frame = new HudFrame { ViewportWidth = 1280, ViewportHeight = 720, WindowWidth = 1280, WindowHeight = 720 };

                Building barracks = world.SpawnBuilding("barracks", 0, 8, 5, true);
                barracks.Complete = true;
                game.Selection.SelectBuilding(barracks.Id);
                UiBatch batch = new UiBatch();
                hud.Build(batch, frame);
                Assert.Contains(batch.Images, image => ReferenceEquals(image.Image, UiAssets.UnitPreviewIcon("hoplite")));
                Assert.Contains(batch.Images, image => ReferenceEquals(image.Image, UiAssets.UnitPreviewIcon("spartan_royal_guard")));

                Building workshop = world.SpawnBuilding("workshop", 0, 12, 8, true);
                workshop.Complete = true;
                game.Selection.SelectBuilding(workshop.Id);
                batch = new UiBatch();
                hud.Build(batch, frame);
                Assert.Contains(batch.Images, image => ReferenceEquals(image.Image, UiAssets.TechIcon("discipline")));
                Assert.Contains(batch.Images, image => ReferenceEquals(image.Image, UiAssets.TechIcon("spartiate_mobilization")));
                Assert.Contains(batch.Images, image => ReferenceEquals(image.Image, UiAssets.TechIcon("axe_forge")));
                Assert.Contains(batch.Images, image => ReferenceEquals(image.Image, UiAssets.EquipmentIcon("war_axe")));
            });
        }

        /// <summary>Selecting an editable unit shows Retrain, opens a loadout overlay and queues paid retraining.</summary>
        [Fact]
        public void Retraining_ShouldOpenDesignerQueuePaidOrderAndRenderProgress()
        {
            WithGame(game =>
            {
                GameDatabase db = TestWorld.Database();
                SimWorld world = SimWorld.Create(db, TestWorld.FlatMission(20, 14));
                typeof(RtsGame).GetProperty("World").GetSetMethod(true).Invoke(game, new object[] { world });
                typeof(RtsGame).GetProperty("Database").GetSetMethod(true).Invoke(game, new object[] { db });
                typeof(RtsGame).GetProperty("Camera").GetSetMethod(true).Invoke(game, new object[] { new CameraRig(1280, 720, 20, 14) });
                Building barracks = world.SpawnBuilding("barracks", 0, 8, 5, true);
                Unit hoplite = TestWorld.AddUnit(world, "hoplite", 0, 10.5f, 8.5f);
                hoplite.Stance = Stance.Passive;
                world.Player(0).Gold = 500f;
                world.Player(0).Food = 500f;
                game.Selection.SetUnits(new[] { hoplite.Id }, false);
                HudController hud = new HudController(game);
                UiBatch batch = new UiBatch();
                HudFrame frame = new HudFrame { ViewportWidth = 1280, ViewportHeight = 720, WindowWidth = 1280, WindowHeight = 720 };

                hud.Build(batch, frame);
                Assert.Contains(batch.Texts, t => t.Text == Loc.T("cmd.retrain"));

                game.OpenRetrainDesigner();
                Assert.True(game.DesignerRetraining);
                Assert.Equal(barracks.Id, game.DesignerBuildingId);
                Assert.Equal("hoplite", game.DesignerUnitId);
                Assert.Equal(1, game.DesignerRetrainUnitCount);
                Assert.False(game.DesignerRetrainHasChanges);
                game.CycleDesignerSlot("primary", -1);
                Assert.True(game.DesignerRetrainHasChanges);
                Assert.Equal("sword", game.DesignerLoadout.Primary);

                batch = new UiBatch();
                hud.Build(batch, frame);
                Assert.Contains(batch.Texts, t => t.Text == Loc.T("hud.retrain_title", Loc.T(hoplite.Def.Name)));
                Assert.Contains(batch.Texts, t => t.Text == Loc.T("hud.retrain_confirm"));

                game.ConfirmUnitDesign();
                world.Step();
                Assert.False(game.DesignerRetraining);
                Assert.True(hoplite.IsRetraining);
                Assert.Equal(UnitState.Retraining, hoplite.State);
                Assert.Equal("sword", hoplite.RetrainLoadout.Primary);
                Assert.Equal("long_spear", hoplite.Loadout.Primary);
                Assert.Equal(465f, world.Player(0).Gold, 3);
                Assert.Equal(420f, world.Player(0).Food, 1);

                batch = new UiBatch();
                hud.Build(batch, frame);
                Assert.Contains(batch.Texts, t => t.Text == Loc.T("hud.retraining_title"));
                Assert.DoesNotContain(batch.Texts, t => t.Text == Loc.T("cmd.retrain"));
            });
        }

        /// <summary>Main menu title sits below the top strip inside an opaque plaque and tooltips are opaque and clamped.</summary>
        [Fact]
        public void MainMenu_ShouldRenderUnsplitOpaqueTitleAndOpaqueClampedTooltip()
        {
            WithGame(game =>
            {
                GameDatabase db = TestWorld.Database();
                SimWorld world = SimWorld.Create(db, TestWorld.FlatMission(20, 14));
                typeof(RtsGame).GetProperty("World").GetSetMethod(true).Invoke(game, new object[] { world });
                typeof(RtsGame).GetProperty("Database").GetSetMethod(true).Invoke(game, new object[] { db });
                typeof(RtsGame).GetProperty("Camera").GetSetMethod(true).Invoke(game, new object[] { new CameraRig(1280, 720, 20, 14) });
                game.GoToMainMenu();
                HudController hud = new HudController(game);
                UiBatch batch = new UiBatch();
                HudFrame frame = new HudFrame
                {
                    ViewportWidth = 1280, ViewportHeight = 720, WindowWidth = 1280, WindowHeight = 720,
                    HasPointer = true, PointerX = 60f, PointerY = 25f
                };

                hud.Build(batch, frame);
                UiText title = batch.Texts.First(t => t.Text == Loc.T("menu.title_main"));
                UiText subtitle = batch.Texts.First(t => t.Text == Loc.T("menu.title_sub"));
                Assert.True(title.Y > 56f, "Main menu title must sit below the top strip.");
                Assert.True(subtitle.Y > title.Y);
                Assert.DoesNotContain("...", title.Text);
                Assert.DoesNotContain("...", subtitle.Text);
                Assert.Contains(batch.Rects, r => r.Color.A == 255 && MathF.Abs(r.Width - 500f) < 0.1f && MathF.Abs(r.Height - 146f) < 0.1f && r.Y > 56f);

                Assert.Contains(batch.Rects, r => r.Color.A == 255 && r.Color.R == 6 && r.Color.G == 8 && r.Color.B == 11 && r.Width > 80f && r.Height >= 28f);
                Assert.Contains(batch.Texts, t => t.Color.A == 255 && t.Color.R == 246 && t.Color.G == 238 && t.Color.B == 216);
                foreach (UiRect rect in batch.Rects.Where(r => r.Color.A == 255 && r.Color.R == 6 && r.Color.G == 8 && r.Color.B == 11))
                {
                    Assert.InRange(rect.X, 0f, 1280f);
                    Assert.InRange(rect.Y, 0f, 720f);
                    Assert.True(rect.X + rect.Width <= 1280f);
                    Assert.True(rect.Y + rect.Height <= 720f);
                }

                batch = new UiBatch();
                frame.PointerX = 1200f;
                frame.PointerY = 30f;
                hud.Build(batch, frame);
                foreach (UiRect rect in batch.Rects.Where(r => r.Color.A == 255 && r.Color.R == 6 && r.Color.G == 8 && r.Color.B == 11))
                {
                    Assert.True(rect.X >= 0f && rect.Y >= 0f && rect.X + rect.Width <= 1280f && rect.Y + rect.Height <= 720f);
                }
            });
        }

        /// <summary>Objectives, tutorial hints and the event log occupy separate responsive columns; modal overlays hide the hint.</summary>
        [Fact]
        public void HudOverlays_ShouldKeepObjectivesTutorialAndEventLogSeparated()
        {
            WithGame(game =>
            {
                GameDatabase db = TestWorld.Database();
                SimWorld world = SimWorld.Create(db, TestWorld.FlatMission(20, 14));
                typeof(RtsGame).GetProperty("World").GetSetMethod(true).Invoke(game, new object[] { world });
                typeof(RtsGame).GetProperty("Database").GetSetMethod(true).Invoke(game, new object[] { db });
                typeof(RtsGame).GetProperty("Camera").GetSetMethod(true).Invoke(game, new object[] { new CameraRig(1280, 720, 20, 14) });
                typeof(RtsGame).GetProperty("Screen").GetSetMethod(true).Invoke(game, new object[] { GameScreen.InGame });
                HudController hud = new HudController(game);
                HudFrame frame = new HudFrame { ViewportWidth = 1280, ViewportHeight = 720, WindowWidth = 1280, WindowHeight = 720 };

                UiBatch batch = new UiBatch();
                hud.Build(batch, frame);
                Assert.Contains(Loc.T("tutorial.early_tip"), string.Join(" ", batch.Texts.Select(t => t.Text)));
                float objectivesRight = HudController.HudObjectivesX + HudController.HudObjectivesWidth(frame);
                Assert.True(HudController.TryGetHudTutorialBounds(frame, false, out float tutX, out float tutY, out float tutW));
                Assert.True(tutX >= objectivesRight + HudController.HudPanelGap - 0.01f);
                Assert.Equal(HudController.HudTopPanelY, tutY, 3);

                game.ToggleEventLog();
                batch = new UiBatch();
                hud.Build(batch, frame);
                Assert.Contains(batch.Texts, t => t.Text == Loc.T("hud.event_log_title"));
                Assert.Contains(Loc.T("tutorial.early_tip"), string.Join(" ", batch.Texts.Select(t => t.Text)));
                Assert.True(HudController.TryGetHudTutorialBounds(frame, true, out float eventTutX, out float eventTutY, out float eventTutW));
                float eventX = HudController.HudEventLogX(frame);
                float eventW = HudController.HudEventLogWidth(frame);
                Assert.True(eventX >= objectivesRight + HudController.HudPanelGap - 0.01f);
                Assert.True(eventTutX >= objectivesRight + HudController.HudPanelGap - 0.01f);
                Assert.True(eventTutX + eventTutW <= eventX - HudController.HudPanelGap + 0.01f);
                Assert.Contains(batch.Rects, r => r.Color.A == 255 && MathF.Abs(r.Width - eventW) < 0.1f && MathF.Abs(r.X - eventX) < 0.1f);
                game.ToggleEventLog();

                game.ToggleDiplomacy();
                batch = new UiBatch();
                hud.Build(batch, frame);
                Assert.Contains(batch.Texts, t => t.Text == Loc.T("diplo.title"));
                Assert.DoesNotContain(batch.Texts, t => t.Text.Contains(Loc.T("tutorial.early_tip")));
                Assert.Contains(batch.Rects, r => r.Color.A == 255 && MathF.Abs(r.Width - 580f) < 0.1f && r.X >= 362f && r.X + r.Width <= 1280f);
                game.ToggleDiplomacy();

                // At 1024 logical pixels all three floating panels still fit side by side.
                HudFrame small = new HudFrame { ViewportWidth = 1024, ViewportHeight = 768, WindowWidth = 1024, WindowHeight = 768 };
                Assert.True(HudController.TryGetHudTutorialBounds(small, true, out float smallX, out _, out float smallW));
                Assert.True(smallX >= HudController.HudObjectivesX + HudController.HudObjectivesWidth(small) + HudController.HudPanelGap - 0.01f);
                Assert.True(smallX + smallW <= HudController.HudEventLogX(small) - HudController.HudPanelGap + 0.01f);
                Assert.True(HudController.HudEventLogX(small) > HudController.HudObjectivesX + HudController.HudObjectivesWidth(small));
            });
        }

        /// <summary>The tactical pause menu no longer offers a quick mission switch and the action is unbound.</summary>
        [Fact]
        public void PauseMenu_ShouldNotOfferQuickMissionSwitching()
        {
            WithGame(game =>
            {
                SimWorld world = SimWorld.Create(TestWorld.Database(), TestWorld.FlatMission(20, 14));
                typeof(RtsGame).GetProperty("World").GetSetMethod(true).Invoke(game, new object[] { world });
                typeof(RtsGame).GetProperty("Database").GetSetMethod(true).Invoke(game, new object[] { world.Db });
                typeof(RtsGame).GetProperty("Camera").GetSetMethod(true).Invoke(game, new object[] { new CameraRig(1280, 720, 20, 14) });
                typeof(RtsGame).GetProperty("Screen").GetSetMethod(true).Invoke(game, new object[] { GameScreen.InGame });
                Assert.DoesNotContain("mission_menu", KeyBindingCatalog.Actions);
                Assert.Equal(ConsoleKey.None, KeyBindingCatalog.DefaultKey("mission_menu"));
                Assert.False(game.Profile.KeyBindings.ContainsKey("mission_menu"));
                game.OpenPauseMenu();
                HudController hud = new HudController(game);
                UiBatch batch = new UiBatch();
                hud.Build(batch, new HudFrame { ViewportWidth = 1280, ViewportHeight = 720, WindowWidth = 1280, WindowHeight = 720 });
                Assert.Contains(batch.Texts, t => t.Text == Loc.T("pause.resume"));
                Assert.Contains(batch.Texts, t => t.Text == Loc.T("pause.save_game"));
                Assert.Contains(batch.Texts, t => t.Text == Loc.T("pause.options"));
                Assert.Contains(batch.Texts, t => t.Text == Loc.T("pause.wiki"));
                Assert.DoesNotContain(batch.Texts, t => t.Text == Loc.T("pause.missions"));
            });
        }

        /// <summary>Wiki navigation records history, traverses links and closes back to the previous screen.</summary>
        [Fact]
        public void Wiki_ShouldNavigateEntriesLinksAndHistoryWithoutRendering()
        {
            WithGame(game =>
            {
                var databaseProperty = typeof(RtsGame).GetProperty("Database");
                databaseProperty.GetSetMethod(true).Invoke(game, new object[] { TestWorld.Database() });
                game.GoToMainMenu();
                game.OpenWiki();
                Assert.Equal(GameScreen.Wiki, game.Screen);
                Assert.Equal(0, game.WikiCategoryIndex);
                Assert.Equal(0, game.WikiEntryIndex);
                game.SetWikiCategory(1);
                Assert.Equal(1, game.WikiCategoryIndex);
                game.CycleWikiCategory(1);
                Assert.Equal(2, game.WikiCategoryIndex);
                game.SelectWikiEntry(2);
                Assert.Equal(2, game.WikiEntryIndex);
                game.CycleWikiEntry(1);
                Assert.Equal(3, game.WikiEntryIndex);
                game.CycleWikiEntry(-1);
                Assert.Equal(2, game.WikiEntryIndex);
                game.ScrollWiki(5);
                Assert.True(game.WikiScroll >= 0);
                game.SetWikiScroll(-10);
                Assert.Equal(0, game.WikiScroll);

                Assert.True(game.NavigateWikiLink((int) WikiCategory.Equipment, "long_spear"));
                Assert.Equal((int) WikiCategory.Equipment, game.WikiCategoryIndex);
                Assert.False(game.NavigateWikiLink((int) WikiCategory.Equipment, "missing_entry"));
                game.WikiGoBack();
                Assert.Equal(2, game.WikiCategoryIndex);
                game.WikiGoForward();
                Assert.Equal((int) WikiCategory.Equipment, game.WikiCategoryIndex);
                game.WikiGoBack();
                Assert.Equal(2, game.WikiCategoryIndex);
                game.ToggleWiki();
                Assert.Equal(GameScreen.MainMenu, game.Screen);

                game.OpenWiki();
                int beforeLink = game.WikiCategoryIndex;
                Assert.True(game.NavigateWikiLink((int) WikiCategory.Units, "hoplite"));
                Assert.Equal((int) WikiCategory.Units, game.WikiCategoryIndex);
                game.WikiGoBack();
                Assert.Equal(beforeLink, game.WikiCategoryIndex);
                game.WikiGoForward();
                Assert.Equal((int) WikiCategory.Units, game.WikiCategoryIndex);
                game.WikiGoBack();
                Assert.Equal(beforeLink, game.WikiCategoryIndex);
                game.WikiGoBack();
                Assert.Equal(beforeLink, game.WikiCategoryIndex);
                game.WikiGoForward();
                Assert.Equal((int) WikiCategory.Units, game.WikiCategoryIndex);
                game.WikiGoForward();
                Assert.Equal((int) WikiCategory.Units, game.WikiCategoryIndex);
                game.SelectWikiEntry(9999);
                Assert.True(game.WikiEntryIndex >= 0);
                game.SetWikiScroll(-10);
                Assert.Equal(0, game.WikiScroll);
                game.ToggleWiki();
                Assert.Equal(GameScreen.MainMenu, game.Screen);
                game.WikiGoBack();
                Assert.Equal(GameScreen.MainMenu, game.Screen);
            });
        }

        /// <summary>Gate and tower controls validate wall placement, toggle gates, garrison units and render their commands.</summary>
        [Fact]
        public void FortificationControls_ShouldValidatePlacementToggleGatesAndGarrisonTowers()
        {
            WithGame(game =>
            {
                GameDatabase db = TestWorld.Database();
                SimWorld world = SimWorld.Create(db, TestWorld.FlatMission(20, 14));
                typeof(RtsGame).GetProperty("World").GetSetMethod(true).Invoke(game, new object[] { world });
                typeof(RtsGame).GetProperty("Database").GetSetMethod(true).Invoke(game, new object[] { db });
                typeof(RtsGame).GetProperty("Camera").GetSetMethod(true).Invoke(game, new object[] { new CameraRig(1280, 720, 20, 14) });
                typeof(RtsGame).GetProperty("Screen").GetSetMethod(true).Invoke(game, new object[] { GameScreen.InGame });
                Building wall = world.SpawnBuilding("stone_wall", 0, 10, 7, true);
                Building gate = world.SpawnBuilding("gate", 0, 11, 7, true);
                Building tower = world.SpawnBuilding("watchtower", 0, 12, 7, true);
                Unit guardian = TestWorld.AddUnit(world, "hoplite", 0, 13.5f, 8.5f);
                world.UpdateVisibility();

                Assert.True(game.IsPlacementValid("watchtower", 10, 7, out string validReason), validReason);
                Assert.False(game.IsPlacementValid("watchtower", 5, 5, out string invalidReason));
                Assert.Contains("wall", invalidReason.ToLowerInvariant());
                Assert.False(game.IsPlacementValid("watchtower", 11, 7, out _));
                game.BeginPlacement("watchtower");
                Assert.Equal("watchtower", game.PlacingDefId);
                typeof(RtsGame).GetProperty("PlacingDefId").GetSetMethod(true).Invoke(game, new object[] { null });

                game.IssueToggleGate(gate.Id);
                world.Step();
                Assert.True(gate.GateOpen);

                HudController hud = new HudController(game);
                UiBatch batch = new UiBatch();
                HudFrame frame = new HudFrame { ViewportWidth = 1280, ViewportHeight = 720, WindowWidth = 1280, WindowHeight = 720 };
                game.Selection.SelectBuilding(gate.Id);
                hud.Build(batch, frame);
                Assert.Contains(batch.Texts, t => t.Text == Loc.T("hud.gate_open"));
                Assert.Contains(batch.Texts, t => t.Text == Loc.T("cmd.gate_close_short"));

                game.Selection.SetUnits(new[] { guardian.Id }, false);
                game.IssueGarrisonSelected(tower.Id);
                world.Step();
                Assert.Contains(guardian.Id, tower.Garrison);
                Assert.Equal(tower.Id, guardian.GarrisonBuildingId);
                game.Selection.Prune(world, world.LocalPlayerId);
                Assert.Empty(game.Selection.UnitIds);

                game.Selection.SelectBuilding(tower.Id);
                batch = new UiBatch();
                hud.Build(batch, frame);
                Assert.Contains(batch.Texts, t => t.Text == Loc.T("hud.tower_garrison", 1, 4));
                Assert.Contains(batch.Texts, t => t.Text == Loc.T("cmd.tower_ungarrison_short"));
                game.IssueUngarrison(tower.Id);
                world.Step();
                Assert.Empty(tower.Garrison);
                Assert.Equal(-1, guardian.GarrisonBuildingId);
            });
        }

        /// <summary>Holding a right-button formation drag previews oriented ranked slots and commits the facing.</summary>
        [Fact]
        public void FormationDragPreview_ShouldOrientSlotsCommitFacingAndRenderPreview()
        {
            WithGame(game =>
            {
                GameDatabase db = TestWorld.Database();
                SimWorld world = SimWorld.Create(db, TestWorld.FlatMission(30, 20));
                typeof(RtsGame).GetProperty("World").GetSetMethod(true).Invoke(game, new object[] { world });
                typeof(RtsGame).GetProperty("Database").GetSetMethod(true).Invoke(game, new object[] { db });
                typeof(RtsGame).GetProperty("Camera").GetSetMethod(true).Invoke(game, new object[] { new CameraRig(1280, 720, 30, 20) });
                typeof(RtsGame).GetProperty("Screen").GetSetMethod(true).Invoke(game, new object[] { GameScreen.InGame });
                Unit worker = TestWorld.AddUnit(world, "helot", 0, 8.5f, 10.5f);
                Unit archer = TestWorld.AddUnit(world, "persian_archer", 0, 9.5f, 10.5f);
                Unit hoplite = TestWorld.AddUnit(world, "hoplite", 0, 10.5f, 10.5f);
                Unit catapult = TestWorld.AddCrewedUnit(world, "catapult", 0, 11.5f, 10.5f);
                world.UpdateVisibility();
                int[] ids = { worker.Id, archer.Id, hoplite.Id, catapult.Id };
                Vector2 destination = new Vector2(18f, 10f);
                game.Selection.SetUnits(ids, false);

                game.BeginFormationDrag(ids, destination, false);
                Assert.True(game.FormationPreviewActive);
                game.UpdateFormationDrag(destination + new Vector2(0f, 4f));
                Assert.True(game.FormationPreviewFacing.Y > 0.99f);
                Vector2[] slots = game.FormationPreviewSlots;
                Assert.Equal(4, slots.Length);
                Assert.Equal(destination.Y, slots[2].Y, 3);
                Assert.Equal(destination.Y - FormationLayouts.Spacing, slots[1].Y, 3);
                Assert.Equal(destination.Y - FormationLayouts.Spacing * 2f, slots[3].Y, 3);
                Assert.Equal(destination.Y - FormationLayouts.Spacing * 3f, slots[0].Y, 3);

                HudController hud = new HudController(game);
                UiBatch batch = new UiBatch();
                HudFrame frame = new HudFrame
                {
                    ViewportWidth = 1280, ViewportHeight = 720, WindowWidth = 1280, WindowHeight = 720,
                    HasPointer = true, PointerX = 640f, PointerY = 300f,
                    FormationPreviewActive = true,
                    FormationPreviewDestination = destination,
                    FormationPreviewFacing = game.FormationPreviewFacing,
                    FormationPreviewFormation = Formation.Line,
                    FormationPreviewSlots = slots
                };
                hud.Build(batch, frame);
                Assert.NotEmpty(batch.Lines);
                Assert.Contains(batch.Texts, t => t.Text == Loc.T("formation.line"));

                game.CommitFormationDrag();
                Assert.False(game.FormationPreviewActive);
                world.Step();
                Assert.True(hoplite.HasFormationFacing);
                Assert.Equal(MathF.PI * 0.5f, hoplite.FormationFacing, 3);
                Assert.Equal(slots[2], hoplite.Destination);
                Assert.Equal(slots[0], worker.Destination);
            });
        }

        /// <summary>Combat stance changes apply to every selected unit, including mixed military and workers.</summary>
        [Fact]
        public void IssueStance_ShouldApplyToEverySelectedUnit()
        {
            WithGame(game =>
            {
                GameDatabase db = TestWorld.Database();
                SimWorld world = SimWorld.Create(db, TestWorld.FlatMission(20, 14));
                typeof(RtsGame).GetProperty("World").GetSetMethod(true).Invoke(game, new object[] { world });
                typeof(RtsGame).GetProperty("Database").GetSetMethod(true).Invoke(game, new object[] { db });
                Unit hoplite = TestWorld.AddUnit(world, "hoplite", 0, 8.5f, 8.5f);
                Unit archer = TestWorld.AddUnit(world, "persian_archer", 0, 9.5f, 8.5f);
                Unit worker = TestWorld.AddUnit(world, "helot", 0, 10.5f, 8.5f);
                worker.Stance = Stance.HoldGround;
                game.Selection.SetUnits(new[] { hoplite.Id, archer.Id, worker.Id }, false);

                game.IssueStance(Stance.Aggressive);
                world.Step();
                Assert.All(game.Selection.OwnUnits(world, 0), unit => Assert.Equal(Stance.Aggressive, unit.Stance));

                hoplite.Stance = Stance.Passive;
                game.IssueStance(Stance.Defensive);
                world.Step();
                Assert.All(game.Selection.OwnUnits(world, 0), unit => Assert.Equal(Stance.Defensive, unit.Stance));
            });
        }

        /// <summary>Carriers draw one pip per slot above them, yellow when occupied and grey when free.</summary>
        [Fact]
        public void Hud_ShouldDrawOccupiedAndFreeSlotPipsAboveCarriers()
        {
            WithGame(game =>
            {
                GameDatabase db = TestWorld.Database();
                SimWorld world = SimWorld.Create(db, TestWorld.FlatMission(20, 14));
                typeof(RtsGame).GetProperty("World").GetSetMethod(true).Invoke(game, new object[] { world });
                typeof(RtsGame).GetProperty("Database").GetSetMethod(true).Invoke(game, new object[] { db });
                typeof(RtsGame).GetProperty("Camera").GetSetMethod(true).Invoke(game, new object[] { new CameraRig(1280, 720, 20, 14) });
                typeof(RtsGame).GetProperty("Screen").GetSetMethod(true).Invoke(game, new object[] { GameScreen.InGame });
                Unit horse = TestWorld.AddUnit(world, "horse", 0, 7.5f, 8.5f);
                Unit chariot = TestWorld.AddCrewedUnit(world, "chariot", 0, 12.5f, 8.5f, "helot");
                Unit rider = TestWorld.AddUnit(world, "hoplite", 0, 12.8f, 8.8f);
                world.Enqueue(new EmbarkCommand { PlayerId = 0, UnitIds = new[] { rider.Id }, TargetId = chariot.Id });
                world.Step();
                world.UpdateVisibility();
                Assert.Equal(0, horse.OccupiedSlots);
                Assert.Equal(2, chariot.OccupiedSlots);

                HudController hud = new HudController(game);
                UiBatch batch = new UiBatch();
                HudFrame frame = new HudFrame { ViewportWidth = 1280, ViewportHeight = 720, WindowWidth = 1280, WindowHeight = 720 };
                hud.Build(batch, frame);
                Color yellow = new Color(246, 206, 82, 255);
                Color grey = new Color(90, 94, 99, 255);
                int yellowPips = batch.Rects.Count(r => r.Color.Equals(yellow) && r.Width <= 6f && r.Height <= 6f);
                int greyPips = batch.Rects.Count(r => r.Color.Equals(grey) && r.Width <= 6f && r.Height <= 6f);
                Assert.Equal(2, yellowPips);
                Assert.Equal(2, greyPips);
            });
        }

        /// <summary>Selected unit rings use a subtle double stroke and disappear completely under modal menus.</summary>
        [Fact]
        public void PauseOverlay_ShouldHideWorldSelectionMarkersAndUseSubtleRing()
        {
            WithGame(game =>
            {
                GameDatabase db = TestWorld.Database();
                SimWorld world = SimWorld.Create(db, TestWorld.FlatMission(20, 14));
                typeof(RtsGame).GetProperty("World").GetSetMethod(true).Invoke(game, new object[] { world });
                typeof(RtsGame).GetProperty("Database").GetSetMethod(true).Invoke(game, new object[] { db });
                typeof(RtsGame).GetProperty("Camera").GetSetMethod(true).Invoke(game, new object[] { new CameraRig(1280, 720, 20, 14) });
                typeof(RtsGame).GetProperty("Screen").GetSetMethod(true).Invoke(game, new object[] { GameScreen.InGame });
                Unit hoplite = TestWorld.AddUnit(world, "hoplite", 0, 10.5f, 8.5f);
                world.UpdateVisibility();
                game.Selection.SetUnits(new[] { hoplite.Id }, false);
                HudController hud = new HudController(game);
                HudFrame frame = new HudFrame { ViewportWidth = 1280, ViewportHeight = 720, WindowWidth = 1280, WindowHeight = 720 };
                UiBatch openWorld = new UiBatch();
                hud.Build(openWorld, frame);
                Assert.True(UiTheme.Selection.A <= 200);
                Assert.Contains(openWorld.Lines, line => line.Color.Equals(UiTheme.Selection));
                Assert.Contains(openWorld.Lines, line => line.Color.Equals(UiTheme.SelectionShadow));

                game.OpenPauseMenu();
                UiBatch paused = new UiBatch();
                hud.Build(paused, frame);
                Assert.Contains(paused.Texts, text => text.Text == Loc.T("pause.title"));
                Assert.DoesNotContain(paused.Lines, line => line.Color.Equals(UiTheme.Selection) || line.Color.Equals(UiTheme.SelectionShadow));
                Assert.Equal(string.Empty, hud.CurrentCursorIcon);
            });
        }
    }
}
