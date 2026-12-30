// --------------------------------------------------------------------------
//  File: FireSystem.cs
//  Alis: METROPOLIS - CITY ARCHITECT - fire ignition, suppression and emergency states
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Handles random/manual fires, fire station response and NORMAL/BURNING/DAMAGED/DESTROYED states.</summary>
    public sealed class FireSystem
    {
        /// <summary>
        /// The building
        /// </summary>
        private readonly List<Building> _stations = new List<Building>();
        /// <summary>
        /// The city random
        /// </summary>
        private CityRandom _random = new CityRandom(7011);

        /// <summary>
        /// Gets the value of the stations
        /// </summary>
        public IReadOnlyList<Building> Stations => _stations;
        /// <summary>
        /// Gets the value of the active station count
        /// </summary>
        public int ActiveStationCount => _stations.Count;
        /// <summary>
        /// Gets or sets the value of the burning count
        /// </summary>
        public int BurningCount { get; private set; }
        /// <summary>
        /// Gets or sets the value of the coverage
        /// </summary>
        public float Coverage { get; private set; }
        /// <summary>
        /// Gets or sets the value of the total fires started
        /// </summary>
        public int TotalFiresStarted { get; private set; }
        /// <summary>
        /// Gets or sets the value of the total extinguished
        /// </summary>
        public int TotalExtinguished { get; private set; }
        /// <summary>
        /// Gets or sets the value of the total destroyed
        /// </summary>
        public int TotalDestroyed { get; private set; }
        /// <summary>
        /// Gets or sets the value of the total damaged
        /// </summary>
        public int TotalDamaged { get; private set; }
        /// <summary>
        /// Gets the value of the random state
        /// </summary>
        public int RandomState => (int)_random.State;

        /// <summary>Resets fire diagnostics and RNG.</summary>
        public void Reset(int seed)
        {
            _stations.Clear();
            _random = new CityRandom(seed ^ 0x1F3A5C7);
            BurningCount = 0;
            Coverage = 0f;
            TotalFiresStarted = 0;
            TotalExtinguished = 0;
            TotalDestroyed = 0;
            TotalDamaged = 0;
        }

        /// <summary>
        /// Restores the counters using the specified started
        /// </summary>
        /// <param name="started">The started</param>
        /// <param name="extinguished">The extinguished</param>
        /// <param name="damaged">The damaged</param>
        /// <param name="destroyed">The destroyed</param>
        public void RestoreCounters(int started, int extinguished, int damaged, int destroyed)
        {
            TotalFiresStarted = Math.Max(0, started);
            TotalExtinguished = Math.Max(0, extinguished);
            TotalDamaged = Math.Max(0, damaged);
            TotalDestroyed = Math.Max(0, destroyed);
        }

        /// <summary>Restores RNG state after load.</summary>
        public void RestoreRandomState(uint state)
        {
            _random.State = state;
        }

        /// <summary>Recomputes fire station coverage and processes burning buildings.</summary>
        public void Update(CityGame game, float gameMinutes)
        {
            if (game == null || game.Buildings == null)
            {
                return;
            }

            _stations.Clear();
            float coverageSum = 0f;
            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (!b.IsOperational || b.Definition.FireResponse <= 0)
                {
                    continue;
                }

                _stations.Add(b);
                b.FireCoverage = GetStationCoverage(game.Map, b, b.CenterGridX, b.CenterGridY);
                b.ServiceCoverage = b.FireCoverage;
                b.RecalculateOperationalEfficiency(true);
                coverageSum += b.FireCoverage;
            }

            Coverage = _stations.Count > 0 ? coverageSum / _stations.Count : 0f;
            BurningCount = 0;
            float hours = Math.Max(0f, gameMinutes) / 60f;
            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (b.State != BuildingState.Burning)
                {
                    b.FireCoverage = GetCoverageAt(game.Map, b.CenterGridX, b.CenterGridY);
                    continue;
                }

                BurningCount++;
                b.FireCoverage = GetCoverageAt(game.Map, b.CenterGridX, b.CenterGridY);
                if (!b.FireNotified)
                {
                    b.FireNotified = true;
                    TotalFiresStarted++;
                    if (game.Traffic != null && game.Roads != null)
                    {
                        game.Traffic.DispatchEmergency(game, b.OriginX, b.OriginY, b.Width, b.Height);
                    }

                    game.ShowNotification("FIRE! " + b.Definition.Name + " is burning", NotificationType.Danger, 4f);
                    game.QueueSound("alarm");
                    if (game.Effects != null)
                    {
                        game.Effects.FireSmoke(b.CenterWorld.X, b.CenterWorld.Y - 8f, 1.2f);
                    }
                }

                if (hours > 0f)
                {
                    b.FireBurnHours -= hours;
                    if (b.FireCoverage > 0.05f)
                    {
                        b.FireResponseHours += hours * (0.65f + b.FireCoverage * 0.9f);
                    }
                }

                if (b.FireResponseHours >= 0.9f && b.FireBurnHours > 0f)
                {
                    float elapsed = 1.25f - b.FireBurnHours;
                    b.State = elapsed > 0.85f ? BuildingState.Damaged : BuildingState.Normal;
                    b.FireBurnHours = 0f;
                    b.FireResponseHours = 0f;
                    b.FireNotified = false;
                    TotalExtinguished++;
                    if (b.State == BuildingState.Damaged)
                    {
                        TotalDamaged++;
                    }

                    game.ShowNotification("Fire contained at " + b.Definition.Name, NotificationType.Positive, 3f);
                    game.QueueSound("fire_out");
                    b.RecalculateOperationalEfficiency();
                    continue;
                }

                if (b.FireBurnHours <= 0f)
                {
                    if (b.FireCoverage > 0.05f)
                    {
                        b.State = BuildingState.Damaged;
                        TotalDamaged++;
                        game.ShowNotification(b.Definition.Name + " damaged by fire", NotificationType.Warning, 3.5f);
                    }
                    else
                    {
                        b.State = BuildingState.Destroyed;
                        TotalDestroyed++;
                        game.ShowNotification(b.Definition.Name + " destroyed by fire!", NotificationType.Danger, 4f);
                    }

                    b.FireBurnHours = 0f;
                    b.FireResponseHours = 0f;
                    b.FireNotified = false;
                    TotalExtinguished++;
                    b.RecalculateOperationalEfficiency();
                }
            }
        }

        /// <summary>Starts a fire on a building and dispatches a notification/emergency response.</summary>
        public bool IgniteBuilding(CityGame game, Building building)
        {
            if (building == null || building.State == BuildingState.Destroyed ||
                building.State == BuildingState.Burning)
            {
                return false;
            }

            building.Ignite();
            if (game != null)
            {
                game.ShowNotification("Fire started at " + building.Definition.Name, NotificationType.Danger, 3.5f);
                game.QueueSound("fire_start");
                if (game.Effects != null)
                {
                    game.Effects.FireSmoke(building.CenterWorld.X, building.CenterWorld.Y - 6f, 1f);
                }
            }

            return true;
        }

        /// <summary>Selects and ignites a deterministic random eligible building.</summary>
        public Building IgniteRandomBuilding(CityGame game)
        {
            if (game == null || game.Buildings == null)
            {
                return null;
            }

            List<Building> candidates = new List<Building>();
            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (b.IsOperational && b.Definition.Category != BuildingCategory.Decoration && !b.Definition.IsWaterPipe)
                {
                    candidates.Add(b);
                }
            }

            if (candidates.Count == 0)
            {
                return null;
            }

            Building chosen = candidates[_random.Range(0, candidates.Count)];
            return IgniteBuilding(game, chosen) ? chosen : null;
        }

        /// <summary>Returns fire coverage at a grid cell in [0, 1].</summary>
        public float GetCoverageAt(CityMap map, float gx, float gy)
        {
            if (map == null || _stations.Count == 0)
            {
                return 0f;
            }

            float best = 0f;
            for (int i = 0; i < _stations.Count; i++)
            {
                Building station = _stations[i];
                float dx = gx - station.CenterGridX;
                float dy = gy - station.CenterGridY;
                float radius = Math.Max(1f, station.Definition.InfluenceRadius);
                float distance = (float)Math.Sqrt(dx * dx + dy * dy);
                if (distance <= radius)
                {
                    float value = CityConfig.Clamp((1f - distance / radius * 0.5f) *
                                                   CityConfig.Clamp(station.FireStrength / 8f, 0.25f, 1f) *
                                                   CityConfig.Clamp(station.Efficiency, 0.25f, 1f), 0f, 1f);
                    best = Math.Max(best, value);
                }
            }

            return best;
        }

        /// <summary>
        /// Gets the station coverage using the specified map
        /// </summary>
        /// <param name="map">The map</param>
        /// <param name="station">The station</param>
        /// <param name="gx">The gx</param>
        /// <param name="gy">The gy</param>
        /// <returns>The float</returns>
        private static float GetStationCoverage(CityMap map, Building station, float gx, float gy)
        {
            if (station == null)
            {
                return 0f;
            }

            return CityConfig.Clamp((station.Definition.FireResponse / 8f) *
                                    CityConfig.Clamp(station.Efficiency, 0.25f, 1f), 0f, 1f);
        }
    }
}
