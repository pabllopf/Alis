// --------------------------------------------------------------------------
//  File: PublicTransport.cs
//  Alis: METROPOLIS - CITY ARCHITECT - bus and rail transport coverage
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Computes public transport coverage from active bus and train stations.</summary>
    public sealed class PublicTransport
    {
        /// <summary>
        /// The building
        /// </summary>
        private readonly List<Building> _stations = new List<Building>();

        /// <summary>
        /// Gets the value of the stations
        /// </summary>
        public IReadOnlyList<Building> Stations => _stations;
        /// <summary>
        /// Gets the value of the active station count
        /// </summary>
        public int ActiveStationCount => _stations.Count;
        /// <summary>
        /// Gets or sets the value of the bus station count
        /// </summary>
        public int BusStationCount { get; private set; }
        /// <summary>
        /// Gets or sets the value of the train station count
        /// </summary>
        public int TrainStationCount { get; private set; }
        /// <summary>
        /// Gets or sets the value of the city coverage
        /// </summary>
        public float CityCoverage { get; private set; }
        /// <summary>
        /// Gets the value of the has active bus station
        /// </summary>
        public bool HasActiveBusStation => BusStationCount > 0;
        /// <summary>
        /// Gets the value of the has active train station
        /// </summary>
        public bool HasActiveTrainStation => TrainStationCount > 0;

        /// <summary>Resets transport diagnostics.</summary>
        public void Reset()
        {
            _stations.Clear();
            BusStationCount = 0;
            TrainStationCount = 0;
            CityCoverage = 0f;
        }

        /// <summary>Recomputes active stations and coverage values.</summary>
        public void Update(CityGame game)
        {
            _stations.Clear();
            BusStationCount = 0;
            TrainStationCount = 0;
            if (game == null || game.Buildings == null)
            {
                CityCoverage = 0f;
                return;
            }

            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (!b.IsOperational || b.Definition.TransportQuality <= 0)
                {
                    continue;
                }

                _stations.Add(b);
                if (string.Equals(b.DefinitionId, "BUS_STATION", System.StringComparison.OrdinalIgnoreCase))
                {
                    BusStationCount++;
                }
                else if (string.Equals(b.DefinitionId, "TRAIN_STATION", System.StringComparison.OrdinalIgnoreCase))
                {
                    TrainStationCount++;
                }
            }

            float total = 0f;
            float weight = 0f;
            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (!b.IsOperational)
                {
                    continue;
                }

                float w = b.Definition.ResidentCapacity > 0 ? b.Occupants :
                    b.Definition.Category == BuildingCategory.Commercial || b.Definition.Category == BuildingCategory.Industrial
                        ? b.JobCapacity
                        : 0f;
                if (w <= 0f)
                {
                    continue;
                }

                total += GetCoverageAt(game.Map, b.CenterGridX, b.CenterGridY) * w;
                weight += w;
            }

            CityCoverage = weight > 0f ? total / weight : (ActiveStationCount > 0 ? GetStationPotentialCoverage() : 0f);
        }

        /// <summary>Gets transport quality at a grid cell in [0, 1].</summary>
        public float GetCoverageAt(CityMap map, float gridX, float gridY)
        {
            if (map == null)
            {
                return 0f;
            }

            float best = 0f;
            for (int i = 0; i < _stations.Count; i++)
            {
                Building station = _stations[i];
                float dx = gridX - station.CenterGridX;
                float dy = gridY - station.CenterGridY;
                float distance = (float)System.Math.Sqrt(dx * dx + dy * dy);
                float radius = System.Math.Max(1f, station.Definition.InfluenceRadius);
                if (distance <= radius)
                {
                    float quality = CityConfig.Clamp(station.TransportQuality * 0.24f +
                                                     (1f - distance / radius) * 0.55f, 0f, 1f);
                    if (quality > best)
                    {
                        best = quality;
                    }
                }
            }

            return best;
        }

        /// <summary>Gets coverage at an integer cell.</summary>
        public float GetCoverageAt(CityMap map, int x, int y)
        {
            return GetCoverageAt(map, (float)x, (float)y);
        }

        /// <summary>
        /// Gets the station potential coverage
        /// </summary>
        /// <returns>The best</returns>
        private float GetStationPotentialCoverage()
        {
            float best = 0f;
            for (int i = 0; i < _stations.Count; i++)
            {
                best = System.Math.Max(best, CityConfig.Clamp(_stations[i].TransportQuality * 0.18f, 0f, 1f));
            }

            return best;
        }
    }
}
