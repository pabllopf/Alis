// --------------------------------------------------------------------------
//  File: ElectricitySystem.cs
//  Alis: METROPOLIS - CITY ARCHITECT - electrical generation, grid and distribution
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Power grid node data used for overlays and tests.</summary>
    public sealed class PowerNode
    {
        /// <summary>
        /// Gets or sets the value of the building
        /// </summary>
        public Building Building { get; set; }
        /// <summary>
        /// Gets or sets the value of the position
        /// </summary>
        public Vector2F Position { get; set; }
        /// <summary>
        /// Gets or sets the value of the component id
        /// </summary>
        public int ComponentId { get; set; }
        /// <summary>
        /// Gets or sets the value of the generation
        /// </summary>
        public float Generation { get; set; }
        /// <summary>
        /// Gets or sets the value of the energized
        /// </summary>
        public bool Energized { get; set; }
    }

    /// <summary>Visual connection between two linked power nodes.</summary>
    public sealed class PowerLink
    {
        /// <summary>
        /// Gets or sets the value of the a
        /// </summary>
        public PowerNode A { get; set; }
        /// <summary>
        /// Gets or sets the value of the b
        /// </summary>
        public PowerNode B { get; set; }
        /// <summary>
        /// Gets the value of the from
        /// </summary>
        public Vector2F From => A.Position;
        /// <summary>
        /// Gets the value of the to
        /// </summary>
        public Vector2F To => B.Position;
        /// <summary>
        /// Gets the value of the energized
        /// </summary>
        public bool Energized => A.Energized && B.Energized;
    }

    /// <summary>
    ///     Computes power generation (coal/solar/wind with weather/daylight/work-state modifiers),
    ///     connects generators and substations into components, distributes power by service range
    ///     and assigns POWERED/UNPOWERED/OVERLOADED/INACTIVE states to every building.
    /// </summary>
    public sealed class ElectricitySystem
    {
        /// <summary>
        /// The power node
        /// </summary>
        private readonly List<PowerNode> _nodes = new List<PowerNode>();
        /// <summary>
        /// The power link
        /// </summary>
        private readonly List<PowerLink> _links = new List<PowerLink>();
        /// <summary>
        /// The dictionary
        /// </summary>
        private readonly Dictionary<int, float> _componentGeneration = new Dictionary<int, float>();
        /// <summary>
        /// The dictionary
        /// </summary>
        private readonly Dictionary<int, float> _componentDemand = new Dictionary<int, float>();
        /// <summary>
        /// The last update game minute
        /// </summary>
        private int _lastUpdateGameMinute = -1;

        /// <summary>Gets current power nodes (generators and substations).</summary>
        public IReadOnlyList<PowerNode> Nodes => _nodes;

        /// <summary>Gets visual links between nodes.</summary>
        public IReadOnlyList<PowerLink> Links => _links;

        /// <summary>Gets total actual production in MW.</summary>
        public float TotalProduction { get; private set; }

        /// <summary>Gets nominal operational demand in MW.</summary>
        public float TotalDemand { get; private set; }

        /// <summary>Gets served consumption after overload ratio.</summary>
        public float TotalConsumption { get; private set; }

        /// <summary>Gets whether any network component is overloaded.</summary>
        public bool IsOverloaded { get; private set; }

        /// <summary>Gets count of operational buildings currently powered.</summary>
        public int PoweredBuildingCount { get; private set; }

        /// <summary>Gets count of operational buildings lacking power.</summary>
        public int UnpoweredBuildingCount { get; private set; }

        /// <summary>Gets count of buildings supplied by the grid regardless of generation.</summary>
        public int ConnectedBuildingCount { get; private set; }

        /// <summary>Gets last update total minutes marker.</summary>
        public double LastUpdateMinute { get; private set; } = -1;

        /// <summary>Clears network data on new city/load.</summary>
        public void Reset()
        {
            _nodes.Clear();
            _links.Clear();
            _componentGeneration.Clear();
            _componentDemand.Clear();
            TotalProduction = 0f;
            TotalDemand = 0f;
            TotalConsumption = 0f;
            IsOverloaded = false;
            PoweredBuildingCount = 0;
            UnpoweredBuildingCount = 0;
            ConnectedBuildingCount = 0;
            _lastUpdateGameMinute = -1;
            LastUpdateMinute = -1;
        }

        /// <summary>Recomputes the complete electrical network and building states.</summary>
        public void Update(CityGame game)
        {
            if (game == null || game.Buildings == null || game.Map == null)
            {
                return;
            }

            _nodes.Clear();
            _links.Clear();
            _componentGeneration.Clear();
            _componentDemand.Clear();
            TotalProduction = 0f;
            TotalDemand = 0f;
            TotalConsumption = 0f;
            IsOverloaded = false;
            PoweredBuildingCount = 0;
            UnpoweredBuildingCount = 0;
            ConnectedBuildingCount = 0;
            LastUpdateMinute = game.Time.TotalMinutes;

            bool blackout = game.Events != null && game.Events.IsActive(CityEventKind.Blackout);
            float daylight = game.DayNight != null ? game.DayNight.Daylight : 1f;
            float solarWeather = game.Weather != null ? game.Weather.SolarFactor : 1f;
            float windWeather = game.Weather != null ? game.Weather.WindFactor : 1f;
            float stormFactor = game.Weather != null && game.Weather.Current == WeatherType.Storm ? 0.85f : 1f;

            // Collect and calculate node generation.
            for (int i = 0; i < game.Buildings.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (!b.IsOperational || (!b.Definition.IsPowerGenerator && !b.Definition.IsPowerNode))
                {
                    continue;
                }

                float generation = 0f;
                if (b.Definition.IsPowerGenerator)
                {
                    if (blackout)
                    {
                        generation = 0f;
                    }
                    else
                    {
                        float stateMultiplier = b.State == BuildingState.Normal && b.Enabled ? 1f : 0f;
                        float roadFactor = b.Definition.RequiresRoad && !b.HasRoadAccess ? 0.4f : 1f;
                        if (string.Equals(b.DefinitionId, "SOLAR_PLANT", StringComparison.OrdinalIgnoreCase))
                        {
                            generation = b.Definition.PowerOutput * b.LevelMultiplier * stateMultiplier * roadFactor *
                                         daylight * solarWeather;
                        }
                        else if (string.Equals(b.DefinitionId, "WIND_TURBINE", StringComparison.OrdinalIgnoreCase))
                        {
                            generation = b.Definition.PowerOutput * b.LevelMultiplier * stateMultiplier * roadFactor *
                                         windWeather * stormFactor;
                        }
                        else
                        {
                            generation = b.Definition.PowerOutput * b.LevelMultiplier * stateMultiplier * roadFactor;
                        }
                    }
                }

                PowerNode node = new PowerNode
                {
                    Building = b,
                    Position = b.CenterWorld,
                    Generation = Math.Max(0f, generation),
                    Energized = false
                };
                _nodes.Add(node);
                TotalProduction += node.Generation;
            }

            // Connect nodes within link range and build adjacency lists.
            int nodeCount = _nodes.Count;
            List<int>[] adjacency = new List<int>[nodeCount];
            for (int i = 0; i < nodeCount; i++)
            {
                adjacency[i] = new List<int>();
            }

            for (int i = 0; i < nodeCount; i++)
            {
                Building a = _nodes[i].Building;
                for (int j = i + 1; j < nodeCount; j++)
                {
                    Building b = _nodes[j].Building;
                    int gap = IsoMath.FootprintGap(a.OriginX, a.OriginY, a.Width, a.Height, b.OriginX, b.OriginY,
                        b.Width, b.Height);
                    if (gap <= CityConfig.PowerNodeLinkCells)
                    {
                        adjacency[i].Add(j);
                        adjacency[j].Add(i);
                        _links.Add(new PowerLink { A = _nodes[i], B = _nodes[j] });
                    }
                }
            }

            // Find connected components.
            bool[] visited = new bool[nodeCount];
            int componentId = 0;
            List<int> component = new List<int>();
            for (int i = 0; i < nodeCount; i++)
            {
                if (visited[i])
                {
                    continue;
                }

                component.Clear();
                Queue<int> queue = new Queue<int>();
                queue.Enqueue(i);
                visited[i] = true;
                float componentGeneration = 0f;
                while (queue.Count > 0)
                {
                    int current = queue.Dequeue();
                    component.Add(current);
                    _nodes[current].ComponentId = componentId;
                    componentGeneration += _nodes[current].Generation;
                    for (int n = 0; n < adjacency[current].Count; n++)
                    {
                        int next = adjacency[current][n];
                        if (!visited[next])
                        {
                            visited[next] = true;
                            queue.Enqueue(next);
                        }
                    }
                }

                _componentGeneration[componentId] = componentGeneration;
                _componentDemand[componentId] = 0f;
                bool energized = componentGeneration > 0.001f;
                for (int c = 0; c < component.Count; c++)
                {
                    _nodes[component[c]].Energized = energized;
                }

                componentId++;
            }

            // Reset states and assign consumers to nearest powered node.
            for (int i = 0; i < game.Buildings.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                b.PowerSupplyRatio = 0f;
                b.HasPowerCoverage = false;
                if (!b.IsOperational)
                {
                    b.PowerState = PowerState.Inactive;
                    b.RecalculateOperationalEfficiency();
                    continue;
                }

                if (b.Definition.RequiresPower)
                {
                    TotalDemand += b.Definition.PowerConsumption * BuildingDefinition.LevelMultiplier(b.Level);
                }

                float nominalConsumption = b.Definition.PowerConsumption * BuildingDefinition.LevelMultiplier(b.Level);

                int bestNode = -1;
                bool bestEnergized = false;
                int bestGap = int.MaxValue;
                for (int n = 0; n < nodeCount; n++)
                {
                    PowerNode node = _nodes[n];
                    int gap = IsoMath.FootprintGap(b.OriginX, b.OriginY, b.Width, b.Height, node.Building.OriginX,
                        node.Building.OriginY, node.Building.Width, node.Building.Height);
                    if (gap > CityConfig.PowerServiceRange)
                    {
                        continue;
                    }

                    bool better = bestNode < 0 || (node.Energized && !bestEnergized) ||
                                  (node.Energized == bestEnergized && gap < bestGap);
                    if (better)
                    {
                        bestNode = n;
                        bestGap = gap;
                        bestEnergized = node.Energized;
                    }
                }

                if (bestNode >= 0)
                {
                    b.HasPowerCoverage = true;
                    ConnectedBuildingCount++;
                    _componentDemand[_nodes[bestNode].ComponentId] += nominalConsumption;
                }

                if (b.Definition.IsPowerGenerator)
                {
                    float gen = _nodes.Count > 0 ? FindNodeGeneration(b) : 0f;
                    b.PowerState = gen > 0.001f ? PowerState.Powered : PowerState.Unpowered;
                    b.PowerSupplyRatio = gen > 0.001f ? 1f : 0f;
                }
                else if (!b.Definition.RequiresPower)
                {
                    // Buildings that do not require grid power still report inactive/unpowered only when they are nodes.
                    if (b.Definition.IsPowerNode)
                    {
                        b.PowerState = bestNode >= 0 && bestEnergized ? PowerState.Powered : PowerState.Unpowered;
                        b.PowerSupplyRatio = bestNode >= 0 && bestEnergized ? 1f : 0f;
                    }
                }
            }

            // Determine overloaded components.
            bool anyOverload = false;
            foreach (KeyValuePair<int, float> pair in _componentDemand)
            {
                float gen = _componentGeneration.TryGetValue(pair.Key, out float g) ? g : 0f;
                if (pair.Value > gen + 0.001f && pair.Value > 0f)
                {
                    anyOverload = true;
                }
            }

            IsOverloaded = anyOverload;

            // Final states for buildings.
            for (int i = 0; i < game.Buildings.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (!b.IsOperational)
                {
                    b.PowerState = PowerState.Inactive;
                    b.PowerSupplyRatio = 0f;
                    b.RecalculateOperationalEfficiency();
                    continue;
                }

                if (b.Definition.IsPowerGenerator)
                {
                    // already assigned above
                }
                else if (!b.Definition.RequiresPower)
                {
                    if (b.Definition.IsPowerNode)
                    {
                        // already assigned above
                    }
                    else
                    {
                        b.PowerState = b.PowerState == PowerState.Inactive ? PowerState.Inactive : PowerState.Powered;
                    }
                }
                else
                {
                    int assignedNode = FindAssignedNode(b);
                    if (assignedNode < 0)
                    {
                        b.PowerState = PowerState.Unpowered;
                        b.PowerSupplyRatio = 0f;
                    }
                    else
                    {
                        PowerNode node = _nodes[assignedNode];
                        int cid = node.ComponentId;
                        float gen = _componentGeneration.TryGetValue(cid, out float g) ? g : 0f;
                        float demand = _componentDemand.TryGetValue(cid, out float d) ? d : 0f;
                        if (!node.Energized || gen <= 0.001f)
                        {
                            b.PowerState = PowerState.Unpowered;
                            b.PowerSupplyRatio = 0f;
                        }
                        else if (demand > gen + 0.001f && demand > 0f)
                        {
                            b.PowerState = PowerState.Overloaded;
                            b.PowerSupplyRatio = CityConfig.Clamp(gen / demand, 0f, 1f);
                            b.RecalculateOperationalEfficiency();
                        }
                        else
                        {
                            b.PowerState = PowerState.Powered;
                            b.PowerSupplyRatio = 1f;
                        }
                    }
                }

                // Re-evaluate nodes and donations after efficiency adjustment for generators/non-power users.
                if (b.Definition.IsPowerGenerator && b.State == BuildingState.Normal && b.Enabled && !blackout)
                {
                    b.PowerState = b.PowerState == PowerState.Unpowered ? PowerState.Unpowered : PowerState.Powered;
                }

                b.RecalculateOperationalEfficiency();
                if (b.PowerState == PowerState.Powered)
                {
                    PoweredBuildingCount++;
                }
                else if (b.PowerState == PowerState.Unpowered || b.PowerState == PowerState.Overloaded)
                {
                    if (b.PowerState == PowerState.Unpowered) UnpoweredBuildingCount++;
                }
            }

            // Served consumption and cached map overlay states.
            float consumption = 0f;
            for (int i = 0; i < game.Buildings.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (b.IsOperational && b.Definition.RequiresPower)
                {
                    float ratio = b.PowerState == PowerState.Powered ? 1f :
                        b.PowerState == PowerState.Overloaded ? b.PowerSupplyRatio : 0f;
                    consumption += b.Definition.PowerConsumption * BuildingDefinition.LevelMultiplier(b.Level) * ratio;
                }
            }

            TotalConsumption = consumption;
            for (int y = 0; y < game.Map.Height; y++)
            {
                for (int x = 0; x < game.Map.Width; x++)
                {
                    CityCell cell = game.Map.GetCell(x, y);
                    Building b = cell.BuildingId > 0 ? game.Buildings.Get(cell.BuildingId) : null;
                    cell.PowerState = b != null ? b.PowerState : PowerState.Unpowered;
                }
            }

            _lastUpdateGameMinute = (int)game.Time.TotalMinutes;
        }

        /// <summary>Returns whether a footprint would be within range of a currently energized power node.</summary>
        public bool CanServiceFootprint(int originX, int originY, int width, int height)
        {
            for (int i = 0; i < _nodes.Count; i++)
            {
                PowerNode node = _nodes[i];
                if (!node.Energized)
                {
                    continue;
                }

                Building b = node.Building;
                int gap = IsoMath.FootprintGap(originX, originY, width, height, b.OriginX, b.OriginY, b.Width, b.Height);
                if (gap <= CityConfig.PowerServiceRange)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Gets total demand for a component id.</summary>
        public float GetComponentDemand(int componentId)
        {
            return _componentDemand.TryGetValue(componentId, out float value) ? value : 0f;
        }

        /// <summary>Gets total production for a component id.</summary>
        public float GetComponentGeneration(int componentId)
        {
            return _componentGeneration.TryGetValue(componentId, out float value) ? value : 0f;
        }

        /// <summary>
        /// Finds the node generation using the specified building
        /// </summary>
        /// <param name="building">The building</param>
        /// <returns>The float</returns>
        private float FindNodeGeneration(Building building)
        {
            for (int i = 0; i < _nodes.Count; i++)
            {
                if (_nodes[i].Building == building)
                {
                    return _nodes[i].Generation;
                }
            }

            return 0f;
        }

        /// <summary>
        /// Finds the assigned node using the specified building
        /// </summary>
        /// <param name="building">The building</param>
        /// <returns>The best</returns>
        private int FindAssignedNode(Building building)
        {
            int best = -1;
            bool bestEnergized = false;
            int bestGap = int.MaxValue;
            for (int i = 0; i < _nodes.Count; i++)
            {
                PowerNode node = _nodes[i];
                int gap = IsoMath.FootprintGap(building.OriginX, building.OriginY, building.Width, building.Height,
                    node.Building.OriginX, node.Building.OriginY, node.Building.Width, node.Building.Height);
                if (gap > CityConfig.PowerServiceRange)
                {
                    continue;
                }

                bool better = best < 0 || (node.Energized && !bestEnergized) ||
                              (node.Energized == bestEnergized && gap < bestGap);
                if (better)
                {
                    best = i;
                    bestGap = gap;
                    bestEnergized = node.Energized;
                }
            }

            return best;
        }
    }
}
