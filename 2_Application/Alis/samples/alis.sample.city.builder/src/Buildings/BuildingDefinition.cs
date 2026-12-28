// --------------------------------------------------------------------------
//  File: BuildingDefinition.cs
//  Alis: METROPOLIS - CITY ARCHITECT - data-driven building definitions
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Immutable-style definition of one placeable building or service.</summary>
    public sealed class BuildingDefinition
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public BuildingCategory Category { get; set; }
        public int Cost { get; set; }
        public int Width { get; set; } = 1;
        public int Height { get; set; } = 1;
        public int ResidentCapacity { get; set; }
        public int JobCapacity { get; set; }
        public int StudentCapacity { get; set; }
        public int PatientCapacity { get; set; }
        public int PowerOutput { get; set; }
        public int PowerConsumption { get; set; }
        public int WaterOutput { get; set; }
        public int WaterConsumption { get; set; }
        public int WaterStorage { get; set; }
        public int InfluenceRadius { get; set; } = 3;
        public int Maintenance { get; set; }
        public int PollutionAir { get; set; }
        public int PollutionNoise { get; set; }
        public int PollutionWater { get; set; }
        public float ParkQuality { get; set; }
        public int SecurityStrength { get; set; }
        public int FireResponse { get; set; }
        public int EducationLevel { get; set; }
        public int TransportQuality { get; set; }
        public int TourismValue { get; set; }
        public int GoodsProduction { get; set; }
        public int AirAbsorption { get; set; }
        public int NoiseAbsorption { get; set; }
        public float WaterTreatmentBonus { get; set; }
        public bool RequiresPower { get; set; } = true;
        public bool RequiresWater { get; set; } = true;
        public bool RequiresRoad { get; set; } = true;
        public bool IsPowerGenerator { get; set; }
        public bool IsPowerNode { get; set; }
        public bool IsWaterNode { get; set; }
        public bool IsWaterPipe { get; set; }
        public bool NeedsWaterSource { get; set; }
        public bool IsPark { get; set; }
        public bool IsDecoration { get; set; }
        public int Animations { get; set; } = 1;
        public string SpriteResource { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets whether this building belongs to a residential, commercial or industrial zone.</summary>
        public bool IsZonedBuilding => Category == BuildingCategory.Residential || Category == BuildingCategory.Commercial ||
                                       Category == BuildingCategory.Industrial;

        /// <summary>Gets the zone required by a zoned building.</summary>
        public ZoneType RequiredZone
        {
            get
            {
                switch (Category)
                {
                    case BuildingCategory.Residential: return ZoneType.Residential;
                    case BuildingCategory.Commercial: return ZoneType.Commercial;
                    case BuildingCategory.Industrial: return ZoneType.Industrial;
                    default: return ZoneType.None;
                }
            }
        }

        /// <summary>Gets capacity/turnover multiplier for an upgrade level.</summary>
        public static float LevelMultiplier(int level)
        {
            return 1f + 0.45f * (Math.Max(1, level) - 1);
        }

        /// <summary>Gets upgrade cost from current level to the next level.</summary>
        public int GetUpgradeCost(int currentLevel)
        {
            int safeLevel = Math.Max(1, currentLevel);
            double baseCost = Math.Max(500, Cost * 0.55);
            return (int)Math.Round(baseCost * Math.Pow(1.65, safeLevel - 1) / 50.0) * 50;
        }

        /// <summary>Gets upgrade construction time in game hours.</summary>
        public float GetUpgradeHours(int currentLevel)
        {
            return 1.5f + Math.Max(0, currentLevel - 1) * 1.5f;
        }

        /// <summary>Gets total money invested in a building at a given level.</summary>
        public float GetInvestedValue(int level)
        {
            float value = Cost;
            for (int l = 1; l < level; l++)
            {
                value += GetUpgradeCost(l);
            }

            return value;
        }

        /// <summary>Gets effective service or capacity output at a level.</summary>
        public float CapacityAtLevel(int baseValue, int level)
        {
            return baseValue * LevelMultiplier(level);
        }
    }
}
