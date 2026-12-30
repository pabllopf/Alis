// --------------------------------------------------------------------------
//  File: HealthcareSystem.cs
//  Alis: METROPOLIS - CITY ARCHITECT - clinics, hospitals and medical coverage
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Assigns patients, measures healthcare saturation and computes coverage.</summary>
    public sealed class HealthcareSystem
    {
        /// <summary>
        /// The building
        /// </summary>
        private readonly List<Building> _facilities = new List<Building>();

        /// <summary>
        /// Gets the value of the facilities
        /// </summary>
        public IReadOnlyList<Building> Facilities => _facilities;
        /// <summary>
        /// Gets the value of the active facility count
        /// </summary>
        public int ActiveFacilityCount => _facilities.Count;
        /// <summary>
        /// Gets or sets the value of the total patients
        /// </summary>
        public int TotalPatients { get; private set; }
        /// <summary>
        /// Gets or sets the value of the total capacity
        /// </summary>
        public int TotalCapacity { get; private set; }
        /// <summary>
        /// Gets or sets the value of the coverage
        /// </summary>
        public float Coverage { get; private set; }
        /// <summary>
        /// Gets or sets the value of the average efficiency
        /// </summary>
        public float AverageEfficiency { get; private set; }
        /// <summary>
        /// Gets or sets the value of the is saturated
        /// </summary>
        public bool IsSaturated { get; private set; }
        /// <summary>
        /// Gets or sets the value of the patient demand
        /// </summary>
        public int PatientDemand { get; private set; }

        /// <summary>Resets diagnostics.</summary>
        public void Reset()
        {
            _facilities.Clear();
            TotalPatients = 0;
            TotalCapacity = 0;
            Coverage = 0f;
            AverageEfficiency = 0f;
            IsSaturated = false;
            PatientDemand = 0;
        }

        /// <summary>Recomputes healthcare demand, capacity, saturation and coverage.</summary>
        public void Update(CityGame game)
        {
            _facilities.Clear();
            TotalPatients = 0;
            TotalCapacity = 0;
            IsSaturated = false;
            if (game == null || game.Buildings == null || game.Population == null)
            {
                Coverage = 0f;
                AverageEfficiency = 0f;
                return;
            }

            bool epidemic = game.Events != null && game.Events.IsActive(CityEventKind.Epidemic);
            float demandMultiplier = epidemic ? 2.4f : 1f;
            int population = game.Population.Population;
            PatientDemand = (int)Math.Ceiling(population * 0.045f * demandMultiplier) +
                            (epidemic ? Math.Max(5, population / 15) : 0);
            float coverageSum = 0f;
            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (!b.IsOperational || b.Definition.PatientCapacity <= 0)
                {
                    continue;
                }

                _facilities.Add(b);
                float capacity = b.Definition.PatientCapacity * b.LevelMultiplier;
                TotalCapacity += (int)capacity;
                float reachableResidents = ReachableResidents(game, b, b.Definition.InfluenceRadius);
                float share = population > 0
                    ? CityConfig.Clamp(reachableResidents / Math.Max(1f, game.Population.HousingCapacity), 0f, 1f)
                    : 0f;
                float demand = PatientDemand * Math.Max(share, 0.25f);
                if (population <= 0)
                {
                    demand = 0f;
                }

                int patients = (int)Math.Min(demand, capacity);
                b.Patients = patients;
                float saturation = demand > capacity ? CityConfig.Clamp(capacity / Math.Max(1f, demand), 0f, 1f) : 1f;
                b.ServiceCoverage = saturation;
                b.RecalculateOperationalEfficiency(true);
                if (saturation < 0.999f)
                {
                    IsSaturated = true;
                }

                TotalPatients += patients;
                coverageSum += saturation;
            }

            AverageEfficiency = _facilities.Count > 0 ? coverageSum / _facilities.Count : 0f;
            if (_facilities.Count > 0)
            {
                float capacityFactor = PatientDemand > 0
                    ? CityConfig.Clamp(TotalCapacity / (float)PatientDemand, 0f, 1f)
                    : 1f;
                float geographic = PopulationCoverage(game, _facilities);
                Coverage = CityConfig.Clamp(geographic * capacityFactor, 0f, 1f);
            }
            else
            {
                Coverage = 0f;
                AverageEfficiency = 0f;
            }
        }

        /// <summary>Returns healthcare coverage at a grid cell for overlays.</summary>
        public float GetCoverageAt(CityMap map, float gx, float gy)
        {
            if (map == null || _facilities.Count == 0)
            {
                return 0f;
            }

            float best = 0f;
            for (int i = 0; i < _facilities.Count; i++)
            {
                Building b = _facilities[i];
                float dx = gx - b.CenterGridX;
                float dy = gy - b.CenterGridY;
                if ((float)Math.Sqrt(dx * dx + dy * dy) <= b.Definition.InfluenceRadius)
                {
                    best = Math.Max(best, CityConfig.Clamp(b.ServiceCoverage * (0.65f + 0.35f * Coverage), 0f, 1f));
                }
            }

            return best;
        }

        /// <summary>
        /// Populations the coverage using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="facilities">The facilities</param>
        /// <returns>The float</returns>
        private static float PopulationCoverage(CityGame game, List<Building> facilities)
        {
            float total = 0f;
            float weight = 0f;
            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building home = game.Buildings.Buildings[i];
                if (!home.IsOperational || home.Definition.ResidentCapacity <= 0 || home.Occupants <= 0)
                {
                    continue;
                }

                float best = 0f;
                for (int f = 0; f < facilities.Count; f++)
                {
                    Building facility = facilities[f];
                    int gap = IsoMath.FootprintGap(home.OriginX, home.OriginY, home.Width, home.Height,
                        facility.OriginX, facility.OriginY, facility.Width, facility.Height);
                    if (gap <= facility.Definition.InfluenceRadius)
                    {
                        best = Math.Max(best, facility.ServiceCoverage);
                    }
                }

                total += best * home.Occupants;
                weight += home.Occupants;
            }

            if (weight > 0f)
            {
                return total / weight;
            }

            return facilities.Count > 0 ? 0.5f : 0f;
        }

        /// <summary>
        /// Reachables the residents using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="facility">The facility</param>
        /// <param name="radius">The radius</param>
        /// <returns>The residents</returns>
        private static float ReachableResidents(CityGame game, Building facility, int radius)
        {
            float residents = 0f;
            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (!b.IsOperational || b.Definition.ResidentCapacity <= 0)
                {
                    continue;
                }

                int gap = IsoMath.FootprintGap(facility.OriginX, facility.OriginY, facility.Width, facility.Height,
                    b.OriginX, b.OriginY, b.Width, b.Height);
                if (gap <= radius)
                {
                    residents += b.Occupants;
                }
            }

            return residents;
        }
    }
}
