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
