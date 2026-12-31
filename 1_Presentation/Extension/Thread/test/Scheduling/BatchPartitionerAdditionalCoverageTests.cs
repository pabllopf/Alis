using System;
using Alis.Extension.Thread.Scheduling;
using Xunit;

namespace Alis.Extension.Thread.Test.Scheduling
{
    /// <summary>
    ///     Covers validation and boundary branches of the span overloads of
    ///     <see cref="BatchPartitioner" />.
    /// </summary>
    public class BatchPartitionerAdditionalCoverageTests
    {
        /// <summary>
        ///     Verifies span overloads reject non-positive counts with parameter names.
        /// </summary>
        [Fact]
        public void SpanOverloads_InvalidCounts_ThrowArgumentOutOfRange()
        {
            BatchPartition[] destination = new BatchPartition[2];

            ArgumentOutOfRangeException totalZero =
                Assert.Throws<ArgumentOutOfRangeException>(() => BatchPartitioner.CreatePartitions(0, 4, destination));
            Assert.Equal("totalCount", totalZero.ParamName);

            ArgumentOutOfRangeException totalNegative =
                Assert.Throws<ArgumentOutOfRangeException>(() => BatchPartitioner.CreatePartitions(-1, 4, destination));
            Assert.Equal("totalCount", totalNegative.ParamName);

            ArgumentOutOfRangeException partitionsZero =
                Assert.Throws<ArgumentOutOfRangeException>(() => BatchPartitioner.CreatePartitions(10, 0, destination));
            Assert.Equal("partitionCount", partitionsZero.ParamName);

            ArgumentOutOfRangeException partitionsNegative =
                Assert.Throws<ArgumentOutOfRangeException>(() => BatchPartitioner.CreatePartitions(10, -1, destination));
            Assert.Equal("partitionCount", partitionsNegative.ParamName);
        }

        /// <summary>
        ///     Verifies span partition creation handles empty and oversized destinations.
        /// </summary>
        [Fact]
        public void CreatePartitions_SpanOverload_HandlesEmptyAndOversizedDestination()
        {
            Assert.Equal(4, BatchPartitioner.CreatePartitions(10, 4, Span<BatchPartition>.Empty));

            Span<BatchPartition> large = stackalloc BatchPartition[6];
            int total = BatchPartitioner.CreatePartitions(10, 4, large);

            Assert.Equal(4, total);
            Assert.Equal(3, large[0].Length);
            Assert.Equal(3, large[1].Length);
            Assert.Equal(2, large[2].Length);
            Assert.Equal(2, large[3].Length);
            Assert.Equal(0, large[4].Length);
            Assert.Equal(0, large[5].Length);
        }

        /// <summary>
        ///     Verifies span balanced partitioning handles minimum-size fallback and
        ///     single-partition clamping.
        /// </summary>
        [Fact]
        public void CreateBalancedPartitions_SpanOverload_HandlesSmallCountAndClampedPartitions()
        {
            Span<BatchPartition> small = stackalloc BatchPartition[2];
            int smallTotal = BatchPartitioner.CreateBalancedPartitions(5, 4, 10, small);

            Assert.Equal(1, smallTotal);
            Assert.Equal(0, small[0].StartIndex);
            Assert.Equal(5, small[0].Length);
            Assert.Equal(0, small[1].Length);

            int emptyTotal = BatchPartitioner.CreateBalancedPartitions(5, 4, 10, Span<BatchPartition>.Empty);
            Assert.Equal(1, emptyTotal);

            Span<BatchPartition> clamped = stackalloc BatchPartition[2];
            int clampedTotal = BatchPartitioner.CreateBalancedPartitions(20, 0, 10, clamped);

            Assert.Equal(1, clampedTotal);
            Assert.Equal(0, clamped[0].StartIndex);
            Assert.Equal(20, clamped[0].Length);
        }
    }
}
