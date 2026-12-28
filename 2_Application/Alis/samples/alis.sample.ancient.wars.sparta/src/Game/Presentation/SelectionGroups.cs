//  --------------------------------------------------------------------------
//  File:SelectionGroups.cs
//  Alis Sample RTS - control groups 1-9 for quick unit selection
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Presentation
{
    /// <summary>
    ///     Stores up to nine control groups of unit ids. Groups only keep ids; selecting a group
    ///     resolves them against the live simulation so dead or captured units are ignored.
    /// </summary>
    public sealed class SelectionGroups
    {
        /// <summary>Maximum control group digit.</summary>
        public const int MaxGroup = 9;

        /// <summary>
        /// The max group
        /// </summary>
        private readonly List<int>[] _groups = new List<int>[MaxGroup + 1];

        /// <summary>Creates empty control groups.</summary>
        public SelectionGroups()
        {
            Clear();
        }

        /// <summary>Clears every control group.</summary>
        public void Clear()
        {
            for (int i = 0; i <= MaxGroup; i++)
            {
                _groups[i] = new List<int>();
            }
        }

        /// <summary>Assigns the given unit ids to a group; duplicate ids are ignored.</summary>
        /// <param name="digit">Group digit (1-9).</param>
        /// <param name="unitIds">Unit ids to remember.</param>
        public void Assign(int digit, IEnumerable<int> unitIds)
        {
            if (digit < 1 || digit > MaxGroup)
            {
                return;
            }

            List<int> group = new List<int>();
            if (unitIds != null)
            {
                foreach (int id in unitIds)
                {
                    if (!group.Contains(id))
                    {
                        group.Add(id);
                    }
                }
            }

            _groups[digit] = group;
        }

        /// <summary>Returns a copy of the stored ids of a group.</summary>
        /// <param name="digit">Group digit (1-9).</param>
        /// <returns>Stored ids (may include units that later died).</returns>
        public List<int> Get(int digit)
        {
            if (digit < 1 || digit > MaxGroup)
            {
                return new List<int>();
            }

            return new List<int>(_groups[digit]);
        }

        /// <summary>Counts the alive units owned by the player that belong to a group.</summary>
        /// <param name="world">Simulation world.</param>
        /// <param name="playerId">Owner player id.</param>
        /// <param name="digit">Group digit (1-9).</param>
        /// <returns>Number of alive owned units in the group.</returns>
        public int CountFor(SimWorld world, int playerId, int digit)
        {
            List<int> alive = Resolve(world, playerId, digit);
            return alive.Count;
        }

        /// <summary>Selects the alive owned units of a group, optionally adding to the current selection.</summary>
        /// <param name="selection">Selection state to modify.</param>
        /// <param name="world">Simulation world.</param>
        /// <param name="playerId">Owner player id.</param>
        /// <param name="digit">Group digit (1-9).</param>
        /// <param name="additive">True to keep the current selection.</param>
        /// <returns>Number of selected units.</returns>
        public int Select(SelectionState selection, SimWorld world, int playerId, int digit, bool additive)
        {
            List<int> alive = Resolve(world, playerId, digit);
            if (alive.Count == 0)
            {
                if (!additive)
                {
                    selection.Clear();
                }

                return 0;
            }

            selection.SetUnits(alive, additive);
            return alive.Count;
        }

        /// <summary>Removes dead, missing or enemy units from every group.</summary>
        /// <param name="world">Simulation world.</param>
        /// <param name="playerId">Owner player id.</param>
        public void Prune(SimWorld world, int playerId)
        {
            for (int digit = 1; digit <= MaxGroup; digit++)
            {
                List<int> group = _groups[digit];
                for (int i = group.Count - 1; i >= 0; i--)
                {
                    if (!world.TryGetUnit(group[i], out Unit unit) || unit.OwnerId != playerId)
                    {
                        group.RemoveAt(i);
                    }
                }
            }
        }

        /// <summary>
        /// Resolves the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="playerId">The player id</param>
        /// <param name="digit">The digit</param>
        /// <returns>The alive</returns>
        private List<int> Resolve(SimWorld world, int playerId, int digit)
        {
            List<int> alive = new List<int>();
            if (digit < 1 || digit > MaxGroup)
            {
                return alive;
            }

            foreach (int id in _groups[digit])
            {
                if (world.TryGetUnit(id, out Unit unit) && unit.OwnerId == playerId && !alive.Contains(id))
                {
                    alive.Add(id);
                }
            }

            return alive;
        }
    }
}
