using System;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.Core.Aspect.Math.Test.Vector
{
    /// <summary>
    ///     Covers the negative-index span boundary branch of <see cref="Vector2F" />.
    /// </summary>
    public class Vector2FSpanBoundaryRemediationTests
    {
        /// <summary>
        ///     Verifies copying to a span with a negative index throws an out-of-range exception.
        /// </summary>
        [Fact]
        public void CopyTo_Span_WithNegativeIndex_ThrowsArgumentOutOfRangeException()
        {
            Vector2F vector = new Vector2F(1f, 2f);

            Assert.Throws<ArgumentOutOfRangeException>(() => vector.CopyTo(new float[4].AsSpan(), -1));
        }
    }
}
