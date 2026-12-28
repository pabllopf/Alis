//  --------------------------------------------------------------------------
//  File:SimPhysics.cs
//  Alis Sample RTS - deterministic game physics adapter over Alis.Core.Physic
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Numerics;
using Alis.Core.Physic.Collisions;
using Alis.Core.Physic.Dynamics;
using Alis.Core.Physic.Dynamics.Contacts;
using Vector2F = Alis.Core.Aspect.Math.Vector.Vector2F;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Kind of static obstacle represented by a physics fixture.</summary>
    public enum PhysicsObstacleKind
    {
        /// <summary>Water cell: blocks land units but lets ships pass.</summary>
        TerrainWater,
        /// <summary>Walkable land cell: blocks ships but lets land units pass.</summary>
        TerrainLand,
        /// <summary>Rock or map boundary: blocks every unit.</summary>
        TerrainRock,
        /// <summary>Resource node cell: blocks ground movement.</summary>
        Node,
        /// <summary>Normal building footprint: blocks every unit.</summary>
        Building,
        /// <summary>Wall footprint: blocked except for units that can cross walls.</summary>
        Wall,
        /// <summary>Gate footprint: lets allies through and blocks enemies.</summary>
        Gate
    }

    /// <summary>Metadata attached to static obstacle fixtures for raycast filtering.</summary>
    public sealed class PhysicsObstacleTag
    {
        /// <summary>Obstacle kind.</summary>
        public PhysicsObstacleKind Kind { get; }

        /// <summary>Owner player id (only meaningful for gates).</summary>
        public int OwnerId { get; }

        /// <summary>Creates an obstacle tag.</summary>
        /// <param name="kind">Obstacle kind.</param>
        /// <param name="ownerId">Owner player id or -1.</param>
        public PhysicsObstacleTag(PhysicsObstacleKind kind, int ownerId = -1)
        {
            Kind = kind;
            OwnerId = ownerId;
        }
    }

    /// <summary>
    ///     Adapter between the deterministic RTS simulation and <see cref="WorldPhysic" />.
    ///     Units are fixed-rotation dynamic circle bodies, terrain/buildings/nodes are static box
    ///     fixtures with category masks for terrain, walls, gates and per-player ownership, and
    ///     queries use the module broadphase and raycasts instead of a custom uniform grid.
    /// </summary>
    public sealed class SimPhysics
    {
        /// <summary>
        /// The max players
        /// </summary>
        private const int MaxPlayers = 8;

        /// <summary>
        /// The categories
        /// </summary>
        private const Categories PlayerMask = (Categories) 0xFF;
        /// <summary>
        /// The cat 17
        /// </summary>
        private const Categories TerrainWaterCategory = Categories.Cat17;
        /// <summary>
        /// The cat 18
        /// </summary>
        private const Categories TerrainLandCategory = Categories.Cat18;
        /// <summary>
        /// The cat 19
        /// </summary>
        private const Categories TerrainRockCategory = Categories.Cat19;
        /// <summary>
        /// The cat 20
        /// </summary>
        private const Categories BuildingCategory = Categories.Cat20;
        /// <summary>
        /// The cat 21
        /// </summary>
        private const Categories WallCategory = Categories.Cat21;
        /// <summary>
        /// The cat 22
        /// </summary>
        private const Categories UnitSensorCategory = Categories.Cat22;

        /// <summary>
        /// The owner
        /// </summary>
        private readonly SimWorld _owner;
        /// <summary>
        /// The query callback
        /// </summary>
        private readonly QueryReportFixtureDelegate _queryCallback;
        /// <summary>
        /// The ray cast callback
        /// </summary>
        private readonly RayCastReportFixtureDelegate _rayCastCallback;
        /// <summary>
        /// The unit sensor handler
        /// </summary>
        private readonly OnCollisionEventHandler _unitSensorHandler;
        /// <summary>
        /// The body
        /// </summary>
        private readonly Dictionary<int, Body> _unitBodies = new Dictionary<int, Body>();
        /// <summary>
        /// The fixture
        /// </summary>
        private readonly Dictionary<int, Fixture> _unitFixtures = new Dictionary<int, Fixture>();
        /// <summary>
        /// The fixture
        /// </summary>
        private readonly Dictionary<int, Fixture> _unitSensorFixtures = new Dictionary<int, Fixture>();
        /// <summary>
        /// The body
        /// </summary>
        private readonly Dictionary<int, Body> _buildingBodies = new Dictionary<int, Body>();
        /// <summary>
        /// The body
        /// </summary>
        private readonly Dictionary<int, Body> _nodeBodies = new Dictionary<int, Body>();

        /// <summary>
        /// The world
        /// </summary>
        private WorldPhysic _world;
        /// <summary>
        /// The query results
        /// </summary>
        private List<int> _queryResults;
        /// <summary>
        /// The ray unit
        /// </summary>
        private Unit _rayUnit;
        /// <summary>
        /// The ray blocked
        /// </summary>
        private bool _rayBlocked;
        /// <summary>
        /// The step dt
        /// </summary>
        private float _stepDt;

        /// <summary>Creates a physics adapter for a simulation world.</summary>
        /// <param name="owner">Owning simulation world.</param>
        public SimPhysics(SimWorld owner)
        {
            _owner = owner ?? throw new ArgumentNullException(nameof(owner));
            _world = new WorldPhysic(Vector2F.Zero);
            _queryCallback = QueryUnitFixture;
            _rayCastCallback = RayCastFixture;
            _unitSensorHandler = OnUnitSensorCollision;
        }

        /// <summary>Underlying Alis.Core.Physic world.</summary>
        public WorldPhysic World => _world;

        /// <summary>Number of active unit bodies currently tracked.</summary>
        public int UnitBodyCount => _unitBodies.Count;

        /// <summary>Number of static bodies tracked by the adapter (terrain, live buildings and nodes).</summary>
        public int StaticBodyCount => _nodeBodies.Count + _buildingBodies.Count + 1;

        /// <summary>Returns the physics body of an active unit, if it exists.</summary>
        /// <param name="unitId">Unit id.</param>
        /// <returns>The body or null.</returns>
        public Body GetUnitBody(int unitId)
        {
            return _unitBodies.TryGetValue(unitId, out Body body) ? body : null;
        }

        /// <summary>Creates a clean physics world from the current simulation state.</summary>
        public void Rebuild()
        {
            _world = new WorldPhysic(Vector2F.Zero);
            _unitBodies.Clear();
            _unitFixtures.Clear();
            _unitSensorFixtures.Clear();
            _buildingBodies.Clear();
            _nodeBodies.Clear();

            CreateTerrain();
            for (int i = 0; i < _owner.Nodes.Count; i++)
            {
                AddNode(_owner.Nodes[i]);
            }

            for (int i = 0; i < _owner.Buildings.Count; i++)
            {
                AddBuilding(_owner.Buildings[i]);
            }

            for (int i = 0; i < _owner.Units.Count; i++)
            {
                TrackUnit(_owner.Units[i]);
            }
        }

        /// <summary>Registers or replaces a unit body when the unit is alive and active.</summary>
        /// <param name="unit">Unit to track.</param>
        public void TrackUnit(Unit unit)
        {
            if (unit == null || unit.IsDead || unit.BoardedIn >= 0 || unit.CrewOf >= 0 || unit.GarrisonBuildingId >= 0)
            {
                if (unit != null)
                {
                    RemoveUnit(unit.Id);
                }

                return;
            }

            if (_unitBodies.ContainsKey(unit.Id))
            {
                return;
            }

            Body body = _world.CreateBody(ToPhysics(unit.Pos), 0f, BodyType.Dynamic);
            body.Tag = unit;
            body.FixedRotation = true;
            body.IgnoreGravity = true;
            body.LinearDamping = 0f;
            body.AngularDamping = 0f;
            body.SleepingAllowed = true;

            Fixture fixture = body.CreateCircle(SimConstants.UnitRadius, 1f);
            fixture.GetFriction = 0f;
            fixture.GetRestitution = 0f;
            fixture.GetCollisionCategories = PlayerCategory(unit.OwnerId);
            fixture.GetCollidesWith = UnitCollisionMask(unit);

            // Sensor fixture detects overlapping active units; the contact callback applies the
            // legacy soft push without making unit bodies block each other or gates.
            Fixture sensor = body.CreateCircle(SimConstants.UnitRadius, 0f);
            sensor.GetIsSensor = true;
            sensor.GetFriction = 0f;
            sensor.GetRestitution = 0f;
            sensor.GetCollisionCategories = UnitSensorCategory;
            sensor.GetCollidesWith = IsSeparationParticipant(unit) ? UnitSensorCategory : Categories.None;
            sensor.OnCollision = _unitSensorHandler;
            _unitBodies[unit.Id] = body;
            _unitFixtures[unit.Id] = fixture;
            _unitSensorFixtures[unit.Id] = sensor;
        }

        /// <summary>Removes a unit body from the physics world.</summary>
        /// <param name="unitId">Unit id.</param>
        public void RemoveUnit(int unitId)
        {
            if (_unitBodies.TryGetValue(unitId, out Body body))
            {
                _unitBodies.Remove(unitId);
                _unitFixtures.Remove(unitId);
                _unitSensorFixtures.Remove(unitId);
                if (body.GetWorldPhysic == _world)
                {
                    _world.Remove(body);
                }
            }
        }

        /// <summary>Creates or replaces the static fixture of a building.</summary>
        /// <param name="building">Building to register.</param>
        public void AddBuilding(Building building)
        {
            if (building == null)
            {
                return;
            }

            RemoveBuilding(building.Id);
            if (building.IsDead || building.Def == null || building.Def.IsTrap ||
                (building.Def.IsGate && building.GateOpen))
            {
                return;
            }

            PhysicsObstacleKind kind;
            Categories category;
            if (building.Def.IsWall)
            {
                kind = PhysicsObstacleKind.Wall;
                category = WallCategory;
            }
            else if (building.Def.IsGate)
            {
                kind = PhysicsObstacleKind.Gate;
                category = GateCategory(building.OwnerId);
            }
            else
            {
                kind = PhysicsObstacleKind.Building;
                category = BuildingCategory;
            }

            Body body = AddStaticBox(building.Center.X, building.Center.Y, building.Def.Width,
                building.Def.Height, category, new PhysicsObstacleTag(kind, building.OwnerId));
            _buildingBodies[building.Id] = body;
        }

        /// <summary>Removes the static fixture of a building.</summary>
        /// <param name="buildingId">Building id.</param>
        public void RemoveBuilding(int buildingId)
        {
            if (_buildingBodies.TryGetValue(buildingId, out Body body))
            {
                _buildingBodies.Remove(buildingId);
                if (body.GetWorldPhysic == _world)
                {
                    _world.Remove(body);
                }
            }
        }

        /// <summary>Creates the static fixture of a live resource node cell.</summary>
        /// <param name="node">Node to register.</param>
        public void AddNode(ResourceNode node)
        {
            if (node == null)
            {
                return;
            }

            RemoveNode(node.Id);
            if (node.Depleted || node.Covered)
            {
                return;
            }

            Body body = AddStaticBox(MapGrid.CellCenter(node.Col, node.Row).X, MapGrid.CellCenter(node.Col, node.Row).Y, 1f, 1f, BuildingCategory,
                new PhysicsObstacleTag(PhysicsObstacleKind.Node));
            _nodeBodies[node.Id] = body;
        }

        /// <summary>Removes the static fixture of a node.</summary>
        /// <param name="nodeId">Node id.</param>
        public void RemoveNode(int nodeId)
        {
            if (_nodeBodies.TryGetValue(nodeId, out Body body))
            {
                _nodeBodies.Remove(nodeId);
                if (body.GetWorldPhysic == _world)
                {
                    _world.Remove(body);
                }
            }
        }

        /// <summary>
        ///     Synchronizes unit bodies with externally changed positions and state before a tick:
        ///     updates collision masks, creates/removes bodies and zeroes stale velocities.
        /// </summary>
        /// <param name="units">Live and dead units of the simulation.</param>
        public void BeginMovement(IReadOnlyList<Unit> units)
        {
            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                bool active = !unit.IsDead && unit.BoardedIn < 0 && unit.CrewOf < 0 && unit.GarrisonBuildingId < 0;
                if (!active)
                {
                    RemoveUnit(unit.Id);
                    continue;
                }

                if (!_unitBodies.TryGetValue(unit.Id, out Body body))
                {
                    TrackUnit(unit);
                    continue;
                }

                Vector2F target = ToPhysics(unit.Pos);
                Vector2F current = body.Position;
                if (current.X != target.X || current.Y != target.Y)
                {
                    body.SetTransform(ref target, 0f);
                }

                Fixture fixture = _unitFixtures[unit.Id];
                Categories category = PlayerCategory(unit.OwnerId);
                Categories mask = UnitCollisionMask(unit);
                if (fixture.GetCollisionCategories != category)
                {
                    fixture.GetCollisionCategories = category;
                }

                if (fixture.GetCollidesWith != mask)
                {
                    fixture.GetCollidesWith = mask;
                }

                Fixture sensor = _unitSensorFixtures[unit.Id];
                Categories sensorMask = IsSeparationParticipant(unit) ? UnitSensorCategory : Categories.None;
                if (sensor.GetCollidesWith != sensorMask)
                {
                    sensor.GetCollidesWith = sensorMask;
                }

                body.LinearVelocity = Vector2F.Zero;
            }
        }

        /// <summary>Sets the desired linear velocity of a unit body for this tick.</summary>
        /// <param name="unit">Moving unit.</param>
        /// <param name="velocity">Velocity in simulation tiles per second.</param>
        public void SetUnitVelocity(Unit unit, Vector2 velocity)
        {
            if (_unitBodies.TryGetValue(unit.Id, out Body body))
            {
                body.LinearVelocity = ToPhysics(velocity);
            }
        }

        /// <summary>Steps the physics solver and writes resolved body positions back into units.</summary>
        /// <param name="units">Live units of the simulation.</param>
        /// <param name="dt">Fixed simulation step in seconds.</param>
        public void Step(IReadOnlyList<Unit> units, float dt)
        {
            _stepDt = dt;
            _world.Step(dt);
            _stepDt = 0f;
            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                if (_unitBodies.TryGetValue(unit.Id, out Body body) && !unit.IsDead && unit.BoardedIn < 0 &&
                    unit.CrewOf < 0 && unit.GarrisonBuildingId < 0)
                {
                    Vector2F position = body.Position;
                    unit.Pos = new Vector2(position.X, position.Y);
                }
            }
        }

        /// <summary>Collects unit ids whose fixtures overlap an AABB around a point.</summary>
        /// <param name="center">Query centre in simulation tiles.</param>
        /// <param name="radius">Half extents of the query box.</param>
        /// <param name="results">Receives matching unit ids; cleared first.</param>
        public void QueryUnits(Vector2 center, float radius, List<int> results)
        {
            results.Clear();
            if (_world == null || results == null)
            {
                return;
            }

            float extent = MathF.Max(0.001f, radius);
            Aabb box = new Aabb(new Vector2F(center.X - extent, center.Y - extent),
                new Vector2F(center.X + extent, center.Y + extent));
            _queryResults = results;
            _world.QueryAabb(_queryCallback, ref box);
            _queryResults = null;
        }

        /// <summary>
        ///     Checks a straight segment against static physics obstacles with the same owner,
        ///     wall-crossing and water rules used by the grid pathfinder.
        /// </summary>
        /// <param name="unit">Moving unit whose rules apply.</param>
        /// <param name="from">Segment start in simulation tiles.</param>
        /// <param name="to">Segment end in simulation tiles.</param>
        /// <returns>True when no blocking static fixture is crossed.</returns>
        public bool IsLineWalkableFor(Unit unit, Vector2 from, Vector2 to)
        {
            if (_world == null || unit == null || unit.Def == null)
            {
                return false;
            }

            _rayUnit = unit;
            _rayBlocked = false;
            _world.RayCast(_rayCastCallback, ToPhysics(from), ToPhysics(to));
            _rayUnit = null;
            return !_rayBlocked;
        }

        /// <summary>
        /// Creates the terrain
        /// </summary>
        private void CreateTerrain()
        {
            Body terrain = _world.CreateBody(Vector2F.Zero, 0f, BodyType.Static);
            int width = _owner.Map.Width;
            int height = _owner.Map.Height;

            // Merge each row into horizontal runs to keep the static fixture count low.
            for (int row = 0; row < height; row++)
            {
                int col = 0;
                while (col < width)
                {
                    PhysicsObstacleKind kind;
                    Categories category;
                    if (_owner.Map.IsWaterCell(col, row))
                    {
                        kind = PhysicsObstacleKind.TerrainWater;
                        category = TerrainWaterCategory;
                    }
                    else if (!_owner.Map.IsTerrainWalkable(col, row))
                    {
                        kind = PhysicsObstacleKind.TerrainRock;
                        category = TerrainRockCategory;
                    }
                    else
                    {
                        kind = PhysicsObstacleKind.TerrainLand;
                        category = TerrainLandCategory;
                    }

                    int start = col;
                    col++;
                    while (col < width)
                    {
                        bool same = kind == PhysicsObstacleKind.TerrainWater
                            ? _owner.Map.IsWaterCell(col, row)
                            : kind == PhysicsObstacleKind.TerrainRock
                                ? !_owner.Map.IsTerrainWalkable(col, row) && !_owner.Map.IsWaterCell(col, row)
                                : _owner.Map.IsTerrainWalkable(col, row);
                        if (!same)
                        {
                            break;
                        }

                        col++;
                    }

                    float runWidth = col - start;
                    AddStaticFixture(terrain, start + runWidth * 0.5f, row + 0.5f, runWidth, 1f,
                        category, new PhysicsObstacleTag(kind));
                }
            }

            // Out-of-bounds boundary walls block every unit even if a body is teleported near the edge.
            const float edge = 2f;
            AddStaticFixture(terrain, -edge * 0.5f, height * 0.5f, edge, height + edge * 2f,
                TerrainRockCategory, new PhysicsObstacleTag(PhysicsObstacleKind.TerrainRock));
            AddStaticFixture(terrain, width + edge * 0.5f, height * 0.5f, edge, height + edge * 2f,
                TerrainRockCategory, new PhysicsObstacleTag(PhysicsObstacleKind.TerrainRock));
            AddStaticFixture(terrain, width * 0.5f, -edge * 0.5f, width + edge * 2f, edge,
                TerrainRockCategory, new PhysicsObstacleTag(PhysicsObstacleKind.TerrainRock));
            AddStaticFixture(terrain, width * 0.5f, height + edge * 0.5f, width + edge * 2f, edge,
                TerrainRockCategory, new PhysicsObstacleTag(PhysicsObstacleKind.TerrainRock));
        }

        /// <summary>
        /// Adds the static box using the specified center x
        /// </summary>
        /// <param name="centerX">The center</param>
        /// <param name="centerY">The center</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="category">The category</param>
        /// <param name="tag">The tag</param>
        /// <returns>The body</returns>
        private Body AddStaticBox(float centerX, float centerY, float width, float height, Categories category,
            PhysicsObstacleTag tag)
        {
            Body body = _world.CreateBody(new Vector2F(centerX, centerY), 0f, BodyType.Static);
            AddStaticFixture(body, centerX, centerY, MathF.Max(0.01f, width), MathF.Max(0.01f, height),
                category, tag);
            return body;
        }

        /// <summary>
        /// Adds the static fixture using the specified body
        /// </summary>
        /// <param name="body">The body</param>
        /// <param name="centerX">The center</param>
        /// <param name="centerY">The center</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="category">The category</param>
        /// <param name="tag">The tag</param>
        private static void AddStaticFixture(Body body, float centerX, float centerY, float width, float height,
            Categories category, PhysicsObstacleTag tag)
        {
            Fixture fixture = body.CreateRectangle(width, height, 0f,
                new Vector2F(centerX - body.Position.X, centerY - body.Position.Y));
            fixture.GetFriction = 0f;
            fixture.GetRestitution = 0f;
            fixture.GetCollisionCategories = category;
            fixture.GetCollidesWith = PlayerMask;
            fixture.Tag = tag;
        }

        /// <summary>
        /// Units the collision mask using the specified unit
        /// </summary>
        /// <param name="unit">The unit</param>
        /// <returns>The mask</returns>
        private Categories UnitCollisionMask(Unit unit)
        {
            bool naval = unit.Def != null && unit.Def.IsNaval;
            Categories mask = (naval
                ? TerrainLandCategory | TerrainRockCategory
                : TerrainWaterCategory | TerrainRockCategory) | BuildingCategory;

            if (unit.Def == null || !unit.Def.CanCrossWalls)
            {
                mask |= WallCategory;
            }

            mask |= EnemyGateMask(unit.OwnerId);
            return mask;
        }

        /// <summary>
        /// Enemies the gate mask using the specified owner id
        /// </summary>
        /// <param name="ownerId">The owner id</param>
        /// <returns>The mask</returns>
        private Categories EnemyGateMask(int ownerId)
        {
            Categories mask = Categories.None;
            for (int p = 0; p < MaxPlayers; p++)
            {
                if (p == ownerId || _owner.AreAllied(ownerId, p))
                {
                    continue;
                }

                mask |= GateCategory(p);
            }

            return mask;
        }

        /// <summary>
        /// Players the category using the specified owner id
        /// </summary>
        /// <param name="ownerId">The owner id</param>
        /// <returns>The categories</returns>
        private static Categories PlayerCategory(int ownerId)
        {
            int slot = ownerId < 0 ? 0 : ownerId % MaxPlayers;
            return (Categories) (1 << slot);
        }

        /// <summary>
        /// Gates the category using the specified owner id
        /// </summary>
        /// <param name="ownerId">The owner id</param>
        /// <returns>The categories</returns>
        private static Categories GateCategory(int ownerId)
        {
            int slot = ownerId < 0 ? 0 : ownerId % MaxPlayers;
            return (Categories) (1 << (8 + slot));
        }

        /// <summary>
        /// Ons the unit sensor collision using the specified sender
        /// </summary>
        /// <param name="sender">The sender</param>
        /// <param name="other">The other</param>
        /// <param name="contact">The contact</param>
        /// <returns>The bool</returns>
        private bool OnUnitSensorCollision(Fixture sender, Fixture other, Contact contact)
        {
            Body bodyA = sender.GetBody;
            Body bodyB = other.GetBody;
            if (bodyA != null && bodyB != null && bodyA.Tag is Unit unitA && bodyB.Tag is Unit unitB)
            {
                // Both sensor fixtures subscribe to the same handler: process each pair only once.
                if (unitA.Id < unitB.Id)
                {
                    ApplySoftSeparation(unitA, unitB);
                }

                // Returning false keeps the sensor contact report firing while units overlap.
                return false;
            }

            return true;
        }

        /// <summary>
        /// Applies the soft separation using the specified a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        private void ApplySoftSeparation(Unit a, Unit b)
        {
            if (_stepDt <= 0f || !IsSeparationParticipant(a) || !IsSeparationParticipant(b))
            {
                return;
            }

            const float minDistance = SimConstants.UnitRadius * 2f;
            Vector2 delta = b.Pos - a.Pos;
            float distanceSq = delta.LengthSquared();
            if (distanceSq >= minDistance * minDistance)
            {
                return;
            }

            Vector2 direction;
            float distance;
            if (distanceSq < 0.000001f)
            {
                float angle = (a.Id * 7919 + b.Id * 104729) * 0.001f;
                direction = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
                distance = 0f;
            }
            else
            {
                distance = MathF.Sqrt(distanceSq);
                direction = delta / distance;
            }

            float overlap = MathF.Min((minDistance - distance) * 0.5f, 0.03f);
            if (overlap <= 0f || !_unitBodies.TryGetValue(a.Id, out Body bodyA) ||
                !_unitBodies.TryGetValue(b.Id, out Body bodyB))
            {
                return;
            }

            Vector2 pushA = -direction * (overlap / _stepDt);
            Vector2 pushB = direction * (overlap / _stepDt);
            Vector2F velocityA = bodyA.LinearVelocity;
            Vector2F velocityB = bodyB.LinearVelocity;
            bodyA.LinearVelocity = new Vector2F(velocityA.X + pushA.X, velocityA.Y + pushA.Y);
            bodyB.LinearVelocity = new Vector2F(velocityB.X + pushB.X, velocityB.Y + pushB.Y);
            bodyA.Awake = true;
            bodyB.Awake = true;
        }

        /// <summary>
        /// Ises the separation participant using the specified unit
        /// </summary>
        /// <param name="unit">The unit</param>
        /// <returns>The bool</returns>
        private bool IsSeparationParticipant(Unit unit)
        {
            return !unit.IsDead && unit.BoardedIn < 0 && unit.CrewOf < 0 && unit.GarrisonBuildingId < 0 &&
                   _owner.CanUnitAct(unit) && unit.State != UnitState.Working && unit.State != UnitState.Building &&
                   unit.Def != null && !unit.Def.IsStationary;
        }

        /// <summary>
        /// Queries the unit fixture using the specified fixture
        /// </summary>
        /// <param name="fixture">The fixture</param>
        /// <returns>The bool</returns>
        private bool QueryUnitFixture(Fixture fixture)
        {
            if (fixture.GetIsSensor)
            {
                return true;
            }

            Body body = fixture.GetBody;
            if (body != null && body.Tag is Unit unit && !unit.IsDead && unit.BoardedIn < 0 && unit.CrewOf < 0 &&
                unit.GarrisonBuildingId < 0 && _queryResults != null)
            {
                _queryResults.Add(unit.Id);
            }

            return true;
        }

        /// <summary>
        /// Rays the cast fixture using the specified fixture
        /// </summary>
        /// <param name="fixture">The fixture</param>
        /// <param name="point">The point</param>
        /// <param name="normal">The normal</param>
        /// <param name="fraction">The fraction</param>
        /// <returns>The float</returns>
        private float RayCastFixture(Fixture fixture, Vector2F point, Vector2F normal, float fraction)
        {
            if (fixture.GetBody != null && fixture.GetBody.Tag is Unit)
            {
                return -1f;
            }

            if (_rayUnit == null || !(fixture.Tag is PhysicsObstacleTag tag))
            {
                return -1f;
            }

            bool blocks;
            switch (tag.Kind)
            {
                case PhysicsObstacleKind.TerrainWater:
                    blocks = _rayUnit.Def == null || !_rayUnit.Def.IsNaval;
                    break;
                case PhysicsObstacleKind.TerrainLand:
                    blocks = _rayUnit.Def != null && _rayUnit.Def.IsNaval;
                    break;
                case PhysicsObstacleKind.TerrainRock:
                case PhysicsObstacleKind.Node:
                case PhysicsObstacleKind.Building:
                    blocks = true;
                    break;
                case PhysicsObstacleKind.Wall:
                    blocks = _rayUnit.Def == null || !_rayUnit.Def.CanCrossWalls;
                    break;
                case PhysicsObstacleKind.Gate:
                    blocks = tag.OwnerId < 0 || !_owner.AreAllied(_rayUnit.OwnerId, tag.OwnerId);
                    break;
                default:
                    blocks = true;
                    break;
            }

            if (!blocks)
            {
                return -1f;
            }

            _rayBlocked = true;
            return 0f;
        }

        /// <summary>
        /// Returns the physics using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The vector</returns>
        private static Vector2F ToPhysics(Vector2 value) => new Vector2F(value.X, value.Y);
    }
}
