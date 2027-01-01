using System;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.Core.Aspect.Math.Test.Vector
{
    /// <summary>
    ///     Covers trailing-slot and exact-end boundaries in <see cref="Vector2F.CopyTo(float[], int)" />.
    /// </summary>
    public class Vector2FCopyToBoundaryCoverageTests
    {
        /// <summary>
        ///     Verifies an exact-end index is out of range while a trailing slot lacks space for both components.
        /// </summary>
        [Fact]
        public void CopyToArray_AtEndAndTrailingSlot_ThrowExpectedExceptions()
        {
            Vector2F vector = new Vector2F(1f, 2f);

            Assert.Throws<ArgumentOutOfRangeException>(() => vector.CopyTo(new float[2], 2));
            Assert.Throws<ArgumentException>(() => vector.CopyTo(new float[3], 2));
        }
    }
}
