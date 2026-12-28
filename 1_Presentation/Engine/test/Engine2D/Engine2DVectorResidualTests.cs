using System.Collections.Generic;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Residual coverage for vector paths, tessellation errors, strokes and path follower wrap.</summary>
    public class Engine2DVectorResidualTests
    {
        /// <summary>
        /// Tests that path closed open end sampling and follower negative distance wrap
        /// </summary>
        [Fact]
        public void Path_ClosedOpenEndSamplingAndFollowerNegativeDistanceWrap()
        {
            SceneVectorPath path = new SceneVectorPath { Closed = true };
            path.LineTo(new Vector2F(0f, 0f), new Vector2F(10f, 0f));
            List<Vector2F> points = path.Sample(0.5f);
            Assert.Equal(new Vector2F(0f, 0f), points[0]);
            Assert.Equal(new Vector2F(0f, 0f), points[points.Count - 1]);
            Assert.True(points.Count >= 3);

            SceneVectorPathSampler sampler = new SceneVectorPathSampler(points, true);
            SceneVectorPathFollower follower = new SceneVectorPathFollower(sampler, 10f);
            follower.Advance(10f);
            Assert.Equal(0f, follower.Distance, 3);
            System.Reflection.FieldInfo distanceField = typeof(SceneVectorPathFollower).GetField("<Distance>k__BackingField",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.NotNull(distanceField);
            distanceField.SetValue(follower, -2f);
            follower.Advance(0.0001f);
            Assert.True(follower.Distance > 0f);
            Assert.True(follower.Distance < sampler.TotalLength);
        }

        /// <summary>
        /// Tests that tessellator covers collinear failure and shared point intersection guard
        /// </summary>
        [Fact]
        public void Tessellator_CoversCollinearFailureAndSharedPointIntersectionGuard()
        {
            Assert.False(SceneVectorTessellator.TryTessellate(new List<Vector2F>
            {
                new Vector2F(0f, 0f), new Vector2F(1f, 0f), new Vector2F(2f, 0f)
            }, null, out _, out string error));
            Assert.Contains("degenerate", error.ToLowerInvariant());

            _ = SceneVectorTessellator.TryTessellate(new List<Vector2F>
            {
                new Vector2F(0f, 0f), new Vector2F(10f, 0f), new Vector2F(10f, 10f),
                new Vector2F(10f, 0f), new Vector2F(20f, 10f), new Vector2F(0f, 20f)
            }, null, out _, out _);
        }

        /// <summary>
        /// Tests that stroke covers degenerate append round caps bevel join and empty dash run
        /// </summary>
        [Fact]
        public void Stroke_CoversDegenerateAppendRoundCapsBevelJoinAndEmptyDashRun()
        {
            SceneStrokeStyle style = new SceneStrokeStyle
            {
                Width = 4f, Cap = SceneStrokeCap.Round, Join = SceneStrokeJoin.Bevel, MiterLimit = 1f
            };
            SceneVectorMesh mesh = SceneVectorStroke.BuildMesh(new List<Vector2F>
            {
                new Vector2F(0f, 0f), new Vector2F(10f, 0f), new Vector2F(0f, 1f)
            }, false, style);
            Assert.NotNull(mesh);
            Assert.True(mesh.Vertices.Count > 0);

            SceneStrokeStyle dashed = new SceneStrokeStyle { Width = 2f };
            dashed.DashPattern.Add(1f);
            SceneVectorMesh emptyRunMesh = SceneVectorStroke.BuildMesh(new List<Vector2F>
            {
                new Vector2F(0f, 0f), new Vector2F(0f, 0f)
            }, false, dashed);
            Assert.Equal(0, emptyRunMesh.Vertices.Count);
        }
    }
}
