using Xunit;

namespace Alis.Extension.Math.HighSpeedPriorityQueue.Test
{
    /// <summary>
    ///     Covers the explicit priority-queue node interface implementation of
    ///     <see cref="FastPriorityQueueNode" />.
    /// </summary>
    public class FastPriorityQueueNodeCoverageTests
    {
        /// <summary>
        ///     Verifies interface reads and writes forward to the public node properties.
        /// </summary>
        [Fact]
        public void ExplicitInterfaceProperties_ForwardToPublicProperties()
        {
            IPriorityQueueNode<float> node = new FastPriorityQueueNode();

            node.Priority = 2.5f;
            node.QueueIndex = 7;

            Assert.Equal(2.5f, node.Priority);
            Assert.Equal(7, node.QueueIndex);

            FastPriorityQueueNode concrete = (FastPriorityQueueNode) node;
            Assert.Equal(2.5f, concrete.Priority);
            Assert.Equal(7, concrete.QueueIndex);
        }
    }
}
