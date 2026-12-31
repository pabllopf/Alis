using Xunit;

namespace Alis.Core.Audio.Test
{
    /// <summary>
    ///     Covers the effects and voices volume normalization branches of <see cref="AudioSettings" />.
    /// </summary>
    public class AudioSettingsBranchCoverageTests
    {
        /// <summary>
        ///     Verifies invalid effects and voices volumes are clamped to their defaults and marked changed.
        /// </summary>
        [Fact]
        public void Normalize_WithInvalidEffectsAndVoicesVolumes_ClampsAndReportsChanged()
        {
            AudioSettings settings = new AudioSettings
            {
                EffectsVolume = float.PositiveInfinity,
                VoicesVolume = float.NaN
            };

            Assert.True(settings.Normalize());
            Assert.Equal(0.8f, settings.EffectsVolume, 3);
            Assert.Equal(0.8f, settings.VoicesVolume, 3);
            Assert.False(settings.Normalize());
        }

        /// <summary>
        ///     Verifies finite out-of-range effects and voices volumes are clamped to the 0..1 bounds.
        /// </summary>
        [Fact]
        public void Normalize_WithOutOfRangeEffectsAndVoicesVolumes_ClampsToBounds()
        {
            AudioSettings settings = new AudioSettings
            {
                EffectsVolume = -0.5f,
                VoicesVolume = 1.5f
            };

            Assert.True(settings.Normalize());
            Assert.Equal(0f, settings.EffectsVolume, 3);
            Assert.Equal(1f, settings.VoicesVolume, 3);
            Assert.False(settings.Normalize());
        }
    }
}
