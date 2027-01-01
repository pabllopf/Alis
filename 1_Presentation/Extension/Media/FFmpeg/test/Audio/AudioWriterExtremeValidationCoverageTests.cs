using System;
using System.IO;
using Alis.Extension.Media.FFmpeg.Audio;
using Xunit;

namespace Alis.Extension.Media.FFmpeg.Test.Audio
{
    /// <summary>
    ///     Covers extreme invalid constructor boundaries for <see cref="AudioWriter" />.
    /// </summary>
    public class AudioWriterExtremeValidationCoverageTests
    {
        /// <summary>
        ///     Verifies minimum integer channels, sample rate and bit depth values are rejected by both constructors.
        /// </summary>
        [Fact]
        public void Constructors_WithExtremeInvalidValues_ThrowExpectedExceptions()
        {
            Assert.Throws<InvalidDataException>(() =>
                new AudioWriter("output.mp3", int.MinValue, 44100));
            Assert.Throws<InvalidDataException>(() =>
                new AudioWriter("output.mp3", 2, int.MinValue));
            Assert.Throws<InvalidOperationException>(() =>
                new AudioWriter("output.mp3", 2, 44100, int.MinValue));
            Assert.Throws<InvalidDataException>(() =>
                new AudioWriter(new MemoryStream(), int.MinValue, 44100));
            Assert.Throws<InvalidDataException>(() =>
                new AudioWriter(new MemoryStream(), 2, int.MinValue));
            Assert.Throws<InvalidOperationException>(() =>
                new AudioWriter(new MemoryStream(), 2, 44100, int.MinValue));
        }
    }
}
