// --------------------------------------------------------------------------
//  File:PriorityQueueBaseTest.cs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Alis.Extension.Math.HighSpeedPriorityQueue.Test
{
    /// <summary>
    ///     Direct contract tests for the shared binary heap implementation.
    /// </summary>
    public class PriorityQueueBaseTest
    {
        /// <summary>
        ///     Minimal concrete queue used to exercise the base class directly.
        /// </summary>
        private sealed class TestPriorityQueue : PriorityQueueBase<TestNode, int>
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="TestPriorityQueue"/> class
            /// </summary>
            /// <param name="maxNodes">The max nodes</param>
            public TestPriorityQueue(int maxNodes) : base(maxNodes)
            {
            }

            /// <summary>
            /// Hases the higher priority using the specified higher
            /// </summary>
            /// <param name="higher">The higher</param>
            /// <param name="lower">The lower</param>
            /// <returns>The bool</returns>
            protected override bool HasHigherPriority(TestNode higher, TestNode lower) =>
                higher.Priority < lower.Priority;
        }

        /// <summary>
        ///     Tests that enqueue, contains, enumeration and dequeue use min-priority ordering.
        /// </summary>
        [Fact]
        public void QueueOperations_WithPriorities_ShouldMaintainHeapOrder()
        {
            TestPriorityQueue queue = new TestPriorityQueue(4);
            TestNode high = new TestNode();
            TestNode low = new TestNode();
            TestNode mid = new TestNode();

            queue.Enqueue(high, 10);
            queue.Enqueue(low, 1);
            queue.Enqueue(mid, 5);

            Assert.Equal(3, queue.Count);
            Assert.Equal(4, queue.MaxSize);
            Assert.Same(low, queue.First);
            Assert.True(queue.Contains(low));
            Assert.True(queue.IsValidQueue());
            Assert.Equal(3, queue.Count);
            using IEnumerator<TestNode> enumerator = queue.GetEnumerator();
            int enumerated = 0;
            while (enumerator.MoveNext())
            {
                Assert.NotNull(enumerator.Current);
                enumerated++;
            }

            Assert.Equal(3, enumerated);

            TestNode dequeued = queue.Dequeue();
            Assert.Same(low, dequeued);
            Assert.Equal(2, queue.Count);
            Assert.False(queue.Contains(low));
            Assert.True(queue.IsValidQueue());
        }

        /// <summary>
        ///     Tests that update, remove, resize, reset and clear keep the queue consistent.
        /// </summary>
        [Fact]
        public void QueueOperations_WithMutations_ShouldUpdateState()
        {
            TestPriorityQueue queue = new TestPriorityQueue(3);
            TestNode first = new TestNode();
            TestNode second = new TestNode();
            TestNode third = new TestNode();
            queue.Enqueue(first, 10);
            queue.Enqueue(second, 20);
            queue.Enqueue(third, 30);

            queue.UpdatePriority(third, 1);
            Assert.Same(third, queue.First);

            queue.Resize(6);
            Assert.Equal(6, queue.MaxSize);
            Assert.Equal(3, queue.Count);

            queue.Remove(second);
            Assert.False(queue.Contains(second));
            Assert.Equal(2, queue.Count);

            queue.ResetNode(first);
            Assert.Equal(0, first.QueueIndex);

            queue.Clear();
            Assert.Equal(0, queue.Count);
            Assert.True(queue.IsValidQueue());
        }
    }
}
