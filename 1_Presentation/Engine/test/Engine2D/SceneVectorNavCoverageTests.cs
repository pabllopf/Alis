using System;
using System.Collections.Generic;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Edge and error-path coverage for vector geometry, navigation grids, agents and navmeshes.</summary>
    public class SceneVectorNavCoverageTests
    {
        /// <summary>
        /// Creates the tile set
        /// </summary>
        /// <returns>The set</returns>
        private static TileSet CreateTileSet()
        {
            TileSet set = new TileSet { TileWidth = 32, TileHeight = 32 };
            Assert.True(set.RegisterTile(new TileDefinition
            {
                Id = 1, Name = "Floor", Column = 0, Row = 0
            }, out _));
            Assert.True(set.RegisterTile(new TileDefinition
            {
                Id = 2, Name = "Wall", Column = 1, Row = 0, Solid = true
            }, out _));
            Assert.True(set.RegisterTile(new TileDefinition
            {
                Id = 3, Name = "OneWay", Column = 2, Row = 0, OneWay = true
            }, out _));
            Assert.True(set.RegisterTile(new TileDefinition
            {
                Id = 4, Name = "Costly", Column = 3, Row = 0, Data = new TileData { Cost = 3 }
            }, out _));
            return set;
        }

        /// <summary>
        /// Creates the tile map using the specified set
        /// </summary>
        /// <param name="set">The set</param>
        /// <param name="chunkSize">The chunk size</param>
        /// <returns>The map</returns>
        private static TileMap CreateTileMap(TileSet set, int chunkSize)
        {
            TileMap map = new TileMap { TileSet = set, ChunkSize = chunkSize };
            map.AddLayer("Ground");
            return map;
        }

        /// <summary>
        /// Finds the polygon by id using the specified mesh
        /// </summary>
        /// <param name="mesh">The mesh</param>
        /// <param name="id">The id</param>
        /// <returns>The scene nav polygon</returns>
        private static SceneNavPolygon FindPolygonById(SceneNavMesh mesh, int id)
        {
            for (int i = 0; i < mesh.Polygons.Count; i++)
            {
                if (mesh.Polygons[i].Id == id)
                {
                    return mesh.Polygons[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Tests that vector path closed degenerate curves and clone edges
        /// </summary>
        [Fact]
        public void VectorPath_ClosedDegenerateCurvesAndCloneEdges()
        {
            SceneVectorPath rectangle = new SceneVectorPath().AddRectangle(new Vector2F(2f, 3f), new Vector2F(4f, 5f));
            Assert.True(rectangle.Closed);
            Assert.Equal(4, rectangle.Revision);
            List<Vector2F> rectPoints = rectangle.Sample(0.25f);
            Assert.Equal(5, rectPoints.Count);
            Assert.Equal(new Vector2F(2f, 3f), rectPoints[0]);
            Assert.Equal(new Vector2F(6f, 3f), rectPoints[1]);
            Assert.Equal(new Vector2F(6f, 8f), rectPoints[2]);
            Assert.Equal(new Vector2F(2f, 8f), rectPoints[3]);
            Assert.Equal(rectPoints[0], rectPoints[rectPoints.Count - 1]);

            SceneVectorPath zeroLine = new SceneVectorPath();
            zeroLine.LineTo(new Vector2F(0f, 0f), new Vector2F(0f, 0f));
            Assert.Single(zeroLine.Sample());
            zeroLine.Closed = true;
            Assert.Single(zeroLine.Sample());

            SceneVectorPath loopCurve = new SceneVectorPath();
            loopCurve.QuadraticTo(new Vector2F(0f, 0f), new Vector2F(10f, 10f), new Vector2F(0f, 0f));
            List<Vector2F> loopPoints = loopCurve.Sample(-5f, 0);
            Assert.True(loopPoints.Count >= 2);
            Assert.Equal(new Vector2F(0f, 0f), loopPoints[0]);
            Assert.Equal(new Vector2F(0f, 0f), loopPoints[loopPoints.Count - 1]);
            for (int i = 0; i < loopPoints.Count; i++)
            {
                Assert.False(float.IsNaN(loopPoints[i].X) || float.IsNaN(loopPoints[i].Y));
            }

            SceneVectorPath tinyCircle = new SceneVectorPath().AddCircle(new Vector2F(0f, 0f), -10f);
            Assert.Equal(4, tinyCircle.Segments.Count);
            Assert.True(tinyCircle.Closed);
            List<Vector2F> tinyPoints = tinyCircle.Sample(0.5f);
            Assert.True(tinyPoints.Count >= 2);
            Assert.Equal(tinyPoints[0], tinyPoints[tinyPoints.Count - 1]);
            for (int i = 0; i < tinyPoints.Count; i++)
            {
                Assert.InRange(tinyPoints[i].X, -0.01f, 0.01f);
                Assert.InRange(tinyPoints[i].Y, -0.01f, 0.01f);
            }

            SceneVectorPath clone = rectangle.Clone();
            Assert.True(clone.Closed);
            Assert.Equal(rectangle.Segments.Count, clone.Segments.Count);
            clone.LineTo(new Vector2F(0f, 0f), new Vector2F(1f, 1f));
            Assert.Equal(rectangle.Segments.Count + 1, clone.Segments.Count);
            Assert.Equal(4, rectangle.Revision);
            Assert.Equal(1, clone.Revision);
        }

        /// <summary>
        /// Tests that tessellator duplicate holes and diagnostic branches
        /// </summary>
        [Fact]
        public void Tessellator_DuplicateHolesAndDiagnosticBranches()
        {
            List<Vector2F> closedTriangle = new List<Vector2F>
            {
                new Vector2F(0f, 0f), new Vector2F(10f, 0f), new Vector2F(10f, 10f), new Vector2F(0f, 0f),
                new Vector2F(0f, 0f)
            };
            Assert.True(SceneVectorTessellator.TryTessellate(closedTriangle, null, out SceneVectorMesh triangleMesh,
                out string error), error);
            Assert.Equal(50f, triangleMesh.ComputeArea(), 2);
            Assert.Equal(1, triangleMesh.TriangleCount);

            Assert.False(SceneVectorTessellator.TryTessellate(new List<Vector2F>
            {
                new Vector2F(0f, 0f), new Vector2F(5f, 0f), new Vector2F(0f, 0f)
            }, null, out _, out error));
            Assert.Contains("degenerate", error.ToLowerInvariant());
            Assert.False(SceneVectorTessellator.TryTessellate(new List<Vector2F>
            {
                new Vector2F(0f, 0f), new Vector2F(1f, 1f)
            }, null, out _, out error));
            Assert.Contains("three", error.ToLowerInvariant());

            List<Vector2F> outer = new List<Vector2F>
            {
                new Vector2F(0f, 0f), new Vector2F(20f, 0f), new Vector2F(20f, 20f), new Vector2F(0f, 20f)
            };
            List<IReadOnlyList<Vector2F>> holes = new List<IReadOnlyList<Vector2F>>
            {
                new List<Vector2F>
                {
                    new Vector2F(10f, 4f), new Vector2F(12f, 4f), new Vector2F(12f, 2f), new Vector2F(10f, 2f)
                },
                new List<Vector2F>
                {
                    new Vector2F(2f, 16f), new Vector2F(4f, 16f), new Vector2F(4f, 14f), new Vector2F(2f, 14f)
                }
            };
            Assert.True(SceneVectorTessellator.TryTessellate(outer, holes, out SceneVectorMesh holedMesh, out error),
                error);
            Assert.Equal(392f, holedMesh.ComputeArea(), 1);
            Assert.True(holedMesh.Validate(out error), error);

            Assert.False(SceneVectorTessellator.TryTessellate(outer,
                new List<IReadOnlyList<Vector2F>> { null }, out _, out error));
            Assert.Contains("Hole 0", error);
            Assert.False(SceneVectorTessellator.TryTessellate(outer, new List<IReadOnlyList<Vector2F>>
            {
                new List<Vector2F> { new Vector2F(3f, 3f), new Vector2F(7f, 3f), new Vector2F(3f, 3f) }
            }, out _, out error));
            Assert.Contains("Hole 0", error);
            Assert.False(SceneVectorTessellator.TryTessellate(outer, new List<IReadOnlyList<Vector2F>>
            {
                new List<Vector2F>
                {
                    new Vector2F(5f, 5f), new Vector2F(15f, 15f), new Vector2F(15f, 5f), new Vector2F(5f, 15f)
                }
            }, out _, out error));
            Assert.Contains("self-intersecting", error);
            Assert.False(SceneVectorTessellator.TryTessellate(outer, new List<IReadOnlyList<Vector2F>>
            {
                new List<Vector2F>
                {
                    new Vector2F(25f, 5f), new Vector2F(30f, 5f), new Vector2F(30f, 10f), new Vector2F(25f, 10f)
                }
            }, out _, out error));
            Assert.Contains("bridged", error);

            List<Vector2F> many = new List<Vector2F>();
            for (int i = 0; i < 257; i++)
            {
                double angle = i * System.Math.PI * 2.0 / 257.0;
                many.Add(new Vector2F((float)System.Math.Cos(angle) * 100f, (float)System.Math.Sin(angle) * 100f));
            }

            Assert.False(SceneVectorTessellator.TryTessellate(many, null, out _, out error));
            Assert.Contains("256", error);
            Assert.Equal(0f, SceneVectorTessellator.SignedArea(new List<Vector2F>()), 4);
        }

        /// <summary>
        /// Tests that vector mesh validation bounds and area branches
        /// </summary>
        [Fact]
        public void VectorMesh_ValidationBoundsAndAreaBranches()
        {
            SceneVectorMesh empty = new SceneVectorMesh();
            Assert.True(empty.Validate(out string error));
            Assert.Equal(string.Empty, error);
            Assert.Equal(0f, empty.GetBounds().Size.X, 4);
            Assert.Equal(0f, empty.GetBounds().Size.Y, 4);

            SceneVectorMesh triangle = new SceneVectorMesh();
            triangle.Vertices.Add(new Vector2F(0f, 0f));
            triangle.Vertices.Add(new Vector2F(4f, 0f));
            triangle.Vertices.Add(new Vector2F(0f, 3f));
            triangle.Indices.Add(0);
            triangle.Indices.Add(1);
            triangle.Indices.Add(2);
            Assert.Equal(1, triangle.TriangleCount);
            Assert.Equal(6f, triangle.ComputeArea(), 4);
            Bounds2D bounds = triangle.GetBounds();
            Assert.Equal(new Vector2F(0f, 0f), bounds.Min);
            Assert.Equal(new Vector2F(4f, 3f), bounds.Max);

            SceneVectorMesh wrongIndexCount = new SceneVectorMesh();
            wrongIndexCount.Vertices.Add(new Vector2F(0f, 0f));
            wrongIndexCount.Indices.Add(0);
            wrongIndexCount.Indices.Add(0);
            Assert.False(wrongIndexCount.Validate(out error));
            Assert.Contains("multiple of three", error);

            SceneVectorMesh nonFinite = new SceneVectorMesh();
            nonFinite.Vertices.Add(new Vector2F(float.NaN, 0f));
            Assert.False(nonFinite.Validate(out error));
            Assert.Contains("non-finite", error);

            SceneVectorMesh negativeIndex = new SceneVectorMesh();
            negativeIndex.Vertices.Add(new Vector2F(0f, 0f));
            negativeIndex.Indices.Add(-1);
            negativeIndex.Indices.Add(0);
            negativeIndex.Indices.Add(0);
            Assert.False(negativeIndex.Validate(out error));
            Assert.Contains("-1", error);
        }

        /// <summary>
        /// Tests that stroke invalid inputs join branches and dash edge cases
        /// </summary>
        [Fact]
        public void Stroke_InvalidInputsJoinBranchesAndDashEdgeCases()
        {
            List<Vector2F> segment = new List<Vector2F> { new Vector2F(0f, 0f), new Vector2F(10f, 0f) };
            SceneStrokeStyle style = new SceneStrokeStyle
            {
                Width = 4f, Join = SceneStrokeJoin.Round, Cap = SceneStrokeCap.Round
            };
            Assert.Equal(0, SceneVectorStroke.BuildMesh(null, false, style).TriangleCount);
            Assert.Equal(0, SceneVectorStroke.BuildMesh(new List<Vector2F> { new Vector2F(1f, 1f) }, false,
                style).TriangleCount);
            Assert.Equal(0, SceneVectorStroke.BuildMesh(segment, false, null).TriangleCount);
            Assert.Equal(0, SceneVectorStroke.BuildMesh(segment, false, new SceneStrokeStyle { Width = -2f })
                .TriangleCount);
            Assert.Equal(0, SceneVectorStroke.BuildMesh(
                new List<Vector2F> { new Vector2F(0f, 0f), new Vector2F(0f, 0f) }, false, style).TriangleCount);

            Vector2F parallel = SceneVectorStroke.ComputeJoinPoint(new Vector2F(1f, 2f), new Vector2F(1f, 0f),
                new Vector2F(1f, 0f), 2f, 4f, out bool parallelBevel);
            Assert.False(parallelBevel);
            Assert.Equal(1f, parallel.X, 3);
            Assert.Equal(4f, parallel.Y, 3);
            Vector2F opposite = SceneVectorStroke.ComputeJoinPoint(new Vector2F(0f, 0f), new Vector2F(1f, 0f),
                new Vector2F(-1f, 0f), 2f, 4f, out bool oppositeBevel);
            Assert.False(oppositeBevel);
            Assert.Equal(0f, opposite.X, 3);
            Assert.Equal(0f, opposite.Y, 3);
            Vector2F limited = SceneVectorStroke.ComputeJoinPoint(new Vector2F(0f, 0f), new Vector2F(1f, 0f),
                new Vector2F(0f, 1f), 5f, 0f, out bool limitedBevel);
            Assert.True(limitedBevel);
            Assert.Equal(5f, MathF.Sqrt(limited.X * limited.X + limited.Y * limited.Y), 3);

            List<List<Vector2F>> negativeOffset = SceneVectorStroke.BuildDashRuns(segment, false,
                new List<float> { 2f, 1f }, -1f);
            Assert.NotEmpty(negativeOffset);
            Assert.Equal(1f, negativeOffset[0][0].X, 3);
            Assert.Equal(3f, negativeOffset[0][negativeOffset[0].Count - 1].X, 3);
            Assert.NotEmpty(SceneVectorStroke.BuildDashRuns(
                new List<Vector2F> { new Vector2F(0f, 0f), new Vector2F(0f, 0f), new Vector2F(5f, 0f) }, false,
                new List<float> { 2f, 1f }, 0f));
            Assert.Empty(SceneVectorStroke.BuildDashRuns(new List<Vector2F> { new Vector2F(0f, 0f) }, false,
                new List<float> { 1f, 1f }, 0f));
            Assert.Empty(SceneVectorStroke.BuildDashRuns(
                new List<Vector2F> { new Vector2F(0f, 0f), new Vector2F(0.5f, 0f) }, false,
                new List<float> { 1f, 1f }, 1f));
            Assert.NotEmpty(SceneVectorStroke.BuildDashRuns(segment, false, new List<float> { 0f, 0.5f }, 0f));

            SceneStrokeStyle dashed = new SceneStrokeStyle { Width = 2f };
            dashed.DashPattern.Add(3f);
            dashed.DashPattern.Add(2f);
            dashed.DashOffset = 0.5f;
            SceneVectorMesh dashMesh = SceneVectorStroke.BuildMesh(segment, false, dashed);
            Assert.True(dashMesh.Validate(out string error), error);
            Assert.True(dashMesh.TriangleCount > 0);

            List<Vector2F> square = new List<Vector2F>
            {
                new Vector2F(0f, 0f), new Vector2F(10f, 0f), new Vector2F(10f, 10f), new Vector2F(0f, 10f)
            };
            SceneStrokeStyle bevel = new SceneStrokeStyle
            {
                Width = 2f, Join = SceneStrokeJoin.Bevel, Cap = SceneStrokeCap.Square
            };
            Assert.True(SceneVectorStroke.BuildMesh(square, true, bevel).Validate(out error), error);
        }

        /// <summary>
        /// Tests that sampler and follower zero length reverse negative and loop edges
        /// </summary>
        [Fact]
        public void SamplerAndFollower_ZeroLengthReverseNegativeAndLoopEdges()
        {
            Assert.Throws<ArgumentNullException>(() => new SceneVectorPathFollower(null));
            SceneVectorPathSampler empty = new SceneVectorPathSampler(new List<Vector2F>(), false);
            Assert.Equal(0f, empty.TotalLength, 4);
            Assert.False(empty.TrySample(0f, out _, out _));
            SceneVectorPathSampler single = new SceneVectorPathSampler(
                new List<Vector2F> { new Vector2F(5f, 5f) }, false);
            Assert.Equal(0f, single.TotalLength, 4);
            Assert.False(single.TrySample(1f, out _, out _));

            SceneVectorPathSampler duplicate = new SceneVectorPathSampler(
                new List<Vector2F> { new Vector2F(0f, 0f), new Vector2F(0f, 0f), new Vector2F(3f, 0f), new Vector2F(0f, 0f) },
                false);
            Assert.Equal(6f, duplicate.TotalLength, 3);
            Assert.True(duplicate.TrySample(3f, out Vector2F atThree, out Vector2F tangentForward));
            Assert.Equal(new Vector2F(3f, 0f), atThree);
            Assert.Equal(new Vector2F(1f, 0f), tangentForward);
            Assert.True(duplicate.TrySample(4f, out Vector2F reversed, out Vector2F tangentBack));
            Assert.Equal(new Vector2F(2f, 0f), reversed);
            Assert.Equal(new Vector2F(-1f, 0f), tangentBack);
            Assert.True(duplicate.TrySample(100f, out Vector2F clampedEnd, out Vector2F clampedTangent));
            Assert.Equal(new Vector2F(0f, 0f), clampedEnd);
            Assert.Equal(new Vector2F(-1f, 0f), clampedTangent);

            SceneVectorPathSampler closed = new SceneVectorPathSampler(new List<Vector2F>
            {
                new Vector2F(0f, 0f), new Vector2F(4f, 0f), new Vector2F(4f, 3f)
            }, true);
            Assert.True(closed.Closed);
            Assert.Equal(12f, closed.TotalLength, 3);
            Assert.True(closed.TrySample(12f, out Vector2F wrappedStart, out Vector2F wrappedTangent));
            Assert.Equal(new Vector2F(0f, 0f), wrappedStart);
            Assert.Equal(new Vector2F(1f, 0f), wrappedTangent);
            Assert.True(closed.TrySample(-1f, out Vector2F negative, out Vector2F negativeTangent));
            Assert.Equal(0.8f, negative.X, 3);
            Assert.Equal(0.6f, negative.Y, 3);
            Assert.Equal(-0.8f, negativeTangent.X, 3);
            Assert.Equal(-0.6f, negativeTangent.Y, 3);
            SceneVectorPathSampler alreadyClosed = new SceneVectorPathSampler(new List<Vector2F>
            {
                new Vector2F(0f, 0f), new Vector2F(3f, 0f), new Vector2F(0f, 0f)
            }, true);
            Assert.Equal(6f, alreadyClosed.TotalLength, 3);

            SceneVectorPathSampler line = new SceneVectorPathSampler(
                new List<Vector2F> { new Vector2F(0f, 0f), new Vector2F(10f, 0f) }, false);
            SceneVectorPathFollower zeroSpeed = new SceneVectorPathFollower(line, -5f);
            Assert.Equal(0f, zeroSpeed.Speed, 4);
            zeroSpeed.Speed = -3f;
            zeroSpeed.Advance(1f);
            Assert.Equal(0f, zeroSpeed.Distance, 3);
            Assert.False(zeroSpeed.ReachedEnd);
            Assert.Equal(new Vector2F(0f, 0f), zeroSpeed.Position);
            Assert.Equal(new Vector2F(1f, 0f), zeroSpeed.Tangent);

            SceneVectorPathFollower invalidDelta = new SceneVectorPathFollower(line, 10f);
            invalidDelta.Advance(float.NaN);
            invalidDelta.Advance(0f);
            invalidDelta.Advance(-1f);
            Assert.Equal(0f, invalidDelta.Distance, 3);
            Assert.False(invalidDelta.ReachedEnd);

            SceneVectorPathFollower zeroLength = new SceneVectorPathFollower(new SceneVectorPathSampler(
                new List<Vector2F> { new Vector2F(1f, 1f) }, false), 10f);
            zeroLength.Advance(1f);
            Assert.True(zeroLength.ReachedEnd);
            Assert.Equal(0f, zeroLength.Distance, 3);

            SceneVectorPathFollower looping = new SceneVectorPathFollower(closed, 1f);
            looping.Advance(closed.TotalLength * 2f + 5f);
            Assert.False(looping.ReachedEnd);
            Assert.Equal(5f, looping.Distance, 2);
        }

        /// <summary>
        /// Tests that nav grid constructor validation bounds costs and versioning
        /// </summary>
        [Fact]
        public void NavGrid_ConstructorValidationBoundsCostsAndVersioning()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SceneNavGrid(0, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SceneNavGrid(2, 0));
            SceneNavGrid grid = new SceneNavGrid(2, 2, 0f, 5f, -3f);
            Assert.Equal(2, grid.Width);
            Assert.Equal(2, grid.Height);
            Assert.Equal(1f, grid.CellSize, 4);
            Assert.Equal(5f, grid.OriginX, 4);
            Assert.Equal(-3f, grid.OriginY, 4);
            Assert.Equal(0, grid.Version);
            Assert.Equal(new Vector2F(5.5f, -2.5f), grid.CellToWorldCenter(0, 0));
            Assert.Equal((0, 0), grid.WorldToCell(new Vector2F(5.5f, -2.5f)));
            Assert.Equal((-1, -1), grid.WorldToCell(new Vector2F(4.9f, -3.1f)));

            Assert.True(grid.InBounds(0, 0));
            Assert.True(grid.InBounds(1, 1));
            Assert.False(grid.InBounds(-1, 0));
            Assert.False(grid.InBounds(0, -1));
            Assert.False(grid.InBounds(2, 0));
            Assert.False(grid.InBounds(0, 2));
            Assert.True(grid.IsBlocked(-1, 0));
            Assert.True(grid.IsBlocked(2, 1));
            Assert.False(grid.IsBlocked(0, 0));
            Assert.Equal(float.PositiveInfinity, grid.GetCost(-1, 0));
            Assert.Equal(float.PositiveInfinity, grid.GetCost(0, 2));
            Assert.Equal(1f, grid.GetCost(0, 0), 4);

            Assert.False(grid.SetBlocked(-1, 0, true));
            Assert.Equal(0, grid.Version);
            Assert.False(grid.SetBlocked(0, 0, false));
            Assert.Equal(0, grid.Version);
            Assert.True(grid.SetBlocked(0, 0, true));
            Assert.Equal(1, grid.Version);
            Assert.True(grid.IsBlocked(0, 0));
            Assert.False(grid.SetBlocked(0, 0, true));
            Assert.Equal(1, grid.Version);
            Assert.True(grid.SetBlocked(0, 0, false));
            Assert.Equal(2, grid.Version);

            Assert.False(grid.SetCost(2, 0, 5f));
            Assert.Equal(2, grid.Version);
            Assert.False(grid.SetCost(0, 0, float.NaN));
            Assert.False(grid.SetCost(0, 0, 0f));
            Assert.False(grid.SetCost(0, 0, -4f));
            Assert.Equal(2, grid.Version);
            Assert.Equal(1f, grid.GetCost(0, 0), 4);
            Assert.True(grid.SetCost(0, 0, 0.0000001f));
            Assert.Equal(3, grid.Version);
            Assert.InRange(grid.GetCost(0, 0), 0.00009f, 0.00011f);
            Assert.False(grid.SetCost(0, 0, 0.0000001f));
            Assert.True(grid.SetCost(0, 0, 3f));
            Assert.Equal(4, grid.Version);
            Assert.Equal(3f, grid.GetCost(0, 0), 3);
            Assert.False(grid.SetCost(0, 0, 3.000001f));
            Assert.Equal(4, grid.Version);
        }

        /// <summary>
        /// Tests that nav grid path options partial paths and world queries
        /// </summary>
        [Fact]
        public void NavGrid_PathOptionsPartialPathsAndWorldQueries()
        {
            SceneNavGrid grid = new SceneNavGrid(2, 2);
            Assert.True(grid.TryFindPath(0, 0, 1, 1, null, out SceneNavPath path, out string error), error);
            Assert.True(path.Success);
            Assert.False(path.Partial);
            Assert.Equal(grid.Version, path.Version);
            Assert.Equal(1.41421356f, path.Cost, 3);

            Assert.True(grid.TryFindPath(1, 1, 1, 1, null, out SceneNavPath same, out error), error);
            Assert.True(same.Success);
            Assert.Single(same.Points);
            Assert.Single(same.Cells);
            Assert.Equal(0f, same.Cost, 4);
            Assert.Equal(0, same.ExpandedNodes);

            Assert.True(grid.TryFindPath(0, 0, 1, 1,
                new SceneNavPathOptions { HeuristicWeight = 0.5f }, out SceneNavPath weighted, out error), error);
            Assert.Equal(1.41421356f, weighted.Cost, 3);

            Assert.False(grid.TryFindPath(0, 0, 1, 1,
                new SceneNavPathOptions { HeuristicWeight = float.NaN }, out SceneNavPath badHeuristic, out error));
            Assert.Contains("admissible", error);
            Assert.Contains("admissible", badHeuristic.Error);
            Assert.False(grid.TryFindPath(0, 0, 1, 1, new SceneNavPathOptions { HeuristicWeight = 0f }, out _, out error));
            Assert.Contains("admissible", error);
            Assert.False(grid.TryFindPath(0, 0, 1, 1, new SceneNavPathOptions { HeuristicWeight = -1f }, out _, out error));
            Assert.Contains("admissible", error);
            Assert.False(grid.TryFindPath(0, 0, 1, 1, new SceneNavPathOptions { MaxExpansions = 0 },
                out SceneNavPath badBudget, out error));
            Assert.Contains("MaxExpansions", error);
            Assert.Contains("MaxExpansions", badBudget.Error);

            Assert.False(grid.TryFindPath(-1, 0, 1, 1, null, out SceneNavPath outsideStart, out error));
            Assert.Contains("Start cell is outside", error);
            Assert.Contains("outside", outsideStart.Error);
            grid.SetBlocked(0, 0, true);
            Assert.False(grid.TryFindPath(0, 0, 1, 1, null, out SceneNavPath blockedStart, out error));
            Assert.Contains("Start cell is blocked", error);
            grid.SetBlocked(0, 0, false);
            grid.SetBlocked(1, 1, true);
            Assert.False(grid.TryFindPath(0, 0, 1, 1, null, out SceneNavPath blockedGoal, out error));
            Assert.Contains("Goal cell is blocked", error);
            Assert.False(grid.TryFindPath(0, 0, 5, 5, null, out _, out error));
            Assert.Contains("Goal cell is outside", error);

            Assert.False(grid.TryFindPath(0, 0, 1, 1, new SceneNavPathOptions { AllowPartial = true },
                out SceneNavPath partial, out error));
            Assert.True(partial.Partial);
            Assert.False(partial.Success);
            Assert.Single(partial.Points);
            Assert.Equal(grid.CellToWorldCenter(0, 0), partial.Points[0]);
            Assert.Contains("Partial path returned", partial.Error);

            grid.SetBlocked(0, 0, true);
            Assert.False(grid.TryFindPath(0, 0, 1, 1, new SceneNavPathOptions { AllowPartial = true },
                out SceneNavPath blockedPartial, out error));
            Assert.False(blockedPartial.Partial);
            Assert.Empty(blockedPartial.Points);

            SceneNavGrid corridor = new SceneNavGrid(3, 1);
            corridor.SetBlocked(1, 0, true);
            Assert.False(corridor.TryFindPath(0, 0, 2, 0, new SceneNavPathOptions { AllowPartial = true },
                out SceneNavPath noPartial, out error));
            Assert.False(noPartial.Partial);
            Assert.Contains("unreachable", error, StringComparison.OrdinalIgnoreCase);

            SceneNavGrid worldGrid = new SceneNavGrid(3, 3, 10f, 100f, 200f);
            Vector2F startWorld = worldGrid.CellToWorldCenter(0, 0);
            Vector2F goalWorld = worldGrid.CellToWorldCenter(2, 2);
            Assert.True(worldGrid.TryFindPathWorld(startWorld, goalWorld, null, out SceneNavPath worldPath, out error),
                error);
            Assert.Equal((0, 0), worldPath.Cells[0]);
            Assert.Equal((2, 2), worldPath.Cells[worldPath.Cells.Count - 1]);
            Assert.Equal(startWorld, worldPath.Points[0]);
            Assert.Equal(goalWorld, worldPath.Points[worldPath.Points.Count - 1]);
        }

        /// <summary>
        /// Tests that nav grid tile map build errors erosion costs and negative chunks
        /// </summary>
        [Fact]
        public void NavGrid_TileMapBuildErrorsErosionCostsAndNegativeChunks()
        {
            TileSet set = CreateTileSet();
            Assert.False(SceneNavGrid.TryBuildFromTileMap(null, 0, out SceneNavGrid nullGrid, out string error));
            Assert.Null(nullGrid);
            Assert.Contains("null or has no tileset", error);
            TileMap nullSet = new TileMap { TileSet = null };
            nullSet.AddLayer("Ground");
            Assert.False(SceneNavGrid.TryBuildFromTileMap(nullSet, 0, out _, out error));
            Assert.Contains("null or has no tileset", error);
            TileMap noLayers = new TileMap { TileSet = set };
            Assert.False(SceneNavGrid.TryBuildFromTileMap(noLayers, 0, out _, out error));
            Assert.Contains("not found", error);
            TileMap emptyLayerMap = CreateTileMap(set, 4);
            Assert.False(SceneNavGrid.TryBuildFromTileMap(emptyLayerMap, 0, out _, out error));
            Assert.Contains("no tiles", error);

            TileMap map = CreateTileMap(set, 4);
            map.SetTile(0, 0, 0, 1);
            map.SetTile(0, 1, 0, 2);
            map.SetTile(0, 2, 0, 3);
            map.SetTile(0, 3, 0, 4);
            map.SetTile(0, 0, 1, 1);
            Assert.True(SceneNavGrid.TryBuildFromTileMap(map, 0, out SceneNavGrid grid, out error), error);
            Assert.Same(map, grid.SourceMap);
            Assert.Equal(0, grid.MapOriginX);
            Assert.Equal(0, grid.MapOriginY);
            Assert.Equal(4, grid.Width);
            Assert.Equal(4, grid.Height);
            Assert.False(grid.IsBlocked(0, 0));
            Assert.True(grid.IsBlocked(1, 0));
            Assert.True(grid.IsBlocked(2, 0));
            Assert.False(grid.IsBlocked(3, 0));
            Assert.Equal(3f, grid.GetCost(3, 0), 3);
            Assert.Equal(1f, grid.GetCost(0, 0), 3);
            Assert.False(grid.IsBlocked(0, 1));
            Assert.Equal(1f, grid.GetCost(0, 1), 3);
            Vector2F mapCenter = map.CellToWorldCenter(3, 0);
            Assert.Equal((3, 0), grid.WorldToCell(mapCenter));
            Assert.Equal(mapCenter, grid.CellToWorldCenter(3, 0));

            TileMap negative = CreateTileMap(set, 2);
            negative.SetTile(0, -1, -1, 1);
            Assert.True(SceneNavGrid.TryBuildFromTileMap(negative, 0, out SceneNavGrid negativeGrid, out error), error);
            Assert.Equal(-2, negativeGrid.MapOriginX);
            Assert.Equal(-2, negativeGrid.MapOriginY);
            Assert.Equal(2, negativeGrid.Width);
            Assert.Equal(2, negativeGrid.Height);
            Vector2F negativeCenter = negative.CellToWorldCenter(-1, -1);
            Assert.Equal(new Vector2F(-16f, -16f), negativeCenter);
            Assert.Equal(negativeCenter, negativeGrid.CellToWorldCenter(1, 1));
            Assert.Equal((1, 1), negativeGrid.WorldToCell(negativeCenter));

            TileMap full = CreateTileMap(set, 4);
            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    full.SetTile(0, x, y, 1);
                }
            }

            Assert.True(SceneNavGrid.TryBuildFromTileMap(full, 0, out SceneNavGrid eroded, out error, 1), error);
            Assert.Equal(4, eroded.Width);
            Assert.Equal(4, eroded.Height);
            Assert.True(eroded.IsBlocked(0, 0));
            Assert.True(eroded.IsBlocked(3, 3));
            Assert.False(eroded.IsBlocked(1, 1));
            Assert.False(eroded.IsBlocked(2, 2));
            Assert.Equal(32f, eroded.CellSize, 3);
        }

        /// <summary>
        /// Tests that nav adapter sync failures revisions layer radius and stale version
        /// </summary>
        [Fact]
        public void NavAdapter_SyncFailuresRevisionsLayerRadiusAndStaleVersion()
        {
            SceneTileNavAdapter adapter = new SceneTileNavAdapter();
            Assert.False(adapter.Sync(null, 0, out int version, out string error));
            Assert.Equal(0, version);
            Assert.Contains("null", error);
            Assert.Null(adapter.Grid);
            Assert.Equal(0, adapter.RebuildCount);

            TileSet set = CreateTileSet();
            TileMap map = CreateTileMap(set, 1);
            map.SetTile(0, 0, 0, 1);
            Assert.True(adapter.Sync(map, 0, out version, out error), error);
            Assert.Equal(0, version);
            Assert.Equal(1, adapter.RebuildCount);
            Assert.NotNull(adapter.Grid);
            Assert.True(adapter.Grid.SetBlocked(0, 0, true));
            Assert.Equal(1, adapter.Grid.Version);
            Assert.True(adapter.Sync(map, 0, out version, out error), error);
            Assert.Equal(1, version);
            Assert.Equal(1, adapter.RebuildCount);

            SceneNavGrid previous = adapter.Grid;
            map.AddLayer("Second");
            Assert.False(adapter.Sync(map, 1, out version, out error));
            Assert.Contains("no tiles", error);
            Assert.Equal(0, version);
            Assert.Equal(1, adapter.RebuildCount);
            Assert.Same(previous, adapter.Grid);
            Assert.True(adapter.Sync(map, 0, out version, out error), error);
            Assert.Equal(0, version);
            Assert.Equal(2, adapter.RebuildCount);
            Assert.NotSame(previous, adapter.Grid);

            Assert.True(adapter.Sync(map, 0, out version, out error, 1), error);
            Assert.Equal(0, version);
            Assert.Equal(3, adapter.RebuildCount);
            Assert.True(adapter.Grid.IsBlocked(0, 0));
        }

        /// <summary>
        /// Tests that nav agent waypoint skip replan cooldown and failure modes
        /// </summary>
        [Fact]
        public void NavAgent_WaypointSkipReplanCooldownAndFailureModes()
        {
            SceneNavGrid grid = new SceneNavGrid(3, 1);
            SceneNavAgent agent = new SceneNavAgent
            {
                Position = grid.CellToWorldCenter(0, 0),
                MaxSpeed = 10f,
                Acceleration = 100f,
                ArrivalRadius = 0.01f,
                SlowdownRadius = 0f
            };
            Assert.True(agent.SetDestination(grid, grid.CellToWorldCenter(2, 0),
                new SceneNavPathOptions { AllowDiagonal = false }, out string error), error);
            Assert.NotNull(agent.Path);
            Assert.False(agent.Failed);
            Assert.False(agent.Reached);
            Assert.Equal(1, agent.WaypointIndex);
            Assert.Equal(0f, agent.ReplanTimer, 3);

            agent.Position = new Vector2F(agent.Path.Points[1].X - 0.2f, agent.Path.Points[1].Y);
            agent.Advance(0.1f, grid);
            Assert.Equal(2, agent.WaypointIndex);
            Assert.False(agent.Reached);
            Assert.True(agent.DesiredVelocity.X > 0f);
            Assert.True(agent.Position.X > 1.3f);

            SceneNavGrid replanGrid = new SceneNavGrid(3, 2);
            SceneNavAgent replanner = new SceneNavAgent
            {
                Position = replanGrid.CellToWorldCenter(0, 0),
                MaxSpeed = 0f,
                Acceleration = 0f,
                ReplanCooldown = 10f
            };
            Assert.True(replanner.SetDestination(replanGrid, replanGrid.CellToWorldCenter(2, 0), null,
                out error), error);
            replanGrid.SetBlocked(2, 1, true);
            replanner.Advance(0.1f, replanGrid);
            Assert.Equal(1, replanner.Path.Version);
            Assert.Equal(10f, replanner.ReplanTimer, 3);
            Assert.False(replanner.Failed);
            replanGrid.SetBlocked(2, 1, false);
            replanner.Advance(0.1f, replanGrid);
            Assert.Equal(1, replanner.Path.Version);
            Assert.Equal(9.9f, replanner.ReplanTimer, 2);
            replanner.Advance(10f, replanGrid);
            Assert.Equal(2, replanner.Path.Version);
            Assert.Equal(10f, replanner.ReplanTimer, 2);

            SceneNavGrid unreachable = new SceneNavGrid(3, 1);
            unreachable.SetBlocked(1, 0, true);
            SceneNavAgent blocked = new SceneNavAgent { Position = unreachable.CellToWorldCenter(0, 0) };
            Assert.False(blocked.SetDestination(unreachable, unreachable.CellToWorldCenter(2, 0), null,
                out error));
            Assert.True(blocked.Failed);
            Assert.NotNull(blocked.Path);
            Assert.False(blocked.Path.Success);
            Assert.False(blocked.Path.Partial);

            SceneNavGrid partialGrid = new SceneNavGrid(5, 1);
            SceneNavAgent partialAgent = new SceneNavAgent { Position = partialGrid.CellToWorldCenter(0, 0) };
            Assert.False(partialAgent.SetDestination(partialGrid, partialGrid.CellToWorldCenter(4, 0),
                new SceneNavPathOptions { MaxExpansions = 2, AllowPartial = true }, out error));
            Assert.NotNull(partialAgent.Path);
            Assert.True(partialAgent.Path.Partial);
            Assert.False(partialAgent.Path.Success);
            Assert.False(partialAgent.Failed);
            Assert.Equal(1, partialAgent.WaypointIndex);
            Assert.NotEmpty(partialAgent.Path.Points);

            SceneNavGrid doneGrid = new SceneNavGrid(2, 2);
            SceneNavAgent doneAgent = new SceneNavAgent { Position = doneGrid.CellToWorldCenter(1, 1) };
            Assert.True(doneAgent.SetDestination(doneGrid, doneGrid.CellToWorldCenter(1, 1), null,
                out error), error);
            Assert.Equal(0, doneAgent.WaypointIndex);
            doneAgent.Advance(0.1f, doneGrid);
            Assert.True(doneAgent.Reached);
            Assert.Equal(default, doneAgent.DesiredVelocity);

            SceneNavGrid slowGrid = new SceneNavGrid(2, 1);
            SceneNavAgent frozen = new SceneNavAgent
            {
                Position = slowGrid.CellToWorldCenter(0, 0),
                MaxSpeed = 100f,
                Acceleration = 0f,
                ArrivalRadius = 0.01f,
                SlowdownRadius = 0f
            };
            Assert.True(frozen.SetDestination(slowGrid, slowGrid.CellToWorldCenter(1, 0),
                new SceneNavPathOptions { AllowDiagonal = false }, out error), error);
            frozen.Advance(1f, slowGrid);
            Assert.Equal(slowGrid.CellToWorldCenter(0, 0), frozen.Position);
            Assert.Equal(default, frozen.DesiredVelocity);
            Assert.False(frozen.Reached);

            SceneNavAgent idle = new SceneNavAgent { Position = new Vector2F(5f, 6f) };
            idle.Advance(1f, null);
            Assert.Equal(new Vector2F(5f, 6f), idle.Position);
            Assert.Equal(default, idle.DesiredVelocity);
            idle.Advance(1f, doneGrid);
            idle.Advance(float.NaN, doneGrid);
            idle.Advance(0f, doneGrid);
            idle.Advance(-2f, doneGrid);
            Assert.Equal(new Vector2F(5f, 6f), idle.Position);
            Assert.Equal(default, idle.DesiredVelocity);
        }

        /// <summary>
        /// Tests that nav queries and steering zero distance and ordering edges
        /// </summary>
        [Fact]
        public void NavQueries_And_Steering_ZeroDistanceAndOrderingEdges()
        {
            SceneNavGrid grid = new SceneNavGrid(3, 3);
            Assert.False(SceneNavQueries.HasLineOfSight(null, default, default));
            Assert.True(SceneNavQueries.HasLineOfSight(grid, grid.CellToWorldCenter(0, 0),
                grid.CellToWorldCenter(0, 0)));
            Assert.True(SceneNavQueries.HasLineOfSight(grid, grid.CellToWorldCenter(0, 0),
                grid.CellToWorldCenter(2, 0)));
            Assert.False(SceneNavQueries.HasLineOfSight(grid, new Vector2F(-5f, -5f),
                grid.CellToWorldCenter(0, 0)));
            grid.SetBlocked(1, 1, true);
            Assert.False(SceneNavQueries.HasLineOfSight(grid, grid.CellToWorldCenter(0, 0),
                grid.CellToWorldCenter(2, 2)));
            Assert.False(SceneNavQueries.HasLineOfSight(grid, grid.CellToWorldCenter(1, 1),
                grid.CellToWorldCenter(2, 2)));
            grid.SetBlocked(1, 1, false);

            Vector2F center = grid.CellToWorldCenter(1, 1);
            List<(int X, int Y)> radiusResults = SceneNavQueries.QueryRadius(grid, center, 1.2f, 100);
            Assert.Equal(5, radiusResults.Count);
            Assert.Equal((1, 1), radiusResults[0]);
            Assert.Equal((1, 0), radiusResults[1]);
            Assert.Equal((0, 1), radiusResults[2]);
            Assert.Equal((2, 1), radiusResults[3]);
            Assert.Equal((1, 2), radiusResults[4]);
            Assert.Equal(2, SceneNavQueries.QueryRadius(grid, center, 1.2f, 2).Count);
            Assert.Single(SceneNavQueries.QueryRadius(grid, center, 0f, 10));
            Assert.Empty(SceneNavQueries.QueryRadius(null, center, 1f));
            Assert.Empty(SceneNavQueries.QueryRadius(grid, center, -1f));
            Assert.Empty(SceneNavQueries.QueryRadius(grid, center, 1f, 0));

            grid.SetBlocked(1, 1, true);
            Assert.True(SceneNavQueries.TryNearestOpen(grid, center, 1, out int nearestX, out int nearestY));
            Assert.Equal(1, nearestX);
            Assert.Equal(0, nearestY);
            Assert.False(SceneNavQueries.TryNearestOpen(grid, center, 0, out int failX, out int failY));
            Assert.Equal(0, failX);
            Assert.Equal(0, failY);
            Assert.False(SceneNavQueries.TryNearestOpen(null, center, 5, out _, out _));
            SceneNavGrid sealedGrid = new SceneNavGrid(2, 1);
            sealedGrid.SetBlocked(0, 0, true);
            sealedGrid.SetBlocked(1, 0, true);
            Assert.False(SceneNavQueries.TryNearestOpen(sealedGrid, new Vector2F(0.5f, 0.5f), 5, out _, out _));
            Assert.True(SceneNavQueries.TryNearestOpen(grid, new Vector2F(-0.1f, -0.1f), 2, out int outsideX,
                out int outsideY));
            Assert.Equal(0, outsideX);
            Assert.Equal(0, outsideY);
            Assert.False(SceneNavQueries.TryNearestOpen(grid, new Vector2F(-0.1f, -0.1f), 0, out _, out _));

            Assert.Equal(new Vector2F(-3f, -4f),
                SceneNavSteering.Seek(new Vector2F(1f, 1f), new Vector2F(1f, 1f), new Vector2F(3f, 4f), 10f, 100f));
            Assert.Equal(default,
                SceneNavSteering.Seek(new Vector2F(0f, 0f), new Vector2F(10f, 0f), default, 10f, 0f));
            Assert.Equal(default,
                SceneNavSteering.Arrival(new Vector2F(2f, 2f), new Vector2F(2f, 2f), default, 10f, 5f, 100f));
            Vector2F arrivalNoSlowdown = SceneNavSteering.Arrival(new Vector2F(0f, 0f), new Vector2F(100f, 0f),
                default, 10f, 0f, 5f);
            Assert.Equal(5f, arrivalNoSlowdown.X, 3);
            Assert.Equal(0f, arrivalNoSlowdown.Y, 3);
            Assert.Equal(default, SceneNavSteering.Separation(new Vector2F(0f, 0f), null, 5f, 10f));
            Assert.Equal(default, SceneNavSteering.Separation(new Vector2F(0f, 0f), new List<Vector2F>
            {
                new Vector2F(0f, 0f), new Vector2F(100f, 0f)
            }, 5f, 10f));
            Assert.Equal(default, SceneNavSteering.Separation(new Vector2F(0f, 0f), new List<Vector2F>
            {
                new Vector2F(1f, 0f), new Vector2F(-1f, 0f)
            }, 5f, 10f));
            Vector2F separated = SceneNavSteering.Separation(new Vector2F(0f, 0f),
                new List<Vector2F> { new Vector2F(1f, 0f) }, 2f, 10f);
            Assert.Equal(-10f, separated.X, 3);
            Assert.Equal(0f, separated.Y, 3);
        }

        /// <summary>
        /// Tests that nav mesh polygon validation bounds and clear edges
        /// </summary>
        [Fact]
        public void NavMesh_PolygonValidationBoundsAndClearEdges()
        {
            SceneNavPolygon empty = new SceneNavPolygon(7, null, -1f);
            Assert.Equal(7, empty.Id);
            Assert.Equal(1f, empty.Cost, 3);
            Assert.Empty(empty.Vertices);
            Assert.False(empty.Contains(new Vector2F(1f, 1f)));
            Assert.Equal(new Vector2F(3f, 4f), empty.ClosestPoint(new Vector2F(3f, 4f)));
            Assert.Equal(0f, empty.Bounds.Size.X, 4);
            Assert.Equal(0f, empty.Centroid.X, 4);
            Assert.Equal(1f, new SceneNavPolygon(8, new List<Vector2F>(), float.NaN).Cost, 3);
            Assert.Equal(2.5f, new SceneNavPolygon(9, new List<Vector2F>(), 2.5f).Cost, 3);

            SceneNavPolygon triangle = new SceneNavPolygon(1, new List<Vector2F>
            {
                new Vector2F(0f, 0f), new Vector2F(4f, 0f), new Vector2F(0f, 4f)
            });
            Assert.Equal(new Vector2F(0f, 0f), triangle.Bounds.Min);
            Assert.Equal(new Vector2F(4f, 4f), triangle.Bounds.Max);
            Assert.Equal(4f / 3f, triangle.Centroid.X, 3);
            Assert.Equal(4f / 3f, triangle.Centroid.Y, 3);
            Assert.True(triangle.Contains(new Vector2F(1f, 1f)));
            Assert.True(triangle.Contains(new Vector2F(2f, 0f)));
            Assert.True(triangle.Contains(new Vector2F(0f, 0f)));
            Assert.False(triangle.Contains(new Vector2F(3f, 3f)));
            Assert.False(triangle.Contains(new Vector2F(-1f, 0f)));
            Assert.Equal(new Vector2F(1f, 1f), triangle.ClosestPoint(new Vector2F(1f, 1f)));
            Assert.Equal(new Vector2F(4f, 0f), triangle.ClosestPoint(new Vector2F(5f, 0f)));
            SceneNavPolygon degenerate = new SceneNavPolygon(2, new List<Vector2F>
            {
                new Vector2F(0f, 0f), new Vector2F(0f, 0f), new Vector2F(0f, 0f)
            });
            Assert.Equal(new Vector2F(0f, 0f), degenerate.ClosestPoint(new Vector2F(5f, 5f)));

            SceneNavMesh mesh = new SceneNavMesh();
            mesh.Clear();
            Assert.Equal(0, mesh.Version);
            Assert.False(mesh.TryAddPolygon(null, out SceneNavPolygon rejected));
            Assert.Null(rejected);
            Assert.Null(mesh.AddPolygon((Vector2F[])null));
            Assert.Null(mesh.AddPolygon(new Vector2F()));
            Assert.Null(mesh.AddPolygon(new Vector2F(0f, 0f), new Vector2F(1f, 0f), new Vector2F(2f, 0f)));
            Assert.Null(mesh.AddPolygon(new Vector2F(0f, 0f), new Vector2F(1f, 0f),
                new Vector2F(float.PositiveInfinity, 1f)));
            Assert.Null(mesh.AddRectangle(0f, 0f, 0f, 0f));
            Assert.Equal(0, mesh.PolygonCount);
            Assert.Equal(0, mesh.Version);

            List<Vector2F> duplicateVertices = new List<Vector2F>
            {
                new Vector2F(0f, 0f), new Vector2F(10f, 0f), new Vector2F(10f, 0f), new Vector2F(10f, 10f),
                new Vector2F(0f, 10f), new Vector2F(0f, 0f)
            };
            Assert.True(mesh.TryAddPolygon(duplicateVertices, out SceneNavPolygon square), "cleaned square");
            Assert.NotNull(square);
            Assert.Equal(1, square.Id);
            Assert.Equal(4, square.Vertices.Count);
            Assert.Equal(1f, square.Cost, 3);
            Assert.Equal(1, mesh.Version);
            List<Vector2F> clockwise = new List<Vector2F>
            {
                new Vector2F(20f, 0f), new Vector2F(20f, 10f), new Vector2F(30f, 10f), new Vector2F(30f, 0f)
            };
            Assert.True(mesh.TryAddPolygon(clockwise, out SceneNavPolygon clockwisePoly, 4f), "clockwise polygon");
            Assert.Equal(2, clockwisePoly.Id);
            Assert.Equal(4f, clockwisePoly.Cost, 3);
            Assert.True(clockwisePoly.Contains(new Vector2F(25f, 5f)));
            Assert.Equal(2, mesh.PolygonCount);
            Assert.Equal(2, mesh.Version);
            Assert.Equal(2, mesh.FindPolygon(new Vector2F(25f, 5f)));
            Assert.Equal(1, mesh.FindPolygon(new Vector2F(0f, 0f)));
            mesh.Clear();
            Assert.Equal(0, mesh.PolygonCount);
            Assert.Equal(3, mesh.Version);
            mesh.Clear();
            Assert.Equal(3, mesh.Version);
        }

        /// <summary>
        /// Tests that nav mesh paths partial edges costs budget snapping and unreachable
        /// </summary>
        [Fact]
        public void NavMesh_PathsPartialEdgesCostsBudgetSnappingAndUnreachable()
        {
            SceneNavMesh mesh = new SceneNavMesh();
            mesh.AddRectangle(0f, 0f, 100f, 100f);
            mesh.AddRectangle(100f, 50f, 100f, 100f);
            Vector2F start = new Vector2F(50f, 50f);
            Vector2F goal = new Vector2F(150f, 120f);
            Assert.True(mesh.TryFindPath(start, goal, out SceneNavMeshPath partialEdgePath, out string error), error);
            Assert.True(partialEdgePath.Success);
            Assert.Equal(2, partialEdgePath.PolygonIds.Count);
            Assert.Equal(start, partialEdgePath.Points[0]);
            Assert.Equal(goal, partialEdgePath.Points[partialEdgePath.Points.Count - 1]);
            Assert.Equal(mesh.Version, partialEdgePath.Version);
            Assert.True(partialEdgePath.Length >= 122f);

            Assert.True(mesh.TryFindPath(new Vector2F(20f, 20f), new Vector2F(20f, 20f),
                out SceneNavMeshPath zeroPath, out error), error);
            Assert.Single(zeroPath.Points);
            Assert.Single(zeroPath.PolygonIds);
            Assert.Equal(0f, zeroPath.Length, 3);

            Assert.False(mesh.TryFindPath(new Vector2F(float.PositiveInfinity, 0f), new Vector2F(10f, 10f),
                out _, out error));
            Assert.Contains("finite", error);
            Assert.False(mesh.TryFindPath(new Vector2F(10f, 10f), new Vector2F(0f, float.NegativeInfinity),
                out _, out error));
            Assert.Contains("finite", error);

            SceneNavMesh chain = new SceneNavMesh();
            chain.AddRectangle(0f, 0f, 100f, 100f);
            chain.AddRectangle(100f, 0f, 100f, 100f);
            chain.AddRectangle(200f, 0f, 100f, 100f);
            Assert.False(chain.TryFindPath(new Vector2F(50f, 50f), new Vector2F(250f, 50f),
                new SceneNavPathOptions { MaxExpansions = 1 }, out SceneNavMeshPath budgetPath, out error));
            Assert.Contains("budget", error);
            Assert.Equal(1, budgetPath.ExpandedNodes);
            Assert.False(budgetPath.Success);
            Assert.NotEmpty(budgetPath.Error);

            SceneNavMesh costly = new SceneNavMesh();
            SceneNavPolygon left = costly.AddRectangle(0f, 0f, 100f, 200f);
            SceneNavPolygon expensive = costly.AddRectangle(100f, 0f, 100f, 100f, 100f);
            SceneNavPolygon cheap = costly.AddRectangle(100f, 100f, 100f, 100f, 1f);
            SceneNavPolygon right = costly.AddRectangle(200f, 0f, 100f, 200f);
            Assert.True(costly.TryFindPath(new Vector2F(50f, 50f), new Vector2F(250f, 150f),
                out SceneNavMeshPath costPath, out error), error);
            Assert.True(costPath.Success);
            Assert.Equal(left.Id, costPath.PolygonIds[0]);
            Assert.Equal(right.Id, costPath.PolygonIds[costPath.PolygonIds.Count - 1]);
            Assert.Contains(cheap.Id, costPath.PolygonIds);
            Assert.DoesNotContain(expensive.Id, costPath.PolygonIds);

            SceneNavMesh disjoint = new SceneNavMesh();
            disjoint.AddRectangle(0f, 0f, 100f, 100f);
            disjoint.AddRectangle(200f, 0f, 100f, 100f);
            Assert.True(disjoint.TryGetClosestPoint(new Vector2F(-10f, -10f), out Vector2F closest,
                out int closestId));
            Assert.Equal(new Vector2F(0f, 0f), closest);
            Assert.Equal(1, closestId);
            Assert.True(disjoint.TryGetClosestPoint(new Vector2F(240f, 150f), out closest, out closestId));
            Assert.Equal(240f, closest.X, 3);
            Assert.Equal(100f, closest.Y, 3);
            Assert.Equal(2, closestId);
            Assert.False(disjoint.TryFindPath(new Vector2F(150f, 50f), new Vector2F(250f, 50f),
                out SceneNavMeshPath snapFail, out error));
            Assert.True(snapFail.SnappedStart);
            Assert.False(snapFail.SnappedGoal);
            Assert.Contains("unreachable", error, StringComparison.OrdinalIgnoreCase);
            Assert.False(snapFail.Success);
        }

        /// <summary>
        /// Tests that nav mesh tile map bake errors solid one way cost and radius
        /// </summary>
        [Fact]
        public void NavMesh_TileMapBakeErrorsSolidOneWayCostAndRadius()
        {
            TileSet set = CreateTileSet();
            Assert.False(SceneNavMesh.TryBuildFromTileMap(null, 0, out SceneNavMesh nullMesh, out string error));
            Assert.NotNull(nullMesh);
            Assert.Equal(0, nullMesh.PolygonCount);
            Assert.Contains("null or has no tileset", error);

            TileMap invalidLayer = CreateTileMap(set, 2);
            Assert.False(SceneNavMesh.TryBuildFromTileMap(invalidLayer, 5, out SceneNavMesh missingLayer,
                out error));
            Assert.Contains("not found", error);
            Assert.NotNull(missingLayer);
            TileMap emptyLayer = CreateTileMap(set, 2);
            Assert.False(SceneNavMesh.TryBuildFromTileMap(emptyLayer, 0, out SceneNavMesh emptyMesh, out error));
            Assert.Contains("no tiles", error);
            Assert.NotNull(emptyMesh);

            TileMap solidMap = new TileMap { TileSet = set, ChunkSize = 1 };
            solidMap.AddLayer("Ground");
            solidMap.SetTile(0, 0, 0, 2);
            Assert.False(SceneNavMesh.TryBuildFromTileMap(solidMap, 0, out SceneNavMesh solidMesh, out error));
            Assert.Null(solidMesh);
            Assert.Contains("walkable", error, StringComparison.OrdinalIgnoreCase);

            TileMap tiles = CreateTileMap(set, 4);
            tiles.SetTile(0, 0, 0, 1);
            tiles.SetTile(0, 1, 0, 3);
            tiles.SetTile(0, 2, 0, 4);
            tiles.SetTile(0, 3, 0, 99);
            tiles.SetTile(0, 0, 1, 2);
            Assert.True(SceneNavMesh.TryBuildFromTileMap(tiles, 0, out SceneNavMesh baked, out error), error);
            Assert.Equal(14, baked.PolygonCount);
            Assert.Equal(0, baked.FindPolygon(tiles.CellToWorldCenter(1, 0)));
            Assert.Equal(0, baked.FindPolygon(tiles.CellToWorldCenter(0, 1)));
            Assert.NotEqual(0, baked.FindPolygon(tiles.CellToWorldCenter(0, 0)));
            int costId = baked.FindPolygon(tiles.CellToWorldCenter(2, 0));
            Assert.NotEqual(0, costId);
            SceneNavPolygon costPoly = FindPolygonById(baked, costId);
            Assert.NotNull(costPoly);
            Assert.Equal(3f, costPoly.Cost, 3);
            int unknownId = baked.FindPolygon(tiles.CellToWorldCenter(3, 0));
            Assert.NotEqual(0, unknownId);
            SceneNavPolygon unknownPoly = FindPolygonById(baked, unknownId);
            Assert.NotNull(unknownPoly);
            Assert.Equal(1f, unknownPoly.Cost, 3);

            TileMap full = CreateTileMap(set, 4);
            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    full.SetTile(0, x, y, 1);
                }
            }

            Assert.True(SceneNavMesh.TryBuildFromTileMap(full, 0, out SceneNavMesh eroded, out error, 1), error);
            Assert.Equal(4, eroded.PolygonCount);
            Assert.True(SceneNavMesh.TryBuildFromTileMap(full, 0, out SceneNavMesh unEroded, out error, -2), error);
            Assert.Equal(16, unEroded.PolygonCount);
        }
    }
}
