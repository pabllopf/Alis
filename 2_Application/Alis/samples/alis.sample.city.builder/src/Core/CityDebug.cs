// --------------------------------------------------------------------------
//  File: CityDebug.cs
//  Alis: METROPOLIS - CITY ARCHITECT - debug flags and diagnostics
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Tracks debug visualization flags and builds diagnostic HUD lines.</summary>
    public sealed class CityDebug
    {
        /// <summary>All configurable debug overlay layers.</summary>
        public static readonly DebugOverlayFlag[] AllFlags =
        {
            DebugOverlayFlag.Grid,
            DebugOverlayFlag.BuildingBounds,
            DebugOverlayFlag.InfluenceRadii,
            DebugOverlayFlag.VehicleRoutes,
            DebugOverlayFlag.PowerNetwork,
            DebugOverlayFlag.WaterNetwork,
            DebugOverlayFlag.Zones
        };

        /// <summary>
        /// The length
        /// </summary>
        private readonly bool[] _enabledFlags = new bool[AllFlags.Length];

        /// <summary>Initializes debug layers enabled with the master overlay disabled.</summary>
        public CityDebug()
        {
            ResetAllOn();
        }

        /// <summary>Gets or sets whether the debug overlay is visible.</summary>
        public bool Enabled { get; set; }

        /// <summary>Gets the number of enabled debug visualization layers.</summary>
        public int ActiveVisualizationCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _enabledFlags.Length; i++)
                {
                    if (_enabledFlags[i])
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>Gets whether a debug overlay layer is enabled.</summary>
        public bool IsEnabled(DebugOverlayFlag flag)
        {
            int index = IndexOf(flag);
            return index >= 0 && _enabledFlags[index];
        }

        /// <summary>Sets a debug overlay layer state.</summary>
        public void Set(DebugOverlayFlag flag, bool enabled)
        {
            int index = IndexOf(flag);
            if (index >= 0)
            {
                _enabledFlags[index] = enabled;
            }
        }

        /// <summary>Toggles a debug overlay layer.</summary>
        public void Toggle(DebugOverlayFlag flag)
        {
            int index = IndexOf(flag);
            if (index >= 0)
            {
                _enabledFlags[index] = !_enabledFlags[index];
            }
        }

        /// <summary>Disables every debug overlay layer.</summary>
        public void ResetAllOff()
        {
            Array.Clear(_enabledFlags, 0, _enabledFlags.Length);
        }

        /// <summary>Enables every debug overlay layer.</summary>
        public void ResetAllOn()
        {
            for (int i = 0; i < _enabledFlags.Length; i++)
            {
                _enabledFlags[i] = true;
            }
        }

        /// <summary>Builds the diagnostic lines rendered by the debug HUD.</summary>
        public List<string> BuildStatsLines(CityGame game, float fps, float deltaSeconds)
        {
            List<string> lines = new List<string>();
            if (game == null)
            {
                return lines;
            }

            float safeFps = float.IsFinite(fps) ? fps : 0f;
            float safeDelta = float.IsFinite(deltaSeconds) ? deltaSeconds : 0f;
            lines.Add(string.Format(CultureInfo.InvariantCulture, "FPS {0:0.0}  DT {1:0.0} MS", safeFps,
                safeDelta * 1000f));

            int buildingCount = game.Buildings != null ? game.Buildings.Count : 0;
            int roadCells = game.Map != null ? game.Map.CountRoadCells() : 0;
            lines.Add(string.Format(CultureInfo.InvariantCulture, "BUILDINGS {0}  ROADS {1}", buildingCount,
                roadCells));

            int occupiedCells = game.Map != null ? game.Map.CountOccupiedCells() : 0;
            int cellCount = game.Map != null ? game.Map.CellCount : 0;
            lines.Add(string.Format(CultureInfo.InvariantCulture, "OCCUPIED CELLS {0}/{1}", occupiedCells, cellCount));

            float powerProduction = game.Electricity != null ? game.Electricity.TotalProduction : 0f;
            float powerDemand = game.Electricity != null ? game.Electricity.TotalDemand : 0f;
            lines.Add(string.Format(CultureInfo.InvariantCulture, "POWER {0:0}/{1:0}", powerProduction, powerDemand));

            float waterProduction = game.Water != null ? game.Water.TotalProduction : 0f;
            float waterDemand = game.Water != null ? game.Water.TotalDemand : 0f;
            lines.Add(string.Format(CultureInfo.InvariantCulture, "WATER {0:0}/{1:0}", waterProduction, waterDemand));

            float money = game.Economy != null ? game.Economy.Money : 0f;
            lines.Add(string.Format(CultureInfo.InvariantCulture, "MONEY {0:0}", money));

            string time = game.Time != null
                ? string.Format(CultureInfo.InvariantCulture, "Y{0} M{1} D{2} {3:00}:{4:00}", game.Time.Year,
                    game.Time.Month, game.Time.Day, game.Time.Hour, game.Time.Minute)
                : "Y0 M0 D0 00:00";
            lines.Add("TIME " + time);
            return lines;
        }

        /// <summary>
        /// Indexes the of using the specified flag
        /// </summary>
        /// <param name="flag">The flag</param>
        /// <returns>The int</returns>
        private static int IndexOf(DebugOverlayFlag flag)
        {
            for (int i = 0; i < AllFlags.Length; i++)
            {
                if (AllFlags[i] == flag)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
