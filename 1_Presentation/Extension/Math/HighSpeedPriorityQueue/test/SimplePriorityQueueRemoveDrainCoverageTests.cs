using System;
using Xunit;

namespace Alis.Extension.Math.HighSpeedPriorityQueue.Test
{
    /// <summary>
    ///     Covers duplicate removal exhaustion and final missing-item errors in <see cref="SimplePriorityQueue{TItem,TPriority}" />.
    /// </summary>
    public class SimplePriorityQueueRemoveDrainCoverageTests
    {
        /// <summary>
        ///     Verifies removing duplicate null entries clears the null cache and then reports missing entries.
        /// </summary>
        [Fact]
        public void Remove_DuplicateNullEntries_ExhaustsCacheAndThenThrows()
        {
            SimplePriorityQueue<string, int> queue = new SimplePriorityQueue<string, int>();
            queue.Enqueue(null, 1);
            queue.Enqueue(null, 2);

            queue.Remove(null);
            Assert.Equal(1, queue.Count);
            queue.Remove(null);
            Assert.Equal(0, queue.Count);

            InvalidOperationException exception =
                Assert.Throws<InvalidOperationException>(() => queue.Remove(null));

            Assert.Contains("Remove()", exception.Message);
        }

        /// <summary>
        ///     Verifies removing duplicate valued entries clears the item cache and then reports missing entries.
        /// </summary>
        [Fact]
        public void Remove_DuplicateValuedEntries_ExhaustsCacheAndThenThrows()
        {
            SimplePriorityQueue<string, int> queue = new SimplePriorityQueue<string, int>();
            queue.Enqueue("dup", 2);
            queue.Enqueue("dup", 1);

            queue.Remove("dup");
            queue.Remove("dup");
            Assert.Equal(0, queue.Count);

            InvalidOperationException exception =
                Assert.Throws<InvalidOperationException>(() => queue.Remove("dup"));

            Assert.Contains("Remove()", exception.Message);
        }
    }
}
