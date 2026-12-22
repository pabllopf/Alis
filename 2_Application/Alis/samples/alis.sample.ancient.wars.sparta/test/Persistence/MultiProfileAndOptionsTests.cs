//  --------------------------------------------------------------------------
//  File:MultiProfileAndOptionsTests.cs
//  Alis Sample RTS - tests for local identities and extended video/network options
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Persistence
{
    /// <summary>Tests multiple local profiles and the extended options persisted by the settings screens.</summary>
    public class MultiProfileAndOptionsTests
    {
        private static string TempProfile()
        {
            return Path.Combine(Path.GetTempPath(), "alis_profile_" + Guid.NewGuid().ToString("N") + ".json");
        }

        /// <summary>Every documented video, game and network option survives a JSON roundtrip.</summary>
        [Fact]
        public void ShouldRoundTripExtendedOptions()
        {
            string path = TempProfile();
            try
            {
                PlayerProfile saved = new PlayerProfile
                {
                    ProfileName = "Options",
                    Quality = "medium",
                    Resolution = "1600x900",
                    Windowed = true,
                    Brightness = 1.1f,
                    Contrast = 1.2f,
                    ShadowsQuality = "medium",
                    WaterReflections = false,
                    WaterRefraction = false,
                    DynamicLights = false,
                    Footprints = false,
                    ParticlesEnabled = false,
                    TerrainTextureQuality = "low",
                    ObjectTextureQuality = "medium",
                    ActorTextureQuality = "high",
                    CameraPanSpeed = 1.4f,
                    CameraKeySpeed = 1.5f,
                    MouseSensitivity = 0.75f,
                    NetworkAdapter = "Wi-Fi",
                    NetworkPort = 2302
                };
                ProfileStore.Save(saved, path);
                PlayerProfile loaded = ProfileStore.Load(path);

                Assert.Equal("1600x900", loaded.Resolution);
                Assert.True(loaded.Windowed);
                Assert.Equal(1.1f, loaded.Brightness, 3);
                Assert.Equal(1.2f, loaded.Contrast, 3);
                Assert.Equal("medium", loaded.ShadowsQuality);
                Assert.False(loaded.WaterReflections);
                Assert.False(loaded.WaterRefraction);
                Assert.False(loaded.DynamicLights);
                Assert.False(loaded.Footprints);
                Assert.False(loaded.ParticlesEnabled);
                Assert.Equal("low", loaded.TerrainTextureQuality);
                Assert.Equal("medium", loaded.ObjectTextureQuality);
                Assert.Equal("high", loaded.ActorTextureQuality);
                Assert.Equal(1.4f, loaded.CameraPanSpeed, 3);
                Assert.Equal(1.5f, loaded.CameraKeySpeed, 3);
                Assert.Equal(0.75f, loaded.MouseSensitivity, 3);
                Assert.Equal("Wi-Fi", loaded.NetworkAdapter);
                Assert.Equal(2302, loaded.NetworkPort);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        /// <summary>Invalid extended option values are clamped or reset during normalization.</summary>
        [Fact]
        public void ShouldNormalizeInvalidExtendedOptions()
        {
            string path = TempProfile();
            try
            {
                PlayerProfile invalid = new PlayerProfile
                {
                    Resolution = "800x600",
                    Contrast = 9f,
                    ShadowsQuality = "ultra",
                    TerrainTextureQuality = "ultra",
                    ObjectTextureQuality = "ultra",
                    ActorTextureQuality = "ultra",
                    CameraKeySpeed = 9f,
                    MouseSensitivity = 0.1f,
                    NetworkAdapter = "Token Ring",
                    NetworkPort = 1
                };
                ProfileStore.Save(invalid, path);
                PlayerProfile loaded = ProfileStore.Load(path);

                Assert.Equal("1280x720", loaded.Resolution);
                Assert.Equal(1.3f, loaded.Contrast, 3);
                Assert.Equal("high", loaded.ShadowsQuality);
                Assert.Equal("high", loaded.TerrainTextureQuality);
                Assert.Equal("high", loaded.ObjectTextureQuality);
                Assert.Equal("high", loaded.ActorTextureQuality);
                Assert.Equal(2f, loaded.CameraKeySpeed, 3);
                Assert.Equal(0.5f, loaded.MouseSensitivity, 3);
                Assert.Equal("Auto", loaded.NetworkAdapter);
                Assert.Equal(47624, loaded.NetworkPort);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        /// <summary>Local profiles can be created, listed, switched and deleted without losing progress.</summary>
        [Fact]
        public void ShouldCreateSwitchListAndDeleteLocalProfiles()
        {
            string directory = Path.Combine(Path.GetTempPath(), "alis_profiles_" + Guid.NewGuid().ToString("N"));
            string active = Path.Combine(directory, "profile.json");
            try
            {
                ProfileStore.Save(new PlayerProfile { ProfileName = "Alpha" }, active);
                PlayerProfile beta = ProfileStore.CreateProfile("Beta", active);
                Assert.Equal("Beta", beta.ProfileName);

                beta.CompletedMissions = new List<string> { "thermopylae" };
                ProfileStore.Save(beta, active);
                PlayerProfile alpha = ProfileStore.SelectProfile("Alpha", active);
                Assert.NotNull(alpha);
                Assert.Equal("Alpha", alpha.ProfileName);

                List<string> names = ProfileStore.ListProfiles(active);
                Assert.Contains("Alpha", names);
                Assert.Contains("Beta", names);
                Assert.Equal(2, names.Count);

                PlayerProfile betaAgain = ProfileStore.SelectProfile("Beta", active);
                Assert.NotNull(betaAgain);
                Assert.Contains("thermopylae", betaAgain.CompletedMissions);

                Assert.True(ProfileStore.DeleteProfile("Alpha", active));
                Assert.Single(ProfileStore.ListProfiles(active));
                Assert.Null(ProfileStore.SelectProfile("Alpha", active));
                Assert.False(ProfileStore.DeleteProfile("Beta", active));
                Assert.False(ProfileStore.DeleteProfile("Missing", active));
            }
            finally
            {
                try { if (Directory.Exists(directory)) Directory.Delete(directory, true); } catch (Exception) { }
            }
        }
        /// <summary>New widescreen resolutions and the custom quality label normalize and persist.</summary>
        [Fact]
        public void ShouldAcceptExpandedResolutionsAndCustomQuality()
        {
            string path = TempProfile();
            try
            {
                PlayerProfile profile = new PlayerProfile
                {
                    Resolution = "2560x1440",
                    Quality = "custom"
                };
                ProfileStore.Save(profile, path);
                PlayerProfile loaded = ProfileStore.Load(path);
                Assert.Equal("2560x1440", loaded.Resolution);
                Assert.Equal("custom", loaded.Quality);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}
