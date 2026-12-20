// --------------------------------------------------------------------------
//  File:FastImmutableArrayEnumeratorTest.cs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Collections;
using Xunit;

namespace Alis.Core.Aspect.Math.Test.Collections
{
    /// <summary>
    ///     Direct tests for the FastImmutableArray value-type enumerator.
    /// </summary>
    public class FastImmutableArrayEnumeratorTest
    {
        /// <summary>
        ///     Tests that the struct enumerator advances through the backing array.
        /// </summary>
        [Fact]
        public void MoveNext_WithPopulatedArray_ShouldEnumerateAllItems()
        {
            FastImmutableArray<int> array = new FastImmutableArray<int>(new[] {1, 2, 3});
            FastImmutableArray<int>.Enumerator enumerator = array.GetEnumerator();
            int sum = 0;
            int count = 0;

            while (enumerator.MoveNext())
            {
                sum += enumerator.Current;
                count++;
            }

            Assert.Equal(3, count);
            Assert.Equal(6, sum);
            Assert.False(enumerator.MoveNext());
        }

        /// <summary>
        ///     Tests that an empty array enumerator immediately reports completion.
        /// </summary>
        [Fact]
        public void MoveNext_WithEmptyArray_ShouldReturnFalse()
        {
            FastImmutableArray<int> array = FastImmutableArray<int>.Empty;
            FastImmutableArray<int>.Enumerator enumerator = array.GetEnumerator();

            Assert.False(enumerator.MoveNext());
        }
    }
}
