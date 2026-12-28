using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Tests for convex polygon navmesh building, portals, funnel pathfinding, snapping and tilemap baking.</summary>
    public class SceneNavMeshTests
    {
        /// <summary>
        /// Creates the l shape
        /// </summary>
        /// <returns>The mesh</returns>
        private static SceneNavMesh CreateLShape()
        {
            SceneNavMesh mesh = new SceneNavMesh();
            Assert.NotNull(mesh.AddRectangle(0f, 0f, 300f, 100f));
            Assert.NotNull(mesh.AddRectangle(200f, 100f, 100f, 200f));
            return mesh;
        }

        /// <summary>
        /// Tests that polygons validate convexity and rectangles connect
        /// </summary>
        [Fact]
        public void Polygons_ValidateConvexityAndRectanglesConnect()
        {
            SceneNavMesh mesh = new SceneNavMesh();
            Assert.NotNull(mesh.AddRectangle(0f, 0f, 100f, 100f));
            Assert.NotNull(mesh.AddRectangle(100f, 0f, 100f, 100f));
            Assert.Equal(2, mesh.PolygonCount);
            Assert.Equal(1, mesh.FindPolygon(new Vector2F(50f, 50f)));
            Assert.Equal(2, mesh.FindPolygon(new Vector2F(150f, 50f)));
            Assert.Equal(0, mesh.FindPolygon(new Vector2F(500f, 500f)));

            // Concave polygon is rejected.
            Assert.Null(mesh.AddPolygon(
                new Vector2F(0f, 0f), new Vector2F(100f, 0f), new Vector2F(50f, 20f), new Vector2F(100f, 100f), new Vector2F(0f, 100f)));
            Assert.Null(mesh.AddPolygon(new Vector2F(0f, 0f), new Vector2F(10f, 0f)));
            Assert.Null(mesh.AddPolygon(new Vector2F(float.NaN, 0f), new Vector2F(10f, 0f), new Vector2F(5f, 5f)));
            Assert.Equal(2, mesh.PolygonCount);
        }

        /// <summary>
        /// Tests that find path crosses shared portals and produces smoothed points
        /// </summary>
        [Fact]
        public void FindPath_CrossesSharedPortalsAndProducesSmoothedPoints()
        {
            SceneNavMesh mesh = CreateLShape();
            Assert.True(mesh.TryFindPath(new Vector2F(20f, 50f), new Vector2F(250f, 250f), out SceneNavMeshPath path, out string error), error);
            Assert.True(path.Success);
            Assert.Equal(2, path.PolygonIds.Count);
            Assert.True(path.Points.Count >= 2 && path.Points.Count <= 4);
            Assert.Equal(new Vector2F(20f, 50f), path.Points[0]);
            Assert.Equal(new Vector2F(250f, 250f), path.Points[path.Points.Count - 1]);
            Assert.True(path.Length >= 330f && path.Length <= 400f, $"Unexpected length {path.Length}");
            Assert.True(path.ExpandedNodes > 0);

            // Same-polygon query returns the direct segment.
            Assert.True(mesh.TryFindPath(new Vector2F(10f, 10f), new Vector2F(100f, 80f), out SceneNavMeshPath direct, out error), error);
            Assert.Equal(2, direct.Points.Count);
            Assert.Single(direct.PolygonIds);
        }

        /// <summary>
        /// Tests that find path snaps outside points and reports unreachable and budget
        /// </summary>
        [Fact]
        public void FindPath_SnapsOutsidePointsAndReportsUnreachableAndBudget()
        {
            SceneNavMesh mesh = CreateLShape();
            Assert.True(mesh.TryFindPath(new Vector2F(-50f, 50f), new Vector2F(250f, 450f), out SceneNavMeshPath snapped, out string error), error);
            Assert.True(snapped.SnappedStart);
            Assert.True(snapped.SnappedGoal);
            Assert.Equal(new Vector2F(0f, 50f), snapped.Points[0]);
            Assert.Equal(new Vector2F(250f, 300f), snapped.Points[snapped.Points.Count - 1]);

            SceneNavMesh disconnected = new SceneNavMesh();
            disconnected.AddRectangle(0f, 0f, 100f, 100f);
            disconnected.AddRectangle(200f, 0f, 100f, 100f);
            Assert.False(disconnected.TryFindPath(new Vector2F(50f, 50f), new Vector2F(250f, 50f), out SceneNavMeshPath failed, out error));
            Assert.Contains("unreachable", error, System.StringComparison.OrdinalIgnoreCase);
            Assert.False(failed.Success);

            Assert.False(mesh.TryFindPath(new Vector2F(20f, 50f), new Vector2F(250f, 250f),
                new SceneNavPathOptions { MaxExpansions = 0 }, out _, out error));
            Assert.Contains("MaxExpansions", error);

            SceneNavMesh empty = new SceneNavMesh();
            Assert.False(empty.TryFindPath(default, default, out _, out error));
            Assert.Contains("no polygons", error, System.StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Tests that closest point and empty or invalid queries are safe
        /// </summary>
        [Fact]
        public void ClosestPoint_And_EmptyOrInvalidQueries_AreSafe()
        {
            SceneNavMesh mesh = CreateLShape();
            Assert.True(mesh.TryGetClosestPoint(new Vector2F(-10f, 40f), out Vector2F closest, out int polygonId));
            Assert.Equal(new Vector2F(0f, 40f), closest);
            Assert.Equal(1, polygonId);
            Assert.True(mesh.Polygons[0].Contains(closest));
            Assert.True(mesh.Polygons[0].Contains(new Vector2F(150f, 50f)));
            Assert.False(mesh.Polygons[0].Contains(new Vector2F(250f, 250f)));

            SceneNavMesh empty = new SceneNavMesh();
            Assert.False(empty.TryGetClosestPoint(default, out _, out _));
            Assert.False(mesh.TryFindPath(new Vector2F(float.NaN, 0f), new Vector2F(10f, 10f), out _, out string error));
            Assert.Contains("finite", error, System.StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Tests that tile map bake creates walkable cells and reuses grid erosion
        /// </summary>
        [Fact]
        public void TileMapBake_CreatesWalkableCellsAndReusesGridErosion()
        {
            TileSet set = new TileSet { TileWidth = 32, TileHeight = 32 };
            Assert.True(set.RegisterTile(new TileDefinition { Id = 1, Name = "Floor", Column = 0, Row = 0 }, out _));
            Assert.True(set.RegisterTile(new TileDefinition { Id = 2, Name = "Wall", Column = 1, Row = 0, Solid = true }, out _));
            TileMap map = new TileMap { TileSet = set, ChunkSize = 4 };
            map.AddLayer("Ground");
            for (int x = 0; x < 4; x++)
            {
                map.SetTile(0, x, 0, 1);
                map.SetTile(0, x, 2, 1);
                if (x < 3)
                {
                    map.SetTile(0, x, 1, 2);
                }
            }

            Assert.True(SceneNavMesh.TryBuildFromTileMap(map, 0, out SceneNavMesh mesh, out string error), error);
            Assert.Equal(13, mesh.PolygonCount);
            Vector2F start = map.CellToWorldCenter(0, 0);
            Vector2F goal = map.CellToWorldCenter(3, 1);
            Assert.True(mesh.TryFindPath(start, goal, new SceneNavPathOptions { AllowDiagonal = false }, out SceneNavMeshPath path, out error), error);
            Assert.True(path.Success);
            Assert.Equal(start, path.Points[0]);
            Assert.Equal(goal, path.Points[path.Points.Count - 1]);

            Assert.False(SceneNavMesh.TryBuildFromTileMap(map, 0, out _, out error, 1));
            Assert.Contains("walkable", error, System.StringComparison.OrdinalIgnoreCase);

            TileMap emptyMap = new TileMap { TileSet = set };
            emptyMap.AddLayer("Empty");
            Assert.False(SceneNavMesh.TryBuildFromTileMap(emptyMap, 0, out _, out error));
        }
    }
}
