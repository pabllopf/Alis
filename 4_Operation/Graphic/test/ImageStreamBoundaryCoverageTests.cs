using System;
using System.IO;
using Alis.Core.Graphic;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     Covers stream input validation and truncated BMP header boundaries in <see cref="Image" />.
    /// </summary>
    public class ImageStreamBoundaryCoverageTests
    {
        /// <summary>
        ///     Verifies a null stream is rejected before any BMP parsing occurs.
        /// </summary>
        [Fact]
        public void LoadFromStream_NullStream_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => Image.LoadFromStream(null));
        }

        /// <summary>
        ///     Verifies a truncated BMP header with valid magic bytes fails with EndOfStreamException.
        /// </summary>
        [Fact]
        public void LoadFromStream_TruncatedHeaderAfterMagic_ThrowsEndOfStreamException()
        {
            using MemoryStream stream = new MemoryStream(new[] { (byte) 'B', (byte) 'M' });

            Assert.Throws<EndOfStreamException>(() => Image.LoadFromStream(stream));
        }
    }
}
