//  --------------------------------------------------------------------------
//  File:MissionRuntime.cs
//  Alis Sample RTS - objectives, rewards and victory/defeat evaluation
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Missions
{
    /// <summary>Mutable runtime state of one mission objective.</summary>
    public sealed class ObjectiveRuntime
    {
        /// <summary>
        /// The def
        /// </summary>
        public ObjectiveDef Def;
        /// <summary>
        /// The pending
        /// </summary>
        public ObjectiveState State = ObjectiveState.Pending;
        /// <summary>
        /// The progress
        /// </summary>
        public float Progress;
    }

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

            foreach (ObjectiveRuntime objective in Objectives)
            {
                if (objective.State == ObjectiveState.Pending)
                {
                    EvaluatePending(objective);
                }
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

        /// <summary>
        /// Evaluates the pending using the specified objective
        /// </summary>
        /// <param name="objective">The objective</param>
        private void EvaluatePending(ObjectiveRuntime objective)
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
            _world.Emit(new MissionEndedEvent { Victory = victory, ReasonKey = reasonKey });
        }
    }
}
