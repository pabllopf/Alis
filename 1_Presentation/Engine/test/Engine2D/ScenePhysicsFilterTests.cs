using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Tests for 2D physics collision categories, masks, groups and bit helpers.</summary>
    public class ScenePhysicsFilterTests
    {
        /// <summary>
        /// Creates the linear scene using the specified mover
        /// </summary>
        /// <param name="mover">The mover</param>
        /// <param name="blocker">The blocker</param>
        /// <param name="moverCategory">The mover category</param>
        /// <param name="moverMask">The mover mask</param>
        /// <param name="blockerCategory">The blocker category</param>
        /// <param name="blockerMask">The blocker mask</param>
        /// <param name="moverGroup">The mover group</param>
        /// <param name="blockerGroup">The blocker group</param>
        /// <returns>The scene</returns>
        private static SceneDocument CreateLinearScene(out SceneObject mover, out SceneObject blocker,
            uint moverCategory = ScenePhysicsWorld.AllCollisionCategories,
            uint moverMask = ScenePhysicsWorld.AllCollisionCategories,
            uint blockerCategory = ScenePhysicsWorld.AllCollisionCategories,
            uint blockerMask = ScenePhysicsWorld.AllCollisionCategories,
            int moverGroup = 0,
            int blockerGroup = 0)
        {
            SceneDocument scene = new SceneDocument { Name = "Filter", Gravity = 0f, WorldSize = new Vector2F(1200f, 600f) };
            mover = new SceneObject
            {
                Id = 1,
                Name = "Mover",
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(200f, 300f),
                Size = new Vector2F(40f, 40f),
                Velocity = new Vector2F(400f, 0f),
                PhysicsEnabled = true,
                FixedRotation = true,
                CollisionCategories = moverCategory,
                CollisionMask = moverMask,
                CollisionGroup = moverGroup
            };
            blocker = new SceneObject
            {
                Id = 2,
                Name = "Blocker",
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(320f, 300f),
                Size = new Vector2F(40f, 40f),
                PhysicsEnabled = true,
                Static = true,
                CollisionCategories = blockerCategory,
                CollisionMask = blockerMask,
                CollisionGroup = blockerGroup
            };
            scene.Objects.Add(mover);
            scene.Objects.Add(blocker);
            return scene;
        }

        /// <summary>
        /// Steps the scene using the specified scene
        /// </summary>
        /// <param name="scene">The scene</param>
        /// <param name="steps">The steps</param>
        private static void StepScene(SceneDocument scene, int steps)
        {
            using SceneRuntime runtime = new SceneRuntime(scene);
            for (int i = 0; i < steps; i++)
            {
                runtime.Step(0.02f);
            }
        }

        /// <summary>
        /// Tests that default mask collides with blocker and matching layer also collides
        /// </summary>
        [Fact]
        public void DefaultMask_CollidesWithBlocker_AndMatchingLayerAlsoCollides()
        {
            SceneDocument blocked = CreateLinearScene(out SceneObject mover, out _);
            StepScene(blocked, 25);
            Assert.True(mover.Position.X < 290f, $"Mover passed through: {mover.Position.X}");

            SceneDocument sameLayer = CreateLinearScene(
                out SceneObject sameMover, out _, 2u, 2u, 2u, 2u);
            StepScene(sameLayer, 25);
            Assert.True(sameMover.Position.X < 290f);
        }

        /// <summary>
        /// Tests that disjoint categories or masks pass through each other
        /// </summary>
        [Fact]
        public void DisjointCategoriesOrMasks_PassThroughEachOther()
        {
            SceneDocument disjoint = CreateLinearScene(
                out SceneObject mover, out _, 1u, 1u, 2u, 2u);
            StepScene(disjoint, 25);
            Assert.True(mover.Position.X > 360f, $"Disjoint layers collided unexpectedly: {mover.Position.X}");

            SceneDocument asymmetricMask = CreateLinearScene(
                out SceneObject maskedMover, out _, 1u, 1u, 1u, 2u);
            StepScene(asymmetricMask, 25);
            Assert.True(maskedMover.Position.X > 360f);
        }

        /// <summary>
        /// Tests that negative shared collision group overrides matching masks
        /// </summary>
        [Fact]
        public void NegativeSharedCollisionGroup_OverridesMatchingMasks()
        {
            SceneDocument scene = CreateLinearScene(
                out SceneObject mover, out _, 1u, 1u, 1u, 1u, -5, -5);
            StepScene(scene, 25);
            Assert.True(mover.Position.X > 360f);

            SceneDocument always = CreateLinearScene(
                out SceneObject alwaysMover, out _, 1u, 1u, 2u, 2u, 7, 7);
            StepScene(always, 25);
            Assert.True(alwaysMover.Position.X < 290f);
        }

        /// <summary>
        /// Tests that layer bit returns distinct bits within range
        /// </summary>
        [Fact]
        public void LayerBit_ReturnsDistinctBitsWithinRange()
        {
            Assert.Equal(1u, ScenePhysicsWorld.LayerBit(0));
            Assert.Equal(2u, ScenePhysicsWorld.LayerBit(1));
            Assert.Equal(1u << 30, ScenePhysicsWorld.LayerBit(30));
            Assert.Equal(ScenePhysicsWorld.LayerBit(0), ScenePhysicsWorld.LayerBit(-10));
            Assert.Equal(1u << 30, ScenePhysicsWorld.LayerBit(100));
        }
    }
}
