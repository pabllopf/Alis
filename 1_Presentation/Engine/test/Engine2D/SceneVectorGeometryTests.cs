using System.Collections.Generic;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Tests for Bezier sampling, tessellation with holes, strokes, dashing and path following.</summary>
    public class SceneVectorGeometryTests
    {
        /// <summary>
        /// Tests that path adaptive sampling and circle area
        /// </summary>
        [Fact]
        public void Path_AdaptiveSamplingAndCircleArea()
        {
            SceneVectorPath path = new SceneVectorPath();
            path.CubicTo(new Vector2F(0f, 0f), new Vector2F(0f, 100f), new Vector2F(100f, 100f), new Vector2F(100f, 0f));
            int revision = path.Revision;
            List<Vector2F> fine = path.Sample(0.1f);
            List<Vector2F> coarse = path.Sample(10f);
            Assert.True(fine.Count > coarse.Count);
            Assert.Equal(revision, path.Revision);
            Assert.Equal(new Vector2F(0f, 0f), fine[0]);
            Assert.Equal(new Vector2F(100f, 0f), fine[fine.Count - 1]);
            for (int i = 0; i < fine.Count; i++)
            {
                Assert.False(float.IsNaN(fine[i].X) || float.IsNaN(fine[i].Y));
                Assert.InRange(fine[i].X, -0.01f, 100.01f);
                Assert.InRange(fine[i].Y, -0.01f, 75.01f);
            }

            path.QuadraticTo(new Vector2F(100f, 0f), new Vector2F(120f, -30f), new Vector2F(140f, 0f));
            Assert.True(path.Revision > revision);
            Assert.True(path.Sample(0.1f).Count > fine.Count);
            SceneVectorPath clone = path.Clone();
            Assert.Equal(path.Segments.Count, clone.Segments.Count);
            Assert.Empty(new SceneVectorPath().Sample());

            SceneVectorPath circle = new SceneVectorPath().AddCircle(new Vector2F(0f, 0f), 10f);
            List<Vector2F> circlePoints = circle.Sample(0.05f);
            Assert.True(SceneVectorTessellator.TryTessellate(circlePoints, null, out SceneVectorMesh mesh, out string error), error);
            Assert.InRange(mesh.ComputeArea(), 305f, 325f);
            Assert.True(mesh.Validate(out error), error);
            Assert.Equal(0f, new SceneVectorMesh().ComputeArea());
        }

        /// <summary>
        /// Tests that tessellator concave and hole areas and diagnostics
        /// </summary>
        [Fact]
        public void Tessellator_ConcaveAndHoleAreas_AndDiagnostics()
        {
            List<Vector2F> lShape = new List<Vector2F>
            {
                new Vector2F(0f, 0f), new Vector2F(6f, 0f), new Vector2F(6f, 2f), new Vector2F(2f, 2f),
                new Vector2F(2f, 6f), new Vector2F(0f, 6f)
            };
            Assert.True(SceneVectorTessellator.TryTessellate(lShape, null, out SceneVectorMesh lMesh, out string error), error);
            Assert.Equal(20f, lMesh.ComputeArea(), 2);
            Assert.Equal(4, lMesh.TriangleCount);

            // Reverse winding input must still tessellate.
            lShape.Reverse();
            Assert.True(SceneVectorTessellator.TryTessellate(lShape, null, out SceneVectorMesh reversed, out error), error);
            Assert.Equal(20f, reversed.ComputeArea(), 2);

            // Square with a centered square hole.
            List<Vector2F> outer = new List<Vector2F>
            {
                new Vector2F(0f, 0f), new Vector2F(10f, 0f), new Vector2F(10f, 10f), new Vector2F(0f, 10f)
            };
            List<IReadOnlyList<Vector2F>> holes = new List<IReadOnlyList<Vector2F>>
            {
                new List<Vector2F> { new Vector2F(3f, 3f), new Vector2F(7f, 3f), new Vector2F(7f, 7f), new Vector2F(3f, 7f) }
            };
            Assert.True(SceneVectorTessellator.TryTessellate(outer, holes, out SceneVectorMesh holed, out error), error);
            Assert.Equal(84f, holed.ComputeArea(), 1);
            Assert.True(holed.Validate(out error), error);

            // Degenerate collinear and self-intersecting contours report diagnostics.
            Assert.False(SceneVectorTessellator.TryTessellate(new List<Vector2F>
            {
                new Vector2F(0f, 0f), new Vector2F(1f, 0f), new Vector2F(2f, 0f)
            }, null, out _, out error));
            Assert.Contains("degenerate", error.ToLowerInvariant());
            Assert.False(SceneVectorTessellator.TryTessellate(new List<Vector2F>
            {
                new Vector2F(0f, 0f), new Vector2F(1f, 1f), new Vector2F(1f, 0f), new Vector2F(0f, 1f)
            }, null, out _, out error));
            Assert.False(SceneVectorTessellator.TryTessellate(null, null, out _, out error));
            Assert.False(SceneVectorTessellator.TryTessellate(outer, new List<IReadOnlyList<Vector2F>>
            {
                new List<Vector2F> { new Vector2F(0f, 0f), new Vector2F(1f, 0f) }
            }, out _, out error));
            Assert.True(SceneVectorTessellator.SignedArea(outer) > 0f);

            SceneVectorMesh badMesh = new SceneVectorMesh();
            badMesh.Vertices.Add(new Vector2F(0f, 0f));
            badMesh.Indices.Add(0);
            badMesh.Indices.Add(1);
            badMesh.Indices.Add(2);
            Assert.False(badMesh.Validate(out error));
            Assert.Contains("range", error);
        }

        /// <summary>
        /// Tests that stroke miter limit joins caps and dash phase
        /// </summary>
        [Fact]
        public void Stroke_MiterLimitJoinsCapsAndDashPhase()
        {
            Vector2F previousDir = new Vector2F(1f, 0f);
            Vector2F sharpNext = new Vector2F(-0.98f, 0.2f);
            Vector2F join = SceneVectorStroke.ComputeJoinPoint(new Vector2F(0f, 0f), previousDir, sharpNext, 5f, 2f,
                out bool bevel);
            float dx = join.X;
            float dy = join.Y;
            Assert.True(bevel);
            Assert.True(dx * dx + dy * dy <= 10.0001f * 10.0001f);
            Vector2F flatJoin = SceneVectorStroke.ComputeJoinPoint(new Vector2F(0f, 0f), new Vector2F(1f, 0f),
                new Vector2F(0f, 1f), 5f, 4f, out bool noBevel);
            Assert.False(noBevel);
            Assert.Equal(-5f, flatJoin.X, 3);
            Assert.Equal(5f, flatJoin.Y, 3);

            SceneVectorPath path = new SceneVectorPath();
            path.LineTo(new Vector2F(0f, 0f), new Vector2F(20f, 0f)).LineTo(new Vector2F(20f, 0f), new Vector2F(20f, 20f));
            List<Vector2F> points = path.Sample(0.5f);
            SceneStrokeStyle style = new SceneStrokeStyle
            {
                Width = 4f, Join = SceneStrokeJoin.Miter, Cap = SceneStrokeCap.Square, MiterLimit = 2f
            };
            SceneVectorMesh mesh = SceneVectorStroke.BuildMesh(points, false, style);
            Assert.True(mesh.Validate(out string error), error);
            Assert.True(mesh.ComputeArea() > 100f);
            Assert.False(float.IsInfinity(mesh.GetBounds().Size.X) || float.IsNaN(mesh.GetBounds().Size.Y));

            style.Join = SceneStrokeJoin.Round;
            style.Cap = SceneStrokeCap.Round;
            Assert.True(SceneVectorStroke.BuildMesh(points, true, style).TriangleCount > 0);
            style.Join = SceneStrokeJoin.Bevel;
            style.Cap = SceneStrokeCap.Butt;
            Assert.True(SceneVectorStroke.BuildMesh(points, true, style).TriangleCount > 0);
            Assert.Equal(0, SceneVectorStroke.BuildMesh(null, false, style).TriangleCount);
            Assert.Equal(0, SceneVectorStroke.BuildMesh(points, false, new SceneStrokeStyle { Width = 0f }).TriangleCount);

            // Dash runs split at on/off boundaries and respect offset phase.
            List<Vector2F> line = new List<Vector2F> { new Vector2F(0f, 0f), new Vector2F(10f, 0f) };
            List<List<Vector2F>> runs = SceneVectorStroke.BuildDashRuns(line, false, new List<float> { 2f, 1f }, 0f);
            Assert.Equal(4, runs.Count); // on [0,2], [3,5], [6,8], [9,10]
            Assert.Equal(2f, runs[0][runs[0].Count - 1].X, 3);
            Assert.Equal(9f, runs[3][0].X, 3);
            List<List<Vector2F>> phaseRuns = SceneVectorStroke.BuildDashRuns(line, false, new List<float> { 2f, 1f }, 1f);
            Assert.Equal(0f, phaseRuns[0][0].X, 3);
            Assert.Equal(1f, phaseRuns[0][phaseRuns[0].Count - 1].X, 3);
            Assert.Equal(2f, phaseRuns[1][0].X, 3);
            List<List<Vector2F>> solid = SceneVectorStroke.BuildDashRuns(line, false, new List<float>(), 0f);
            Assert.Single(solid);
            Assert.Empty(SceneVectorStroke.BuildDashRuns(null, false, new List<float> { 1f }, 0f));
        }

        /// <summary>
        /// Tests that path sampler and follower move at constant speed and loop
        /// </summary>
        [Fact]
        public void PathSamplerAndFollower_MoveAtConstantSpeedAndLoop()
        {
            SceneVectorPath path = new SceneVectorPath();
            path.CubicTo(new Vector2F(0f, 0f), new Vector2F(10f, 20f), new Vector2F(30f, -20f), new Vector2F(40f, 0f));
            path.LineTo(new Vector2F(40f, 0f), new Vector2F(40f, 40f));
            List<Vector2F> points = path.Sample(0.05f);
            SceneVectorPathSampler sampler = new SceneVectorPathSampler(points, false);
            Assert.True(sampler.TotalLength > 40f);
            Assert.True(sampler.TrySample(0f, out Vector2F start, out Vector2F tangent));
            Assert.Equal(new Vector2F(0f, 0f), start);
            Assert.True(tangent.Y > 0f);
            Assert.True(sampler.TrySample(1f, out Vector2F one, out _));
            float dx = one.X - start.X;
            float dy = one.Y - start.Y;
            Assert.InRange(dx * dx + dy * dy, 0.99f, 1.01f);
            Assert.True(sampler.TrySample(-5f, out Vector2F clamped, out _));
            Assert.Equal(new Vector2F(0f, 0f), clamped);

            SceneVectorPathFollower follower = new SceneVectorPathFollower(sampler, 10f);
            for (int i = 0; i < 5; i++)
            {
                follower.Advance(0.1f);
            }

            Assert.Equal(5f, follower.Distance, 3);
            Assert.InRange(System.MathF.Sqrt(follower.Tangent.X * follower.Tangent.X + follower.Tangent.Y * follower.Tangent.Y), 0.999f, 1.001f);
            Assert.False(follower.ReachedEnd);
            follower.Advance(1000f);
            Assert.True(follower.ReachedEnd);
            Assert.Equal(sampler.TotalLength, follower.Distance, 2);

            SceneVectorPathSampler loop = new SceneVectorPathSampler(points, true);
            SceneVectorPathFollower looping = new SceneVectorPathFollower(loop, 1f);
            looping.Advance(loop.TotalLength + 5f);
            Assert.False(looping.ReachedEnd);
            Assert.InRange(looping.Distance, 4.9f, 5.1f);
            Assert.False(new SceneVectorPathSampler(null, false).TrySample(0f, out _, out _));
            Assert.True(new SceneVectorPathFollower(new SceneVectorPathSampler(null, false), 1f).TrySampleIfAny());
        }
    }

    /// <summary>
    /// The scene vector follower test extensions class
    /// </summary>
    internal static class SceneVectorFollowerTestExtensions
    {
        /// <summary>
        /// Tries the sample if any using the specified follower
        /// </summary>
        /// <param name="follower">The follower</param>
        /// <returns>The bool</returns>
        public static bool TrySampleIfAny(this SceneVectorPathFollower follower)
        {
            follower.Advance(1f);
            return follower.ReachedEnd;
        }
    }
}
