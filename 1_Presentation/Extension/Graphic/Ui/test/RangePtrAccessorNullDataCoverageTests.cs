using System;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>
    ///     Covers the null backing-pointer guard of <see cref="RangePtrAccessor{T}" />.
    /// </summary>
    public class RangePtrAccessorNullDataCoverageTests
    {
        /// <summary>
        ///     Verifies reading index zero from a null pointer reports the Data argument name.
        /// </summary>
        [Fact]
        public void Indexer_WithNullData_ThrowsArgumentNullException()
        {
            RangePtrAccessor<int> accessor = new RangePtrAccessor<int>(IntPtr.Zero, 1);

            ArgumentNullException exception =
                Assert.Throws<ArgumentNullException>(() => accessor[0]);

            Assert.Equal("Data", exception.ParamName);
        }
    }
}
