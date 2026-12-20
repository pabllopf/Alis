// --------------------------------------------------------------------------
//  File:ParallelExtensionBuilderCoverageTest.cs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Extension.Thread.Builder;
using Alis.Extension.Thread.Integration;
using Xunit;

namespace Alis.Extension.Thread.Test
{
    /// <summary>
    ///     Boundary and constructor coverage for ParallelExtensionBuilder.
    /// </summary>
    public class ParallelExtensionBuilderCoverageTest
    {
        /// <summary>
        ///     Tests that the default builder exposes fluent configuration methods.
        /// </summary>
        [Fact]
        public void Constructor_Default_ShouldBuildParallelizerAndManager()
        {
            ParallelExtensionBuilder builder = new ParallelExtensionBuilder();

            ComponentUpdateParallelizer parallelizer = builder
                .EnableParallelExecution()
                .WithMaxThreads(2)
                .WithMinBatchSize(1)
                .BuildParallelizer();

            Assert.NotNull(parallelizer);
            Assert.NotNull(builder.DisableParallelExecution().WithAutoThreadCount().BuildManager());
        }

        /// <summary>
        ///     Tests boundary thread counts and batch sizes through the public builder methods.
        /// </summary>
        /// <param name="maxThreads">Maximum degree of parallelism.</param>
        /// <param name="minBatchSize">Minimum batch size per thread.</param>
        [Theory]
        [InlineData(1, 1)]
        [InlineData(2, 4)]
        [InlineData(64, 256)]
        public void WithMaxThreadsAndMinBatchSize_WithBoundaryValues_ShouldBuildManager(
            int maxThreads,
            int minBatchSize)
        {
            ParallelExtensionBuilder builder = new ParallelExtensionBuilder()
                .WithMaxThreads(maxThreads)
                .WithMinBatchSize(minBatchSize);

            Assert.NotNull(builder.BuildManager());
        }
    }
}
