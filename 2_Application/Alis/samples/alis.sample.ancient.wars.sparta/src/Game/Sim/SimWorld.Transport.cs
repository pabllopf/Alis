//  --------------------------------------------------------------------------
//  File:SimWorld.Transport.cs
//  Alis Sample RTS - crew, transports, mounts, capture, traps and naval grid rules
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
        // ------------------------------------------------------------------
        // Terrain and occupancy queries (owner-aware, water-aware, walls)
        // ------------------------------------------------------------------

        /// <summary>Passability predicate shared with the pathfinder.</summary>
        /// <param name="col">Cell column.</param>
        /// <param name="row">Cell row.</param>
        /// <param name="ownerId">Owner id used for gates.</param>
        /// <param name="naval">True when the mover is a ship.</param>
        /// <param name="crossWalls">True when the mover can cross walls.</param>
        /// <returns>True when the cell can be entered.</returns>
        private bool IsCellPassable(int col, int row, int ownerId, bool naval, bool crossWalls)
        {
            if (!Map.InBounds(col, row))
            {
                return false;
            }

            if (naval)
            {
                return Map.IsWaterCell(col, row);
            }

            if (!Map.IsTerrainWalkable(col, row) || Map.HasNode(col, row))
            {
                return false;
            }

            int buildingId = Map.BuildingAt(col, row);
            if (buildingId < 0 || !BuildingsById.TryGetValue(buildingId, out Building building) || building.IsDead)
            {
                return true;
            }

            if (building.Def.IsTrap)
            {
                return true;
            }

            if (building.Def.IsGate)
            {
                return building.GateOpen || (ownerId >= 0 && AreAllied(building.OwnerId, ownerId));
            }

            if (building.Def.IsWall)
            {
                return crossWalls;
            }

            return false;
        }

        /// <summary>True when the cell is walkable for a specific unit.</summary>
        /// <param name="unit">Moving unit.</param>
        /// <param name="col">Cell column.</param>
        /// <param name="row">Cell row.</param>
        /// <returns>True when the unit may enter the cell.</returns>
        public bool IsCellWalkableFor(Unit unit, int col, int row)
        {
            return IsCellPassable(col, row, unit.OwnerId, unit.Def.IsNaval, unit.Def.CanCrossWalls);
        }

        /// <summary>
        /// Ises the line walkable for using the specified unit
        /// </summary>
        /// <param name="unit">The unit</param>
        /// <param name="from">The from</param>
        /// <param name="to">The to</param>
        /// <returns>The bool</returns>
        private bool IsLineWalkableFor(Unit unit, Vector2 from, Vector2 to)
        {
            Map.ToCell(from, out int fromCol, out int fromRow);
            if (!IsCellWalkableFor(unit, fromCol, fromRow))
            {
                return false;
            }

            Map.ToCell(to, out int toCol, out int toRow);
            if (!IsCellWalkableFor(unit, toCol, toRow))
            {
                return false;
            }

            return Physics == null || Physics.IsLineWalkableFor(unit, from, to);
        }

        /// <summary>
        /// Tries the find passable cell using the specified owner id
        /// </summary>
        /// <param name="ownerId">The owner id</param>
        /// <param name="naval">The naval</param>
        /// <param name="crossWalls">The cross walls</param>
        /// <param name="target">The target</param>
        /// <param name="maxRadius">The max radius</param>
        /// <param name="result">The result</param>
        /// <returns>The bool</returns>
        private bool TryFindPassableCell(int ownerId, bool naval, bool crossWalls, Vector2 target, int maxRadius, out Vector2 result)
        {
            Map.ToCell(target, out int col, out int row);
            float bestDistance = float.MaxValue;
            Vector2 best = default;
            bool found = false;
            for (int radius = 0; radius <= maxRadius; radius++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        if (radius > 0 && Math.Max(Math.Abs(dx), Math.Abs(dy)) != radius)
                        {
                            continue;
                        }

                        int nc = col + dx;
                        int nr = row + dy;
                        if (!IsCellPassable(nc, nr, ownerId, naval, crossWalls))
                        {
                            continue;
                        }

                        Vector2 center = MapGrid.CellCenter(nc, nr);
                        float distance = Vector2.DistanceSquared(center, target);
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
                    result = best;
                    return true;
                }
            }

            result = default;
            return false;
        }

        /// <summary>
        /// Tries the find nearest cell for using the specified unit
        /// </summary>
        /// <param name="unit">The unit</param>
        /// <param name="target">The target</param>
        /// <param name="maxRadius">The max radius</param>
        /// <param name="result">The result</param>
        /// <returns>The bool</returns>
        private bool TryFindNearestCellFor(Unit unit, Vector2 target, int maxRadius, out Vector2 result)
        {
            return TryFindPassableCell(unit.OwnerId, unit.Def.IsNaval, unit.Def.CanCrossWalls, target, maxRadius, out result);
        }

        /// <summary>
        /// Ises the spawn point free using the specified position
        /// </summary>
        /// <param name="position">The position</param>
        /// <param name="ignoreUnitId">The ignore unit id</param>
        /// <returns>The bool</returns>
        private bool IsSpawnPointFree(Vector2 position, int ignoreUnitId = -1)
        {
            for (int i = 0; i < Units.Count; i++)
            {
                Unit other = Units[i];
                if (other.IsDead || other.Id == ignoreUnitId || other.BoardedIn >= 0 || other.CrewOf >= 0 || other.GarrisonBuildingId >= 0)
                {
                    continue;
                }

                if (Vector2.DistanceSquared(other.Pos, position) < 0.55f * 0.55f)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Tries the find free position for def using the specified def
        /// </summary>
        /// <param name="def">The def</param>
        /// <param name="ownerId">The owner id</param>
        /// <param name="target">The target</param>
        /// <param name="maxRadius">The max radius</param>
        /// <param name="result">The result</param>
        /// <returns>The bool</returns>
        private bool TryFindFreePositionForDef(UnitDef def, int ownerId, Vector2 target, int maxRadius, out Vector2 result)
        {
            Map.ToCell(target, out int col, out int row);
            float bestDistance = float.MaxValue;
            Vector2 best = default;
            bool found = false;
            for (int radius = 0; radius <= maxRadius; radius++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        if (radius > 0 && Math.Max(Math.Abs(dx), Math.Abs(dy)) != radius)
                        {
                            continue;
                        }

                        int nc = col + dx;
                        int nr = row + dy;
                        if (!IsCellPassable(nc, nr, ownerId, def.IsNaval, def.CanCrossWalls))
                        {
                            continue;
                        }

                        Vector2 center = MapGrid.CellCenter(nc, nr);
                        if (!IsSpawnPointFree(center))
                        {
                            continue;
                        }

                        float distance = Vector2.DistanceSquared(center, target);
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
                    result = best;
                    return true;
                }
            }

            result = default;
            return false;
        }

        /// <summary>
        /// Tries the find free cell for using the specified unit
        /// </summary>
        /// <param name="unit">The unit</param>
        /// <param name="target">The target</param>
        /// <param name="maxRadius">The max radius</param>
        /// <param name="result">The result</param>
        /// <returns>The bool</returns>
        private bool TryFindFreeCellFor(Unit unit, Vector2 target, int maxRadius, out Vector2 result)
        {
            Map.ToCell(target, out int col, out int row);
            float bestDistance = float.MaxValue;
            Vector2 best = default;
            bool found = false;
            for (int radius = 0; radius <= maxRadius; radius++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        if (radius > 0 && Math.Max(Math.Abs(dx), Math.Abs(dy)) != radius)
                        {
                            continue;
                        }

                        int nc = col + dx;
                        int nr = row + dy;
                        if (!IsCellWalkableFor(unit, nc, nr))
                        {
                            continue;
                        }

                        Vector2 center = MapGrid.CellCenter(nc, nr);
                        if (!IsSpawnPointFree(center, unit.Id))
                        {
                            continue;
                        }

                        float distance = Vector2.DistanceSquared(center, target);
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
                    result = best;
                    return true;
                }
            }

            result = default;
            return false;
        }

        // ------------------------------------------------------------------
        // Crew, transport and capture helpers
        // ------------------------------------------------------------------

        /// <summary>Movement speed multiplier for the current crew and passenger load.</summary>
        /// <param name="unit">Unit to inspect.</param>
        /// <returns>1 for ordinary units; carrier speed falls as occupied slots rise.</returns>
        public float GetUnitLoadSpeedMultiplier(Unit unit)
        {
            if (unit == null || !unit.HasSlotIndicator)
            {
                return 1f;
            }

            return 1f - 0.18f * unit.SlotLoadFraction;
        }

        /// <summary>Attack damage multiplier from embarked riders and passengers.</summary>
        /// <param name="unit">Attacker to inspect.</param>
        /// <returns>1 for ordinary or empty carriers; up to 1.2 for full passenger loads.</returns>
        public float GetUnitLoadDamageMultiplier(Unit unit)
        {
            if (unit == null || !unit.HasSlotIndicator)
            {
                return 1f;
            }

            return 1f + 0.2f * unit.PassengerLoadFraction;
        }

        /// <summary>Attack cooldown multiplier from embarked riders and passengers.</summary>
        /// <param name="unit">Attacker to inspect.</param>
        /// <returns>1 for ordinary or empty carriers; loaded carriers recover slightly faster.</returns>
        public float GetUnitLoadCooldownMultiplier(Unit unit)
        {
            if (unit == null || !unit.HasSlotIndicator)
            {
                return 1f;
            }

            return 1f - 0.15f * unit.PassengerLoadFraction;
        }

        /// <summary>True when a machine, ship or mount has the minimum crew to operate.</summary>
        /// <param name="unit">Unit to check.</param>
        /// <returns>True when the unit can move and fight.</returns>
        public bool HasEnoughCrew(Unit unit)
        {
            if (unit == null || unit.Def == null || !unit.Def.NeedsCrew)
            {
                return true;
            }

            int crew = unit.CrewCount + (unit.Def.IsNaval ? unit.Passengers.Count : 0);
            return crew >= unit.Def.CrewRequired;
        }

        /// <summary>True when the unit can receive orders and act this tick.</summary>
        /// <param name="unit">Unit to check.</param>
        /// <returns>True for free, crewed units.</returns>
        public bool CanUnitAct(Unit unit)
        {
            return unit != null && !unit.IsDead && !unit.IsRetraining && unit.BoardedIn < 0 && unit.CrewOf < 0 &&
                   unit.GarrisonBuildingId < 0 && HasEnoughCrew(unit);
        }

        /// <summary>True when an unmanned machine, empty ship or riderless animal can be captured.</summary>
        /// <param name="unit">Target unit.</param>
        /// <returns>True when capturing it is allowed.</returns>
        public bool CanBeCaptured(Unit unit)
        {
            if (unit == null || unit.IsDead || unit.Def == null || !unit.Def.Captureable || unit.OwnerId < 0)
            {
                return false;
            }

            if (unit.Passengers.Count > 0)
            {
                return false;
            }

            if (unit.Def.NeedsCrew)
            {
                return !HasEnoughCrew(unit);
            }

            return unit.CrewCount == 0 && unit.Hp <= unit.MaxHp * 0.35f;
        }

        /// <summary>Transfers a unit to a new owner through capture or boarding.</summary>
        /// <param name="target">Captured unit.</param>
        /// <param name="newOwner">New owner id.</param>
        /// <param name="capturer">Capturing unit (optional).</param>
        /// <param name="force">True when boarding overrides the normal unmanned capture rule.</param>
        /// <param name="boarding">True when the capture is the result of a naval boarding action.</param>
        private void CaptureUnit(Unit target, int newOwner, Unit capturer, bool force = false, bool boarding = false)
        {
            if ((!force && !CanBeCaptured(target)) || AreAllied(target.OwnerId, newOwner))
            {
                return;
            }

            int oldOwner = target.OwnerId;
            target.OwnerId = newOwner;
            target.TargetId = -1;
            target.LastAttackerId = -1;
            target.Order = UnitOrder.None;
            target.State = UnitState.Idle;
            target.IsRetraining = false;
            target.RetrainRemaining = 0f;
            target.RetrainTotal = 0f;
            target.RetrainBuildingId = -1;
            target.RetrainLoadout = new Loadout(string.Empty, string.Empty, string.Empty);
            target.HasPath = false;
            target.Path = null;
            target.DirectMove = false;
            target.PathPending = false;
            target.ChargeTravel = 0f;
            Pathfinder.Cancel(target.Id);
            Emit(new UnitCapturedEvent
            {
                UnitId = target.Id,
                DefId = target.DefId,
                FromOwnerId = oldOwner,
                ToOwnerId = newOwner,
                Pos = target.Pos
            });
            if (newOwner == HumanPlayerId)
            {
                Alert(boarding ? "alert.boarding_captured" : "alert.unit_captured", AlertKind.Success, target.Def.Name);
            }
            else if (oldOwner == HumanPlayerId)
            {
                AlertAt(target.Pos, boarding ? "alert.boarding_lost" : "alert.unit_lost_captured", AlertKind.Danger, target.Def.Name);
            }

            if (capturer != null)
            {
                ReleaseTarget(capturer);
            }
        }

        /// <summary>
        /// Attaches the crew worker using the specified worker
        /// </summary>
        /// <param name="worker">The worker</param>
        /// <param name="machine">The machine</param>
        private void AttachCrewWorker(Unit worker, Unit machine)
        {
            ReleaseUnitWork(worker);
            worker.CrewOf = machine.Id;
            worker.Order = UnitOrder.None;
            worker.TargetId = -1;
            worker.State = UnitState.Idle;
            worker.HasPath = false;
            worker.Path = null;
            worker.DirectMove = false;
            worker.PathPending = false;
            worker.QueuedMoves.Clear();
            Pathfinder.Cancel(worker.Id);
            machine.CrewUnitIds.Add(worker.Id);
        }

        /// <summary>
        /// Releases the crew worker using the specified worker id
        /// </summary>
        /// <param name="workerId">The worker id</param>
        /// <param name="machineId">The machine id</param>
        private void ReleaseCrewWorker(int workerId, int machineId)
        {
            if (machineId >= 0 && TryGetUnit(machineId, out Unit machine))
            {
                machine.CrewUnitIds.Remove(workerId);
            }
        }

        /// <summary>
        /// Boards the passenger using the specified passenger
        /// </summary>
        /// <param name="passenger">The passenger</param>
        /// <param name="transport">The transport</param>
        private void BoardPassenger(Unit passenger, Unit transport)
        {
            ReleaseUnitWork(passenger);
            passenger.BoardedIn = transport.Id;
            passenger.Order = UnitOrder.None;
            passenger.TargetId = -1;
            passenger.State = UnitState.Idle;
            passenger.HasPath = false;
            passenger.Path = null;
            passenger.DirectMove = false;
            passenger.PathPending = false;
            passenger.QueuedMoves.Clear();
            Pathfinder.Cancel(passenger.Id);
            transport.Passengers.Add(passenger.Id);
            passenger.PrevPos = transport.Pos;
            passenger.Pos = transport.Pos;
        }

        /// <summary>Keeps boarded units at their transport position for visibility and saves.</summary>
        private void SyncBoardedUnits()
        {
            for (int i = 0; i < Units.Count; i++)
            {
                Unit unit = Units[i];
                if (unit.IsDead || unit.BoardedIn < 0)
                {
                    continue;
                }

                if (TryGetUnit(unit.BoardedIn, out Unit transport))
                {
                    unit.PrevPos = transport.Pos;
                    unit.Pos = transport.Pos;
                }
                else
                {
                    unit.BoardedIn = -1;
                    unit.Pos = unit.PrevPos;
                }
            }
        }

        /// <summary>
        /// Tries the find landing spot using the specified transport
        /// </summary>
        /// <param name="transport">The transport</param>
        /// <param name="passenger">The passenger</param>
        /// <param name="spot">The spot</param>
        /// <returns>The bool</returns>
        private bool TryFindLandingSpot(Unit transport, Unit passenger, out Vector2 spot)
        {
            float best = float.MaxValue;
            spot = default;
            bool found = false;
            Map.ToCell(transport.Pos, out int cCol, out int cRow);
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

                        int col = cCol + dx;
                        int row = cRow + dy;
                        if (!IsCellPassable(col, row, passenger.OwnerId, passenger.Def.IsNaval, passenger.Def.CanCrossWalls))
                        {
                            continue;
                        }

                        Vector2 center = MapGrid.CellCenter(col, row);
                        if (!IsSpawnPointFree(center, passenger.Id))
                        {
                            continue;
                        }

                        float distance = Vector2.DistanceSquared(center, transport.Pos);
                        if (distance < best)
                        {
                            best = distance;
                            spot = center;
                            found = true;
                        }
                    }
                }

                if (found)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Unloads the passenger using the specified passenger
        /// </summary>
        /// <param name="passenger">The passenger</param>
        /// <param name="transport">The transport</param>
        private void UnloadPassenger(Unit passenger, Unit transport)
        {
            if (!TryFindLandingSpot(transport, passenger, out Vector2 spot))
            {
                return;
            }

            transport.Passengers.Remove(passenger.Id);
            passenger.BoardedIn = -1;
            passenger.Pos = spot;
            passenger.PrevPos = spot;
            passenger.Anchor = spot;
            passenger.HasAnchor = true;
            passenger.Order = UnitOrder.None;
            passenger.TargetId = -1;
            passenger.State = UnitState.Idle;
        }

        // ------------------------------------------------------------------
        // Naval boarding
        // ------------------------------------------------------------------

        /// <summary>Counts living military passengers that can fight in a boarding action.</summary>
        /// <param name="ship">Ship to inspect.</param>
        /// <returns>Number of marines aboard.</returns>
        public int CountBoardingParty(Unit ship)
        {
            if (ship == null || ship.IsDead || ship.Def == null || !ship.Def.IsNaval)
            {
                return 0;
            }

            int count = 0;
            for (int i = 0; i < ship.Passengers.Count; i++)
            {
                if (TryGetUnit(ship.Passengers[i], out Unit passenger) && !passenger.IsDead &&
                    passenger.Def != null && passenger.Def.IsMilitary)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>Counts living defenders aboard a ship (marines plus rowers/crew).</summary>
        /// <param name="ship">Ship to inspect.</param>
        /// <returns>Number of defenders.</returns>
        public int CountShipDefenders(Unit ship)
        {
            if (ship == null || ship.IsDead || ship.Def == null || !ship.Def.IsNaval)
            {
                return 0;
            }

            int count = CountBoardingParty(ship);
            for (int i = 0; i < ship.CrewUnitIds.Count; i++)
            {
                if (TryGetUnit(ship.CrewUnitIds[i], out Unit sailor) && !sailor.IsDead)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>True when a ship can grapple and board an adjacent enemy ship.</summary>
        /// <param name="attacker">Boarding ship with at least one marine passenger.</param>
        /// <param name="target">Enemy ship within grapple range.</param>
        /// <returns>True when boarding would capture the target.</returns>
        public bool CanBoardShip(Unit attacker, Unit target)
        {
            if (attacker == null || target == null || attacker.IsDead || target.IsDead || attacker.Def == null || target.Def == null ||
                !attacker.Def.IsNaval || !target.Def.IsNaval || attacker.Def.TransportCapacity <= 0 || target.Def.TransportCapacity <= 0 ||
                attacker.Def.DefaultPrimaryWeapon == "fists" || !AreHostile(attacker.OwnerId, target.OwnerId) ||
                target.BoardedIn >= 0 || target.GarrisonBuildingId >= 0 || attacker.BoardedIn >= 0 ||
                attacker.GarrisonBuildingId >= 0 || !HasEnoughCrew(attacker))
            {
                return false;
            }

            if (Vector2.Distance(attacker.Pos, target.Pos) > 2.6f)
            {
                return false;
            }

            int marines = CountBoardingParty(attacker);
            int defenders = CountShipDefenders(target);
            if (marines < 1)
            {
                return false;
            }

            return marines > defenders || (marines == defenders && target.Hp <= target.MaxHp * 0.45f);
        }

        /// <summary>Resolves a boarding action: superior marines overwhelm the crew and take the ship.</summary>
        /// <param name="attacker">Boarding ship.</param>
        /// <param name="target">Enemy ship to capture.</param>
        /// <returns>True when the target was boarded and captured.</returns>
        private bool TryBoardShip(Unit attacker, Unit target)
        {
            if (!CanBoardShip(attacker, target))
            {
                return false;
            }

            // Defenders are overwhelmed; their crew and embarked troops are lost in the grapple.
            int[] defenders = target.Passengers.ToArray();
            for (int i = 0; i < defenders.Length; i++)
            {
                if (TryGetUnit(defenders[i], out Unit defender))
                {
                    KillUnit(defender, attacker);
                }
            }

            int[] crew = target.CrewUnitIds.ToArray();
            for (int i = 0; i < crew.Length; i++)
            {
                if (TryGetUnit(crew[i], out Unit sailor))
                {
                    KillUnit(sailor, attacker);
                }
            }

            target.Passengers.Clear();
            target.CrewUnitIds.Clear();
            CaptureUnit(target, attacker.OwnerId, attacker, force: true, boarding: true);
            if (target.OwnerId != attacker.OwnerId)
            {
                return false;
            }

            // Keep one marine aboard as the prize crew so the captured ship can act.
            for (int i = 0; i < attacker.Passengers.Count; i++)
            {
                if (!TryGetUnit(attacker.Passengers[i], out Unit marine) || marine.Def == null || !marine.Def.IsMilitary)
                {
                    continue;
                }

                if (target.Passengers.Count >= target.Def.TransportCapacity)
                {
                    break;
                }

                attacker.Passengers.RemoveAt(i);
                marine.BoardedIn = target.Id;
                marine.Pos = target.Pos;
                marine.PrevPos = target.Pos;
                marine.OwnerId = attacker.OwnerId;
                target.Passengers.Add(marine.Id);
                break;
            }

            Emit(new AreaDamageEvent
            {
                CasterId = attacker.Id,
                Center = target.Pos,
                Radius = 1.2f,
                Damage = 0f,
                AffectedCount = 1
            });
            return true;
        }

        // ------------------------------------------------------------------
        // Command handlers
        // ------------------------------------------------------------------

        /// <summary>
        /// Handles the crew using the specified command
        /// </summary>
        /// <param name="command">The command</param>
        private void HandleCrew(CrewCommand command)
        {
            if (!TryGetUnit(command.TargetId, out Unit machine) || machine.OwnerId != command.PlayerId || machine.Def == null ||
                !machine.Def.NeedsCrew)
            {
                return;
            }

            List<Unit> workers = ResolveOwnedUnits(command.PlayerId, command.UnitIds, workersOnly: true);
            for (int i = 0; i < workers.Count; i++)
            {
                if (machine.CrewUnitIds.Count >= machine.Def.CrewRequired)
                {
                    if (command.PlayerId == HumanPlayerId)
                    {
                        Alert("alert.crew_full", AlertKind.Warning, machine.Def.Name);
                    }

                    break;
                }

                Unit worker = workers[i];
                if (worker.CrewOf == machine.Id)
                {
                    continue;
                }

                if (Vector2.Distance(worker.Pos, machine.Pos) <= 3.5f)
                {
                    AttachCrewWorker(worker, machine);
                    continue;
                }

                // Distant workers walk to the machine and board it on arrival.
                ReleaseUnitWork(worker);
                worker.Order = UnitOrder.Crew;
                worker.TargetId = machine.Id;
                worker.State = UnitState.Moving;
                RequestMoveTo(worker, machine.Pos);
            }
        }

        /// <summary>
        /// Handles the mount command using the specified command
        /// </summary>
        /// <param name="command">The command</param>
        private void HandleMountCommand(MountCommand command)
        {
            BoardOntoTransport(command.PlayerId, command.UnitIds, command.TargetId, animalsOnly: true);
        }

        /// <summary>
        /// Handles the embark command using the specified command
        /// </summary>
        /// <param name="command">The command</param>
        private void HandleEmbarkCommand(EmbarkCommand command)
        {
            BoardOntoTransport(command.PlayerId, command.UnitIds, command.TargetId, animalsOnly: false);
        }

        /// <summary>
        /// Boards the onto transport using the specified player id
        /// </summary>
        /// <param name="playerId">The player id</param>
        /// <param name="unitIds">The unit ids</param>
        /// <param name="targetId">The target id</param>
        /// <param name="animalsOnly">The animals only</param>
        private void BoardOntoTransport(int playerId, int[] unitIds, int targetId, bool animalsOnly)
        {
            if (!TryGetUnit(targetId, out Unit transport) || transport.OwnerId != playerId || transport.IsDead ||
                transport.BoardedIn >= 0 || transport.GarrisonBuildingId >= 0 || transport.Def == null || transport.Def.TransportCapacity <= 0)
            {
                return;
            }

            if (animalsOnly && !transport.Def.IsAnimal)
            {
                return;
            }

            if (!animalsOnly && transport.Def.IsAnimal)
            {
                return;
            }

            List<Unit> passengers = ResolveOwnedUnits(playerId, unitIds);
            for (int i = 0; i < passengers.Count; i++)
            {
                if (transport.Passengers.Count >= transport.Def.TransportCapacity)
                {
                    if (playerId == HumanPlayerId)
                    {
                        Alert("alert.transport_full", AlertKind.Warning, transport.Def.Name);
                    }

                    break;
                }

                Unit passenger = passengers[i];
                if (passenger.Id == transport.Id || passenger.Def.IsNaval || passenger.Def.IsStationary || !CanUnitAct(passenger))
                {
                    continue;
                }

                if (animalsOnly && (!passenger.Def.IsMilitary || passenger.Def.IsAnimal))
                {
                    continue;
                }

                if (Vector2.Distance(passenger.Pos, transport.Pos) > 3.5f)
                {
                    continue;
                }

                BoardPassenger(passenger, transport);
            }
        }

        /// <summary>
        /// Handles the dismount command using the specified command
        /// </summary>
        /// <param name="command">The command</param>
        private void HandleDismountCommand(DismountCommand command)
        {
            UnloadUnits(command.PlayerId, command.UnitIds);
        }

        /// <summary>
        /// Handles the disembark command using the specified command
        /// </summary>
        /// <param name="command">The command</param>
        private void HandleDisembarkCommand(DisembarkCommand command)
        {
            UnloadUnits(command.PlayerId, command.UnitIds);
        }

        /// <summary>
        /// Ises the footprint on coast using the specified col
        /// </summary>
        /// <param name="col">The col</param>
        /// <param name="row">The row</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <returns>The bool</returns>
        private bool IsFootprintOnCoast(int col, int row, int width, int height)
        {
            for (int y = row - 1; y <= row + height; y++)
            {
                for (int x = col - 1; x <= col + width; x++)
                {
                    bool onEdge = x == col - 1 || x == col + width || y == row - 1 || y == row + height;
                    if (onEdge && Map.IsWaterCell(x, y))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Unloads the units using the specified player id
        /// </summary>
        /// <param name="playerId">The player id</param>
        /// <param name="unitIds">The unit ids</param>
        private void UnloadUnits(int playerId, int[] unitIds)
        {
            List<Unit> units = ResolveOwnedUnits(playerId, unitIds, includeInactive: true);
            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                if (unit.GarrisonBuildingId >= 0)
                {
                    continue;
                }

                if (unit.BoardedIn >= 0)
                {
                    if (TryGetUnit(unit.BoardedIn, out Unit transport))
                    {
                        UnloadPassenger(unit, transport);
                    }
                    else
                    {
                        unit.BoardedIn = -1;
                    }

                    continue;
                }

                if (unit.Passengers.Count == 0)
                {
                    continue;
                }

                int[] ids = unit.Passengers.ToArray();
                for (int j = 0; j < ids.Length; j++)
                {
                    if (TryGetUnit(ids[j], out Unit passenger))
                    {
                        UnloadPassenger(passenger, unit);
                    }
                    else
                    {
                        unit.Passengers.Remove(ids[j]);
                    }
                }
            }
        }

        // ------------------------------------------------------------------
        // Traps, splash and beast death effects
        // ------------------------------------------------------------------

        /// <summary>
        /// Updates the traps
        /// </summary>
        private void UpdateTraps()
        {
            for (int i = 0; i < Buildings.Count; i++)
            {
                Building trap = Buildings[i];
                if (trap.IsDead || trap.Def == null || !trap.Def.IsTrap || !trap.Complete || trap.Def.TrapDamage <= 0f)
                {
                    continue;
                }

                Unit intruder = null;
                for (int j = 0; j < Units.Count; j++)
                {
                    Unit unit = Units[j];
                    if (unit.IsDead || unit.BoardedIn >= 0 || unit.CrewOf >= 0 || unit.GarrisonBuildingId >= 0 ||
                        AreAllied(unit.OwnerId, trap.OwnerId) || unit.Def.IsNaval)
                    {
                        continue;
                    }

                    Map.ToCell(unit.Pos, out int col, out int row);
                    if (trap.ContainsCell(col, row) || Vector2.Distance(unit.Pos, trap.Center) <= 0.55f)
                    {
                        intruder = unit;
                        break;
                    }
                }

                if (intruder == null)
                {
                    continue;
                }

                float radius = MathF.Max(0.5f, trap.Def.TrapRadius);
                ApplyAreaDamage(trap.Center, radius, trap.Def.TrapDamage, trap.OwnerId, null, affectAll: false, excludeUnitId: -1);
                DestroyBuilding(trap, null);
            }
        }

        /// <summary>Applies raw area damage around a centre to matching active units.</summary>
        /// <param name="center">Centre in simulation coordinates.</param>
        /// <param name="radius">Radius in tiles.</param>
        /// <param name="rawDamage">Raw damage before armour.</param>
        /// <param name="sourceOwner">Owner of the effect.</param>
        /// <param name="sourceUnit">Optional source unit used as killer.</param>
        /// <param name="affectAll">True to hit allies and enemies alike (stone throwers, elephants).</param>
        /// <param name="excludeUnitId">Unit id excluded from the hit (primary target/source).</param>
        /// <returns>Number of units damaged.</returns>
        private int ApplyAreaDamage(Vector2 center, float radius, float rawDamage, int sourceOwner, Unit sourceUnit, bool affectAll, int excludeUnitId)
        {
            if (rawDamage <= 0f || radius <= 0f)
            {
                return 0;
            }

            Unit[] snapshot = Units.ToArray();
            int hit = 0;
            float radiusSq = radius * radius;
            for (int i = 0; i < snapshot.Length; i++)
            {
                Unit target = snapshot[i];
                if (target.IsDead || target.BoardedIn >= 0 || target.CrewOf >= 0 || target.GarrisonBuildingId >= 0 ||
                    target.Id == excludeUnitId || (sourceUnit != null && target.Id == sourceUnit.Id))
                {
                    continue;
                }

                if (!affectAll && AreAllied(target.OwnerId, sourceOwner))
                {
                    continue;
                }

                if (Vector2.DistanceSquared(target.Pos, center) > radiusSq)
                {
                    continue;
                }

                float damage = MathF.Max(1f, rawDamage * (1f - GetUnitArmor(target)));
                target.Hp -= damage;
                target.HitFlash = 0.18f;
                hit++;
                if (target.Hp <= 0f)
                {
                    KillUnit(target, sourceUnit);
                }
            }

            if (hit > 0 || affectAll)
            {
                Emit(new AreaDamageEvent
                {
                    CasterId = sourceUnit != null ? sourceUnit.Id : -1,
                    Center = center,
                    Radius = radius,
                    Damage = rawDamage,
                    AffectedCount = hit
                });
            }

            return hit;
        }
    }
}
