//  --------------------------------------------------------------------------
//  File:SimWorld.Save.cs
//  Deterministic full-state export and restore for JSON save games (F5-01)
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Ai;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>
    /// The sim world class
    /// </summary>
    public sealed partial class SimWorld
    {
        /// <summary>Captures the complete deterministic world state for saving.</summary>
        /// <returns>A serializable state snapshot.</returns>
        public SaveState CreateSaveState()
        {
            SaveState state = new SaveState
            {
                Tick = Tick,
                Time = Time,
                NextId = _nextId,
                RngState = Rng.State,
                HumanPlayerId = HumanPlayerId,
                Ended = Ended,
                Victory = Victory,
                PathBudget = _pathBudgetPerTick
            };

            foreach (PlayerState player in Players)
            {
                if (player == null) continue;
                PlayerSave save = new PlayerSave
                {
                    Id = player.Id, Name = player.Name, Faction = player.Faction, IsHuman = player.IsHuman,
                    Team = player.Team, Gold = player.Gold, Wood = player.Wood, Food = player.Food,
                    TotalGoldCollected = player.TotalGoldCollected, TotalWoodCollected = player.TotalWoodCollected,
                    TotalFoodCollected = player.TotalFoodCollected, StarvationTimer = player.StarvationTimer,
                    Starving = player.Starving, HungerAlerted = player.HungerAlerted, Defeated = player.Defeated,
                    LastStorageWarningTime = player.LastStorageWarningTime, AutoSalvage = player.AutoSalvage,
                    AutoRepair = player.AutoRepair, ArmorBonus = player.ArmorBonus, GatherMultiplier = player.GatherMultiplier,
                    DamageMultiplier = player.DamageMultiplier, RangedDamageMultiplier = player.RangedDamageMultiplier,
                    SiegeDamageMultiplier = player.SiegeDamageMultiplier, SpeedBonus = player.SpeedBonus,
                    SightBonus = player.SightBonus, AbilityBonus = player.AbilityBonus, BuildSpeedBonus = player.BuildSpeedBonus,
                    UpkeepReduction = player.UpkeepReduction
                };
                save.Techs.AddRange(player.Techs);
                save.AvailableEquipment.AddRange(player.AvailableEquipment);
                save.CraftedEquipment.AddRange(player.CraftedEquipment);
                save.UnlockedUnits.AddRange(player.UnlockedUnits);
                foreach (KeyValuePair<string, int> pair in player.LootStock)
                {
                    save.LootStock.Add(new KeyCountSave { Key = pair.Key, Count = pair.Value });
                }

                save.FallenHeroes.AddRange(player.FallenHeroes);
                state.Players.Add(save);
            }

            foreach (Unit unit in Units)
            {
                UnitSave save = new UnitSave
                {
                    Id = unit.Id, OwnerId = unit.OwnerId, DefId = unit.DefId,
                    PosX = unit.Pos.X, PosY = unit.Pos.Y, PrevPosX = unit.PrevPos.X, PrevPosY = unit.PrevPos.Y,
                    Facing = unit.Facing, FormationFacing = unit.FormationFacing,
                    HasFormationFacing = unit.HasFormationFacing, Hp = unit.Hp, MaxHp = unit.MaxHp,
                    State = (int) unit.State, Order = (int) unit.Order,
                    DestinationX = unit.Destination.X, DestinationY = unit.Destination.Y, TargetId = unit.TargetId,
                    HasPath = unit.HasPath, PathIndex = unit.PathIndex, DirectMove = unit.DirectMove, PathPending = unit.PathPending,
                    PathTargetX = unit.PathTarget.X, PathTargetY = unit.PathTarget.Y, Formation = (int) unit.Formation,
                    AttackCooldown = unit.AttackCooldown, AttackTimer = unit.AttackTimer, AttackWindup = unit.AttackWindup,
                    AcquisitionTimer = unit.AcquisitionTimer, RetaliateTimer = unit.RetaliateTimer, LastAttackerId = unit.LastAttackerId,
                    CarryAmount = unit.CarryAmount, CarryNodeId = unit.CarryNodeId, ReturnNodeId = unit.ReturnNodeId,
                    ReturningCargo = unit.ReturningCargo, WorkBuildingId = unit.WorkBuildingId, GatherTimer = unit.GatherTimer,
                    BuildTimer = unit.BuildTimer, LoadoutPrimary = unit.Loadout.Primary ?? string.Empty,
                    LoadoutSecondary = unit.Loadout.Secondary ?? string.Empty, LoadoutShield = unit.Loadout.Shield ?? string.Empty,
                    IsRetraining = unit.IsRetraining, RetrainRemaining = unit.RetrainRemaining, RetrainTotal = unit.RetrainTotal,
                    RetrainLoadoutPrimary = unit.RetrainLoadout.Primary ?? string.Empty,
                    RetrainLoadoutSecondary = unit.RetrainLoadout.Secondary ?? string.Empty,
                    RetrainLoadoutShield = unit.RetrainLoadout.Shield ?? string.Empty,
                    RetrainBuildingId = unit.RetrainBuildingId,
                    WeaponPreference = (int) unit.WeaponPreference, Stance = (int) unit.Stance,
                    AnchorX = unit.Anchor.X, AnchorY = unit.Anchor.Y, HasAnchor = unit.HasAnchor,
                    BuffDamageMultiplier = unit.BuffDamageMultiplier, BuffDamageUntil = unit.BuffDamageUntil,
                    AbilityCooldownLeft = unit.AbilityCooldownLeft, AbilityBuffUntil = unit.AbilityBuffUntil,
                    AbilityBuffMultiplier = unit.AbilityBuffMultiplier, Xp = unit.Xp, Level = unit.Level,
                    VeteranLevel = unit.VeteranLevel, VeterancyXp = unit.VeterancyXp, PendingSkillPicks = unit.PendingSkillPicks,
                    SkillDamageBonus = unit.SkillDamageBonus, SkillAuraBonus = unit.SkillAuraBonus, SkillAuraRadius = unit.SkillAuraRadius,
                    SkillArmorBonus = unit.SkillArmorBonus, SkillAbilityRadiusBonus = unit.SkillAbilityRadiusBonus,
                    SkillCooldownReduction = unit.SkillCooldownReduction, SkillAbilityPowerBonus = unit.SkillAbilityPowerBonus,
                    AnimPhase = unit.AnimPhase, HitFlash = unit.HitFlash, IsDead = unit.IsDead, BoardedIn = unit.BoardedIn,
                    CrewOf = unit.CrewOf, ChargeTravel = unit.ChargeTravel, GarrisonBuildingId = unit.GarrisonBuildingId
                };
                if (unit.Path != null) save.Path.AddRange(unit.Path);
                foreach (StatusEffect status in unit.Statuses)
                {
                    save.Statuses.Add(new StatusSave
                    {
                        Kind = (int) status.Kind, TimeLeft = status.TimeLeft, Magnitude = status.Magnitude,
                        SourceOwnerId = status.SourceOwnerId
                    });
                }

                foreach (Vector2 point in unit.QueuedMoves)
                {
                    save.QueuedMoveX.Add(point.X);
                    save.QueuedMoveY.Add(point.Y);
                }

                save.LearnedHeroSkills.AddRange(unit.LearnedHeroSkills);
                save.Passengers.AddRange(unit.Passengers);
                save.CrewUnitIds.AddRange(unit.CrewUnitIds);
                state.Units.Add(save);
            }

            foreach (Building building in Buildings)
            {
                BuildingSave save = new BuildingSave
                {
                    Id = building.Id, OwnerId = building.OwnerId, DefId = building.DefId, BaseDefId = building.BaseDefId,
                    UpgradingTo = building.UpgradingTo ?? string.Empty, UpgradeRemaining = building.UpgradeRemaining,
                    UpgradeTotal = building.UpgradeTotal, Col = building.Col, Row = building.Row, Hp = building.Hp,
                    MaxHp = building.MaxHp, Complete = building.Complete, BuildProgress = building.BuildProgress,
                    HasRally = building.HasRally, RallyX = building.RallyX, RallyY = building.RallyY,
                    GoldNodeId = building.GoldNodeId, UnderAttackAlerted = building.UnderAttackAlerted,
                    BurnTime = building.BurnTime, IsDead = building.IsDead,
                    GateOpen = building.GateOpen, AttackCooldown = building.AttackCooldown
                };
                save.Workers.AddRange(building.Workers);
                save.Garrison.AddRange(building.Garrison);
                foreach (QueueItem item in building.Queue)
                {
                    QueueSave q = new QueueSave
                    {
                        Kind = (int) item.Kind, DefId = item.DefId, Remaining = item.Remaining, Total = item.Total,
                        HasCustomLoadout = item.HasCustomLoadout, RefundGold = item.RefundGold, RefundWood = item.RefundWood,
                        RefundFood = item.RefundFood
                    };
                    if (item.HasCustomLoadout)
                    {
                        q.LoadoutPrimary = item.Loadout.Primary ?? string.Empty;
                        q.LoadoutSecondary = item.Loadout.Secondary ?? string.Empty;
                        q.LoadoutShield = item.Loadout.Shield ?? string.Empty;
                    }

                    if (item.StockPieces != null) q.StockPieces.AddRange(item.StockPieces);
                    save.Queue.Add(q);
                }

                state.Buildings.Add(save);
            }

            foreach (ResourceNode node in Nodes)
            {
                state.Nodes.Add(new NodeSave
                {
                    Id = node.Id, Kind = node.Kind, Col = node.Col, Row = node.Row, Amount = node.Amount,
                    MaxAmount = node.MaxAmount, Depleted = node.Depleted, Covered = node.Covered, ReservedBy = node.ReservedBy,
                    Species = node.Species ?? string.Empty, PosX = node.Center.X, PosY = node.Center.Y,
                    HomeX = node.Home.X, HomeY = node.Home.Y, TargetX = node.MoveTarget.X, TargetY = node.MoveTarget.Y,
                    IdleTimer = node.IdleTimer, Facing = node.Facing
                });
            }

            foreach (Corpse corpse in Corpses)
            {
                state.Corpses.Add(new CorpseSave
                {
                    Id = corpse.Id, PosX = corpse.Pos.X, PosY = corpse.Pos.Y, VictimOwnerId = corpse.VictimOwnerId,
                    LoadoutPrimary = corpse.Loadout.Primary ?? string.Empty,
                    LoadoutSecondary = corpse.Loadout.Secondary ?? string.Empty,
                    LoadoutShield = corpse.Loadout.Shield ?? string.Empty,
                    TimeLeft = corpse.TimeLeft, Removed = corpse.Removed
                });
            }

            foreach (VisibilityPulse pulse in _visibilityPulses)
            {
                state.Pulses.Add(new PulseSave
                {
                    OwnerId = pulse.OwnerId, CenterX = pulse.Center.X, CenterY = pulse.Center.Y,
                    Radius = pulse.Radius, ExpireTime = pulse.ExpireTime
                });
            }

            foreach (HealingZone zone in HealingZones)
            {
                state.HealingZones.Add(new HealingZoneSave
                {
                    Id = zone.Id, OwnerId = zone.OwnerId, PosX = zone.Pos.X, PosY = zone.Pos.Y,
                    Radius = zone.Radius, TimeLeft = zone.TimeLeft, HealPerSecond = zone.HealPerSecond
                });
            }

            for (int i = 0; i < _visibility.Count; i++)
            {
                state.VisibilityData.Add(_visibility[i] != null ? Convert.ToBase64String(_visibility[i].CaptureStates()) : string.Empty);
            }

            List<PathRequestSnapshot> requests = Pathfinder.CaptureRequests();
            state.PathRequests.AddRange(requests);

            foreach (KeyValuePair<string, int> pair in UnitDeaths)
            {
                state.UnitDeaths.Add(new KeyCountSave { Key = pair.Key, Count = pair.Value });
            }

            foreach (KeyValuePair<string, int> pair in BuildingDestructions)
            {
                state.BuildingDestructions.Add(new KeyCountSave { Key = pair.Key, Count = pair.Value });
            }

            Mission.CaptureState(state.Mission.ObjectiveIds, state.Mission.ObjectiveStates, state.Mission.ObjectiveProgress, state.Mission.TriggerFired);
            state.Mission.Finished = Mission.IsFinished;
            state.Mission.Victory = Mission.Victory;
            state.Mission.EndReasonKey = Mission.EndReasonKey ?? string.Empty;

            for (int i = 0; i < Ais.Count; i++)
            {
                state.Ais.Add(Ais[i].CaptureState());
            }

            // Rebuild both live and loaded worlds from the same cold physics state so save
            // roundtrips do not depend on cached contact impulses or broad-phase history.
            Physics?.Rebuild();
            return state;
        }

        /// <summary>Creates a world and restores every subsystem from a save state.</summary>
        /// <param name="database">Rules database.</param>
        /// <param name="mission">Mission definition the state was saved from.</param>
        /// <param name="state">Saved state snapshot.</param>
        /// <returns>A restored world ready to continue ticking deterministically.</returns>
        public static SimWorld FromSave(GameDatabase database, MissionDef mission, SaveState state)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (state == null) throw new ArgumentNullException(nameof(state));

            SimWorld world = new SimWorld
            {
                Db = database,
                MissionDef = mission,
                Rng = Rng.FromState(state.RngState)
            };

            world.Map.Load(mission.Map.Width, mission.Map.Height, mission.Map.Tiles);
            world.Pathfinder = new Pathfinder(world.Map);
            world.Pathfinder.SetPassability(world.IsCellPassable);

            int maxPlayer = 0;
            foreach (PlayerSave save in state.Players) maxPlayer = Math.Max(maxPlayer, save.Id);
            world.Players.Clear();
            for (int i = 0; i <= maxPlayer; i++) world.Players.Add(null);
            foreach (PlayerSave save in state.Players)
            {
                while (world.Players.Count <= save.Id) world.Players.Add(null);
                PlayerState player = new PlayerState
                {
                    Id = save.Id, Name = save.Name, Faction = save.Faction, IsHuman = save.IsHuman,
                    Team = save.Team, Gold = save.Gold, Wood = save.Wood, Food = save.Food, TotalGoldCollected = save.TotalGoldCollected,
                    TotalWoodCollected = save.TotalWoodCollected, TotalFoodCollected = save.TotalFoodCollected,
                    StarvationTimer = save.StarvationTimer, Starving = save.Starving, HungerAlerted = save.HungerAlerted,
                    Defeated = save.Defeated, LastStorageWarningTime = save.LastStorageWarningTime,
                    AutoSalvage = save.AutoSalvage, AutoRepair = save.AutoRepair, ArmorBonus = save.ArmorBonus,
                    GatherMultiplier = save.GatherMultiplier, DamageMultiplier = save.DamageMultiplier,
                    RangedDamageMultiplier = save.RangedDamageMultiplier, SiegeDamageMultiplier = save.SiegeDamageMultiplier,
                    SpeedBonus = save.SpeedBonus, SightBonus = save.SightBonus, AbilityBonus = save.AbilityBonus,
                    BuildSpeedBonus = save.BuildSpeedBonus, UpkeepReduction = save.UpkeepReduction
                };
                foreach (string tech in save.Techs) player.Techs.Add(tech);
                foreach (string equipment in save.AvailableEquipment) player.AvailableEquipment.Add(equipment);
                foreach (string equipment in save.CraftedEquipment) player.CraftedEquipment.Add(equipment);
                foreach (string unit in save.UnlockedUnits) player.UnlockedUnits.Add(unit);
                foreach (KeyCountSave pair in save.LootStock) player.LootStock[pair.Key] = pair.Count;
                foreach (string hero in save.FallenHeroes) player.FallenHeroes.Add(hero);
                world.Players[save.Id] = player;
            }

            world.HumanPlayerId = state.HumanPlayerId;
            world.LocalPlayerId = state.HumanPlayerId;
            world.Nodes.Clear();
            world.NodesById.Clear();
            string restoreEcosystem = AnimalSpecies.EcosystemFor(mission);
            int restoreHuntSlot = 0;
            foreach (NodeSave save in state.Nodes)
            {
                ResourceNode node = new ResourceNode
                {
                    Id = save.Id, Kind = save.Kind, Col = save.Col, Row = save.Row, Amount = save.Amount,
                    MaxAmount = save.MaxAmount, Depleted = save.Depleted, Covered = save.Covered, ReservedBy = save.ReservedBy,
                    Center = MapGrid.CellCenter(save.Col, save.Row), Species = save.Species ?? string.Empty
                };
                if (node.IsHunt)
                {
                    if (string.IsNullOrEmpty(node.Species))
                    {
                        world.RestoreAnimalNode(node, string.Empty, node.Center, node.Center, node.Center, 0f, 0f, restoreEcosystem, restoreHuntSlot);
                    }
                    else
                    {
                        world.RestoreAnimalNode(node, node.Species,
                            new Vector2(save.PosX, save.PosY), new Vector2(save.HomeX, save.HomeY),
                            new Vector2(save.TargetX, save.TargetY), save.IdleTimer, save.Facing,
                            restoreEcosystem, restoreHuntSlot);
                    }

                    restoreHuntSlot++;
                }

                world.Nodes.Add(node);
                world.NodesById[node.Id] = node;
                if (!node.Depleted && !node.Covered)
                {
                    world.Map.SetNode(node.Col, node.Row, node.Id);
                }
            }

            world.Buildings.Clear();
            world.BuildingsById.Clear();
            foreach (BuildingSave save in state.Buildings)
            {
                BuildingDef def = database.Building(save.DefId);
                Building building = new Building
                {
                    Id = save.Id, OwnerId = save.OwnerId, DefId = save.DefId, BaseDefId = save.BaseDefId,
                    Def = def, UpgradingTo = save.UpgradingTo ?? string.Empty, UpgradeRemaining = save.UpgradeRemaining,
                    UpgradeTotal = save.UpgradeTotal, Col = save.Col, Row = save.Row,
                    Center = new Vector2(save.Col + def.Width * 0.5f, save.Row + def.Height * 0.5f),
                    Hp = save.Hp, MaxHp = save.MaxHp, Complete = save.Complete, BuildProgress = save.BuildProgress,
                    HasRally = save.HasRally, RallyX = save.RallyX, RallyY = save.RallyY, GoldNodeId = save.GoldNodeId,
                    UnderAttackAlerted = save.UnderAttackAlerted, BurnTime = save.BurnTime, IsDead = save.IsDead,
                    GateOpen = save.GateOpen, AttackCooldown = save.AttackCooldown
                };
                building.Workers.AddRange(save.Workers);
                building.Garrison.AddRange(save.Garrison);
                foreach (QueueSave q in save.Queue)
                {
                    QueueItem item = new QueueItem((QueueKind) q.Kind, q.DefId, q.Total)
                    {
                        Remaining = q.Remaining, HasCustomLoadout = q.HasCustomLoadout, RefundGold = q.RefundGold,
                        RefundWood = q.RefundWood, RefundFood = q.RefundFood
                    };
                    if (item.HasCustomLoadout)
                    {
                        item.Loadout = new Loadout(q.LoadoutPrimary, q.LoadoutSecondary, q.LoadoutShield);
                    }

                    if (q.StockPieces.Count > 0) item.StockPieces = q.StockPieces.ToArray();
                    building.Queue.Add(item);
                }

                world.Buildings.Add(building);
                world.BuildingsById[building.Id] = building;
                if (!building.IsDead)
                {
                    world.Map.RegisterBuilding(building.Id, building.Col, building.Row, def.Width, def.Height);
                }
            }

            world.Units.Clear();
            world.UnitsById.Clear();
            foreach (UnitSave save in state.Units)
            {
                UnitDef def = database.Unit(save.DefId);
                Unit unit = new Unit
                {
                    Id = save.Id, OwnerId = save.OwnerId, DefId = save.DefId, Def = def,
                    Pos = new Vector2(save.PosX, save.PosY), PrevPos = new Vector2(save.PrevPosX, save.PrevPosY),
                    Facing = save.Facing, FormationFacing = save.FormationFacing,
                    HasFormationFacing = save.HasFormationFacing, Hp = save.Hp, MaxHp = save.MaxHp,
                    State = (UnitState) save.State,
                    Order = (UnitOrder) save.Order, Destination = new Vector2(save.DestinationX, save.DestinationY),
                    TargetId = save.TargetId, HasPath = save.HasPath, PathIndex = save.PathIndex,
                    DirectMove = save.DirectMove, PathPending = save.PathPending,
                    PathTarget = new Vector2(save.PathTargetX, save.PathTargetY), Formation = (Formation) save.Formation,
                    AttackCooldown = save.AttackCooldown, AttackTimer = save.AttackTimer,
                    AttackWindup = save.AttackWindup, AcquisitionTimer = save.AcquisitionTimer,
                    RetaliateTimer = save.RetaliateTimer, LastAttackerId = save.LastAttackerId,
                    CarryAmount = save.CarryAmount, CarryNodeId = save.CarryNodeId, ReturnNodeId = save.ReturnNodeId,
                    ReturningCargo = save.ReturningCargo, WorkBuildingId = save.WorkBuildingId,
                    GatherTimer = save.GatherTimer, BuildTimer = save.BuildTimer,
                    Loadout = new Loadout(save.LoadoutPrimary, save.LoadoutSecondary, save.LoadoutShield),
                    IsRetraining = save.IsRetraining, RetrainRemaining = save.RetrainRemaining, RetrainTotal = save.RetrainTotal,
                    RetrainLoadout = new Loadout(save.RetrainLoadoutPrimary, save.RetrainLoadoutSecondary, save.RetrainLoadoutShield),
                    RetrainBuildingId = save.RetrainBuildingId,
                    WeaponPreference = (WeaponPreference) save.WeaponPreference, Stance = (Stance) save.Stance,
                    Anchor = new Vector2(save.AnchorX, save.AnchorY), HasAnchor = save.HasAnchor,
                    BuffDamageMultiplier = save.BuffDamageMultiplier, BuffDamageUntil = save.BuffDamageUntil,
                    AbilityCooldownLeft = save.AbilityCooldownLeft, AbilityBuffUntil = save.AbilityBuffUntil,
                    AbilityBuffMultiplier = save.AbilityBuffMultiplier, Xp = save.Xp, Level = save.Level,
                    VeteranLevel = save.VeteranLevel, VeterancyXp = save.VeterancyXp,
                    PendingSkillPicks = save.PendingSkillPicks, SkillDamageBonus = save.SkillDamageBonus,
                    SkillAuraBonus = save.SkillAuraBonus, SkillAuraRadius = save.SkillAuraRadius,
                    SkillArmorBonus = save.SkillArmorBonus, SkillAbilityRadiusBonus = save.SkillAbilityRadiusBonus,
                    SkillCooldownReduction = save.SkillCooldownReduction, SkillAbilityPowerBonus = save.SkillAbilityPowerBonus,
                    AnimPhase = save.AnimPhase, HitFlash = save.HitFlash, IsDead = save.IsDead,
                    BoardedIn = save.BoardedIn, CrewOf = save.CrewOf, ChargeTravel = save.ChargeTravel,
                    GarrisonBuildingId = save.GarrisonBuildingId
                };
                if (save.Path.Count > 0)
                {
                    unit.Path = new List<int>(save.Path);
                }

                foreach (StatusSave status in save.Statuses)
                {
                    unit.Statuses.Add(new StatusEffect
                    {
                        Kind = (StatusKind) status.Kind, TimeLeft = status.TimeLeft,
                        Magnitude = status.Magnitude, SourceOwnerId = status.SourceOwnerId
                    });
                }

                int moves = Math.Min(save.QueuedMoveX.Count, save.QueuedMoveY.Count);
                for (int i = 0; i < moves; i++)
                {
                    unit.QueuedMoves.Add(new Vector2(save.QueuedMoveX[i], save.QueuedMoveY[i]));
                }

                unit.LearnedHeroSkills.AddRange(save.LearnedHeroSkills);
                unit.Passengers.AddRange(save.Passengers);
                unit.CrewUnitIds.AddRange(save.CrewUnitIds);
                world.Units.Add(unit);
                world.UnitsById[unit.Id] = unit;
            }

            world.Corpses.Clear();
            world.CorpsesById.Clear();
            foreach (CorpseSave save in state.Corpses)
            {
                Corpse corpse = new Corpse
                {
                    Id = save.Id, Pos = new Vector2(save.PosX, save.PosY), VictimOwnerId = save.VictimOwnerId,
                    Loadout = new Loadout(save.LoadoutPrimary, save.LoadoutSecondary, save.LoadoutShield),
                    TimeLeft = save.TimeLeft, Removed = save.Removed
                };
                world.Corpses.Add(corpse);
                world.CorpsesById[corpse.Id] = corpse;
            }

            world._visibilityPulses.Clear();
            foreach (PulseSave save in state.Pulses)
            {
                world._visibilityPulses.Add(new VisibilityPulse
                {
                    OwnerId = save.OwnerId, Center = new Vector2(save.CenterX, save.CenterY),
                    Radius = save.Radius, ExpireTime = save.ExpireTime
                });
            }

            world.HealingZones.Clear();
            foreach (HealingZoneSave save in state.HealingZones)
            {
                world.HealingZones.Add(new HealingZone
                {
                    Id = save.Id, OwnerId = save.OwnerId, Pos = new Vector2(save.PosX, save.PosY),
                    Radius = save.Radius, TimeLeft = save.TimeLeft, HealPerSecond = save.HealPerSecond
                });
            }

            world._visibility.Clear();
            for (int i = 0; i < world.Players.Count; i++)
            {
                if (world.Players[i] == null)
                {
                    world._visibility.Add(null);
                    continue;
                }

                VisibilityGrid grid = new VisibilityGrid(world.Map.Width, world.Map.Height);
                if (i < state.VisibilityData.Count && !string.IsNullOrEmpty(state.VisibilityData[i]))
                {
                    try
                    {
                        grid.RestoreStates(Convert.FromBase64String(state.VisibilityData[i]));
                    }
                    catch (FormatException)
                    {
                        // Ignore malformed visibility blobs; the next tick refreshes sight.
                    }
                }

                world._visibility.Add(grid);
            }

            world.UnitDeaths.Clear();
            foreach (KeyCountSave pair in state.UnitDeaths) world.UnitDeaths[pair.Key] = pair.Count;
            world.BuildingDestructions.Clear();
            foreach (KeyCountSave pair in state.BuildingDestructions) world.BuildingDestructions[pair.Key] = pair.Count;

            world._nextId = state.NextId;
            world.Tick = state.Tick;
            world.Time = state.Time;
            world.Ended = state.Ended;
            world.Victory = state.Victory;
            world._pathBudgetPerTick = Math.Max(1, state.PathBudget);

            world.Mission = new MissionRuntime(world, mission);
            world.Mission.RestoreState(state.Mission.ObjectiveIds, state.Mission.ObjectiveStates,
                state.Mission.ObjectiveProgress, state.Mission.TriggerFired, state.Mission.Finished,
                state.Mission.Victory, state.Mission.EndReasonKey);

            world.Ais.Clear();
            List<AiConfig> configs = new List<AiConfig>();
            if (mission.Ais != null) configs.AddRange(mission.Ais);
            if (mission.Ai != null && !string.IsNullOrEmpty(mission.Ai.Barracks) &&
                !configs.Exists(c => c != null && c.Owner == mission.Ai.Owner))
            {
                configs.Add(mission.Ai);
            }

            foreach (AiConfig config in configs)
            {
                if (config == null || string.IsNullOrEmpty(config.Barracks) || !world.Players.Exists(p => p != null && p.Id == config.Owner))
                {
                    continue;
                }

                AiDirector director = new AiDirector(world, config);
                for (int i = 0; i < state.Ais.Count; i++)
                {
                    if (state.Ais[i].OwnerId == config.Owner)
                    {
                        director.RestoreState(state.Ais[i]);
                        break;
                    }
                }

                world.Ais.Add(director);
            }

            world.Pathfinder.RestoreRequests(state.PathRequests);
            world.InitializePhysics();
            return world;
        }
    }
}
