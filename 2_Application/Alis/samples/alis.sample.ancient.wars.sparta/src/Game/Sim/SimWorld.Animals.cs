//  --------------------------------------------------------------------------
//  File:SimWorld.Animals.cs
//  Alis Sample RTS - wandering, fleeing and ecosystem placement of huntable animals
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
        /// <summary>Territory radius used to keep a herd within its local ecosystem.</summary>
        public const float AnimalHomeRadius = 13f;
        /// <summary>
        /// The animal threat radius
        /// </summary>
        private const float AnimalThreatRadius = 4.8f;
        /// <summary>
        /// The animal wander radius
        /// </summary>
        private const float AnimalWanderRadius = 8f;
        /// <summary>
        /// The animal hunt reach
        /// </summary>
        private const float AnimalHuntReach = 1.75f;

        /// <summary>Initializes the species, home and idle state of a newly spawned hunt node.</summary>
        /// <param name="node">Hunt node to initialize.</param>
        /// <param name="ecosystem">Mission ecosystem id.</param>
        /// <param name="huntSlot">Zero-based hunt node order in the mission.</param>
        /// <param name="consumeRng">True to draw the initial graze timer from the deterministic RNG.</param>
        internal void InitializeAnimalNode(ResourceNode node, string ecosystem, int huntSlot, bool consumeRng)
        {
            if (node == null || !node.IsHunt)
            {
                return;
            }

            node.Species = AnimalSpecies.PickForEcosystem(ecosystem, huntSlot);
            node.Home = node.Center;
            node.MoveTarget = node.Center;
            node.Facing = node.Id % 2 == 0 ? 0f : MathF.PI;
            AnimalSpeciesDef species = AnimalSpecies.Resolve(node.Species);
            node.IdleTimer = consumeRng
                ? Rng.Range(0.15f, MathF.Max(0.6f, species.IdleMax * 0.5f))
                : 0f;
        }

        /// <summary>Restores a saved hunt node including its wander target and timers.</summary>
        /// <param name="node">Node to restore.</param>
        /// <param name="species">Saved species id (empty for legacy saves).</param>
        /// <param name="pos">Saved world position.</param>
        /// <param name="home">Saved home centre.</param>
        /// <param name="target">Saved movement target.</param>
        /// <param name="idleTimer">Saved idle timer.</param>
        /// <param name="facing">Saved facing angle.</param>
        /// <param name="ecosystem">Mission ecosystem id.</param>
        /// <param name="huntSlot">Zero-based hunt node order.</param>
        internal void RestoreAnimalNode(ResourceNode node, string species, Vector2 pos, Vector2 home, Vector2 target,
            float idleTimer, float facing, string ecosystem, int huntSlot)
        {
            if (node == null || !node.IsHunt)
            {
                return;
            }

            if (string.IsNullOrEmpty(species))
            {
                InitializeAnimalNode(node, ecosystem, huntSlot, false);
                return;
            }

            node.Species = AnimalSpecies.TryGet(species)?.Id ?? AnimalSpecies.PickForEcosystem(ecosystem, huntSlot);
            node.Center = pos;
            node.Home = home;
            node.MoveTarget = target;
            node.IdleTimer = idleTimer;
            node.Facing = facing;
            Map.ToCell(node.Center, out int col, out int row);
            node.Col = col;
            node.Row = row;
        }

        /// <summary>Advances wandering, fleeing and map footprint of every live huntable animal.</summary>
        /// <param name="dt">Tick duration in seconds.</param>
        private void UpdateAnimals(float dt)
        {
            for (int i = 0; i < Nodes.Count; i++)
            {
                ResourceNode node = Nodes[i];
                if (!node.IsHunt || node.Depleted || node.Covered)
                {
                    continue;
                }

                if (string.IsNullOrEmpty(node.Species))
                {
                    node.Species = AnimalSpecies.PickForEcosystem(AnimalSpecies.EcosystemFor(MissionDef), i);
                    node.Home = node.Center;
                    node.MoveTarget = node.Center;
                }

                AnimalSpeciesDef species = AnimalSpecies.Resolve(node.Species);
                Unit threat = FindNearestAnimalThreat(node.Center, AnimalThreatRadius, out float threatDistance);
                float speed = species.WalkSpeed;
                if (threat != null && threatDistance <= 2.25f)
                {
                    // Cornered at close quarters: brace in place so the hunter can land the kill.
                    node.MoveTarget = node.Center;
                    node.IdleTimer = 0.8f;
                    UpdateNodeFacing(node, threat.Pos);
                    continue;
                }

                if (threat != null)
                {
                    speed = species.FleeSpeed;
                    if (!TryChooseFleeTarget(node, threat, out Vector2 fleeTarget))
                    {
                        UpdateNodeFacing(node, node.Center);
                        continue;
                    }

                    node.MoveTarget = fleeTarget;
                    node.IdleTimer = 0f;
                }
                else if (node.IdleTimer > 0f)
                {
                    node.IdleTimer = MathF.Max(0f, node.IdleTimer - dt);
                    continue;
                }
                else if (Vector2.DistanceSquared(node.Center, node.MoveTarget) <= 0.0025f)
                {
                    if (TryChooseWanderTarget(node, out Vector2 wanderTarget))
                    {
                        node.MoveTarget = wanderTarget;
                    }
                    else
                    {
                        node.IdleTimer = species.IdleMin;
                        continue;
                    }
                }

                MoveAnimal(node, dt, speed, species);
            }
        }

        /// <summary>
        /// Finds the nearest animal threat using the specified position
        /// </summary>
        /// <param name="position">The position</param>
        /// <param name="radius">The radius</param>
        /// <param name="nearestDistance">The nearest distance</param>
        /// <returns>The best</returns>
        private Unit FindNearestAnimalThreat(Vector2 position, float radius, out float nearestDistance)
        {
            Unit best = null;
            float bestDistanceSq = radius * radius;
            nearestDistance = float.MaxValue;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit unit = Units[i];
                if (unit == null || unit.IsDead || unit.BoardedIn >= 0 || unit.CrewOf >= 0 || unit.GarrisonBuildingId >= 0 || unit.Def == null || unit.Def.IsNaval)
                {
                    continue;
                }

                float distanceSq = Vector2.DistanceSquared(unit.Pos, position);
                if (distanceSq < bestDistanceSq)
                {
                    bestDistanceSq = distanceSq;
                    best = unit;
                    nearestDistance = MathF.Sqrt(distanceSq);
                }
            }

            return best;
        }

        /// <summary>
        /// Tries the choose flee target using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="threat">The threat</param>
        /// <param name="target">The target</param>
        /// <returns>The bool</returns>
        private bool TryChooseFleeTarget(ResourceNode node, Unit threat, out Vector2 target)
        {
            Vector2 away = node.Center - threat.Pos;
            if (away.LengthSquared() < 0.0001f)
            {
                away = new Vector2(MathF.Cos(node.Facing), MathF.Sin(node.Facing));
            }

            away = Vector2.Normalize(away);
            for (int attempt = 0; attempt < 7; attempt++)
            {
                float angle = attempt == 0 ? 0f : (attempt % 2 == 0 ? 1f : -1f) * ((attempt + 1) / 2) * 0.55f;
                Vector2 direction = Rotate(away, angle);
                Vector2 candidate = ClampToHome(node.Home, node.Center + direction * 4.4f, AnimalHomeRadius);
                if (IsAnimalCellFree(node, candidate) && IsAnimalPathClear(node, node.Center, candidate))
                {
                    target = candidate;
                    return true;
                }
            }

            target = node.Center;
            return false;
        }

        /// <summary>
        /// Tries the choose wander target using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="target">The target</param>
        /// <returns>The bool</returns>
        private bool TryChooseWanderTarget(ResourceNode node, out Vector2 target)
        {
            AnimalSpeciesDef species = AnimalSpecies.Resolve(node.Species);
            for (int attempt = 0; attempt < 18; attempt++)
            {
                float angle = Rng.Range(0f, MathF.PI * 2f);
                float distance = Rng.Range(2.0f, AnimalWanderRadius);
                Vector2 candidate = ClampToHome(node.Home,
                    node.Home + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * distance, AnimalHomeRadius);
                if (Vector2.DistanceSquared(candidate, node.Center) < 0.8f * 0.8f)
                {
                    continue;
                }

                if (IsAnimalCellFree(node, candidate) && IsAnimalPathClear(node, node.Center, candidate))
                {
                    target = candidate;
                    return true;
                }
            }

            // Tight spaces (islets, peninsulas): try a short step into an adjacent free cell.
            float baseAngle = Rng.Range(0f, MathF.PI * 2f);
            for (int step = 0; step < 8; step++)
            {
                float angle = baseAngle + step * MathF.PI / 4f;
                Vector2 candidate = ClampToHome(node.Home,
                    node.Center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 1.35f, AnimalHomeRadius);
                if (IsAnimalCellFree(node, candidate) &&
                    Map.NodeAt((int) MathF.Floor(candidate.X), (int) MathF.Floor(candidate.Y)) != node.Id)
                {
                    target = candidate;
                    return true;
                }
            }

            target = node.Center;
            node.IdleTimer = MathF.Max(0.4f, species.IdleMin * 0.6f);
            return false;
        }

        /// <summary>
        /// Ises the animal path clear using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="from">The from</param>
        /// <param name="to">The to</param>
        /// <returns>The bool</returns>
        private bool IsAnimalPathClear(ResourceNode node, Vector2 from, Vector2 to)
        {
            float distance = Vector2.Distance(from, to);
            int steps = Math.Max(1, (int) MathF.Ceiling(distance / 0.35f));
            int lastCol = int.MinValue;
            int lastRow = int.MinValue;
            for (int i = 1; i <= steps; i++)
            {
                Vector2 point = Vector2.Lerp(from, to, i / (float) steps);
                Map.ToCell(point, out int col, out int row);
                if (col == lastCol && row == lastRow)
                {
                    continue;
                }

                lastCol = col;
                lastRow = row;
                if (!Map.InBounds(col, row) || !Map.IsTerrainWalkable(col, row) || Map.HasBuilding(col, row))
                {
                    return false;
                }

                int occupant = Map.NodeAt(col, row);
                if (occupant >= 0 && occupant != node.Id)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Moves the animal using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="dt">The dt</param>
        /// <param name="speed">The speed</param>
        /// <param name="species">The species</param>
        private void MoveAnimal(ResourceNode node, float dt, float speed, AnimalSpeciesDef species)
        {
            Vector2 delta = node.MoveTarget - node.Center;
            float distance = delta.Length();
            if (distance <= 0.0001f)
            {
                node.IdleTimer = Rng.Range(species.IdleMin, species.IdleMax);
                return;
            }

            Vector2 direction = delta / distance;
            float step = MathF.Min(distance, speed * dt);
            Vector2 next = node.Center + direction * step;
            Map.ToCell(next, out int nextCol, out int nextRow);
            if (nextCol != node.Col || nextRow != node.Row)
            {
                if (!IsAnimalCellFree(node, nextCol, nextRow))
                {
                    if (!TryChooseWanderTarget(node, out Vector2 detour))
                    {
                        node.MoveTarget = node.Center;
                        node.IdleTimer = MathF.Max(0.35f, species.IdleMin * 0.5f);
                        return;
                    }

                    node.MoveTarget = detour;
                    return;
                }
            }

            node.Facing = MathF.Atan2(delta.Y, delta.X);
            node.Center = next;
            if (nextCol != node.Col || nextRow != node.Row)
            {
                if (Map.NodeAt(node.Col, node.Row) == node.Id)
                {
                    Map.ClearNode(node.Col, node.Row);
                }

                node.Col = nextCol;
                node.Row = nextRow;
                Map.SetNode(node.Col, node.Row, node.Id);
                Physics?.RemoveNode(node.Id);
                Physics?.AddNode(node);
            }

            if (step >= distance - 0.0001f)
            {
                node.Center = node.MoveTarget;
                node.IdleTimer = Rng.Range(species.IdleMin, species.IdleMax);
            }
        }

        /// <summary>
        /// Updates the node facing using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="target">The target</param>
        private void UpdateNodeFacing(ResourceNode node, Vector2 target)
        {
            Vector2 delta = target - node.Center;
            if (delta.LengthSquared() > 0.0001f)
            {
                node.Facing = MathF.Atan2(delta.Y, delta.X);
            }
        }

        /// <summary>
        /// Ises the animal cell free using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="position">The position</param>
        /// <returns>The bool</returns>
        private bool IsAnimalCellFree(ResourceNode node, Vector2 position)
        {
            Map.ToCell(position, out int col, out int row);
            return IsAnimalCellFree(node, col, row);
        }

        /// <summary>
        /// Ises the animal cell free using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="col">The col</param>
        /// <param name="row">The row</param>
        /// <returns>The bool</returns>
        private bool IsAnimalCellFree(ResourceNode node, int col, int row)
        {
            if (!Map.InBounds(col, row) || !Map.IsTerrainWalkable(col, row) || Map.HasBuilding(col, row))
            {
                return false;
            }

            int occupant = Map.NodeAt(col, row);
            if (occupant >= 0 && occupant != node.Id)
            {
                return false;
            }

            Vector2 cellCenter = MapGrid.CellCenter(col, row);
            for (int i = 0; i < Units.Count; i++)
            {
                Unit unit = Units[i];
                if (unit != null && !unit.IsDead && unit.BoardedIn < 0 && unit.CrewOf < 0 && unit.GarrisonBuildingId < 0 &&
                    Vector2.DistanceSquared(unit.Pos, cellCenter) < 0.6f * 0.6f)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Clamps the to home using the specified home
        /// </summary>
        /// <param name="home">The home</param>
        /// <param name="candidate">The candidate</param>
        /// <param name="radius">The radius</param>
        /// <returns>The candidate</returns>
        private static Vector2 ClampToHome(Vector2 home, Vector2 candidate, float radius)
        {
            Vector2 delta = candidate - home;
            float length = delta.Length();
            if (length > radius && length > 0.0001f)
            {
                return home + delta * (radius / length);
            }

            return candidate;
        }

        /// <summary>
        /// Rotates the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="angle">The angle</param>
        /// <returns>The vector</returns>
        private static Vector2 Rotate(Vector2 value, float angle)
        {
            float cos = MathF.Cos(angle);
            float sin = MathF.Sin(angle);
            return new Vector2(value.X * cos - value.Y * sin, value.X * sin + value.Y * cos);
        }
    }
}
