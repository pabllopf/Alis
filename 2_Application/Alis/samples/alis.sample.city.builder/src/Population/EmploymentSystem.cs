// --------------------------------------------------------------------------
//  File: EmploymentSystem.cs
//  Alis: METROPOLIS - CITY ARCHITECT - jobs, workforce matching and citizen income
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Matches working-age citizens to commercial, industrial and service jobs and computes wages.</summary>
    public sealed class EmploymentSystem
    {
        /// <summary>
        /// Gets or sets the value of the total jobs
        /// </summary>
        public int TotalJobs { get; private set; }
        /// <summary>
        /// Gets or sets the value of the filled jobs
        /// </summary>
        public int FilledJobs { get; private set; }
        /// <summary>
        /// Gets or sets the value of the workforce
        /// </summary>
        public int Workforce { get; private set; }
        /// <summary>
        /// Gets or sets the value of the employed
        /// </summary>
        public int Employed { get; private set; }
        /// <summary>
        /// Gets or sets the value of the unemployment rate
        /// </summary>
        public float UnemploymentRate { get; private set; }
        /// <summary>
        /// Gets or sets the value of the average income
        /// </summary>
        public float AverageIncome { get; private set; }
        /// <summary>
        /// Gets or sets the value of the total income
        /// </summary>
        public float TotalIncome { get; private set; }
        /// <summary>
        /// Gets or sets the value of the commercial jobs
        /// </summary>
        public int CommercialJobs { get; private set; }
        /// <summary>
        /// Gets or sets the value of the industrial jobs
        /// </summary>
        public int IndustrialJobs { get; private set; }
        /// <summary>
        /// Gets or sets the value of the service jobs
        /// </summary>
        public int ServiceJobs { get; private set; }
        /// <summary>
        /// Gets or sets the value of the skilled jobs
        /// </summary>
        public int SkilledJobs { get; private set; }

        /// <summary>Resets employment diagnostics.</summary>
        public void Reset()
        {
            TotalJobs = 0;
            FilledJobs = 0;
            Workforce = 0;
            Employed = 0;
            UnemploymentRate = 0f;
            AverageIncome = 0f;
            TotalIncome = 0f;
            CommercialJobs = 0;
            IndustrialJobs = 0;
            ServiceJobs = 0;
            SkilledJobs = 0;
        }

        /// <summary>Associates citizens with available job slots and calculates wages.</summary>
        public void Update(CityGame game, List<Citizen> citizens)
        {
            TotalJobs = 0;
            FilledJobs = 0;
            Workforce = 0;
            Employed = 0;
            AverageIncome = 0f;
            TotalIncome = 0f;
            CommercialJobs = 0;
            IndustrialJobs = 0;
            ServiceJobs = 0;
            SkilledJobs = 0;
            if (game == null || game.Buildings == null || citizens == null)
            {
                UnemploymentRate = 0f;
                return;
            }

            List<Building> employers = new List<Building>();
            int[] remaining = new int[game.Buildings.Count];
            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                b.Workers = 0;
                int capacity = b.IsOperational ? (int)Math.Floor(b.JobCapacity + 0.001f) : 0;
                if (capacity <= 0)
                {
                    continue;
                }

                employers.Add(b);
                TotalJobs += capacity;
                if (b.Definition.Category == BuildingCategory.Commercial) CommercialJobs += capacity;
                else if (b.Definition.Category == BuildingCategory.Industrial) IndustrialJobs += capacity;
                else ServiceJobs += capacity;
                if (b.Definition.EducationLevel > 0 || b.Definition.PatientCapacity > 0 ||
                    b.Definition.IsPowerGenerator || b.Definition.IsPowerNode || b.Definition.IsWaterNode)
                {
                    SkilledJobs += capacity;
                }
            }

            // Clear job assignments and collect working-age citizens sorted by education.
            List<Citizen> candidates = new List<Citizen>();
            for (int i = 0; i < citizens.Count; i++)
            {
                Citizen c = citizens[i];
                c.JobBuildingId = 0;
                c.Income = 0f;
                if (c.Age >= 18 && c.Age < 65)
                {
                    Workforce++;
                    candidates.Add(c);
                }
            }

            candidates.Sort((a, b) =>
            {
                int edu = b.Education.CompareTo(a.Education);
                return edu != 0 ? edu : a.Id.CompareTo(b.Id);
            });

            int employerCursor = 0;
            float economicMultiplier = game.Events != null ? game.Events.IncomeMultiplier : 1f;
            for (int ci = 0; ci < candidates.Count; ci++)
            {
                Citizen c = candidates[ci];
                Building assigned = null;
                int assignedIndex = -1;
                for (int pass = 0; pass < employers.Count; pass++)
                {
                    int idx = (employerCursor + pass) % employers.Count;
                    Building b = employers[idx];
                    int cap = b.IsOperational ? (int)Math.Floor(b.JobCapacity + 0.001f) : 0;
                    if (b.Workers < cap)
                    {
                        assigned = b;
                        assignedIndex = idx;
                        break;
                    }
                }

                if (assigned == null)
                {
                    continue;
                }

                assigned.Workers++;
                employerCursor = (assignedIndex + 1) % Math.Max(1, employers.Count);
                c.JobBuildingId = assigned.Id;
                float skill = 24f + c.Education * 26f;
                float categoryBonus = assigned.Definition.Category == BuildingCategory.Commercial ? 4f :
                    assigned.Definition.IsPowerGenerator || assigned.Definition.EducationLevel > 0 ? 5f : 0f;
                c.Income = (skill + categoryBonus) * economicMultiplier;
                Employed++;
                FilledJobs++;
                TotalIncome += c.Income;
            }

            for (int i = 0; i < employers.Count; i++)
            {
                _ = remaining;
            }

            UnemploymentRate = Workforce > 0 ? CityConfig.Clamp((Workforce - Employed) / (float)Workforce, 0f, 1f) : 0f;
            AverageIncome = Employed > 0 ? TotalIncome / Employed : 0f;
        }
    }
}
