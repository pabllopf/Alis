//  --------------------------------------------------------------------------
//  File:AiDirector.cs
//  Alis Sample RTS - scripted enemy economy and attack waves
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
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

            // Scripted income: the AI camp does not run a full worker economy in the MVP.
            foreach (KeyValuePair<string, float> income in _config.IncomePerSecond)
            {
                ResourceKind kind = income.Key == "wood" ? ResourceKind.Wood : income.Key == "food" ? ResourceKind.Food : ResourceKind.Gold;
                _world.GrantResource(ai, kind, income.Value * dt);
            }

            _trainTimer -= dt;
            if (_trainTimer <= 0f)
            {
                _trainTimer = 2.5f;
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
                    _waveTimer = _config.WaveIntervalSeconds;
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
            if (effective >= _config.MaxUnits || _world.GetPopUsed(ai) >= _world.GetPopCap(ai))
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

                if (unit.Order == UnitOrder.None && unit.State == UnitState.Idle && Vector2.Distance(unit.Pos, _rally) <= 10f)
                {
                    available.Add(unit.Id);
                }
            }

            int sendCount = _config.WaveBaseSize + _waveNumber * _config.WaveSizeGrowth;
            sendCount = Math.Min(sendCount, available.Count - _config.Garrison);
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
