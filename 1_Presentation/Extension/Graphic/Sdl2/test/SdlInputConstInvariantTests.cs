using Alis.Extension.Graphic.Sdl2.Mapping;
using Xunit;

namespace Alis.Extension.Graphic.Sdl2.Test
{
    /// <summary>
    ///     Cross-property invariant tests for SDL input haptic and hat constants.
    /// </summary>
    public class SdlInputConstInvariantTests
    {
        /// <summary>Verifies every haptic capability is a single distinct bit so masks can be combined safely.</summary>
        [Fact]
        public void HapticCapabilityFlags_AreSingleDistinctBits()
        {
            ushort[] flags =
            {
                SdlInputConst.HapticConstant,
                SdlInputConst.HapticSine,
                SdlInputConst.HapticLeftRight,
                SdlInputConst.HapticTriangle,
                SdlInputConst.HapticSawToothUp,
                SdlInputConst.HapticSawToothDown,
                SdlInputConst.HapticSpring,
                SdlInputConst.HapticDamper,
                SdlInputConst.HapticInertia,
                SdlInputConst.HapticFriction,
                SdlInputConst.HapticCustom,
                SdlInputConst.HapticGain,
                SdlInputConst.HapticAutoCenter,
                SdlInputConst.HapticStatus,
                SdlInputConst.HapticPauseVar
            };

            ushort combined = 0;
            foreach (ushort flag in flags)
            {
                Assert.NotEqual((ushort) 0, flag);
                Assert.Equal((ushort) 0, (ushort) (flag & (flag - 1)));
                Assert.Equal((ushort) 0, (ushort) (combined & flag));
                combined = (ushort) (combined | flag);
            }

            Assert.Equal(ushort.MaxValue, (ushort) (combined | (1 << 6)));
        }

        /// <summary>Verifies diagonal hat values are built from the four cardinal bits without aliasing.</summary>
        [Fact]
        public void HatDiagonals_AreUniqueCombinationsOfCardinalBits()
        {
            byte[] diagonals =
            {
                SdlInputConst.HatRightUp,
                SdlInputConst.HatRightDown,
                SdlInputConst.HatLeftUp,
                SdlInputConst.HatLeftDown
            };

            Assert.Equal(0x01, diagonals[0] & 0x01);
            Assert.Equal(0x02, diagonals[0] & 0x02);
            Assert.Equal(0x02, diagonals[1] & 0x02);
            Assert.Equal(0x04, diagonals[1] & 0x04);
            Assert.Equal(0x08, diagonals[2] & 0x08);
            Assert.Equal(0x01, diagonals[2] & 0x01);
            Assert.Equal(0x08, diagonals[3] & 0x08);
            Assert.Equal(0x04, diagonals[3] & 0x04);
            for (int i = 0; i < diagonals.Length; i++)
            {
                for (int j = i + 1; j < diagonals.Length; j++)
                {
                    Assert.NotEqual(diagonals[i], diagonals[j]);
                }
            }
        }
    }
}
