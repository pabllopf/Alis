using Xunit;

namespace Alis.Core.Ecs.Test
{
    /// <summary>
    ///     Covers deferred component additions and removals while structural changes are disallowed.
    /// </summary>
    public class GameObjectDeferredStructuralCoverageTests
    {
        /// <summary>
        ///     Verifies Add and Remove queue until structural changes resume.
        /// </summary>
        [Fact]
        public void AddAndRemove_WhileStructuralChangesDisallowed_ApplyOnExit()
        {
            using Scene scene = new Scene();
            GameObject gameObject = scene.Create();

            scene.EnterDisallowState();
            gameObject.Add(42);
            Assert.False(gameObject.Has<int>());

            scene.ExitDisallowState(null, false);
            Assert.True(gameObject.Has<int>());
            Assert.Equal(42, gameObject.Get<int>());

            scene.EnterDisallowState();
            gameObject.Remove<int>();
            Assert.True(gameObject.Has<int>());

            scene.ExitDisallowState(null, false);
            Assert.False(gameObject.Has<int>());
        }
    }
}
