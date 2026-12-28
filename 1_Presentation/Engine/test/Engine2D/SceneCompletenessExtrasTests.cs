using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Tests for formal debug draw release gating and procedural tilemap stamps.</summary>
    public class SceneCompletenessExtrasTests
    {
        /// <summary>
        /// Tests that debug draw collects primitives rejects invalid and release gates
        /// </summary>
        [Fact]
        public void DebugDraw_CollectsPrimitives_RejectsInvalidAndReleaseGates()
        {
            SceneDebugDraw draw = new SceneDebugDraw { AllowInRelease = true };
            Assert.True(draw.IsActive);
            Assert.True(draw.Line(new Vector2F(0f, 0f), new Vector2F(10f, 5f), new Vector4F(1f, 0f, 0f, 1f), 2f));
            Assert.True(draw.Rect(new Bounds2D(new Vector2F(1f, 2f), new Vector2F(20f, 30f)), new Vector4F(0f, 1f, 0f, 1f)));
            Assert.True(draw.Circle(new Vector2F(5f, 5f), 10f, new Vector4F(0f, 0f, 1f, 1f)));
            Assert.True(draw.Text(new Vector2F(1f, 1f), new string('x', 300), new Vector4F(1f, 1f, 1f, 1f)));
            Assert.Equal(4, draw.CommandCount);
            Assert.Equal(256, draw.Commands[3].Text.Length);
            Assert.False(draw.Circle(new Vector2F(5f, 5f), -1f, default));
            Assert.False(draw.Line(new Vector2F(float.NaN, 0f), default, default));
            Assert.True(draw.DiscardedCount >= 2);
            draw.BeginFrame();
            Assert.Equal(0, draw.CommandCount);

            SceneDebugDraw releaseOnly = new SceneDebugDraw { Enabled = false, AllowInRelease = true };
            Assert.False(releaseOnly.Line(default, new Vector2F(1f, 1f), default));
            Assert.Equal(0, releaseOnly.CommandCount);

            if (!EngineBuildInfo.IsDebugBuild)
            {
                SceneDebugDraw gated = new SceneDebugDraw();
                Assert.False(gated.IsActive);
                Assert.False(gated.Line(default, new Vector2F(1f, 1f), default));
                gated.AllowInRelease = true;
                Assert.True(gated.IsActive);
            }
        }

        /// <summary>
        /// Tests that debug draw is cleared at the start of each runtime step
        /// </summary>
        [Fact]
        public void DebugDraw_IsClearedAtTheStartOfEachRuntimeStep()
        {
            SceneDocument scene = new SceneDocument { Gravity = 0f };
            using SceneRuntime runtime = new SceneRuntime(scene);
            runtime.DebugDraw.AllowInRelease = true;
            Assert.True(runtime.DebugDraw.Line(default, new Vector2F(10f, 10f), default));
            runtime.Step(0.01f);
            Assert.Equal(0, runtime.DebugDraw.CommandCount);
        }

        /// <summary>
        /// Tests that tile map stamps apply pattern line rectangle and deterministic scatter
        /// </summary>
        [Fact]
        public void TileMapStamps_ApplyPatternLineRectangleAndDeterministicScatter()
        {
            TileSet set = new TileSet { TileWidth = 16, TileHeight = 16 };
            set.RegisterTile(new TileDefinition { Id = 1, Name = "A", Column = 0, Row = 0 }, out _);
            set.RegisterTile(new TileDefinition { Id = 2, Name = "B", Column = 1, Row = 0 }, out _);
            TileMap map = new TileMap { TileSet = set, ChunkSize = 8 };
            map.AddLayer("Ground");

            TilePattern pattern = TilePattern.FromRows(
                new[] {1, 0, 2},
                new[] {0, 1, 0});
            Assert.Equal(3, TileMapStamps.Apply(map, 0, pattern, 2, 2));
            Assert.Equal(1, map.GetTile(0, 2, 2).TileId);
            Assert.Equal(2, map.GetTile(0, 4, 2).TileId);
            Assert.True(map.GetTile(0, 2, 3).IsEmpty);
            map.SetTile(0, 3, 2, 1);
            Assert.Equal(4, TileMapStamps.Apply(map, 0, pattern, 2, 2, true));
            Assert.True(map.GetTile(0, 3, 2).IsEmpty);

            Assert.Equal(4, TileMapStamps.Line(map, 0, 1, 0, 0, 3, 0));
            for (int x = 0; x <= 3; x++)
            {
                Assert.Equal(1, map.GetTile(0, x, 0).TileId);
            }

            Assert.Equal(4, TileMapStamps.Rectangle(map, 0, 2, 10, 10, 2, 2));
            Assert.Equal(8, TileMapStamps.Rectangle(map, 0, 1, 10, 10, 3, 3, true));

            int scatterA = TileMapStamps.Scatter(map, 0, 2, 20, 20, 10, 10, 123u, 0.5f);
            TileMap mapB = new TileMap { TileSet = set, ChunkSize = 8 };
            mapB.AddLayer("Ground");
            int scatterB = TileMapStamps.Scatter(mapB, 0, 2, 20, 20, 10, 10, 123u, 0.5f);
            Assert.Equal(scatterA, scatterB);
            Assert.True(scatterA > 20 && scatterA < 80);
            Assert.Equal(0, TileMapStamps.Apply(null, 0, pattern, 0, 0));
        }
    }
}
