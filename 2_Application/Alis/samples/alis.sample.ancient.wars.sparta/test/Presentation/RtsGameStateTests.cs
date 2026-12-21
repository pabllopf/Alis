//  --------------------------------------------------------------------------
//  File:RtsGameStateTests.cs
//  Alis Sample RTS - headless state-machine tests for menus, options and wiki history
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Alis.Sample.Ancient.Wars.Sparta.Game;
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
        private static void WithGame(Action<RtsGame> action)
        {
            string directory = Path.Combine(Path.GetTempPath(), "alis_rts_state_" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(directory, "profile.json");
            string previousProfile = Environment.GetEnvironmentVariable("ALIS_RTS_PROFILE");
            Language previousLanguage = Loc.Current;
            Environment.SetEnvironmentVariable("ALIS_RTS_PROFILE", path);
            try
            {
                Loc.SetLanguage("en");
                RtsGame game = new RtsGame();
                typeof(RtsGame).GetField("_hud", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(game, new HudController(game));
                action(game);
            }
            finally
            {
                Loc.SetLanguage(previousLanguage);
                Environment.SetEnvironmentVariable("ALIS_RTS_PROFILE", previousProfile);
                try { if (Directory.Exists(directory)) Directory.Delete(directory, true); } catch (Exception) { }
            }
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

        /// <summary>Options adjust, clamp, persist and reset every profile field safely.</summary>
        [Fact]
        public void Options_ShouldAdjustClampPersistAndResetProfile()
        {
            WithGame(game =>
            {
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
                Assert.Equal(4, game.OptionsTab);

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

                game.OpenMultiplayer();
                Assert.Equal(GameScreen.Multiplayer, game.Screen);
                game.LobbyOpenCreate();
                Assert.Equal(LobbyMode.Create, game.Lobby.Mode);
                game.MultiplayerNameInput.SetText("My Room");
                game.LobbyCreateFromInput();
                Assert.Equal(LobbyMode.Room, game.Lobby.Mode);
                Assert.Equal("My Room", game.Lobby.GameName);
                Assert.Single(game.Lobby.Players);
                game.LobbyAddAi();
                game.LobbyAddAi();
                Assert.Equal(3, game.Lobby.Players.Count);
                game.LobbyRemoveAi();
                Assert.Equal(2, game.Lobby.Players.Count);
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
                game.LobbyOpenJoin();
                Assert.Equal(LobbyMode.Join, game.Lobby.Mode);
                game.LobbySelectSession(1);
                game.LobbyJoinSelected();
                Assert.Equal(LobbyMode.Room, game.Lobby.Mode);
                Assert.False(game.Lobby.IsHost);
                game.LobbyToggleReady();
                game.LobbyBackToBrowser();
                Assert.Equal(LobbyMode.Browser, game.Lobby.Mode);
                game.GoBackFromFrontEnd();
                Assert.Equal(GameScreen.MainMenu, game.Screen);

                Assert.Equal("en", Loc.CurrentCode);
                game.ToggleLanguage();
                Assert.Equal("es", game.Profile.Language);
                Assert.Equal("es", Loc.CurrentCode);
                PlayerProfile persisted = ProfileStore.Load();
                Assert.Equal("es", persisted.Language);
                game.LobbyOpenCreate();
                game.LobbyCreateFromInput();
                Assert.Equal(LobbyMode.Room, game.Lobby.Mode);
                game.GoToMainMenu();
                Assert.Equal(GameScreen.MainMenu, game.Screen);
                Assert.True(game.Paused);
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
    }
}
