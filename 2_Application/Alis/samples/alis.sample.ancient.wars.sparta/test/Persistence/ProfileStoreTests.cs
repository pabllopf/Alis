//  --------------------------------------------------------------------------
//  File:ProfileStoreTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.IO;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Persistence
{
    /// <summary>Tests persistence of player options and campaign progress.</summary>
    public class ProfileStoreTests
    {
        /// <summary>
        /// Temps the file
        /// </summary>
        /// <returns>The string</returns>
        private static string TempFile()
        {
            return Path.Combine(Path.GetTempPath(), "alis_profile_" + Guid.NewGuid().ToString("N") + ".json");
        }

        /// <summary>A profile with options and progress survives a save/load roundtrip.</summary>
        [Fact]
        public void ShouldRoundTripProfileThroughJsonFile()
        {
            string path = TempFile();
            try
            {
                PlayerProfile saved = new PlayerProfile
                {
                    ProfileName = "Strategos",
                    Language = "es",
                    Difficulty = "hard",
                    AlwaysShowHealthBars = true,
                    Brightness = 1.15f,
                    CameraPanSpeed = 1.25f,
                    Quality = "medium",
                    FpsLimit = 120,
                    SelectedMission = "persia",
                    CompletedMissions = { "thermopylae", "egypt" },
                    MissionBestStars = { { "thermopylae", 3 }, { "egypt", 2 } },
                    MasterVolume = 0.75f,
                    MusicVolume = 0.35f,
                    AmbienceVolume = 0.45f,
                    SfxVolume = 0.65f,
                    VoicesVolume = 0.55f,
                    Muted = true,
                    MusicMuted = true,
                    AmbienceMuted = false,
                    SfxMuted = true,
                    VoicesMuted = false
                };

                ProfileStore.Save(saved, path);
                PlayerProfile loaded = ProfileStore.Load(path);

                Assert.True(File.Exists(path));
                Assert.Equal("Strategos", loaded.ProfileName);
                Assert.Equal("es", loaded.Language);
                Assert.Equal("hard", loaded.Difficulty);
                Assert.True(loaded.AlwaysShowHealthBars);
                Assert.Equal(1.15f, loaded.Brightness, 3);
                Assert.Equal(1.25f, loaded.CameraPanSpeed, 3);
                Assert.Equal("medium", loaded.Quality);
                Assert.Equal(120, loaded.FpsLimit);
                Assert.Equal("persia", loaded.SelectedMission);
                Assert.Equal(new[] { "thermopylae", "egypt" }, loaded.CompletedMissions);
                Assert.Equal(3, loaded.MissionBestStars["thermopylae"]);
                Assert.Equal(2, loaded.MissionBestStars["egypt"]);
                Assert.Equal(0.75f, loaded.MasterVolume, 3);
                Assert.Equal(0.35f, loaded.MusicVolume, 3);
                Assert.Equal(0.45f, loaded.AmbienceVolume, 3);
                Assert.Equal(0.65f, loaded.SfxVolume, 3);
                Assert.Equal(0.55f, loaded.VoicesVolume, 3);
                Assert.True(loaded.Muted);
                Assert.True(loaded.MusicMuted);
                Assert.False(loaded.AmbienceMuted);
                Assert.True(loaded.SfxMuted);
                Assert.False(loaded.VoicesMuted);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }


        /// <summary>All three supported language codes survive normalization.</summary>
        [Theory]
        [InlineData("en")]
        [InlineData("es")]
        [InlineData("fr")]
        public void ShouldKeepSupportedLanguageCodesWhenNormalizing(string language)
        {
            string path = TempFile();
            try
            {
                ProfileStore.Save(new PlayerProfile { Language = language }, path);
                PlayerProfile loaded = ProfileStore.Load(path);
                Assert.Equal(language, loaded.Language);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        /// <summary>Missing or corrupted profile files fall back to normalized defaults.</summary>
        [Fact]
        public void ShouldFallbackToDefaultsWhenProfileIsMissingOrCorrupt()
        {
            string missing = TempFile();
            PlayerProfile defaults = ProfileStore.Load(missing);
            Assert.Equal("en", defaults.Language);
            Assert.Equal(MissionCatalog.DefaultId, defaults.SelectedMission);
            Assert.Empty(defaults.CompletedMissions);

            string corrupt = TempFile();
            try
            {
                File.WriteAllText(corrupt, "{ not valid json !!");
                PlayerProfile fallback = ProfileStore.Load(corrupt);
                Assert.Equal("en", fallback.Language);
                Assert.Equal(MissionCatalog.DefaultId, fallback.SelectedMission);
            }
            finally
            {
                if (File.Exists(corrupt)) File.Delete(corrupt);
            }
        }

        /// <summary>Older profiles without the extended audio mixer fields load safe defaults.</summary>
        [Fact]
        public void ShouldLoadLegacyProfileWithDefaultAudioMixer()
        {
            string path = TempFile();
            try
            {
                File.WriteAllText(path, "{\"ProfileName\":\"Old\",\"Language\":\"es\",\"CompletedMissions\":[\"thermopylae\"],\"MusicVolume\":0.5,\"SfxVolume\":0.4}");
                PlayerProfile legacy = ProfileStore.Load(path);
                Assert.Equal(1, legacy.MissionBestStars["thermopylae"]);
                Assert.Equal("Old", legacy.ProfileName);
                Assert.Equal("es", legacy.Language);
                Assert.Equal(0.5f, legacy.MusicVolume, 3);
                Assert.Equal(0.4f, legacy.SfxVolume, 3);
                Assert.Equal(0.9f, legacy.MasterVolume, 3);
                Assert.Equal(0.75f, legacy.AmbienceVolume, 3);
                Assert.Equal(0.85f, legacy.VoicesVolume, 3);
                Assert.False(legacy.Muted);
                Assert.False(legacy.MusicMuted);
                Assert.False(legacy.SfxMuted);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        /// <summary>Unknown language, mission ids and out-of-range volumes are normalized on load.</summary>
        [Fact]
        public void ShouldNormalizeInvalidValuesWhenLoading()
        {
            string path = TempFile();
            try
            {
                PlayerProfile invalid = new PlayerProfile
                {
                    Language = "de",
                    SelectedMission = "unknown",
                    CompletedMissions = { "thermopylae", "bogus" },
                    MissionBestStars = { { "thermopylae", 9 }, { "bogus", 2 }, { "persia", 0 } },
                    FpsLimit = 37,
                    MasterVolume = 9f,
                    MusicVolume = 4f,
                    AmbienceVolume = -1f,
                    SfxVolume = -2f,
                    VoicesVolume = 3f
                };
                ProfileStore.Save(invalid, path);
                PlayerProfile loaded = ProfileStore.Load(path);

                Assert.Equal("en", loaded.Language);
                Assert.Equal(MissionCatalog.DefaultId, loaded.SelectedMission);
                Assert.Equal(60, loaded.FpsLimit);
                Assert.Equal(new[] { "thermopylae" }, loaded.CompletedMissions);
                Assert.Single(loaded.MissionBestStars);
                Assert.Equal(3, loaded.MissionBestStars["thermopylae"]);
                Assert.Equal(1f, loaded.MasterVolume, 3);
                Assert.Equal(1f, loaded.MusicVolume, 3);
                Assert.Equal(0f, loaded.AmbienceVolume, 3);
                Assert.Equal(0f, loaded.SfxVolume, 3);
                Assert.Equal(1f, loaded.VoicesVolume, 3);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}
