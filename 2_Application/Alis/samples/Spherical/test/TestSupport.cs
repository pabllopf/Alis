using System;
using Alis.Sample.Spherical;

namespace Alis.Sample.Spherical.Tests
{
    internal static class TestSupport
    {
        public const float G = SphericalConstants.DefaultGravity;

        public static SphericalLevelDef Flat(float width = 1280f, float height = 720f, float groundTop = 630f)
        {
            SphericalLevelDef l = LevelBuild.New("test_flat", "Test Flat", 0, WorldTheme.GreenValley, width, height, 30f, 20f, "");
            l.IsCustom = false;
            l.Box(width * 0.5f, groundTop + 45f, width, 90f, MaterialType.Stone);
            l.Start(100f, groundTop - 32f, SphereType.Normal, SphereType.Heavy, SphereType.Bouncy, SphereType.Ice, SphereType.Magnetic, SphereType.Fire, SphereType.Energy);
            l.Goal(width - 80f, groundTop - 32f);
            return l;
        }

        public static LevelRuntime Runtime(SphericalLevelDef level) => LevelLoader.Load(level);

        public static SphericalGame Game(SphericalLevelDef level, GameMode mode = GameMode.Campaign, ChallengeDef challenge = null, SphericalConfiguration config = null)
        {
            SphericalGame g = new SphericalGame(config);
            g.StartLevel(level, mode, challenge);
            return g;
        }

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

        public static void StepWorld(PhysicsWorld world, float seconds, float dt = SphericalConstants.FixedStep)
        {
            int steps = Math.Max(1, (int)Math.Ceiling(seconds / dt));
            for (int i = 0; i < steps; i++) world.Step(dt);
        }

        public static float Dist(float ax, float ay, float bx, float by)
        {
            float dx = ax - bx, dy = ay - by;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
