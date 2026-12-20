//  --------------------------------------------------------------------------
//  File:SimWorld.Economy.cs
//  Alis Sample RTS - gathering, construction, production, research, upkeep
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>
    /// The sim world class
    /// </summary>
    public sealed partial class SimWorld
    {
        /// <summary>
        /// The salvage seconds
        /// </summary>
        private const float SalvageSeconds = 1.5f;

        /// <summary>Runs worker tasks, building production and automatic salvage.</summary>
        private void UpdateEconomy(float dt)
        {
            for (int i = 0; i < Units.Count; i++)
            {
                Unit unit = Units[i];
                if (unit.IsDead || !unit.Def.IsWorker)
                {
                    continue;
                }

                if (unit.Order == UnitOrder.Gather && unit.State == UnitState.Gathering)
                {
                    UpdateChopping(unit, dt);
                }
                else if (unit.Order == UnitOrder.Build && unit.State == UnitState.Building)
                {
                    UpdateConstruction(unit, dt);
                }
                else if (unit.Order == UnitOrder.Salvage && unit.State == UnitState.Salvaging)
                {
                    UpdateSalvage(unit, dt);
                }
                else if (unit.Order == UnitOrder.Work)
                {
                    if (unit.WorkBuildingId < 0 || !TryGetBuilding(unit.WorkBuildingId, out Building work) || !work.Complete)
                    {
                        ReleaseUnitWork(unit);
                        unit.Order = UnitOrder.None;
                        unit.TargetId = -1;
                        unit.State = UnitState.Idle;
                    }
                }
                else if (unit.Order == UnitOrder.None && unit.State == UnitState.Idle &&
                         Player(unit.OwnerId).AutoSalvage && unit.OwnerId == HumanPlayerId)
                {
                    TryAutoSalvage(unit);
                }
            }

            for (int i = 0; i < Buildings.Count; i++)
            {
                Building building = Buildings[i];
                if (building.IsDead || !building.Complete)
                {
                    continue;
                }

                UpdateBuildingProduction(building, dt);
            }
        }

        // ------------------------------------------------------------------
        // Wood gathering
        // ------------------------------------------------------------------

        /// <summary>
        /// Updates the chopping using the specified unit
        /// </summary>
        /// <param name="unit">The unit</param>
        /// <param name="dt">The dt</param>
        private void UpdateChopping(Unit unit, float dt)
        {
            PlayerState player = Player(unit.OwnerId);
            if (!TryGetNode(unit.TargetId, out ResourceNode node) || node.IsGold)
            {
                int nextNodeId = FindNearestWoodNode(unit.Pos, 12f);
                if (nextNodeId < 0)
                {
                    unit.Order = UnitOrder.None;
                    unit.TargetId = -1;
                    unit.State = UnitState.Idle;
                    return;
                }

                unit.TargetId = nextNodeId;
                unit.CarryNodeId = nextNodeId;
                unit.State = UnitState.Moving;
                RequestMoveTo(unit, FindSpotNearNode(NodesById[nextNodeId], unit.Pos));
                return;
            }

            float capacity = unit.Def.CarryCapacity;
            float rate = unit.Def.GatherRate * player.GatherMultiplier;
            float room = capacity - unit.CarryAmount;
            float take = MathF.Min(MathF.Min(rate * dt, node.Amount), room);
            if (take > 0f)
            {
                node.Amount -= take;
                unit.CarryAmount += take;
                unit.CarryNodeId = node.Id;
            }

            if (node.Amount <= 0f)
            {
                node.Amount = 0f;
                node.Depleted = true;
                Map.ClearNode(node.Col, node.Row);
            }

            if (unit.CarryAmount >= capacity - 0.001f || node.Depleted)
            {
                BeginReturnToDropoff(unit, node.Id);
            }
        }

        /// <summary>Sends a loaded worker to the nearest drop-off building.</summary>
        private void BeginReturnToDropoff(Unit unit, int nodeId)
        {
            Building dropoff = FindNearestDropoff(Player(unit.OwnerId), unit.Pos);
            unit.ReturnNodeId = nodeId;
            if (dropoff == null)
            {
                unit.Order = UnitOrder.None;
                unit.State = UnitState.Idle;
                return;
            }

            unit.ReturningCargo = true;
            unit.TargetId = dropoff.Id;
            unit.State = UnitState.Moving;
            RequestMoveTo(unit, FindSpotNearBuilding(dropoff, unit.Pos));
        }

        /// <summary>Deposits the carried wood and sends the worker back to the forest.</summary>
        private void DepositCargo(Unit unit)
        {
            PlayerState player = Player(unit.OwnerId);
            float carried = unit.CarryAmount;
            float added = AddResource(player, ResourceKind.Wood, carried, true);
            unit.CarryAmount = 0f;
            unit.ReturningCargo = false;

            if (added < carried - 0.001f && unit.OwnerId == HumanPlayerId && Time - player.LastStorageWarningTime > 15f)
            {
                player.LastStorageWarningTime = Time;
                Alert("alert.storage_full", AlertKind.Warning);
            }

            int nodeId = unit.ReturnNodeId;
            unit.ReturnNodeId = -1;
            if (!TryGetNode(nodeId, out ResourceNode node) || node.IsGold)
            {
                nodeId = FindNearestWoodNode(unit.Pos, 14f);
            }

            if (nodeId < 0)
            {
                unit.Order = UnitOrder.None;
                unit.TargetId = -1;
                unit.State = UnitState.Idle;
                return;
            }

            if (!NodesById.TryGetValue(nodeId, out node) || node.Depleted)
            {
                unit.Order = UnitOrder.None;
                unit.TargetId = -1;
                unit.State = UnitState.Idle;
                return;
            }

            unit.Order = UnitOrder.Gather;
            unit.TargetId = nodeId;
            unit.CarryNodeId = nodeId;
            unit.State = UnitState.Moving;
            RequestMoveTo(unit, FindSpotNearNode(node, unit.Pos));
        }

        /// <summary>Finds the closest alive complete drop-off building of a player.</summary>
        private Building FindNearestDropoff(PlayerState player, Vector2 from)
        {
            Building best = null;
            float bestDistance = float.MaxValue;
            foreach (Building building in Buildings)
            {
                if (building.IsDead || !building.Complete || building.OwnerId != player.Id || !building.Def.IsDropoff)
                {
                    continue;
                }

                float distance = Vector2.DistanceSquared(building.Center, from);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = building;
                }
            }

            return best;
        }

        /// <summary>Returns the id of the nearest non-depleted wood node, or -1.</summary>
        private int FindNearestWoodNode(Vector2 from, float maxDistance)
        {
            int bestId = -1;
            float bestDistance = maxDistance * maxDistance;
            foreach (ResourceNode node in Nodes)
            {
                if (node.Depleted || node.IsGold)
                {
                    continue;
                }

                float distance = Vector2.DistanceSquared(node.Center, from);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestId = node.Id;
                }
            }

            return bestId;
        }

        // ------------------------------------------------------------------
        // Construction
        // ------------------------------------------------------------------

        /// <summary>
        /// Updates the construction using the specified unit
        /// </summary>
        /// <param name="unit">The unit</param>
        /// <param name="dt">The dt</param>
        private void UpdateConstruction(Unit unit, float dt)
        {
            if (!TryGetBuilding(unit.TargetId, out Building building) || building.Complete || building.OwnerId != unit.OwnerId)
            {
                ReleaseUnitWork(unit);
                unit.Order = UnitOrder.None;
                unit.TargetId = -1;
                unit.State = UnitState.Idle;
                return;
            }

            float step = unit.Def.BuildPower * dt / MathF.Max(0.5f, building.Def.BuildSeconds);
            building.BuildProgress = MathF.Min(1f, building.BuildProgress + step);
            building.Hp = MathF.Min(building.MaxHp, building.Hp + building.MaxHp * 0.65f * step);
            if (building.BuildProgress >= 1f)
            {
                CompleteBuilding(building);
                unit.Order = UnitOrder.None;
                unit.TargetId = -1;
                unit.State = UnitState.Idle;
            }
        }

        // ------------------------------------------------------------------
        // Salvage
        // ------------------------------------------------------------------

        /// <summary>
        /// Tries the auto salvage using the specified worker
        /// </summary>
        /// <param name="worker">The worker</param>
        private void TryAutoSalvage(Unit worker)
        {
            foreach (Corpse corpse in Corpses)
            {
                if (corpse.Removed || Vector2.DistanceSquared(corpse.Pos, worker.Pos) > 9f * 9f)
                {
                    continue;
                }

                bool claimed = false;
                foreach (Unit other in Units)
                {
                    if (!other.IsDead && other.Id != worker.Id && other.Order == UnitOrder.Salvage && other.TargetId == corpse.Id)
                    {
                        claimed = true;
                        break;
                    }
                }

                if (claimed)
                {
                    continue;
                }

                worker.Order = UnitOrder.Salvage;
                worker.TargetId = corpse.Id;
                worker.State = UnitState.Moving;
                RequestMoveTo(worker, corpse.Pos);
                return;
            }
        }

        /// <summary>
        /// Updates the salvage using the specified unit
        /// </summary>
        /// <param name="unit">The unit</param>
        /// <param name="dt">The dt</param>
        private void UpdateSalvage(Unit unit, float dt)
        {
            if (!TryGetCorpse(unit.TargetId, out Corpse corpse))
            {
                unit.Order = UnitOrder.None;
                unit.TargetId = -1;
                unit.State = UnitState.Idle;
                unit.GatherTimer = 0f;
                return;
            }

            unit.GatherTimer += dt;
            if (unit.GatherTimer < SalvageSeconds)
            {
                return;
            }

            unit.GatherTimer = 0f;
            PlayerState player = Player(unit.OwnerId);
            List<string> recovered = new List<string>();
            CollectLoot(player, corpse.Loadout.Primary, recovered);
            CollectLoot(player, corpse.Loadout.Secondary, recovered);
            CollectLoot(player, corpse.Loadout.Shield, recovered);
            corpse.Removed = true;
            Emit(new CorpseRemovedEvent { CorpseId = corpse.Id, Salvaged = true, ByPlayerId = player.Id });
            if (recovered.Count > 0 && player.IsHuman)
            {
                List<string> names = new List<string>();
                foreach (string id in recovered)
                {
                    if (Db.TryEquipment(id, out EquipmentDef def))
                    {
                        string name = Localization.Loc.T(def.Name);
                        if (!names.Contains(name))
                        {
                            names.Add(name);
                        }
                    }
                }

                Alert("alert.equipment_recovered", AlertKind.Success, string.Join(", ", names));
            }

            unit.Order = UnitOrder.None;
            unit.TargetId = -1;
            unit.State = UnitState.Idle;
        }

        /// <summary>
        /// Collects the loot using the specified player
        /// </summary>
        /// <param name="player">The player</param>
        /// <param name="equipmentId">The equipment id</param>
        /// <param name="recovered">The recovered</param>
        private void CollectLoot(PlayerState player, string equipmentId, List<string> recovered)
        {
            if (string.IsNullOrEmpty(equipmentId) || !Db.TryEquipment(equipmentId, out EquipmentDef def) || def.Hidden)
            {
                return;
            }

            UnitDesigner.AddStock(player, equipmentId);
            recovered.Add(equipmentId);
            Emit(new EquipmentUnlockedEvent { PlayerId = player.Id, EquipmentId = equipmentId, Source = "salvaged" });
        }

        // ------------------------------------------------------------------
        // Building production, research and crafting
        // ------------------------------------------------------------------

        /// <summary>
        /// Updates the building production using the specified building
        /// </summary>
        /// <param name="building">The building</param>
        /// <param name="dt">The dt</param>
        private void UpdateBuildingProduction(Building building, float dt)
        {
            PlayerState player = Player(building.OwnerId);

            // Staffed farms and gold mines produce continuously.
            if (building.Def.WorkerSlots > 0)
            {
                int staff = 0;
                foreach (int workerId in building.Workers)
                {
                    if (TryGetUnit(workerId, out Unit worker) && worker.State == UnitState.Working && worker.WorkBuildingId == building.Id)
                    {
                        staff++;
                    }
                }

                if (staff > 0)
                {
                    if (building.Def.FoodPerWorkerSecond > 0f)
                    {
                        AddResource(player, ResourceKind.Food, building.Def.FoodPerWorkerSecond * staff * player.GatherMultiplier * dt, true);
                    }

                    if (building.Def.GoldPerWorkerSecond > 0f)
                    {
                        AddResource(player, ResourceKind.Gold, building.Def.GoldPerWorkerSecond * staff * player.GatherMultiplier * dt, true);
                    }
                }
            }

            if (building.Queue.Count == 0)
            {
                return;
            }

            QueueItem item = building.Queue[0];
            item.Remaining -= dt;
            if (item.Remaining > 0f)
            {
                return;
            }

            building.Queue.RemoveAt(0);
            switch (item.Kind)
            {
                case QueueKind.Unit:
                    FinishUnitTraining(building, item, player);
                    break;
                case QueueKind.Tech:
                    FinishResearch(item, player);
                    break;
                case QueueKind.Craft:
                    FinishCraft(item, player);
                    break;
            }
        }

        /// <summary>
        /// Finishes the unit training using the specified building
        /// </summary>
        /// <param name="building">The building</param>
        /// <param name="item">The item</param>
        /// <param name="player">The player</param>
        private void FinishUnitTraining(Building building, QueueItem item, PlayerState player)
        {
            if (!Db.TryUnit(item.DefId, out UnitDef def))
            {
                return;
            }

            Vector2 spawnPoint = building.Center + new Vector2(0f, building.Height * 0.5f + 0.55f);
            if (!Map.TryFindNearestFree(spawnPoint, 10, IsSpawnCellFree, out spawnPoint))
            {
                spawnPoint = FindSpotNearBuilding(building, building.Center);
            }

            Loadout loadout = item.HasCustomLoadout ? item.Loadout : DefaultLoadout(def, building.Def, player);
            Unit unit = SpawnUnit(def, player.Id, spawnPoint, true, loadout);
            if (building.HasRally)
            {
                unit.Order = UnitOrder.Move;
                unit.Destination = new Vector2(building.RallyX, building.RallyY);
                unit.Anchor = unit.Destination;
                unit.HasAnchor = true;
                unit.State = UnitState.Moving;
                RequestMoveTo(unit, unit.Destination);
            }

            if (player.IsHuman)
            {
                bool important = def.IsHero || def.Class == "siege";
                Alert("alert.unit_ready", important ? AlertKind.Success : AlertKind.Info, def.Name);
            }
        }

        /// <summary>
        /// Finishes the research using the specified item
        /// </summary>
        /// <param name="item">The item</param>
        /// <param name="player">The player</param>
        private void FinishResearch(QueueItem item, PlayerState player)
        {
            if (!Db.TryTech(item.DefId, out TechDef tech) || !player.Techs.Add(tech.Id))
            {
                return;
            }

            if (!string.IsNullOrEmpty(tech.Effect))
            {
                switch (tech.Effect)
                {
                    case "armorBonus":
                        player.ArmorBonus += tech.EffectValue;
                        break;
                    case "gatherMultiplier":
                        player.GatherMultiplier += tech.EffectValue;
                        break;
                    case "damageMultiplier":
                        player.DamageMultiplier += tech.EffectValue;
                        break;
                }
            }

            Emit(new TechResearchedEvent { PlayerId = player.Id, TechId = tech.Id });
            if (player.IsHuman)
            {
                Alert("alert.research_completed", AlertKind.Success, tech.Name);
            }
        }

        /// <summary>
        /// Finishes the craft using the specified item
        /// </summary>
        /// <param name="item">The item</param>
        /// <param name="player">The player</param>
        private void FinishCraft(QueueItem item, PlayerState player)
        {
            if (!Db.TryEquipment(item.DefId, out EquipmentDef equipment))
            {
                return;
            }

            UnlockEquipment(player, equipment.Id, "crafted");
            if (player.IsHuman)
            {
                Alert("alert.equipment_crafted", AlertKind.Success, equipment.Name);
            }
        }

        // ------------------------------------------------------------------
        // Food upkeep and starvation
        // ------------------------------------------------------------------

        /// <summary>
        /// Updates the upkeep and starvation using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateUpkeepAndStarvation(float dt)
        {
            for (int i = 0; i < Players.Count; i++)
            {
                PlayerState player = Players[i];
                if (player == null)
                {
                    continue;
                }

                float upkeepPerSecond = 0f;
                foreach (Unit unit in Units)
                {
                    if (!unit.IsDead && unit.OwnerId == player.Id)
                    {
                        upkeepPerSecond += unit.Def.Upkeep / 60f;
                    }
                }

                player.Food -= upkeepPerSecond * dt;
                if (player.Food <= 0f)
                {
                    player.Food = 0f;
                    player.StarvationTimer += dt;
                }
                else
                {
                    player.StarvationTimer = 0f;
                    player.Starving = false;
                    player.HungerAlerted = false;
                }

                bool starving = player.StarvationTimer > SimConstants.StarvationGraceSeconds;
                if (starving && !player.Starving)
                {
                    player.Starving = true;
                    if (player.Id == HumanPlayerId && !player.HungerAlerted)
                    {
                        player.HungerAlerted = true;
                        Alert("alert.starvation", AlertKind.Danger);
                    }
                }

                if (!player.Starving)
                {
                    continue;
                }

                foreach (Unit unit in Units)
                {
                    if (unit.IsDead || unit.OwnerId != player.Id)
                    {
                        continue;
                    }

                    float floor = unit.MaxHp * SimConstants.StarvationMinHealthFraction;
                    if (unit.Hp > floor)
                    {
                        unit.Hp = MathF.Max(floor, unit.Hp - unit.MaxHp * SimConstants.StarvationDamagePerSecond * dt);
                    }
                }
            }
        }
    }
}
