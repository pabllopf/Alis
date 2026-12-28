// --------------------------------------------------------------------------
//  File:SurvivalNoise.cs
//  Alis: WILDERNESS - The Last Survivor - deterministic value noise and fBm
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.Survival
{
    /// <summary>Deterministic hash-based value noise and fractal Brownian motion.</summary>
    public static class SurvivalNoise
    {
        /// <summary>Returns a deterministic hash value in [0, 1] for an integer coordinate and seed.</summary>
        /// <param name="x">Integer X.</param>
        /// <param name="y">Integer Y.</param>
        /// <param name="seed">Seed.</param>
        /// <returns>Hash in [0, 1].</returns>
        public static float Hash(int x, int y, uint seed)
        {
            uint h = seed ^ ((uint) x * 0x9E3779B1u) ^ ((uint) y * 0x85EBCA77u);
            h ^= h >> 15;
            h *= 0xC2B2AE3Du;
            h ^= h >> 13;
            h *= 0x27D4EB2Fu;
            h ^= h >> 16;
            return (h & 0x00FFFFFFu) / 16777216f;
        }

        /// <summary>Smoothly interpolated 2D value noise in [0, 1].</summary>
        /// <param name="x">X coordinate.</param>
        /// <param name="y">Y coordinate.</param>
        /// <param name="seed">Seed.</param>
        /// <returns>Noise value in [0, 1].</returns>
        public static float Value(float x, float y, uint seed)
        {
            int x0 = (int) Math.Floor(x);
            int y0 = (int) Math.Floor(y);
            float tx = x - x0;
            float ty = y - y0;
            float sx = tx * tx * (3f - 2f * tx);
            float sy = ty * ty * (3f - 2f * ty);
            float a = Hash(x0, y0, seed);
            float b = Hash(x0 + 1, y0, seed);
            float c = Hash(x0, y0 + 1, seed);
            float d = Hash(x0 + 1, y0 + 1, seed);
            float top = a + (b - a) * sx;
            float bottom = c + (d - c) * sx;
            return top + (bottom - top) * sy;
        }

        /// <summary>Fractal Brownian motion combining multiple noise octaves in [0, 1].</summary>
        /// <param name="x">X coordinate.</param>
        /// <param name="y">Y coordinate.</param>
        /// <param name="seed">Seed.</param>
        /// <param name="octaves">Number of octaves.</param>
        /// <returns>Noise value in [0, 1].</returns>
        public static float Fbm(float x, float y, uint seed, int octaves = 4)
        {
            float amplitude = 1f;
            float frequency = 1f;
            float sum = 0f;
            float total = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Value(x * frequency, y * frequency, seed + (uint) (i * 1013)) * amplitude;
                total += amplitude;
                amplitude *= 0.5f;
                frequency *= 2f;
            }

            return total <= 0f ? 0.5f : sum / total;
        }
    }
}
