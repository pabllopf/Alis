using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Physic.Collisions.Shapes;
using Alis.Core.Physic.Common;
using Alis.Core.Physic.Dynamics;
using Alis.Core.Physic.Dynamics.Joints;
using Xunit;

namespace Alis.Core.Physic.Test.Common
{
    /// <summary>
    ///     Coverage for PathManager span-based distribution and joint attachment overloads.
    /// </summary>
    public class PathManagerSpanCoverageTests
    {
        /// <summary>Verifies the enumerable-shape span overload fills bounded destinations and tags bodies.</summary>
        [Fact]
        public void EvenlyDistributeShapes_EnumerableShapes_Span_WritesBoundedBodies()
        {
            WorldPhysic world = new WorldPhysic(new Vector2F(0f, -10f));
            Path path = new Path(new[] { new Vector2F(0f, 0f), new Vector2F(10f, 0f) });
            List<Shape> shapes = new List<Shape> { new CircleShape(1f, 1f), new CircleShape(0.5f, 0.5f) };
            object tag = new object();
            Body[] destination = new Body[1];

            int created = PathManager.EvenlyDistributeShapesAlongPath(
                world, path, shapes, BodyType.Dynamic, 4, destination, tag);

            Assert.True(created > 0);
            Assert.NotNull(destination[0]);
            Assert.Equal(tag, destination[0].Tag);
            Assert.Equal(2, destination[0].FixtureList.Count);
            Assert.Equal(BodyType.Dynamic, destination[0].GetBodyType);
        }

        /// <summary>Verifies the single-shape span overload creates fixtures and respects an oversized destination.</summary>
        [Fact]
        public void EvenlyDistributeShapes_SingleShape_Span_ReturnsCountAndFillsDestination()
        {
            WorldPhysic world = new WorldPhysic(new Vector2F(0f, -10f));
            Path path = new Path(new[] { new Vector2F(0f, 0f), new Vector2F(10f, 0f) });
            Shape shape = new CircleShape(1f, 1f);
            Body[] destination = new Body[8];

            int created = PathManager.EvenlyDistributeShapesAlongPath(
                world, path, shape, BodyType.Static, 3, destination, "shared");

            Assert.InRange(created, 1, destination.Length);
            for (int i = 0; i < created; i++)
            {
                Assert.NotNull(destination[i]);
                Assert.Equal("shared", destination[i].Tag);
                Assert.Equal(BodyType.Static, destination[i].GetBodyType);
                Assert.Equal(1, destination[i].FixtureList.Count);
            }
        }

        /// <summary>Verifies revolute joint span overload connects pairs and optionally closes the loop.</summary>
        [Fact]
        public void AttachBodiesWithRevoluteJoint_ReadOnlySpan_WritesJointsAndClosesLoop()
        {
            WorldPhysic world = new WorldPhysic(new Vector2F(0f, -10f));
            Body[] bodies = new Body[3];
            for (int i = 0; i < bodies.Length; i++)
            {
                bodies[i] = world.CreateBody();
                bodies[i].Position = new Vector2F(i * 2f, 0f);
            }

            RevoluteJoint[] openDestination = new RevoluteJoint[2];
            int openCount = PathManager.AttachBodiesWithRevoluteJoint(
                world, bodies, new Vector2F(0f, 0f), new Vector2F(0f, 0f), false, true, openDestination);
            Assert.Equal(2, openCount);
            Assert.NotNull(openDestination[0]);
            Assert.NotNull(openDestination[1]);
            Assert.True(openDestination[0].CollideConnected);
            Assert.True(openDestination[1].CollideConnected);

            RevoluteJoint[] closedDestination = new RevoluteJoint[2];
            int closedCount = PathManager.AttachBodiesWithRevoluteJoint(
                world, bodies, new Vector2F(0f, 0f), new Vector2F(0f, 0f), true, false, closedDestination);
            Assert.Equal(3, closedCount);
            Assert.NotNull(closedDestination[0]);
            Assert.NotNull(closedDestination[1]);
            Assert.False(closedDestination[0].CollideConnected);
        }

        /// <summary>Verifies an empty body span produces no joints and leaves the destination untouched.</summary>
        [Fact]
        public void AttachBodiesWithRevoluteJoint_EmptySpan_ReturnsZero()
        {
            WorldPhysic world = new WorldPhysic(new Vector2F(0f, -10f));
            RevoluteJoint[] destination = new RevoluteJoint[1];
            int count = PathManager.AttachBodiesWithRevoluteJoint(
                world, ReadOnlySpan<Body>.Empty, new Vector2F(0f, 0f), new Vector2F(0f, 0f), false, false, destination);
            Assert.Equal(0, count);
            Assert.Null(destination[0]);
        }
    }
}
