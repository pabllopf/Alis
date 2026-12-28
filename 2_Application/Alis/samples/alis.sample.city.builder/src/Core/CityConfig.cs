// --------------------------------------------------------------------------
//  File: CityConfig.cs
//  Alis: METROPOLIS - CITY ARCHITECT - layout, timing and simulation balance
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.CityBuilder
{
    /// <summary>Central balance and layout constants for METROPOLIS.</summary>
    public static class CityConfig
    {
        /// <summary>Logical design canvas width.</summary>
        public const float DesignWidth = 960f;

        /// <summary>Logical design canvas height.</summary>
        public const float DesignHeight = 540f;

        /// <summary>Isometric tile width in pixels.</summary>
        public const float TileWidth = 64f;

        /// <summary>Isometric tile height in pixels.</summary>
        public const float TileHeight = 32f;

        /// <summary>Default map width in grid cells.</summary>
        public const int DefaultMapWidth = 40;

        /// <summary>Default map height in grid cells.</summary>
        public const int DefaultMapHeight = 40;

        /// <summary>Minimum configurable map side.</summary>
        public const int MinMapSize = 12;

        /// <summary>Maximum configurable map side.</summary>
        public const int MaxMapSize = 96;

        /// <summary>Minimum camera zoom.</summary>
        public const float MinCameraZoom = 0.45f;

        /// <summary>Maximum camera zoom.</summary>
        public const float MaxCameraZoom = 2.0f;

        /// <summary>Default deterministic terrain seed.</summary>
        public const int DefaultSeed = 20260704;

        /// <summary>Starting city treasury.</summary>
        public const float StartingMoney = 100000f;

        /// <summary>Default tax rate for residential income.</summary>
        public const float DefaultResidentialTax = 0.10f;

        /// <summary>Default tax rate for commercial activity.</summary>
        public const float DefaultCommercialTax = 0.10f;

        /// <summary>Default tax rate for industrial activity.</summary>
        public const float DefaultIndustrialTax = 0.10f;

        /// <summary>Minimum adjustable tax rate.</summary>
        public const float MinTaxRate = 0f;

        /// <summary>Maximum adjustable tax rate.</summary>
        public const float MaxTaxRate = 0.45f;

        /// <summary>Fraction of building value refunded on demolition.</summary>
        public const float DemolishRefundRate = 0.5f;

        /// <summary>Game minutes advanced per simulated real second at Normal speed.</summary>
        public const float GameMinutesPerRealSecond = 12f;

        /// <summary>Maximum game-minute chunk processed in one internal step.</summary>
        public const float MaxChunkGameMinutes = 5f;

        /// <summary>Maximum citizens kept as aggregate records.</summary>
        public const int MaxCitizens = 5000;

        /// <summary>Maximum visible citizen agents.</summary>
        public const int MaxCitizenAgents = 40;

        /// <summary>Maximum active road vehicles.</summary>
        public const int MaxVehicles = 72;

        /// <summary>Maximum statistics history snapshots.</summary>
        public const int MaxHistorySnapshots = 168;

        /// <summary>Maximum simultaneous HUD notifications.</summary>
        public const int MaxNotifications = 8;

        /// <summary>Particle system capacity.</summary>
        public const int ParticleCapacity = 1024;

        /// <summary>Interval in game minutes between electricity/water network refreshes.</summary>
        public const float InfrastructureIntervalMinutes = 10f;

        /// <summary>Interval in game minutes between public service refreshes.</summary>
        public const float ServiceIntervalMinutes = 30f;

        /// <summary>Interval in game minutes between traffic congestion/spawn passes.</summary>
        public const float TrafficIntervalMinutes = 15f;

        /// <summary>Interval in game minutes between pollution passes.</summary>
        public const float PollutionIntervalMinutes = 30f;

        /// <summary>Interval in game minutes between economy budget periods.</summary>
        public const float EconomyIntervalMinutes = 60f;

        /// <summary>Interval in game minutes between population growth/employment refreshes.</summary>
        public const float PopulationIntervalMinutes = 60f;

        /// <summary>Interval in game minutes between happiness refreshes.</summary>
        public const float HappinessIntervalMinutes = 30f;

        /// <summary>Interval in game minutes between statistics snapshots.</summary>
        public const float StatisticsIntervalMinutes = 60f;

        /// <summary>Interval in game minutes between goal checks.</summary>
        public const float GoalIntervalMinutes = 30f;

        /// <summary>Interval in game minutes between random event rolls.</summary>
        public const float EventRollIntervalMinutes = 360f;

        /// <summary>Maximum Euclidean cell gap between linked power nodes.</summary>
        public const float PowerNodeLinkCells = 6f;

        /// <summary>Chebyshev cell range in which a powered node supplies a building.</summary>
        public const float PowerServiceRange = 5f;

        /// <summary>Chebyshev cell range in which a water network cell supplies a building.</summary>
        public const float WaterServiceRange = 3f;

        /// <summary>Chebyshev cell range for a water pump to reach a water body.</summary>
        public const float WaterSourceSearchRange = 4f;

        /// <summary>Base simulation speed multipliers.</summary>
        public static float SpeedMultiplier(GameSpeed speed)
        {
            switch (speed)
            {
                case GameSpeed.Fast: return 3f;
                case GameSpeed.VeryFast: return 8f;
                case GameSpeed.Paused: return 0f;
                default: return 1f;
            }
        }

        /// <summary>Clamps a value safely.</summary>
        public static float Clamp(float value, float min, float max)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                return min;
            }

            return value < min ? min : value > max ? max : value;
        }

        /// <summary>Clamps an integer.</summary>
        public static int ClampInt(int value, int min, int max)
        {
            return value < min ? min : value > max ? max : value;
        }
    }
}
