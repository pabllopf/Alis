// --------------------------------------------------------------------------
//  File: LightingRenderer.cs
//  Alis: INFERNAL PROTOCOL - ambient, static/dynamic lights, flicker, distance fog and tinting
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Definition;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The lighting sample
    /// </summary>
    public struct LightingSample
    {
        /// <summary>
        /// The 
        /// </summary>
        public float R;
        /// <summary>
        /// The 
        /// </summary>
        public float G;
        /// <summary>
        /// The 
        /// </summary>
        public float B;
    }

    /// <summary>
    /// The lighting renderer class
    /// </summary>
    public sealed class LightingRenderer
    {
        /// <summary>
        /// Samples the definition
        /// </summary>
        /// <param name="definition">The definition</param>
        /// <param name="map">The map</param>
        /// <param name="effects">The effects</param>
        /// <param name="time">The time</param>
        /// <param name="worldPos">The world pos</param>
        /// <param name="worldZ">The world</param>
        /// <returns>The sample</returns>
        public LightingSample Sample(LevelDefinition definition, WorldMap map, ExplosionSystem effects, float time, Vec2 worldPos, float worldZ)
        {
            float ar = definition != null ? definition.AmbientR : 0.45f;
            float ag = definition != null ? definition.AmbientG : 0.45f;
            float ab = definition != null ? definition.AmbientB : 0.52f;
            float r = ar, g = ag, b = ab;
            if (map != null)
            {
                for (int i = 0; i < map.Lights.Count; i++)
                {
                    LightSource l = map.Lights[i];
                    if (l == null || !l.Active) continue;
                    AddLight(l, time, worldPos, worldZ, ref r, ref g, ref b);
                }
            }

            if (effects != null && effects.Lighting != null)
            {
                var dynamicLights = effects.Lighting.DynamicLights;
                for (int i = 0; i < dynamicLights.Count; i++)
                {
                    DynamicLight dl = dynamicLights[i];
                    if (!dl.Active || dl.Light == null) continue;
                    AddLight(dl.Light, time, worldPos, worldZ, ref r, ref g, ref b);
                }
            }

            LightingSample sample;
            sample.R = Math.Min(2.2f, r);
            sample.G = Math.Min(2.2f, g);
            sample.B = Math.Min(2.2f, b);
            return sample;
        }

        /// <summary>
        /// Adds the light using the specified l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="time">The time</param>
        /// <param name="pos">The pos</param>
        /// <param name="z">The </param>
        /// <param name="r">The </param>
        /// <param name="g">The </param>
        /// <param name="b">The </param>
        private static void AddLight(LightSource l, float time, Vec2 pos, float z, ref float r, ref float g, ref float b)
        {
            float dx = l.Position.X - pos.X;
            float dy = l.Position.Y - pos.Y;
            float dz = (l.Z - z) * 0.65f;
            float distSq = dx * dx + dy * dy + dz * dz;
            float radius = Math.Max(0.1f, l.Radius);
            if (distSq >= radius * radius) return;
            float dist = (float)Math.Sqrt(distSq);
            float falloff = 1f - dist / radius;
            falloff = falloff * falloff * (3f - 2f * falloff);
            float intensity = l.Intensity * falloff;
            if (l.Flicker)
            {
                float flicker = 0.78f + 0.22f * (float)Math.Sin(time * 9.4f + l.Phase) *
                    (0.7f + 0.3f * (float)Math.Sin(time * 23.1f + l.Phase * 1.7f));
                intensity *= flicker;
            }

            r += l.R * intensity;
            g += l.G * intensity;
            b += l.B * intensity;
        }

        /// <summary>
        /// Fogs the factor using the specified distance
        /// </summary>
        /// <param name="distance">The distance</param>
        /// <returns>The float</returns>
        public static float FogFactor(float distance)
        {
            return GameConfig.Clamp(1f - distance / GameConfig.FogDistance, GameConfig.FogMinFactor, 1f);
        }

        /// <summary>
        /// Returns the tint using the specified light
        /// </summary>
        /// <param name="light">The light</param>
        /// <param name="distance">The distance</param>
        /// <param name="sideShade">The side shade</param>
        /// <returns>The color</returns>
        public static Color ToTint(LightingSample light, float distance, float sideShade = 1f)
        {
            float fog = FogFactor(distance) * sideShade;
            return new Color(
                GameConfig.ClampInt((int)(light.R * 175f * fog), 0, 255),
                GameConfig.ClampInt((int)(light.G * 175f * fog), 0, 255),
                GameConfig.ClampInt((int)(light.B * 175f * fog), 0, 255),
                255);
        }

        /// <summary>
        /// Shades the sample using the specified base color
        /// </summary>
        /// <param name="baseColor">The base color</param>
        /// <param name="light">The light</param>
        /// <param name="distance">The distance</param>
        /// <param name="emissive">The emissive</param>
        /// <returns>The color</returns>
        public static Color ShadeSample(Color32 baseColor, LightingSample light, float distance, float emissive = 0f)
        {
            float fog = FogFactor(distance);
            float rr = baseColor.R * (light.R * 0.72f + emissive) * fog;
            float gg = baseColor.G * (light.G * 0.72f + emissive) * fog;
            float bb = baseColor.B * (light.B * 0.72f + emissive) * fog;
            return new Color(GameConfig.ClampInt((int)rr, 0, 255), GameConfig.ClampInt((int)gg, 0, 255),
                GameConfig.ClampInt((int)bb, 0, 255), 255);
        }
    }
}
