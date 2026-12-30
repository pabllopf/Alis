// --------------------------------------------------------------------------
//  File: EducationSystem.cs
//  Alis: METROPOLIS - CITY ARCHITECT - primary, high school and university coverage
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Assigns students, measures school saturation and computes education coverage.</summary>
    public sealed class EducationSystem
    {
        /// <summary>
        /// The building
        /// </summary>
        private readonly List<Building> _schools = new List<Building>();

        /// <summary>
        /// Gets the value of the schools
        /// </summary>
        public IReadOnlyList<Building> Schools => _schools;
        /// <summary>
        /// Gets the value of the active school count
        /// </summary>
        public int ActiveSchoolCount => _schools.Count;
        /// <summary>
        /// Gets or sets the value of the total students
        /// </summary>
        public int TotalStudents { get; private set; }
        /// <summary>
        /// Gets or sets the value of the total capacity
        /// </summary>
        public int TotalCapacity { get; private set; }
        /// <summary>
        /// Gets or sets the value of the coverage
        /// </summary>
        public float Coverage { get; private set; }
        /// <summary>
        /// Gets or sets the value of the primary coverage
        /// </summary>
        public float PrimaryCoverage { get; private set; }
        /// <summary>
        /// Gets or sets the value of the high school coverage
        /// </summary>
        public float HighSchoolCoverage { get; private set; }
        /// <summary>
        /// Gets or sets the value of the university coverage
        /// </summary>
        public float UniversityCoverage { get; private set; }
        /// <summary>
        /// Gets or sets the value of the average efficiency
        /// </summary>
        public float AverageEfficiency { get; private set; }
        /// <summary>
        /// Gets or sets the value of the is saturated
        /// </summary>
        public bool IsSaturated { get; private set; }
        /// <summary>
        /// Gets or sets the value of the student demand
        /// </summary>
        public int StudentDemand { get; private set; }

        /// <summary>Resets diagnostics.</summary>
        public void Reset()
        {
            _schools.Clear();
            TotalStudents = 0;
            TotalCapacity = 0;
            Coverage = 0f;
            PrimaryCoverage = 0f;
            HighSchoolCoverage = 0f;
            UniversityCoverage = 0f;
            AverageEfficiency = 0f;
            IsSaturated = false;
            StudentDemand = 0;
        }

        /// <summary>Recomputes schools, reachable students, saturation and coverage.</summary>
        public void Update(CityGame game)
        {
            _schools.Clear();
            TotalStudents = 0;
            TotalCapacity = 0;
            Coverage = 0f;
            PrimaryCoverage = 0f;
            HighSchoolCoverage = 0f;
            UniversityCoverage = 0f;
            IsSaturated = false;
            if (game == null || game.Buildings == null || game.Population == null)
            {
                Coverage = 0f;
                return;
            }

            int schoolAge = game.Population.SchoolAgePopulation;
            int higherAge = game.Population.UniversityAgePopulation;
            StudentDemand = schoolAge + higherAge / 2;
            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (!b.IsOperational || b.Definition.StudentCapacity <= 0)
                {
                    continue;
                }

                _schools.Add(b);
                float capacity = b.Definition.StudentCapacity * b.LevelMultiplier;
                TotalCapacity += (int)capacity;
                float ratio = b.Definition.EducationLevel == 1 ? 0.24f :
                    b.Definition.EducationLevel == 2 ? 0.18f : 0.14f;
                float reachableResidents = ReachableResidents(game, b, b.Definition.InfluenceRadius);
                float relevantAge = b.Definition.EducationLevel == 3 ? higherAge : schoolAge;
                float ageShare = relevantAge <= 0 ? 0f : CityConfig.Clamp(reachableResidents /
                    Math.Max(1f, game.Population.HousingCapacity), 0f, 1f);
                float demand = relevantAge * Math.Max(ageShare, 0.35f) * ratio * 3.2f;
                if (relevantAge > 0 && reachableResidents <= 0f)
                {
                    demand = 0f;
                }

                int reachable = (int)Math.Min(demand, capacity);
                b.Students = reachable;
                float saturation = demand > capacity ? CityConfig.Clamp(capacity / Math.Max(1f, demand), 0f, 1f) : 1f;
                b.ServiceCoverage = saturation;
                b.RecalculateOperationalEfficiency(true);
                if (saturation < 0.999f)
                {
                    IsSaturated = true;
                }

                TotalStudents += reachable;
                Coverage += saturation;
            }

            AverageEfficiency = _schools.Count > 0 ? Coverage / _schools.Count : 0f;
            if (_schools.Count > 0)
            {
                float capacityFactor = StudentDemand > 0
                    ? CityConfig.Clamp(TotalCapacity / (float)StudentDemand, 0f, 1f)
                    : 1f;
                float geographic = PopulationCoverage(game, _schools);
                Coverage = CityConfig.Clamp(geographic * capacityFactor, 0f, 1f);
                PrimaryCoverage = CoverageForLevel(game, 1);
                HighSchoolCoverage = CoverageForLevel(game, 2);
                UniversityCoverage = CoverageForLevel(game, 3);
            }
            else
            {
                Coverage = 0f;
                AverageEfficiency = 0f;
            }
        }

        /// <summary>Returns education coverage at a grid cell in [0, 1] for overlays.</summary>
        public float GetCoverageAt(CityMap map, float gx, float gy)
        {
            if (map == null || _schools.Count == 0)
            {
                return 0f;
            }

            float best = 0f;
            for (int i = 0; i < _schools.Count; i++)
            {
                Building b = _schools[i];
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
        /// Coverages the for level using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="level">The level</param>
        /// <returns>The float</returns>
        private float CoverageForLevel(CityGame game, int level)
        {
            float bestWeighted = 0f;
            float weight = 0f;
            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (!b.IsOperational || b.Definition.ResidentCapacity <= 0)
                {
                    continue;
                }

                float w = Math.Max(1, b.Occupants);
                float cover = 0f;
                for (int s = 0; s < _schools.Count; s++)
                {
                    Building school = _schools[s];
                    if (school.Definition.EducationLevel < level)
                    {
                        continue;
                    }

                    int gap = IsoMath.FootprintGap(b.OriginX, b.OriginY, b.Width, b.Height, school.OriginX,
                        school.OriginY, school.Width, school.Height);
                    if (gap <= school.Definition.InfluenceRadius)
                    {
                        cover = Math.Max(cover, school.ServiceCoverage);
                    }
                }

                bestWeighted += cover * w;
                weight += w;
            }

            if (weight > 0f)
            {
                return CityConfig.Clamp(bestWeighted / weight, 0f, 1f);
            }

            float sum = 0f;
            int count = 0;
            for (int s = 0; s < _schools.Count; s++)
            {
                if (_schools[s].Definition.EducationLevel >= level)
                {
                    sum += _schools[s].ServiceCoverage;
                    count++;
                }
            }

            return count > 0 ? sum / count : 0f;
        }

        /// <summary>
        /// Populations the coverage using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="buildings">The buildings</param>
        /// <returns>The float</returns>
        private static float PopulationCoverage(CityGame game, List<Building> buildings)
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
                for (int s = 0; s < buildings.Count; s++)
                {
                    Building school = buildings[s];
                    int gap = IsoMath.FootprintGap(home.OriginX, home.OriginY, home.Width, home.Height,
                        school.OriginX, school.OriginY, school.Width, school.Height);
                    if (gap <= school.Definition.InfluenceRadius)
                    {
                        best = Math.Max(best, school.ServiceCoverage);
                    }
                }

                total += best * home.Occupants;
                weight += home.Occupants;
            }

            if (weight > 0f)
            {
                return total / weight;
            }

            return buildings.Count > 0 ? 0.5f : 0f;
        }

        /// <summary>
        /// Reachables the residents using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="school">The school</param>
        /// <param name="radius">The radius</param>
        /// <returns>The residents</returns>
        private static float ReachableResidents(CityGame game, Building school, int radius)
        {
            float residents = 0f;
            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (!b.IsOperational || b.Definition.ResidentCapacity <= 0)
                {
                    continue;
                }

                int gap = IsoMath.FootprintGap(school.OriginX, school.OriginY, school.Width, school.Height,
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
