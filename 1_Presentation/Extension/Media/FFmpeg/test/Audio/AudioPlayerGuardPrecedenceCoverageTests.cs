using System;
using Alis.Extension.Media.FFmpeg.Audio;
using Xunit;

namespace Alis.Extension.Media.FFmpeg.Test.Audio
{
    /// <summary>
    ///     Covers guard precedence for invalid state combinations in <see cref="AudioPlayer" />.
    /// </summary>
    public class AudioPlayerGuardPrecedenceCoverageTests
    {
        /// <summary>
        ///     Exposes the write-state setter of <see cref="AudioPlayer" /> for state setup without reflection.
        /// </summary>
        private sealed class StatefulPlayer : AudioPlayer
        {
            /// <summary>
            ///     Initializes a new instance of the <see cref="StatefulPlayer" /> class.
            /// </summary>
            /// <param name="input">Input filename.</param>
            public StatefulPlayer(string input) : base(input)
            {
            }

            /// <summary>
            ///     Sets whether the player is opened for writing.
            /// </summary>
            /// <param name="value">State value.</param>
            public void SetOpenedForWriting(bool value) => OpenedForWriting = value;
        }

        /// <summary>
        ///     Verifies Play reports the opened-for-writing guard before the missing-filename guard.
        /// </summary>
        [Fact]
        public void Play_WhenOpenedForWritingAndFilenameMissing_ThrowsOpenedMessageFirst()
        {
            using StatefulPlayer player = new StatefulPlayer(null);
            player.SetOpenedForWriting(true);

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => player.Play());

            Assert.Contains("already opened for writing", exception.Message);
        }

        /// <summary>
        ///     Verifies OpenWrite reports the bit-depth guard before the opened-for-writing guard.
        /// </summary>
        [Fact]
        public void OpenWrite_WhenInvalidBitDepthAndAlreadyOpened_ThrowsBitDepthMessageFirst()
        {
            using StatefulPlayer player = new StatefulPlayer("input.wav");
            player.SetOpenedForWriting(true);

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => player.OpenWrite(44100, 2, 8));

            Assert.Contains("Acceptable bit depths", exception.Message);
        }
    }
}
