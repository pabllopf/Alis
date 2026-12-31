using System;
using Alis.Core.Physic.Common.Decomposition.CDT.Util;
using Xunit;

namespace Alis.Core.Physic.Test.Common.Decomposition.CDT.Util
{
    /// <summary>
    ///     Covers remaining branches of <see cref="FixedArray3{T}" /> including span copies,
    ///     clear edge cases and null lookups.
    /// </summary>
    public class FixedArray3CoverageTests
    {
        private static FixedArray3<string> CreateMixed() => new FixedArray3<string>
        {
            _0 = "first",
            _1 = null,
            _2 = "third"
        };

        /// <summary>
        ///     Verifies CopyTo writes only the available values for every destination length.
        /// </summary>
        [Fact]
        public void CopyTo_AllDestinationLengths_WritesAvailableValues()
        {
            FixedArray3<string> array = CreateMixed();

            Span<string> zero = Span<string>.Empty;
            array.CopyTo(zero);
            Assert.Equal(0, zero.Length);

            string[] oneStorage = { null };
            array.CopyTo(oneStorage);
            Assert.Equal(new[] { "first" }, oneStorage);

            string[] twoStorage = { null, "old" };
            array.CopyTo(twoStorage);
            Assert.Equal(new[] { "first", null }, twoStorage);

            string[] threeStorage = { null, null, null };
            array.CopyTo(threeStorage);
            Assert.Equal(new[] { "first", null, "third" }, threeStorage);

            string[] fourStorage = { null, null, null, "keep" };
            array.CopyTo(fourStorage);
            Assert.Equal(new[] { "first", null, "third", "keep" }, fourStorage);
        }

        /// <summary>
        ///     Verifies Clear(value) handles arrays with no match and all matches, including null.
        /// </summary>
        [Fact]
        public void ClearWithValue_WhenNoMatchOrAllMatch_LeavesExpectedState()
        {
            FixedArray3<string> allDifferent = new FixedArray3<string>
            {
                _0 = "a",
                _1 = "b",
                _2 = "c"
            };
            allDifferent.Clear("missing");
            Assert.Equal("a", allDifferent[0]);
            Assert.Equal("b", allDifferent[1]);
            Assert.Equal("c", allDifferent[2]);

            FixedArray3<string> allNull = new FixedArray3<string>();
            allNull.Clear("missing");
            Assert.Null(allNull[0]);
            Assert.Null(allNull[1]);
            Assert.Null(allNull[2]);

            FixedArray3<string> allMatching = new FixedArray3<string>
            {
                _0 = "same",
                _1 = "same",
                _2 = "same"
            };
            allMatching.Clear("same");
            Assert.Null(allMatching[0]);
            Assert.Null(allMatching[1]);
            Assert.Null(allMatching[2]);

            FixedArray3<string> withNulls = new FixedArray3<string>
            {
                _0 = null,
                _1 = "value",
                _2 = null
            };
            withNulls.Clear(null);
            Assert.Null(withNulls[0]);
            Assert.Equal("value", withNulls[1]);
            Assert.Null(withNulls[2]);
        }

        /// <summary>
        ///     Verifies null lookups and indexer assignments update and clear slots as expected.
        /// </summary>
        [Fact]
        public void NullLookupsAndIndexerAssignments_ReturnExpectedResults()
        {
            FixedArray3<string> mixed = CreateMixed();
            Assert.True(mixed.Contains(null));
            Assert.Equal(1, mixed.IndexOf(null));
            Assert.False(mixed.Contains("missing"));

            FixedArray3<string> allFilled = new FixedArray3<string>
            {
                _0 = "a",
                _1 = "b",
                _2 = "c"
            };
            Assert.False(allFilled.Contains(null));
            Assert.Equal(-1, allFilled.IndexOf(null));

            for (int index = 0; index < 3; index++)
            {
                FixedArray3<string> array = new FixedArray3<string>();
                array[index] = "item";
                Assert.Equal("item", array[index]);
                array[index] = null;
                Assert.Null(array[index]);
            }
        }
    }
}
