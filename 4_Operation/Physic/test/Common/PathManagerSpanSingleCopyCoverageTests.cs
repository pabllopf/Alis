using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Physic.Collisions.Shapes;
using Alis.Core.Physic.Common;
using Alis.Core.Physic.Dynamics;
using Xunit;

namespace Alis.Core.Physic.Test.Common
{
    /// <summary>
    ///     Covers the single-copy capacity boundary in both span distribution overloads of <see cref="PathManager" />.
    /// </summary>
    public class PathManagerSpanSingleCopyCoverageTests
    {
        /// <summary>
        ///     Verifies single-copy requests produce no bodies and leave destination slots untouched.
        /// </summary>
        [Fact]
        public void EvenlyDistributeShapes_SingleCopySpanOverloads_ReturnZeroAndLeaveDestinationEmpty()
        {
            WorldPhysic world = new WorldPhysic(new Vector2F(0f, -10f));
            Path path = new Path(new[] { new Vector2F(0f, 0f), new Vector2F(10f, 0f) });
            Body[] enumerableDestination = new Body[2];
            Body[] shapeDestination = new Body[2];

            int enumerableCount = PathManager.EvenlyDistributeShapesAlongPath(
                world, path, new List<Shape> { new CircleShape(1f, 1f) }, BodyType.Dynamic, 1,
                enumerableDestination, null);
            int shapeCount = PathManager.EvenlyDistributeShapesAlongPath(
                world, path, new CircleShape(1f, 1f), BodyType.Static, 1, shapeDestination, null);

            Assert.Equal(0, enumerableCount);
            Assert.Equal(0, shapeCount);
            Assert.Null(enumerableDestination[0]);
            Assert.Null(enumerableDestination[1]);
            Assert.Null(shapeDestination[0]);
            Assert.Null(shapeDestination[1]);
        }
    }
}
