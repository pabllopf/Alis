// --------------------------------------------------------------------------
//  File: PollutionSystem.cs
//  Alis: METROPOLIS - CITY ARCHITECT - air, noise and water pollution simulation
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Propagates and maps air, noise and water pollution across the isometric city grid.</summary>
    public sealed class PollutionSystem
    {
        /// <summary>
        /// The air
        /// </summary>
        private float[] _air = new float[0];
        /// <summary>
        /// The noise
        /// </summary>
        private float[] _noise = new float[0];
        /// <summary>
        /// The water
        /// </summary>
        private float[] _water = new float[0];
        /// <summary>
        /// The next air
        /// </summary>
        private float[] _nextAir = new float[0];
        /// <summary>
        /// The next noise
        /// </summary>
        private float[] _nextNoise = new float[0];
        /// <summary>
        /// The next water
        /// </summary>
        private float[] _nextWater = new float[0];
        /// <summary>
        /// The width
        /// </summary>
        private int _width;
        /// <summary>
        /// The height
        /// </summary>
        private int _height;

        /// <summary>
        /// Gets or sets the value of the average air
        /// </summary>
        public float AverageAir { get; private set; }
        /// <summary>
        /// Gets or sets the value of the average noise
        /// </summary>
        public float AverageNoise { get; private set; }
        /// <summary>
        /// Gets or sets the value of the average water
        /// </summary>
        public float AverageWater { get; private set; }
        /// <summary>
        /// Gets or sets the value of the max air
        /// </summary>
        public float MaxAir { get; private set; }
        /// <summary>
        /// Gets or sets the value of the max noise
        /// </summary>
        public float MaxNoise { get; private set; }
        /// <summary>
        /// Gets or sets the value of the max water
        /// </summary>
        public float MaxWater { get; private set; }
        /// <summary>
        /// Gets or sets the value of the critical cell count
        /// </summary>
        public int CriticalCellCount { get; private set; }
        /// <summary>
        /// Gets or sets the value of the critical threshold
        /// </summary>
        public float CriticalThreshold { get; set; } = 70f;

        /// <summary>Initializes pollution grids for a map size and clears values.</summary>
        public void Reset(int width, int height)
        {
            _width = Math.Max(1, width);
            _height = Math.Max(1, height);
            int count = _width * _height;
            _air = new float[count];
            _noise = new float[count];
            _water = new float[count];
            _nextAir = new float[count];
            _nextNoise = new float[count];
            _nextWater = new float[count];
            AverageAir = 0f;
            AverageNoise = 0f;
            AverageWater = 0f;
            MaxAir = 0f;
            MaxNoise = 0f;
            MaxWater = 0f;
            CriticalCellCount = 0;
        }

        /// <summary>Gets grid width in cells.</summary>
        public int GridWidth => _width;

        /// <summary>Gets grid height in cells.</summary>
        public int GridHeight => _height;

        /// <summary>Exports copies of the air, noise and water pollution grids for persistence.</summary>
        public void ExportGrids(out float[] air, out float[] noise, out float[] water)
        {
            air = (float[])_air.Clone();
            noise = (float[])_noise.Clone();
            water = (float[])_water.Clone();
        }

        /// <summary>Restores pollution grids exactly from a save and recomputes aggregates.</summary>
        public bool RestoreGrids(float[] air, float[] noise, float[] water)
        {
            int count = _width * _height;
            if (air == null || noise == null || water == null || air.Length != count || noise.Length != count ||
                water.Length != count)
            {
                return false;
            }

            _air = (float[])air.Clone();
            _noise = (float[])noise.Clone();
            _water = (float[])water.Clone();
            ComputeAverages();
            return true;
        }

        /// <summary>Gets air pollution at a cell or 0 outside bounds.</summary>
        public float GetAir(int x, int y)
        {
            int idx = Index(x, y);
            return idx >= 0 && idx < _air.Length ? _air[idx] : 0f;
        }

        /// <summary>Gets noise pollution at a cell.</summary>
        public float GetNoise(int x, int y)
        {
            int idx = Index(x, y);
            return idx >= 0 && idx < _noise.Length ? _noise[idx] : 0f;
        }

        /// <summary>Gets water pollution at a cell.</summary>
        public float GetWater(int x, int y)
        {
            int idx = Index(x, y);
            return idx >= 0 && idx < _water.Length ? _water[idx] : 0f;
        }

        /// <summary>Gets combined pollution intensity at a cell.</summary>
        public float GetCombined(int x, int y)
        {
            return Math.Max(GetAir(x, y), Math.Max(GetNoise(x, y) * 0.85f, GetWater(x, y)));
        }

        /// <summary>Returns average combined pollution at a grid point within a radius.</summary>
        public float GetAverageAround(float gx, float gy, int radius)
        {
            int cx = (int)Math.Round(gx);
            int cy = (int)Math.Round(gy);
            float sum = 0f;
            int count = 0;
            for (int y = cy - radius; y <= cy + radius; y++)
            {
                for (int x = cx - radius; x <= cx + radius; x++)
                {
                    if (Index(x, y) < 0)
                    {
                        continue;
                    }

                    sum += (GetAir(x, y) + GetNoise(x, y) + GetWater(x, y)) / 3f;
                    count++;
                }
            }

            return count > 0 ? sum / count : 0f;
        }

        /// <summary>Runs a pollution propagation/emission pass.</summary>
        public void Update(CityGame game, float gameMinutes)
        {
            if (game == null || game.Map == null)
            {
                return;
            }

            if (_width != game.Map.Width || _height != game.Map.Height)
            {
                Reset(game.Map.Width, game.Map.Height);
            }

            int width = _width;
            int height = _height;
            int count = width * height;
            Array.Clear(_nextAir, 0, count);
            Array.Clear(_nextNoise, 0, count);
            Array.Clear(_nextWater, 0, count);

            // Base decay and diffusion from the previous grid.
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int idx = y * width + x;
                    float airNeighbor = NeighborAverage(_air, x, y);
                    float noiseNeighbor = NeighborAverage(_noise, x, y);
                    float waterNeighbor = NeighborAverage(_water, x, y);
                    _nextAir[idx] = CityConfig.Clamp(_air[idx] * 0.80f + airNeighbor * 0.12f, 0f, 100f);
                    _nextNoise[idx] = CityConfig.Clamp(_noise[idx] * 0.76f + noiseNeighbor * 0.10f, 0f, 100f);
                    _nextWater[idx] = CityConfig.Clamp(_water[idx] * 0.88f + waterNeighbor * 0.08f, 0f, 100f);
                }
            }

            float weatherAir = game.Weather != null && game.Weather.IsRaining ? 0.7f : 1f;
            float weatherNoise = game.Weather != null && game.Weather.Current == WeatherType.Storm ? 0.8f : 1f;
            bool drought = game.Events != null && game.Events.IsActive(CityEventKind.Drought);
            if (drought)
            {
                weatherAir *= 1.15f;
            }

            // Building emissions and green absorption.
            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (!b.Enabled || b.State == BuildingState.Destroyed)
                {
                    continue;
                }

                float operational = b.State == BuildingState.Normal ? 1f : 0.45f;
                if (b.State == BuildingState.Burning)
                {
                    AddArea(_nextAir, width, height, b.OriginX, b.OriginY, b.Width, b.Height, 2, 18f * 0.35f);
                    AddArea(_nextNoise, width, height, b.OriginX, b.OriginY, b.Width, b.Height, 1, 6f * 0.35f);
                }

                if (b.Definition.PollutionAir > 0)
                {
                    AddArea(_nextAir, width, height, b.OriginX, b.OriginY, b.Width, b.Height, 2,
                        b.Definition.PollutionAir * 0.38f * operational * weatherAir);
                }

                if (b.Definition.PollutionNoise > 0)
                {
                    AddArea(_nextNoise, width, height, b.OriginX, b.OriginY, b.Width, b.Height, 2,
                        b.Definition.PollutionNoise * 0.35f * operational * weatherNoise);
                }

                if (b.Definition.PollutionWater > 0)
                {
                    AddArea(_nextWater, width, height, b.OriginX, b.OriginY, b.Width, b.Height, 2,
                        b.Definition.PollutionWater * 0.32f * operational);
                }

                float absorb = b.Definition.Category == BuildingCategory.Decoration || b.Definition.IsPark ? 1f : 0.35f;
                if (b.Definition.AirAbsorption > 0)
                {
                    AddArea(_nextAir, width, height, b.OriginX, b.OriginY, b.Width, b.Height, b.Definition.InfluenceRadius,
                        -b.Definition.AirAbsorption * 0.42f * absorb);
                }

                if (b.Definition.NoiseAbsorption > 0)
                {
                    AddArea(_nextNoise, width, height, b.OriginX, b.OriginY, b.Width, b.Height, b.Definition.InfluenceRadius,
                        -b.Definition.NoiseAbsorption * 0.35f * absorb);
                }
            }

            // Road traffic emissions and water pollution along shoreline.
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    CityCell cell = game.Map.GetCell(x, y);
                    int idx = y * width + x;
                    if (cell.Road != RoadType.None)
                    {
                        RoadDefinition def = RoadCatalog.Get(cell.Road);
                        int capacity = Math.Max(1, def != null ? def.Capacity : 1);
                        int load = game.Traffic != null ? game.Traffic.GetCellLoad(x, y) : 0;
                        float ratio = load / (float)capacity;
                        if (ratio > 0f)
                        {
                            float traffic = cityTrafficFactor(game);
                            _nextAir[idx] = CityConfig.Clamp(_nextAir[idx] + ratio * 2.1f * traffic, 0f, 100f);
                            _nextNoise[idx] = CityConfig.Clamp(_nextNoise[idx] + ratio * 3.4f * traffic, 0f, 100f);
                        }
                    }
                }
            }

            // Water pollution affects adjacent water tiles and diffuses through the lake.
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int idx = y * width + x;
                    if (game.Map.GetCell(x, y).Terrain == TerrainType.Water)
                    {
                        float maxAdjacent = 0f;
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int nx = x + dx;
                                int ny = y + dy;
                                if (nx < 0 || ny < 0 || nx >= width || ny >= height)
                                {
                                    continue;
                                }

                                maxAdjacent = Math.Max(maxAdjacent, _nextWater[ny * width + nx]);
                            }
                        }

                        _nextWater[idx] = CityConfig.Clamp(Math.Max(_nextWater[idx], maxAdjacent * 0.92f), 0f, 100f);
                    }
                }
            }

            if (game.Weather != null && game.Weather.IsRaining)
            {
                float wash = 1f - game.Weather.RainIntensity * 0.45f;
                for (int i = 0; i < count; i++)
                {
                    _nextAir[i] *= wash;
                    _nextNoise[i] *= wash;
                }
            }

            _air = (float[])_nextAir.Clone();
            _noise = (float[])_nextNoise.Clone();
            _water = (float[])_nextWater.Clone();
            ComputeAverages();
        }

        /// <summary>
        /// Cities the traffic factor using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <returns>The float</returns>
        private float cityTrafficFactor(CityGame game)
        {
            return game.Traffic != null ? 0.65f + game.Traffic.CityCongestion * 0.9f : 1f;
        }

        /// <summary>
        /// Computes the averages
        /// </summary>
        private void ComputeAverages()
        {
            float airSum = 0f;
            float noiseSum = 0f;
            float waterSum = 0f;
            float maxAir = 0f;
            float maxNoise = 0f;
            float maxWater = 0f;
            int critical = 0;
            int count = _air.Length;
            for (int i = 0; i < count; i++)
            {
                airSum += _air[i];
                noiseSum += _noise[i];
                waterSum += _water[i];
                maxAir = Math.Max(maxAir, _air[i]);
                maxNoise = Math.Max(maxNoise, _noise[i]);
                maxWater = Math.Max(maxWater, _water[i]);
                if (Math.Max(_air[i], Math.Max(_noise[i], _water[i])) >= CriticalThreshold)
                {
                    critical++;
                }
            }

            int divisor = Math.Max(1, count);
            AverageAir = airSum / divisor;
            AverageNoise = noiseSum / divisor;
            AverageWater = waterSum / divisor;
            MaxAir = maxAir;
            MaxNoise = maxNoise;
            MaxWater = maxWater;
            CriticalCellCount = critical;
        }

        /// <summary>
        /// Neighbors the average using the specified grid
        /// </summary>
        /// <param name="grid">The grid</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The float</returns>
        private float NeighborAverage(float[] grid, int x, int y)
        {
            float sum = 0f;
            int count = 0;
            if (x > 0) { sum += grid[y * _width + (x - 1)]; count++; }
            if (x + 1 < _width) { sum += grid[y * _width + (x + 1)]; count++; }
            if (y > 0) { sum += grid[(y - 1) * _width + x]; count++; }
            if (y + 1 < _height) { sum += grid[(y + 1) * _width + x]; count++; }
            return count > 0 ? sum / count : 0f;
        }

        /// <summary>
        /// Adds the area using the specified grid
        /// </summary>
        /// <param name="grid">The grid</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="originX">The origin</param>
        /// <param name="originY">The origin</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="radius">The radius</param>
        /// <param name="amount">The amount</param>
        private void AddArea(float[] grid, int width, int height, int originX, int originY, int w, int h, int radius,
            float amount)
        {
            if (Math.Abs(amount) < 0.0001f)
            {
                return;
            }

            for (int y = originY - radius; y < originY + h + radius; y++)
            {
                for (int x = originX - radius; x < originX + w + radius; x++)
                {
                    if (x < 0 || y < 0 || x >= width || y >= height)
                    {
                        continue;
                    }

                    int gap = IsoMath.FootprintGap(originX, originY, w, h, x, y, 1, 1);
                    float falloff = gap <= 0 ? 1f : gap == 1 ? 0.55f : gap == 2 ? 0.28f : 0.12f;
                    int idx = y * width + x;
                    grid[idx] = CityConfig.Clamp(grid[idx] + amount * falloff, 0f, 100f);
                }
            }
        }

        /// <summary>
        /// Indexes the x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The int</returns>
        private int Index(int x, int y)
        {
            if (x < 0 || y < 0 || x >= _width || y >= _height)
            {
                return -1;
            }

            return y * _width + x;
        }
    }
}
