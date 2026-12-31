using Alis.Extension.Graphic.Sdl2.Mapping;
using Xunit;

namespace Alis.Extension.Graphic.Sdl2.Test.Mapping
{
    /// <summary>
    ///     Verifies the SDL input constant values without depending on native SDL libraries.
    /// </summary>
    public class SdlInputConstContractTests
    {
        /// <summary>
        ///     Verifies scancode mask, mouse buttons, touch id and hat bit flags.
        /// </summary>
        [Fact]
        public void InputAndHatConstants_MatchSdlValues()
        {
            Assert.Equal(1 << 30, SdlInputConst.KScancodeMask);
            Assert.Equal(1u, SdlInputConst.ButtonLeft);
            Assert.Equal(2u, SdlInputConst.ButtonMiddle);
            Assert.Equal(3u, SdlInputConst.ButtonRight);
            Assert.Equal(uint.MaxValue, SdlInputConst.TouchMouseId);
            Assert.Equal(0x00, SdlInputConst.HatCentered);
            Assert.Equal(0x03, SdlInputConst.HatRightUp);
            Assert.Equal(0x06, SdlInputConst.HatRightDown);
            Assert.Equal(0x09, SdlInputConst.HatLeftUp);
            Assert.Equal(0x0C, SdlInputConst.HatLeftDown);
            Assert.Equal(5.0f, SdlInputConst.IphoneMaxGForce);
        }

        /// <summary>
        ///     Verifies all haptic effect bit flags and direction values.
        /// </summary>
        [Fact]
        public void HapticConstants_MatchSdlValues()
        {
            Assert.Equal((ushort) (1 << 0), SdlInputConst.HapticConstant);
            Assert.Equal((ushort) (1 << 1), SdlInputConst.HapticSine);
            Assert.Equal((ushort) (1 << 2), SdlInputConst.HapticLeftRight);
            Assert.Equal((ushort) (1 << 3), SdlInputConst.HapticTriangle);
            Assert.Equal((ushort) (1 << 4), SdlInputConst.HapticSawToothUp);
            Assert.Equal((ushort) (1 << 5), SdlInputConst.HapticSawToothDown);
            Assert.Equal((ushort) (1 << 7), SdlInputConst.HapticSpring);
            Assert.Equal((ushort) (1 << 8), SdlInputConst.HapticDamper);
            Assert.Equal((ushort) (1 << 9), SdlInputConst.HapticInertia);
            Assert.Equal((ushort) (1 << 10), SdlInputConst.HapticFriction);
            Assert.Equal((ushort) (1 << 11), SdlInputConst.HapticCustom);
            Assert.Equal((ushort) (1 << 12), SdlInputConst.HapticGain);
            Assert.Equal((ushort) (1 << 13), SdlInputConst.HapticAutoCenter);
            Assert.Equal((ushort) (1 << 14), SdlInputConst.HapticStatus);
            Assert.Equal((ushort) (1 << 15), SdlInputConst.HapticPauseVar);
            Assert.Equal(0, SdlInputConst.HapticPolar);
            Assert.Equal(1, SdlInputConst.HapticCartesian);
            Assert.Equal(2, SdlInputConst.HapticSpherical);
            Assert.Equal(3, SdlInputConst.HapticSteeringAxis);
        }
    }
}
