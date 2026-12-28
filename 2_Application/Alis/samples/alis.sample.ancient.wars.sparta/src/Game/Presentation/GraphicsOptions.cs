//  --------------------------------------------------------------------------
//  File:GraphicsOptions.cs
//  Alis Sample RTS - graphics presets, texture LOD and resolution helpers
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Presentation
{
    /// <summary>
    ///     Pure helpers shared by the configuration screen and the renderer so graphics presets,
    ///     texture-quality scales and resolution choices are deterministic and testable.
    /// </summary>
    public static class GraphicsOptions
    {
        /// <summary>Supported 16:9 and 4:3 window resolutions in display order.</summary>
        public static readonly string[] Resolutions =
        {
            "1024x768", "1280x720", "1366x768", "1600x900", "1920x1080", "2560x1440"
        };

        /// <summary>Supported frame-rate caps in ascending order.</summary>
        public static readonly int[] FpsLimits = { 30, 60, 120 };

        /// <summary>Default frame-rate cap used by new and reset profiles.</summary>
        public const int DefaultFpsLimit = 60;

        /// <summary>Particle emission density range.</summary>
        public const float ParticleDensityMin = 0.25f;
        /// <summary>Maximum particle emission density multiplier.</summary>
        public const float ParticleDensityMax = 2f;
        /// <summary>Particle size range.</summary>
        public const float ParticleSizeMin = 0.5f;
        /// <summary>Maximum particle size multiplier.</summary>
        public const float ParticleSizeMax = 2f;
        /// <summary>Particle lifetime range.</summary>
        public const float ParticleLifetimeMin = 0.5f;
        /// <summary>Maximum particle lifetime multiplier.</summary>
        public const float ParticleLifetimeMax = 2f;
        /// <summary>Particle speed range.</summary>
        public const float ParticleSpeedMin = 0.5f;
        /// <summary>Maximum particle speed multiplier.</summary>
        public const float ParticleSpeedMax = 2f;
        /// <summary>Particle opacity range.</summary>
        public const float ParticleOpacityMin = 0.2f;
        /// <summary>Maximum particle opacity multiplier.</summary>
        public const float ParticleOpacityMax = 1.5f;
        /// <summary>Minimum active particle budget.</summary>
        public const int ParticleBudgetMin = 200;
        /// <summary>Maximum active particle budget.</summary>
        public const int ParticleBudgetMax = 5000;
        /// <summary>Particle budget adjustment step.</summary>
        public const int ParticleBudgetStep = 100;
        /// <summary>Wind influence range.</summary>
        public const float ParticleWindMin = 0f;
        /// <summary>Maximum wind influence multiplier.</summary>
        public const float ParticleWindMax = 2f;
        /// <summary>Shadow opacity range.</summary>
        public const float ShadowOpacityMin = 0.2f;
        /// <summary>Maximum shadow opacity multiplier.</summary>
        public const float ShadowOpacityMax = 2f;
        /// <summary>Shadow softness range.</summary>
        public const float ShadowSoftnessMin = 0.25f;
        /// <summary>Maximum shadow softness multiplier.</summary>
        public const float ShadowSoftnessMax = 2f;
        /// <summary>Shadow size range.</summary>
        public const float ShadowSizeMin = 0.5f;
        /// <summary>Maximum shadow size multiplier.</summary>
        public const float ShadowSizeMax = 2f;
        /// <summary>Sun/shadow horizontal and vertical offset range.</summary>
        public const float ShadowOffsetMin = -1f;
        /// <summary>Maximum sun/shadow offset.</summary>
        public const float ShadowOffsetMax = 1f;
        /// <summary>Dynamic light intensity range.</summary>
        public const float LightIntensityMin = 0.25f;
        /// <summary>Maximum dynamic light intensity multiplier.</summary>
        public const float LightIntensityMax = 2.5f;
        /// <summary>Dynamic light radius range.</summary>
        public const float LightRadiusMin = 0.5f;
        /// <summary>Maximum dynamic light radius multiplier.</summary>
        public const float LightRadiusMax = 2f;
        /// <summary>Dynamic light flicker range.</summary>
        public const float LightFlickerMin = 0f;
        /// <summary>Maximum dynamic light flicker amplitude.</summary>
        public const float LightFlickerMax = 2f;
        /// <summary>Night darkness range.</summary>
        public const float NightDarknessMin = 0f;
        /// <summary>Maximum night darkness multiplier.</summary>
        public const float NightDarknessMax = 2f;
        /// <summary>Default active particle budget matching the authored particle look.</summary>
        public const int DefaultParticleBudget = 1800;

        /// <summary>Returns true when a resolution label is in the supported list.</summary>
        /// <param name="resolution">Resolution label such as 1600x900.</param>
        /// <returns>True when supported.</returns>
        public static bool IsSupportedResolution(string resolution)
        {
            if (string.IsNullOrEmpty(resolution))
            {
                return false;
            }

            for (int i = 0; i < Resolutions.Length; i++)
            {
                if (string.Equals(Resolutions[i], resolution, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Returns true when a frame-rate cap is one of the supported values.</summary>
        /// <param name="fps">Frame-rate cap in frames per second.</param>
        /// <returns>True when supported.</returns>
        public static bool IsSupportedFpsLimit(int fps)
        {
            for (int i = 0; i < FpsLimits.Length; i++)
            {
                if (FpsLimits[i] == fps)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Returns the given frame-rate cap when supported, otherwise the default cap.</summary>
        /// <param name="fps">Requested frame-rate cap.</param>
        /// <returns>A supported cap (30, 60 or 120).</returns>
        public static int NormalizeFpsLimit(int fps)
        {
            return IsSupportedFpsLimit(fps) ? fps : DefaultFpsLimit;
        }

        /// <summary>Cycles the frame-rate cap list forward or backward.</summary>
        /// <param name="current">Current cap in frames per second.</param>
        /// <param name="direction">+1 next or -1 previous.</param>
        /// <returns>The next supported cap.</returns>
        public static int CycleFpsLimit(int current, int direction)
        {
            int index = 1;
            for (int i = 0; i < FpsLimits.Length; i++)
            {
                if (FpsLimits[i] == current)
                {
                    index = i;
                    break;
                }
            }

            int next = ((index + direction) % FpsLimits.Length + FpsLimits.Length) % FpsLimits.Length;
            return FpsLimits[next];
        }

        /// <summary>Cycles the resolution list forward or backward.</summary>
        /// <param name="current">Current resolution label.</param>
        /// <param name="direction">+1 next or -1 previous.</param>
        /// <returns>The next supported resolution label.</returns>
        public static string CycleResolution(string current, int direction)
        {
            int index = 1;
            for (int i = 0; i < Resolutions.Length; i++)
            {
                if (string.Equals(Resolutions[i], current, StringComparison.OrdinalIgnoreCase))
                {
                    index = i;
                    break;
                }
            }

            int next = ((index + direction) % Resolutions.Length + Resolutions.Length) % Resolutions.Length;
            return Resolutions[next];
        }

        /// <summary>Applies a master quality preset to the dependent graphics options.</summary>
        /// <param name="profile">Profile to update.</param>
        /// <param name="quality">One of high, medium or low.</param>
        public static void ApplyQualityPreset(PlayerProfile profile, string quality)
        {
            if (profile == null)
            {
                return;
            }

            switch (quality)
            {
                case "low":
                    profile.Quality = "low";
                    profile.ShadowsQuality = "low";
                    profile.WaterReflections = false;
                    profile.WaterRefraction = false;
                    profile.DynamicLights = false;
                    profile.Footprints = false;
                    profile.ParticlesEnabled = false;
                    profile.TerrainTextureQuality = "low";
                    profile.ObjectTextureQuality = "low";
                    profile.ActorTextureQuality = "low";
                    profile.ParticleDensity = 0.5f;
                    profile.ParticleSize = 0.85f;
                    profile.ParticleLifetime = 0.8f;
                    profile.ParticleSpeed = 1f;
                    profile.ParticleOpacity = 0.7f;
                    profile.ParticleBudget = 600;
                    profile.ParticleWind = 1f;
                    profile.ShadowOpacity = 0.8f;
                    profile.ShadowSoftness = 1f;
                    profile.ShadowSize = 1f;
                    profile.ShadowOffsetX = 0f;
                    profile.ShadowOffsetY = 0f;
                    profile.LightIntensity = 0.7f;
                    profile.LightRadius = 0.75f;
                    profile.LightFlicker = 0.5f;
                    profile.NightDarkness = 0.8f;
                    break;
                case "medium":
                    profile.Quality = "medium";
                    profile.ShadowsQuality = "medium";
                    profile.WaterReflections = true;
                    profile.WaterRefraction = false;
                    profile.DynamicLights = true;
                    profile.Footprints = true;
                    profile.ParticlesEnabled = true;
                    profile.TerrainTextureQuality = "medium";
                    profile.ObjectTextureQuality = "medium";
                    profile.ActorTextureQuality = "medium";
                    profile.ParticleDensity = 0.8f;
                    profile.ParticleSize = 1f;
                    profile.ParticleLifetime = 1f;
                    profile.ParticleSpeed = 1f;
                    profile.ParticleOpacity = 0.9f;
                    profile.ParticleBudget = 1200;
                    profile.ParticleWind = 1f;
                    profile.ShadowOpacity = 0.9f;
                    profile.ShadowSoftness = 1.2f;
                    profile.ShadowSize = 1f;
                    profile.ShadowOffsetX = 0f;
                    profile.ShadowOffsetY = 0f;
                    profile.LightIntensity = 0.85f;
                    profile.LightRadius = 0.9f;
                    profile.LightFlicker = 0.75f;
                    profile.NightDarkness = 0.9f;
                    break;
                default:
                    profile.Quality = "high";
                    profile.ShadowsQuality = "high";
                    profile.WaterReflections = true;
                    profile.WaterRefraction = true;
                    profile.DynamicLights = true;
                    profile.Footprints = true;
                    profile.ParticlesEnabled = true;
                    profile.TerrainTextureQuality = "high";
                    profile.ObjectTextureQuality = "high";
                    profile.ActorTextureQuality = "high";
                    profile.ParticleDensity = 1f;
                    profile.ParticleSize = 1f;
                    profile.ParticleLifetime = 1f;
                    profile.ParticleSpeed = 1f;
                    profile.ParticleOpacity = 1f;
                    profile.ParticleBudget = DefaultParticleBudget;
                    profile.ParticleWind = 1f;
                    profile.ShadowOpacity = 1f;
                    profile.ShadowSoftness = 1f;
                    profile.ShadowSize = 1f;
                    profile.ShadowOffsetX = 0f;
                    profile.ShadowOffsetY = 0f;
                    profile.LightIntensity = 1f;
                    profile.LightRadius = 1f;
                    profile.LightFlicker = 1f;
                    profile.NightDarkness = 1f;
                    break;
            }
        }

        /// <summary>Maps a value inside [min, max] to a clamped slider fraction in [0, 1].</summary>
        /// <param name="value">Current value.</param>
        /// <param name="min">Minimum bound.</param>
        /// <param name="max">Maximum bound.</param>
        /// <returns>Normalized fraction for the HUD slider track.</returns>
        public static float SliderFraction(float value, float min, float max)
        {
            if (max <= min || float.IsNaN(value) || float.IsInfinity(value))
            {
                return 0f;
            }

            return Math.Clamp((value - min) / (max - min), 0f, 1f);
        }

        /// <summary>Clamps every particle, shadow and light style value to its supported range.</summary>
        /// <param name="profile">Profile to normalize.</param>
        public static void NormalizeEffects(PlayerProfile profile)
        {
            if (profile == null)
            {
                return;
            }

            profile.ParticleDensity = NormalizeEffect(profile.ParticleDensity, ParticleDensityMin, ParticleDensityMax, 1f);
            profile.ParticleSize = NormalizeEffect(profile.ParticleSize, ParticleSizeMin, ParticleSizeMax, 1f);
            profile.ParticleLifetime = NormalizeEffect(profile.ParticleLifetime, ParticleLifetimeMin, ParticleLifetimeMax, 1f);
            profile.ParticleSpeed = NormalizeEffect(profile.ParticleSpeed, ParticleSpeedMin, ParticleSpeedMax, 1f);
            profile.ParticleOpacity = NormalizeEffect(profile.ParticleOpacity, ParticleOpacityMin, ParticleOpacityMax, 1f);
            profile.ParticleBudget = Math.Clamp(profile.ParticleBudget, ParticleBudgetMin, ParticleBudgetMax);
            profile.ParticleWind = NormalizeEffect(profile.ParticleWind, ParticleWindMin, ParticleWindMax, 1f);
            profile.ShadowOpacity = NormalizeEffect(profile.ShadowOpacity, ShadowOpacityMin, ShadowOpacityMax, 1f);
            profile.ShadowSoftness = NormalizeEffect(profile.ShadowSoftness, ShadowSoftnessMin, ShadowSoftnessMax, 1f);
            profile.ShadowSize = NormalizeEffect(profile.ShadowSize, ShadowSizeMin, ShadowSizeMax, 1f);
            profile.ShadowOffsetX = NormalizeEffect(profile.ShadowOffsetX, ShadowOffsetMin, ShadowOffsetMax, 0f);
            profile.ShadowOffsetY = NormalizeEffect(profile.ShadowOffsetY, ShadowOffsetMin, ShadowOffsetMax, 0f);
            profile.LightIntensity = NormalizeEffect(profile.LightIntensity, LightIntensityMin, LightIntensityMax, 1f);
            profile.LightRadius = NormalizeEffect(profile.LightRadius, LightRadiusMin, LightRadiusMax, 1f);
            profile.LightFlicker = NormalizeEffect(profile.LightFlicker, LightFlickerMin, LightFlickerMax, 1f);
            profile.NightDarkness = NormalizeEffect(profile.NightDarkness, NightDarknessMin, NightDarknessMax, 1f);
        }

        /// <summary>
        /// Normalizes the effect using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The float</returns>
        private static float NormalizeEffect(float value, float min, float max, float fallback)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                return fallback;
            }

            return Math.Clamp(value, min, max);
        }

        /// <summary>Cycles the master quality preset: custom → high → medium → low → high.</summary>
        /// <param name="current">Current quality label.</param>
        /// <returns>The next preset label.</returns>
        public static string NextQuality(string current)
        {
            switch (current)
            {
                case "high": return "medium";
                case "medium": return "low";
                default: return "high";
            }
        }

        /// <summary>Cycles one texture quality label high → medium → low → high.</summary>
        /// <param name="current">Current texture quality label.</param>
        /// <returns>The next label.</returns>
        public static string NextTextureQuality(string current)
        {
            switch (current)
            {
                case "high": return "medium";
                case "medium": return "low";
                default: return "high";
            }
        }

        /// <summary>Returns the texture upload scale for a texture-quality label.</summary>
        /// <param name="quality">high, medium, low or custom.</param>
        /// <returns>Scale in (0, 1]; 1 for high.</returns>
        public static float TextureScaleForQuality(string quality)
        {
            switch (quality)
            {
                case "low": return 0.5f;
                case "medium": return 0.75f;
                default: return 1f;
            }
        }

        /// <summary>
        ///     Chooses the texture-quality scale for a resource name using the terrain, object or
        ///     actor bucket of the profile.
        /// </summary>
        /// <param name="resourceName">Sprite sheet or resource name.</param>
        /// <param name="profile">Active profile, or null for full quality.</param>
        /// <returns>Texture upload scale in (0, 1].</returns>
        public static float TextureScaleForResource(string resourceName, PlayerProfile profile)
        {
            if (profile == null || string.IsNullOrEmpty(resourceName))
            {
                return 1f;
            }

            string name = resourceName.ToLowerInvariant();
            string quality;
            if (name.StartsWith("chunk_", StringComparison.Ordinal) || name.Contains("water"))
            {
                quality = profile.TerrainTextureQuality;
            }
            else if (name.StartsWith("u_", StringComparison.Ordinal))
            {
                quality = profile.ActorTextureQuality;
            }
            else
            {
                quality = profile.ObjectTextureQuality;
            }

            return TextureScaleForQuality(quality);
        }
    }
}
