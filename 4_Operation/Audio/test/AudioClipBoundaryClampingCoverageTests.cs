using System;
using Xunit;

namespace Alis.Core.Audio.Test
{
    /// <summary>
    ///     Covers whitespace validation and negative-input clamping in <see cref="AudioClip" />.
    /// </summary>
    public class AudioClipBoundaryClampingCoverageTests
    {
        /// <summary>
        ///     Verifies whitespace identifiers and resources are rejected with the corresponding parameter name.
        /// </summary>
        [Fact]
        public void Constructor_WithWhitespaceIdentity_ThrowsForMatchingParameter()
        {
            ArgumentException idException = Assert.Throws<ArgumentException>(() => new AudioClip("   ", "a.wav"));
            ArgumentException resourceException = Assert.Throws<ArgumentException>(() => new AudioClip("id", "\t"));

            Assert.Equal("id", idException.ParamName);
            Assert.Equal("resource", resourceException.ParamName);
        }

        /// <summary>
        ///     Verifies negative base volume, cooldown and instance limits are clamped to their minimum values.
        /// </summary>
        [Fact]
        public void Constructor_WithNegativeValues_ClampsToMinimumBoundaries()
        {
            AudioClip clip = new AudioClip("id", "a.wav", baseVolume: -0.5f, cooldownSeconds: -3f,
                maxInstances: -7, priority: -2);

            Assert.Equal(0f, clip.BaseVolume);
            Assert.Equal(0f, clip.CooldownSeconds);
            Assert.Equal(1, clip.MaxInstances);
            Assert.Equal(-2, clip.Priority);
        }
    }
}
