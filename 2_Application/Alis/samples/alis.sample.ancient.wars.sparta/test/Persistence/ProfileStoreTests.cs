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
                    SelectedMission = "persia",
                    CompletedMissions = { "termopilas", "egipto" },
                    MusicVolume = 0.35f,
                    SfxVolume = 0.65f,
                    Muted = true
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
                Assert.Equal("persia", loaded.SelectedMission);
                Assert.Equal(new[] { "termopilas", "egipto" }, loaded.CompletedMissions);
                Assert.Equal(0.35f, loaded.MusicVolume, 3);
                Assert.Equal(0.65f, loaded.SfxVolume, 3);
                Assert.True(loaded.Muted);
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

        /// <summary>Unknown language, mission ids and out-of-range volumes are normalized on load.</summary>
        [Fact]
        public void ShouldNormalizeInvalidValuesWhenLoading()
        {
            string path = TempFile();
            try
            {
                PlayerProfile invalid = new PlayerProfile
                {
                    Language = "fr",
                    SelectedMission = "unknown",
                    CompletedMissions = { "termopilas", "bogus" },
                    MusicVolume = 4f,
                    SfxVolume = -2f
                };
                ProfileStore.Save(invalid, path);
                PlayerProfile loaded = ProfileStore.Load(path);

                Assert.Equal("en", loaded.Language);
                Assert.Equal(MissionCatalog.DefaultId, loaded.SelectedMission);
                Assert.Equal(new[] { "termopilas" }, loaded.CompletedMissions);
                Assert.Equal(1f, loaded.MusicVolume, 3);
                Assert.Equal(0f, loaded.SfxVolume, 3);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}
