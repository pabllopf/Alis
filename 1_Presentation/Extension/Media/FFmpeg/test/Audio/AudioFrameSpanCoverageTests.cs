using System.IO;
using Alis.Extension.Media.FFmpeg.Audio;
using Xunit;

namespace Alis.Extension.Media.FFmpeg.Test.Audio
{
    /// <summary>
    ///     Covers the destination-span overload of <see cref="AudioFrame.GetSample" />.
    /// </summary>
    public class AudioFrameSpanCoverageTests
    {
        /// <summary>
        ///     Verifies sample bytes are copied into the supplied destination span for interleaved
        ///     16-bit audio and multi-byte 24-bit samples.
        /// </summary>
        [Fact]
        public void GetSample_WithDestinationSpan_CopiesRequestedSampleBytes()
        {
            byte[] sixteenBit = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 };
            AudioFrame stereo = new AudioFrame(2, 4, 16);
            Assert.True(stereo.Load(new MemoryStream(sixteenBit)));
            byte[] destination = new byte[2];

            stereo.GetSample(1, 0, destination);

            Assert.Equal(new byte[] { 4, 5 }, destination);

            byte[] twentyFourBit = { 1, 2, 3, 4, 5, 6, 7, 8, 9 };
            AudioFrame mono24 = new AudioFrame(1, 3, 24);
            Assert.True(mono24.Load(new MemoryStream(twentyFourBit)));
            byte[] sample24 = new byte[3];

            mono24.GetSample(2, 0, sample24);

            Assert.Equal(new byte[] { 7, 8, 9 }, sample24);
        }
    }
}
