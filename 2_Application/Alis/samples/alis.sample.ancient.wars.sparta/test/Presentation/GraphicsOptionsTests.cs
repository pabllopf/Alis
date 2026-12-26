//  --------------------------------------------------------------------------
//  File:GraphicsOptionsTests.cs
//  Alis Sample RTS - tests for graphics presets, texture LOD and resolution cycling
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Presentation
{
    /// <summary>Tests the pure graphics option helpers that drive the live renderer.</summary>
    public class GraphicsOptionsTests
    {
        /// <summary>Each quality preset configures shadows, water, lights, particles and texture detail coherently.</summary>
        [Theory]
        [InlineData("low", "low", false, false, false, false, false, "low")]
        [InlineData("medium", "medium", true, false, true, true, true, "medium")]
        [InlineData("high", "high", true, true, true, true, true, "high")]
        public void ShouldApplyCompleteQualityPresets(string quality, string shadows, bool reflections, bool refraction,
            bool lights, bool footprints, bool particles, string textures)
        {
            PlayerProfile profile = new PlayerProfile();
            GraphicsOptions.ApplyQualityPreset(profile, quality);

            Assert.Equal(quality, profile.Quality);
            Assert.Equal(shadows, profile.ShadowsQuality);
            Assert.Equal(reflections, profile.WaterReflections);
            Assert.Equal(refraction, profile.WaterRefraction);
            Assert.Equal(lights, profile.DynamicLights);
            Assert.Equal(footprints, profile.Footprints);
            Assert.Equal(particles, profile.ParticlesEnabled);
            Assert.Equal(textures, profile.TerrainTextureQuality);
            Assert.Equal(textures, profile.ObjectTextureQuality);
            Assert.Equal(textures, profile.ActorTextureQuality);
        }

        /// <summary>Effect style ranges clamp, presets configure particles/shadows/lights and sliders map fractions.</summary>
        [Fact]
        public void ShouldNormalizeAndPresetParticleShadowAndLightOptions()
        {
            PlayerProfile defaults = new PlayerProfile();
            Assert.Equal(1f, defaults.ParticleDensity, 3);
            Assert.Equal(1f, defaults.ParticleSize, 3);
            Assert.Equal(1f, defaults.ParticleLifetime, 3);
            Assert.Equal(1f, defaults.ParticleSpeed, 3);
            Assert.Equal(1f, defaults.ParticleOpacity, 3);
            Assert.Equal(1800, defaults.ParticleBudget);
            Assert.Equal(1f, defaults.ParticleWind, 3);
            Assert.Equal(1f, defaults.ShadowOpacity, 3);
            Assert.Equal(1f, defaults.ShadowSoftness, 3);
            Assert.Equal(1f, defaults.ShadowSize, 3);
            Assert.Equal(0f, defaults.ShadowOffsetX, 3);
            Assert.Equal(0f, defaults.ShadowOffsetY, 3);
            Assert.Equal(1f, defaults.LightIntensity, 3);
            Assert.Equal(1f, defaults.LightRadius, 3);
            Assert.Equal(1f, defaults.LightFlicker, 3);
            Assert.Equal(1f, defaults.NightDarkness, 3);

            PlayerProfile low = new PlayerProfile();
            GraphicsOptions.ApplyQualityPreset(low, "low");
            Assert.Equal(0.5f, low.ParticleDensity, 3);
            Assert.Equal(600, low.ParticleBudget);
            Assert.Equal(0.8f, low.ShadowOpacity, 3);
            Assert.Equal(0.7f, low.LightIntensity, 3);
            Assert.Equal(0.8f, low.NightDarkness, 3);

            PlayerProfile medium = new PlayerProfile();
            GraphicsOptions.ApplyQualityPreset(medium, "medium");
            Assert.Equal(0.8f, medium.ParticleDensity, 3);
            Assert.Equal(1200, medium.ParticleBudget);
            Assert.Equal(1.2f, medium.ShadowSoftness, 3);
            Assert.Equal(0.85f, medium.LightIntensity, 3);

            PlayerProfile invalid = new PlayerProfile
            {
                ParticleDensity = 99f,
                ParticleSize = -1f,
                ParticleLifetime = float.NaN,
                ParticleSpeed = 0f,
                ParticleOpacity = 99f,
                ParticleBudget = 99999,
                ParticleWind = -5f,
                ShadowOpacity = 99f,
                ShadowSoftness = 0f,
                ShadowSize = 99f,
                ShadowOffsetX = -99f,
                ShadowOffsetY = 99f,
                LightIntensity = 0f,
                LightRadius = 99f,
                LightFlicker = -5f,
                NightDarkness = 99f
            };
            GraphicsOptions.NormalizeEffects(invalid);
            Assert.Equal(GraphicsOptions.ParticleDensityMax, invalid.ParticleDensity, 3);
            Assert.Equal(GraphicsOptions.ParticleSizeMin, invalid.ParticleSize, 3);
            Assert.Equal(1f, invalid.ParticleLifetime, 3);
            Assert.Equal(GraphicsOptions.ParticleSpeedMin, invalid.ParticleSpeed, 3);
            Assert.Equal(GraphicsOptions.ParticleOpacityMax, invalid.ParticleOpacity, 3);
            Assert.Equal(GraphicsOptions.ParticleBudgetMax, invalid.ParticleBudget);
            Assert.Equal(GraphicsOptions.ParticleWindMin, invalid.ParticleWind, 3);
            Assert.Equal(GraphicsOptions.ShadowOpacityMax, invalid.ShadowOpacity, 3);
            Assert.Equal(GraphicsOptions.ShadowSoftnessMin, invalid.ShadowSoftness, 3);
            Assert.Equal(GraphicsOptions.ShadowSizeMax, invalid.ShadowSize, 3);
            Assert.Equal(GraphicsOptions.ShadowOffsetMin, invalid.ShadowOffsetX, 3);
            Assert.Equal(GraphicsOptions.ShadowOffsetMax, invalid.ShadowOffsetY, 3);
            Assert.Equal(GraphicsOptions.LightIntensityMin, invalid.LightIntensity, 3);
            Assert.Equal(GraphicsOptions.LightRadiusMax, invalid.LightRadius, 3);
            Assert.Equal(GraphicsOptions.LightFlickerMin, invalid.LightFlicker, 3);
            Assert.Equal(GraphicsOptions.NightDarknessMax, invalid.NightDarkness, 3);
            Assert.Equal(1f, GraphicsOptions.SliderFraction(5f, 1f, 3f), 3);
            Assert.Equal(0.5f, GraphicsOptions.SliderFraction(2f, 1f, 3f), 3);
            Assert.Equal(1f, GraphicsOptions.SliderFraction(99f, 1f, 3f), 3);
            Assert.Equal(0f, GraphicsOptions.SliderFraction(float.NaN, 1f, 3f), 3);
        }

        /// <summary>Quality cycling wraps through presets and lands on high from custom.</summary>
        [Fact]
        public void ShouldCycleQualityAndTextureQuality()
        {
            Assert.Equal("high", GraphicsOptions.NextQuality("custom"));
            Assert.Equal("medium", GraphicsOptions.NextQuality("high"));
            Assert.Equal("low", GraphicsOptions.NextQuality("medium"));
            Assert.Equal("high", GraphicsOptions.NextQuality("low"));
            Assert.Equal("medium", GraphicsOptions.NextTextureQuality("high"));
            Assert.Equal("low", GraphicsOptions.NextTextureQuality("medium"));
            Assert.Equal("high", GraphicsOptions.NextTextureQuality("low"));
            Assert.Equal(1f, GraphicsOptions.TextureScaleForQuality("high"));
            Assert.Equal(0.75f, GraphicsOptions.TextureScaleForQuality("medium"));
            Assert.Equal(0.5f, GraphicsOptions.TextureScaleForQuality("low"));
        }

        /// <summary>Texture quality is mapped to the terrain, object or actor bucket from the resource name.</summary>
        [Fact]
        public void ShouldSelectTextureScaleByResourceCategory()
        {
            PlayerProfile profile = new PlayerProfile
            {
                TerrainTextureQuality = "low",
                ObjectTextureQuality = "medium",
                ActorTextureQuality = "high"
            };

            Assert.Equal(0.5f, GraphicsOptions.TextureScaleForResource("chunk_mountain_pass_r0_c0.bmp", profile));
            Assert.Equal(0.5f, GraphicsOptions.TextureScaleForResource("p_water_sheet.bmp", profile));
            Assert.Equal(0.75f, GraphicsOptions.TextureScaleForResource("b_acropolis_sheet.bmp", profile));
            Assert.Equal(0.75f, GraphicsOptions.TextureScaleForResource("p_rubble.bmp", profile));
            Assert.Equal(1f, GraphicsOptions.TextureScaleForResource("u_hoplite_sheet.bmp", profile));
            Assert.Equal(1f, GraphicsOptions.TextureScaleForResource("anything.bmp", null));
        }

        /// <summary>Frame-rate caps accept only 30, 60 and 120 FPS and cycle with wrap-around.</summary>
        [Fact]
        public void ShouldValidateAndCycleFpsLimits()
        {
            Assert.Equal(new[] { 30, 60, 120 }, GraphicsOptions.FpsLimits);
            Assert.Equal(60, GraphicsOptions.DefaultFpsLimit);
            Assert.All(GraphicsOptions.FpsLimits, fps => Assert.True(GraphicsOptions.IsSupportedFpsLimit(fps)));
            Assert.False(GraphicsOptions.IsSupportedFpsLimit(0));
            Assert.False(GraphicsOptions.IsSupportedFpsLimit(144));
            Assert.Equal(60, GraphicsOptions.NormalizeFpsLimit(37));
            Assert.Equal(30, GraphicsOptions.NormalizeFpsLimit(30));
            Assert.Equal(120, GraphicsOptions.CycleFpsLimit(60, 1));
            Assert.Equal(30, GraphicsOptions.CycleFpsLimit(120, 1));
            Assert.Equal(60, GraphicsOptions.CycleFpsLimit(30, 1));
            Assert.Equal(30, GraphicsOptions.CycleFpsLimit(60, -1));
            Assert.Equal(120, GraphicsOptions.CycleFpsLimit(30, -1));
        }

        /// <summary>Resolution cycling moves through the supported list and wraps around.</summary>
        [Fact]
        public void ShouldCycleSupportedResolutions()
        {
            Assert.All(GraphicsOptions.Resolutions, resolution => Assert.True(GraphicsOptions.IsSupportedResolution(resolution)));
            Assert.False(GraphicsOptions.IsSupportedResolution("640x480"));
            Assert.Equal("1366x768", GraphicsOptions.CycleResolution("1280x720", 1));
            Assert.Equal("1280x720", GraphicsOptions.CycleResolution("1024x768", 1));
            Assert.Equal("2560x1440", GraphicsOptions.CycleResolution("1024x768", -1));
            Assert.Equal("1024x768", GraphicsOptions.CycleResolution("2560x1440", 1));
        }
    }
}
