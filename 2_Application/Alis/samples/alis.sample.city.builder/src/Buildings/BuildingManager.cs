// --------------------------------------------------------------------------
//  File: BuildingManager.cs
//  Alis: METROPOLIS - CITY ARCHITECT - building registry and lifecycle
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Owns dynamic building instances, occupancy lookup and demolition cleanup.</summary>
    public sealed class BuildingManager
    {
        /// <summary>
        /// The building
        /// </summary>
        private readonly List<Building> _buildings = new List<Building>();
        /// <summary>
        /// The building
        /// </summary>
        private readonly Dictionary<int, Building> _byId = new Dictionary<int, Building>();
        /// <summary>
        /// The map
        /// </summary>
        private readonly CityMap _map;
        /// <summary>
        /// The next id
        /// </summary>
        private int _nextId = 1;

        /// <summary>Initializes the manager over a map.</summary>
        public BuildingManager(CityMap map)
        {
            _map = map ?? throw new ArgumentNullException(nameof(map));
        }

        /// <summary>Gets all buildings in creation order.</summary>
        public IReadOnlyList<Building> Buildings => _buildings;

        /// <summary>Gets building count.</summary>
        public int Count => _buildings.Count;

        /// <summary>Gets next id, used with restore.</summary>
        public int NextId => _nextId;

        /// <summary>Creates a building instance and occupies its footprint. Does not charge money.</summary>
        public Building Add(BuildingDefinition definition, int originX, int originY, int id = 0)
        {
            if (definition == null)
            {
                return null;
            }

            int assignedId = id > 0 ? id : _nextId++;
            if (id >= _nextId)
            {
                _nextId = id + 1;
            }

            Building building = new Building(assignedId, definition, originX, originY);
            for (int y = originY; y < originY + definition.Height; y++)
            {
                for (int x = originX; x < originX + definition.Width; x++)
                {
                    CityCell cell = _map.GetCellOrNull(x, y);
                    if (cell == null)
                    {
                        continue;
                    }

                    cell.Occupied = true;
                    cell.BuildingId = assignedId;
                    if (cell.Terrain == TerrainType.Forest)
                    {
                        cell.Terrain = TerrainType.Grass;
                    }

                    if (cell.Terrain != TerrainType.Sidewalk)
                    {
                        cell.BuildCost = definition.Cost / (float)(definition.Width * definition.Height);
                    }
                }
            }

            _buildings.Add(building);
            _byId[assignedId] = building;
            return building;
        }

        /// <summary>Gets a building by id or null.</summary>
        public Building Get(int id)
        {
            return _byId.TryGetValue(id, out Building building) ? building : null;
        }

        /// <summary>Gets building occupying a cell or null.</summary>
        public Building GetAt(int x, int y)
        {
            CityCell cell = _map.GetCellOrNull(x, y);
            if (cell == null || cell.BuildingId <= 0)
            {
                return null;
            }

            return Get(cell.BuildingId);
        }

        /// <summary>Removes a building and frees its cells. Returns true when removed.</summary>
        public bool Remove(int id)
        {
            Building building = Get(id);
            if (building == null)
            {
                return false;
            }

            for (int y = building.OriginY; y < building.OriginY + building.Height; y++)
            {
                for (int x = building.OriginX; x < building.OriginX + building.Width; x++)
                {
                    CityCell cell = _map.GetCellOrNull(x, y);
                    if (cell == null || cell.BuildingId != building.Id)
                    {
                        continue;
                    }

                    cell.Occupied = false;
                    cell.BuildingId = 0;
                    cell.BuildCost = 0f;
                    cell.PowerState = PowerState.Unpowered;
                    cell.WaterState = WaterState.Disconnected;
                }
            }

            _buildings.Remove(building);
            _byId.Remove(id);
            return true;
        }

        /// <summary>Clears all buildings and resets ids.</summary>
        public void Clear()
        {
            _buildings.Clear();
            _byId.Clear();
            _nextId = 1;
        }

        /// <summary>Restores id counter after loading a save.</summary>
        public void EnsureNextId(int nextId)
        {
            _nextId = Math.Max(_nextId, nextId);
        }

        /// <summary>Counts buildings of a category that are operational.</summary>
        public int CountOperational(BuildingCategory category)
        {
            int count = 0;
            for (int i = 0; i < _buildings.Count; i++)
            {
                if (_buildings[i].Definition.Category == category && _buildings[i].IsOperational)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>Finds first operational building by definition id.</summary>
        public Building FindFirstOperational(string definitionId)
        {
            for (int i = 0; i < _buildings.Count; i++)
            {
                Building building = _buildings[i];
                if (string.Equals(building.DefinitionId, definitionId, StringComparison.OrdinalIgnoreCase) &&
                    building.IsOperational)
                {
                    return building;
                }
            }

            return null;
        }
    }
}
