using Alis.Core.Ecs.Kernel;
using Xunit;

namespace Alis.Core.Ecs.Test.Kernel
{
    /// <summary>
    ///     Covers successful component identifier lookup in <see cref="Component" />.
    /// </summary>
    public class ComponentRegistryTryGetSuccessCoverageTests
    {
        private struct RegisteredProbe
        {
            public int Value { get; set; }
        }

        /// <summary>
        ///     Verifies a previously registered component type resolves to its assigned identifier.
        /// </summary>
        [Fact]
        public void TryGetComponentId_WithRegisteredType_ReturnsTrueAndAssignedId()
        {
            Component.ResetForTests();
            try
            {
                ComponentId expected = Component<RegisteredProbe>.Id;

                bool found = Component.TryGetComponentId(typeof(RegisteredProbe), out ComponentId actual);

                Assert.True(found);
                Assert.Equal(expected, actual);
            }
            finally
            {
                Component.ResetForTests();
            }
        }
    }
}
