// --------------------------------------------------------------------------
//  File: WaterSystem.cs
//  Alis: METROPOLIS - CITY ARCHITECT - water pumps, towers, treatment and pipe networks
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Adjacent pipe/node connection used by the water overlay.</summary>
    public sealed class WaterLink
    {
        /// <summary>
        /// Gets or sets the value of the from
        /// </summary>
        public Vector2F From { get; set; }
        /// <summary>
        /// Gets or sets the value of the to
        /// </summary>
        public Vector2F To { get; set; }
        /// <summary>
        /// Gets or sets the value of the active
        /// </summary>
        public bool Active { get; set; }
    }

    /// <summary>
    /// The water network cell
    /// </summary>
    internal readonly struct WaterNetworkCell
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WaterNetworkCell"/> class
        /// </summary>
        /// <param name="pos">The pos</param>
        /// <param name="component">The component</param>
        public WaterNetworkCell(GridPos pos, int component)
        {
            Pos = pos;
            Component = component;
        }

        /// <summary>
        /// Gets the value of the pos
        /// </summary>
        public GridPos Pos { get; }
        /// <summary>
        /// Gets the value of the component
        /// </summary>
        public int Component { get; }
    }

    /// <summary>
    ///     Builds connected water components from water pipes and water utility footprints, computes
    ///     pump production (requiring a nearby water body and electricity), water treatment bonuses,
    ///     tower storage buffers, distribution by service range and building water states.
    /// </summary>
    public sealed class WaterSystem
    {
        /// <summary>
        /// The dx
        /// </summary>
        private static readonly int[] Dx = { 0, 1, 0, -1 };
        /// <summary>
        /// The dy
        /// </summary>
        private static readonly int[] Dy = { -1, 0, 1, 0 };
        /// <summary>
        /// The water link
        /// </summary>
        private readonly List<WaterLink> _links = new List<WaterLink>();
        /// <summary>
        /// The dictionary
        /// </summary>
        private readonly Dictionary<int, float> _componentStorage = new Dictionary<int, float>();
        /// <summary>
        /// The dictionary
        /// </summary>
        private readonly Dictionary<int, int> _cellComponent = new Dictionary<int, int>();
        /// <summary>
        /// The dictionary
        /// </summary>
        private readonly Dictionary<int, float> _componentProduction = new Dictionary<int, float>();
        /// <summary>
        /// The dictionary
        /// </summary>
        private readonly Dictionary<int, float> _componentDemand = new Dictionary<int, float>();
        /// <summary>
        /// The dictionary
        /// </summary>
        private readonly Dictionary<int, float> _componentEffective = new Dictionary<int, float>();
        /// <summary>
        /// The dictionary
        /// </summary>
        private readonly Dictionary<int, float> _componentStorageCap = new Dictionary<int, float>();
        /// <summary>
        /// The dictionary
        /// </summary>
        private readonly Dictionary<int, float> _componentStored = new Dictionary<int, float>();
        /// <summary>
        /// The dictionary
        /// </summary>
        private readonly Dictionary<int, int> _componentRoot = new Dictionary<int, int>();
        /// <summary>
        /// The dictionary
        /// </summary>
        private readonly Dictionary<int, bool> _componentHasPump = new Dictionary<int, bool>();
        /// <summary>
        /// The water network cell
        /// </summary>
        private readonly List<WaterNetworkCell> _networkCells = new List<WaterNetworkCell>();

        /// <summary>
        /// Gets the value of the links
        /// </summary>
        public IReadOnlyList<WaterLink> Links => _links;
        /// <summary>
        /// Gets or sets the value of the total production
        /// </summary>
        public float TotalProduction { get; private set; }
        /// <summary>
        /// Gets or sets the value of the total demand
        /// </summary>
        public float TotalDemand { get; private set; }
        /// <summary>
        /// Gets or sets the value of the total consumption
        /// </summary>
        public float TotalConsumption { get; private set; }
        /// <summary>
        /// Gets or sets the value of the total storage capacity
        /// </summary>
        public float TotalStorageCapacity { get; private set; }
        /// <summary>
        /// Gets or sets the value of the stored water
        /// </summary>
        public float StoredWater { get; private set; }
        /// <summary>
        /// Gets or sets the value of the is low supply
        /// </summary>
        public bool IsLowSupply { get; private set; }
        /// <summary>
        /// Gets or sets the value of the connected building count
        /// </summary>
        public int ConnectedBuildingCount { get; private set; }
        /// <summary>
        /// Gets or sets the value of the disconnected building count
        /// </summary>
        public int DisconnectedBuildingCount { get; private set; }
        /// <summary>
        /// Gets or sets the value of the network cell count
        /// </summary>
        public int NetworkCellCount { get; private set; }
        /// <summary>
        /// Gets or sets the value of the pump count
        /// </summary>
        public int PumpCount { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last update minute
        /// </summary>
        public double LastUpdateMinute { get; private set; } = -1;

        /// <summary>Resets all water network diagnostics.</summary>
        public void Reset()
        {
            _links.Clear();
            _componentStorage.Clear();
            _cellComponent.Clear();
            _componentProduction.Clear();
            _componentDemand.Clear();
            _componentEffective.Clear();
            _componentStorageCap.Clear();
            _componentStored.Clear();
            _componentRoot.Clear();
            _componentHasPump.Clear();
            _networkCells.Clear();
            TotalProduction = 0f;
            TotalDemand = 0f;
            TotalConsumption = 0f;
            TotalStorageCapacity = 0f;
            StoredWater = 0f;
            IsLowSupply = false;
            ConnectedBuildingCount = 0;
            DisconnectedBuildingCount = 0;
            NetworkCellCount = 0;
            PumpCount = 0;
            LastUpdateMinute = -1;
        }

        /// <summary>Recomputes pipe networks, supply and building water states.</summary>
        public void Update(CityGame game)
        {
            if (game == null || game.Map == null || game.Buildings == null)
            {
                return;
            }

            CityMap map = game.Map;
            int width = map.Width;
            int height = map.Height;
            int totalCells = width * height;
            _links.Clear();
            _cellComponent.Clear();
            _componentProduction.Clear();
            _componentDemand.Clear();
            _componentEffective.Clear();
            _componentStorageCap.Clear();
            _componentStored.Clear();
            _componentRoot.Clear();
            _componentHasPump.Clear();
            _networkCells.Clear();
            TotalProduction = 0f;
            TotalDemand = 0f;
            TotalConsumption = 0f;
            TotalStorageCapacity = 0f;
            StoredWater = 0f;
            IsLowSupply = false;
            ConnectedBuildingCount = 0;
            DisconnectedBuildingCount = 0;
            NetworkCellCount = 0;
            PumpCount = 0;
            LastUpdateMinute = game.Time.TotalMinutes;

            // Identify network cells and their owning building.
            int[] networkBuilding = new int[totalCells];
            bool[] isNetwork = new bool[totalCells];
            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (!b.IsOperational || (!b.Definition.IsWaterPipe && !b.Definition.IsWaterNode))
                {
                    continue;
                }

                foreach (GridPos cellPos in b.Cells())
                {
                    if (!map.InBounds(cellPos.X, cellPos.Y))
                    {
                        continue;
                    }

                    int idx = cellPos.Y * width + cellPos.X;
                    isNetwork[idx] = true;
                    networkBuilding[idx] = b.Id;
                    NetworkCellCount++;
                }
            }

            // BFS components over 4-neighbour network cells.
            bool[] visited = new bool[totalCells];
            int componentCount = 0;
            Queue<int> queue = new Queue<int>();
            List<int> componentCells = new List<int>();
            Dictionary<int, int> newCellComponent = new Dictionary<int, int>();
            Dictionary<int, float> newStorage = new Dictionary<int, float>();
            Dictionary<int, float> newProduction = new Dictionary<int, float>();
            Dictionary<int, float> newDemand = new Dictionary<int, float>();
            Dictionary<int, float> newEffective = new Dictionary<int, float>();
            Dictionary<int, float> newStorageCap = new Dictionary<int, float>();
            Dictionary<int, float> newStored = new Dictionary<int, float>();
            Dictionary<int, int> newRoot = new Dictionary<int, int>();
            Dictionary<int, bool> newHasPump = new Dictionary<int, bool>();
            bool drought = game.Events != null && game.Events.IsActive(CityEventKind.Drought);
            float droughtFactor = drought ? 0.4f : 1f;

            for (int start = 0; start < totalCells; start++)
            {
                if (!isNetwork[start] || visited[start])
                {
                    continue;
                }

                componentCells.Clear();
                queue.Clear();
                queue.Enqueue(start);
                visited[start] = true;
                int root = start;
                float production = 0f;
                float storageCap = 0f;
                float treatment = 1f;
                bool hasPump = false;
                List<int> componentBuildings = new List<int>();
                while (queue.Count > 0)
                {
                    int current = queue.Dequeue();
                    componentCells.Add(current);
                    int cid = networkBuilding[current];
                    if (cid > 0 && !componentBuildings.Contains(cid))
                    {
                        componentBuildings.Add(cid);
                    }

                    int cx = current % width;
                    int cy = current / width;
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = cx + Dx[d];
                        int ny = cy + Dy[d];
                        if (nx < 0 || ny < 0 || nx >= width || ny >= height)
                        {
                            continue;
                        }

                        int ni = ny * width + nx;
                        if (isNetwork[ni] && !visited[ni])
                        {
                            visited[ni] = true;
                            queue.Enqueue(ni);
                            if (ni < root) root = ni;
                        }
                    }
                }

                foreach (int cellIndex in componentCells)
                {
                    newCellComponent[cellIndex] = componentCount;
                }

                for (int bIndex = 0; bIndex < componentBuildings.Count; bIndex++)
                {
                    Building b = game.Buildings.Get(componentBuildings[bIndex]);
                    if (b == null)
                    {
                        continue;
                    }

                    if (b.Definition.IsWaterNode)
                    {
                        storageCap += b.WaterStorage;
                        if (b.Definition.WaterTreatmentBonus > 0f)
                        {
                            treatment += b.Definition.WaterTreatmentBonus * b.Efficiency;
                        }

                        if (b.Definition.NeedsWaterSource)
                        {
                            PumpCount++;
                            hasPump = true;
                            bool nearWater = HasNearbyWater(map, b.OriginX, b.OriginY, b.Width, b.Height);
                            bool powered = b.PowerState == PowerState.Powered ||
                                           b.PowerState == PowerState.Overloaded ||
                                           !b.Definition.RequiresPower;
                            float powerFactor = b.PowerState == PowerState.Overloaded
                                ? CityConfig.Clamp(b.PowerSupplyRatio, 0.25f, 1f)
                                : 1f;
                            if (nearWater && powered && b.Definition.RequiresPower &&
                                (b.PowerState == PowerState.Unpowered || b.PowerState == PowerState.Inactive))
                            {
                                powered = false;
                            }

                            float roadFactor = b.Definition.RequiresRoad && !b.HasRoadAccess ? 0.45f : 1f;
                            if (nearWater && powered)
                            {
                                production += b.Definition.WaterOutput * b.LevelMultiplier * roadFactor * powerFactor;
                            }
                        }
                    }
                }

                production *= treatment * droughtFactor;
                newProduction[componentCount] = production;
                newStorageCap[componentCount] = storageCap;
                newHasPump[componentCount] = hasPump;
                newRoot[componentCount] = root;
                newDemand[componentCount] = 0f;
                newEffective[componentCount] = production;
                // Keep stored water for the same root cell/pipes configuration.
                float oldStored = 0f;
                foreach (KeyValuePair<int, int> oldPair in _componentRoot)
                {
                    if (oldPair.Value == root && _componentStorage.TryGetValue(oldPair.Key, out float saved))
                    {
                        oldStored = saved;
                        break;
                    }
                }

                newStored[componentCount] = Math.Min(storageCap, oldStored);
                TotalProduction += production;
                TotalStorageCapacity += storageCap;
                componentCount++;
            }

            // Build visible links between adjacent network cells.
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int idx = y * width + x;
                    if (!isNetwork[idx])
                    {
                        continue;
                    }

                    if (x + 1 < width && isNetwork[idx + 1])
                    {
                        _links.Add(new WaterLink
                        {
                            From = IsoMath.GridToWorld(x, y), To = IsoMath.GridToWorld(x + 1, y),
                            Active = newCellComponent.ContainsKey(idx) && newCellComponent.ContainsKey(idx + 1)
                        });
                    }

                    if (y + 1 < height && isNetwork[idx + width])
                    {
                        _links.Add(new WaterLink
                        {
                            From = IsoMath.GridToWorld(x, y), To = IsoMath.GridToWorld(x, y + 1),
                            Active = newCellComponent.ContainsKey(idx) && newCellComponent.ContainsKey(idx + width)
                        });
                    }
                }
            }

            // Assign water consumers to nearest network cell within service range.
            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                b.WaterSupplyRatio = 0f;
                b.HasWaterCoverage = false;
                if (!b.IsOperational)
                {
                    b.WaterState = WaterState.Disconnected;
                    b.RecalculateOperationalEfficiency();
                    continue;
                }

                float nominalWater = b.Definition.WaterConsumption * BuildingDefinition.LevelMultiplier(b.Level);
                if (b.Definition.RequiresWater && nominalWater > 0f)
                {
                    TotalDemand += nominalWater;
                }

                int foundComponent = -1;
                int bestGap = int.MaxValue;
                int radius = Math.Max(1, (int)CityConfig.WaterServiceRange);
                for (int y = b.OriginY - radius; y < b.OriginY + b.Height + radius; y++)
                {
                    for (int x = b.OriginX - radius; x < b.OriginX + b.Width + radius; x++)
                    {
                        if (x < 0 || y < 0 || x >= width || y >= height)
                        {
                            continue;
                        }

                        int idx = y * width + x;
                        if (!isNetwork[idx] || !newCellComponent.TryGetValue(idx, out int comp))
                        {
                            continue;
                        }

                        int gap = IsoMath.FootprintGap(b.OriginX, b.OriginY, b.Width, b.Height, x, y, 1, 1);
                        if (gap <= radius && gap < bestGap)
                        {
                            bestGap = gap;
                            foundComponent = comp;
                        }
                    }
                }

                if (foundComponent >= 0)
                {
                    b.HasWaterCoverage = true;
                    if (b.Definition.RequiresWater && nominalWater > 0f)
                    {
                        newDemand[foundComponent] = newDemand.GetValueOrDefault(foundComponent) + nominalWater;
                    }
                }
            }

            // Balance storage and compute effective supply/ratios per component.
            for (int c = 0; c < componentCount; c++)
            {
                float demand = newDemand[c];
                float production = newProduction[c];
                float storageCap = newStorageCap[c];
                float stored = newStored[c];
                float net = production - demand;
                if (net > 0f && storageCap > 0f)
                {
                    stored = Math.Min(storageCap, stored + net);
                }
                else if (net < 0f && stored > 0f)
                {
                    float drain = Math.Min(stored, -net);
                    stored -= drain;
                }

                newStored[c] = stored;
                StoredWater += stored;
                // Effective supply is the amount actually available this period; deficit can be covered by storage.
                float effectiveSupply = net >= 0f ? production : Math.Max(0f, production + Math.Min(-net, stored));
                newEffective[c] = effectiveSupply;
                if (demand > production + stored + 0.001f)
                {
                    IsLowSupply = true;
                }
            }

            // Building water states.
            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (!b.IsOperational)
                {
                    b.WaterState = WaterState.Disconnected;
                    b.WaterSupplyRatio = 0f;
                    b.RecalculateOperationalEfficiency();
                    DisconnectedBuildingCount++;
                    continue;
                }

                if (!b.Definition.RequiresWater || b.WaterConsumption <= 0f)
                {
                    if (b.Definition.IsWaterPipe || b.Definition.IsWaterNode)
                    {
                        int comp = ComponentForBuilding(b, newCellComponent, width);
                        if (comp < 0)
                        {
                            b.WaterState = WaterState.Disconnected;
                            b.WaterSupplyRatio = 0f;
                        }
                        else if (!newHasPump[comp] || newProduction[comp] <= 0.001f && newStored[comp] <= 0.001f)
                        {
                            b.WaterState = WaterState.NoWater;
                            b.WaterSupplyRatio = 0f;
                        }
                        else
                        {
                            b.WaterState = WaterState.Connected;
                            b.WaterSupplyRatio = 1f;
                        }
                    }
                    else
                    {
                        b.WaterState = WaterState.Connected;
                        b.WaterSupplyRatio = 1f;
                    }

                    b.RecalculateOperationalEfficiency();
                    continue;
                }

                if (!b.HasWaterCoverage)
                {
                    b.WaterState = WaterState.Disconnected;
                    b.WaterSupplyRatio = 0f;
                    DisconnectedBuildingCount++;
                    b.RecalculateOperationalEfficiency();
                    continue;
                }

                int assigned = -1;
                int bestGap = int.MaxValue;
                int radius = Math.Max(1, (int)CityConfig.WaterServiceRange);
                for (int y = b.OriginY - radius; y < b.OriginY + b.Height + radius; y++)
                {
                    for (int x = b.OriginX - radius; x < b.OriginX + b.Width + radius; x++)
                    {
                        if (x < 0 || y < 0 || x >= width || y >= height)
                        {
                            continue;
                        }

                        int idx = y * width + x;
                        if (!isNetwork[idx] || !newCellComponent.TryGetValue(idx, out int comp))
                        {
                            continue;
                        }

                        int gap = IsoMath.FootprintGap(b.OriginX, b.OriginY, b.Width, b.Height, x, y, 1, 1);
                        if (gap <= radius && gap < bestGap)
                        {
                            bestGap = gap;
                            assigned = comp;
                        }
                    }
                }

                if (assigned < 0)
                {
                    b.WaterState = WaterState.Disconnected;
                    b.WaterSupplyRatio = 0f;
                    DisconnectedBuildingCount++;
                }
                else
                {
                    float production = newProduction.GetValueOrDefault(assigned);
                    float demand = newDemand.GetValueOrDefault(assigned);
                    float stored = newStored.GetValueOrDefault(assigned);
                    float effective = newEffective.GetValueOrDefault(assigned);
                    if (production <= 0.001f && stored <= 0.001f)
                    {
                        b.WaterState = WaterState.NoWater;
                        b.WaterSupplyRatio = 0f;
                    }
                    else if (demand > effective + 0.001f || demand > production + stored + 0.001f)
                    {
                        b.WaterState = WaterState.LowSupply;
                        b.WaterSupplyRatio = demand > 0f ? CityConfig.Clamp((effective + stored) / demand, 0f, 1f) : 1f;
                    }
                    else
                    {
                        b.WaterState = WaterState.Connected;
                        b.WaterSupplyRatio = 1f;
                    }
                }

                b.RecalculateOperationalEfficiency();
                if (b.WaterState == WaterState.Connected)
                {
                    ConnectedBuildingCount++;
                }
                else if (b.WaterState == WaterState.Disconnected || b.WaterState == WaterState.NoWater)
                {
                    DisconnectedBuildingCount++;
                }
            }

            TotalConsumption = 0f;
            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (b.IsOperational && b.Definition.RequiresWater && b.WaterConsumption > 0f)
                {
                    float served = b.WaterState == WaterState.Connected ? 1f :
                        b.WaterState == WaterState.LowSupply ? b.WaterSupplyRatio : 0f;
                    TotalConsumption += b.Definition.WaterConsumption * BuildingDefinition.LevelMultiplier(b.Level) * served;
                }
            }

            _cellComponent.Clear();
            _networkCells.Clear();
            foreach (KeyValuePair<int, int> pair in newCellComponent)
            {
                _cellComponent[pair.Key] = pair.Value;
                int nx = pair.Key % width;
                int ny = pair.Key / width;
                _networkCells.Add(new WaterNetworkCell(new GridPos(nx, ny), pair.Value));
            }

            _componentProduction.Clear();
            foreach (KeyValuePair<int, float> pair in newProduction) _componentProduction[pair.Key] = pair.Value;
            _componentDemand.Clear();
            foreach (KeyValuePair<int, float> pair in newDemand) _componentDemand[pair.Key] = pair.Value;
            _componentEffective.Clear();
            foreach (KeyValuePair<int, float> pair in newEffective) _componentEffective[pair.Key] = pair.Value;
            _componentStorageCap.Clear();
            foreach (KeyValuePair<int, float> pair in newStorageCap) _componentStorageCap[pair.Key] = pair.Value;
            _componentStorage.Clear();
            foreach (KeyValuePair<int, float> pair in newStored) _componentStorage[pair.Key] = pair.Value;
            _componentRoot.Clear();
            foreach (KeyValuePair<int, int> pair in newRoot) _componentRoot[pair.Key] = pair.Value;
            _componentHasPump.Clear();
            foreach (KeyValuePair<int, bool> pair in newHasPump) _componentHasPump[pair.Key] = pair.Value;

            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    CityCell cell = map.GetCell(x, y);
                    Building b = cell.BuildingId > 0 ? game.Buildings.Get(cell.BuildingId) : null;
                    cell.WaterState = b != null ? b.WaterState : WaterState.Disconnected;
                }
            }
        }

        /// <summary>Returns whether a footprint is within service range of a currently supplied water network.</summary>
        public bool CanServiceFootprint(int originX, int originY, int width, int height)
        {
            if (_networkCells.Count == 0)
            {
                return false;
            }

            int radius = Math.Max(1, (int)CityConfig.WaterServiceRange);
            for (int i = 0; i < _networkCells.Count; i++)
            {
                WaterNetworkCell cell = _networkCells[i];
                int gap = IsoMath.FootprintGap(originX, originY, width, height, cell.Pos.X, cell.Pos.Y, 1, 1);
                if (gap > radius)
                {
                    continue;
                }

                if (!_componentHasPump.TryGetValue(cell.Component, out bool hasPump) || !hasPump)
                {
                    continue;
                }

                float production = _componentProduction.TryGetValue(cell.Component, out float p) ? p : 0f;
                float stored = _componentStorage.TryGetValue(cell.Component, out float st) ? st : 0f;
                if (production > 0.001f || stored > 0.001f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Hases the nearby water using the specified map
        /// </summary>
        /// <param name="map">The map</param>
        /// <param name="originX">The origin</param>
        /// <param name="originY">The origin</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <returns>The bool</returns>
        private bool HasNearbyWater(CityMap map, int originX, int originY, int width, int height)
        {
            int radius = Math.Max(1, (int)CityConfig.WaterSourceSearchRange);
            for (int y = originY - radius; y < originY + height + radius; y++)
            {
                for (int x = originX - radius; x < originX + width + radius; x++)
                {
                    CityCell cell = map.GetCellOrNull(x, y);
                    if (cell != null && cell.Terrain == TerrainType.Water)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Components the for building using the specified b
        /// </summary>
        /// <param name="b">The </param>
        /// <param name="componentMap">The component map</param>
        /// <param name="width">The width</param>
        /// <returns>The int</returns>
        private int ComponentForBuilding(Building b, Dictionary<int, int> componentMap, int width)
        {
            foreach (GridPos pos in b.Cells())
            {
                int idx = pos.Y * width + pos.X;
                if (componentMap.TryGetValue(idx, out int comp))
                {
                    return comp;
                }
            }

            return -1;
        }
    }
}
