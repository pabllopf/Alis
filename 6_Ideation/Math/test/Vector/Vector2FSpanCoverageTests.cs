using System;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.Core.Aspect.Math.Test.Vector
{
    /// <summary>
    ///     Covers span boundary validation of <see cref="Vector2F" />.
    /// </summary>
    public class Vector2FSpanCoverageTests
    {
        /// <summary>
        ///     Verifies copying to a span at an index equal to or beyond its length throws
        ///     <see cref="ArgumentOutOfRangeException" />.
        /// </summary>
        [Fact]
        public void CopyTo_Span_WhenIndexIsOutOfBounds_ThrowsArgumentOutOfRangeException()
        {
            Vector2F vector = new Vector2F(1f, 2f);

            Assert.Throws<ArgumentOutOfRangeException>(() => vector.CopyTo(Span<float>.Empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => vector.CopyTo(new float[2], 2));
        }
    }
}
