//  --------------------------------------------------------------------------
//  File:MissionRuntime.cs
//  Alis Sample RTS - objectives, rewards and victory/defeat evaluation
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Missions
{
    /// <summary>
    ///     Evaluates the mission objectives every tick, grants secondary rewards and decides
    ///     victory or defeat. It only reads world state and emits events, so it is deterministic.
    /// </summary>
    public sealed class MissionRuntime
    {
        /// <summary>
        /// The world
        /// </summary>
        private readonly SimWorld _world;
        /// <summary>
        /// The definition
        /// </summary>
        private readonly MissionDef _definition;
        /// <summary>
        /// The list
        /// </summary>
        private readonly List<bool> _triggerFired = new List<bool>();

        /// <summary>Runtime objectives in definition order.</summary>
        public List<ObjectiveRuntime> Objectives { get; } = new List<ObjectiveRuntime>();

        /// <summary>True once victory or defeat has been decided.</summary>
        public bool IsFinished { get; private set; }

        /// <summary>True when the mission finished with a player victory.</summary>
        public bool Victory { get; private set; }

        /// <summary>Localization key describing why the mission ended.</summary>
        public string EndReasonKey { get; private set; } = string.Empty;

        /// <summary>Human readable reason for the end of the mission in the active language.</summary>
        public string EndReason => Localization.Loc.T(EndReasonKey);

        /// <summary>Star rating in [0, 3] derived from completed primary and secondary tasks.</summary>
        public int Stars => MissionStars.Evaluate(Victory && IsFinished, Objectives);

        /// <summary>Number of mission tasks fulfilled at the current state.</summary>
        public int CompletedTasks => MissionStars.CompletedTasks(Victory && IsFinished, Objectives);

        /// <summary>Total objective tasks that define the three-star rating.</summary>
        public int TotalTasks => Objectives.Count;

        /// <summary>Creates the runtime for a mission.</summary>
        /// <param name="world">Simulation world being evaluated.</param>
        /// <param name="definition">Mission definition.</param>
        public MissionRuntime(SimWorld world, MissionDef definition)
        {
            _world = world;
            _definition = definition;
            foreach (ObjectiveDef objective in definition.Objectives)
            {
                Objectives.Add(new ObjectiveRuntime { Def = objective });
            }

            for (int i = 0; i < (definition.Triggers?.Count ?? 0); i++)
            {
                _triggerFired.Add(false);
            }
        }

        /// <summary>Captures objective states, trigger flags and end state for saving.</summary>
        /// <param name="objectiveIds">Receives runtime objective ids.</param>
        /// <param name="objectiveStates">Receives objective state enum values.</param>
        /// <param name="objectiveProgress">Receives objective progress values.</param>
        /// <param name="triggerFired">Receives fired flags of mission triggers.</param>
        public void CaptureState(List<string> objectiveIds, List<int> objectiveStates, List<float> objectiveProgress, List<bool> triggerFired)
        {
            foreach (ObjectiveRuntime objective in Objectives)
            {
                objectiveIds.Add(objective.Def.Id);
                objectiveStates.Add((int) objective.State);
                objectiveProgress.Add(objective.Progress);
            }

            int count = _definition.Triggers?.Count ?? 0;
            for (int i = 0; i < count; i++)
            {
                triggerFired.Add(i < _triggerFired.Count && _triggerFired[i]);
            }
        }

        /// <summary>Restores objective states, added objectives and end state from a save.</summary>
        /// <param name="objectiveIds">Saved objective ids in save order.</param>
        /// <param name="objectiveStates">Saved objective state enum values.</param>
        /// <param name="objectiveProgress">Saved progress values.</param>
        /// <param name="triggerFired">Saved trigger fired flags.</param>
        /// <param name="finished">True when the mission already ended.</param>
        /// <param name="victory">True when the saved end was a victory.</param>
        /// <param name="reasonKey">Saved end reason key.</param>
        public void RestoreState(List<string> objectiveIds, List<int> objectiveStates, List<float> objectiveProgress,
            List<bool> triggerFired, bool finished, bool victory, string reasonKey)
        {
            Objectives.Clear();
            int count = Math.Min(objectiveIds.Count, Math.Min(objectiveStates.Count, objectiveProgress.Count));
            for (int i = 0; i < count; i++)
            {
                ObjectiveDef def = FindObjectiveDef(objectiveIds[i]);
                if (def == null)
                {
                    continue;
                }

                Objectives.Add(new ObjectiveRuntime
                {
                    Def = def,
                    State = (ObjectiveState) objectiveStates[i],
                    Progress = objectiveProgress[i]
                });
            }

            _triggerFired.Clear();
            int triggerCount = _definition.Triggers?.Count ?? 0;
            for (int i = 0; i < triggerCount; i++)
            {
                _triggerFired.Add(triggerFired != null && i < triggerFired.Count && triggerFired[i]);
            }

            IsFinished = finished;
            Victory = victory && finished;
            EndReasonKey = reasonKey ?? string.Empty;
        }

        /// <summary>
        /// Finds the objective def using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The objective def</returns>
        private ObjectiveDef FindObjectiveDef(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            for (int i = 0; i < _definition.Objectives.Count; i++)
            {
                if (_definition.Objectives[i].Id == id)
                {
                    return _definition.Objectives[i];
                }
            }

            if (_definition.Triggers != null)
            {
                for (int i = 0; i < _definition.Triggers.Count; i++)
                {
                    TriggerDef trigger = _definition.Triggers[i];
                    if (trigger.Objective != null && trigger.Objective.Id == id)
                    {
                        return trigger.Objective;
                    }
                }
            }

            return null;
        }

        /// <summary>Evaluates objectives and resolves the mission result when needed.</summary>
        /// <param name="dt">Tick duration (unused, kept for symmetry with other systems).</param>
        public void Tick(float dt)
        {
            if (IsFinished)
            {
                return;
            }

            if (_definition.DefeatOnHeroDeath && _world.HumanPlayerId >= 0)
            {
                PlayerState human = _world.Player(_world.HumanPlayerId);
                if (human != null && human.FallenHeroes.Count > 0)
                {
                    foreach (string heroId in human.FallenHeroes)
                    {
                        if (_world.Db.TryUnit(heroId, out UnitDef heroDef) && heroDef.IsHero && heroDef.Faction == human.Faction)
                        {
                            Finish(false, "end.hero_fallen_reason");
                            return;
                        }
                    }
                }
            }

            TickTriggers();
            if (IsFinished)
            {
                return;
            }

            for (int index = 0; index < Objectives.Count; index++)
            {
                ObjectiveRuntime objective = Objectives[index];
                if (objective.State != ObjectiveState.Pending)
                {
                    continue;
                }

                if (objective.Def.Sequential)
                {
                    bool previousComplete = true;
                    for (int previous = 0; previous < index; previous++)
                    {
                        if (Objectives[previous].Def.Sequential && Objectives[previous].State != ObjectiveState.Completed)
                        {
                            previousComplete = false;
                            break;
                        }
                    }

                    if (!previousComplete)
                    {
                        continue;
                    }
                }

                EvaluatePending(objective, dt);
            }

            foreach (ObjectiveRuntime objective in Objectives)
            {
                if (objective.State == ObjectiveState.Failed)
                {
                    Finish(false, "end.defeat_reason");
                    return;
                }
            }

            bool hasWinningPrimary = false;
            bool allWinningCompleted = true;
            foreach (ObjectiveRuntime objective in Objectives)
            {
                if (!objective.Def.Primary || objective.Def.Kind == "ProtectBuilding")
                {
                    continue;
                }

                hasWinningPrimary = true;
                if (objective.State != ObjectiveState.Completed)
                {
                    allWinningCompleted = false;
                }
            }

            if (hasWinningPrimary && allWinningCompleted)
            {
                Finish(true, "alert.victory_reason");
            }
        }

        /// <summary>Evaluates mission triggers in definition order.</summary>
        private void TickTriggers()
        {
            if (_definition.Triggers == null || _definition.Triggers.Count == 0)
            {
                return;
            }

            for (int i = 0; i < _definition.Triggers.Count; i++)
            {
                if (i < _triggerFired.Count && _triggerFired[i] && _definition.Triggers[i].Once)
                {
                    continue;
                }

                TriggerDef trigger = _definition.Triggers[i];
                if (!ConditionMet(trigger))
                {
                    continue;
                }

                if (trigger.Once && i < _triggerFired.Count)
                {
                    _triggerFired[i] = true;
                }

                ExecuteTrigger(trigger);
                if (IsFinished)
                {
                    return;
                }
            }
        }

        /// <summary>
        /// Conditions the met using the specified trigger
        /// </summary>
        /// <param name="trigger">The trigger</param>
        /// <returns>The bool</returns>
        private bool ConditionMet(TriggerDef trigger)
        {
            switch (trigger.Condition)
            {
                case "time":
                    return _world.Time >= trigger.Time;
                case "areaEntered":
                    return AnyUnitInArea(trigger.Owner, trigger.DefId, trigger.Col, trigger.Row, trigger.Radius);
                case "unitKilled":
                    return _world.CountUnitDeaths(trigger.Owner, trigger.DefId) >= System.Math.Max(1, trigger.Count);
                case "buildingDestroyed":
                    return _world.CountBuildingDestructions(trigger.Owner, trigger.DefId) >= System.Math.Max(1, trigger.Count);
                case "objectiveState":
                    foreach (ObjectiveRuntime objective in Objectives)
                    {
                        if (objective.Def.Id == trigger.ObjectiveId)
                        {
                            bool completed = objective.State == ObjectiveState.Completed;
                            bool failed = objective.State == ObjectiveState.Failed;
                            return trigger.State == "failed" ? failed : trigger.State == "pending" ? objective.State == ObjectiveState.Pending : completed;
                        }
                    }

                    return false;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Executes the trigger using the specified trigger
        /// </summary>
        /// <param name="trigger">The trigger</param>
        private void ExecuteTrigger(TriggerDef trigger)
        {
            switch (trigger.Action)
            {
                case "message":
                    _world.Alert("trigger.message", AlertKind.Info, trigger.Message);
                    break;
                case "reward":
                    int playerId = trigger.Owner >= 0 ? trigger.Owner : _world.HumanPlayerId;
                    if (playerId >= 0 && playerId < _world.Players.Count && _world.Players[playerId] != null && trigger.Reward != null)
                    {
                        PlayerState player = _world.Player(playerId);
                        if (trigger.Reward.Gold > 0) _world.GrantResource(player, ResourceKind.Gold, trigger.Reward.Gold);
                        if (trigger.Reward.Wood > 0) _world.GrantResource(player, ResourceKind.Wood, trigger.Reward.Wood);
                        if (trigger.Reward.Food > 0) _world.GrantResource(player, ResourceKind.Food, trigger.Reward.Food);
                    }

                    break;
                case "spawnUnits":
                    int owner = trigger.SpawnOwner >= 0 ? trigger.SpawnOwner : trigger.Owner;
                    if (owner < 0 || owner >= _world.Players.Count || _world.Players[owner] == null)
                    {
                        return;
                    }

                    int spawned = 0;
                    int copies = System.Math.Max(1, trigger.Count);
                    foreach (string unitId in trigger.Units)
                    {
                        if (!_world.Db.TryUnit(unitId, out UnitDef def))
                        {
                            continue;
                        }

                        for (int n = 0; n < copies; n++)
                        {
                            Vector2 position = new Vector2(trigger.SpawnX + (spawned % 3) * 0.7f, trigger.SpawnY + (spawned / 3) * 0.7f);
                            _world.SpawnUnit(def, owner, position, false, _world.DefaultLoadout(def, null, _world.Player(owner)));
                            spawned++;
                        }
                    }

                    break;
                case "addObjective":
                    if (trigger.Objective != null && !Objectives.Exists(o => o.Def.Id == trigger.Objective.Id))
                    {
                        Objectives.Add(new ObjectiveRuntime { Def = trigger.Objective });
                        _triggerFired.Add(false);
                    }

                    break;
                case "completeObjective":
                    foreach (ObjectiveRuntime objective in Objectives)
                    {
                        if (objective.Def.Id == trigger.ObjectiveId && objective.State == ObjectiveState.Pending)
                        {
                            Complete(objective);
                            break;
                        }
                    }

                    break;
                case "endMission":
                    string reason = string.IsNullOrEmpty(trigger.ReasonKey)
                        ? (trigger.Victory ? "alert.victory_reason" : "end.defeat_reason")
                        : trigger.ReasonKey;
                    Finish(trigger.Victory, reason);
                    break;
            }
        }

        /// <summary>
        /// Anies the unit in area using the specified owner id
        /// </summary>
        /// <param name="ownerId">The owner id</param>
        /// <param name="defId">The def id</param>
        /// <param name="col">The col</param>
        /// <param name="row">The row</param>
        /// <param name="radius">The radius</param>
        /// <returns>The bool</returns>
        private bool AnyUnitInArea(int ownerId, string defId, int col, int row, float radius)
        {
            Vector2 center = new Vector2(col + 0.5f, row + 0.5f);
            float radiusSq = radius * radius;
            foreach (Unit unit in _world.Units)
            {
                if (unit.IsDead || (ownerId >= 0 && !_world.AreAllied(unit.OwnerId, ownerId)))
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(defId) && unit.DefId != defId)
                {
                    continue;
                }

                if (Vector2.DistanceSquared(unit.Pos, center) <= radiusSq)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Counts the alive units using the specified owner id
        /// </summary>
        /// <param name="ownerId">The owner id</param>
        /// <param name="defId">The def id</param>
        /// <returns>The count</returns>
        private int CountAliveUnits(int ownerId, string defId)
        {
            int count = 0;
            foreach (Unit unit in _world.Units)
            {
                if (!unit.IsDead && unit.OwnerId == ownerId && unit.DefId == defId)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// Evaluates the pending using the specified objective
        /// </summary>
        /// <param name="objective">The objective</param>
        /// <param name="dt">Tick duration in seconds.</param>
        private void EvaluatePending(ObjectiveRuntime objective, float dt)
        {
            ObjectiveDef def = objective.Def;
            switch (def.Kind)
            {
                case "DestroyAll":
                    if (_world.CountBuildings(def.Owner, def.Building) == 0)
                    {
                        Complete(objective);
                    }

                    break;
                case "ProtectBuilding":
                    if (_world.CountBuildings(def.Owner, def.Building) == 0)
                    {
                        Fail(objective);
                    }

                    break;
                case "CollectResource":
                    float collected = Collected(def.Owner, def.Resource);
                    objective.Progress = collected;
                    if (collected >= def.Amount)
                    {
                        Complete(objective);
                    }

                    break;
                case "KillHero":
                    if (_world.CountUnitDeaths(def.Owner, def.Unit) > 0)
                    {
                        Complete(objective);
                    }

                    break;
                case "SurviveTime":
                    objective.Progress = _world.Time;
                    if (_world.Time >= def.Amount)
                    {
                        Complete(objective);
                    }

                    break;
                case "Escort":
                    if (_world.CountUnitDeaths(def.Owner, def.Unit) > 0 && CountAliveUnits(def.Owner, def.Unit) == 0)
                    {
                        Fail(objective);
                    }
                    else if (AnyUnitInArea(def.Owner, def.Unit, def.Col, def.Row, def.Radius > 0f ? def.Radius : 2f))
                    {
                        Complete(objective);
                    }

                    break;
                case "CaptureArea":
                    if (AnyUnitInArea(def.Owner, string.Empty, def.Col, def.Row, def.Radius > 0f ? def.Radius : 2f))
                    {
                        objective.Progress += dt;
                        if (objective.Progress >= def.Amount)
                        {
                            Complete(objective);
                        }
                    }
                    else
                    {
                        objective.Progress = 0f;
                    }

                    break;
            }
        }

        /// <summary>
        /// Collecteds the player id
        /// </summary>
        /// <param name="playerId">The player id</param>
        /// <param name="resource">The resource</param>
        /// <returns>The float</returns>
        private float Collected(int playerId, string resource)
        {
            if (playerId < 0 || playerId >= _world.Players.Count || _world.Players[playerId] == null)
            {
                return 0f;
            }

            PlayerState player = _world.Players[playerId];
            switch (resource)
            {
                case "gold":
                    return player.TotalGoldCollected;
                case "wood":
                    return player.TotalWoodCollected;
                default:
                    return player.TotalFoodCollected;
            }
        }

        /// <summary>
        /// Completes the objective
        /// </summary>
        /// <param name="objective">The objective</param>
        private void Complete(ObjectiveRuntime objective)
        {
            objective.State = ObjectiveState.Completed;
            _world.Emit(new ObjectiveEvent
            {
                ObjectiveId = objective.Def.Id,
                State = ObjectiveState.Completed,
                Text = Localization.Loc.T(objective.Def.Text),
                Primary = objective.Def.Primary
            });

            RewardDef reward = objective.Def.Reward;
            if (reward != null && _world.HumanPlayerId >= 0)
            {
                PlayerState player = _world.Player(_world.HumanPlayerId);
                if (reward.Gold > 0) _world.GrantResource(player, ResourceKind.Gold, reward.Gold);
                if (reward.Wood > 0) _world.GrantResource(player, ResourceKind.Wood, reward.Wood);
                if (reward.Food > 0) _world.GrantResource(player, ResourceKind.Food, reward.Food);

                List<string> parts = new List<string>();
                if (reward.Gold > 0) parts.Add("+" + Localization.Loc.T("cost.gold_short", reward.Gold));
                if (reward.Wood > 0) parts.Add("+" + Localization.Loc.T("cost.wood_short", reward.Wood));
                if (reward.Food > 0) parts.Add("+" + Localization.Loc.T("cost.food_short", reward.Food));
                if (parts.Count > 0)
                {
                    _world.Alert("alert.secondary_completed", AlertKind.Success, string.Join(", ", parts));
                }
            }
            else if (objective.Def.Primary)
            {
                _world.Alert("alert.objective_completed", AlertKind.Success, objective.Def.Text);
            }
        }

        /// <summary>
        /// Fails the objective
        /// </summary>
        /// <param name="objective">The objective</param>
        private void Fail(ObjectiveRuntime objective)
        {
            objective.State = ObjectiveState.Failed;
            _world.Emit(new ObjectiveEvent
            {
                ObjectiveId = objective.Def.Id,
                State = ObjectiveState.Failed,
                Text = Localization.Loc.T(objective.Def.Text),
                Primary = objective.Def.Primary
            });
        }

        /// <summary>
        /// Finishes the victory
        /// </summary>
        /// <param name="victory">The victory</param>
        /// <param name="reason">The reason</param>
        private void Finish(bool victory, string reasonKey)
        {
            if (IsFinished)
            {
                return;
            }

            IsFinished = true;
            Victory = victory;
            EndReasonKey = reasonKey;
            _world.Emit(new MissionEndedEvent
            {
                Victory = victory,
                ReasonKey = reasonKey,
                Stars = MissionStars.Evaluate(victory, Objectives),
                CompletedTasks = MissionStars.CompletedTasks(victory, Objectives),
                TotalTasks = Objectives.Count
            });
        }

#if DEBUG
        /// <summary>Debug/testing helper: marks objectives and resolves the mission immediately.</summary>
        /// <param name="victory">True for victory, false for defeat.</param>
        public void ForceFinishForTesting(bool victory)
        {
            if (IsFinished)
            {
                return;
            }

            for (int i = 0; i < Objectives.Count; i++)
            {
                ObjectiveRuntime objective = Objectives[i];
                if (victory)
                {
                    objective.State = ObjectiveState.Completed;
                    objective.Progress = objective.Def.Amount;
                }
                else if (objective.Def.Primary)
                {
                    objective.State = ObjectiveState.Failed;
                }
            }

            Finish(victory, victory ? "alert.victory_reason" : "end.defeat_reason");
        }
#endif
    }
}
