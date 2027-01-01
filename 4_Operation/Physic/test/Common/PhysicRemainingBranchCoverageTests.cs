using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Physic.Collisions;
using Alis.Core.Physic.Collisions.Shapes;
using Alis.Core.Physic.Common;
using Alis.Core.Physic.Dynamics;
using Xunit;

namespace Alis.Core.Physic.Test.Common
{
    /// <summary>
    ///     Covers remaining distribution and collision branches.
    /// </summary>
    public class PhysicRemainingBranchCoverageTests
    {
        /// <summary>
        ///     Verifies distribution with a single or non-positive copy count uses an empty temporary buffer.
        /// </summary>
        [Fact]
        public void EvenlyDistributeShapes_WithNonPositiveOrSingleCopies_UsesEmptyCapacity()
        {
            WorldPhysic world = new WorldPhysic(new Vector2F(0f, -10f));
            Path path = new Path(new[] { new Vector2F(0f, 0f), new Vector2F(10f, 0f) });
            List<Shape> shapes = new List<Shape> { new CircleShape(1f, 1f) };
            Shape shape = new CircleShape(1f, 1f);
            Body[] destination = new Body[2];
            Span<Body> destinationSpan = destination;

            int none = PathManager.EvenlyDistributeShapesAlongPath(world, path, shapes, BodyType.Dynamic, 0, destinationSpan);
            int single = PathManager.EvenlyDistributeShapesAlongPath(world, path, shape, BodyType.Dynamic, 1, destinationSpan);
            int zeroSingle = PathManager.EvenlyDistributeShapesAlongPath(world, path, shape, BodyType.Dynamic, 0, destinationSpan);

            Assert.Equal(0, none);
            Assert.Equal(0, single);
            Assert.Equal(0, zeroSingle);
        }

        /// <summary>
        ///     Verifies polygon-circle collision accepts a near edge contact when separation is within
        ///     the combined radius.
        /// </summary>
        [Fact]
        public void CollidePolygonAndCircle_NearTopEdgeCreatesContact()
        {
            PolygonShape polygon = new PolygonShape(PolygonTools.CreateRectangle(2.0f, 2.0f), 1.0f);
            CircleShape circle = new CircleShape(0.2f, 1.0f);
            ControllerTransform polygonTransform = ControllerTransform.Identity;
            ControllerTransform circleTransform = new ControllerTransform(new Vector2F(0.0f, 2.1f), 0.0f);
            Manifold manifold = new Manifold();

            Collision.CollidePolygonAndCircle(ref manifold, polygon, ref polygonTransform, circle, ref circleTransform);

            Assert.Equal(1, manifold.PointCount);
        }
    }
}
