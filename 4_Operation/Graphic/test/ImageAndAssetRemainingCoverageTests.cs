using System;
using System.Reflection;
using Alis.Core.Graphic;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     Covers guard branches of the private BMP row-flip helper in <see cref="Image" />.
    /// </summary>
    public class ImageAndAssetRemainingCoverageTests
    {
        /// <summary>
        ///     Verifies row flipping ignores null buffers, non-positive widths, single-row images and
        ///     buffers that are too small, while swapping valid multi-row data.
        /// </summary>
        [Fact]
        public void FlipRowsVertical_GuardConditionsAndValidSwap_BehaveAsExpected()
        {
            MethodInfo flip = typeof(Image).GetMethod("FlipRowsVertical",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(flip);

            Assert.Null(Record.Exception(() => flip.Invoke(null, new object[] { null, 2, 2 })));

            byte[] zeroWidth = new byte[16];
            flip.Invoke(null, new object[] { zeroWidth, 0, 2 });
            Assert.All(zeroWidth, value => Assert.Equal(0, value));

            byte[] singleRow = { 1, 2, 3, 4 };
            flip.Invoke(null, new object[] { singleRow, 1, 1 });
            Assert.Equal(new byte[] { 1, 2, 3, 4 }, singleRow);

            byte[] shortBuffer = { 1, 2 };
            flip.Invoke(null, new object[] { shortBuffer, 1, 2 });
            Assert.Equal(new byte[] { 1, 2 }, shortBuffer);

            byte[] rows = { 1, 2, 3, 4, 5, 6, 7, 8 };
            flip.Invoke(null, new object[] { rows, 1, 2 });
            Assert.Equal(new byte[] { 5, 6, 7, 8, 1, 2, 3, 4 }, rows);
        }
    }
}
