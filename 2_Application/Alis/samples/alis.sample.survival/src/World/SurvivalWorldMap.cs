// --------------------------------------------------------------------------
//  File:SurvivalWorldMap.cs
//  Alis: WILDERNESS - The Last Survivor - procedural island tiles and biomes
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.Survival
{
    /// <summary>
    ///     Procedural island map. Generates a deterministic 192x192 tile world from a seed using
    ///     radial island falloff, value-noise fBm and rotated biome anchors for Green Forest,
    ///     Sandy Beach, Rocky Mountains, Dark Swamp and Ancient Ruins. Tiles and biome data are
    ///     generated once and queried by chunk generation, navigation and collision systems.
    /// </summary>
    public sealed class SurvivalWorldMap
    {
        /// <summary>
        /// The tiles
        /// </summary>
        private readonly TileType[,] _tiles;
        /// <summary>
        /// The biomes
        /// </summary>
        private readonly BiomeType[,] _biomes;
        /// <summary>
        /// The point of interest
        /// </summary>
        private readonly List<PointOfInterest> _pointsOfInterest = new List<PointOfInterest>();
        /// <summary>
        /// The spawn point
        /// </summary>
        private Vector2F _spawnPoint;
        /// <summary>
        /// The spawn cached
        /// </summary>
        private bool _spawnCached;

        /// <summary>Initializes and generates the island map.</summary>
        /// <param name="seed">World generation seed.</param>
        /// <param name="tileSize">Tile size in pixels.</param>
        /// <param name="tiles">World width/height in tiles.</param>
        public SurvivalWorldMap(int seed, float tileSize = SurvivalConfig.TileSize,
            int tiles = SurvivalConfig.WorldTiles)
        {
            Seed = seed;
            TileSize = tileSize;
            WidthTiles = tiles;
            HeightTiles = tiles;
            _tiles = new TileType[tiles, tiles];
            _biomes = new BiomeType[tiles, tiles];
            GenerateTiles();
            GeneratePointsOfInterest();
        }

        /// <summary>Gets the integer world seed.</summary>
        public int Seed { get; }

        /// <summary>Gets tile size in pixels.</summary>
        public float TileSize { get; }

        /// <summary>Gets world width in tiles.</summary>
        public int WidthTiles { get; }

        /// <summary>Gets world height in tiles.</summary>
        public int HeightTiles { get; }

        /// <summary>Gets world width in pixels.</summary>
        public float PixelWidth => WidthTiles * TileSize;

        /// <summary>Gets world height in pixels.</summary>
        public float PixelHeight => HeightTiles * TileSize;

        /// <summary>Gets points of interest for minimap/discovery.</summary>
        public IReadOnlyList<PointOfInterest> PointsOfInterest => _pointsOfInterest;

        /// <summary>Returns whether a tile coordinate is inside the world.</summary>
        /// <param name="x">Tile X.</param>
        /// <param name="y">Tile Y.</param>
        /// <returns>True when inside.</returns>
        public bool IsInside(int x, int y)
        {
            return x >= 0 && y >= 0 && x < WidthTiles && y < HeightTiles;
        }

        /// <summary>Gets a tile type by coordinates, returning deep Water outside bounds.</summary>
        /// <param name="x">Tile X.</param>
        /// <param name="y">Tile Y.</param>
        /// <returns>Tile type.</returns>
        public TileType GetTile(int x, int y)
        {
            return IsInside(x, y) ? _tiles[x, y] : TileType.Water;
        }

        /// <summary>Gets biome by tile coordinates.</summary>
        /// <param name="x">Tile X.</param>
        /// <param name="y">Tile Y.</param>
        /// <returns>Biome.</returns>
        public BiomeType GetBiome(int x, int y)
        {
            return IsInside(x, y) ? _biomes[x, y] : BiomeType.SandyBeach;
        }

        /// <summary>Converts world pixels to tile coordinates.</summary>
        /// <param name="worldX">World X.</param>
        /// <param name="worldY">World Y.</param>
        /// <param name="x">Tile X.</param>
        /// <param name="y">Tile Y.</param>
        public void WorldToTile(float worldX, float worldY, out int x, out int y)
        {
            x = (int) Math.Floor(worldX / TileSize);
            y = (int) Math.Floor(worldY / TileSize);
        }

        /// <summary>Gets the tile containing a world position (Water when outside bounds).</summary>
        /// <param name="worldX">World X.</param>
        /// <param name="worldY">World Y.</param>
        /// <returns>Tile type.</returns>
        public TileType GetTileAtWorld(float worldX, float worldY)
        {
            WorldToTile(worldX, worldY, out int x, out int y);
            return GetTile(x, y);
        }

        /// <summary>Gets the biome at a world position.</summary>
        /// <param name="worldX">World X.</param>
        /// <param name="worldY">World Y.</param>
        /// <returns>Biome.</returns>
        public BiomeType GetBiomeAtWorld(float worldX, float worldY)
        {
            WorldToTile(worldX, worldY, out int x, out int y);
            return GetBiome(x, y);
        }

        /// <summary>Gets tile center world X.</summary>
        /// <param name="x">Tile X.</param>
        /// <returns>World X.</returns>
        public float TileCenterX(int x)
        {
            return (x + 0.5f) * TileSize;
        }

        /// <summary>Gets tile center world Y.</summary>
        /// <param name="y">Tile Y.</param>
        /// <returns>World Y.</returns>
        public float TileCenterY(int y)
        {
            return (y + 0.5f) * TileSize;
        }

        /// <summary>Returns whether a tile type is deep water (impassable).</summary>
        /// <param name="tile">Tile type.</param>
        /// <returns>True for deep water.</returns>
        public static bool IsDeepWater(TileType tile)
        {
            return tile == TileType.Water;
        }

        /// <summary>Returns whether a tile type is shallow water.</summary>
        /// <param name="tile">Tile type.</param>
        /// <returns>True for shallow water.</returns>
        public static bool IsShallowWater(TileType tile)
        {
            return tile == TileType.ShallowWater;
        }

        /// <summary>Returns whether a tile is walkable for ground movement.</summary>
        /// <param name="tile">Tile type.</param>
        /// <returns>True when walkable.</returns>
        public static bool IsWalkableTile(TileType tile)
        {
            return tile != TileType.Water;
        }

        /// <summary>Gets movement speed multiplier for a tile type.</summary>
        /// <param name="tile">Tile type.</param>
        /// <returns>Speed multiplier.</returns>
        public static float GetTileSpeedFactor(TileType tile)
        {
            switch (tile)
            {
                case TileType.ShallowWater:
                    return SurvivalConfig.ShallowWaterSpeedFactor;
                case TileType.Mud:
                    return 0.82f;
                case TileType.Snow:
                    return 0.86f;
                case TileType.Rock:
                    return 0.92f;
                default:
                    return 1f;
            }
        }

        /// <summary>Returns whether a world position is walkable for ground units.</summary>
        /// <param name="worldX">World X.</param>
        /// <param name="worldY">World Y.</param>
        /// <returns>True when walkable.</returns>
        public bool IsWalkableWorld(float worldX, float worldY)
        {
            if (worldX < 0f || worldY < 0f || worldX >= PixelWidth || worldY >= PixelHeight)
            {
                return false;
            }

            return IsWalkableTile(GetTileAtWorld(worldX, worldY));
        }

        /// <summary>Finds a safe starting position in the green forest near the island center.</summary>
        /// <returns>World spawn point.</returns>
        public Vector2F FindSpawnPoint()
        {
            if (_spawnCached)
            {
                return _spawnPoint;
            }

            int cx = WidthTiles / 2;
            int cy = HeightTiles / 2;
            float bestScore = float.MaxValue;
            int bestX = cx;
            int bestY = cy;
            for (int y = 12; y < HeightTiles - 12; y++)
            {
                for (int x = 12; x < WidthTiles - 12; x++)
                {
                    if (!IsWalkableTile(_tiles[x, y]) || _tiles[x, y] == TileType.ShallowWater)
                    {
                        continue;
                    }

                    if (_biomes[x, y] != BiomeType.GreenForest)
                    {
                        continue;
                    }

                    float dx = x - cx;
                    float dy = y - cy;
                    float score = dx * dx + dy * dy;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestX = x;
                        bestY = y;
                    }
                }
            }

            if (bestScore == float.MaxValue)
            {
                for (int y = 12; y < HeightTiles - 12; y++)
                {
                    for (int x = 12; x < WidthTiles - 12; x++)
                    {
                        if (IsWalkableTile(_tiles[x, y]) && _tiles[x, y] != TileType.ShallowWater &&
                            _biomes[x, y] == BiomeType.SandyBeach)
                        {
                            _spawnPoint = new Vector2F(TileCenterX(x), TileCenterY(y));
                            _spawnCached = true;
                            return _spawnPoint;
                        }
                    }
                }
            }

            _spawnPoint = new Vector2F(TileCenterX(bestX), TileCenterY(bestY));
            _spawnCached = true;
            return _spawnPoint;
        }

        /// <summary>
        /// Generates the tiles
        /// </summary>
        private void GenerateTiles()
        {
            uint seed = (uint) Seed;
            uint forestSeed = seed + 101u;
            uint swampSeed = seed + 211u;
            uint mountainSeed = seed + 307u;
            uint ruinSeed = seed + 401u;
            uint warpSeed = seed + 503u;
            uint edgeSeed = seed + 601u;
            uint riverSeed = seed + 701u;
            float angle = ((seed % 360u) / 360f) * (float) (Math.PI * 2.0);
            float cos = (float) Math.Cos(angle);
            float sin = (float) Math.Sin(angle);
            // Rotated biome anchors (all well inside the island interior).
            float swampX = -0.28f * cos - 0.24f * sin;
            float swampY = -0.28f * sin + 0.24f * cos;
            float mountainX = 0.25f * cos + 0.23f * sin;
            float mountainY = 0.25f * sin - 0.23f * cos;
            float ruinX = 0.27f * cos - 0.23f * sin;
            float ruinY = 0.27f * sin + 0.23f * cos;
            float forestX = -0.06f;
            float forestY = -0.05f;
            float riverPhase = (seed % 97u) * 0.13f;

            for (int y = 0; y < HeightTiles; y++)
            {
                for (int x = 0; x < WidthTiles; x++)
                {
                    float nx = (x + 0.5f) / WidthTiles * 2f - 1f;
                    float ny = (y + 0.5f) / HeightTiles * 2f - 1f;
                    float radial = (float) Math.Sqrt(nx * nx + ny * ny * 1.06f);
                    float warp = (SurvivalNoise.Fbm(x * 0.028f, y * 0.028f, edgeSeed, 4) - 0.5f) * 0.34f;
                    float edge = 1f - radial + warp;

                    if (edge <= 0.16f)
                    {
                        _tiles[x, y] = TileType.Water;
                        _biomes[x, y] = BiomeType.SandyBeach;
                        continue;
                    }

                    if (edge <= 0.25f)
                    {
                        _tiles[x, y] = TileType.ShallowWater;
                        _biomes[x, y] = BiomeType.SandyBeach;
                        continue;
                    }

                    if (edge <= 0.33f)
                    {
                        _tiles[x, y] = TileType.Sand;
                        _biomes[x, y] = BiomeType.SandyBeach;
                        continue;
                    }

                    float wx = nx + (SurvivalNoise.Fbm(x * 0.05f, y * 0.05f, warpSeed, 3) - 0.5f) * 0.16f;
                    float wy = ny + (SurvivalNoise.Fbm(x * 0.05f + 11.7f, y * 0.05f + 4.2f, warpSeed + 17u, 3) - 0.5f) *
                        0.16f;
                    BiomeType biome = PickBiome(wx, wy, forestX, forestY, swampX, swampY, mountainX, mountainY,
                        ruinX, ruinY, x, y, seed);
                    _biomes[x, y] = biome;
                    TileType tile;
                    switch (biome)
                    {
                        case BiomeType.RockyMountains:
                        {
                            float local = SurvivalNoise.Fbm(x * 0.12f, y * 0.12f, mountainSeed, 3);
                            tile = local > 0.64f ? TileType.Snow : local > 0.26f ? TileType.Rock : TileType.DarkGrass;
                            break;
                        }
                        case BiomeType.DarkSwamp:
                        {
                            float local = SurvivalNoise.Fbm(x * 0.14f, y * 0.14f, swampSeed, 3);
                            tile = local < 0.34f ? TileType.ShallowWater : local < 0.58f ? TileType.Mud : TileType.DarkGrass;
                            break;
                        }
                        case BiomeType.AncientRuins:
                        {
                            float local = SurvivalNoise.Fbm(x * 0.11f, y * 0.11f, ruinSeed, 3);
                            tile = local < 0.36f ? TileType.Mud : local < 0.58f ? TileType.DarkGrass : TileType.Grass;
                            break;
                        }
                        default:
                        {
                            float local = SurvivalNoise.Fbm(x * 0.13f, y * 0.13f, forestSeed, 3);
                            tile = local < 0.40f ? TileType.DarkGrass : TileType.Grass;
                            break;
                        }
                    }

                    // Carve a shallow river winding across the island; it remains wadeable.
                    float riverX = WidthTiles * 0.5f + (float) Math.Sin(y * 0.115f + riverPhase) * WidthTiles * 0.055f +
                                   (float) Math.Sin(y * 0.041f + riverPhase * 2f) * WidthTiles * 0.02f;
                    if (y > HeightTiles * 0.05f && y < HeightTiles * 0.95f && Math.Abs(x - riverX) <= 1.35f &&
                        edge > 0.27f)
                    {
                        tile = TileType.ShallowWater;
                    }

                    _tiles[x, y] = tile;
                }
            }
        }

        /// <summary>
        /// Picks the biome using the specified wx
        /// </summary>
        /// <param name="wx">The wx</param>
        /// <param name="wy">The wy</param>
        /// <param name="fx">The fx</param>
        /// <param name="fy">The fy</param>
        /// <param name="sx">The sx</param>
        /// <param name="sy">The sy</param>
        /// <param name="mx">The mx</param>
        /// <param name="my">The my</param>
        /// <param name="rx">The rx</param>
        /// <param name="ry">The ry</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="seed">The seed</param>
        /// <returns>The result</returns>
        private static BiomeType PickBiome(float wx, float wy, float fx, float fy, float sx, float sy, float mx,
            float my, float rx, float ry, int x, int y, uint seed)
        {
            // Forest is the central pre-ruin region; ruins/mountains/swamp are distinct far anchors.
            float fScore = DistanceSq(wx, wy, fx, fy) * 0.85f + BiomeNoise(x, y, seed + 11u) * 0.16f;
            float sScore = DistanceSq(wx, wy, sx, sy) + BiomeNoise(x, y, seed + 23u) * 0.14f;
            float mScore = DistanceSq(wx, wy, mx, my) + BiomeNoise(x, y, seed + 37u) * 0.14f;
            float rScore = DistanceSq(wx, wy, rx, ry) + BiomeNoise(x, y, seed + 53u) * 0.14f;
            float best = fScore;
            BiomeType result = BiomeType.GreenForest;
            if (sScore < best)
            {
                best = sScore;
                result = BiomeType.DarkSwamp;
            }

            if (mScore < best)
            {
                best = mScore;
                result = BiomeType.RockyMountains;
            }

            if (rScore < best)
            {
                result = BiomeType.AncientRuins;
            }

            return result;
        }

        /// <summary>
        /// Distances the sq using the specified x 1
        /// </summary>
        /// <param name="x1">The </param>
        /// <param name="y1">The </param>
        /// <param name="x2">The </param>
        /// <param name="y2">The </param>
        /// <returns>The float</returns>
        private static float DistanceSq(float x1, float y1, float x2, float y2)
        {
            float dx = x1 - x2;
            float dy = y1 - y2;
            return dx * dx + dy * dy;
        }

        /// <summary>
        /// Biomes the noise using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="seed">The seed</param>
        /// <returns>The float</returns>
        private static float BiomeNoise(int x, int y, uint seed)
        {
            return SurvivalNoise.Fbm(x * 0.09f, y * 0.09f, seed, 2);
        }

        /// <summary>
        /// Generates the points of interest
        /// </summary>
        private void GeneratePointsOfInterest()
        {
            int chunks = (WidthTiles + SurvivalConfig.ChunkTiles - 1) / SurvivalConfig.ChunkTiles;
            for (int cy = 0; cy < chunks; cy++)
            {
                for (int cx = 0; cx < chunks; cx++)
                {
                    int tx = cx * SurvivalConfig.ChunkTiles + SurvivalConfig.ChunkTiles / 2;
                    int ty = cy * SurvivalConfig.ChunkTiles + SurvivalConfig.ChunkTiles / 2;
                    if (!IsInside(tx, ty))
                    {
                        continue;
                    }

                    TileType tile = _tiles[tx, ty];
                    if (!IsWalkableTile(tile) || tile == TileType.ShallowWater)
                    {
                        continue;
                    }

                    BiomeType biome = _biomes[tx, ty];
                    float wx = TileCenterX(tx);
                    float wy = TileCenterY(ty);
                    if (biome == BiomeType.AncientRuins)
                    {
                        _pointsOfInterest.Add(new PointOfInterest { Kind = "RUINS", X = wx, Y = wy });
                    }
                    else if (biome == BiomeType.RockyMountains && (cx + cy) % 2 == 0)
                    {
                        _pointsOfInterest.Add(new PointOfInterest { Kind = "CAVE", X = wx, Y = wy });
                    }
                    else if (biome == BiomeType.SandyBeach && (cx * 7 + cy * 13) % 5 == 0)
                    {
                        _pointsOfInterest.Add(new PointOfInterest { Kind = "WRECK", X = wx, Y = wy });
                    }
                }
            }
        }
    }
}
