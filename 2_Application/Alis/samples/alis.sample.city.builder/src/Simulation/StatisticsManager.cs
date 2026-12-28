// --------------------------------------------------------------------------
//  File: StatisticsManager.cs
//  Alis: METROPOLIS - CITY ARCHITECT - city history snapshots for graphs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.CityBuilder
{
    /// <summary>One historical city statistics sample.</summary>
    public sealed class CityStatisticsSnapshot
    {
        public double GameMinutes { get; set; }
        public string DateLabel { get; set; } = string.Empty;
        public int Population { get; set; }
        public float GrowthRate { get; set; }
        public float Unemployment { get; set; }
        public float Income { get; set; }
        public float Expenses { get; set; }
        public float Balance { get; set; }
        public float Happiness { get; set; }
        public float Crime { get; set; }
        public float Pollution { get; set; }
        public float PowerProduction { get; set; }
        public float PowerConsumption { get; set; }
        public float WaterProduction { get; set; }
        public float WaterConsumption { get; set; }
        public float Traffic { get; set; }
        public float HealthCoverage { get; set; }
        public float EducationCoverage { get; set; }
        public float Money { get; set; }
    }

    /// <summary>Captures bounded historical snapshots of population, economy, utilities and services.</summary>
    public sealed class StatisticsManager
    {
        private readonly List<CityStatisticsSnapshot> _history = new List<CityStatisticsSnapshot>();

        public IReadOnlyList<CityStatisticsSnapshot> History => _history;
        public CityStatisticsSnapshot Latest => _history.Count > 0 ? _history[_history.Count - 1] : null;
        public int SnapshotCount => _history.Count;

        /// <summary>Clears history.</summary>
        public void Reset()
        {
            _history.Clear();
        }

        /// <summary>Captures a snapshot of the current city state.</summary>
        public CityStatisticsSnapshot Capture(CityGame game)
        {
            if (game == null)
            {
                return null;
            }

            CityStatisticsSnapshot snapshot = new CityStatisticsSnapshot
            {
                GameMinutes = game.Time.TotalMinutes,
                DateLabel = game.Time.DateString + " " + game.Time.TimeString,
                Population = game.Population != null ? game.Population.Population : 0,
                GrowthRate = game.Population != null ? game.Population.GrowthRate : 0f,
                Unemployment = game.Population != null ? game.Population.UnemploymentRate : 0f,
                Income = game.Economy != null ? game.Economy.LastIncome : 0f,
                Expenses = game.Economy != null ? game.Economy.LastExpenses : 0f,
                Balance = game.Economy != null ? game.Economy.LastBalance : 0f,
                Happiness = game.Happiness != null ? game.Happiness.AverageHappiness : 50f,
                Crime = game.Police != null ? game.Police.CrimeRate : 0f,
                Pollution = game.Pollution != null
                    ? (game.Pollution.AverageAir + game.Pollution.AverageNoise + game.Pollution.AverageWater) / 3f
                    : 0f,
                PowerProduction = game.Electricity != null ? game.Electricity.TotalProduction : 0f,
                PowerConsumption = game.Electricity != null ? game.Electricity.TotalDemand : 0f,
                WaterProduction = game.Water != null ? game.Water.TotalProduction : 0f,
                WaterConsumption = game.Water != null ? game.Water.TotalDemand : 0f,
                Traffic = game.Traffic != null ? game.Traffic.CityCongestion : 0f,
                HealthCoverage = game.Healthcare != null ? game.Healthcare.Coverage : 0f,
                EducationCoverage = game.Education != null ? game.Education.Coverage : 0f,
                Money = game.Economy != null ? game.Economy.Money : 0f
            };
            _history.Add(snapshot);
            while (_history.Count > CityConfig.MaxHistorySnapshots)
            {
                _history.RemoveAt(0);
            }

            return snapshot;
        }

        /// <summary>Restores a snapshot exactly from persistence.</summary>
        internal void AddRestored(CityStatisticsSnapshot snapshot)
        {
            if (snapshot == null)
            {
                return;
            }

            _history.Add(snapshot);
        }
    }
}
