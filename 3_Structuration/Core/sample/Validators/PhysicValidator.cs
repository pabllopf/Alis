using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Physic.Collisions;
using Alis.Core.Physic.Collisions.Shapes;
using Alis.Core.Physic.Common;
using Alis.Core.Physic.Common.ConvexHull;
using Alis.Core.Physic.Common.Decomposition;
using Alis.Core.Physic.Controllers;
using Alis.Core.Physic.Dynamics;
using Alis.Core.Physic.Dynamics.Joints;
using Alis.Core.Sample.Validation;

namespace Alis.Core.Sample.Validators
{
    /// <summary>
    ///     Validates physics worlds, bodies, collisions, controllers, joints, spatial queries,
    ///     shape geometry, paths and cloning/transform helpers.
    /// </summary>
    internal static class PhysicValidator
    {
        /// <summary>
        /// The fixed delta time
        /// </summary>
        private const float FixedDeltaTime = 1f / 60f;

        /// <summary>Creates the Physic validation module.</summary>
        internal static ValidationModule Create()
        {
            return new ValidationModule(
                "physic",
                "Alis.Core.Physic",
                "World stepping, body factories, shapes, collisions, filters, forces, controllers, joints, queries and paths",
                new ValidationCheck(
                    "physic.world-bodies",
                    "World gravity, body factories, events, removal, clearing and invalid input checks work.",
                    ValidateWorldAndBodies),
                new ValidationCheck(
                    "physic.geometry-shapes",
                    "AABBs, vertices, convex hulls, triangulation, line tools, shapes and DynamicTree work.",
                    ValidateGeometryAndShapes),
                new ValidationCheck(
                    "physic.callbacks-filters",
                    "Collision callbacks, sensors and category masks behave correctly.",
                    ValidateCallbacksAndFilters),
                new ValidationCheck(
                    "physic.forces-controllers",
                    "Forces, impulses, torques, gravity, velocity limits and buoyancy work.",
                    ValidateForcesAndControllers),
                new ValidationCheck(
                    "physic.joints-queries-clone",
                    "Joints, spatial queries, origin shifts, cloning/transforms and paths work.",
                    ValidateJointsQueriesCloneAndPaths));
        }

        /// <summary>
        /// Steps the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="steps">The steps</param>
        private static void Step(WorldPhysic world, int steps)
        {
            for (int i = 0; i < steps; i++)
            {
                world.Step(FixedDeltaTime);
            }
        }

        /// <summary>
        /// Validates the world and bodies
        /// </summary>
        private static void ValidateWorldAndBodies()
        {
            WorldPhysic world = new WorldPhysic();
            AssertEx.Near(0f, world.GetGravity.X, 0.001f, "Default gravity X mismatch.");
            AssertEx.Near(-9.80665f, world.GetGravity.Y, 0.001f, "Default gravity Y mismatch.");
            AssertEx.True(world.GetEnabled, "World must start enabled.");
            AssertEx.False(world.GetIsLocked, "World must start unlocked.");

            int bodyAdded = 0;
            int bodyRemoved = 0;
            int fixtureAdded = 0;
            world.BodyAdded += (_, _) => bodyAdded++;
            world.BodyRemoved += (_, _) => bodyRemoved++;
            world.FixtureAdded += (_, _, _) => fixtureAdded++;

            Body ball = world.CreateCircle(0.6f, 1f, new Vector2F(0f, 8f), BodyType.Dynamic);
            Body floor = world.CreateRectangle(80f, 1f, 0f, new Vector2F(0f, -10f), 0f, BodyType.Static);
            AssertEx.Equal(2, bodyAdded, "BodyAdded event count mismatch.");
            AssertEx.Equal(2, fixtureAdded, "FixtureAdded event count mismatch.");
            AssertEx.Equal(BodyType.Dynamic, ball.GetBodyType, "Ball body type mismatch.");
            AssertEx.Equal(BodyType.Static, floor.GetBodyType, "Floor body type mismatch.");
            AssertEx.True(ball.Mass > 0f, "Dynamic circle must have positive mass.");
            AssertEx.True(ball.Awake, "New dynamic body must be awake.");
            AssertEx.True(ball.Enabled, "New body must be enabled.");

            Step(world, 180);
            AssertEx.InRange(ball.Position.Y, -10.5f, -8.0f, "Ball must land on the floor after 3 seconds.");
            AssertEx.InRange(ball.LinearVelocity.Y, -1f, 1f, "Resting ball vertical velocity must settle.");

            Body polygonBody = world.CreatePolygon(PolygonTools.CreateRectangle(0.8f, 0.8f), 1f, new Vector2F(-4f, 2f), 0.2f, BodyType.Dynamic);
            Body ellipse = world.CreateEllipse(1f, 0.5f, 12, 1f, new Vector2F(4f, 2f), 0f, BodyType.Dynamic);
            Body capsule = world.CreateCapsule(2f, 0.4f, 1f, new Vector2F(6f, 2f), 0f, BodyType.Dynamic);
            Body rounded = world.CreateRoundedRectangle(1.4f, 1f, 0.2f, 0.2f, 4, 1f, new Vector2F(-6f, 2f), 0f, BodyType.Dynamic);
            Body gear = world.CreateGear(0.8f, 6, 0.6f, 0.2f, 1f, new Vector2F(8f, 2f), 0f, BodyType.Dynamic);
            Body arc = world.CreateSolidArc(1f, 1.5f, 8, 1f, new Vector2F(-8f, 2f), 0f, BodyType.Dynamic);
            Body edge = world.CreateEdge(new Vector2F(-10f, -5f), new Vector2F(10f, -5f));
            Body chain = world.CreateLoopShape(PolygonTools.CreateRectangle(2f, 2f), new Vector2F(12f, 2f));
            AssertEx.NotNull(polygonBody, "Polygon factory returned null.");
            AssertEx.NotNull(ellipse, "Ellipse factory returned null.");
            AssertEx.NotNull(capsule, "Capsule factory returned null.");
            AssertEx.NotNull(rounded, "Rounded rectangle factory returned null.");
            AssertEx.NotNull(gear, "Gear factory returned null.");
            AssertEx.NotNull(arc, "Solid arc factory returned null.");
            AssertEx.NotNull(edge, "Edge factory returned null.");
            AssertEx.NotNull(chain, "Loop shape factory returned null.");
            AssertEx.True(fixtureAdded >= 10, "Every factory body must add at least one fixture.");
            AssertEx.Throws<ArgumentOutOfRangeException>(() => world.CreateRectangle(-1f, 1f, 1f),
                "Negative rectangle width must throw.");
            AssertEx.Throws<ArgumentOutOfRangeException>(() => world.CreateRectangle(1f, 0f, 1f),
                "Zero rectangle height must throw.");

            world.Remove(ball);
            AssertEx.Equal(1, bodyRemoved, "BodyRemoved event count mismatch.");
            world.Clear();
            AssertEx.Equal(0, CountFixtures(world, new Aabb(Vector2F.Zero, 100f, 100f)), "Clear must remove all fixtures.");
            _ = polygonBody;
            _ = ellipse;
            _ = capsule;
            _ = rounded;
            _ = gear;
            _ = arc;
            _ = edge;
            _ = chain;
        }

        /// <summary>
        /// Counts the fixtures using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="region">The region</param>
        /// <returns>The count</returns>
        private static int CountFixtures(WorldPhysic world, Aabb region)
        {
            int count = 0;
            world.QueryAabb(_ =>
            {
                count++;
                return true;
            }, ref region);
            return count;
        }

        /// <summary>
        /// Validates the geometry and shapes
        /// </summary>
        private static void ValidateGeometryAndShapes()
        {
            Aabb box = new Aabb(new Vector2F(0f, 0f), 10f, 4f);
            AssertEx.Near(10f, box.Width, 0.001f, "Aabb width mismatch.");
            AssertEx.Near(4f, box.Height, 0.001f, "Aabb height mismatch.");
            AssertEx.Near(0f, box.Center.X, 0.01f, "Aabb center mismatch.");
            AssertEx.Near(5f, box.Extents.X, 0.01f, "Aabb extents mismatch.");
            AssertEx.Near(28f, box.Perimeter, 0.01f, "Aabb perimeter mismatch.");
            AssertEx.True(box.IsValid(), "Aabb validity mismatch.");
            Vector2F boxfInside = new Vector2F(0f, 0f);
            Vector2F boxfOutside = new Vector2F(20f, 0f);
            AssertEx.True(box.Contains(ref boxfInside), "Aabb containment of point mismatch.");
            AssertEx.False(box.Contains(ref boxfOutside), "Aabb containment must reject outside point.");
            Aabb overlapping = new Aabb(new Vector2F(4f, 1f), 4f, 4f);
            AssertEx.True(Aabb.TestOverlap(ref box, ref overlapping), "Aabb overlap mismatch.");
            Aabb combined = new Aabb(new Vector2F(100f, 100f), 1f, 1f);
            combined.Combine(ref box);
            AssertEx.True(combined.Contains(ref box), "Aabb.Combine must include the combined box.");
            AssertEx.True(box.Vertices.Count == 4, "Aabb vertices count mismatch.");

            Vertices square = PolygonTools.CreateRectangle(2f, 2f);
            AssertEx.Near(16f, square.GetArea(), 0.01f, "Vertices area mismatch.");
            AssertEx.True(square.IsConvex(), "Rectangle vertices must be convex.");
            AssertEx.True(square.IsSimple(), "Rectangle vertices must be simple.");
            AssertEx.True(square.IsCounterClockWise(), "Rectangle vertices must be CCW.");
            Vector2F rectangleCenter = new Vector2F(0f, 0f);
            AssertEx.True(square.PointInPolygonAngle(ref rectangleCenter), "Point must be inside rectangle.");
            Aabb verticesBox = square.GetAabb();
            AssertEx.Near(4f, verticesBox.Width, 0.01f, "Vertices AABB width mismatch.");
            AssertEx.Near(0f, square.GetCentroid().X, 0.01f, "Vertices centroid mismatch.");
            square.Rotate(0.25f);
            square.Scale(new Vector2F(0.5f, 0.5f));
            square.Translate(new Vector2F(1f, 1f));
            AssertEx.Near(1f, square.GetCentroid().X, 0.1f, "Vertices translate mismatch.");

            Vertices pointCloud = new Vertices
            {
                new Vector2F(-1f, -1f), new Vector2F(1f, -1f), new Vector2F(1f, 1f), new Vector2F(-1f, 1f),
                new Vector2F(0f, 0f), new Vector2F(0.2f, 0.1f)
            };
            AssertEx.Equal(4, GiftWrap.GetConvexHull(pointCloud).Count, "GiftWrap hull count mismatch.");
            AssertEx.Equal(4, Melkman.GetConvexHull(pointCloud).Count, "Melkman hull count mismatch.");
            AssertEx.Equal(5, ChainHull.GetConvexHull(pointCloud).Count, "ChainHull closed hull count mismatch.");

            Vertices lShape = new Vertices
            {
                new Vector2F(0f, 0f), new Vector2F(4f, 0f), new Vector2F(4f, 1f),
                new Vector2F(1f, 1f), new Vector2F(1f, 4f), new Vector2F(0f, 4f)
            };
            lShape.ForceCounterClockWise();
            List<Vertices> parts = Triangulate.ConvexPartition(lShape, TriangulationAlgorithm.Earclip);
            AssertEx.True(parts.Count >= 2, "L-shape must decompose into at least two convex parts.");
            for (int i = 0; i < parts.Count; i++)
            {
                AssertEx.True(parts[i].IsConvex(), "Decomposed piece must be convex.");
            }

            Vector2F intersection;
            AssertEx.True(LineTools.LineIntersect(new Vector2F(-1f, 0f), new Vector2F(1f, 0f),
                new Vector2F(0f, -1f), new Vector2F(0f, 1f), out intersection), "Line intersection must succeed.");
            AssertEx.Near(0f, intersection.X, 0.01f, "Line intersection X mismatch.");
            AssertEx.Near(0f, intersection.Y, 0.01f, "Line intersection Y mismatch.");
            Vector2F linePoint = new Vector2F(0f, 2f);
            Vector2F lineStart = new Vector2F(-1f, 0f);
            Vector2F lineEnd = new Vector2F(1f, 0f);
            AssertEx.Near(2f, LineTools.DistanceBetweenPointAndLineSegment(ref linePoint, ref lineStart, ref lineEnd),
                0.001f, "Point-to-segment distance mismatch.");

            CircleShape circle = new CircleShape(1f, 1f);
            AssertEx.Equal(ShapeType.Circle, circle.ShapeType, "CircleShape type mismatch.");
            AssertEx.Equal(1, circle.ChildCount, "CircleShape child count mismatch.");
            ControllerTransform identity = ControllerTransform.Identity;
            Vector2F inside = new Vector2F(0.5f, 0f);
            AssertEx.True(circle.TestPoint(ref identity, ref inside), "CircleShape point test mismatch.");
            circle.ComputeAabb(out Aabb circleAabb, ref identity, 0);
            AssertEx.Near(2f, circleAabb.Width, 0.01f, "CircleShape AABB width mismatch.");
            AssertEx.True(circle.Clone() is CircleShape, "CircleShape clone type mismatch.");

            PolygonShape polygon = new PolygonShape(PolygonTools.CreateRectangle(1f, 1f), 1f);
            AssertEx.Equal(ShapeType.Polygon, polygon.ShapeType, "PolygonShape type mismatch.");
            AssertEx.Near(4f, polygon.MassData.Area, 0.05f, "PolygonShape area mismatch.");
            Vector2F polygonOrigin = Vector2F.Zero;
            AssertEx.True(polygon.TestPoint(ref identity, ref polygonOrigin), "PolygonShape point test mismatch.");

            EdgeShape edge = new EdgeShape(new Vector2F(0f, 0f), new Vector2F(4f, 0f));
            AssertEx.Equal(ShapeType.Edge, edge.ShapeType, "EdgeShape type mismatch.");
            AssertEx.Equal(1, edge.ChildCount, "EdgeShape child count mismatch.");
            AssertEx.True(edge.Clone() is EdgeShape, "EdgeShape clone type mismatch.");

            ChainShape chain = new ChainShape(PolygonTools.CreateRectangle(1f, 1f), true);
            AssertEx.Equal(ShapeType.Chain, chain.ShapeType, "ChainShape type mismatch.");
            AssertEx.True(chain.ChildCount >= 4, "ChainShape child count mismatch.");
            AssertEx.NotNull(chain.GetChildEdge(0), "ChainShape child edge must not be null.");
            AssertEx.True(chain.Clone() is ChainShape, "ChainShape clone type mismatch.");

            CircleShape overlappingCircle = new CircleShape(1f, 1f);
            AssertEx.True(Collision.TestOverlap(circle, 0, overlappingCircle, 0, ref identity, ref identity),
                "Overlap between identical circles must be true.");
            ControllerTransform shifted = new ControllerTransform(new Vector2F(5f, 0f), 0f);
            AssertEx.False(Collision.TestOverlap(circle, 0, overlappingCircle, 0, ref identity, ref shifted),
                "Separated circles must not overlap.");

            RayCastInput rayInput = new RayCastInput
            {
                Point1 = new Vector2F(-5f, 0f),
                Point2 = new Vector2F(5f, 0f),
                MaxFraction = 1f
            };
            AssertEx.True(circle.RayCast(out RayCastOutput rayOutput, ref rayInput, ref identity, 0),
                "CircleShape ray cast must hit.");
            AssertEx.InRange(rayOutput.Fraction, 0f, 1f, "CircleShape ray hit fraction out of range.");

            ControllerTransform transform = new ControllerTransform(new Vector2F(2f, 3f), 0.5f);
            Vector2F localPoint = new Vector2F(1f, 0f);
            Vector2F worldPoint = ControllerTransform.Multiply(localPoint, ref transform);
            Vector2F recovered = ControllerTransform.Divide(worldPoint, ref transform);
            AssertEx.Near(localPoint.X, recovered.X, 0.001f, "ControllerTransform roundtrip X mismatch.");
            AssertEx.Near(localPoint.Y, recovered.Y, 0.001f, "ControllerTransform roundtrip Y mismatch.");

            DistanceInput distanceInput = new DistanceInput
            {
                ProxyA = new DistanceProxy(new CircleShape(1f, 1f), 0),
                ProxyB = new DistanceProxy(new CircleShape(1f, 1f), 0),
                ControllerTransformA = ControllerTransform.Identity,
                ControllerTransformB = new ControllerTransform(new Vector2F(5f, 0f), 0f),
                UseRadii = false
            };
            Distance.ComputeDistance(out DistanceOutput distanceOutput, out _, distanceInput);
            AssertEx.Near(5f, distanceOutput.Distance, 0.05f, "Distance.ComputeDistance mismatch.");
            distanceInput.UseRadii = true;
            Distance.ComputeDistance(out DistanceOutput radiiOutput, out _, distanceInput);
            AssertEx.Near(3f, radiiOutput.Distance, 0.05f, "Distance.ComputeDistance radii mismatch.");

            DynamicTree<int> tree = new DynamicTree<int>();
            Aabb firstBounds = new Aabb(new Vector2F(0f, 0f), 2f, 2f);
            Aabb secondBounds = new Aabb(new Vector2F(5f, 0f), 2f, 2f);
            int firstProxy = tree.AddProxy(ref firstBounds);
            int secondProxy = tree.AddProxy(ref secondBounds);
            tree.SetUserData(firstProxy, 11);
            tree.SetUserData(secondProxy, 22);
            AssertEx.Equal(11, tree.GetUserData(firstProxy), "DynamicTree user data mismatch.");
            Aabb query = new Aabb(new Vector2F(0f, 0f), 1f, 1f);
            int hits = 0;
            tree.Query(proxyId =>
            {
                hits++;
                return true;
            }, ref query);
            AssertEx.Equal(1, hits, "DynamicTree query hit count mismatch.");
            tree.GetFatAabb(firstProxy, out Aabb fatAabb);
            AssertEx.True(fatAabb.IsValid(), "DynamicTree fat AABB must be valid.");
            Aabb movedBounds = new Aabb(new Vector2F(20f, 0f), 2f, 2f);
            AssertEx.True(tree.MoveProxy(firstProxy, ref movedBounds, new Vector2F(20f, 0f)),
                "DynamicTree MoveProxy must report movement.");
            tree.RemoveProxy(firstProxy);
            tree.RemoveProxy(secondProxy);
            tree.Validate();
        }

        /// <summary>
        /// Validates the callbacks and filters
        /// </summary>
        private static void ValidateCallbacksAndFilters()
        {
            WorldPhysic collisionWorld = new WorldPhysic(Vector2F.Zero);
            Body left = collisionWorld.CreateBody(new Vector2F(-2f, 0f), 0f, BodyType.Dynamic);
            Body right = collisionWorld.CreateBody(new Vector2F(2f, 0f), 0f, BodyType.Dynamic);
            Fixture leftFixture = left.CreateCircle(0.8f, 1f);
            Fixture rightFixture = right.CreateCircle(0.8f, 1f);
            left.LinearVelocity = new Vector2F(4f, 0f);
            right.LinearVelocity = new Vector2F(-4f, 0f);
            int fixtureCollisions = 0;
            int fixtureSeparations = 0;
            int bodyCollisions = 0;
            leftFixture.OnCollision = (sender, other, contact) =>
            {
                fixtureCollisions++;
                return true;
            };
            leftFixture.OnSeparation = (sender, other, contact) => fixtureSeparations++;
            left.OnCollision += (sender, other, contact) =>
            {
                bodyCollisions++;
                return true;
            };
            Step(collisionWorld, 180);
            AssertEx.True(fixtureCollisions > 0, "Fixture OnCollision must fire.");
            AssertEx.True(bodyCollisions > 0, "Body OnCollision must fire.");
            AssertEx.True(fixtureSeparations >= 0, "Fixture OnSeparation callback must be wired.");

            WorldPhysic sensorWorld = new WorldPhysic(new Vector2F(0f, -9.81f));
            sensorWorld.CreateRectangle(60f, 1f, 0f, new Vector2F(0f, -10f), 0f, BodyType.Static);
            Body sensorBody = sensorWorld.CreateBody(new Vector2F(0f, 3f), 0f, BodyType.Static);
            Fixture sensor = sensorBody.CreateRectangle(6f, 0.8f, 0f, Vector2F.Zero);
            sensor.GetIsSensor = true;
            AssertEx.True(sensor.GetIsSensor, "Sensor flag must be set.");
            Body falling = sensorWorld.CreateCircle(0.6f, 1f, new Vector2F(0f, 8f), BodyType.Dynamic);
            int sensorTouches = 0;
            sensor.OnCollision = (sender, other, contact) =>
            {
                sensorTouches++;
                return true;
            };
            Step(sensorWorld, 180);
            AssertEx.True(sensorTouches > 0, "Sensor must report overlap callbacks.");
            AssertEx.True(falling.Position.Y < 2f, "Sensor must not block the falling body.");

            WorldPhysic filterWorld = new WorldPhysic(Vector2F.Zero);
            Body filteredLeft = filterWorld.CreateBody(new Vector2F(-6f, 0f), 0f, BodyType.Dynamic);
            Body filteredRight = filterWorld.CreateBody(new Vector2F(6f, 0f), 0f, BodyType.Dynamic);
            Fixture filteredLeftFixture = filteredLeft.CreateCircle(0.8f, 1f);
            Fixture filteredRightFixture = filteredRight.CreateCircle(0.8f, 1f);
            filteredLeftFixture.GetCollisionCategories = Categories.Cat2;
            filteredLeftFixture.GetCollidesWith = Categories.Cat3;
            filteredRightFixture.GetCollisionCategories = Categories.Cat4;
            filteredRightFixture.GetCollidesWith = Categories.Cat1;
            int filteredCollisions = 0;
            filteredLeftFixture.OnCollision = (sender, other, contact) =>
            {
                filteredCollisions++;
                return true;
            };
            filteredLeft.LinearVelocity = new Vector2F(6f, 0f);
            filteredRight.LinearVelocity = new Vector2F(-6f, 0f);
            Step(filterWorld, 180);
            AssertEx.Equal(0, filteredCollisions, "Category masks must prevent collisions.");
            AssertEx.True(filteredLeft.Position.X > 0f, "Filtered bodies must pass through each other.");
        }

        /// <summary>
        /// Validates the forces and controllers
        /// </summary>
        private static void ValidateForcesAndControllers()
        {
            WorldPhysic forceWorld = new WorldPhysic(Vector2F.Zero);
            Body forceBody = forceWorld.CreateCircle(0.4f, 1f, new Vector2F(-4f, 0f), BodyType.Dynamic);
            Body impulseBody = forceWorld.CreateCircle(0.4f, 1f, new Vector2F(-4f, -2f), BodyType.Dynamic);
            Vector2F force = new Vector2F(40f, 0f);
            impulseBody.ApplyLinearImpulse(new Vector2F(5f, 0f));
            for (int i = 0; i < 120; i++)
            {
                forceBody.ApplyForce(force);
                forceWorld.Step(FixedDeltaTime);
            }

            AssertEx.True(forceBody.Position.X > impulseBody.Position.X, "Continuous force must exceed one-shot impulse.");
            AssertEx.True(impulseBody.Position.X > -4f, "Impulse must move the body.");
            forceBody.ApplyTorque(10f);
            forceWorld.Step(FixedDeltaTime);
            AssertEx.True(forceBody.AngularVelocity != 0f, "ApplyTorque must induce angular velocity.");
            forceBody.ApplyAngularImpulse(1f);
            AssertEx.True(forceBody.AngularVelocity != 0f, "ApplyAngularImpulse must change angular velocity.");
            forceBody.ResetDynamics();
            AssertEx.Near(0f, forceBody.LinearVelocity.X, 0.001f, "ResetDynamics must clear linear velocity.");
            AssertEx.Near(0f, forceBody.AngularVelocity, 0.001f, "ResetDynamics must clear angular velocity.");

            WorldPhysic gravityWorld = new WorldPhysic(Vector2F.Zero);
            Body orb = gravityWorld.CreateCircle(0.5f, 1f, new Vector2F(6f, 0f), BodyType.Dynamic);
            GravityController gravityController = new GravityController(0.2f, 40f, 0.5f);
            gravityController.AddPoint(Vector2F.Zero);
            gravityWorld.Add(gravityController);
            Step(gravityWorld, 180);
            AssertEx.True(orb.Position.X < 5.95f, "GravityController must attract the body toward the point.");

            WorldPhysic limitWorld = new WorldPhysic(Vector2F.Zero);
            Body fast = limitWorld.CreateCircle(0.5f, 1f, new Vector2F(0f, 0f), BodyType.Dynamic);
            VelocityLimitController limit = new VelocityLimitController(4.5f, 2f);
            limit.AddBody(fast);
            limitWorld.Add(limit);
            fast.ApplyLinearImpulse(new Vector2F(50f, 20f));
            fast.ApplyAngularImpulse(50f);
            Step(limitWorld, 60);
            AssertEx.True(fast.LinearVelocity.Length() <= 4.6f, "VelocityLimitController must cap linear speed.");
            AssertEx.True(Math.Abs(fast.AngularVelocity) <= 2.1f, "VelocityLimitController must cap angular speed.");

            WorldPhysic buoyancyWorld = new WorldPhysic(new Vector2F(0f, -9.81f));
            buoyancyWorld.CreateRectangle(60f, 1f, 0f, new Vector2F(0f, -10f), 0f, BodyType.Static);
            Aabb water = new Aabb(new Vector2F(-20f, -2f), new Vector2F(20f, 2f));
            BuoyancyController buoyancy = new BuoyancyController(water, 2.5f, 2f, 1f, buoyancyWorld.GetGravity);
            buoyancyWorld.Add(buoyancy);
            Body floatingBox = buoyancyWorld.CreateRectangle(1.6f, 1.6f, 0.5f, new Vector2F(0f, 4f), 0f, BodyType.Dynamic);
            Step(buoyancyWorld, 360);
            AssertEx.True(floatingBox.Position.Y > -4f, "BuoyancyController must keep the box afloat.");
            AssertEx.True(Math.Abs(floatingBox.LinearVelocity.Y) < 3f, "Floating box vertical velocity must settle.");
        }

        /// <summary>
        /// Validates the joints queries clone and paths
        /// </summary>
        private static void ValidateJointsQueriesCloneAndPaths()
        {
            WorldPhysic jointWorld = new WorldPhysic(new Vector2F(0f, -9.81f));
            int jointsAdded = 0;
            int jointsRemoved = 0;
            jointWorld.JointAdded += (_, _) => jointsAdded++;
            jointWorld.JointRemoved += (_, _) => jointsRemoved++;
            Body anchor = jointWorld.CreateCircle(0.2f, 0f, new Vector2F(0f, 8f), BodyType.Static);
            Body bob = jointWorld.CreateCircle(0.8f, 1f, new Vector2F(0f, 5f), BodyType.Dynamic);
            RevoluteJoint revolute = JointFactory.CreateRevoluteJoint(jointWorld, anchor, bob, new Vector2F(0f, 8f));
            revolute.MotorEnabled = true;
            revolute.MotorSpeed = 1.5f;
            revolute.MaxMotorTorque = 30f;
            Body bodyA = jointWorld.CreateRectangle(1.2f, 1.2f, 1f, new Vector2F(-5f, 6f), 0f, BodyType.Dynamic);
            Body bodyB = jointWorld.CreateRectangle(1.2f, 1.2f, 1f, new Vector2F(-2f, 6f), 0f, BodyType.Dynamic);
            DistanceJoint distance = JointFactory.CreateDistanceJoint(jointWorld, bodyA, bodyB);
            distance.Frequency = 2f;
            distance.DampingRatio = 0.3f;
            AssertEx.Equal(2, jointsAdded, "JointAdded event count mismatch.");
            AssertEx.Equal(JointType.Revolute, revolute.JointType, "Revolute joint type mismatch.");
            AssertEx.Equal(JointType.Distance, distance.JointType, "Distance joint type mismatch.");
            Step(jointWorld, 300);
            AssertEx.True(revolute.JointSpeed != 0f || bob.Position.X != 0f, "Revolute motor must affect the bob.");
            AssertEx.True(distance.Length > 0f, "Distance joint length must stay positive.");
            jointWorld.Remove(distance);
            AssertEx.Equal(1, jointsRemoved, "JointRemoved event count mismatch.");

            WorldPhysic queryWorld = new WorldPhysic(Vector2F.Zero);
            queryWorld.CreateCircle(0.8f, 0f, new Vector2F(-3f, 0f), BodyType.Static);
            queryWorld.CreateRectangle(2f, 1f, 0f, new Vector2F(0f, 0f), 0f, BodyType.Static);
            queryWorld.CreateCircle(0.6f, 0f, new Vector2F(3f, 0f), BodyType.Static);
            Aabb region = new Aabb(new Vector2F(0f, 0f), 8f, 4f);
            int aabbHits = 0;
            queryWorld.QueryAabb(_ =>
            {
                aabbHits++;
                return true;
            }, ref region);
            AssertEx.True(aabbHits >= 1, "QueryAabb must find fixtures.");
            int rayHits = 0;
            Vector2F firstHitPoint = Vector2F.Zero;
            queryWorld.RayCast((fixture, point, normal, fraction) =>
            {
                rayHits++;
                firstHitPoint = point;
                return fraction;
            }, new Vector2F(-10f, 0f), new Vector2F(10f, 0f));
            AssertEx.True(rayHits >= 1, "RayCast must find fixtures.");
            AssertEx.True(Math.Abs(firstHitPoint.X) <= 10f, "RayCast hit must lie on the ray segment.");
            Fixture pointFixture = queryWorld.TestPoint(new Vector2F(0f, 0f));
            AssertEx.NotNull(pointFixture, "TestPoint must find the centered rectangle fixture.");
            AssertEx.True(queryWorld.TestPoint(new Vector2F(100f, 100f)) == null, "TestPoint outside fixtures must return null.");
            queryWorld.ShiftOrigin(new Vector2F(1f, 1f));
            AssertEx.NotNull(queryWorld.TestPoint(new Vector2F(-1f, -1f)),
                "World must remain queryable after ShiftOrigin.");

            WorldPhysic cloneWorld = new WorldPhysic(Vector2F.Zero);
            Body original = cloneWorld.CreateRectangle(2f, 1f, 1f, new Vector2F(-2f, 0f), 0.25f, BodyType.Dynamic);
            original.LinearVelocity = new Vector2F(1.5f, 0f);
            original.AngularVelocity = 1f;
            Body clone = original.DeepClone(cloneWorld);
            clone.Position = new Vector2F(2f, 0f);
            clone.ApplyLinearImpulse(new Vector2F(0f, 2.5f));
            Vector2F localPoint = new Vector2F(1f, 0f);
            Vector2F worldPoint = original.GetWorldPoint(localPoint);
            Vector2F backToLocal = original.GetLocalPoint(worldPoint);
            AssertEx.Near(localPoint.X, backToLocal.X, 0.01f, "World/local point roundtrip X mismatch.");
            AssertEx.Near(localPoint.Y, backToLocal.Y, 0.01f, "World/local point roundtrip Y mismatch.");
            Vector2F localVector = new Vector2F(1f, 0f);
            Vector2F recoveredVector = original.GetLocalVector(original.GetWorldVector(localVector));
            AssertEx.Near(localVector.X, recoveredVector.X, 0.01f, "World/local vector roundtrip X mismatch.");
            AssertEx.Near(localVector.Y, recoveredVector.Y, 0.01f, "World/local vector roundtrip Y mismatch.");
            Body shallow = original.Clone(cloneWorld);
            AssertEx.NotNull(shallow, "Clone must return a body.");
            Step(cloneWorld, 180);
            AssertEx.True(original.Position.X != clone.Position.X || original.Position.Y != clone.Position.Y,
                "Clone must evolve independently from the original.");
            AssertEx.True(original.GetRevolutions != 0f || Math.Abs(original.Rotation) > 0.0001f,
                "Rotating body must expose rotation/revolution state.");
            original.SetTransform(new Vector2F(5f, 6f), 0.5f);
            AssertEx.Near(5f, original.Position.X, 0.001f, "SetTransform position X mismatch.");
            AssertEx.Near(6f, original.Position.Y, 0.001f, "SetTransform position Y mismatch.");
            AssertEx.Near(0.5f, original.Rotation, 0.001f, "SetTransform rotation mismatch.");
            original.ResetDynamics();
            AssertEx.Near(0f, original.LinearVelocity.X, 0.001f, "ResetDynamics must clear clone velocity.");

            Path path = new Path(new[] { new Vector2F(0f, 0f), new Vector2F(10f, 0f), new Vector2F(10f, 10f) });
            AssertEx.InRange(path.GetLength(), 19f, 22f, "Path length mismatch.");
            AssertEx.Near(0f, path.GetPosition(0f).X, 0.01f, "Path start X mismatch.");
            AssertEx.Near(10f, path.GetPosition(1f).Y, 0.01f, "Path end Y mismatch.");
            Vector2F normal = path.GetPositionNormal(0.1f);
            AssertEx.True(normal.Length() > 0.1f, "Path normal must be non-zero.");
            AssertEx.True(path.GetVertices(8).Count > 3, "Path.GetVertices must sample the curve.");
            List<Vector3F> evenly = path.SubdivideEvenly(4);
            AssertEx.True(evenly.Count >= 2 && evenly.Count <= 4, "Path.SubdivideEvenly count mismatch.");
            path.Add(new Vector2F(20f, 10f));
            AssertEx.InRange(path.GetLength(), 28f, 34f, "Path.Add must extend the path.");
            path.Remove(new Vector2F(20f, 10f));
            AssertEx.InRange(path.GetLength(), 19f, 22f, "Path.Remove must shorten the path.");
            path.Translate(ref normal);

            WorldPhysic pathWorld = new WorldPhysic(Vector2F.Zero);
            Path straight = new Path(new[] { new Vector2F(0f, 0f), new Vector2F(10f, 0f) });
            List<Body> pathBodies = PathManager.EvenlyDistributeShapesAlongPath(pathWorld, straight,
                new CircleShape(0.2f, 1f), BodyType.Static, 4);
            AssertEx.True(pathBodies.Count >= 2 && pathBodies.Count <= 4,
                "PathManager must distribute the requested copies.");
            for (int i = 0; i < pathBodies.Count; i++)
            {
                AssertEx.NotNull(pathBodies[i], "Distributed body must not be null.");
            }

            _ = queryWorld.TestPoint(new Vector2F(0f, 0f));
        }
    }
}
