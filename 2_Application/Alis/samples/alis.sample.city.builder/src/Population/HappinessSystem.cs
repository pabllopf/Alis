// --------------------------------------------------------------------------
//  File: HappinessSystem.cs
//  Alis: METROPOLIS - CITY ARCHITECT - per-district satisfaction and city happiness
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Happiness and contributing factors for one map district.</summary>
    public sealed class DistrictData
    {
        /// <summary>
        /// Gets or sets the value of the id
        /// </summary>
        public int Id { get; set; }
        /// <summary>
        /// Gets or sets the value of the origin x
        /// </summary>
        public int OriginX { get; set; }
        /// <summary>
        /// Gets or sets the value of the origin y
        /// </summary>
        public int OriginY { get; set; }
        /// <summary>
        /// Gets or sets the value of the width
        /// </summary>
        public int Width { get; set; }
        /// <summary>
        /// Gets or sets the value of the height
        /// </summary>
        public int Height { get; set; }
        /// <summary>
        /// Gets or sets the value of the population
        /// </summary>
        public int Population { get; set; }
        /// <summary>
        /// Gets or sets the value of the jobs
        /// </summary>
        public int Jobs { get; set; }
        /// <summary>
        /// Gets or sets the value of the buildings
        /// </summary>
        public int Buildings { get; set; }
        /// <summary>
        /// Gets or sets the value of the happiness
        /// </summary>
        public float Happiness { get; set; } = 50f;
        /// <summary>
        /// Gets or sets the value of the education coverage
        /// </summary>
        public float EducationCoverage { get; set; }
        /// <summary>
        /// Gets or sets the value of the health coverage
        /// </summary>
        public float HealthCoverage { get; set; }
        /// <summary>
        /// Gets or sets the value of the security coverage
        /// </summary>
        public float SecurityCoverage { get; set; }
        /// <summary>
        /// Gets or sets the value of the park coverage
        /// </summary>
        public float ParkCoverage { get; set; }
        /// <summary>
        /// Gets or sets the value of the transport coverage
        /// </summary>
        public float TransportCoverage { get; set; }
        /// <summary>
        /// Gets or sets the value of the utility score
        /// </summary>
        public float UtilityScore { get; set; }
        /// <summary>
        /// Gets or sets the value of the pollution load
        /// </summary>
        public float PollutionLoad { get; set; }
        /// <summary>
        /// Gets or sets the value of the traffic load
        /// </summary>
        public float TrafficLoad { get; set; }
    }

    /// <summary>Computes happiness by neighbourhood from services, utilities, taxes, pollution, crime and events.</summary>
    public sealed class HappinessSystem
    {
        /// <summary>
        /// The district size
        /// </summary>
        public const int DistrictSize = 8;
        /// <summary>
        /// The district data
        /// </summary>
        private readonly List<DistrictData> _districts = new List<DistrictData>();
        /// <summary>
        /// The columns
        /// </summary>
        private int _columns;
        /// <summary>
        /// The rows
        /// </summary>
        private int _rows;
        /// <summary>
        /// The map width
        /// </summary>
        private int _mapWidth;
        /// <summary>
        /// The map height
        /// </summary>
        private int _mapHeight;

        /// <summary>
        /// Gets the value of the districts
        /// </summary>
        public IReadOnlyList<DistrictData> Districts => _districts;
        /// <summary>
        /// Gets or sets the value of the average happiness
        /// </summary>
        public float AverageHappiness { get; private set; } = 50f;
        /// <summary>
        /// Gets or sets the value of the average satisfaction
        /// </summary>
        public float AverageSatisfaction { get; private set; } = 50f;
        /// <summary>
        /// Gets or sets the value of the average education coverage
        /// </summary>
        public float AverageEducationCoverage { get; private set; }
        /// <summary>
        /// Gets or sets the value of the average health coverage
        /// </summary>
        public float AverageHealthCoverage { get; private set; }
        /// <summary>
        /// Gets or sets the value of the average security coverage
        /// </summary>
        public float AverageSecurityCoverage { get; private set; }
        /// <summary>
        /// Gets or sets the value of the average park coverage
        /// </summary>
        public float AverageParkCoverage { get; private set; }
        /// <summary>
        /// Gets or sets the value of the average utility score
        /// </summary>
        public float AverageUtilityScore { get; private set; }
        /// <summary>
        /// Gets or sets the value of the average tax burden
        /// </summary>
        public float AverageTaxBurden { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last tax penalty
        /// </summary>
        public float LastTaxPenalty { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last tax burden
        /// </summary>
        public float LastTaxBurden { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last pollution penalty
        /// </summary>
        public float LastPollutionPenalty { get; private set; }

        /// <summary>Creates empty district grid for a map size.</summary>
        public void Reset(CityMap map)
        {
            _districts.Clear();
            AverageHappiness = 50f;
            AverageSatisfaction = 50f;
            AverageEducationCoverage = 0f;
            AverageHealthCoverage = 0f;
            AverageSecurityCoverage = 0f;
            AverageParkCoverage = 0f;
            AverageUtilityScore = 0f;
            AverageTaxBurden = 0f;
            LastTaxPenalty = 0f;
            LastPollutionPenalty = 0f;
            if (map == null)
            {
                _mapWidth = 0;
                _mapHeight = 0;
                return;
            }

            _mapWidth = map.Width;
            _mapHeight = map.Height;
            _columns = (_mapWidth + DistrictSize - 1) / DistrictSize;
            _rows = (_mapHeight + DistrictSize - 1) / DistrictSize;
            int id = 0;
            for (int row = 0; row < _rows; row++)
            {
                for (int col = 0; col < _columns; col++)
                {
                    int ox = col * DistrictSize;
                    int oy = row * DistrictSize;
                    _districts.Add(new DistrictData
                    {
                        Id = id++,
                        OriginX = ox,
                        OriginY = oy,
                        Width = Math.Min(DistrictSize, _mapWidth - ox),
                        Height = Math.Min(DistrictSize, _mapHeight - oy)
                    });
                }
            }
        }

        /// <summary>Recomputes all district happiness scores and city aggregates.</summary>
        public void Update(CityGame game)
        {
            if (game == null || game.Map == null)
            {
                return;
            }

            if (_mapWidth != game.Map.Width || _mapHeight != game.Map.Height || _districts.Count == 0)
            {
                Reset(game.Map);
            }

            for (int i = 0; i < _districts.Count; i++)
            {
                DistrictData d = _districts[i];
                d.Population = 0;
                d.Jobs = 0;
                d.Buildings = 0;
                d.EducationCoverage = 0f;
                d.HealthCoverage = 0f;
                d.SecurityCoverage = 0f;
                d.ParkCoverage = 0f;
                d.TransportCoverage = 0f;
                d.UtilityScore = 0f;
                d.PollutionLoad = 0f;
                d.TrafficLoad = 0f;
            }

            float totalWeight = 0f;
            float totalEducation = 0f;
            float totalHealth = 0f;
            float totalSecurity = 0f;
            float totalPark = 0f;
            float totalUtility = 0f;
            float totalScore = 0f;

            for (int bIndex = 0; bIndex < game.Buildings.Count; bIndex++)
            {
                Building b = game.Buildings.Buildings[bIndex];
                DistrictData d = GetDistrict((int)Math.Round(b.CenterGridX), (int)Math.Round(b.CenterGridY));
                if (d == null)
                {
                    continue;
                }

                float weight = b.Definition.ResidentCapacity > 0 ? Math.Max(1, b.Occupants) : 0f;
                d.Buildings++;
                d.Population += b.Occupants;
                d.Jobs += b.IsOperational ? (int)b.JobCapacity : 0;
                float edu = game.Education != null ? game.Education.GetCoverageAt(game.Map, b.CenterGridX, b.CenterGridY) : 0f;
                float health = game.Healthcare != null ? game.Healthcare.GetCoverageAt(game.Map, b.CenterGridX, b.CenterGridY) : 0f;
                float security = game.Police != null ? game.Police.GetCoverageAt(game.Map, b.CenterGridX, b.CenterGridY) : 0f;
                float park = game.Parks != null ? game.Parks.GetCoverageAt(game.Map, b.CenterGridX, b.CenterGridY) : 0f;
                float transport = game.PublicTransport != null
                    ? game.PublicTransport.GetCoverageAt(game.Map, b.CenterGridX, b.CenterGridY)
                    : 0f;
                int districtPopulation = Math.Max(1, d.Population);
                d.EducationCoverage += edu * weight;
                d.HealthCoverage += health * weight;
                d.SecurityCoverage += security * weight;
                d.ParkCoverage += park * weight;
                d.TransportCoverage += transport * weight;
                float utility = 0f;
                if (b.IsOperational)
                {
                    utility += !b.Definition.RequiresPower ? 1f :
                        b.PowerState == PowerState.Powered ? 1f :
                        b.PowerState == PowerState.Overloaded ? CityConfig.Clamp(b.PowerSupplyRatio, 0f, 1f) : 0.15f;
                    utility += !b.Definition.RequiresWater ? 1f :
                        b.WaterState == WaterState.Connected ? 1f :
                        b.WaterState == WaterState.LowSupply ? CityConfig.Clamp(b.WaterSupplyRatio, 0f, 1f) : 0.12f;
                    utility *= 0.5f;
                }

                d.UtilityScore += utility * (weight > 0f ? weight : 1f);
                totalEducation += edu * weight;
                totalHealth += health * weight;
                totalSecurity += security * weight;
                totalPark += park * weight;
                totalUtility += utility * weight;
                totalWeight += weight;
                _ = districtPopulation;
            }

            float averageTax = game.Economy != null && game.Economy.Tax != null
                ? (game.Economy.Tax.ResidentialTax + game.Economy.Tax.CommercialTax +
                   game.Economy.Tax.IndustrialTax) / 3f
                : 0.1f;
            float resTax = game.Economy != null && game.Economy.Tax != null ? game.Economy.Tax.ResidentialTax : 0.1f;
            float taxPenalty = CityConfig.Clamp((resTax - 0.12f) / 0.33f * 15f, -2f, 16f);
            if (resTax <= 0.12f)
            {
                taxPenalty = -Math.Min(2f, (0.12f - resTax) * 25f);
            }

            LastTaxPenalty = taxPenalty;
            LastTaxBurden = resTax;
            float eventModifier = game.Events != null ? game.Events.HappinessModifier : 0f;
            float unemployment = game.Population != null ? game.Population.UnemploymentRate : 0f;
            float crime = game.Police != null ? game.Police.CrimeRate : 0.05f;
            float congestion = game.Traffic != null ? game.Traffic.CityCongestion : 0f;
            bool crisis = game.Events != null && game.Events.IsActive(CityEventKind.EconomicCrisis);
            bool epidemic = game.Events != null && game.Events.IsActive(CityEventKind.Epidemic);
            float housingDeficitPenalty = 0f;
            if (game.Population != null && game.Population.Population > game.Population.HousingCapacity + 0.5f)
            {
                housingDeficitPenalty = 8f;
            }

            float pollutionPenaltySum = 0f;
            float populationWeightSum = 0f;
            float cityScoreSum = 0f;
            for (int i = 0; i < _districts.Count; i++)
            {
                DistrictData d = _districts[i];
                if (d.Buildings == 0)
                {
                    d.Happiness = 50f;
                    continue;
                }

                float popWeight = Math.Max(1f, d.Population);
                d.EducationCoverage = CityConfig.Clamp(d.EducationCoverage / popWeight, 0f, 1f);
                d.HealthCoverage = CityConfig.Clamp(d.HealthCoverage / popWeight, 0f, 1f);
                d.SecurityCoverage = CityConfig.Clamp(d.SecurityCoverage / popWeight, 0f, 1f);
                d.ParkCoverage = CityConfig.Clamp(d.ParkCoverage / popWeight, 0f, 1f);
                d.TransportCoverage = CityConfig.Clamp(d.TransportCoverage / popWeight, 0f, 1f);
                d.UtilityScore = CityConfig.Clamp(d.UtilityScore / popWeight, 0f, 1f);
                d.PollutionLoad = game.Pollution != null
                    ? game.Pollution.GetAverageAround(d.OriginX + d.Width * 0.5f, d.OriginY + d.Height * 0.5f, 4)
                    : 0f;
                float trafficSum = 0f;
                int trafficCount = 0;
                for (int y = d.OriginY; y < d.OriginY + d.Height && y < _mapHeight; y++)
                {
                    for (int x = d.OriginX; x < d.OriginX + d.Width && x < _mapWidth; x++)
                    {
                        CityCell cell = game.Map.GetCell(x, y);
                        if (cell.Road != RoadType.None)
                        {
                            float level = cell.Traffic == TrafficLevel.Jammed ? 1f :
                                cell.Traffic == TrafficLevel.High ? 0.7f :
                                cell.Traffic == TrafficLevel.Medium ? 0.4f : 0.1f;
                            trafficSum += level;
                            trafficCount++;
                        }
                    }
                }

                d.TrafficLoad = trafficCount > 0 ? trafficSum / trafficCount : congestion * 0.5f;
                float employmentRate = 1f - unemployment;
                float housingFactor = d.Population > 0 ? CityConfig.Clamp(d.Population / Math.Max(1f, dBuildingsCapacity(game, d)), 0f, 1f) : 0.5f;
                float score = 46f;
                score += employmentRate * 8f;
                score += d.EducationCoverage * 8f;
                score += d.HealthCoverage * 9f;
                score += d.ParkCoverage * 8f;
                score += d.TransportCoverage * 6f;
                score += d.SecurityCoverage * 8f;
                score += d.UtilityScore * 10f;
                score += (d.Population > 0 ? 1f : 0f) * housingFactor * 2f;
                score -= taxPenalty;
                score -= Math.Max(0f, d.PollutionLoad) * 0.16f;
                score -= d.TrafficLoad * 7f;
                score -= unemployment * 14f;
                score -= crime * 10f;
                score -= housingDeficitPenalty;
                score += eventModifier;
                if (epidemic)
                {
                    score -= 8f;
                }

                d.Happiness = CityConfig.Clamp(score, 0f, 100f);
                pollutionPenaltySum += Math.Max(0f, d.PollutionLoad) * d.Population;
                populationWeightSum += d.Population;
                cityScoreSum += d.Happiness * d.Population;
                totalScore += d.Happiness * popWeight;
            }

            if (populationWeightSum > 0f)
            {
                AverageHappiness = CityConfig.Clamp(cityScoreSum / populationWeightSum, 0f, 100f);
                LastPollutionPenalty = pollutionPenaltySum / populationWeightSum * 0.16f;
            }
            else
            {
                float sum = 0f;
                int active = 0;
                for (int i = 0; i < _districts.Count; i++)
                {
                    if (_districts[i].Buildings > 0)
                    {
                        sum += _districts[i].Happiness;
                        active++;
                    }
                }

                AverageHappiness = active > 0 ? sum / active : 50f;
                LastPollutionPenalty = active > 0 ? pollutionPenaltySum / active : 0f;
            }

            AverageSatisfaction = AverageHappiness;
            if (totalWeight > 0f)
            {
                AverageEducationCoverage = CityConfig.Clamp(totalEducation / totalWeight, 0f, 1f);
                AverageHealthCoverage = CityConfig.Clamp(totalHealth / totalWeight, 0f, 1f);
                AverageSecurityCoverage = CityConfig.Clamp(totalSecurity / totalWeight, 0f, 1f);
                AverageParkCoverage = CityConfig.Clamp(totalPark / totalWeight, 0f, 1f);
                AverageUtilityScore = CityConfig.Clamp(totalUtility / totalWeight, 0f, 1f);
            }
            else
            {
                AverageEducationCoverage = game.Education != null ? game.Education.Coverage : 0f;
                AverageHealthCoverage = game.Healthcare != null ? game.Healthcare.Coverage : 0f;
                AverageSecurityCoverage = game.Police != null ? game.Police.Coverage : 0f;
                AverageParkCoverage = game.Parks != null ? game.Parks.Coverage : 0f;
                AverageUtilityScore = 0.5f;
            }

            _ = averageTax;
            _ = crisis;
            _ = totalScore;
        }

        /// <summary>
        /// Ds the buildings capacity using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="d">The </param>
        /// <returns>The float</returns>
        private static float dBuildingsCapacity(CityGame game, DistrictData d)
        {
            float capacity = 0f;
            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (!b.IsOperational || b.Definition.ResidentCapacity <= 0)
                {
                    continue;
                }

                int dx = (int)Math.Round(b.CenterGridX);
                int dy = (int)Math.Round(b.CenterGridY);
                if (dx >= d.OriginX && dx < d.OriginX + d.Width && dy >= d.OriginY && dy < d.OriginY + d.Height)
                {
                    capacity += b.ResidentCapacity;
                }
            }

            return Math.Max(1f, capacity);
        }

        /// <summary>Gets district containing a grid cell, or null.</summary>
        public DistrictData GetDistrict(int gx, int gy)
        {
            if (_columns <= 0 || _rows <= 0 || gx < 0 || gy < 0 || gx >= _mapWidth || gy >= _mapHeight)
            {
                return null;
            }

            int col = gx / DistrictSize;
            int row = gy / DistrictSize;
            int index = row * _columns + col;
            return index >= 0 && index < _districts.Count ? _districts[index] : null;
        }

        /// <summary>Gets interpolated district happiness at a grid cell 0..100.</summary>
        public float GetHappinessAt(float gx, float gy)
        {
            DistrictData d = GetDistrict((int)Math.Round(gx), (int)Math.Round(gy));
            return d != null ? d.Happiness : AverageHappiness;
        }

        /// <summary>Gets normalized happiness at a cell in [0, 1] for overlays.</summary>
        public float GetHappinessNormalizedAt(int gx, int gy)
        {
            return CityConfig.Clamp(GetHappinessAt(gx, gy) / 100f, 0f, 1f);
        }
    }
}
