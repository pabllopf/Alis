// --------------------------------------------------------------------------
//  File: TrafficSystem.cs
//  Alis: METROPOLIS - CITY ARCHITECT - road vehicles, routing and congestion
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Road vehicle agent following a grid path computed over road cells.</summary>
    public sealed class Vehicle
    {
        /// <summary>
        /// Gets or sets the value of the id
        /// </summary>
        public int Id { get; set; }
        /// <summary>
        /// Gets or sets the value of the type
        /// </summary>
        public VehicleType Type { get; set; }
        /// <summary>
        /// Gets or sets the value of the path
        /// </summary>
        public List<GridPos> Path { get; set; } = new List<GridPos>();
        /// <summary>
        /// Gets or sets the value of the segment index
        /// </summary>
        public int SegmentIndex { get; set; }
        /// <summary>
        /// Gets or sets the value of the segment progress
        /// </summary>
        public float SegmentProgress { get; set; }
        /// <summary>
        /// Gets or sets the value of the active
        /// </summary>
        public bool Active { get; set; } = true;
        /// <summary>
        /// Gets or sets the value of the base speed cells
        /// </summary>
        public float BaseSpeedCells { get; set; } = 1.6f;
        /// <summary>
        /// Gets or sets the value of the current speed cells
        /// </summary>
        public float CurrentSpeedCells { get; set; }
        /// <summary>
        /// Gets or sets the value of the trips completed
        /// </summary>
        public int TripsCompleted { get; set; }
        /// <summary>
        /// Gets or sets the value of the position
        /// </summary>
        public Vector2F Position { get; set; }
        /// <summary>
        /// Gets or sets the value of the lane offset
        /// </summary>
        public Vector2F LaneOffset { get; set; }
        /// <summary>
        /// Gets the value of the current cell
        /// </summary>
        public GridPos CurrentCell => SegmentIndex >= 0 && SegmentIndex < Path.Count ? Path[SegmentIndex] : GridPos.None;
        /// <summary>
        /// Gets the value of the target cell
        /// </summary>
        public GridPos TargetCell => SegmentIndex + 1 < Path.Count ? Path[SegmentIndex + 1] : CurrentCell;

        /// <summary>Updates the interpolated world position.</summary>
        public void RefreshWorldPosition()
        {
            if (Path.Count == 0)
            {
                Position = Vec.Zero;
                return;
            }

            if (Path.Count == 1 || SegmentIndex >= Path.Count - 1)
            {
                Position = Vec.Add(IsoMath.GridToWorld(Path[Path.Count - 1].X, Path[Path.Count - 1].Y), LaneOffset);
                return;
            }

            GridPos a = Path[SegmentIndex];
            GridPos b = Path[SegmentIndex + 1];
            Vector2F wa = IsoMath.GridToWorld(a.X, a.Y);
            Vector2F wb = IsoMath.GridToWorld(b.X, b.Y);
            Position = Vec.Add(Vec.Lerp(wa, wb, SegmentProgress), LaneOffset);
        }
    }

    /// <summary>Manages vehicle spawning, route following, slowdowns and road congestion levels.</summary>
    public sealed class TrafficSystem
    {
        /// <summary>
        /// The vehicle
        /// </summary>
        private readonly List<Vehicle> _vehicles = new List<Vehicle>();
        /// <summary>
        /// The dictionary
        /// </summary>
        private readonly Dictionary<int, int> _cellLoad = new Dictionary<int, int>();
        /// <summary>
        /// The traffic level
        /// </summary>
        private readonly Dictionary<int, TrafficLevel> _cellLevel = new Dictionary<int, TrafficLevel>();
        /// <summary>
        /// The city random
        /// </summary>
        private CityRandom _random = new CityRandom(8801);
        /// <summary>
        /// The next id
        /// </summary>
        private int _nextId = 1;

        /// <summary>
        /// Gets the value of the vehicles
        /// </summary>
        public IReadOnlyList<Vehicle> Vehicles => _vehicles;
        /// <summary>
        /// Gets the value of the active vehicle count
        /// </summary>
        public int ActiveVehicleCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _vehicles.Count; i++)
                {
                    if (_vehicles[i].Active)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>
        /// Gets or sets the value of the route calculations
        /// </summary>
        public int RouteCalculations { get; private set; }
        /// <summary>
        /// Gets or sets the value of the total trips
        /// </summary>
        public int TotalTrips { get; private set; }
        /// <summary>
        /// Gets or sets the value of the spawned vehicles
        /// </summary>
        public int SpawnedVehicles { get; private set; }
        /// <summary>
        /// Gets the value of the car count
        /// </summary>
        public int CarCount => CountType(VehicleType.Car);
        /// <summary>
        /// Gets the value of the bus count
        /// </summary>
        public int BusCount => CountType(VehicleType.Bus);
        /// <summary>
        /// Gets the value of the truck count
        /// </summary>
        public int TruckCount => CountType(VehicleType.Truck);
        /// <summary>
        /// Gets the value of the emergency count
        /// </summary>
        public int EmergencyCount => CountType(VehicleType.Emergency);
        /// <summary>
        /// Gets or sets the value of the city congestion
        /// </summary>
        public float CityCongestion { get; private set; }
        /// <summary>
        /// Gets or sets the value of the average level
        /// </summary>
        public TrafficLevel AverageLevel { get; private set; } = TrafficLevel.Low;
        /// <summary>
        /// Gets or sets the value of the congested cell count
        /// </summary>
        public int CongestedCellCount { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last spawn game minute
        /// </summary>
        public double LastSpawnGameMinute { get; private set; } = -1;
        /// <summary>
        /// Gets the value of the random state
        /// </summary>
        public int RandomState => (int)_random.State;

        /// <summary>Resets traffic state for a new city or load.</summary>
        public void Reset(int seed)
        {
            _vehicles.Clear();
            _cellLoad.Clear();
            _cellLevel.Clear();
            _random = new CityRandom(seed ^ 0x2F6E2B1);
            _nextId = 1;
            RouteCalculations = 0;
            TotalTrips = 0;
            SpawnedVehicles = 0;
            CityCongestion = 0f;
            AverageLevel = TrafficLevel.Low;
            CongestedCellCount = 0;
            LastSpawnGameMinute = -1;
        }

        /// <summary>
        /// Gets or sets the value of the serialized random state
        /// </summary>
        public uint SerializedRandomState
        {
            get => _random.State;
            set => _random.State = value;
        }

        /// <summary>Restores a serialized vehicle and updates id allocation.</summary>
        public void RestoreVehicle(Vehicle vehicle)
        {
            if (vehicle == null || string.IsNullOrEmpty(vehicle.Type.ToString()))
            {
                return;
            }

            _vehicles.Add(vehicle);
            _nextId = Math.Max(_nextId, vehicle.Id + 1);
            vehicle.RefreshWorldPosition();
        }

        /// <summary>Restores trip/vehicle counters from persistence.</summary>
        public void RestoreCounters(int routeCalculations, int totalTrips, int spawnedVehicles)
        {
            RouteCalculations = Math.Max(0, routeCalculations);
            TotalTrips = Math.Max(0, totalTrips);
            SpawnedVehicles = Math.Max(0, spawnedVehicles);
        }

        /// <summary>Restores RNG state for save round-tripping.</summary>
        public void RestoreRandomState(uint state)
        {
            _random.State = state;
        }

        /// <summary>Gets number of vehicles planned to use a cell.</summary>
        public int GetCellLoad(int x, int y)
        {
            int idx = y * 4096 + x;
            return _cellLoad.TryGetValue(idx, out int load) ? load : 0;
        }

        /// <summary>Gets cached congestion level of a cell.</summary>
        public TrafficLevel GetCongestionLevelAt(int x, int y)
        {
            int idx = y * 4096 + x;
            return _cellLevel.TryGetValue(idx, out TrafficLevel level) ? level : TrafficLevel.Low;
        }

        /// <summary>Gets road capacity for a cell or 0 for non-road.</summary>
        public int GetRoadCapacity(CityMap map, int x, int y)
        {
            CityCell cell = map?.GetCellOrNull(x, y);
            if (cell == null || cell.Road == RoadType.None)
            {
                return 0;
            }

            RoadDefinition def = RoadCatalog.Get(cell.Road);
            return def != null ? def.Capacity : 1;
        }

        /// <summary>Recomputes per-cell route volume and traffic levels from active vehicles.</summary>
        public void RecalculateCongestion(CityMap map)
        {
            _cellLoad.Clear();
            _cellLevel.Clear();
            if (map == null)
            {
                return;
            }

            for (int i = 0; i < _vehicles.Count; i++)
            {
                Vehicle v = _vehicles[i];
                if (!v.Active || v.Path.Count == 0)
                {
                    continue;
                }

                for (int p = v.SegmentIndex; p < v.Path.Count; p++)
                {
                    GridPos cell = v.Path[p];
                    int idx = cell.Y * 4096 + cell.X;
                    _cellLoad[idx] = _cellLoad.TryGetValue(idx, out int load) ? load + 1 : 1;
                }
            }

            float totalRatio = 0f;
            int roadCells = 0;
            int jam = 0;
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    CityCell cell = map.GetCell(x, y);
                    if (cell.Road == RoadType.None)
                    {
                        continue;
                    }

                    RoadDefinition def = RoadCatalog.Get(cell.Road);
                    int capacity = Math.Max(1, def != null ? def.Capacity : 1);
                    int idx = y * 4096 + x;
                    int load = _cellLoad.TryGetValue(idx, out int l) ? l : 0;
                    float ratio = load / (float)capacity;
                    TrafficLevel level;
                    if (ratio > 1.15f) level = TrafficLevel.Jammed;
                    else if (ratio > 0.65f) level = TrafficLevel.High;
                    else if (ratio > 0.25f) level = TrafficLevel.Medium;
                    else level = TrafficLevel.Low;
                    _cellLevel[idx] = level;
                    cell.Traffic = level;
                    if (level == TrafficLevel.High || level == TrafficLevel.Jammed)
                    {
                        CongestedCellCount++;
                    }

                    if (level == TrafficLevel.Jammed)
                    {
                        jam++;
                    }

                    totalRatio += Math.Min(1.5f, ratio);
                    roadCells++;
                }
            }

            CityCongestion = roadCells > 0 ? CityConfig.Clamp(totalRatio / roadCells, 0f, 1f) : 0f;
            if (jam > Math.Max(1, roadCells / 12)) AverageLevel = TrafficLevel.Jammed;
            else if (CityCongestion > 0.6f) AverageLevel = TrafficLevel.High;
            else if (CityCongestion > 0.25f) AverageLevel = TrafficLevel.Medium;
            else AverageLevel = TrafficLevel.Low;
        }

        /// <summary>Gets speed multiplier from a traffic level.</summary>
        public static float SpeedFactorForLevel(TrafficLevel level)
        {
            switch (level)
            {
                case TrafficLevel.Medium: return 0.72f;
                case TrafficLevel.High: return 0.45f;
                case TrafficLevel.Jammed: return 0.16f;
                default: return 1f;
            }
        }

        /// <summary>Spawns a vehicle along a path between two road cells when reachable.</summary>
        public Vehicle SpawnVehicle(CityGame game, VehicleType type, int startX, int startY, int targetX, int targetY)
        {
            if (game == null || game.Map == null || game.Roads == null)
            {
                return null;
            }

            if (_vehicles.Count >= CityConfig.MaxVehicles)
            {
                return null;
            }

            List<GridPos> path = game.Roads.FindRoadPath(startX, startY, targetX, targetY);
            RouteCalculations++;
            if (path.Count < 2)
            {
                return null;
            }

            Vehicle vehicle = new Vehicle
            {
                Id = _nextId++,
                Type = type,
                Path = path,
                SegmentIndex = 0,
                SegmentProgress = 0f,
                Active = true,
                BaseSpeedCells = type == VehicleType.Emergency ? 2.1f : type == VehicleType.Bus ? 1.25f :
                    type == VehicleType.Truck ? 1.05f : 1.6f,
                LaneOffset = LaneOffsetFor(type)
            };
            vehicle.RefreshWorldPosition();
            _vehicles.Add(vehicle);
            SpawnedVehicles++;
            RecalculateCongestion(game.Map);
            game.QueueSound("vehicle");
            return vehicle;
        }

        /// <summary>Dispatches an emergency vehicle toward a building's nearest road.</summary>
        public Vehicle DispatchEmergency(CityGame game, int targetX, int targetY, int targetW, int targetH)
        {
            if (game == null || game.Map == null)
            {
                return null;
            }

            GridPos targetRoad = game.Roads.FindNearestRoadCell(targetX, targetY, targetW, targetH, 6);
            if (!targetRoad.IsValid)
            {
                return null;
            }

            List<GridPos> roads = CollectRoadCells(game.Map);
            for (int attempt = 0; attempt < 24 && roads.Count > 0; attempt++)
            {
                GridPos start = roads[_random.Range(0, roads.Count)];
                if (IsoMath.Manhattan(start.X, start.Y, targetRoad.X, targetRoad.Y) < 3)
                {
                    continue;
                }

                Vehicle vehicle = SpawnVehicle(game, VehicleType.Emergency, start.X, start.Y, targetRoad.X, targetRoad.Y);
                if (vehicle != null)
                {
                    return vehicle;
                }
            }

            return null;
        }

        /// <summary>Advances active vehicles along their cached paths.</summary>
        public void UpdateContinuous(CityGame game, float simSeconds)
        {
            if (game == null || game.Map == null || simSeconds <= 0f)
            {
                return;
            }

            float weatherFactor = game.Weather != null ? game.Weather.TrafficFactor : 1f;
            bool night = game.Time != null && game.Time.IsNightActivity;
            for (int i = _vehicles.Count - 1; i >= 0; i--)
            {
                Vehicle v = _vehicles[i];
                if (!v.Active)
                {
                    _vehicles.RemoveAt(i);
                    continue;
                }

                if (v.Path.Count < 2 || v.SegmentIndex >= v.Path.Count - 1)
                {
                    v.Active = false;
                    TotalTrips++;
                    _vehicles.RemoveAt(i);
                    continue;
                }

                GridPos cell = v.Path[v.SegmentIndex];
                CityCell mapCell = game.Map.GetCellOrNull(cell.X, cell.Y);
                RoadDefinition def = mapCell != null ? RoadCatalog.Get(mapCell.Road) : null;
                TrafficLevel level = GetCongestionLevelAt(cell.X, cell.Y);
                float speed = v.BaseSpeedCells * (def != null ? def.SpeedFactor : 1f) * SpeedFactorForLevel(level) *
                              weatherFactor * (night && v.Type != VehicleType.Emergency ? 0.78f : 1f);
                if (v.Type == VehicleType.Emergency)
                {
                    speed *= 1.15f;
                }

                v.CurrentSpeedCells = speed;
                v.SegmentProgress += speed * simSeconds;
                while (v.SegmentProgress >= 1f && v.SegmentIndex < v.Path.Count - 1)
                {
                    v.SegmentProgress -= 1f;
                    v.SegmentIndex++;
                }

                if (v.SegmentIndex >= v.Path.Count - 1)
                {
                    v.Active = false;
                    TotalTrips++;
                    _vehicles.RemoveAt(i);
                    continue;
                }

                v.RefreshWorldPosition();
            }
        }

        /// <summary>Periodic traffic pass: updates congestion and spawns vehicles matching city activity.</summary>
        public void UpdateInterval(CityGame game)
        {
            if (game == null || game.Map == null || game.Roads == null)
            {
                return;
            }

            RecalculateCongestion(game.Map);
            LastSpawnGameMinute = game.Time.TotalMinutes;
            List<GridPos> roads = CollectRoadCells(game.Map);
            if (roads.Count < 2)
            {
                return;
            }

            int population = game.Population != null ? game.Population.Population : 0;
            int industrialJobs = 0;
            int commercialJobs = 0;
            bool busStation = false;
            bool truckIndustry = false;
            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (!b.IsOperational)
                {
                    continue;
                }

                if (b.Definition.Category == BuildingCategory.Commercial) commercialJobs += (int)b.JobCapacity;
                if (b.Definition.Category == BuildingCategory.Industrial)
                {
                    industrialJobs += (int)b.JobCapacity;
                    if (b.Definition.GoodsProduction > 0) truckIndustry = true;
                }

                if (string.Equals(b.DefinitionId, "BUS_STATION", StringComparison.OrdinalIgnoreCase))
                {
                    busStation = true;
                }
            }

            bool night = game.Time != null && game.Time.IsNightActivity;
            int desired = population / 12 + (commercialJobs + industrialJobs) / 50;
            if (night) desired = desired * 55 / 100;
            desired = CityConfig.ClampInt(desired, 0, CityConfig.MaxVehicles - 4);
            if (game.Events != null && game.Events.IsActive(CityEventKind.TrafficAccident))
            {
                desired = Math.Max(desired, Math.Min(CityConfig.MaxVehicles - 2, roads.Count));
            }

            int active = ActiveVehicleCount;
            int spawnBudget = Math.Min(2, Math.Max(0, desired - active));
            if (spawnBudget == 0 && game.Events != null && game.Events.IsActive(CityEventKind.TrafficAccident) &&
                active < 8)
            {
                spawnBudget = 1;
            }

            for (int s = 0; s < spawnBudget; s++)
            {
                VehicleType type = VehicleType.Car;
                float roll = _random.NextFloat();
                if (busStation && roll < 0.2f) type = VehicleType.Bus;
                else if (truckIndustry && roll < 0.38f) type = VehicleType.Truck;
                else if (game.Fire != null && game.Fire.BurningCount > 0 && EmergencyCount < 2) type = VehicleType.Emergency;
                SpawnRandomTrip(game, roads, type);
            }

            // Always keep an occasional bus/truck visually present when the supporting building exists.
            if (busStation && BusCount == 0 && _vehicles.Count < CityConfig.MaxVehicles)
            {
                SpawnRandomTrip(game, roads, VehicleType.Bus);
            }

            if (truckIndustry && TruckCount == 0 && _vehicles.Count < CityConfig.MaxVehicles)
            {
                SpawnRandomTrip(game, roads, VehicleType.Truck);
            }
        }

        /// <summary>
        /// Spawns the random trip using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="roads">The roads</param>
        /// <param name="type">The type</param>
        private void SpawnRandomTrip(CityGame game, List<GridPos> roads, VehicleType type)
        {
            if (roads.Count < 2 || _vehicles.Count >= CityConfig.MaxVehicles)
            {
                return;
            }

            for (int attempt = 0; attempt < 8; attempt++)
            {
                GridPos start = roads[_random.Range(0, roads.Count)];
                GridPos end = roads[_random.Range(0, roads.Count)];
                if (IsoMath.Manhattan(start.X, start.Y, end.X, end.Y) < 3)
                {
                    continue;
                }

                if (SpawnVehicle(game, type, start.X, start.Y, end.X, end.Y) != null)
                {
                    return;
                }
            }
        }

        /// <summary>
        /// Collects the road cells using the specified map
        /// </summary>
        /// <param name="map">The map</param>
        /// <returns>The roads</returns>
        private List<GridPos> CollectRoadCells(CityMap map)
        {
            List<GridPos> roads = new List<GridPos>();
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    if (map.GetCell(x, y).Road != RoadType.None)
                    {
                        roads.Add(new GridPos(x, y));
                    }
                }
            }

            return roads;
        }

        /// <summary>
        /// Counts the type using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The count</returns>
        private int CountType(VehicleType type)
        {
            int count = 0;
            for (int i = 0; i < _vehicles.Count; i++)
            {
                if (_vehicles[i].Active && _vehicles[i].Type == type)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// Lanes the offset for using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The vector</returns>
        private static Vector2F LaneOffsetFor(VehicleType type)
        {
            switch (type)
            {
                case VehicleType.Bus: return new Vector2F(0f, -1.5f);
                case VehicleType.Truck: return new Vector2F(1f, 1f);
                case VehicleType.Emergency: return new Vector2F(-1f, -1f);
                default: return Vec.Zero;
            }
        }
    }
}
