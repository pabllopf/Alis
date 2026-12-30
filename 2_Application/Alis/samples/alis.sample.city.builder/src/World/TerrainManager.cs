// --------------------------------------------------------------------------
//  File: TerrainManager.cs
//  Alis: METROPOLIS - CITY ARCHITECT - deterministic terrain generation and rules
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Generates the city terrain deterministically and exposes terrain construction rules.</summary>
    public static class TerrainManager
    {
        /// <summary>Returns whether a terrain type can host buildings and roads.</summary>
        public static bool IsBuildable(TerrainType terrain)
        {
            return terrain != TerrainType.Water && terrain != TerrainType.Road;
        }

        /// <summary>Returns whether a terrain type can be replaced by a road.</summary>
        public static bool AllowsRoad(TerrainType terrain)
        {
            return terrain != TerrainType.Water;
        }

        /// <summary>Returns whether a terrain type blocks water pipes.</summary>
        public static bool AllowsPipe(TerrainType terrain)
        {
            return terrain != TerrainType.Water && terrain != TerrainType.Road;
        }

        /// <summary>Fills a map with deterministic terrain for a seed.</summary>
        public static void Generate(CityMap map, int seed)
        {
            if (map == null)
            {
                return;
            }

            int width = map.Width;
            int height = map.Height;
            float lakeX = width * 0.76f;
            float lakeY = height * 0.28f;
            float lakeRadius = Math.Max(3f, Math.Min(width, height) * 0.115f);
            float pondX = width * 0.20f;
            float pondY = height * 0.78f;
            float pondRadius = Math.Max(2.2f, Math.Min(width, height) * 0.065f);
            int cx = width / 2;
            int cy = height / 2;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    CityCell cell = map.GetCell(x, y);
                    float forest = Fbm(x * 0.11f + 13.2f, y * 0.11f + 4.7f, seed + 11, 2);
                    float elevation = Fbm(x * 0.085f + 2.3f, y * 0.085f + 9.1f, seed + 37, 2);
                    float lakeNoise = (Fbm(x * 0.17f, y * 0.17f, seed + 73, 2) - 0.5f) * 1.4f;
                    float lakeDist = (float) Math.Sqrt((x - lakeX) * (x - lakeX) + (y - lakeY) * (y - lakeY));
                    float pondDist = (float) Math.Sqrt((x - pondX) * (x - pondX) + (y - pondY) * (y - pondY));
                    bool water = lakeDist < lakeRadius + lakeNoise || pondDist < pondRadius + lakeNoise * 0.6f;
                    TerrainType terrain;
                    // Keep the central founder plot clear for the initial city layout.
                    bool central = Math.Abs(x - cx) <= 3 && Math.Abs(y - cy) <= 3;
                    if (water)
                    {
                        terrain = TerrainType.Water;
                    }
                    else if (lakeDist < lakeRadius + 1.3f + lakeNoise || pondDist < pondRadius + 1.1f + lakeNoise * 0.6f)
                    {
                        terrain = TerrainType.Sand;
                    }
                    else if (central)
                    {
                        terrain = TerrainType.Dirt;
                    }
                    else if (elevation > 0.72f)
                    {
                        terrain = TerrainType.Rock;
                    }
                    else if (forest > 0.59f && lakeDist > lakeRadius + 4f)
                    {
                        terrain = TerrainType.Forest;
                    }
                    else if (forest < 0.33f && elevation > 0.46f)
                    {
                        terrain = TerrainType.Dirt;
                    }
                    else
                    {
                        terrain = TerrainType.Grass;
                    }

                    cell.BaseTerrain = terrain;
                    cell.Terrain = terrain;
                    cell.Zone = ZoneType.None;
                    cell.Road = RoadType.None;
                    cell.Occupied = false;
                    cell.BuildingId = 0;
                    cell.BuildCost = 0f;
                    cell.RoadMask = 0;
                    cell.PowerState = PowerState.Unpowered;
                    cell.WaterState = WaterState.Disconnected;
                    cell.Traffic = TrafficLevel.Low;
                }
            }

            // A small founder sidewalk ring gives the initial clearing a readable urban footprint.
            for (int y = cy - 2; y <= cy + 2; y++)
            {
                for (int x = cx - 2; x <= cx + 2; x++)
                {
                    if (!map.InBounds(x, y))
                    {
                        continue;
                    }

                    CityCell cell = map.GetCell(x, y);
                    if (!cell.IsLand)
                    {
                        continue;
                    }

                    bool ring = Math.Abs(x - cx) == 2 || Math.Abs(y - cy) == 2;
                    if (ring)
                    {
                        cell.BaseTerrain = TerrainType.Sidewalk;
                        cell.Terrain = TerrainType.Sidewalk;
                    }
                }
            }
        }

        /// <summary>
        /// Fbms the x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="seed">The seed</param>
        /// <param name="octaves">The octaves</param>
        /// <returns>The float</returns>
        private static float Fbm(float x, float y, int seed, int octaves)
        {
            float sum = 0f;
            float amplitude = 0.55f;
            float frequency = 1f;
            float total = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += ValueNoise(x * frequency, y * frequency, seed + i * 97) * amplitude;
                total += amplitude;
                frequency *= 2.03f;
                amplitude *= 0.5f;
            }

            return total > 1e-5f ? sum / total : 0f;
        }

        /// <summary>
        /// Values the noise using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="seed">The seed</param>
        /// <returns>The float</returns>
        private static float ValueNoise(float x, float y, int seed)
        {
            int ix = (int) Math.Floor(x);
            int iy = (int) Math.Floor(y);
            float fx = x - ix;
            float fy = y - iy;
            float ux = fx * fx * (3f - 2f * fx);
            float uy = fy * fy * (3f - 2f * fy);
            float a = Hash01(ix, iy, seed);
            float b = Hash01(ix + 1, iy, seed);
            float c = Hash01(ix, iy + 1, seed);
            float d = Hash01(ix + 1, iy + 1, seed);
            return (a + (b - a) * ux) + ((c + (d - c) * ux) - (a + (b - a) * ux)) * uy;
        }

        /// <summary>
        /// Hashes the 01 using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="seed">The seed</param>
        /// <returns>The float</returns>
        private static float Hash01(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint) (x * 374761393 + y * 668265263 + seed * 362437);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0x00FFFFFFu) / 16777216f;
            }
        }
    }
}
