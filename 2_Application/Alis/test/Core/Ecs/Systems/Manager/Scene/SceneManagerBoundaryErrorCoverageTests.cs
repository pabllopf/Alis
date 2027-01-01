using System;
using Alis.Core.Ecs.Systems.Manager.Scene;
using Alis.Core.Ecs.Systems.Scope;
using Xunit;

namespace Alis.Test.Core.Ecs.Systems.Manager.Scene
{
    /// <summary>
    ///     Covers invalid direct scene indices and null scene-name lookups in <see cref="SceneManager" />.
    /// </summary>
    public class SceneManagerBoundaryErrorCoverageTests
    {
        /// <summary>
        ///     Verifies null scene names never match and return null from lookup.
        /// </summary>
        [Fact]
        public void FindScene_WithNullName_ReturnsNull()
        {
            SceneManager manager = new SceneManager(new Context());
            manager.LoadedScenes.Add(new Alis.Core.Ecs.Scene { Name = "Main" });

            Assert.Null(manager.FindScene(null));
        }

        /// <summary>
        ///     Verifies direct negative scene indices surface the standard range exception.
        /// </summary>
        [Fact]
        public void LoadScene_WithNegativeIndex_ThrowsArgumentOutOfRangeException()
        {
            SceneManager manager = new SceneManager(new Context());
            Alis.Core.Ecs.Scene scene = new Alis.Core.Ecs.Scene { Name = "Main" };
            manager.AddScene(scene);
            manager.CurrentWorld = scene;

            Assert.Throws<ArgumentOutOfRangeException>(() => manager.LoadScene(-1));
        }
    }
}
