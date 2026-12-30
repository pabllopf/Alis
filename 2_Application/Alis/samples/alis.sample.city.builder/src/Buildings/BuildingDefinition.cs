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
        /// <summary>
        /// Gets or sets the value of the id
        /// </summary>
        public string Id { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the name
        /// </summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the category
        /// </summary>
        public BuildingCategory Category { get; set; }
        /// <summary>
        /// Gets or sets the value of the cost
        /// </summary>
        public int Cost { get; set; }
        /// <summary>
        /// Gets or sets the value of the width
        /// </summary>
        public int Width { get; set; } = 1;
        /// <summary>
        /// Gets or sets the value of the height
        /// </summary>
        public int Height { get; set; } = 1;
        /// <summary>
        /// Gets or sets the value of the resident capacity
        /// </summary>
        public int ResidentCapacity { get; set; }
        /// <summary>
        /// Gets or sets the value of the job capacity
        /// </summary>
        public int JobCapacity { get; set; }
        /// <summary>
        /// Gets or sets the value of the student capacity
        /// </summary>
        public int StudentCapacity { get; set; }
        /// <summary>
        /// Gets or sets the value of the patient capacity
        /// </summary>
        public int PatientCapacity { get; set; }
        /// <summary>
        /// Gets or sets the value of the power output
        /// </summary>
        public int PowerOutput { get; set; }
        /// <summary>
        /// Gets or sets the value of the power consumption
        /// </summary>
        public int PowerConsumption { get; set; }
        /// <summary>
        /// Gets or sets the value of the water output
        /// </summary>
        public int WaterOutput { get; set; }
        /// <summary>
        /// Gets or sets the value of the water consumption
        /// </summary>
        public int WaterConsumption { get; set; }
        /// <summary>
        /// Gets or sets the value of the water storage
        /// </summary>
        public int WaterStorage { get; set; }
        /// <summary>
        /// Gets or sets the value of the influence radius
        /// </summary>
        public int InfluenceRadius { get; set; } = 3;
        /// <summary>
        /// Gets or sets the value of the maintenance
        /// </summary>
        public int Maintenance { get; set; }
        /// <summary>
        /// Gets or sets the value of the pollution air
        /// </summary>
        public int PollutionAir { get; set; }
        /// <summary>
        /// Gets or sets the value of the pollution noise
        /// </summary>
        public int PollutionNoise { get; set; }
        /// <summary>
        /// Gets or sets the value of the pollution water
        /// </summary>
        public int PollutionWater { get; set; }
        /// <summary>
        /// Gets or sets the value of the park quality
        /// </summary>
        public float ParkQuality { get; set; }
        /// <summary>
        /// Gets or sets the value of the security strength
        /// </summary>
        public int SecurityStrength { get; set; }
        /// <summary>
        /// Gets or sets the value of the fire response
        /// </summary>
        public int FireResponse { get; set; }
        /// <summary>
        /// Gets or sets the value of the education level
        /// </summary>
        public int EducationLevel { get; set; }
        /// <summary>
        /// Gets or sets the value of the transport quality
        /// </summary>
        public int TransportQuality { get; set; }
        /// <summary>
        /// Gets or sets the value of the tourism value
        /// </summary>
        public int TourismValue { get; set; }
        /// <summary>
        /// Gets or sets the value of the goods production
        /// </summary>
        public int GoodsProduction { get; set; }
        /// <summary>
        /// Gets or sets the value of the air absorption
        /// </summary>
        public int AirAbsorption { get; set; }
        /// <summary>
        /// Gets or sets the value of the noise absorption
        /// </summary>
        public int NoiseAbsorption { get; set; }
        /// <summary>
        /// Gets or sets the value of the water treatment bonus
        /// </summary>
        public float WaterTreatmentBonus { get; set; }
        /// <summary>
        /// Gets or sets the value of the requires power
        /// </summary>
        public bool RequiresPower { get; set; } = true;
        /// <summary>
        /// Gets or sets the value of the requires water
        /// </summary>
        public bool RequiresWater { get; set; } = true;
        /// <summary>
        /// Gets or sets the value of the requires road
        /// </summary>
        public bool RequiresRoad { get; set; } = true;
        /// <summary>
        /// Gets or sets the value of the is power generator
        /// </summary>
        public bool IsPowerGenerator { get; set; }
        /// <summary>
        /// Gets or sets the value of the is power node
        /// </summary>
        public bool IsPowerNode { get; set; }
        /// <summary>
        /// Gets or sets the value of the is water node
        /// </summary>
        public bool IsWaterNode { get; set; }
        /// <summary>
        /// Gets or sets the value of the is water pipe
        /// </summary>
        public bool IsWaterPipe { get; set; }
        /// <summary>
        /// Gets or sets the value of the needs water source
        /// </summary>
        public bool NeedsWaterSource { get; set; }
        /// <summary>
        /// Gets or sets the value of the is park
        /// </summary>
        public bool IsPark { get; set; }
        /// <summary>
        /// Gets or sets the value of the is decoration
        /// </summary>
        public bool IsDecoration { get; set; }
        /// <summary>
        /// Gets or sets the value of the animations
        /// </summary>
        public int Animations { get; set; } = 1;
        /// <summary>
        /// Gets or sets the value of the sprite resource
        /// </summary>
        public string SpriteResource { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the description
        /// </summary>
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
