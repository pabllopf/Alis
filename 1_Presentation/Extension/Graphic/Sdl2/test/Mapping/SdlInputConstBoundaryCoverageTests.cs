using Alis.Extension.Graphic.Sdl2.Mapping;
using Xunit;

namespace Alis.Extension.Graphic.Sdl2.Test.Mapping
{
    /// <summary>
    ///     Verifies boundary and ordering invariants of the <see cref="SdlInputConst" /> constants.
    /// </summary>
    public class SdlInputConstBoundaryCoverageTests
    {
        /// <summary>
        ///     Verifies mouse button identifiers are positive, increasing and below the touch sentinel.
        /// </summary>
        [Fact]
        public void ShouldOrderMouseButtonIdsBelowTouchSentinel()
        {
            Assert.True(SdlInputConst.ButtonLeft > 0);
            Assert.True(SdlInputConst.ButtonLeft < SdlInputConst.ButtonMiddle);
            Assert.True(SdlInputConst.ButtonMiddle < SdlInputConst.ButtonRight);
            Assert.True(SdlInputConst.ButtonRight < SdlInputConst.TouchMouseId);
            Assert.Equal(uint.MaxValue, SdlInputConst.TouchMouseId);
        }

        /// <summary>
        ///     Verifies haptic direction identifiers stay contiguous and distinct.
        /// </summary>
        [Fact]
        public void ShouldKeepHapticDirectionsContiguousAndDistinct()
        {
            byte[] directions =
            {
                SdlInputConst.HapticPolar,
                SdlInputConst.HapticCartesian,
                SdlInputConst.HapticSpherical,
                SdlInputConst.HapticSteeringAxis
            };

            Assert.Equal(new byte[] {0, 1, 2, 3}, directions);
        }

        /// <summary>
        ///     Verifies the iPhone gravity limit is a positive finite value.
        /// </summary>
        [Fact]
        public void ShouldUsePositiveFiniteIphoneGravityLimit()
        {
            Assert.True(float.IsFinite(SdlInputConst.IphoneMaxGForce));
            Assert.True(SdlInputConst.IphoneMaxGForce > 0f);
            Assert.Equal(5.0f, SdlInputConst.IphoneMaxGForce);
        }
    }
}
