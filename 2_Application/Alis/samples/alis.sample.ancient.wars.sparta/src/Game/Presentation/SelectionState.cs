//  --------------------------------------------------------------------------
//  File:SelectionState.cs
//  Alis Sample RTS - current selection (own units or one inspected entity)
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Presentation
{
    /// <summary>
    ///     Holds the current selection: a list of unit ids and/or one building id. Enemy entities
    ///     can be selected for inspection but never issue orders.
    /// </summary>
    public sealed class SelectionState
    {
        /// <summary>Selected unit ids (own or enemy for inspection).</summary>
        public List<int> UnitIds { get; } = new List<int>();

        /// <summary>Selected building id, or -1.</summary>
        public int BuildingId { get; private set; } = -1;

        /// <summary>True when nothing is selected.</summary>
        public bool IsEmpty => UnitIds.Count == 0 && BuildingId < 0;

        /// <summary>Clears the selection.</summary>
        public void Clear()
        {
            UnitIds.Clear();
            BuildingId = -1;
        }

        /// <summary>Selects a single building (clears any unit selection).</summary>
        /// <param name="buildingId">Building entity id.</param>
        public void SelectBuilding(int buildingId)
        {
            UnitIds.Clear();
            BuildingId = buildingId;
        }

        /// <summary>Replaces or extends the unit selection.</summary>
        /// <param name="unitIds">Unit ids to select.</param>
        /// <param name="additive">True to add to the current selection.</param>
        public void SetUnits(IEnumerable<int> unitIds, bool additive)
        {
            if (!additive)
            {
                UnitIds.Clear();
            }

            BuildingId = -1;
            foreach (int id in unitIds)
            {
                if (!UnitIds.Contains(id))
                {
                    UnitIds.Add(id);
                }
            }
        }

        /// <summary>Adds a unit to the selection or removes it when it was already selected (Shift+click).</summary>
        /// <param name="unitId">Unit id to toggle.</param>
        public void ToggleUnit(int unitId)
        {
            BuildingId = -1;
            if (!UnitIds.Remove(unitId))
            {
                UnitIds.Add(unitId);
            }
        }

        /// <summary>Removes every id of dead or missing units and deselects destroyed buildings.</summary>
        /// <param name="world">Current simulation world.</param>
        /// <param name="humanPlayerId">Owner of the human player.</param>
        public void Prune(SimWorld world, int humanPlayerId)
        {
            for (int i = UnitIds.Count - 1; i >= 0; i--)
            {
                if (!world.TryGetUnit(UnitIds[i], out Unit unit) || unit.GarrisonBuildingId >= 0)
                {
                    UnitIds.RemoveAt(i);
                }
            }

            if (BuildingId >= 0 && !world.TryGetBuilding(BuildingId, out _))
            {
                BuildingId = -1;
            }
        }

        /// <summary>Selected units owned by the given player.</summary>
        /// <param name="world">Simulation world.</param>
        /// <param name="playerId">Owner filter.</param>
        /// <returns>Owned alive units in selection order.</returns>
        public List<Unit> OwnUnits(SimWorld world, int playerId)
        {
            List<Unit> result = new List<Unit>();
            foreach (int id in UnitIds)
            {
                if (world.TryGetUnit(id, out Unit unit) && unit.OwnerId == playerId && unit.GarrisonBuildingId < 0)
                {
                    result.Add(unit);
                }
            }

            return result;
        }

        /// <summary>Selected units owned by the given player as an id array for commands.</summary>
        /// <param name="world">Simulation world.</param>
        /// <param name="playerId">Owner filter.</param>
        /// <param name="workersOnly">Restrict to workers.</param>
        /// <param name="militaryOnly">Restrict to combat units.</param>
        /// <returns>Owned unit ids.</returns>
        public int[] OwnUnitIds(SimWorld world, int playerId, bool workersOnly = false, bool militaryOnly = false)
        {
            List<int> ids = new List<int>();
            foreach (Unit unit in OwnUnits(world, playerId))
            {
                if (workersOnly && !unit.Def.IsWorker) continue;
                if (militaryOnly && !unit.Def.IsMilitary) continue;
                ids.Add(unit.Id);
            }

            return ids.ToArray();
        }

        /// <summary>Returns the selected owned building, or null.</summary>
        /// <param name="world">Simulation world.</param>
        /// <param name="playerId">Owner filter.</param>
        public Building OwnBuilding(SimWorld world, int playerId)
        {
            if (BuildingId >= 0 && world.TryGetBuilding(BuildingId, out Building building) && building.OwnerId == playerId)
            {
                return building;
            }

            return null;
        }
    }
}
