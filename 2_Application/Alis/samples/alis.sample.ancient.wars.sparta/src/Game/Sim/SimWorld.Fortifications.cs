//  --------------------------------------------------------------------------
//  File:SimWorld.Fortifications.cs
//  Alis Sample RTS - gate toggles, wall-tower garrisons and tower volleys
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
        /// <summary>Connection bit for a wall/gate/tower neighbour above the current cell.</summary>
        public const int WallConnectionNorth = 1;
        /// <summary>Connection bit for a wall/gate/tower neighbour to the right of the current cell.</summary>
        public const int WallConnectionEast = 2;
        /// <summary>Connection bit for a wall/gate/tower neighbour below the current cell.</summary>
        public const int WallConnectionSouth = 4;
        /// <summary>Connection bit for a wall/gate/tower neighbour to the left of the current cell.</summary>
        public const int WallConnectionWest = 8;

        /// <summary>True for wall, gate and tower definitions that form connected fortification lines.</summary>
        /// <param name="def">Building definition to test.</param>
        /// <returns>True when the definition participates in wall connections.</returns>
        public static bool IsFortification(BuildingDef def)
        {
            return def != null && (def.IsWall || def.IsGate || def.IsTower);
        }

        /// <summary>Computes the four-neighbour connection mask of a completed wall, gate or tower.</summary>
        /// <param name="building">Fortification building.</param>
        /// <returns>Bitmask using <see cref="WallConnectionNorth" />, <see cref="WallConnectionEast" />,
        /// <see cref="WallConnectionSouth" /> and <see cref="WallConnectionWest" />.</returns>
        public int WallConnectionMask(Building building)
        {
            if (building == null || building.IsDead || building.Def == null || !IsFortification(building.Def))
            {
                return 0;
            }

            int mask = 0;
            if (HasConnectedFortification(building, building.Col, building.Row - 1))
            {
                mask |= WallConnectionNorth;
            }

            if (HasConnectedFortification(building, building.Col + 1, building.Row))
            {
                mask |= WallConnectionEast;
            }

            if (HasConnectedFortification(building, building.Col, building.Row + 1))
            {
                mask |= WallConnectionSouth;
            }

            if (HasConnectedFortification(building, building.Col - 1, building.Row))
            {
                mask |= WallConnectionWest;
            }

            return mask;
        }

        /// <summary>
        /// Hases the connected fortification using the specified source
        /// </summary>
        /// <param name="source">The source</param>
        /// <param name="col">The col</param>
        /// <param name="row">The row</param>
        /// <returns>The bool</returns>
        private bool HasConnectedFortification(Building source, int col, int row)
        {
            int neighbourId = Map.BuildingAt(col, row);
            if (neighbourId < 0 || neighbourId == source.Id ||
                !BuildingsById.TryGetValue(neighbourId, out Building neighbour) ||
                neighbour == null || neighbour.IsDead || !neighbour.Complete ||
                neighbour.OwnerId != source.OwnerId || !IsFortification(neighbour.Def))
            {
                return false;
            }

            return true;
        }

        /// <summary>Finds an owned completed wall segment under a tower placement cell.</summary>
        /// <param name="player">Player placing the tower.</param>
        /// <param name="col">Wall/tower column.</param>
        /// <param name="row">Wall/tower row.</param>
        /// <param name="wall">Receives the wall segment to replace when valid.</param>
        /// <returns>True when the cell contains a completed wall owned by the player.</returns>
        public bool TryGetTowerBase(PlayerState player, int col, int row, out Building wall)
        {
            wall = null;
            if (player == null || !Map.InBounds(col, row))
            {
                return false;
            }

            int buildingId = Map.BuildingAt(col, row);
            if (buildingId < 0 || !BuildingsById.TryGetValue(buildingId, out Building candidate) ||
                candidate == null || candidate.IsDead || !candidate.Complete || candidate.OwnerId != player.Id ||
                candidate.Def == null || !candidate.Def.IsWall)
            {
                return false;
            }

            wall = candidate;
            return true;
        }

        /// <summary>
        /// Handles the toggle gate using the specified command
        /// </summary>
        /// <param name="command">The command</param>
        private void HandleToggleGate(ToggleGateCommand command)
        {
            if (command == null || !TryGetBuilding(command.BuildingId, out Building gate) ||
                gate.OwnerId != command.PlayerId || gate.Def == null || !gate.Def.IsGate || !gate.Complete)
            {
                return;
            }

            gate.GateOpen = !gate.GateOpen;
            Physics?.AddBuilding(gate);
            if (gate.OwnerId == HumanPlayerId)
            {
                Alert(gate.GateOpen ? "alert.gate_opened" : "alert.gate_closed", AlertKind.Info, gate.Def.Name);
            }
        }

        /// <summary>
        /// Handles the garrison using the specified command
        /// </summary>
        /// <param name="command">The command</param>
        private void HandleGarrison(GarrisonCommand command)
        {
            if (command == null || !TryGetBuilding(command.BuildingId, out Building tower) ||
                tower.OwnerId != command.PlayerId || tower.Def == null || !tower.Def.IsTower || !tower.Complete)
            {
                return;
            }

            if (command.Ungarrison)
            {
                ReleaseGarrison(tower);
                return;
            }

            if (command.UnitIds == null || command.UnitIds.Length == 0)
            {
                return;
            }

            int capacity = Math.Max(1, tower.Def.GarrisonCapacity);
            for (int i = 0; i < command.UnitIds.Length; i++)
            {
                if (tower.Garrison.Count >= capacity)
                {
                    if (tower.OwnerId == HumanPlayerId)
                    {
                        Alert("alert.garrison_full", AlertKind.Warning, tower.Def.Name, capacity);
                    }

                    break;
                }

                if (!TryGetUnit(command.UnitIds[i], out Unit unit) || unit.OwnerId != command.PlayerId ||
                    unit.IsGarrisoned || unit.BoardedIn >= 0 || unit.CrewOf >= 0 || unit.IsRetraining ||
                    unit.Def == null || unit.Def.IsNaval || !CanUnitAct(unit))
                {
                    continue;
                }

                ReleaseUnitWork(unit);
                unit.Order = UnitOrder.None;
                unit.TargetId = -1;
                unit.State = UnitState.Idle;
                unit.Destination = tower.Center;
                unit.HasPath = false;
                unit.Path = null;
                unit.DirectMove = false;
                unit.PathPending = false;
                unit.QueuedMoves.Clear();
                unit.GarrisonBuildingId = tower.Id;
                unit.Pos = tower.Center;
                unit.PrevPos = tower.Center;
                tower.Garrison.Add(unit.Id);
                Physics?.RemoveUnit(unit.Id);
            }
        }

        /// <summary>
        /// Releases the garrison using the specified tower
        /// </summary>
        /// <param name="tower">The tower</param>
        private void ReleaseGarrison(Building tower)
        {
            if (tower == null || tower.Garrison == null || tower.Garrison.Count == 0)
            {
                return;
            }

            int[] ids = tower.Garrison.ToArray();
            tower.Garrison.Clear();
            for (int i = 0; i < ids.Length; i++)
            {
                if (!TryGetUnit(ids[i], out Unit unit))
                {
                    continue;
                }

                unit.GarrisonBuildingId = -1;
                if (unit.IsDead)
                {
                    continue;
                }

                Vector2 spot = FindGarrisonReleaseSpot(tower, unit);
                unit.Pos = spot;
                unit.PrevPos = spot;
                unit.Anchor = spot;
                unit.HasAnchor = true;
                unit.Order = UnitOrder.None;
                unit.TargetId = -1;
                unit.State = UnitState.Idle;
                unit.HasPath = false;
                unit.Path = null;
                unit.DirectMove = false;
                unit.PathPending = false;
                unit.QueuedMoves.Clear();
                Physics?.TrackUnit(unit);
            }
        }

        /// <summary>
        /// Finds the garrison release spot using the specified tower
        /// </summary>
        /// <param name="tower">The tower</param>
        /// <param name="releasing">The releasing</param>
        /// <returns>The vector</returns>
        private Vector2 FindGarrisonReleaseSpot(Building tower, Unit releasing)
        {
            for (int radius = 1; radius <= 5; radius++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != radius)
                        {
                            continue;
                        }

                        int col = tower.Col + dx;
                        int row = tower.Row + dy;
                        if (!Map.IsWalkable(col, row))
                        {
                            continue;
                        }

                        Vector2 spot = MapGrid.CellCenter(col, row);
                        if (IsReleaseSpotFree(spot, releasing.Id))
                        {
                            return spot;
                        }
                    }
                }
            }

            if (Map.TryFindNearestWalkable(tower.Center, 8, out Vector2 fallback) && IsReleaseSpotFree(fallback, releasing.Id))
            {
                return fallback;
            }

            return tower.Center;
        }

        /// <summary>
        /// Ises the release spot free using the specified spot
        /// </summary>
        /// <param name="spot">The spot</param>
        /// <param name="ignoreUnitId">The ignore unit id</param>
        /// <returns>The bool</returns>
        private bool IsReleaseSpotFree(Vector2 spot, int ignoreUnitId)
        {
            foreach (Unit unit in Units)
            {
                if (unit == null || unit.IsDead || unit.Id == ignoreUnitId || unit.IsGarrisoned ||
                    unit.BoardedIn >= 0 || unit.CrewOf >= 0)
                {
                    continue;
                }

                if (Vector2.DistanceSquared(unit.Pos, spot) < 0.55f * 0.55f)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Advances wall-tower volleys for every garrisoned tower.</summary>
        /// <param name="dt">Tick duration in seconds.</param>
        private void UpdateTowers(float dt)
        {
            for (int i = 0; i < Buildings.Count; i++)
            {
                Building tower = Buildings[i];
                if (tower.IsDead || !tower.Complete || tower.Def == null || !tower.Def.IsTower)
                {
                    continue;
                }

                tower.AttackCooldown = MathF.Max(0f, tower.AttackCooldown - dt);
                if (tower.AttackCooldown > 0f || tower.Garrison.Count == 0)
                {
                    continue;
                }

                Unit target = FindTowerTarget(tower);
                if (target == null)
                {
                    continue;
                }

                tower.AttackCooldown = MathF.Max(0.2f, tower.Def.TowerCooldown);
                float crewBonus = 0.75f + 0.25f * Math.Min(tower.Garrison.Count, tower.Def.GarrisonCapacity);
                float damage = MathF.Max(1f, tower.Def.TowerDamage * crewBonus * (1f - GetUnitArmor(target)));
                target.Hp -= damage;
                target.HitFlash = 0.18f;
                target.RetaliateTimer = 8f;
                bool killed = target.Hp <= 0f;
                Emit(new AttackEvent
                {
                    AttackerId = tower.Id,
                    AttackerOwnerId = tower.OwnerId,
                    From = tower.Center,
                    To = target.Pos,
                    Ranged = true,
                    Damage = damage,
                    Killed = killed,
                    TargetIsBuilding = false,
                    TargetIsHero = target.Def != null && target.Def.IsHero,
                    TargetId = target.Id,
                    DamageType = "pierce"
                });

                if (killed)
                {
                    KillUnit(target, null);
                }
            }
        }

        /// <summary>
        /// Finds the tower target using the specified tower
        /// </summary>
        /// <param name="tower">The tower</param>
        /// <returns>The best</returns>
        private Unit FindTowerTarget(Building tower)
        {
            float range = MathF.Max(0.5f, tower.Def.TowerRange);
            float rangeSq = range * range;
            Unit best = null;
            float bestDistanceSq = float.MaxValue;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit unit = Units[i];
                if (unit.IsDead || unit.IsGarrisoned || unit.BoardedIn >= 0 || unit.CrewOf >= 0 ||
                    AreAllied(unit.OwnerId, tower.OwnerId) || !IsUnitVisibleTo(unit, tower.OwnerId))
                {
                    continue;
                }

                float distanceSq = Vector2.DistanceSquared(unit.Pos, tower.Center);
                if (distanceSq <= rangeSq && (distanceSq < bestDistanceSq || (distanceSq == bestDistanceSq && best != null && unit.Id < best.Id)))
                {
                    best = unit;
                    bestDistanceSq = distanceSq;
                }
            }

            return best;
        }
    }
}
