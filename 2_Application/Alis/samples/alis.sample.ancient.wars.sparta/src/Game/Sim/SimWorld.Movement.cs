//  --------------------------------------------------------------------------
//  File:SimWorld.Movement.cs
//  Alis Sample RTS - path requests, waypoint following, separation, arrival
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Numerics;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>
    /// The sim world class
    /// </summary>
    public sealed partial class SimWorld
    {
        /// <summary>
        ///     Assigns a movement goal to a unit. Short unobstructed moves go straight; longer or
        ///     blocked routes are queued in the budgeted pathfinder. Blocked targets snap to the
        ///     nearest walkable cell.
        /// </summary>
        /// <param name="unit">Unit to move.</param>
        /// <param name="destination">Desired destination in simulation coordinates.</param>
        internal void RequestMoveTo(Unit unit, Vector2 destination)
        {
            unit.Path = null;
            unit.PathIndex = 0;
            unit.HasPath = false;
            unit.DirectMove = false;
            unit.PathPending = false;
            Pathfinder.Cancel(unit.Id);

            Map.ToCell(destination, out int col, out int row);
            if (!IsCellWalkableFor(unit, col, row))
            {
                if (TryFindNearestCellFor(unit, destination, 10, out Vector2 snapped))
                {
                    destination = snapped;
                }
            }

            unit.PathTarget = destination;
            if (Vector2.DistanceSquared(unit.Pos, destination) <= 0.0004f)
            {
                unit.DirectMove = true;
                return;
            }

            if (IsLineWalkableFor(unit, unit.Pos, destination))
            {
                unit.DirectMove = true;
            }
            else
            {
                unit.PathPending = Pathfinder.Enqueue(unit.Id, unit.Pos, destination, unit.OwnerId, unit.Def.IsNaval, unit.Def.CanCrossWalls);
            }
        }

        /// <summary>Processes the queued pathfinding requests with the per-tick budget.</summary>
        private void ProcessPathQueue()
        {
            Pathfinder.ProcessQueue(PathBudgetPerTick, OnPathReady);
        }

        /// <summary>Stores a solved path on its unit (if the request is still the active one).</summary>
        private void OnPathReady(int unitId, List<int> path)
        {
            if (!TryGetUnit(unitId, out Unit unit) || !unit.PathPending)
            {
                return;
            }

            unit.PathPending = false;
            if (path == null)
            {
                HandlePathFailed(unit);
                return;
            }

            if (path.Count == 0)
            {
                unit.DirectMove = true;
                unit.HasPath = false;
                return;
            }

            unit.Path = path;
            unit.PathIndex = 0;
            unit.HasPath = true;
            unit.DirectMove = false;
        }

        /// <summary>Reacts to an unreachable destination by cancelling non-combat orders.</summary>
        private void HandlePathFailed(Unit unit)
        {
            unit.HasPath = false;
            unit.DirectMove = false;
            if (unit.Order == UnitOrder.Attack || unit.Order == UnitOrder.AttackMove)
            {
                if (unit.Order == UnitOrder.AttackMove)
                {
                    unit.Order = UnitOrder.None;
                    unit.State = UnitState.Idle;
                }

                return;
            }

            if (unit.Order != UnitOrder.None)
            {
                ReleaseUnitWork(unit);
                unit.Order = UnitOrder.None;
                unit.TargetId = -1;
                unit.State = UnitState.Idle;
            }
        }

        /// <summary>Follows paths, moves units and resolves arrival for every unit.</summary>
        private void UpdateMovement(float dt)
        {
            // Snapshot previous positions for interpolation and facing calculations.
            for (int i = 0; i < Units.Count; i++)
            {
                Unit unit = Units[i];
                unit.PrevPos = unit.Pos;
                if (unit.AttackWindup > 0f)
                {
                    unit.AttackWindup -= dt;
                }

                if (unit.HitFlash > 0f)
                {
                    unit.HitFlash -= dt;
                }

                unit.AnimPhase += dt;
            }

            for (int i = 0; i < Units.Count; i++)
            {
                Unit unit = Units[i];
                if (unit.IsDead || unit.State != UnitState.Moving || !CanUnitAct(unit) || unit.Def.IsStationary)
                {
                    continue;
                }

                if (unit.PathPending && !unit.DirectMove)
                {
                    continue;
                }

                MoveAlongPath(unit, dt);
                if (unit.State != UnitState.Moving)
                {
                    continue;
                }

                if (Arrived(unit))
                {
                    OnUnitArrived(unit);
                }
            }

            ApplySeparation();
        }

        /// <summary>Advances a unit along its current path or straight destination.</summary>
        private void MoveAlongPath(Unit unit, float dt)
        {
            if (!CanUnitAct(unit) || unit.Def.IsStationary)
            {
                return;
            }

            Vector2 startPos = unit.Pos;
            float speed = unit.Def.Speed * (1f + MathF.Max(0f, Player(unit.OwnerId).SpeedBonus)) * GetWeatherSpeedMultiplier(unit);
            if (TryGetStatusMagnitude(unit, StatusKind.Slow, out float slow))
            {
                speed *= 1f - SimMath.Clamp(slow, 0f, 0.8f);
            }

            float obeliskSlow = GetEnemyBuildingSlow(unit);
            if (obeliskSlow > 0f)
            {
                speed *= 1f - SimMath.Clamp(obeliskSlow, 0f, 0.75f);
            }

            if (speed <= 0f)
            {
                return;
            }

            Vector2 waypoint;
            bool finalWaypoint;
            if (unit.HasPath && unit.Path != null)
            {
                if (unit.PathIndex >= unit.Path.Count)
                {
                    unit.HasPath = false;
                    return;
                }

                waypoint = CellCenterFromKey(unit.Path[unit.PathIndex]);
                finalWaypoint = unit.PathIndex == unit.Path.Count - 1;
            }
            else
            {
                waypoint = unit.PathTarget;
                finalWaypoint = true;
            }

            Vector2 toWaypoint = waypoint - unit.Pos;
            float distance = toWaypoint.Length();
            if (distance < 0.0001f)
            {
                if (unit.HasPath)
                {
                    AdvanceWaypoint(unit);
                }

                return;
            }

            Vector2 direction = toWaypoint / distance;
            float step = speed * dt;
            if (unit.HasPath)
            {
                // Move to the waypoint; do not overshoot beyond it.
                float travel = MathF.Min(step, distance);
                unit.Pos += direction * travel;
                RotateFacing(unit, direction, dt);
                if (distance - travel <= 0.06f)
                {
                    AdvanceWaypoint(unit);
                }
            }
            else
            {
                float travel = MathF.Min(step, distance);
                unit.Pos += direction * travel;
                RotateFacing(unit, direction, dt);
            }

            if (unit.Pos != startPos)
            {
                unit.ChargeTravel += Vector2.Distance(startPos, unit.Pos);
            }
        }

        /// <summary>
        /// Advances the waypoint using the specified unit
        /// </summary>
        /// <param name="unit">The unit</param>
        private void AdvanceWaypoint(Unit unit)
        {
            if (!unit.HasPath || unit.Path == null)
            {
                return;
            }

            unit.PathIndex++;
            if (unit.PathIndex >= unit.Path.Count)
            {
                unit.HasPath = false;
                // After the last waypoint, continue directly to the exact target if it is close and reachable.
                if (IsLineWalkableFor(unit, unit.Pos, unit.PathTarget))
                {
                    unit.DirectMove = true;
                }
            }
        }

        /// <summary>
        /// Rotates the facing using the specified unit
        /// </summary>
        /// <param name="unit">The unit</param>
        /// <param name="direction">The direction</param>
        /// <param name="dt">The dt</param>
        private void RotateFacing(Unit unit, Vector2 direction, float dt)
        {
            float desired = MathF.Atan2(direction.Y, direction.X);
            unit.Facing = SimMath.RotateTowards(unit.Facing, desired, 12f * dt);
        }

        /// <summary>
        /// Cells the center from key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <returns>The vector</returns>
        private Vector2 CellCenterFromKey(int key)
        {
            return Pathfinder.CellCenter(key);
        }

        /// <summary>True when the unit reached its final goal.</summary>
        private bool Arrived(Unit unit)
        {
            if (unit.HasPath)
            {
                return false;
            }

            if (unit.PathPending && !unit.DirectMove)
            {
                return false;
            }

            return Vector2.DistanceSquared(unit.Pos, unit.PathTarget) <= SimConstants.ArriveDistance * SimConstants.ArriveDistance * 4f;
        }

        /// <summary>Transitions the unit to its interaction state when it reaches its destination.</summary>
        private void OnUnitArrived(Unit unit)
        {
            switch (unit.Order)
            {
                case UnitOrder.Move:
                case UnitOrder.AttackMove:
                    if (unit.QueuedMoves != null && unit.QueuedMoves.Count > 0)
                    {
                        Vector2 nextDestination = unit.QueuedMoves[0];
                        unit.QueuedMoves.RemoveAt(0);
                        unit.Destination = nextDestination;
                        unit.Anchor = nextDestination;
                        unit.HasAnchor = true;
                        unit.State = UnitState.Moving;
                        RequestMoveTo(unit, nextDestination);
                    }
                    else
                    {
                        unit.Order = UnitOrder.None;
                        unit.State = UnitState.Idle;
                        unit.TargetId = -1;
                    }

                    break;
                case UnitOrder.Patrol:
                    Vector2 back = unit.Anchor;
                    unit.Anchor = unit.Pos;
                    unit.Destination = back;
                    unit.State = UnitState.Moving;
                    RequestMoveTo(unit, back);
                    break;
                case UnitOrder.Attack:
                    // Combat decides whether it can attack from here; keep chasing logic there.
                    unit.State = UnitState.Moving;
                    break;
                case UnitOrder.Gather:
                    if (unit.ReturningCargo)
                    {
                        DepositCargo(unit);
                    }
                    else if (TryGetNode(unit.TargetId, out ResourceNode node) && !node.IsGold)
                    {
                        unit.State = UnitState.Gathering;
                        unit.GatherTimer = 0f;
                    }
                    else
                    {
                        unit.Order = UnitOrder.None;
                        unit.TargetId = -1;
                        unit.State = UnitState.Idle;
                    }

                    break;
                case UnitOrder.Build:
                    unit.State = UnitState.Building;
                    unit.BuildTimer = 0f;
                    break;
                case UnitOrder.Repair:
                    unit.State = UnitState.Building;
                    unit.BuildTimer = 0f;
                    break;
                case UnitOrder.Hunt:
                    if (unit.ReturningCargo)
                    {
                        DepositCargo(unit);
                    }
                    else if (TryGetNode(unit.TargetId, out ResourceNode huntNode) && huntNode.IsHunt)
                    {
                        unit.State = UnitState.Gathering;
                        unit.GatherTimer = 0f;
                    }
                    else
                    {
                        unit.Order = UnitOrder.None;
                        unit.TargetId = -1;
                        unit.State = UnitState.Idle;
                    }

                    break;
                case UnitOrder.Salvage:
                    unit.State = UnitState.Salvaging;
                    break;
                case UnitOrder.Work:
                    unit.State = UnitState.Working;
                    break;
                default:
                    unit.State = UnitState.Idle;
                    break;
            }
        }

        /// <summary>
        ///     Softly pushes overlapping units apart. Pushes that would move a unit into a blocked
        ///     cell are reverted so separation never lets units walk through walls or buildings.
        /// </summary>
        private void ApplySeparation()
        {
            const float MinDistance = SimConstants.UnitRadius * 2f;
            const float MinDistanceSq = MinDistance * MinDistance;
            if (_separationGrid == null)
            {
                return;
            }

            _separationGrid.Clear();
            for (int i = 0; i < Units.Count; i++)
            {
                Unit unit = Units[i];
                if (!unit.IsDead && unit.BoardedIn < 0 && unit.CrewOf < 0)
                {
                    _separationGrid.Insert(unit.Id, unit.Pos);
                }
            }

            for (int i = 0; i < Units.Count; i++)
            {
                Unit a = Units[i];
                if (a.IsDead || a.State == UnitState.Working || a.State == UnitState.Building || !CanUnitAct(a) || a.Def.IsStationary)
                {
                    continue;
                }

                _separationGrid.Query(a.Pos, MinDistance, _queryScratchB);
                for (int k = 0; k < _queryScratchB.Count; k++)
                {
                    int otherId = _queryScratchB[k];
                    if (otherId <= a.Id || !UnitsById.TryGetValue(otherId, out Unit b) || b.IsDead ||
                        b.State == UnitState.Working || b.State == UnitState.Building || !CanUnitAct(b) || b.Def.IsStationary)
                    {
                        continue;
                    }

                    Vector2 delta = b.Pos - a.Pos;
                    float distanceSq = delta.LengthSquared();
                    if (distanceSq >= MinDistanceSq)
                    {
                        continue;
                    }

                    Vector2 pushDirection;
                    float distance;
                    if (distanceSq < 0.000001f)
                    {
                        float angle = (a.Id * 7919 + b.Id * 104729) * 0.001f;
                        pushDirection = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
                        distance = 0f;
                    }
                    else
                    {
                        distance = MathF.Sqrt(distanceSq);
                        pushDirection = delta / distance;
                    }

                    float overlap = MathF.Min((MinDistance - distance) * 0.5f, 0.03f);
                    TryPush(a, -pushDirection * overlap);
                    TryPush(b, pushDirection * overlap);
                }
            }
        }

        /// <summary>Moves a unit by a delta only when the resulting cell stays walkable.</summary>
        private void TryPush(Unit unit, Vector2 delta)
        {
            Vector2 candidate = unit.Pos + delta;
            Map.ToCell(candidate, out int col, out int row);
            if (IsCellWalkableFor(unit, col, row))
            {
                unit.Pos = candidate;
            }
        }
    }
}
