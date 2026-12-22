//  --------------------------------------------------------------------------
//  File:SimWorld.Commands.cs
//  Alis Sample RTS - command processing and entity spawning
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Ai;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>
    /// The sim world class
    /// </summary>
    public sealed partial class SimWorld
    {
        /// <summary>
        /// The max queue length
        /// </summary>
        private const int MaxQueueLength = 5;

        /// <summary>Applies every command received since the previous tick.</summary>
        private void ApplyCommands()
        {
            if (_commands.Count == 0)
            {
                return;
            }

            SimCommand[] pending = _commands.ToArray();
            _commands.Clear();
            for (int i = 0; i < pending.Length; i++)
            {
                SimCommand command = pending[i];
                if (command.PlayerId < 0 || command.PlayerId >= Players.Count || Players[command.PlayerId] == null)
                {
                    continue;
                }

                switch (command)
                {
                    case MoveCommand move:
                        HandleMove(move);
                        break;
                    case PatrolCommand patrol:
                        HandlePatrol(patrol);
                        break;
                    case AttackCommand attack:
                        HandleAttack(attack);
                        break;
                    case StopCommand stop:
                        HandleStop(stop);
                        break;
                    case GatherCommand gather:
                        HandleGather(gather);
                        break;
                    case BuildCommand build:
                        HandleBuild(build);
                        break;
                    case RepairCommand repair:
                        HandleRepair(repair);
                        break;
                    case HuntCommand hunt:
                        HandleHunt(hunt);
                        break;
                    case SalvageCommand salvage:
                        HandleSalvage(salvage);
                        break;
                    case AssignWorkerCommand assign:
                        HandleAssignWorker(assign);
                        break;
                    case PlaceBuildingCommand place:
                        HandlePlaceBuilding(place);
                        break;
                    case TrainUnitCommand train:
                        HandleTrainUnit(train);
                        break;
                    case ResearchCommand research:
                        HandleResearch(research);
                        break;
                    case CraftCommand craft:
                        HandleCraft(craft);
                        break;
                    case EquipCommand equip:
                        HandleEquip(equip);
                        break;
                    case StanceCommand stance:
                        HandleStance(stance);
                        break;
                    case FormationCommand formation:
                        HandleFormation(formation);
                        break;
                    case ToggleWeaponCommand weapon:
                        HandleToggleWeapon(weapon);
                        break;
                    case CancelQueueCommand cancelQueue:
                        HandleCancelQueue(cancelQueue);
                        break;
                    case UpgradeBuildingCommand upgrade:
                        HandleUpgradeBuilding(upgrade);
                        break;
                    case SellLootCommand sell:
                        HandleSellLoot(sell);
                        break;
                    case ChooseHeroSkillCommand chooseSkill:
                        HandleChooseHeroSkill(chooseSkill);
                        break;
                    case UseAbilityCommand useAbility:
                        HandleUseAbility(useAbility);
                        break;
                    case ReviveHeroCommand reviveHero:
                        HandleReviveHero(reviveHero);
                        break;
                    case HeroAbilityCommand ability:
                        HandleHeroAbility(ability);
                        break;
                    case RallyCommand rally:
                        HandleRally(rally);
                        break;
                    case CrewCommand crew:
                        HandleCrew(crew);
                        break;
                    case MountCommand mount:
                        HandleMountCommand(mount);
                        break;
                    case DismountCommand dismount:
                        HandleDismountCommand(dismount);
                        break;
                    case EmbarkCommand embark:
                        HandleEmbarkCommand(embark);
                        break;
                    case DisembarkCommand disembark:
                        HandleDisembarkCommand(disembark);
                        break;
                    case TransferCommand transfer:
                        HandleTransferResources(transfer);
                        break;
                }
            }
        }

        /// <summary>Leaves the current building job (if any) and cancels pending path work.</summary>
        private void ReleaseUnitWork(Unit unit)
        {
            if (unit.WorkBuildingId >= 0 && TryGetBuilding(unit.WorkBuildingId, out Building work))
            {
                work.Workers.Remove(unit.Id);
            }

            unit.WorkBuildingId = -1;
            unit.ReturningCargo = false;
            unit.ReturnNodeId = -1;
            unit.GatherTimer = 0f;
            unit.BuildTimer = 0f;
            unit.Path?.Clear();
            unit.HasPath = false;
            unit.DirectMove = false;
            unit.PathPending = false;
            Pathfinder.Cancel(unit.Id);
        }

        /// <summary>Resolves the commands' unit ids into owned, alive units.</summary>
        private List<Unit> ResolveOwnedUnits(int playerId, int[] unitIds, bool workersOnly = false, bool militaryOnly = false, bool includeInactive = false)
        {
            List<Unit> result = new List<Unit>();
            if (unitIds == null)
            {
                return result;
            }

            for (int i = 0; i < unitIds.Length; i++)
            {
                if (TryGetUnit(unitIds[i], out Unit unit) && unit.OwnerId == playerId)
                {
                    if (!includeInactive && !CanUnitAct(unit)) continue;
                    if (workersOnly && !unit.Def.IsWorker) continue;
                    if (militaryOnly && !unit.Def.IsMilitary) continue;
                    result.Add(unit);
                }
            }

            return result;
        }

        /// <summary>
        /// Handles the move using the specified command
        /// </summary>
        /// <param name="command">The command</param>
        private void HandleMove(MoveCommand command)
        {
            List<Unit> units = ResolveOwnedUnits(command.PlayerId, command.UnitIds);
            units.RemoveAll(u => u.Def.IsStationary);
            if (units.Count == 0)
            {
                return;
            }

            Vector2 target = command.Destination;
            List<Vector2> slots = FormationLayouts.ComputeSlots(units, target, command.Formation);
            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                if (command.Queue && (unit.Order == UnitOrder.Move || unit.Order == UnitOrder.AttackMove) &&
                    (unit.State == UnitState.Moving || unit.HasPath || unit.PathPending))
                {
                    unit.QueuedMoves.Add(slots[i]);
                    continue;
                }

                ReleaseUnitWork(unit);
                unit.Order = command.AttackMove ? UnitOrder.AttackMove : UnitOrder.Move;
                unit.TargetId = -1;
                unit.Destination = slots[i];
                unit.Anchor = slots[i];
                unit.HasAnchor = true;
                unit.State = UnitState.Moving;
                unit.Formation = command.Formation;
                unit.QueuedMoves.Clear();
                unit.ChargeTravel = 0f;
                RequestMoveTo(unit, slots[i]);
            }
        }

        /// <summary>Orders units to patrol between their current position and a destination.</summary>
        /// <param name="command">The patrol command.</param>
        private void HandlePatrol(PatrolCommand command)
        {
            List<Unit> units = ResolveOwnedUnits(command.PlayerId, command.UnitIds);
            units.RemoveAll(u => u.Def.IsStationary);
            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                ReleaseUnitWork(unit);
                unit.Order = UnitOrder.Patrol;
                unit.TargetId = -1;
                unit.Anchor = unit.Pos;
                unit.HasAnchor = true;
                unit.Destination = command.Destination;
                unit.State = UnitState.Moving;
                unit.QueuedMoves.Clear();
                unit.ChargeTravel = 0f;
                RequestMoveTo(unit, command.Destination);
            }
        }

        /// <summary>
        /// Handles the attack using the specified command
        /// </summary>
        /// <param name="command">The command</param>
        private void HandleAttack(AttackCommand command)
        {
            if (!TryGetEntity(command.TargetId, out _, out _, out int owner, out _) || AreAllied(owner, command.PlayerId))
            {
                return;
            }

            List<Unit> units = ResolveOwnedUnits(command.PlayerId, command.UnitIds, militaryOnly: true);
            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                ReleaseUnitWork(unit);
                unit.Order = UnitOrder.Attack;
                unit.TargetId = command.TargetId;
                unit.QueuedMoves.Clear();
                unit.State = UnitState.Moving;
                unit.Anchor = unit.Pos;
                unit.HasAnchor = true;
                unit.AttackTimer = 0f;
                RequestMoveTo(unit, unit.Pos);
            }
        }

        /// <summary>
        /// Handles the stop using the specified command
        /// </summary>
        /// <param name="command">The command</param>
        private void HandleStop(StopCommand command)
        {
            List<Unit> units = ResolveOwnedUnits(command.PlayerId, command.UnitIds);
            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                ReleaseUnitWork(unit);
                unit.Order = UnitOrder.None;
                unit.TargetId = -1;
                unit.State = UnitState.Idle;
                unit.QueuedMoves.Clear();
                unit.ChargeTravel = 0f;
            }
        }

        /// <summary>
        /// Handles the gather using the specified command
        /// </summary>
        /// <param name="command">The command</param>
        private void HandleGather(GatherCommand command)
        {
            if (!TryGetNode(command.NodeId, out ResourceNode node))
            {
                return;
            }

            List<Unit> units = ResolveOwnedUnits(command.PlayerId, command.UnitIds, workersOnly: true);
            if (node.IsHunt)
            {
                HandleHunt(new HuntCommand { PlayerId = command.PlayerId, UnitIds = command.UnitIds, NodeId = command.NodeId });
                return;
            }

            if (node.IsGold)
            {
                if (units.Count > 0)
                {
                    Alert("alert.gold_needs_mine", AlertKind.Warning);
                }

                return;
            }

            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                ReleaseUnitWork(unit);
                unit.Order = UnitOrder.Gather;
                unit.TargetId = node.Id;
                unit.CarryNodeId = node.Id;
                unit.State = UnitState.Moving;
                unit.GatherTimer = 0f;
                Vector2 spot = FindSpotNearNode(node, unit.Pos);
                RequestMoveTo(unit, spot);
            }
        }

        /// <summary>
        /// Handles the build using the specified command
        /// </summary>
        /// <param name="command">The command</param>
        private void HandleBuild(BuildCommand command)
        {
            if (!TryGetBuilding(command.BuildingId, out Building building) || building.OwnerId != command.PlayerId || building.Complete)
            {
                return;
            }

            List<Unit> units = ResolveOwnedUnits(command.PlayerId, command.UnitIds, workersOnly: true);
            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                ReleaseUnitWork(unit);
                unit.Order = UnitOrder.Build;
                unit.TargetId = building.Id;
                unit.State = UnitState.Moving;
                Vector2 spot = FindSpotNearBuilding(building, unit.Pos);
                RequestMoveTo(unit, spot);
            }
        }

        /// <summary>Orders workers to repair a damaged owned building.</summary>
        /// <param name="command">The repair command.</param>
        private void HandleRepair(RepairCommand command)
        {
            PlayerState player = Player(command.PlayerId);
            if (!TryGetBuilding(command.BuildingId, out Building building) || building.OwnerId != player.Id || !building.Complete)
            {
                return;
            }

            if (building.Hp >= building.MaxHp - 0.01f && building.BurnTime <= 0f)
            {
                if (player.IsHuman) Alert("alert.building_not_damaged", AlertKind.Info);
                return;
            }

            List<Unit> units = ResolveOwnedUnits(command.PlayerId, command.UnitIds, workersOnly: true);
            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                ReleaseUnitWork(unit);
                unit.Order = UnitOrder.Repair;
                unit.TargetId = building.Id;
                unit.State = UnitState.Moving;
                RequestMoveTo(unit, FindSpotNearBuilding(building, unit.Pos));
            }
        }

        /// <summary>Orders workers to hunt an animal node for food.</summary>
        /// <param name="command">The hunt command.</param>
        private void HandleHunt(HuntCommand command)
        {
            if (!TryGetNode(command.NodeId, out ResourceNode node) || !node.IsHunt)
            {
                return;
            }

            List<Unit> units = ResolveOwnedUnits(command.PlayerId, command.UnitIds, workersOnly: true);
            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                ReleaseUnitWork(unit);
                unit.Order = UnitOrder.Hunt;
                unit.TargetId = node.Id;
                unit.CarryNodeId = node.Id;
                unit.State = UnitState.Moving;
                RequestMoveTo(unit, FindSpotNearNode(node, unit.Pos));
            }
        }

        /// <summary>
        /// Handles the salvage using the specified command
        /// </summary>
        /// <param name="command">The command</param>
        private void HandleSalvage(SalvageCommand command)
        {
            if (!TryGetCorpse(command.CorpseId, out Corpse corpse))
            {
                return;
            }

            List<Unit> units = ResolveOwnedUnits(command.PlayerId, command.UnitIds, workersOnly: true);
            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                ReleaseUnitWork(unit);
                unit.Order = UnitOrder.Salvage;
                unit.TargetId = corpse.Id;
                unit.State = UnitState.Moving;
                RequestMoveTo(unit, corpse.Pos);
            }
        }

        /// <summary>
        /// Handles the assign worker using the specified command
        /// </summary>
        /// <param name="command">The command</param>
        private void HandleAssignWorker(AssignWorkerCommand command)
        {
            if (!TryGetBuilding(command.BuildingId, out Building building) || building.OwnerId != command.PlayerId || !building.Complete)
            {
                return;
            }

            if (building.Def.WorkerSlots <= 0)
            {
                return;
            }

            List<Unit> units = ResolveOwnedUnits(command.PlayerId, command.UnitIds, workersOnly: true);
            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                if (building.Workers.Count >= building.Def.WorkerSlots)
                {
                    if (command.PlayerId == HumanPlayerId)
                    {
                        Alert("alert.building_workers_full", AlertKind.Warning, building.Def.Name);
                    }

                    break;
                }

                ReleaseUnitWork(unit);
                unit.CarryAmount = 0f;
                unit.GatherTimer = 0f;
                building.Workers.Add(unit.Id);
                unit.WorkBuildingId = building.Id;
                unit.Order = UnitOrder.Work;
                unit.TargetId = building.Id;
                unit.State = UnitState.Moving;
                Vector2 spot = FindSpotNearBuilding(building, unit.Pos);
                RequestMoveTo(unit, spot);
            }
        }

        /// <summary>
        /// Handles the place building using the specified command
        /// </summary>
        /// <param name="command">The command</param>
        private void HandlePlaceBuilding(PlaceBuildingCommand command)
        {
            PlayerState player = Player(command.PlayerId);
            if (!Db.TryBuilding(command.DefId, out BuildingDef def) || !def.Buildable)
            {
                return;
            }

            if (def.Faction != player.Faction)
            {
                return;
            }

            if (def.MaxCount > 0 && CountBuildings(player.Id, def.Id) >= def.MaxCount)
            {
                if (player.IsHuman) Alert("alert.building_limit_reached", AlertKind.Warning, def.MaxCount, def.Name);
                return;
            }

            if (!string.IsNullOrEmpty(def.RequiresBuilding) && CountBuildings(player.Id, def.RequiresBuilding) == 0)
            {
                if (player.IsHuman) Alert("place.requires_building", AlertKind.Warning, Db.TryBuilding(def.RequiresBuilding, out BuildingDef required) ? required.Name : def.RequiresBuilding);
                return;
            }

            if (!string.IsNullOrEmpty(def.RequiresTech) && !player.Techs.Contains(def.RequiresTech))
            {
                if (player.IsHuman)
                {
                    string techName = Db.TryTech(def.RequiresTech, out TechDef requiredTech) ? Localization.Loc.T(requiredTech.Name) : def.RequiresTech;
                    Alert("place.requires_tech", AlertKind.Warning, def.Name, techName);
                }

                return;
            }

            if (def.RequiresCoast && !IsFootprintOnCoast(command.Col, command.Row, def.Width, def.Height))
            {
                if (player.IsHuman) Alert("place.requires_coast", AlertKind.Warning, def.Name);
                return;
            }

            if (!Map.IsAreaFreeForBuilding(command.Col, command.Row, def.Width, def.Height, def.RequiresGoldNode, out PlacementError error))
            {
                if (player.IsHuman)
                {
                    Alert("alert.cannot_build_here", AlertKind.Warning, Localization.Loc.T(MapGrid.PlacementErrorKey(error)));
                }

                return;
            }

            if (def.RequiresGoldNode)
            {
                int nodeId = Map.NodeAt(command.Col, command.Row);
                if (nodeId < 0 || !TryGetNode(nodeId, out ResourceNode node) || !node.IsGold || node.Covered)
                {
                    if (player.IsHuman) Alert("alert.mine_needs_gold_node", AlertKind.Warning);
                    return;
                }
            }

            if (!CanAfford(player, def.Gold, def.Wood, 0))
            {
                if (player.IsHuman) Alert("alert.not_enough_resources_build", AlertKind.Warning);
                return;
            }

            Spend(player, def.Gold, def.Wood, 0);
            Building building = SpawnBuilding(def.Id, player.Id, command.Col, command.Row, false);

            // Automatically send the closest idle worker to the new site.
            Unit bestWorker = null;
            float bestDistance = 14f;
            foreach (Unit unit in Units)
            {
                if (unit.IsDead || unit.OwnerId != player.Id || !unit.Def.IsWorker) continue;
                if (unit.Order != UnitOrder.None || unit.State != UnitState.Idle) continue;
                float distance = Vector2.Distance(unit.Pos, building.Center);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestWorker = unit;
                }
            }

            if (bestWorker != null)
            {
                ReleaseUnitWork(bestWorker);
                bestWorker.Order = UnitOrder.Build;
                bestWorker.TargetId = building.Id;
                bestWorker.State = UnitState.Moving;
                RequestMoveTo(bestWorker, FindSpotNearBuilding(building, bestWorker.Pos));
            }
        }

        /// <summary>
        /// Handles the train unit using the specified command
        /// </summary>
        /// <param name="command">The command</param>
        private void HandleTrainUnit(TrainUnitCommand command)
        {
            PlayerState player = Player(command.PlayerId);
            if (!TryGetBuilding(command.BuildingId, out Building building) || building.OwnerId != player.Id || !building.Complete)
            {
                return;
            }

            if (!Db.TryUnit(command.UnitDefId, out UnitDef def) || !building.Def.Trains.Contains(def.Id))
            {
                return;
            }

            if (!IsUnitUnlocked(player, def.Id))
            {
                if (player.IsHuman) Alert("alert.unit_locked", AlertKind.Warning, def.Name);
                return;
            }

            if (building.Queue.Count >= MaxQueueLength)
            {
                if (player.IsHuman) Alert("alert.production_queue_full", AlertKind.Warning);
                return;
            }

            if (def.IsHero)
            {
                int existing = 0;
                foreach (Unit unit in Units)
                {
                    if (!unit.IsDead && unit.OwnerId == player.Id && unit.DefId == def.Id) existing++;
                }

                foreach (Building other in Buildings)
                {
                    if (other.OwnerId == player.Id && !other.IsDead)
                    {
                        foreach (QueueItem item in other.Queue)
                        {
                            if (item.Kind == QueueKind.Unit && item.DefId == def.Id) existing++;
                        }
                    }
                }

                if (existing > 0)
                {
                    if (player.IsHuman) Alert("alert.hero_already", AlertKind.Warning, def.Name);
                    return;
                }
            }

            bool custom = command.Loadout.HasValue;
            UnitTrainPlan plan;
            if (custom)
            {
                plan = UnitDesigner.Plan(Db, player, def, building.Def, command.Loadout.Value, true);
                if (!plan.IsValid)
                {
                    if (player.IsHuman) Alert(plan.ErrorKey, AlertKind.Warning);
                    return;
                }
            }
            else
            {
                if (building.Def.TrainingMode == "ranged" && !HasAvailableRangedWeapon(player))
                {
                    if (player.IsHuman) Alert("alert.ranged_weapon_needed", AlertKind.Warning);
                    return;
                }

                plan = UnitDesigner.Plan(Db, player, def, building.Def, default, false);
            }

            if (GetPopUsed(player) + def.Pop > GetPopCap(player))
            {
                if (player.IsHuman) Alert("alert.population_limit", AlertKind.Warning);
                return;
            }

            if (!CanAfford(player, plan.Gold, plan.Wood, plan.Food))
            {
                if (player.IsHuman) Alert("alert.not_enough_resources", AlertKind.Warning);
                return;
            }

            Spend(player, plan.Gold, plan.Wood, plan.Food);
            if (custom)
            {
                UnitDesigner.ConsumeStock(player, plan);
            }

            QueueItem queueItem = new QueueItem(QueueKind.Unit, def.Id, plan.Seconds)
            {
                RefundGold = plan.Gold,
                RefundWood = plan.Wood,
                RefundFood = plan.Food,
                StockPieces = custom ? plan.StockPieces : null
            };
            if (custom)
            {
                queueItem.HasCustomLoadout = true;
                queueItem.Loadout = command.Loadout.Value;
            }

            building.Queue.Add(queueItem);
        }

        /// <summary>
        /// Hases the available ranged weapon using the specified player
        /// </summary>
        /// <param name="player">The player</param>
        /// <returns>The bool</returns>
        private bool HasAvailableRangedWeapon(PlayerState player)
        {
            foreach (EquipmentDef item in Db.Equipment)
            {
                if (item.Kind == "weapon" && item.Ranged && player.AvailableEquipment.Contains(item.Id))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Handles the research using the specified command
        /// </summary>
        /// <param name="command">The command</param>
        private void HandleResearch(ResearchCommand command)
        {
            PlayerState player = Player(command.PlayerId);
            if (!TryGetBuilding(command.BuildingId, out Building building) || building.OwnerId != player.Id || !building.Complete || !building.Def.Research)
            {
                return;
            }

            if (!Db.TryTech(command.TechId, out TechDef tech) || player.Techs.Contains(tech.Id))
            {
                return;
            }

            if (!string.IsNullOrEmpty(tech.Faction) && tech.Faction != player.Faction)
            {
                if (player.IsHuman) Alert("alert.research_unavailable", AlertKind.Warning, tech.Name);
                return;
            }

            if (!string.IsNullOrEmpty(tech.RequiresTech) && !player.Techs.Contains(tech.RequiresTech))
            {
                if (player.IsHuman && Db.TryTech(tech.RequiresTech, out TechDef required))
                {
                    Alert("alert.research_requires", AlertKind.Warning, tech.Name, required.Name);
                }

                return;
            }

            if (building.Queue.Count >= MaxQueueLength)
            {
                if (player.IsHuman) Alert("alert.research_queue_full", AlertKind.Warning);
                return;
            }

            foreach (Building other in Buildings)
            {
                if (other.OwnerId != player.Id || other.IsDead) continue;
                foreach (QueueItem item in other.Queue)
                {
                    if (item.Kind == QueueKind.Tech && item.DefId == tech.Id)
                    {
                        if (player.IsHuman) Alert("alert.research_already", AlertKind.Info, tech.Name);
                        return;
                    }
                }
            }

            if (!CanAfford(player, tech.CostGold, tech.CostWood, 0))
            {
                if (player.IsHuman) Alert("alert.not_enough_resources_research", AlertKind.Warning);
                return;
            }

            Spend(player, tech.CostGold, tech.CostWood, 0);
            building.Queue.Add(new QueueItem(QueueKind.Tech, tech.Id, tech.Seconds)
            {
                RefundGold = tech.CostGold,
                RefundWood = tech.CostWood
            });
        }

        /// <summary>
        /// Handles the craft using the specified command
        /// </summary>
        /// <param name="command">The command</param>
        private void HandleCraft(CraftCommand command)
        {
            PlayerState player = Player(command.PlayerId);
            if (!TryGetBuilding(command.BuildingId, out Building building) || building.OwnerId != player.Id || !building.Complete || !building.Def.Research)
            {
                return;
            }

            if (!Db.TryEquipment(command.EquipmentId, out EquipmentDef equipment) || !CanCraftEquipment(player, equipment.Id))
            {
                if (player.IsHuman)
                {
                    if (Db.TryEquipment(command.EquipmentId, out EquipmentDef known))
                    {
                        Alert(known.NeedsCrafting && !player.Techs.Contains(known.Tech) ? "alert.research_first" : "alert.already_available", AlertKind.Info, known.Name);
                    }
                }

                return;
            }

            if (building.Queue.Count >= MaxQueueLength)
            {
                if (player.IsHuman) Alert("alert.research_queue_full", AlertKind.Warning);
                return;
            }

            foreach (Building other in Buildings)
            {
                if (other.OwnerId != player.Id || other.IsDead) continue;
                foreach (QueueItem item in other.Queue)
                {
                    if (item.Kind == QueueKind.Craft && item.DefId == equipment.Id)
                    {
                        if (player.IsHuman) Alert("alert.already_crafting", AlertKind.Info, equipment.Name);
                        return;
                    }
                }
            }

            if (!CanAfford(player, equipment.CostGold, equipment.CostWood, 0))
            {
                if (player.IsHuman) Alert("alert.not_enough_resources_craft", AlertKind.Warning);
                return;
            }

            Spend(player, equipment.CostGold, equipment.CostWood, 0);
            building.Queue.Add(new QueueItem(QueueKind.Craft, equipment.Id, equipment.CraftSeconds)
            {
                RefundGold = equipment.CostGold,
                RefundWood = equipment.CostWood
            });
        }

        /// <summary>
        /// Handles the equip using the specified command
        /// </summary>
        /// <param name="command">The command</param>
        private void HandleEquip(EquipCommand command)
        {
            PlayerState player = Player(command.PlayerId);
            List<Unit> units = ResolveOwnedUnits(command.PlayerId, command.UnitIds);
            string slot = command.Slot ?? string.Empty;
            string equipmentId = command.EquipmentId ?? string.Empty;

            EquipmentDef equipment = null;
            if (!string.IsNullOrEmpty(equipmentId))
            {
                if (!Db.TryEquipment(equipmentId, out equipment) || equipment.Hidden || !UnitDesigner.HasAccess(player, equipmentId))
                {
                    if (player.IsHuman) Alert("alert.equipment_not_available", AlertKind.Warning);
                    return;
                }
            }

            bool needsStock = equipment != null && !player.AvailableEquipment.Contains(equipment.Id);
            bool stockWarned = false;
            foreach (Unit unit in units)
            {
                Loadout loadout = unit.Loadout;
                switch (slot)
                {
                    case "primary":
                        if (!unit.Def.CanEquipWeapons || equipment == null || equipment.Kind != "weapon" || equipment.Id == "fists")
                        {
                            continue;
                        }

                        loadout.Primary = equipment.Id;
                        if (loadout.Secondary == equipment.Id) loadout.Secondary = string.Empty;
                        if (equipment.Ranged || equipment.TwoHanded) loadout.Shield = string.Empty;
                        break;
                    case "secondary":
                        if (!unit.Def.CanEquipWeapons || (equipment != null && equipment.Kind != "weapon" || equipmentId == "fists"))
                        {
                            continue;
                        }

                        if (equipment != null && equipment.Id == loadout.Primary)
                        {
                            if (player.IsHuman) Alert("alert.weapon_two_slots", AlertKind.Warning);
                            continue;
                        }

                        loadout.Secondary = equipment?.Id ?? string.Empty;
                        if (equipment != null && (equipment.TwoHanded || equipment.Ranged))
                        {
                            loadout.Shield = string.Empty;
                        }

                        break;
                    case "shield":
                        if (!unit.Def.CanEquipShield || (equipment != null && equipment.Kind != "shield"))
                        {
                            continue;
                        }

                        if (equipment != null && Db.TryEquipment(loadout.Primary, out EquipmentDef primary) &&
                            (primary.Ranged || primary.TwoHanded || (Db.TryEquipment(loadout.Secondary, out EquipmentDef secondary) && secondary.TwoHanded)))
                        {
                            if (player.IsHuman)
                            {
                                Alert(primary.Ranged ? "alert.no_shield_with_bow" : "alert.no_shield_with_two_handed", AlertKind.Warning);
                            }

                            continue;
                        }

                        loadout.Shield = equipment?.Id ?? string.Empty;
                        break;
                    default:
                        continue;
                }

                string current = slot == "primary" ? unit.Loadout.Primary : slot == "secondary" ? unit.Loadout.Secondary : unit.Loadout.Shield;
                if (current == (equipment?.Id ?? string.Empty) && loadout.Primary == unit.Loadout.Primary &&
                    loadout.Secondary == unit.Loadout.Secondary && loadout.Shield == unit.Loadout.Shield)
                {
                    continue;
                }

                if (needsStock)
                {
                    if (player.LootStockOf(equipment.Id) <= 0)
                    {
                        if (player.IsHuman && !stockWarned)
                        {
                            stockWarned = true;
                            Alert("alert.equipment_stock_empty", AlertKind.Warning, equipment.Name);
                        }

                        continue;
                    }

                    UnitDesigner.ConsumeOne(player, equipment.Id);
                }

                unit.Loadout = loadout;
            }
        }

        /// <summary>
        /// Handles the stance using the specified command
        /// </summary>
        /// <param name="command">The command</param>
        private void HandleStance(StanceCommand command)
        {
            List<Unit> units = ResolveOwnedUnits(command.PlayerId, command.UnitIds, militaryOnly: true);
            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                unit.Stance = command.Stance;
                if (command.Stance == Stance.Defensive || command.Stance == Stance.HoldGround)
                {
                    if (!unit.HasAnchor || command.Stance == Stance.HoldGround)
                    {
                        unit.Anchor = unit.Pos;
                        unit.HasAnchor = true;
                    }
                }
            }
        }

        /// <summary>
        /// Handles the formation using the specified command
        /// </summary>
        /// <param name="command">The command</param>
        private void HandleFormation(FormationCommand command)
        {
            List<Unit> units = ResolveOwnedUnits(command.PlayerId, command.UnitIds);
            for (int i = 0; i < units.Count; i++)
            {
                units[i].Formation = command.Formation;
            }
        }

        /// <summary>Uses the active support ability of a unit.</summary>
        /// <param name="command">The use ability command.</param>
        private void HandleUseAbility(UseAbilityCommand command)
        {
            if (!TryGetUnit(command.UnitId, out Unit caster) || caster.OwnerId != command.PlayerId)
            {
                return;
            }

            ExecuteSupportAbility(caster);
        }

        /// <summary>Resolves a support ability (heal, area damage, statuses, summon and scrying pulse).</summary>
        /// <param name="caster">Unit using the ability.</param>
        private void ExecuteSupportAbility(Unit caster)
        {
            UnitDef def = caster.Def;
            if (string.IsNullOrEmpty(def.AbilityId) || string.IsNullOrEmpty(def.AbilityEffect))
            {
                return;
            }

            PlayerState player = Player(caster.OwnerId);
            if (caster.AbilityCooldownLeft > 0f)
            {
                if (player.IsHuman) Alert("alert.ability_preparing", AlertKind.Info, def.AbilityName, MathF.Ceiling(caster.AbilityCooldownLeft));
                return;
            }

            caster.AbilityCooldownLeft = def.AbilityCooldown;
            float radius = MathF.Max(0.1f, def.AbilityRadius);
            float duration = def.AbilityDuration > 0f ? def.AbilityDuration : 3f;
            int affected = 0;
            float abilityPower = 1f + MathF.Max(0f, player.AbilityBonus);
            float abilityValue = def.AbilityValue * abilityPower;
            float statusValue = (def.AbilityStatusValue > 0f ? def.AbilityStatusValue : def.AbilityValue) * abilityPower;
            switch (def.AbilityEffect)
            {
                case "heal":
                    affected = HealAllies(caster, radius, abilityValue);
                    break;
                case "areaDamage":
                    affected = DamageEnemiesInArea(caster, radius, abilityValue);
                    break;
                case "blindBurn":
                    foreach (Unit target in Units)
                    {
                        if (target.IsDead || AreAllied(target.OwnerId, caster.OwnerId) || Vector2.Distance(target.Pos, caster.Pos) > radius) continue;
                        ApplyStatus(target, StatusKind.Blindness, duration, 1f, caster.OwnerId);
                        ApplyStatus(target, StatusKind.Burn, duration, statusValue, caster.OwnerId);
                        affected++;
                    }

                    Emit(new AreaDamageEvent { CasterId = caster.Id, Center = caster.Pos, Radius = radius, Damage = def.AbilityValue, AffectedCount = affected });
                    break;
                case "armorPoison":
                    foreach (Unit target in Units)
                    {
                        if (target.IsDead || AreAllied(target.OwnerId, caster.OwnerId) || Vector2.Distance(target.Pos, caster.Pos) > radius) continue;
                        ApplyStatus(target, StatusKind.ArmorBreak, duration, def.AbilityValue, caster.OwnerId);
                        ApplyStatus(target, StatusKind.Poison, duration, statusValue, caster.OwnerId);
                        affected++;
                    }

                    Emit(new AreaDamageEvent { CasterId = caster.Id, Center = caster.Pos, Radius = radius, Damage = def.AbilityValue, AffectedCount = affected });
                    break;
                case "healSummon":
                    affected += HealAllies(caster, radius, abilityValue);
                    if (!string.IsNullOrEmpty(def.AbilitySummon) && Db.TryUnit(def.AbilitySummon, out UnitDef summonDef))
                    {
                        Vector2 spawn = caster.Pos + new Vector2(1f, 0f);
                        SpawnUnit(summonDef, caster.OwnerId, spawn, false, DefaultLoadout(summonDef, null, player));
                        affected++;
                    }

                    break;
            }

            if (def.AbilityRevealRadius > 0f)
            {
                RevealPulse(caster.OwnerId, caster.Pos, def.AbilityRevealRadius, duration);
            }

            if (def.AbilityZoneRadius > 0f && def.AbilityZoneDuration > 0f && def.AbilityZoneHealPerSecond > 0f)
            {
                HealingZones.Add(new HealingZone
                {
                    Id = NextId(),
                    OwnerId = caster.OwnerId,
                    Pos = caster.Pos,
                    Radius = def.AbilityZoneRadius,
                    TimeLeft = def.AbilityZoneDuration,
                    HealPerSecond = def.AbilityZoneHealPerSecond * abilityPower
                });
            }

            if (player.IsHuman)
            {
                Alert("alert.support_ability_used", AlertKind.Success, def.Name, def.AbilityName, affected);
            }
        }

        private int HealAllies(Unit caster, float radius, float amount)
        {
            int healed = 0;
            foreach (Unit ally in Units)
            {
                if (ally.IsDead || !AreAllied(ally.OwnerId, caster.OwnerId) || Vector2.Distance(ally.Pos, caster.Pos) > radius)
                {
                    continue;
                }

                if (ally.Hp < ally.MaxHp)
                {
                    ally.Hp = MathF.Min(ally.MaxHp, ally.Hp + amount);
                    healed++;
                }
            }

            return healed;
        }

        private int DamageEnemiesInArea(Unit caster, float radius, float rawDamage)
        {
            UnitDef def = caster.Def;
            int hit = 0;
            foreach (Unit target in Units)
            {
                if (target.IsDead || AreAllied(target.OwnerId, caster.OwnerId) || Vector2.Distance(target.Pos, caster.Pos) > radius)
                {
                    continue;
                }

                float damage = MathF.Max(1f, rawDamage * (1f - GetUnitArmor(target)));
                target.Hp = MathF.Max(0f, target.Hp - damage);
                if (!string.IsNullOrEmpty(def.AbilityStatus) && StatusRules.TryParseStatus(def.AbilityStatus, out StatusKind statusKind))
                {
                    ApplyStatus(target, statusKind, def.AbilityStatusDuration > 0f ? def.AbilityStatusDuration : def.AbilityDuration,
                        (def.AbilityStatusValue > 0f ? def.AbilityStatusValue : def.AbilityValue) * (1f + MathF.Max(0f, Player(caster.OwnerId).AbilityBonus)), caster.OwnerId);
                }

                hit++;
                if (target.Hp <= 0f)
                {
                    KillUnit(target, caster);
                }
            }

            Emit(new AreaDamageEvent { CasterId = caster.Id, Center = caster.Pos, Radius = radius, Damage = rawDamage, AffectedCount = hit });
            return hit;
        }

        /// <summary>Revives a fallen hero at the player's main building for a cost.</summary>
        /// <param name="command">The revive hero command.</param>
        private void HandleReviveHero(ReviveHeroCommand command)
        {
            PlayerState player = Player(command.PlayerId);
            if (!Db.TryUnit(command.UnitDefId, out UnitDef def) || !def.IsHero || def.Faction != player.Faction)
            {
                return;
            }

            if (!player.FallenHeroes.Contains(def.Id))
            {
                if (player.IsHuman) Alert("alert.hero_not_fallen", AlertKind.Info, def.Name);
                return;
            }

            Building main = null;
            foreach (Building building in Buildings)
            {
                if (!building.IsDead && building.OwnerId == player.Id && building.Complete && building.Def.PopCapBonus > 0)
                {
                    main = building;
                    break;
                }
            }

            if (main == null)
            {
                if (player.IsHuman) Alert("alert.hero_revive_needs_hq", AlertKind.Warning);
                return;
            }

            int gold = HeroReviveGold(def);
            int wood = HeroReviveWood(def);
            int food = HeroReviveFood(def);
            if (!CanAfford(player, gold, wood, food))
            {
                if (player.IsHuman) Alert("alert.not_enough_resources_revive", AlertKind.Warning);
                return;
            }

            Spend(player, gold, wood, food);
            player.FallenHeroes.Remove(def.Id);
            Vector2 spawnPoint = FindSpotNearBuilding(main, main.Center);
            SpawnUnit(def, player.Id, spawnPoint, false, DefaultLoadout(def, main.Def, player));
            if (player.IsHuman) Alert("alert.hero_revived", AlertKind.Success, def.Name);
        }

        /// <summary>Sells recovered equipment stock at half value.</summary>
        /// <param name="command">The sell loot command.</param>
        private void HandleSellLoot(SellLootCommand command)
        {
            PlayerState player = Player(command.PlayerId);
            if (!Db.TryEquipment(command.EquipmentId, out EquipmentDef def) || command.Amount <= 0)
            {
                return;
            }

            int stock = player.LootStockOf(command.EquipmentId);
            if (stock < command.Amount)
            {
                if (player.IsHuman) Alert("alert.not_enough_loot", AlertKind.Warning, def.Name);
                return;
            }

            int gold = UnitDesigner.SellValue(def) * command.Amount;
            for (int i = 0; i < command.Amount; i++)
            {
                UnitDesigner.ConsumeOne(player, command.EquipmentId);
            }

            if (gold > 0) GrantResource(player, ResourceKind.Gold, gold);
            if (player.IsHuman) Alert("alert.loot_sold", AlertKind.Success, def.Name, command.Amount, gold);
        }

        /// <summary>Starts upgrading a completed building to its documented upgraded form.</summary>
        /// <param name="command">The upgrade command.</param>
        private void HandleUpgradeBuilding(UpgradeBuildingCommand command)
        {
            PlayerState player = Player(command.PlayerId);
            if (!TryGetBuilding(command.BuildingId, out Building building) || building.OwnerId != player.Id || !building.Complete)
            {
                return;
            }

            if (!string.IsNullOrEmpty(building.UpgradingTo) && building.UpgradeRemaining > 0f)
            {
                if (player.IsHuman) Alert("alert.already_upgrading", AlertKind.Info);
                return;
            }

            BuildingDef current = building.Def;
            if (string.IsNullOrEmpty(current.UpgradesTo) || !Db.TryBuilding(current.UpgradesTo, out BuildingDef target))
            {
                if (player.IsHuman) Alert("alert.upgrade_not_available", AlertKind.Info);
                return;
            }

            if (!CanAfford(player, current.UpgradeCostGold, current.UpgradeCostWood, 0))
            {
                if (player.IsHuman) Alert("alert.not_enough_resources_upgrade", AlertKind.Warning);
                return;
            }

            Spend(player, current.UpgradeCostGold, current.UpgradeCostWood, 0);
            building.UpgradingTo = target.Id;
            building.UpgradeTotal = MathF.Max(0.1f, current.UpgradeSeconds);
            building.UpgradeRemaining = building.UpgradeTotal;
            if (player.IsHuman) Alert("notify.upgrade_started", AlertKind.Info, target.Name);
        }

        /// <summary>Completes a building upgrade, swapping its definition and refreshing derived stats.</summary>
        /// <param name="building">Building whose upgrade finished.</param>
        internal void CompleteBuildingUpgrade(Building building)
        {
            if (building == null || string.IsNullOrEmpty(building.UpgradingTo) || !Db.TryBuilding(building.UpgradingTo, out BuildingDef target))
            {
                return;
            }

            building.DefId = target.Id;
            building.Def = target;
            building.MaxHp = target.Hp;
            building.Hp = target.Hp;
            building.BuildProgress = 1f;
            building.Complete = true;
            building.UpgradingTo = string.Empty;
            building.UpgradeRemaining = 0f;
            building.UpgradeTotal = 0f;
            Physics?.AddBuilding(building);
            Emit(new BuildingCompletedEvent { BuildingId = building.Id, DefId = target.Id, OwnerId = building.OwnerId });
            if (building.OwnerId == HumanPlayerId)
            {
                Alert("alert.building_upgraded", AlertKind.Success, target.Name);
            }
        }

        /// <summary>Cancels one queue entry, refunds its resources and restores any consumed loot stock.</summary>
        /// <param name="command">The cancel queue command.</param>
        private void HandleCancelQueue(CancelQueueCommand command)
        {
            PlayerState player = Player(command.PlayerId);
            if (!TryGetBuilding(command.BuildingId, out Building building) || building.OwnerId != player.Id)
            {
                return;
            }

            if (command.QueueIndex < 0 || command.QueueIndex >= building.Queue.Count)
            {
                return;
            }

            QueueItem item = building.Queue[command.QueueIndex];
            building.Queue.RemoveAt(command.QueueIndex);
            if (item.RefundGold > 0) GrantResource(player, ResourceKind.Gold, item.RefundGold);
            if (item.RefundWood > 0) GrantResource(player, ResourceKind.Wood, item.RefundWood);
            if (item.RefundFood > 0) GrantResource(player, ResourceKind.Food, item.RefundFood);
            if (item.StockPieces != null)
            {
                for (int i = 0; i < item.StockPieces.Length; i++)
                {
                    UnitDesigner.AddStock(player, item.StockPieces[i]);
                }
            }

            if (player.IsHuman) Alert("notify.queue_cancelled", AlertKind.Info);
        }

        /// <summary>Chooses a pending hero skill and applies its permanent effect.</summary>
        /// <param name="command">The choose hero skill command.</param>
        private void HandleChooseHeroSkill(ChooseHeroSkillCommand command)
        {
            PlayerState player = Player(command.PlayerId);
            if (!TryGetUnit(command.UnitId, out Unit hero) || hero.OwnerId != player.Id || !hero.Def.IsHero)
            {
                return;
            }

            if (hero.PendingSkillPicks <= 0)
            {
                if (player.IsHuman) Alert("alert.skill_not_available", AlertKind.Warning);
                return;
            }

            HeroSkillDef chosen = null;
            foreach (HeroSkillDef skill in hero.Def.HeroSkills)
            {
                if (skill.Id == command.SkillId && skill.Level <= hero.Level && !hero.LearnedHeroSkills.Contains(skill.Id))
                {
                    chosen = skill;
                    break;
                }
            }

            if (chosen == null)
            {
                if (player.IsHuman) Alert("alert.skill_not_available", AlertKind.Warning);
                return;
            }

            hero.LearnedHeroSkills.Add(chosen.Id);
            hero.PendingSkillPicks--;
            switch (chosen.Effect)
            {
                case "heroDamage":
                    hero.SkillDamageBonus += chosen.EffectValue;
                    break;
                case "maxHealth":
                    float bonus = hero.MaxHp * chosen.EffectValue;
                    hero.MaxHp += bonus;
                    hero.Hp = MathF.Min(hero.MaxHp, hero.Hp + bonus);
                    break;
                case "commandAura":
                    hero.SkillAuraBonus = MathF.Max(hero.SkillAuraBonus, chosen.EffectValue);
                    hero.SkillAuraRadius = MathF.Max(hero.SkillAuraRadius, chosen.EffectValue >= 0.15f ? 6f : 5.5f);
                    break;
                case "abilityPower":
                    hero.SkillAbilityPowerBonus += chosen.EffectValue;
                    break;
                case "abilityRadius":
                    hero.SkillAbilityRadiusBonus += chosen.EffectValue;
                    break;
                case "abilityCooldown":
                    hero.SkillCooldownReduction = MathF.Min(0.6f, hero.SkillCooldownReduction + chosen.EffectValue);
                    break;
                case "armorBonus":
                    hero.SkillArmorBonus += chosen.EffectValue;
                    break;
            }

            if (player.IsHuman) Alert("alert.hero_skill_chosen", AlertKind.Success, chosen.Name);
        }

        /// <summary>Cycles the weapon preference of the selected military units.</summary>
        /// <param name="command">The toggle weapon command.</param>
        private void HandleToggleWeapon(ToggleWeaponCommand command)
        {
            List<Unit> units = ResolveOwnedUnits(command.PlayerId, command.UnitIds, militaryOnly: true);
            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                unit.WeaponPreference = unit.WeaponPreference == WeaponPreference.Auto
                    ? WeaponPreference.Primary
                    : unit.WeaponPreference == WeaponPreference.Primary
                        ? WeaponPreference.Secondary
                        : WeaponPreference.Auto;
            }
        }

        /// <summary>
        /// Handles the hero ability using the specified command
        /// </summary>
        /// <param name="command">The command</param>
        private void HandleHeroAbility(HeroAbilityCommand command)
        {
            if (!TryGetUnit(command.UnitId, out Unit hero) || hero.OwnerId != command.PlayerId || !hero.Def.IsHero)
            {
                return;
            }

            PlayerState player = Player(command.PlayerId);
            if (hero.AbilityCooldownLeft > 0f)
            {
                if (player.IsHuman) Alert("alert.ability_preparing", AlertKind.Info, hero.Def.AbilityName, MathF.Ceiling(hero.AbilityCooldownLeft));
                return;
            }

            hero.AbilityCooldownLeft = hero.Def.AbilityCooldown * (1f - Math.Clamp(hero.SkillCooldownReduction, 0f, 0.6f));
            float abilityRadius = hero.Def.AbilityRadius + MathF.Max(0f, hero.SkillAbilityRadiusBonus);
            float abilityMultiplier = hero.Def.AbilityMultiplier + MathF.Max(0f, hero.SkillAbilityPowerBonus);
            int affected = 0;
            foreach (Unit unit in Units)
            {
                if (unit.IsDead || !AreAllied(unit.OwnerId, hero.OwnerId) || !unit.Def.IsMilitary)
                {
                    continue;
                }

                if (Vector2.Distance(unit.Pos, hero.Pos) <= abilityRadius)
                {
                    unit.AbilityBuffUntil = Time + hero.Def.AbilityDuration;
                    unit.AbilityBuffMultiplier = MathF.Max(unit.AbilityBuffMultiplier, abilityMultiplier);
                    affected++;
                }
            }

            Alert("alert.ability_used", AlertKind.Success, hero.Def.AbilityName, affected, MathF.Round((abilityMultiplier - 1f) * 100f), hero.Def.AbilityDuration);
        }

        /// <summary>Applies a validated resource transfer between two players.</summary>
        /// <param name="command">Transfer command.</param>
        private void HandleTransferResources(TransferCommand command)
        {
            if (command == null || command.TargetPlayerId == command.PlayerId ||
                command.TargetPlayerId < 0 || command.TargetPlayerId >= Players.Count ||
                command.Gold < 0 || command.Wood < 0 || command.Food < 0 ||
                (command.Gold == 0 && command.Wood == 0 && command.Food == 0))
            {
                return;
            }

            PlayerState sender = Player(command.PlayerId);
            PlayerState target = Player(command.TargetPlayerId);
            if (sender == null || target == null || sender == target)
            {
                return;
            }

            if (sender.Gold < command.Gold || sender.Wood < command.Wood || sender.Food < command.Food)
            {
                Alert("alert.diplomacy_insufficient", AlertKind.Warning);
                return;
            }

            sender.Gold -= command.Gold;
            sender.Wood -= command.Wood;
            sender.Food -= command.Food;
            target.Gold = MathF.Min(target.Gold + command.Gold, MathF.Max(target.Gold, GetStorageCap(target, ResourceKind.Gold)));
            target.Wood = MathF.Min(target.Wood + command.Wood, MathF.Max(target.Wood, GetStorageCap(target, ResourceKind.Wood)));
            target.Food = MathF.Min(target.Food + command.Food, MathF.Max(target.Food, GetStorageCap(target, ResourceKind.Food)));
            Alert("alert.resources_sent", AlertKind.Success, target.Name, command.Gold, command.Wood, command.Food);
        }

        /// <summary>
        /// Handles the rally using the specified command
        /// </summary>
        /// <param name="command">The command</param>
        private void HandleRally(RallyCommand command)
        {
            if (TryGetBuilding(command.BuildingId, out Building building) && building.OwnerId == command.PlayerId)
            {
                building.HasRally = true;
                building.RallyX = command.Destination.X;
                building.RallyY = command.Destination.Y;
            }
        }

        // ------------------------------------------------------------------
        // Spawning
        // ------------------------------------------------------------------

        /// <summary>Creates and registers a unit from its definition.</summary>
        /// <param name="def">Unit definition.</param>
        /// <param name="ownerId">Owner player id.</param>
        /// <param name="position">Spawn position (snapped to a nearby free walkable cell when needed).</param>
        /// <param name="fromQueue">True when the unit comes from a production queue.</param>
        /// <param name="loadout">Initial equipment.</param>
        /// <returns>The spawned unit.</returns>
        public Unit SpawnUnit(UnitDef def, int ownerId, Vector2 position, bool fromQueue, Loadout loadout)
        {
            Map.ToCell(position, out int col, out int row);
            if (!IsCellPassable(col, row, ownerId, def.IsNaval, def.CanCrossWalls) || !IsSpawnCellFree(position))
            {
                if (TryFindFreePositionForDef(def, ownerId, position, 8, out Vector2 free))
                {
                    position = free;
                }
                else if (TryFindPassableCell(ownerId, def.IsNaval, def.CanCrossWalls, position, 8, out Vector2 passable))
                {
                    position = passable;
                }
            }

            Unit unit = new Unit
            {
                Id = NextId(),
                OwnerId = ownerId,
                DefId = def.Id,
                Def = def,
                Pos = position,
                PrevPos = position,
                MaxHp = def.Hp,
                Hp = def.Hp,
                Loadout = loadout,
                Anchor = position,
                HasAnchor = true,
                Facing = ownerId == HumanPlayerId ? 0f : MathF.PI
            };

            Units.Add(unit);
            UnitsById[unit.Id] = unit;
            Physics?.TrackUnit(unit);
            Emit(new UnitSpawnedEvent { UnitId = unit.Id, DefId = def.Id, OwnerId = ownerId, Pos = position, FromQueue = fromQueue });
            return unit;
        }

        /// <summary>True when no alive unit is within 0.55 units of the position.</summary>
        private bool IsSpawnCellFree(Vector2 position)
        {
            foreach (Unit unit in Units)
            {
                if (!unit.IsDead && unit.BoardedIn < 0 && unit.CrewOf < 0 && Vector2.DistanceSquared(unit.Pos, position) < 0.55f * 0.55f)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Creates and registers a building, updating map occupancy.</summary>
        /// <param name="defId">Building definition id.</param>
        /// <param name="ownerId">Owner player id.</param>
        /// <param name="col">Top-left column.</param>
        /// <param name="row">Top-left row.</param>
        /// <param name="complete">True when the building starts finished.</param>
        /// <returns>The spawned building.</returns>
        public Building SpawnBuilding(string defId, int ownerId, int col, int row, bool complete)
        {
            BuildingDef def = Db.Building(defId);
            Building building = new Building
            {
                Id = NextId(),
                OwnerId = ownerId,
                DefId = defId,
                BaseDefId = defId,
                Def = def,
                Col = col,
                Row = row,
                Center = new Vector2(col + def.Width * 0.5f, row + def.Height * 0.5f),
                MaxHp = def.Hp,
                Hp = complete ? def.Hp : def.Hp * 0.35f,
                Complete = complete,
                BuildProgress = complete ? 1f : 0f
            };

            if (def.RequiresGoldNode)
            {
                int nodeId = Map.NodeAt(col, row);
                if (nodeId >= 0 && TryGetNode(nodeId, out ResourceNode node) && node.IsGold)
                {
                    node.Covered = true;
                    building.GoldNodeId = node.Id;
                    Map.ClearNode(col, row);
                    Physics?.RemoveNode(node.Id);
                }
            }

            Map.RegisterBuilding(building.Id, col, row, def.Width, def.Height);
            Buildings.Add(building);
            BuildingsById[building.Id] = building;
            Physics?.AddBuilding(building);
            Emit(new BuildingPlacedEvent { BuildingId = building.Id, DefId = defId, OwnerId = ownerId, Col = col, Row = row, Complete = complete });
            return building;
        }

        /// <summary>Marks a construction site as finished.</summary>
        internal void CompleteBuilding(Building building)
        {
            if (building.Complete)
            {
                return;
            }

            building.Complete = true;
            building.BuildProgress = 1f;
            building.Hp = building.MaxHp;
            Emit(new BuildingCompletedEvent { BuildingId = building.Id, DefId = building.DefId, OwnerId = building.OwnerId });
            if (building.OwnerId == HumanPlayerId)
            {
                Alert("alert.building_completed", AlertKind.Success, building.Def.Name);
            }
        }

        // ------------------------------------------------------------------
        // Placement helpers for approaching entities
        // ------------------------------------------------------------------

        /// <summary>Closest walkable cell around a building footprint to a reference position.</summary>
        /// <param name="building">Target building.</param>
        /// <param name="from">Reference position (usually the worker).</param>
        /// <returns>The cell centre adjacent to the footprint.</returns>
        public Vector2 FindSpotNearBuilding(Building building, Vector2 from)
        {
            Vector2 best = building.Center;
            float bestDistance = float.MaxValue;
            for (int radius = 1; radius <= 4; radius++)
            {
                for (int y = building.Row - radius; y < building.Row + building.Height + radius; y++)
                {
                    for (int x = building.Col - radius; x < building.Col + building.Width + radius; x++)
                    {
                        if (building.ContainsCell(x, y) || !Map.IsWalkable(x, y))
                        {
                            continue;
                        }

                        if (y != building.Row - radius && y != building.Row + building.Height + radius - 1 &&
                            x != building.Col - radius && x != building.Col + building.Width + radius - 1)
                        {
                            continue;
                        }

                        Vector2 center = MapGrid.CellCenter(x, y);
                        float distance = Vector2.DistanceSquared(center, from);
                        if (distance < bestDistance)
                        {
                            bestDistance = distance;
                            best = center;
                        }
                    }
                }

                if (bestDistance < float.MaxValue)
                {
                    return best;
                }
            }

            Map.TryFindNearestWalkable(from, 12, out best);
            return best;
        }

        /// <summary>Closest walkable cell around a resource node to a reference position.</summary>
        /// <param name="node">Target node.</param>
        /// <param name="from">Reference position.</param>
        /// <returns>The cell centre next to the node.</returns>
        public Vector2 FindSpotNearNode(ResourceNode node, Vector2 from)
        {
            Vector2 best = node.Center;
            float bestDistance = float.MaxValue;
            bool found = false;
            for (int radius = 1; radius <= 3; radius++)
            {
                for (int y = node.Row - radius; y <= node.Row + radius; y++)
                {
                    for (int x = node.Col - radius; x <= node.Col + radius; x++)
                    {
                        if (Math.Max(Math.Abs(x - node.Col), Math.Abs(y - node.Row)) != radius)
                        {
                            continue;
                        }

                        if (!Map.IsWalkable(x, y))
                        {
                            continue;
                        }

                        Vector2 center = MapGrid.CellCenter(x, y);
                        float distance = Vector2.DistanceSquared(center, from);
                        if (distance < bestDistance)
                        {
                            bestDistance = distance;
                            best = center;
                            found = true;
                        }
                    }
                }

                if (found)
                {
                    return best;
                }
            }

            Map.TryFindNearestWalkable(node.Center, 6, out best);
            return best;
        }
    }
}
