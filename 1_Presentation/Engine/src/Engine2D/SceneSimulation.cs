using System.Runtime.CompilerServices;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     Static entry point for the 2D physics simulation powered by <see cref="ScenePhysicsWorld" />.
    /// </summary>
    public static class SceneSimulation
    {
        /// <summary>
        /// The scene physics world
        /// </summary>
        private static readonly ConditionalWeakTable<SceneDocument, ScenePhysicsWorld> Worlds =
            new ConditionalWeakTable<SceneDocument, ScenePhysicsWorld>();

        /// <summary>
        ///     Advances the scene by one time step using a persistent physics world per scene.
        /// </summary>
        public static void Step(SceneDocument scene, float deltaTime)
        {
            if (scene == null)
            {
                return;
            }

            float dt = EngineMath.Clamp(deltaTime, 0f, 0.05f);
            if (dt <= 0f)
            {
                return;
            }

            GetOrCreate(scene).Step(dt);
        }

        /// <summary>
        ///     Gets or creates the persistent physics world associated with a scene.
        /// </summary>
        public static ScenePhysicsWorld GetOrCreate(SceneDocument scene)
        {
            if (scene == null)
            {
                return null;
            }

            return Worlds.GetValue(scene, CreateWorld);
        }

        /// <summary>
        ///     Tries to get the existing physics world for a scene.
        /// </summary>
        public static bool TryGetWorld(SceneDocument scene, out ScenePhysicsWorld world)
        {
            if (scene == null)
            {
                world = null;
                return false;
            }

            return Worlds.TryGetValue(scene, out world);
        }

        /// <summary>
        ///     Releases the cached physics world for a scene.
        /// </summary>
        public static void Reset(SceneDocument scene)
        {
            if (scene != null)
            {
                Worlds.Remove(scene);
            }
        }

        /// <summary>
        /// Creates the world using the specified scene
        /// </summary>
        /// <param name="scene">The scene</param>
        /// <returns>The scene physics world</returns>
        private static ScenePhysicsWorld CreateWorld(SceneDocument scene) => new ScenePhysicsWorld(scene);
    }
}
