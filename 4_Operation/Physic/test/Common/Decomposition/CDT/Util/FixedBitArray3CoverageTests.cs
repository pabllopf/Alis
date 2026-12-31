using System;
using Alis.Core.Physic.Common.Decomposition.CDT.Util;
using Xunit;

namespace Alis.Core.Physic.Test.Common.Decomposition.CDT.Util
{
    /// <summary>
    ///     Covers remaining branches of <see cref="FixedBitArray3" /> including span copies,
    ///     clear edge cases and negative lookups.
    /// </summary>
    public class FixedBitArray3CoverageTests
    {
        private static FixedBitArray3 CreateMixed() => new FixedBitArray3
        {
            _0 = true,
            _1 = false,
            _2 = true
        };

        /// <summary>
        ///     Verifies CopyTo writes only the available values for every destination length.
        /// </summary>
        [Fact]
        public void CopyTo_AllDestinationLengths_WritesAvailableValues()
        {
            FixedBitArray3 array = CreateMixed();

            Span<bool> zero = Span<bool>.Empty;
            array.CopyTo(zero);
            Assert.Equal(0, zero.Length);

            bool[] oneStorage = { false };
            array.CopyTo(oneStorage);
            Assert.Equal(new[] { true }, oneStorage);

            bool[] twoStorage = { false, true };
            array.CopyTo(twoStorage);
            Assert.Equal(new[] { true, false }, twoStorage);

            bool[] threeStorage = { false, false, false };
            array.CopyTo(threeStorage);
            Assert.Equal(new[] { true, false, true }, threeStorage);

            bool[] fourStorage = { false, false, false, true };
            array.CopyTo(fourStorage);
            Assert.Equal(new[] { true, false, true, true }, fourStorage);
        }

        /// <summary>
        ///     Verifies Clear(bool) handles arrays with no matching value and all matching values.
        /// </summary>
        [Fact]
        public void ClearWithValue_WhenNoMatchOrAllMatch_LeavesExpectedState()
        {
            FixedBitArray3 allFalse = new FixedBitArray3();
            allFalse.Clear(true);
            Assert.Equal(new[] { false, false, false }, new[] { allFalse[0], allFalse[1], allFalse[2] });

            FixedBitArray3 allTrue = new FixedBitArray3 { _0 = true, _1 = true, _2 = true };
            allTrue.Clear(false);
            Assert.Equal(new[] { true, true, true }, new[] { allTrue[0], allTrue[1], allTrue[2] });

            allFalse.Clear(false);
            Assert.Equal(new[] { false, false, false }, new[] { allFalse[0], allFalse[1], allFalse[2] });

            allTrue.Clear(true);
            Assert.Equal(new[] { false, false, false }, new[] { allTrue[0], allTrue[1], allTrue[2] });
        }

        /// <summary>
        ///     Verifies lookups for false values and indexer setter updates.
        /// </summary>
        [Fact]
        public void LookupsForFalseAndIndexerAssignments_ReturnExpectedResults()
        {
            FixedBitArray3 mixed = CreateMixed();
            Assert.True(mixed.Contains(false));
            Assert.Equal(1, mixed.IndexOf(false));

            FixedBitArray3 allTrue = new FixedBitArray3 { _0 = true, _1 = true, _2 = true };
            Assert.False(allTrue.Contains(false));
            Assert.Equal(-1, allTrue.IndexOf(false));

            for (int index = 0; index < 3; index++)
            {
                FixedBitArray3 array = new FixedBitArray3();
                array[index] = true;
                Assert.True(array[index]);
                array[index] = false;
                Assert.False(array[index]);
            }
        }
    }
}
