using Xunit;

namespace Alis.Extension.Math.HighSpeedPriorityQueue.Test
{
    /// <summary>
    ///     Covers the explicit priority-queue node interface implementation of
    ///     <see cref="GenericPriorityQueueNode{TPriority}" />.
    /// </summary>
    public class GenericPriorityQueueNodeCoverageTests
    {
        /// <summary>
        ///     Verifies interface reads and writes forward to the public node properties.
        /// </summary>
        [Fact]
        public void ExplicitInterfaceProperties_ForwardToPublicProperties()
        {
            IPriorityQueueNode<double> node = new GenericPriorityQueueNode<double>();

            node.Priority = 1.5;
            node.QueueIndex = 4;

            Assert.Equal(1.5, node.Priority);
            Assert.Equal(4, node.QueueIndex);

            GenericPriorityQueueNode<double> concrete = (GenericPriorityQueueNode<double>) node;
            Assert.Equal(1.5, concrete.Priority);
            Assert.Equal(4, concrete.QueueIndex);
        }
    }
}
