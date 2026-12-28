//  --------------------------------------------------------------------------
//  File:MultiProfileAndOptionsTests.cs
//  Alis Sample RTS - tests for local identities and extended video/network options
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Persistence
{
    /// <summary>Tests multiple local profiles and the extended options persisted by the settings screens.</summary>
    public class MultiProfileAndOptionsTests
    {
        /// <summary>
        /// Temps the profile
        /// </summary>
        /// <returns>The string</returns>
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

        /// <summary>Particle, shadow and light customization survives JSON roundtrip and normalizes invalid values.</summary>
        [Fact]
        public void ShouldRoundTripAndNormalizeEffectOptions()
        {
            string path = TempProfile();
            try
            {
                PlayerProfile saved = new PlayerProfile
                {
                    ParticleDensity = 1.75f,
                    ParticleSize = 1.4f,
                    ParticleLifetime = 1.3f,
                    ParticleSpeed = 0.8f,
                    ParticleOpacity = 1.25f,
                    ParticleBudget = 3200,
                    ParticleWind = 1.5f,
                    ShadowOpacity = 1.6f,
                    ShadowSoftness = 1.4f,
                    ShadowSize = 1.3f,
                    ShadowOffsetX = -0.4f,
                    ShadowOffsetY = 0.6f,
                    LightIntensity = 1.8f,
                    LightRadius = 1.25f,
                    LightFlicker = 1.5f,
                    NightDarkness = 1.2f
                };
                ProfileStore.Save(saved, path);
                PlayerProfile loaded = ProfileStore.Load(path);
                Assert.Equal(1.75f, loaded.ParticleDensity, 3);
                Assert.Equal(1.4f, loaded.ParticleSize, 3);
                Assert.Equal(1.3f, loaded.ParticleLifetime, 3);
                Assert.Equal(0.8f, loaded.ParticleSpeed, 3);
                Assert.Equal(1.25f, loaded.ParticleOpacity, 3);
                Assert.Equal(3200, loaded.ParticleBudget);
                Assert.Equal(1.5f, loaded.ParticleWind, 3);
                Assert.Equal(1.6f, loaded.ShadowOpacity, 3);
                Assert.Equal(1.4f, loaded.ShadowSoftness, 3);
                Assert.Equal(1.3f, loaded.ShadowSize, 3);
                Assert.Equal(-0.4f, loaded.ShadowOffsetX, 3);
                Assert.Equal(0.6f, loaded.ShadowOffsetY, 3);
                Assert.Equal(1.8f, loaded.LightIntensity, 3);
                Assert.Equal(1.25f, loaded.LightRadius, 3);
                Assert.Equal(1.5f, loaded.LightFlicker, 3);
                Assert.Equal(1.2f, loaded.NightDarkness, 3);

                PlayerProfile invalid = new PlayerProfile
                {
                    ParticleDensity = 99f,
                    ParticleSize = 0f,
                    ParticleBudget = 1,
                    ParticleWind = 99f,
                    ShadowOpacity = 0f,
                    ShadowSoftness = 99f,
                    ShadowSize = 0f,
                    ShadowOffsetX = -99f,
                    ShadowOffsetY = 99f,
                    LightIntensity = 0f,
                    LightRadius = 0f,
                    LightFlicker = 99f,
                    NightDarkness = 99f
                };
                ProfileStore.Save(invalid, path);
                PlayerProfile normalized = ProfileStore.Load(path);
                Assert.Equal(GraphicsOptions.ParticleDensityMax, normalized.ParticleDensity, 3);
                Assert.Equal(GraphicsOptions.ParticleSizeMin, normalized.ParticleSize, 3);
                Assert.Equal(GraphicsOptions.ParticleBudgetMin, normalized.ParticleBudget);
                Assert.Equal(GraphicsOptions.ParticleWindMax, normalized.ParticleWind, 3);
                Assert.Equal(GraphicsOptions.ShadowOpacityMin, normalized.ShadowOpacity, 3);
                Assert.Equal(GraphicsOptions.ShadowSoftnessMax, normalized.ShadowSoftness, 3);
                Assert.Equal(GraphicsOptions.ShadowSizeMin, normalized.ShadowSize, 3);
                Assert.Equal(GraphicsOptions.ShadowOffsetMin, normalized.ShadowOffsetX, 3);
                Assert.Equal(GraphicsOptions.ShadowOffsetMax, normalized.ShadowOffsetY, 3);
                Assert.Equal(GraphicsOptions.LightIntensityMin, normalized.LightIntensity, 3);
                Assert.Equal(GraphicsOptions.LightRadiusMin, normalized.LightRadius, 3);
                Assert.Equal(GraphicsOptions.LightFlickerMax, normalized.LightFlicker, 3);
                Assert.Equal(GraphicsOptions.NightDarknessMax, normalized.NightDarkness, 3);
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
