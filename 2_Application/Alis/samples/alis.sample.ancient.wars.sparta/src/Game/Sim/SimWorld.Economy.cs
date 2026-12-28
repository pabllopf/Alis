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
        /// <summary>
        /// The hunt rate factor
        /// </summary>
        private const float HuntRateFactor = 1.5f;
        /// <summary>
        /// The repair wood per hp
        /// </summary>
        private const float RepairWoodPerHp = 0.1f;

        /// <summary>Runs worker tasks, building production and automatic salvage.</summary>
        private void UpdateEconomy(float dt)
        {
            for (int i = 0; i < Units.Count; i++)
            {
                Unit unit = Units[i];
                if (unit.IsDead || unit.BoardedIn >= 0 || unit.CrewOf >= 0 || unit.GarrisonBuildingId >= 0 || !unit.Def.IsWorker)
                {
                    continue;
                }

                if (unit.Order == UnitOrder.Gather && unit.State == UnitState.Gathering)
                {
                    UpdateChopping(unit, dt);
                }
                else if (unit.Order == UnitOrder.Hunt && unit.State == UnitState.Gathering)
                {
                    UpdateHunting(unit, dt);
                }
                else if (unit.Order == UnitOrder.Build && unit.State == UnitState.Building)
                {
                    UpdateConstruction(unit, dt);
                }
                else if (unit.Order == UnitOrder.Repair && unit.State == UnitState.Building)
                {
                    UpdateRepair(unit, dt);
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
                else if (unit.Order == UnitOrder.None && unit.State == UnitState.Idle && unit.OwnerId == HumanPlayerId)
                {
                    PlayerState owner = Player(unit.OwnerId);
                    if (owner.AutoSalvage)
                    {
                        TryAutoSalvage(unit);
                    }

                    if (unit.Order == UnitOrder.None && owner.AutoRepair)
                    {
                        TryAutoRepair(unit);
                    }
                }
            }

            for (int i = 0; i < Buildings.Count; i++)
            {
                Building building = Buildings[i];
                if (building.IsDead)
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(building.UpgradingTo) && building.UpgradeRemaining > 0f)
                {
                    building.UpgradeRemaining -= dt;
                    if (building.UpgradeRemaining <= 0f)
                    {
                        CompleteBuildingUpgrade(building);
                    }

                    continue;
                }

                if (!building.Complete)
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
            if (!TryGetNode(unit.TargetId, out ResourceNode node) || node.IsGold || node.IsHunt)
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
                Physics?.RemoveNode(node.Id);
            }

            if (unit.CarryAmount >= capacity - 0.001f || node.Depleted)
            {
                BeginReturnToDropoff(unit, node.Id);
            }
        }

        /// <summary>Sends a loaded worker to the nearest drop-off building.</summary>
        private void BeginReturnToDropoff(Unit unit, int nodeId)
        {
            ResourceKind kind = NodesById.TryGetValue(nodeId, out ResourceNode sourceNode) && sourceNode.IsHunt
                ? ResourceKind.Food
                : ResourceKind.Wood;
            Building dropoff = FindNearestDropoff(Player(unit.OwnerId), unit.Pos, kind);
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
            int returnNodeId = unit.ReturnNodeId;
            bool hunted = returnNodeId >= 0 && NodesById.TryGetValue(returnNodeId, out ResourceNode returnNode) && returnNode.IsHunt;
            float carried = unit.CarryAmount;
            float added = AddResource(player, hunted ? ResourceKind.Food : ResourceKind.Wood, carried, true);
            unit.CarryAmount = 0f;
            unit.ReturningCargo = false;

            if (added < carried - 0.001f && unit.OwnerId == HumanPlayerId && Time - player.LastStorageWarningTime > 15f)
            {
                player.LastStorageWarningTime = Time;
                Alert("alert.storage_full", AlertKind.Warning);
            }

            int nodeId = returnNodeId;
            unit.ReturnNodeId = -1;
            if (!TryGetNode(nodeId, out ResourceNode node) || node.IsGold || node.IsHunt != hunted)
            {
                nodeId = hunted ? FindNearestHuntNode(unit.Pos, 14f) : FindNearestWoodNode(unit.Pos, 14f);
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

            unit.Order = hunted ? UnitOrder.Hunt : UnitOrder.Gather;
            unit.TargetId = nodeId;
            unit.CarryNodeId = nodeId;
            unit.State = UnitState.Moving;
            RequestMoveTo(unit, FindSpotNearNode(node, unit.Pos));
        }

        /// <summary>Updates a worker hunting an animal node until full or depleted.</summary>
        /// <param name="unit">Worker unit.</param>
        /// <param name="dt">Tick duration.</param>
        private void UpdateHunting(Unit unit, float dt)
        {
            PlayerState player = Player(unit.OwnerId);
            if (!TryGetNode(unit.TargetId, out ResourceNode node) || !node.IsHunt)
            {
                int nextNodeId = FindNearestHuntNode(unit.Pos, 12f);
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

            // The animal wanders and flees: keep chasing while it is out of melee reach.
            if (Vector2.DistanceSquared(unit.Pos, node.Center) > AnimalHuntReach * AnimalHuntReach)
            {
                unit.State = UnitState.Moving;
                RequestMoveTo(unit, FindSpotNearNode(node, unit.Pos));
                return;
            }

            float capacity = unit.Def.CarryCapacity;
            float rate = unit.Def.GatherRate * player.GatherMultiplier * HuntRateFactor;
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
                Physics?.RemoveNode(node.Id);
            }

            if (unit.CarryAmount >= capacity - 0.001f || node.Depleted)
            {
                BeginReturnToDropoff(unit, node.Id);
            }
        }

        /// <summary>Finds the closest alive complete drop-off building of a player that accepts the resource kind.</summary>
        /// <param name="player">Player state.</param>
        /// <param name="from">Reference position.</param>
        /// <param name="kind">Resource kind to deposit.</param>
        /// <returns>The closest valid drop-off, or null.</returns>
        public Building FindNearestDropoff(PlayerState player, Vector2 from, ResourceKind kind)
        {
            Building best = null;
            float bestDistance = float.MaxValue;
            foreach (Building building in Buildings)
            {
                if (building.IsDead || !building.Complete || building.OwnerId != player.Id || !building.Def.IsDropoff ||
                    !StorageCovers(building.Def, kind))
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

        /// <summary>Returns the id of the nearest non-depleted hunt node, or -1.</summary>
        /// <param name="from">Reference position.</param>
        /// <param name="maxDistance">Maximum search distance.</param>
        /// <returns>Nearest hunt node id or -1.</returns>
        private int FindNearestHuntNode(Vector2 from, float maxDistance)
        {
            int bestId = -1;
            float bestDistance = maxDistance * maxDistance;
            foreach (ResourceNode node in Nodes)
            {
                if (node.Depleted || !node.IsHunt)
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

            PlayerState builder = Player(unit.OwnerId);
            float buildBonus = 1f + MathF.Max(0f, builder.BuildSpeedBonus);
            float step = unit.Def.BuildPower * buildBonus * dt / MathF.Max(0.5f, building.Def.BuildSeconds);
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

        /// <summary>Repairs a damaged owned building over time, consuming wood per health point.</summary>
        /// <param name="unit">Worker unit.</param>
        /// <param name="dt">Tick duration.</param>
        private void UpdateRepair(Unit unit, float dt)
        {
            if (!TryGetBuilding(unit.TargetId, out Building building) || building.OwnerId != unit.OwnerId ||
                !building.Complete)
            {
                ReleaseUnitWork(unit);
                StopRepair(unit);
                return;
            }

            // A worker actively repairing smothers the flames before restoring health.
            if (building.BurnTime > 0f)
            {
                ExtinguishBuilding(building);
            }

            if (building.Hp >= building.MaxHp - 0.001f)
            {
                building.Hp = building.MaxHp;
                StopRepair(unit);
                return;
            }

            PlayerState player = Player(unit.OwnerId);
            float wanted = building.MaxHp * 0.06f * MathF.Max(0.25f, unit.Def.BuildPower) * (1f + MathF.Max(0f, player.BuildSpeedBonus)) * dt;
            float missing = building.MaxHp - building.Hp;
            float step = MathF.Min(wanted, missing);
            float woodCost = step * RepairWoodPerHp;
            if (player.Wood < woodCost)
            {
                step = player.Wood / RepairWoodPerHp;
                woodCost = player.Wood;
            }

            if (step <= 0f)
            {
                return;
            }

            player.Wood = MathF.Max(0f, player.Wood - woodCost);
            building.Hp = MathF.Min(building.MaxHp, building.Hp + step);
            if (building.Hp >= building.MaxHp - 0.001f)
            {
                building.Hp = building.MaxHp;
                StopRepair(unit);
            }
        }

        /// <summary>Clears a worker's repair order when its target is complete and no longer burning.</summary>
        /// <param name="unit">Worker unit.</param>
        private static void StopRepair(Unit unit)
        {
            unit.Order = UnitOrder.None;
            unit.TargetId = -1;
            unit.State = UnitState.Idle;
        }

        /// <summary>Sends an idle worker to repair a nearby damaged building.</summary>
        /// <param name="worker">Idle worker.</param>
        private void TryAutoRepair(Unit worker)
        {
            foreach (Building building in Buildings)
            {
                if (building.IsDead || !building.Complete || building.OwnerId != worker.OwnerId ||
                    building.Def.Research || (building.Hp >= building.MaxHp - 0.01f && building.BurnTime <= 0f) ||
                    Vector2.DistanceSquared(building.Center, worker.Pos) > 12f * 12f)
                {
                    continue;
                }

                bool claimed = false;
                foreach (Unit other in Units)
                {
                    if (!other.IsDead && other.Id != worker.Id && other.Order == UnitOrder.Repair && other.TargetId == building.Id)
                    {
                        claimed = true;
                        break;
                    }
                }

                if (claimed)
                {
                    continue;
                }

                worker.Order = UnitOrder.Repair;
                worker.TargetId = building.Id;
                worker.State = UnitState.Moving;
                RequestMoveTo(worker, FindSpotNearBuilding(building, worker.Pos));
                return;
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

            // Staffed farms and gold mines produce continuously; workshops need staff to work.
            int staff = 0;
            if (building.Def.WorkerSlots > 0)
            {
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

            float workFactor = 1f;
            if (building.Def.Research && building.Def.WorkerSlots > 0)
            {
                if (staff <= 0)
                {
                    return;
                }

                workFactor = 1f + 0.5f * (staff - 1);
            }

            QueueItem item = building.Queue[0];
            item.Remaining -= dt * workFactor;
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
            if (def.IsNaval)
            {
                if (!TryFindFreePositionForDef(def, player.Id, building.Center, 16, out spawnPoint))
                {
                    if (player.IsHuman)
                    {
                        Alert("alert.ship_needs_coast", AlertKind.Warning, def.Name);
                    }

                    return;
                }
            }
            else if (!TryFindFreePositionForDef(def, player.Id, spawnPoint, 10, out spawnPoint))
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

        /// <summary>Applies the passive bonus of a technology to a player.</summary>
        /// <param name="player">Player receiving the bonus.</param>
        /// <param name="tech">Researched technology.</param>
        internal void ApplyTechEffect(PlayerState player, TechDef tech)
        {
            if (player == null || tech == null || string.IsNullOrEmpty(tech.Effect))
            {
                return;
            }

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
                case "rangedDamageMultiplier":
                    player.RangedDamageMultiplier += tech.EffectValue;
                    break;
                case "speedBonus":
                    player.SpeedBonus += tech.EffectValue;
                    break;
                case "sightBonus":
                    player.SightBonus += tech.EffectValue;
                    break;
                case "abilityBonus":
                    player.AbilityBonus += tech.EffectValue;
                    break;
                case "siegeDamageMultiplier":
                    player.SiegeDamageMultiplier += tech.EffectValue;
                    break;
                case "buildSpeedBonus":
                    player.BuildSpeedBonus += tech.EffectValue;
                    break;
                case "upkeepReduction":
                    player.UpkeepReduction = MathF.Min(0.8f, player.UpkeepReduction + tech.EffectValue);
                    break;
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

            ApplyTechEffect(player, tech);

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
                float upkeepFactor = 1f - MathF.Max(0f, player.UpkeepReduction);
                foreach (Unit unit in Units)
                {
                    if (!unit.IsDead && unit.OwnerId == player.Id)
                    {
                        upkeepPerSecond += unit.Def.Upkeep * upkeepFactor / 60f;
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
