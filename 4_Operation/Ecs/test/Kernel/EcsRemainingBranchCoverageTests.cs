using System;
using Alis.Core.Ecs.Kernel;
using Alis.Core.Ecs.Test.Models;
using Xunit;

namespace Alis.Core.Ecs.Test.Kernel
{
    /// <summary>
    ///     Covers component instance creation and unknown-type lookup branches.
    /// </summary>
    public class EcsRemainingBranchCoverageTests
    {
        private struct UnknownComponent
        {
        }

        /// <summary>
        ///     Verifies internal component instance creation produces a storage for the component type.
        /// </summary>
        [Fact]
        public void Component_CreateInstance_ReturnsStorage()
        {
            Component<Position>.CreateInstance(4);
            Component<UnknownComponent>.CreateInstance(2);

            Assert.NotEqual(default(ComponentId), Component<Position>.Id);
        }

        /// <summary>
        ///     Verifies type lookup rejects null and unknown component types.
        /// </summary>
        [Fact]
        public void ComponentRegistry_TryGetComponentId_WithNullAndUnknownTypes_ReturnsFalse()
        {
            Assert.False(Component.TryGetComponentId(null, out ComponentId nullId));
            Assert.Equal(default, nullId);
            Assert.False(Component.TryGetComponentId(typeof(UnknownComponent), out ComponentId unknownId));
            Assert.Equal(default, unknownId);
        }

        /// <summary>
        ///     Verifies <see cref="GameObject.Has(Type)" /> and <see cref="GameObject.TryHas(Type)" />
        ///     return false for null and unregistered component types.
        /// </summary>
        [Fact]
        public void GameObject_HasAndTryHas_WithUnknownOrNullType_ReturnFalse()
        {
            using Scene scene = new Scene();
            GameObject gameObject = scene.Create();

            Assert.False(gameObject.Has(null));
            Assert.False(gameObject.Has(typeof(UnknownComponent)));
            Assert.False(gameObject.TryHas(null));
            Assert.False(gameObject.TryHas(typeof(UnknownComponent)));
        }
    }
}
