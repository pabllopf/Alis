using System;
using System.Collections.Generic;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Backends;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>
    ///     Coverage for the runtime performance pass: validated O(1) object lookup, allocation-free
    ///     hierarchy resolution and render sorting, overflow-safe navigation buffers and VFX draw
    ///     ordering.
    /// </summary>
    public class EngineRuntimePerformanceTests
    {
        /// <summary>
        ///     FindObject stays correct after list additions, removals, replacements and list reassignment.
        /// </summary>
        [Fact]
        public void SceneDocument_ObjectIndex_DetectsListMutationsAndReassignment()
        {
            SceneDocument scene = new SceneDocument();
            SceneObject first = new SceneObject {Id = 1, Name = "First"};
            SceneObject second = new SceneObject {Id = 2, Name = "Second"};
            scene.Objects.Add(first);
            scene.Objects.Add(second);

            Assert.Same(first, scene.FindObject(1));
            Assert.Same(second, scene.FindObject(2));
            Assert.Null(scene.FindObject(99));

            SceneObject replacement = new SceneObject {Id = 3, Name = "Replacement"};
            scene.Objects[0] = replacement;
            Assert.Same(replacement, scene.FindObject(3));
            Assert.Null(scene.FindObject(1));
            Assert.Same(second, scene.FindObject(2));

            scene.Objects.RemoveAt(0);
            Assert.Null(scene.FindObject(3));
            Assert.Same(second, scene.FindObject(2));

            SceneObject added = new SceneObject {Id = 4, Name = "Added"};
            scene.Objects.Add(added);
            Assert.Same(added, scene.FindObject(4));

            List<SceneObject> replacementList = new List<SceneObject>
            {
                new SceneObject {Id = 5, Name = "Five"}
            };
            scene.Objects = replacementList;
            Assert.Same(replacementList[0], scene.FindObject(5));
            Assert.Null(scene.FindObject(4));

            scene.Objects = null;
            Assert.Null(scene.FindObject(5));
        }

        /// <summary>
        ///     Hierarchy resolution and render-order sorting reuse buffers and allocate no memory
        ///     after warm-up while preserving deterministic ordering.
        /// </summary>
        [Fact]
        public void HierarchyResolveAndRenderSort_AreAllocationFreeAfterWarmUp()
        {
            SceneDocument scene = new SceneDocument();
            scene.AddSortingLayer("Back", -5);
            scene.AddSortingLayer("Front", 10);
            SceneObject parent = new SceneObject {Id = 1, Position = new Vector2F(10f, 20f), Rotation = 30f};
            SceneObject child = new SceneObject {Id = 2, ParentId = 1, Position = new Vector2F(4f, 0f)};
            scene.Objects.Add(parent);
            scene.Objects.Add(child);
            for (int i = 0; i < 20; i++)
            {
                scene.Objects.Add(new SceneObject
                {
                    Id = 10 + i, SortingLayerId = i % 2 == 0 ? 0 : 1,
                    Layer = i % 3, Order = -i, Position = new Vector2F(i, i)
                });
            }

            List<SceneObject> ordered = new List<SceneObject>(scene.Objects.Count);
            SceneHierarchy.Resolve(scene, child);
            SceneRenderUtility.FillSortedForRendering(scene, ordered);
            SceneWorldTransform warmTransform = SceneHierarchy.Resolve(scene, child);
            SceneGeometry.GetBounds(child, warmTransform);
            SceneGeometry.GetWorldPolygon(child, warmTransform);

            long beforeResolve = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
            {
                SceneWorldTransform world = SceneHierarchy.Resolve(scene, child);
                Assert.True(world.Visible);
            }

            long resolveBytes = GC.GetAllocatedBytesForCurrentThread() - beforeResolve;
            Assert.True(resolveBytes <= 4096, "Hierarchy resolution allocated " + resolveBytes + " bytes.");

            long beforeSort = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++)
            {
                SceneRenderUtility.FillSortedForRendering(scene, ordered);
            }

            long sortBytes = GC.GetAllocatedBytesForCurrentThread() - beforeSort;
            Assert.True(sortBytes <= 4096, "Render ordering allocated " + sortBytes + " bytes.");
            Assert.Equal(scene.Objects.Count, ordered.Count);
            Assert.Equal(25, ordered[0].Id);
        }

        /// <summary>
        ///     Pre-resolved geometry helpers match the scene-aware overloads, and navigation rejects
        ///     overflowing grid sizes while keeping low-cost heuristics admissible.
        /// </summary>
        [Fact]
        public void GeometryOverloadsAndNavigationBoundsAndLowCosts()
        {
            SceneDocument scene = new SceneDocument();
            SceneObject root = new SceneObject
            {
                Id = 1, Position = new Vector2F(50f, 40f), Rotation = 45f, Scale = new Vector2F(2f, 1.5f)
            };
            SceneObject child = new SceneObject
            {
                Id = 2, ParentId = 1, Position = new Vector2F(10f, -5f), Rotation = -15f,
                Shape = SceneShapeKind.Polygon, Size = new Vector2F(20f, 12f), PolygonSides = 5,
                LineThickness = 3f
            };
            scene.Objects.Add(root);
            scene.Objects.Add(child);
            SceneWorldTransform transform = SceneHierarchy.Resolve(scene, child);
            Bounds2D sceneBounds = SceneGeometry.GetBounds(child, scene);
            Bounds2D transformBounds = SceneGeometry.GetBounds(child, transform);
            Assert.Equal(sceneBounds.Min.X, transformBounds.Min.X, 3);
            Assert.Equal(sceneBounds.Min.Y, transformBounds.Min.Y, 3);
            Assert.Equal(sceneBounds.Max.X, transformBounds.Max.X, 3);
            Assert.Equal(sceneBounds.Max.Y, transformBounds.Max.Y, 3);
            Vector2F[] scenePolygon = SceneGeometry.GetWorldPolygon(child, scene);
            Vector2F[] transformPolygon = SceneGeometry.GetWorldPolygon(child, transform);
            Assert.Equal(scenePolygon.Length, transformPolygon.Length);
            Assert.Equal(scenePolygon[0].X, transformPolygon[0].X, 3);

            Assert.Throws<ArgumentOutOfRangeException>(() => new SceneNavGrid(50000, 50000));

            SceneNavGrid grid = new SceneNavGrid(4, 2);
            for (int x = 0; x < 4; x++)
            {
                grid.SetCost(x, 0, 0.25f);
            }

            Assert.True(grid.TryFindPath(0, 0, 3, 0, new SceneNavPathOptions {AllowDiagonal = false},
                out SceneNavPath cheapPath, out string error), error);
            Assert.Equal(3, cheapPath.Points.Count - 1);
            Assert.Equal(0.75f, cheapPath.Cost, 3);

            Assert.True(grid.TryFindPath(0, 0, 3, 0, new SceneNavPathOptions {AllowDiagonal = false},
                out SceneNavPath second, out error), error);
            Assert.Equal(cheapPath.Cost, second.Cost, 3);
            Assert.Equal(cheapPath.Points, second.Points);
        }

        /// <summary>
        ///     Software VFX draw order honors depth while keeping emission bounded and deterministic.
        /// </summary>
        [Fact]
        public void VfxSoftwareDraw_SortsByDepth()
        {
            SceneVfxEmitter blueEmitter = new SceneVfxEmitter
            {
                MaxParticles = 4, Duration = 1f, Rate = 0f, LifeMin = 10f, LifeMax = 10f,
                SizeStartMin = 8f, SizeStartMax = 8f, SizeEndMin = 8f, SizeEndMax = 8f,
                StartColor = new Vector4F(0f, 0f, 1f, 1f), EndColor = new Vector4F(0f, 0f, 1f, 1f),
                SpeedMin = 0f, SpeedMax = 0f, SpreadDegrees = 0f, Depth = 5
            };
            blueEmitter.Bursts.Add(new SceneVfxBurst {Time = 0f, Count = 1});
            SceneVfxEmitter redEmitter = new SceneVfxEmitter
            {
                MaxParticles = 4, Duration = 1f, Rate = 0f, LifeMin = 10f, LifeMax = 10f,
                SizeStartMin = 8f, SizeStartMax = 8f, SizeEndMin = 8f, SizeEndMax = 8f,
                StartColor = new Vector4F(1f, 0f, 0f, 1f), EndColor = new Vector4F(1f, 0f, 0f, 1f),
                SpeedMin = 0f, SpeedMax = 0f, SpreadDegrees = 0f, Depth = 0
            };
            redEmitter.Bursts.Add(new SceneVfxBurst {Time = 0f, Count = 1});
            SceneVfxSystem system = new SceneVfxSystem();
            system.Spawn(blueEmitter, Vector2F.Zero); // drawn first in list order but lower priority
            system.Spawn(redEmitter, Vector2F.Zero);
            system.Update(0.01f);
            SoftwareFramebuffer buffer = new SoftwareFramebuffer(32, 32);
            buffer.Clear(new Vector4F(0f, 0f, 0f, 1f));
            int drawn = system.DrawToSoftware(buffer, Vector2F.Zero, 1f);
            Assert.Equal(2, drawn);
            Rgba32 pixel = buffer.GetPixel(16, 16);
            Assert.True(pixel.B > 200, "Higher depth particle should draw on top.");
        }
    }
}
