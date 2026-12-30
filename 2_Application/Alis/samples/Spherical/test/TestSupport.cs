using System;
using Alis.Sample.Spherical;

namespace Alis.Sample.Spherical.Tests
{
    /// <summary>
    /// The test support class
    /// </summary>
    internal static class TestSupport
    {
        /// <summary>
        /// The default gravity
        /// </summary>
        public const float G = SphericalConstants.DefaultGravity;

        /// <summary>
        /// Flats the width
        /// </summary>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="groundTop">The ground top</param>
        /// <returns>The </returns>
        public static SphericalLevelDef Flat(float width = 1280f, float height = 720f, float groundTop = 630f)
        {
            SphericalLevelDef l = LevelBuild.New("test_flat", "Test Flat", 0, WorldTheme.GreenValley, width, height, 30f, 20f, "");
            l.IsCustom = false;
            l.Box(width * 0.5f, groundTop + 45f, width, 90f, MaterialType.Stone);
            l.Start(100f, groundTop - 32f, SphereType.Normal, SphereType.Heavy, SphereType.Bouncy, SphereType.Ice, SphereType.Magnetic, SphereType.Fire, SphereType.Energy);
            l.Goal(width - 80f, groundTop - 32f);
            return l;
        }

        /// <summary>
        /// Runtimes the level
        /// </summary>
        /// <param name="level">The level</param>
        /// <returns>The level runtime</returns>
        public static LevelRuntime Runtime(SphericalLevelDef level) => LevelLoader.Load(level);

        /// <summary>
        /// Games the level
        /// </summary>
        /// <param name="level">The level</param>
        /// <param name="mode">The mode</param>
        /// <param name="challenge">The challenge</param>
        /// <param name="config">The config</param>
        /// <returns>The </returns>
        public static SphericalGame Game(SphericalLevelDef level, GameMode mode = GameMode.Campaign, ChallengeDef challenge = null, SphericalConfiguration config = null)
        {
            SphericalGame g = new SphericalGame(config);
            g.StartLevel(level, mode, challenge);
            return g;
        }

        /// <summary>
        /// Steps the game using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="seconds">The seconds</param>
        /// <param name="input">The input</param>
        /// <param name="fps">The fps</param>
        public static void StepGame(SphericalGame game, float seconds, SphericalInput input, float fps = 60f)
        {
            float dt = 1f / fps;
            int frames = Math.Max(1, (int)Math.Round(seconds * fps));
            for (int i = 0; i < frames; i++)
            {
                SphericalInput frame = input;
                if (i > 0) frame.JumpPressed = false;
                if (i > 0) frame.InteractPressed = false;
                frame.RestartPressed = false;
                game.Update(dt, frame);
            }
        }

        /// <summary>
        /// Steps the world using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="seconds">The seconds</param>
        /// <param name="dt">The dt</param>
        public static void StepWorld(PhysicsWorld world, float seconds, float dt = SphericalConstants.FixedStep)
        {
            int steps = Math.Max(1, (int)Math.Ceiling(seconds / dt));
            for (int i = 0; i < steps; i++) world.Step(dt);
        }

        /// <summary>
        /// Dists the ax
        /// </summary>
        /// <param name="ax">The ax</param>
        /// <param name="ay">The ay</param>
        /// <param name="bx">The bx</param>
        /// <param name="by">The by</param>
        /// <returns>The float</returns>
        public static float Dist(float ax, float ay, float bx, float by)
        {
            float dx = ax - bx, dy = ay - by;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
