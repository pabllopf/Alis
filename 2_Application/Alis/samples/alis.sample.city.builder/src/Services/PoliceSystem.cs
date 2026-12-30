// --------------------------------------------------------------------------
//  File: PoliceSystem.cs
//  Alis: METROPOLIS - CITY ARCHITECT - police coverage and crime rate
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Computes police coverage and city crime from services, unemployment and environment.</summary>
    public sealed class PoliceSystem
    {
        /// <summary>
        /// The building
        /// </summary>
        private readonly List<Building> _stations = new List<Building>();

        /// <summary>
        /// Gets the value of the stations
        /// </summary>
        public IReadOnlyList<Building> Stations => _stations;
        /// <summary>
        /// Gets the value of the active station count
        /// </summary>
        public int ActiveStationCount => _stations.Count;
        /// <summary>
        /// Gets or sets the value of the coverage
        /// </summary>
        public float Coverage { get; private set; }
        /// <summary>
        /// Gets or sets the value of the crime rate
        /// </summary>
        public float CrimeRate { get; private set; }
        /// <summary>
        /// Gets or sets the value of the patrol capacity
        /// </summary>
        public int PatrolCapacity { get; private set; }

        /// <summary>Resets police diagnostics.</summary>
        public void Reset()
        {
            _stations.Clear();
            Coverage = 0f;
            CrimeRate = 0f;
            PatrolCapacity = 0;
        }

        /// <summary>Recomputes police stations, coverage and crime rate.</summary>
        public void Update(CityGame game)
        {
            _stations.Clear();
            PatrolCapacity = 0;
            if (game == null || game.Buildings == null)
            {
                Coverage = 0f;
                CrimeRate = 0f;
                return;
            }

            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (!b.IsOperational || b.Definition.SecurityStrength <= 0)
                {
                    continue;
                }

                _stations.Add(b);
                PatrolCapacity += (int)b.SecurityStrength;
                float readiness = CityConfig.Clamp(b.Efficiency, 0.25f, 1f);
                b.SecurityCoverage = readiness;
                b.ServiceCoverage = readiness;
                b.RecalculateOperationalEfficiency(true);
            }

            if (_stations.Count == 0)
            {
                Coverage = 0f;
            }
            else
            {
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
                        b.Definition.Category == BuildingCategory.Commercial ||
                        b.Definition.Category == BuildingCategory.Industrial
                            ? Math.Max(1f, b.JobCapacity)
                            : 0f;
                    if (w <= 0f)
                    {
                        continue;
                    }

                    total += GetCoverageAt(game.Map, b.CenterGridX, b.CenterGridY) * w;
                    weight += w;
                }

                Coverage = weight > 0f ? CityConfig.Clamp(total / weight, 0f, 1f) :
                    CityConfig.Clamp(GetCoverageAt(game.Map, _stations[0].CenterGridX, _stations[0].CenterGridY), 0f, 1f);
            }

            float unemployment = game.Population != null ? game.Population.UnemploymentRate : 0f;
            float pollution = game.Pollution != null
                ? (game.Pollution.AverageAir + game.Pollution.AverageNoise) * 0.5f / 100f
                : 0f;
            float parks = game.Parks != null ? game.Parks.Coverage : 0f;
            float crisis = game.Events != null && game.Events.IsActive(CityEventKind.EconomicCrisis) ? 0.12f : 0f;
            CrimeRate = CityConfig.Clamp(0.10f + unemployment * 0.38f + pollution * 0.16f + crisis -
                                         Coverage * 0.42f - parks * 0.05f, 0f, 1f);
        }

        /// <summary>Returns police coverage at a grid cell in [0, 1].</summary>
        public float GetCoverageAt(CityMap map, float gx, float gy)
        {
            if (map == null || _stations.Count == 0)
            {
                return 0f;
            }

            float best = 0f;
            for (int i = 0; i < _stations.Count; i++)
            {
                Building b = _stations[i];
                float dx = gx - b.CenterGridX;
                float dy = gy - b.CenterGridY;
                float radius = Math.Max(1f, b.Definition.InfluenceRadius);
                float distance = (float)Math.Sqrt(dx * dx + dy * dy);
                if (distance <= radius)
                {
                    float coverage = CityConfig.Clamp((1f - distance / radius * 0.55f) *
                                                      CityConfig.Clamp(b.SecurityStrength / 8f, 0.25f, 1f) *
                                                      CityConfig.Clamp(b.Efficiency, 0.25f, 1f), 0f, 1f);
                    best = Math.Max(best, coverage);
                }
            }

            return best;
        }
    }
}
