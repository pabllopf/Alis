// --------------------------------------------------------------------------
//  File: ParkSystem.cs
//  Alis: METROPOLIS - CITY ARCHITECT - parks, public spaces and green coverage
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Tracks parks, playgrounds, gardens and decoration quality and coverage.</summary>
    public sealed class ParkSystem
    {
        /// <summary>
        /// The building
        /// </summary>
        private readonly List<Building> _parks = new List<Building>();

        /// <summary>
        /// Gets the value of the parks
        /// </summary>
        public IReadOnlyList<Building> Parks => _parks;
        /// <summary>
        /// Gets the value of the active park count
        /// </summary>
        public int ActiveParkCount => _parks.Count;
        /// <summary>
        /// Gets or sets the value of the tree and garden count
        /// </summary>
        public int TreeAndGardenCount { get; private set; }
        /// <summary>
        /// Gets or sets the value of the coverage
        /// </summary>
        public float Coverage { get; private set; }
        /// <summary>
        /// Gets or sets the value of the total quality
        /// </summary>
        public float TotalQuality { get; private set; }
        /// <summary>
        /// Gets or sets the value of the average quality
        /// </summary>
        public float AverageQuality { get; private set; }

        /// <summary>Resets park diagnostics.</summary>
        public void Reset()
        {
            _parks.Clear();
            TreeAndGardenCount = 0;
            Coverage = 0f;
            TotalQuality = 0f;
            AverageQuality = 0f;
        }

        /// <summary>Recomputes park buildings, quality and population-weighted coverage.</summary>
        public void Update(CityGame game)
        {
            _parks.Clear();
            TotalQuality = 0f;
            TreeAndGardenCount = 0;
            if (game == null || game.Buildings == null)
            {
                Coverage = 0f;
                AverageQuality = 0f;
                return;
            }

            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (!b.IsOperational || b.Definition.ParkQuality <= 0f)
                {
                    continue;
                }

                _parks.Add(b);
                TotalQuality += b.ParkQuality;
                if (string.Equals(b.DefinitionId, "TREE", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(b.DefinitionId, "GARDEN", StringComparison.OrdinalIgnoreCase))
                {
                    TreeAndGardenCount++;
                }

                b.ServiceCoverage = CityConfig.Clamp(b.ParkQuality / 5f, 0.2f, 1f);
                b.RecalculateOperationalEfficiency(true);
            }

            AverageQuality = _parks.Count > 0 ? TotalQuality / _parks.Count : 0f;
            if (_parks.Count == 0)
            {
                Coverage = 0f;
                return;
            }

            float total = 0f;
            float weight = 0f;
            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (!b.IsOperational)
                {
                    continue;
                }

                float w = b.Definition.ResidentCapacity > 0 ? Math.Max(1, b.Occupants) :
                    b.Definition.Category == BuildingCategory.Commercial ? Math.Max(1f, b.JobCapacity) : 0f;
                if (w <= 0f)
                {
                    continue;
                }

                total += GetCoverageAt(game.Map, b.CenterGridX, b.CenterGridY) * w;
                weight += w;
            }

            if (weight > 0f)
            {
                Coverage = CityConfig.Clamp(total / weight, 0f, 1f);
            }
            else
            {
                float sum = 0f;
                for (int i = 0; i < _parks.Count; i++)
                {
                    sum += GetCoverageAt(game.Map, _parks[i].CenterGridX, _parks[i].CenterGridY);
                }

                Coverage = CityConfig.Clamp(sum / _parks.Count, 0f, 1f);
            }
        }

        /// <summary>Returns park coverage at a grid cell in [0, 1].</summary>
        public float GetCoverageAt(CityMap map, float gx, float gy)
        {
            if (map == null || _parks.Count == 0)
            {
                return 0f;
            }

            float best = 0f;
            for (int i = 0; i < _parks.Count; i++)
            {
                Building b = _parks[i];
                float dx = gx - b.CenterGridX;
                float dy = gy - b.CenterGridY;
                float radius = Math.Max(1f, b.Definition.InfluenceRadius);
                float distance = (float)Math.Sqrt(dx * dx + dy * dy);
                if (distance <= radius)
                {
                    float quality = CityConfig.Clamp(b.ParkQuality / 5f, 0.2f, 1f);
                    float falloff = 1f - distance / radius * 0.5f;
                    best = Math.Max(best, CityConfig.Clamp(quality * falloff, 0f, 1f));
                }
            }

            return best;
        }
    }
}
