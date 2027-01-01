using Alis.Core.Ecs.Systems.Manager.Scene;
using Alis.Core.Ecs.Systems.Scope;
using Xunit;

namespace Alis.Test.Core.Ecs.Systems.Manager.Scene
{
    /// <summary>
    ///     Covers remaining numeric and name lookup branches of <see cref="SceneManager" />.
    /// </summary>
    public class SceneManagerRemediationTests
    {
        /// <summary>
        ///     Verifies negative and out-of-range numeric scene strings keep the current world.
        /// </summary>
        [Fact]
        public void LoadScene_WithInvalidNumericIndices_KeepsCurrentWorld()
        {
            Context context = new Context();
            SceneManager manager = new SceneManager(context);
            Alis.Core.Ecs.Scene scene = new Alis.Core.Ecs.Scene();
            manager.AddScene(scene);
            manager.CurrentWorld = scene;

            manager.LoadScene("-1");
            Assert.Same(scene, manager.CurrentWorld);

            manager.LoadScene("99");
            Assert.Same(scene, manager.CurrentWorld);
        }

        /// <summary>
        ///     Verifies null scene entries are skipped while searching by logical name.
        /// </summary>
        [Fact]
        public void FindScene_WithNullEntry_SkipsNullAndMatchesNextScene()
        {
            Context context = new Context();
            SceneManager manager = new SceneManager(context);
            Alis.Core.Ecs.Scene scene = new Alis.Core.Ecs.Scene { Name = "Game" };
            manager.LoadedScenes.Add(null);
            manager.LoadedScenes.Add(scene);
            manager.CurrentWorld = scene;

            Assert.Same(scene, manager.FindScene("game"));

            manager.LoadScene("GAME");

            Assert.Same(scene, manager.CurrentWorld);
        }
    }
}
