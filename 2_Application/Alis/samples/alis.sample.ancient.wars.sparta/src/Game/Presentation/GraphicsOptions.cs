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
                    break;
            }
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
