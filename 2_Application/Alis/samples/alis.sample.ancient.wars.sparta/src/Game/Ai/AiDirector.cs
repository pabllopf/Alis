//  --------------------------------------------------------------------------
//  File:AiDirector.cs
//  Alis Sample RTS - scripted enemy economy and attack waves
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Ai
{
    /// <summary>
    ///     Mission AI for an enemy player: a scripted income trickle, continuous unit training
    ///     at its barracks and periodic attack-move waves towards the human headquarters.
    ///     All decisions are deterministic (no randomness, stable iteration order).
    /// </summary>
    public sealed class AiDirector
    {
        /// <summary>
        /// The world
        /// </summary>
        private readonly SimWorld _world;
        /// <summary>
        /// The config
        /// </summary>
        private readonly AiConfig _config;
        /// <summary>
        /// The rally
        /// </summary>
        private readonly Vector2 _rally;

        /// <summary>
        /// The wave timer
        /// </summary>
        private float _waveTimer;
        /// <summary>
        /// The train timer
        /// </summary>
        private float _trainTimer = 1f;
        /// <summary>
        /// The composition index
        /// </summary>
        private int _compositionIndex;
        /// <summary>
        /// The wave number
        /// </summary>
        private int _waveNumber;
        private readonly float _incomeScale;
        private readonly float _waveIntervalScale;
        private readonly float _waveFirstScale;
        private readonly float _waveSizeScale;
        private readonly float _maxUnitsScale;
        private readonly float _trainDelayScale;
        private float _economyTimer;
        private string _pendingBuildDef = string.Empty;
        private float _pendingBuildTimeout;

        /// <summary>Player id controlled by this AI.</summary>
        public int OwnerId => _config.Owner;

        /// <summary>Seconds left until the next wave is launched.</summary>
        public float NextWaveIn => MathF.Max(0f, _waveTimer);

        /// <summary>Number of waves launched so far.</summary>
        public int WaveNumber => _waveNumber;

        /// <summary>Creates the AI director for a mission.</summary>
        /// <param name="world">Simulation world.</param>
        /// <param name="config">AI configuration from the mission.</param>
        public AiDirector(SimWorld world, AiConfig config)
        {
            _world = world;
            _config = config;
            _waveTimer = config.WaveFirstSeconds;
            _rally = new Vector2(config.RallyX, config.RallyY);
            switch (config.Difficulty)
            {
                case "easy":
                    _incomeScale = 0.7f; _waveIntervalScale = 1.3f; _waveFirstScale = 1.25f; _waveSizeScale = 0.75f; _maxUnitsScale = 0.7f; _trainDelayScale = 1.4f;
                    break;
                case "hard":
                    _incomeScale = 1.3f; _waveIntervalScale = 0.75f; _waveFirstScale = 0.75f; _waveSizeScale = 1.25f; _maxUnitsScale = 1.25f; _trainDelayScale = 0.7f;
                    break;
                default:
                    _incomeScale = 1f; _waveIntervalScale = 1f; _waveFirstScale = 1f; _waveSizeScale = 1f; _maxUnitsScale = 1f; _trainDelayScale = 1f;
                    break;
            }

            _waveTimer = config.WaveFirstSeconds * _waveFirstScale;
            if (config.EconomicMode)
            {
                _economyTimer = 0.5f;
            }
        }

        /// <summary>Advances AI income, training and wave timers.</summary>
        /// <param name="dt">Tick duration in seconds.</param>
        public void Tick(float dt)
        {
            if (_world.Ended || _config.Owner < 0 || _config.Owner >= _world.Players.Count || _world.Players[_config.Owner] == null)
            {
                return;
            }

            PlayerState ai = _world.Player(_config.Owner);

            if (_pendingBuildTimeout > 0f)
            {
                _pendingBuildTimeout -= dt;
                if (_pendingBuildTimeout <= 0f)
                {
                    _pendingBuildDef = string.Empty;
                }
            }

            if (_config.EconomicMode)
            {
                _economyTimer -= dt;
                if (_economyTimer <= 0f)
                {
                    _economyTimer = 1f;
                    TickEconomy(ai);
                }
            }
            else
            {
                foreach (KeyValuePair<string, float> income in _config.IncomePerSecond)
                {
                    ResourceKind kind = income.Key == "wood" ? ResourceKind.Wood : income.Key == "food" ? ResourceKind.Food : ResourceKind.Gold;
                    _world.GrantResource(ai, kind, income.Value * _incomeScale * dt);
                }
            }

            _trainTimer -= dt;
            if (_trainTimer <= 0f)
            {
                _trainTimer = 2.5f * _trainDelayScale;
                TryTrain(ai);
            }

            _waveTimer -= dt;
            if (_waveTimer <= 0f)
            {
                if (!LaunchWave(ai))
                {
                    _waveTimer = 10f;
                }
                else
                {
                    _waveTimer = _config.WaveIntervalSeconds * _waveIntervalScale;
                }
            }
        }

        /// <summary>Advances the worker-based economic AI: workers, storage, farms, mines and barracks.</summary>
        /// <param name="ai">AI player state.</param>
        private void TickEconomy(PlayerState ai)
        {
            GameDatabase db = _world.Db;
            List<BuildingDef> buildables = db.BuildableBuildings(ai.Faction).ToList();
            BuildingDef woodStore = buildables.Find(b => b.IsDropoff && b.StorageBonus > 0 && SimWorld.StorageCovers(b, ResourceKind.Wood));
            BuildingDef foodStore = buildables.Find(b => b.IsDropoff && b.StorageBonus > 0 && SimWorld.StorageCovers(b, ResourceKind.Food) && b.FoodPerWorkerSecond <= 0f);
            BuildingDef foodProducer = buildables.Find(b => b.FoodPerWorkerSecond > 0f);
            BuildingDef goldProducer = buildables.Find(b => b.GoldPerWorkerSecond > 0f);
            BuildingDef barracksDef = null;
            if (!string.IsNullOrEmpty(_config.Barracks)) db.TryBuilding(_config.Barracks, out barracksDef);

            Building hq = null;
            foreach (Building building in _world.Buildings)
            {
                if (!building.IsDead && building.OwnerId == ai.Id && building.Complete && building.Def.PopCapBonus > 0)
                {
                    hq = building;
                    break;
                }
            }

            if (hq == null)
            {
                return;
            }

            UnitDef workerDef = null;
            foreach (string unitId in hq.Def.Trains)
            {
                if (db.TryUnit(unitId, out UnitDef candidate) && candidate.IsWorker)
                {
                    workerDef = candidate;
                    break;
                }
            }

            if (workerDef != null)
            {
                int workerCount = 0;
                foreach (Unit unit in _world.Units)
                {
                    if (!unit.IsDead && unit.OwnerId == ai.Id && unit.Def.IsWorker) workerCount++;
                }

                foreach (Building building in _world.Buildings)
                {
                    if (building.IsDead || building.OwnerId != ai.Id) continue;
                    foreach (QueueItem item in building.Queue)
                    {
                        if (item.Kind == QueueKind.Unit && item.DefId == workerDef.Id) workerCount++;
                    }
                }

                if (workerCount < 6 && hq.Queue.Count < 4 && _world.CanAfford(ai, workerDef.Gold, workerDef.Wood, workerDef.Food) &&
                    _world.GetPopUsed(ai) + workerDef.Pop <= _world.GetPopCap(ai))
                {
                    _world.Enqueue(new TrainUnitCommand { PlayerId = ai.Id, BuildingId = hq.Id, UnitDefId = workerDef.Id });
                }
            }

            if (string.IsNullOrEmpty(_pendingBuildDef))
            {
                BuildingDef need = null;
                if (woodStore != null && CountOwned(ai, woodStore.Id) == 0) need = woodStore;
                else if (foodStore != null && CountOwned(ai, foodStore.Id) == 0) need = foodStore;
                else if (foodProducer != null && CountOwned(ai, foodProducer.Id) == 0) need = foodProducer;
                else if (barracksDef != null && CountOwned(ai, barracksDef.Id) == 0) need = barracksDef;
                else if (goldProducer != null && CountOwned(ai, goldProducer.Id) == 0) need = goldProducer;
                if (need != null)
                {
                    TryStartAiBuild(ai, need, hq);
                }
            }

            List<int> idle = new List<int>();
            foreach (Unit unit in _world.Units)
            {
                if (!unit.IsDead && unit.OwnerId == ai.Id && unit.Def.IsWorker && unit.Order == UnitOrder.None && unit.State == UnitState.Idle)
                {
                    idle.Add(unit.Id);
                }
            }

            if (idle.Count > 0)
            {
                foreach (Building building in _world.Buildings)
                {
                    if (building.IsDead || building.OwnerId != ai.Id || building.Complete) continue;
                    bool hasBuilder = false;
                    foreach (Unit unit in _world.Units)
                    {
                        if (!unit.IsDead && unit.Order == UnitOrder.Build && unit.TargetId == building.Id)
                        {
                            hasBuilder = true;
                            break;
                        }
                    }

                    if (!hasBuilder)
                    {
                        _world.Enqueue(new BuildCommand { PlayerId = ai.Id, UnitIds = new[] { idle[0] }, BuildingId = building.Id });
                        idle.RemoveAt(0);
                        if (idle.Count == 0) break;
                    }
                }
            }

            if (idle.Count > 0)
            {
                foreach (Building building in _world.Buildings)
                {
                    if (building.IsDead || building.OwnerId != ai.Id || !building.Complete || building.Def.WorkerSlots <= 0) continue;
                    int free = building.Def.WorkerSlots - building.Workers.Count;
                    if (free <= 0) continue;
                    List<int> assign = new List<int>();
                    while (free > 0 && idle.Count > 0)
                    {
                        assign.Add(idle[0]);
                        idle.RemoveAt(0);
                        free--;
                    }

                    if (assign.Count > 0)
                    {
                        _world.Enqueue(new AssignWorkerCommand { PlayerId = ai.Id, UnitIds = assign.ToArray(), BuildingId = building.Id });
                    }

                    if (idle.Count == 0) break;
                }
            }

            if (idle.Count > 0)
            {
                int woodNode = FindAiNode(hq.Center, hunt: false);
                int huntNode = FindAiNode(hq.Center, hunt: true);
                int nodeId = woodNode >= 0 ? woodNode : huntNode;
                if (nodeId >= 0)
                {
                    if (NodesByIdIsHunt(nodeId))
                    {
                        _world.Enqueue(new HuntCommand { PlayerId = ai.Id, UnitIds = idle.ToArray(), NodeId = nodeId });
                    }
                    else
                    {
                        _world.Enqueue(new GatherCommand { PlayerId = ai.Id, UnitIds = idle.ToArray(), NodeId = nodeId });
                    }
                }
            }
        }

        private int CountOwned(PlayerState ai, string defId)
        {
            int count = 0;
            foreach (Building building in _world.Buildings)
            {
                if (!building.IsDead && building.OwnerId == ai.Id && building.DefId == defId) count++;
            }

            return count;
        }

        private int FindAiNode(Vector2 from, bool hunt)
        {
            int bestId = -1;
            float best = float.MaxValue;
            foreach (ResourceNode node in _world.Nodes)
            {
                if (node.Depleted || node.IsGold || node.IsHunt != hunt) continue;
                float distance = Vector2.DistanceSquared(node.Center, from);
                if (distance < best)
                {
                    best = distance;
                    bestId = node.Id;
                }
            }

            return bestId;
        }

        private bool NodesByIdIsHunt(int nodeId) => _world.NodesById.TryGetValue(nodeId, out ResourceNode node) && node.IsHunt;

        private void TryStartAiBuild(PlayerState ai, BuildingDef def, Building hq)
        {
            if (!_world.CanAfford(ai, def.Gold, def.Wood, 0) || !string.IsNullOrEmpty(def.RequiresBuilding) && _world.CountBuildings(ai.Id, def.RequiresBuilding) == 0)
            {
                return;
            }

            if (def.RequiresGoldNode)
            {
                foreach (ResourceNode node in _world.Nodes)
                {
                    if (node.Depleted || !node.IsGold || node.Covered) continue;
                    if (_world.Map.IsAreaFreeForBuilding(node.Col, node.Row, def.Width, def.Height, true, out _))
                    {
                        _world.Enqueue(new PlaceBuildingCommand { PlayerId = ai.Id, DefId = def.Id, Col = node.Col, Row = node.Row });
                        _pendingBuildDef = def.Id;
                        _pendingBuildTimeout = 2f;
                        return;
                    }
                }

                return;
            }

            int baseCol = (int) MathF.Floor(hq.Center.X);
            int baseRow = (int) MathF.Floor(hq.Center.Y);
            for (int radius = 3; radius <= 14; radius++)
            {
                for (int row = baseRow - radius; row <= baseRow + radius; row++)
                {
                    for (int col = baseCol - radius; col <= baseCol + radius; col++)
                    {
                        if (Math.Max(Math.Abs(col - baseCol), Math.Abs(row - baseRow)) != radius) continue;
                        if (!_world.Map.IsAreaFreeForBuilding(col, row, def.Width, def.Height, false, out _)) continue;
                        _world.Enqueue(new PlaceBuildingCommand { PlayerId = ai.Id, DefId = def.Id, Col = col, Row = row });
                        _pendingBuildDef = def.Id;
                        _pendingBuildTimeout = 2f;
                        return;
                    }
                }
            }
        }

        /// <summary>
        /// Tries the train using the specified ai
        /// </summary>
        /// <param name="ai">The ai</param>
        private void TryTrain(PlayerState ai)
        {
            if (_config.Composition == null || _config.Composition.Count == 0)
            {
                return;
            }

            int army = 0;
            int queued = 0;
            foreach (Unit unit in _world.Units)
            {
                if (!unit.IsDead && unit.OwnerId == ai.Id && unit.Def.IsMilitary)
                {
                    army++;
                }
            }

            Building barracks = null;
            foreach (Building building in _world.Buildings)
            {
                if (building.IsDead || building.OwnerId != ai.Id || !building.Complete)
                {
                    continue;
                }

                if (building.DefId == _config.Barracks)
                {
                    barracks = building;
                }

                foreach (QueueItem item in building.Queue)
                {
                    if (item.Kind == QueueKind.Unit)
                    {
                        queued++;
                    }
                }
            }

            if (barracks == null || barracks.Queue.Count >= 2)
            {
                return;
            }

            int effective = army + queued;
            if (effective >= MathF.Max(1f, _config.MaxUnits * _maxUnitsScale) || _world.GetPopUsed(ai) >= _world.GetPopCap(ai))
            {
                return;
            }

            string unitId = _config.Composition[_compositionIndex % _config.Composition.Count];
            _compositionIndex++;
            if (!_world.Db.TryUnit(unitId, out UnitDef def))
            {
                return;
            }

            if (!_world.CanAfford(ai, def.Gold, def.Wood, def.Food))
            {
                return;
            }

            _world.Enqueue(new TrainUnitCommand { PlayerId = ai.Id, BuildingId = barracks.Id, UnitDefId = unitId });
        }

        /// <summary>
        /// Launches the wave using the specified ai
        /// </summary>
        /// <param name="ai">The ai</param>
        /// <returns>The bool</returns>
        private bool LaunchWave(PlayerState ai)
        {
            List<int> available = new List<int>();
            foreach (Unit unit in _world.Units)
            {
                if (unit.IsDead || unit.OwnerId != ai.Id || !unit.Def.IsMilitary)
                {
                    continue;
                }

                if (unit.Order == UnitOrder.None && unit.State == UnitState.Idle &&
                    (_config.EconomicMode || Vector2.Distance(unit.Pos, _rally) <= 10f))
                {
                    available.Add(unit.Id);
                }
            }

            int sendCount = Math.Max(1, (int) MathF.Ceiling((_config.WaveBaseSize + _waveNumber * _config.WaveSizeGrowth) * _waveSizeScale));
            sendCount = Math.Min(sendCount, available.Count - (_config.EconomicMode ? 0 : _config.Garrison));
            if (sendCount <= 0)
            {
                return false;
            }

            Vector2 target = default;
            bool hasTarget = false;
            Building humanHQ = null;
            foreach (Building building in _world.Buildings)
            {
                if (!building.IsDead && building.OwnerId == _world.HumanPlayerId && building.DefId == "acropolis")
                {
                    humanHQ = building;
                    break;
                }
            }

            if (humanHQ != null)
            {
                target = humanHQ.Center;
                hasTarget = true;
            }
            else
            {
                float best = float.MaxValue;
                foreach (Building building in _world.Buildings)
                {
                    if (building.IsDead || building.OwnerId != _world.HumanPlayerId) continue;
                    float distance = Vector2.DistanceSquared(building.Center, _rally);
                    if (distance < best)
                    {
                        best = distance;
                        target = building.Center;
                        hasTarget = true;
                    }
                }

                if (!hasTarget)
                {
                    foreach (Unit unit in _world.Units)
                    {
                        if (!unit.IsDead && unit.OwnerId == _world.HumanPlayerId)
                        {
                            target = unit.Pos;
                            hasTarget = true;
                            break;
                        }
                    }
                }
            }

            if (!hasTarget)
            {
                return false;
            }

            // Send the units closest to the rally point first (stable order by distance then id).
            available.Sort((a, b) =>
            {
                float da = Vector2.DistanceSquared(_world.UnitsById[a].Pos, _rally);
                float db = Vector2.DistanceSquared(_world.UnitsById[b].Pos, _rally);
                int cmp = da.CompareTo(db);
                return cmp != 0 ? cmp : a.CompareTo(b);
            });

            int[] ids = new int[sendCount];
            for (int i = 0; i < sendCount; i++)
            {
                ids[i] = available[i];
            }

            _waveNumber++;
            _world.Enqueue(new MoveCommand
            {
                PlayerId = ai.Id,
                UnitIds = ids,
                Destination = target,
                AttackMove = true,
                Formation = Formation.Line
            });
            _world.Emit(new WaveEvent { Size = sendCount, WaveNumber = _waveNumber });
            _world.Alert("alert.wave_incoming", AlertKind.Danger, _waveNumber, sendCount);
            return true;
        }
    }
}
