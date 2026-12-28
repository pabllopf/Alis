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
        /// <summary>
        /// The income scale
        /// </summary>
        private readonly float _incomeScale;
        /// <summary>
        /// The wave interval scale
        /// </summary>
        private readonly float _waveIntervalScale;
        /// <summary>
        /// The wave first scale
        /// </summary>
        private readonly float _waveFirstScale;
        /// <summary>
        /// The wave size scale
        /// </summary>
        private readonly float _waveSizeScale;
        /// <summary>
        /// The max units scale
        /// </summary>
        private readonly float _maxUnitsScale;
        /// <summary>
        /// The train delay scale
        /// </summary>
        private readonly float _trainDelayScale;
        /// <summary>
        /// The economy timer
        /// </summary>
        private float _economyTimer;
        /// <summary>
        /// The empty
        /// </summary>
        private string _pendingBuildDef = string.Empty;
        /// <summary>
        /// The pending build timeout
        /// </summary>
        private float _pendingBuildTimeout;
        /// <summary>
        /// The support train timer
        /// </summary>
        private float _supportTrainTimer = 3f;
        /// <summary>
        /// The siege train timer
        /// </summary>
        private float _siegeTrainTimer = 5f;
        /// <summary>
        /// The ability timer
        /// </summary>
        private float _abilityTimer = 1.5f;
        /// <summary>
        /// The retreat timer
        /// </summary>
        private float _retreatTimer = 1f;
        /// <summary>
        /// The revive timer
        /// </summary>
        private float _reviveTimer = 4f;
        /// <summary>
        /// The support index
        /// </summary>
        private int _supportIndex;
        /// <summary>
        /// The siege index
        /// </summary>
        private int _siegeIndex;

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

            _supportTrainTimer -= dt;
            if (_supportTrainTimer <= 0f)
            {
                _supportTrainTimer = 4f * _trainDelayScale;
                TryTrainExtra(ai, _config.SupportBuilding, _config.SupportUnits, 2, ref _supportIndex);
            }

            _siegeTrainTimer -= dt;
            if (_siegeTrainTimer <= 0f)
            {
                _siegeTrainTimer = 7f * _trainDelayScale;
                TryTrainExtra(ai, _config.SiegeBuilding, _config.SiegeUnits, 1, ref _siegeIndex);
            }

            _abilityTimer -= dt;
            if (_abilityTimer <= 0f)
            {
                _abilityTimer = 1.5f;
                TryLearnHeroSkills(ai);
                TryUseSupportAbilities(ai);
            }

            _retreatTimer -= dt;
            if (_retreatTimer <= 0f)
            {
                _retreatTimer = 1f;
                TryRetreatWounded(ai);
            }

            _reviveTimer -= dt;
            if (_reviveTimer <= 0f)
            {
                _reviveTimer = 5f;
                TryReviveFallenHero(ai);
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

                if (workerCount < 8 && hq.Queue.Count < 4 && _world.CanAfford(ai, workerDef.Gold, workerDef.Wood, workerDef.Food) &&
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
                else if (!string.IsNullOrEmpty(_config.SupportBuilding) && _world.Db.TryBuilding(_config.SupportBuilding, out BuildingDef supportDef) &&
                         CountOwned(ai, supportDef.Id) == 0) need = supportDef;
                else if (!string.IsNullOrEmpty(_config.SiegeBuilding) && _world.Db.TryBuilding(_config.SiegeBuilding, out BuildingDef siegeDef) &&
                         CountOwned(ai, siegeDef.Id) == 0) need = siegeDef;
                if (need != null)
                {
                    TryStartAiBuild(ai, need, hq);
                }
            }

            if (hq.Complete && !string.IsNullOrEmpty(hq.Def.UpgradesTo) && string.IsNullOrEmpty(hq.UpgradingTo) &&
                _world.CanAfford(ai, hq.Def.UpgradeCostGold, hq.Def.UpgradeCostWood, 0))
            {
                _world.Enqueue(new UpgradeBuildingCommand { PlayerId = ai.Id, BuildingId = hq.Id });
            }

            List<int> idle = new List<int>();
            foreach (Unit unit in _world.Units)
            {
                if (!unit.IsDead && unit.OwnerId == ai.Id && unit.Def.IsWorker && unit.Order == UnitOrder.None && unit.State == UnitState.Idle)
                {
                    idle.Add(unit.Id);
                }
            }

            HashSet<int> crewTaken = new HashSet<int>();
            foreach (Unit machine in _world.Units)
            {
                if (machine.IsDead || machine.OwnerId != ai.Id || !machine.Def.NeedsCrew || machine.CrewCount >= machine.Def.CrewRequired)
                {
                    continue;
                }

                int pendingCrew = 0;
                foreach (Unit worker in _world.Units)
                {
                    if (!worker.IsDead && worker.OwnerId == ai.Id && worker.Def.IsWorker &&
                        worker.Order == UnitOrder.Crew && worker.TargetId == machine.Id && worker.CrewOf < 0)
                    {
                        pendingCrew++;
                    }
                }

                int missingCrew = machine.Def.CrewRequired - machine.CrewCount - pendingCrew;
                if (missingCrew <= 0)
                {
                    continue;
                }

                List<Unit> candidates = new List<Unit>();
                foreach (Unit worker in _world.Units)
                {
                    if (worker.IsDead || worker.OwnerId != ai.Id || !worker.Def.IsWorker || worker.BoardedIn >= 0 || worker.CrewOf >= 0 ||
                        crewTaken.Contains(worker.Id) || (worker.Order == UnitOrder.Crew && worker.TargetId != machine.Id) ||
                        Vector2.DistanceSquared(worker.Pos, machine.Pos) > 20f * 20f)
                    {
                        continue;
                    }

                    candidates.Add(worker);
                }

                candidates.Sort((a, b) =>
                {
                    int cmp = Vector2.DistanceSquared(a.Pos, machine.Pos).CompareTo(Vector2.DistanceSquared(b.Pos, machine.Pos));
                    return cmp != 0 ? cmp : a.Id.CompareTo(b.Id);
                });

                List<int> crew = new List<int>();
                for (int c = 0; c < candidates.Count && crew.Count < missingCrew; c++)
                {
                    crew.Add(candidates[c].Id);
                    crewTaken.Add(candidates[c].Id);
                }

                if (crew.Count > 0)
                {
                    _world.Enqueue(new CrewCommand { PlayerId = ai.Id, UnitIds = crew.ToArray(), TargetId = machine.Id });
                    idle.RemoveAll(id => crewTaken.Contains(id));
                }
            }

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

                if (hasBuilder)
                {
                    continue;
                }

                int builderId = -1;
                if (idle.Count > 0)
                {
                    builderId = idle[0];
                    idle.RemoveAt(0);
                }
                else
                {
                    foreach (Unit worker in _world.Units)
                    {
                        if (!worker.IsDead && worker.OwnerId == ai.Id && worker.Def.IsWorker && worker.BoardedIn < 0 && worker.CrewOf < 0 &&
                            worker.Order != UnitOrder.Build)
                        {
                            builderId = worker.Id;
                            break;
                        }
                    }
                }

                if (builderId >= 0)
                {
                    _world.Enqueue(new BuildCommand { PlayerId = ai.Id, UnitIds = new[] { builderId }, BuildingId = building.Id });
                }
            }

            int activeWorkers = 0;
            foreach (Unit unit in _world.Units)
            {
                if (!unit.IsDead && unit.OwnerId == ai.Id && unit.Def.IsWorker) activeWorkers++;
            }

            int reservedForGathering = Math.Max(2, activeWorkers / 3);
            int currentGatherers = 0;
            foreach (Unit unit in _world.Units)
            {
                if (!unit.IsDead && unit.OwnerId == ai.Id && unit.Def.IsWorker &&
                    (unit.Order == UnitOrder.Gather || unit.Order == UnitOrder.Hunt))
                {
                    currentGatherers++;
                }
            }

            int keepIdleForGathering = Math.Max(0, reservedForGathering - currentGatherers);
            if (idle.Count > 0)
            {
                List<Building> staffable = new List<Building>();
                List<List<int>> assignments = new List<List<int>>();
                foreach (Building building in _world.Buildings)
                {
                    if (building.IsDead || building.OwnerId != ai.Id || !building.Complete || building.Def.WorkerSlots <= 0) continue;
                    if (building.Def.WorkerSlots - building.Workers.Count <= 0) continue;
                    staffable.Add(building);
                    assignments.Add(new List<int>());
                }

                bool placedAny = true;
                while (idle.Count > keepIdleForGathering && placedAny)
                {
                    placedAny = false;
                    for (int b = 0; b < staffable.Count && idle.Count > keepIdleForGathering; b++)
                    {
                        Building building = staffable[b];
                        if (building.Workers.Count + assignments[b].Count >= building.Def.WorkerSlots)
                        {
                            continue;
                        }

                        assignments[b].Add(idle[0]);
                        idle.RemoveAt(0);
                        placedAny = true;
                    }
                }

                for (int b = 0; b < staffable.Count; b++)
                {
                    if (assignments[b].Count > 0)
                    {
                        _world.Enqueue(new AssignWorkerCommand { PlayerId = ai.Id, UnitIds = assignments[b].ToArray(), BuildingId = staffable[b].Id });
                    }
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

        /// <summary>
        /// Counts the owned using the specified ai
        /// </summary>
        /// <param name="ai">The ai</param>
        /// <param name="defId">The def id</param>
        /// <returns>The count</returns>
        private int CountOwned(PlayerState ai, string defId)
        {
            int count = 0;
            foreach (Building building in _world.Buildings)
            {
                if (!building.IsDead && building.OwnerId == ai.Id && building.DefId == defId) count++;
            }

            return count;
        }

        /// <summary>
        /// Finds the ai node using the specified from
        /// </summary>
        /// <param name="from">The from</param>
        /// <param name="hunt">The hunt</param>
        /// <returns>The best id</returns>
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

        /// <summary>
        /// Nodeses the by id is hunt using the specified node id
        /// </summary>
        /// <param name="nodeId">The node id</param>
        /// <returns>The bool</returns>
        private bool NodesByIdIsHunt(int nodeId) => _world.NodesById.TryGetValue(nodeId, out ResourceNode node) && node.IsHunt;

        /// <summary>
        /// Tries the start ai build using the specified ai
        /// </summary>
        /// <param name="ai">The ai</param>
        /// <param name="def">The def</param>
        /// <param name="hq">The hq</param>
        private void TryStartAiBuild(PlayerState ai, BuildingDef def, Building hq)
        {
            if (!_world.CanAfford(ai, def.Gold, def.Wood, 0) || !_world.IsBuildingUnlocked(ai, def))
            {
                return;
            }

            if (def.RequiresGoldNode)
            {
                ResourceNode target = FindOwnGoldNode(ai, hq, def);
                if (target != null)
                {
                    _world.Enqueue(new PlaceBuildingCommand { PlayerId = ai.Id, DefId = def.Id, Col = target.Col, Row = target.Row });
                    _pendingBuildDef = def.Id;
                    _pendingBuildTimeout = 2f;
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
        /// Finds the own gold node using the specified ai
        /// </summary>
        /// <param name="ai">The ai</param>
        /// <param name="hq">The hq</param>
        /// <param name="def">The def</param>
        /// <returns>The best</returns>
        private ResourceNode FindOwnGoldNode(PlayerState ai, Building hq, BuildingDef def)
        {
            ResourceNode best = null;
            float bestDistance = float.MaxValue;
            const float maxDistance = 32f * 32f;
            foreach (ResourceNode node in _world.Nodes)
            {
                if (node.Depleted || !node.IsGold || node.Covered)
                {
                    continue;
                }

                if (!_world.Map.IsAreaFreeForBuilding(node.Col, node.Row, def.Width, def.Height, true, out _))
                {
                    continue;
                }

                float distance = Vector2.DistanceSquared(node.Center, hq.Center);
                if (distance > maxDistance || distance >= bestDistance)
                {
                    continue;
                }

                if (IsCloserToOtherBase(ai.Id, hq, node.Center, distance))
                {
                    continue;
                }

                best = node;
                bestDistance = distance;
            }

            return best;
        }

        /// <summary>
        /// Ises the closer to other base using the specified ai owner id
        /// </summary>
        /// <param name="aiOwnerId">The ai owner id</param>
        /// <param name="hq">The hq</param>
        /// <param name="position">The position</param>
        /// <param name="ownDistance">The own distance</param>
        /// <returns>The bool</returns>
        private bool IsCloserToOtherBase(int aiOwnerId, Building hq, Vector2 position, float ownDistance)
        {
            foreach (Building building in _world.Buildings)
            {
                if (building.IsDead || building.Id == hq.Id || building.OwnerId == aiOwnerId ||
                    building.Def == null || building.Def.PopCapBonus <= 0)
                {
                    continue;
                }

                if (Vector2.DistanceSquared(position, building.Center) < ownDistance)
                {
                    return true;
                }
            }

            return false;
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

            if (_config.EconomicMode && ShouldSaveForExtraBuilding(ai))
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

            string unitId = ChooseAdaptiveUnit(ai, _config.Composition, _compositionIndex);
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
                if (unit.IsDead || unit.OwnerId != ai.Id || !unit.Def.IsMilitary || unit.GarrisonBuildingId >= 0)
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

            int targetOwner = -1;
            if (_world.HumanPlayerId >= 0 && _world.Players[_world.HumanPlayerId] != null &&
                _world.AreHostile(ai.Id, _world.HumanPlayerId))
            {
                targetOwner = _world.HumanPlayerId;
            }
            else
            {
                for (int p = 0; p < _world.Players.Count; p++)
                {
                    if (_world.Players[p] != null && _world.AreHostile(ai.Id, p))
                    {
                        targetOwner = p;
                        break;
                    }
                }
            }

            if (targetOwner < 0)
            {
                return false;
            }

            Vector2 target = default;
            bool hasTarget = false;
            Building enemyHQ = null;
            foreach (Building building in _world.Buildings)
            {
                if (!building.IsDead && building.OwnerId == targetOwner && building.Def.PopCapBonus > 0)
                {
                    enemyHQ = building;
                    break;
                }
            }

            if (enemyHQ != null)
            {
                target = enemyHQ.Center;
                hasTarget = true;
            }
            else
            {
                float best = float.MaxValue;
                foreach (Building building in _world.Buildings)
                {
                    if (building.IsDead || building.OwnerId != targetOwner) continue;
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
                        if (!unit.IsDead && unit.OwnerId == targetOwner)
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
            _world.Enqueue(new StanceCommand { PlayerId = ai.Id, UnitIds = ids, Stance = Stance.Aggressive });
            _world.Enqueue(new MoveCommand
            {
                PlayerId = ai.Id,
                UnitIds = ids,
                Destination = target,
                AttackMove = true,
                Formation = _waveNumber % 2 == 0 ? Formation.Column : Formation.Line
            });
            _world.Emit(new WaveEvent { Size = sendCount, WaveNumber = _waveNumber });
            if (ai.Id != _world.HumanPlayerId)
            {
                _world.Alert("alert.wave_incoming", AlertKind.Danger, _waveNumber, sendCount);
            }
            return true;
        }

        /// <summary>Captures all AI timers and counters for save games.</summary>
        /// <returns>Mutable snapshot of the director state.</returns>
        public AiDirectorState CaptureState()
        {
            return new AiDirectorState
            {
                OwnerId = _config.Owner,
                WaveTimer = _waveTimer,
                TrainTimer = _trainTimer,
                CompositionIndex = _compositionIndex,
                WaveNumber = _waveNumber,
                EconomyTimer = _economyTimer,
                PendingBuildDef = _pendingBuildDef,
                PendingBuildTimeout = _pendingBuildTimeout,
                SupportTrainTimer = _supportTrainTimer,
                SiegeTrainTimer = _siegeTrainTimer,
                AbilityTimer = _abilityTimer,
                RetreatTimer = _retreatTimer,
                ReviveTimer = _reviveTimer,
                SupportIndex = _supportIndex,
                SiegeIndex = _siegeIndex
            };
        }

        /// <summary>Restores all AI timers and counters from a snapshot.</summary>
        /// <param name="state">Saved state for this owner.</param>
        public void RestoreState(AiDirectorState state)
        {
            if (state == null)
            {
                return;
            }

            _waveTimer = state.WaveTimer;
            _trainTimer = state.TrainTimer;
            _compositionIndex = state.CompositionIndex;
            _waveNumber = state.WaveNumber;
            _economyTimer = state.EconomyTimer;
            _pendingBuildDef = state.PendingBuildDef ?? string.Empty;
            _pendingBuildTimeout = state.PendingBuildTimeout;
            _supportTrainTimer = state.SupportTrainTimer;
            _siegeTrainTimer = state.SiegeTrainTimer;
            _abilityTimer = state.AbilityTimer;
            _retreatTimer = state.RetreatTimer;
            _reviveTimer = state.ReviveTimer > 0f ? state.ReviveTimer : 4f;
            _supportIndex = state.SupportIndex;
            _siegeIndex = state.SiegeIndex;
        }

        /// <summary>
        /// Shoulds the save for extra building using the specified ai
        /// </summary>
        /// <param name="ai">The ai</param>
        /// <returns>The bool</returns>
        private bool ShouldSaveForExtraBuilding(PlayerState ai)
        {
            if (!string.IsNullOrEmpty(_config.SupportBuilding) && ClaimedBuilding(ai, _config.SupportBuilding) == 0 &&
                _world.Db.TryBuilding(_config.SupportBuilding, out BuildingDef supportDef))
            {
                return ai.Wood < supportDef.Wood || ai.Gold < supportDef.Gold;
            }

            if (!string.IsNullOrEmpty(_config.SiegeBuilding) && ClaimedBuilding(ai, _config.SiegeBuilding) == 0 &&
                _world.Db.TryBuilding(_config.SiegeBuilding, out BuildingDef siegeDef))
            {
                return ai.Wood < siegeDef.Wood || ai.Gold < siegeDef.Gold;
            }

            return false;
        }

        /// <summary>
        /// Claimeds the building using the specified ai
        /// </summary>
        /// <param name="ai">The ai</param>
        /// <param name="defId">The def id</param>
        /// <returns>The count</returns>
        private int ClaimedBuilding(PlayerState ai, string defId)
        {
            int count = CountOwned(ai, defId);
            if (_world.Buildings != null)
            {
                foreach (Building building in _world.Buildings)
                {
                    if (building.OwnerId == ai.Id && !building.IsDead && building.UpgradingTo == defId)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        /// <summary>
        /// Chooses the adaptive unit using the specified ai
        /// </summary>
        /// <param name="ai">The ai</param>
        /// <param name="pool">The pool</param>
        /// <param name="rotation">The rotation</param>
        /// <returns>The string</returns>
        private string ChooseAdaptiveUnit(PlayerState ai, List<string> pool, int rotation)
        {
            if (pool == null || pool.Count == 0)
            {
                return string.Empty;
            }

            float[] armorWeights = new float[3];
            int enemyCount = 0;
            foreach (Unit unit in _world.Units)
            {
                if (unit.IsDead || _world.AreAllied(unit.OwnerId, ai.Id) || unit.Def == null || unit.Def.IsWorker ||
                    unit.GarrisonBuildingId >= 0)
                {
                    continue;
                }

                int idx = unit.Def.ArmorType == "heavy" ? 2 : unit.Def.ArmorType == "medium" ? 1 : 0;
                armorWeights[idx] += 1f;
                enemyCount++;
            }

            if (enemyCount == 0)
            {
                return pool[rotation % pool.Count];
            }

            float total = armorWeights[0] + armorWeights[1] + armorWeights[2];
            string[] classes = { "light", "medium", "heavy" };
            string bestId = string.Empty;
            float bestScore = -1f;
            for (int i = 0; i < pool.Count; i++)
            {
                string unitId = pool[i];
                if (!_world.Db.TryUnit(unitId, out UnitDef def) || !_world.Db.TryEquipment(def.DefaultPrimaryWeapon, out EquipmentDef weapon))
                {
                    continue;
                }

                float damage = 0f;
                for (int c = 0; c < 3; c++)
                {
                    damage += armorWeights[c] / total * SimMath.DamageTypeMultiplier(weapon.DamageType, classes[c]) * weapon.Damage;
                }

                float score = damage * (1f + def.Armor * 0.5f);
                if (def.Class == "heavy" && weapon.Ranged)
                {
                    score *= 0.9f;
                }

                if (score > bestScore + 0.0001f)
                {
                    bestScore = score;
                    bestId = unitId;
                }
            }

            return string.IsNullOrEmpty(bestId) ? pool[rotation % pool.Count] : bestId;
        }

        /// <summary>
        /// Tries the train extra using the specified ai
        /// </summary>
        /// <param name="ai">The ai</param>
        /// <param name="buildingId">The building id</param>
        /// <param name="unitPool">The unit pool</param>
        /// <param name="maxCount">The max count</param>
        /// <param name="index">The index</param>
        private void TryTrainExtra(PlayerState ai, string buildingId, List<string> unitPool, int maxCount, ref int index)
        {
            if (string.IsNullOrEmpty(buildingId) || unitPool == null || unitPool.Count == 0)
            {
                return;
            }

            Building producer = null;
            foreach (Building building in _world.Buildings)
            {
                if (!building.IsDead && building.OwnerId == ai.Id && building.Complete && building.DefId == buildingId)
                {
                    producer = building;
                    break;
                }
            }

            if (producer == null || producer.Queue.Count >= 2)
            {
                return;
            }

            string unitId = unitPool[index % unitPool.Count];
            if (!_world.Db.TryUnit(unitId, out UnitDef def))
            {
                return;
            }

            int owned = 0;
            foreach (Unit unit in _world.Units)
            {
                if (!unit.IsDead && unit.OwnerId == ai.Id && unit.DefId == unitId) owned++;
            }

            foreach (Building building in _world.Buildings)
            {
                if (building.IsDead || building.OwnerId != ai.Id) continue;
                foreach (QueueItem item in building.Queue)
                {
                    if (item.Kind == QueueKind.Unit && item.DefId == unitId) owned++;
                }
            }

            if (owned >= maxCount || !_world.CanAfford(ai, def.Gold, def.Wood, def.Food) ||
                _world.GetPopUsed(ai) + def.Pop > _world.GetPopCap(ai))
            {
                return;
            }

            if (producer.Queue.Count == 0)
            {
                index++;
            }

            _world.Enqueue(new TrainUnitCommand { PlayerId = ai.Id, BuildingId = producer.Id, UnitDefId = unitId });
        }

        /// <summary>
        /// Tries the learn hero skills using the specified ai
        /// </summary>
        /// <param name="ai">The ai</param>
        private void TryLearnHeroSkills(PlayerState ai)
        {
            foreach (Unit hero in _world.Units)
            {
                if (hero.IsDead || hero.OwnerId != ai.Id || hero.Def == null || !hero.Def.IsHero ||
                    hero.BoardedIn >= 0 || hero.CrewOf >= 0 || hero.PendingSkillPicks <= 0)
                {
                    continue;
                }

                List<HeroSkillDef> choices = _world.GetHeroSkillChoices(hero);
                int picks = Math.Min(hero.PendingSkillPicks, choices.Count);
                for (int i = 0; i < picks; i++)
                {
                    _world.Enqueue(new ChooseHeroSkillCommand { PlayerId = ai.Id, UnitId = hero.Id, SkillId = choices[i].Id });
                }
            }
        }

        /// <summary>
        /// Tries the use support abilities using the specified ai
        /// </summary>
        /// <param name="ai">The ai</param>
        private void TryUseSupportAbilities(PlayerState ai)
        {
            foreach (Unit caster in _world.Units)
            {
                bool isHero = caster.Def != null && caster.Def.IsHero && !string.IsNullOrEmpty(caster.Def.AbilityId);
                if (caster.IsDead || caster.OwnerId != ai.Id || caster.Def == null || caster.BoardedIn >= 0 || caster.CrewOf >= 0 ||
                    (!isHero && string.IsNullOrEmpty(caster.Def.AbilityEffect)) || caster.AbilityCooldownLeft > 0f || !_world.CanUnitAct(caster))
                {
                    continue;
                }

                float radius = MathF.Max(0.5f, caster.Def.AbilityRadius + caster.SkillAbilityRadiusBonus);
                bool useful = false;
                if (isHero)
                {
                    int nearbyAllies = 0;
                    foreach (Unit ally in _world.Units)
                    {
                        if (!ally.IsDead && _world.AreAllied(ally.OwnerId, ai.Id) && ally.Def.IsMilitary &&
                            Vector2.Distance(ally.Pos, caster.Pos) <= radius)
                        {
                            nearbyAllies++;
                        }
                    }

                    foreach (Unit target in _world.Units)
                    {
                        if (!target.IsDead && _world.AreHostile(target.OwnerId, ai.Id) && target.BoardedIn < 0 && target.CrewOf < 0 &&
                            target.GarrisonBuildingId < 0 && Vector2.Distance(target.Pos, caster.Pos) <= radius + 3.5f)
                        {
                            useful = nearbyAllies > 1;
                            break;
                        }
                    }
                }
                else if (caster.Def.AbilityEffect == "heal" || caster.Def.AbilityEffect == "healSummon")
                {
                    foreach (Unit ally in _world.Units)
                    {
                        if (!ally.IsDead && _world.AreAllied(ally.OwnerId, ai.Id) && ally.Hp < ally.MaxHp &&
                            Vector2.Distance(ally.Pos, caster.Pos) <= radius)
                        {
                            useful = true;
                            break;
                        }
                    }
                }

                if (!useful && !isHero)
                {
                    foreach (Unit target in _world.Units)
                    {
                        if (!target.IsDead && _world.AreHostile(target.OwnerId, ai.Id) && target.BoardedIn < 0 && target.CrewOf < 0 &&
                            target.GarrisonBuildingId < 0 && Vector2.Distance(target.Pos, caster.Pos) <= radius)
                        {
                            useful = true;
                            break;
                        }
                    }
                }

                if (useful)
                {
                    if (caster.Def.IsHero)
                    {
                        _world.Enqueue(new HeroAbilityCommand { PlayerId = ai.Id, UnitId = caster.Id });
                    }
                    else
                    {
                        _world.Enqueue(new UseAbilityCommand { PlayerId = ai.Id, UnitId = caster.Id });
                    }
                }
            }
        }

        /// <summary>
        /// Tries the revive fallen hero using the specified ai
        /// </summary>
        /// <param name="ai">The ai</param>
        private void TryReviveFallenHero(PlayerState ai)
        {
            if (ai.FallenHeroes.Count == 0)
            {
                return;
            }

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

            foreach (UnitDef def in _world.Db.Units)
            {
                if (!def.IsHero || def.Faction != ai.Faction || !ai.FallenHeroes.Contains(def.Id))
                {
                    continue;
                }

                if (!_world.CanAfford(ai, SimWorld.HeroReviveGold(def), SimWorld.HeroReviveWood(def), SimWorld.HeroReviveFood(def)))
                {
                    continue;
                }

                _world.Enqueue(new ReviveHeroCommand { PlayerId = ai.Id, UnitDefId = def.Id });
                return;
            }
        }

        /// <summary>
        /// Tries the retreat wounded using the specified ai
        /// </summary>
        /// <param name="ai">The ai</param>
        private void TryRetreatWounded(PlayerState ai)
        {
            foreach (Unit unit in _world.Units)
            {
                if (unit.IsDead || unit.OwnerId != ai.Id || unit.Def == null || !unit.Def.IsMilitary ||
                    unit.BoardedIn >= 0 || unit.CrewOf >= 0 || unit.GarrisonBuildingId >= 0)
                {
                    continue;
                }

                if (unit.Hp > unit.MaxHp * 0.35f || Vector2.Distance(unit.Pos, _rally) <= 6f)
                {
                    continue;
                }

                if (unit.Order == UnitOrder.Move && Vector2.Distance(unit.Destination, _rally) <= 3f)
                {
                    continue;
                }

                _world.Enqueue(new StanceCommand { PlayerId = ai.Id, UnitIds = new[] { unit.Id }, Stance = Stance.Defensive });
                _world.Enqueue(new MoveCommand { PlayerId = ai.Id, UnitIds = new[] { unit.Id }, Destination = _rally, Formation = Formation.Free });
            }
        }
    }

    /// <summary>Serializable AI director state for save games.</summary>
    public sealed class AiDirectorState
    {
        /// <summary>Player id controlled by the AI.</summary>
        public int OwnerId { get; set; }
        /// <summary>Seconds until the next wave.</summary>
        public float WaveTimer { get; set; }
        /// <summary>Seconds until the next military training attempt.</summary>
        public float TrainTimer { get; set; }
        /// <summary>Rotation index in the composition list.</summary>
        public int CompositionIndex { get; set; }
        /// <summary>Waves launched so far.</summary>
        public int WaveNumber { get; set; }
        /// <summary>Economy decision timer.</summary>
        public float EconomyTimer { get; set; }
        /// <summary>Building pending placement.</summary>
        public string PendingBuildDef { get; set; } = string.Empty;
        /// <summary>Pending build timeout.</summary>
        public float PendingBuildTimeout { get; set; }
        /// <summary>Support training timer.</summary>
        public float SupportTrainTimer { get; set; }
        /// <summary>Siege training timer.</summary>
        public float SiegeTrainTimer { get; set; }
        /// <summary>Support ability timer.</summary>
        public float AbilityTimer { get; set; }
        /// <summary>Retreat check timer.</summary>
        public float RetreatTimer { get; set; }
        /// <summary>Fallen hero revival check timer.</summary>
        public float ReviveTimer { get; set; }
        /// <summary>Support unit rotation index.</summary>
        public int SupportIndex { get; set; }
        /// <summary>Siege unit rotation index.</summary>
        public int SiegeIndex { get; set; }
    }
}
