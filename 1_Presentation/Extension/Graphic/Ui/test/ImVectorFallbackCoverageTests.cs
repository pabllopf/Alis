using System;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>
    ///     Covers the null-data guard and address arithmetic of <see cref="ImVector" />.
    /// </summary>
    public class ImVectorFallbackCoverageTests
    {
        /// <summary>
        ///     Verifies reading through a null backing pointer reports the Data argument name.
        /// </summary>
        [Fact]
        public void Ref_WithNullData_ThrowsArgumentNullException()
        {
            ImVector vector = new ImVector(1, 1, IntPtr.Zero);

            ArgumentNullException exception =
                Assert.Throws<ArgumentNullException>(() => vector.Ref<int>(0));

            Assert.Equal("Data", exception.ParamName);
        }

        /// <summary>
        ///     Verifies address arithmetic remains available without dereferencing memory.
        /// </summary>
        [Fact]
        public void Address_WithZeroData_ReturnsScaledOffset()
        {
            ImVector vector = new ImVector(2, 2, IntPtr.Zero);

            Assert.Equal(IntPtr.Zero, vector.Address<int>(0));
            Assert.Equal(new IntPtr(sizeof(int) * 2), vector.Address<int>(2));
        }
    }
}
