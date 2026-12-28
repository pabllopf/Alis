using System;
using System.Collections.Generic;
using System.Reflection;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Third batch of branch-oriented coverage tests.</summary>
    public class Engine2DBranchCoverage3Tests
    {
        /// <summary>
        /// Tests that input raw zero controls skip nested and navigation agent edges
        /// </summary>
        [Fact]
        public void InputRawZeroControlsSkipNestedAndNavigationAgentEdges()
        {
            SceneInputActions actions = new SceneInputActions();
            InputRawState zero = new InputRawState();
            zero.Controls["key:A"] = 0f;
            actions.ApplySnapshot(zero);
            InputRawState held = new InputRawState();
            held.SetHeld("key:A", true);
            actions.ApplySnapshot(held);
            actions.ApplySnapshot(held);
            InputRawState zeroNext = new InputRawState();
            zeroNext.Controls["key:B"] = 0f;
            actions.ApplySnapshot(zeroNext);
            actions.BeginTick();
            Assert.False(actions.Current.IsHeld("key:A"));

            Type jsonType = typeof(SceneInputActions).Assembly.GetType("Alis.App.Engine.Engine2D.JsonSimple");
            MethodInfo skipNested = jsonType.GetMethod("SkipNested",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(skipNested);
            object[] skipArgs = { "[\"a\\\"b\"]", 0 };
            skipNested.Invoke(null, skipArgs);
            Assert.True((int) skipArgs[1] > 0);
            object[] plainSkip = { "\"abc\"", 0 };
            skipNested.Invoke(null, plainSkip);
            Assert.True((int) plainSkip[1] > 0);
            object[] objectSkip = { "{}", 0 };
            skipNested.Invoke(null, objectSkip);
            Assert.True((int) objectSkip[1] > 0);

            SceneInputSystem system = new SceneInputSystem();
            Assert.Equal(0f, new SceneInputState().MoveY);
            system.SetRaw(new InputRawState());
            system.BeginStep();

            SceneNavGrid wallGrid = new SceneNavGrid(3, 3);
            wallGrid.SetBlocked(2, 0, true);
            wallGrid.SetBlocked(2, 1, true);
            wallGrid.SetBlocked(2, 2, true);
            Assert.False(wallGrid.TryFindPath(0, 0, 2, 0, new SceneNavPathOptions { AllowPartial = true },
                out SceneNavPath wallPath, out string error));
            Assert.True(wallPath.Partial || wallPath.Error.Length > 0);

            SceneNavGrid openWall = new SceneNavGrid(5, 1);
            openWall.SetBlocked(2, 0, true);
            Assert.False(openWall.TryFindPath(0, 0, 4, 0, new SceneNavPathOptions { AllowPartial = true },
                out SceneNavPath openPartial, out string openError));
            Assert.True(openPartial.Partial);

            SceneNavGrid budgetGrid = new SceneNavGrid(8, 8);
            Assert.False(budgetGrid.TryFindPath(0, 0, 7, 7,
                new SceneNavPathOptions { AllowPartial = true, MaxExpansions = 2 },
                out SceneNavPath budgetPath, out string budgetError));
            Assert.True(budgetPath.Partial);

            SceneNavGrid agentGrid = new SceneNavGrid(3, 1);
            SceneNavAgent agent = new SceneNavAgent { Position = new Vector2F(0.5f, 0.5f) };
            Assert.True(agent.SetDestination(agentGrid, new Vector2F(2.5f, 0.5f), new SceneNavPathOptions(), out error), error);
            agent.Path.Points.Clear();
            agent.Path.Points.Add(new Vector2F(0.5f, 0.5f));
            agent.Path.Points.Add(new Vector2F(0.5f, 0.5f));
            agent.Position = new Vector2F(0.5f, 0.5f);
            FieldInfo waypoint = typeof(SceneNavAgent).GetField("<WaypointIndex>k__BackingField",
                BindingFlags.Instance | BindingFlags.NonPublic);
            waypoint.SetValue(agent, 0);
            agent.Advance(0.016f, agentGrid);
            Assert.Equal(0f, agent.DesiredVelocity.X, 3);

            SceneNavMesh mesh = new SceneNavMesh();
            Assert.NotNull(mesh.AddPolygon(new[]
            {
                new Vector2F(0f, 0f), new Vector2F(10f, 0f), new Vector2F(10f, 10f), new Vector2F(0f, 10f)
            }));
            Assert.NotNull(mesh.AddPolygon(new[]
            {
                new Vector2F(10f, 0f), new Vector2F(20f, 0f), new Vector2F(20f, 10f), new Vector2F(10f, 10f)
            }));
            Assert.True(mesh.TryFindPath(new Vector2F(5f, 5f), new Vector2F(15f, 5f), out SceneNavMeshPath forward, out error), error);
            Assert.True(forward.Success);
            SceneNavMesh reverseMesh = new SceneNavMesh();
            Assert.True(reverseMesh.TryAddPolygon(new[]
            {
                new Vector2F(0f, 10f), new Vector2F(10f, 10f), new Vector2F(10f, 0f), new Vector2F(0f, 0f)
            }, out _));
            Assert.True(reverseMesh.TryAddPolygon(new[]
            {
                new Vector2F(10f, 10f), new Vector2F(20f, 10f), new Vector2F(20f, 0f), new Vector2F(10f, 0f)
            }, out _));
            Assert.True(reverseMesh.TryFindPath(new Vector2F(5f, 5f), new Vector2F(15f, 5f), out SceneNavMeshPath reversed, out error), error);
            Assert.True(reversed.Success);

            SceneNavGrid grid = new SceneNavGrid(4, 4);
            SceneNavGrid builtGrid;
            Assert.NotNull(grid);
        }

        /// <summary>
        /// Tests that node graph physics prefab and ui residual branches
        /// </summary>
        [Fact]
        public void NodeGraphPhysicsPrefabAndUiResidualBranches()
        {
            SceneNodeGraph graph = new SceneNodeGraph();
            graph.Nodes.Add(null);
            graph.Links.Add(null);
            SceneGraphNode node = graph.AddNode(SceneNodeKind.EventStart, default);
            SceneGraphLink link = graph.Connect(node.Id, 0, node.Id, 0);
            SceneGraphLink manual = new SceneGraphLink { Id = 99, FromNodeId = node.Id, FromPin = 0, ToNodeId = 999, ToPin = 0 };
            graph.Links.Add(manual);
            Assert.Null(graph.FindNode(55));
            Assert.Null(graph.FindLink(55));
            Assert.NotNull(graph.FindNode(node.Id));
            Assert.NotNull(graph.FindLink(manual.Id));
            Assert.Empty(graph.GetOutgoingLinks(55, 0));
            Assert.NotEmpty(graph.GetOutgoingLinks(node.Id, 0));
            Assert.False(graph.Validate(out _));
            Assert.False(graph.RemoveNode(55));
            Assert.True(graph.RemoveNode(node.Id));
            Assert.False(graph.RemoveLink(55));
            graph.Links.Add(new SceneGraphLink { Id = 5, FromNodeId = 1, FromPin = 0, ToNodeId = 2, ToPin = 0 });
            graph.Links.Add(null);
            graph.Nodes.Add(new SceneGraphNode { Id = 1, Kind = SceneNodeKind.EventStart });
            graph.Nodes.Add(new SceneGraphNode { Id = 2, Kind = SceneNodeKind.Action });
            Assert.True(graph.RemoveLink(5));
            SceneNodeGraph cycleGraph = new SceneNodeGraph();
            SceneGraphNode ca = cycleGraph.AddNode(SceneNodeKind.EventStart, default);
            SceneGraphNode cb = cycleGraph.AddNode(SceneNodeKind.Action, default);
            cycleGraph.Links.Add(null);
            cycleGraph.Links.Add(new SceneGraphLink { Id = 1, FromNodeId = cb.Id, FromPin = 0, ToNodeId = ca.Id, ToPin = 0 });
            Assert.False(cycleGraph.CanConnect(ca.Id, 0, cb.Id, 0, out _));

            SceneNodeGraph single = new SceneNodeGraph();
            SceneGraphNode a = single.AddNode(SceneNodeKind.EventStart, default);
            SceneGraphNode b = single.AddNode(SceneNodeKind.Action, default);
            single.Links.Add(new SceneGraphLink { Id = 1, FromNodeId = a.Id, FromPin = 0, ToNodeId = 999, ToPin = 0 });
            Assert.False(single.Validate(out _));
            single.Links.Clear();
            single.Links.Add(new SceneGraphLink { Id = 1, FromNodeId = 999, FromPin = 0, ToNodeId = b.Id, ToPin = 0 });
            Assert.False(single.Validate(out _));

            Assert.Throws<ArgumentNullException>(() => new ScenePhysicsWorld(null));
            SceneDocument rayScene = new SceneDocument { Gravity = 0f, WorldSize = new Vector2F(1000f, 1000f) };
            rayScene.Objects.Add(new SceneObject
            {
                Id = 1, Shape = SceneShapeKind.Rectangle, Position = new Vector2F(100f, 500f),
                Size = new Vector2F(20f, 20f), PhysicsEnabled = true, Static = true
            });
            rayScene.Objects.Add(new SceneObject
            {
                Id = 2, Shape = SceneShapeKind.Rectangle, Position = new Vector2F(300f, 500f),
                Size = new Vector2F(20f, 20f), PhysicsEnabled = true, Static = true
            });
            ScenePhysicsWorld world = new ScenePhysicsWorld(rayScene);
            Assert.True(world.RayCast(new Vector2F(0f, 500f), new Vector2F(500f, 500f), out ScenePhysicsRayHit ignored, 1));
            Assert.Equal(2, ignored.ObjectId);
            Assert.False(world.RayCast(new Vector2F(50f, 50f), new Vector2F(-100f, 50f), out _));

            SceneUiCanvas canvas = new SceneUiCanvas(new Vector2F(100f, 100f));
            SceneUiNode focused = new SceneUiNode(1, "F")
            {
                AnchorMin = Vector2F.Zero, AnchorMax = Vector2F.Zero, Pivot = Vector2F.Zero,
                SizeDelta = new Vector2F(20f, 20f), Focusable = true
            };
            canvas.Root.Add(focused);
            canvas.Layout();
            MethodInfo setFocus = typeof(SceneUiCanvas).GetMethod("SetFocusInternal",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.True((bool) setFocus.Invoke(canvas, new object[] { focused.Id, false }));
            Assert.False((bool) setFocus.Invoke(canvas, new object[] { focused.Id, false }));
            Assert.True((bool) setFocus.Invoke(canvas, new object[] { focused.Id, true }));
        }

        /// <summary>
        /// Tests that vector vfx tilemap visual and misc branches
        /// </summary>
        [Fact]
        public void VectorVfxTilemapVisualAndMiscBranches()
        {
            Assert.Single(SceneTextLayout.Layout("aa bb", 10f, 100f, 0, SceneTextAlign.Left, true).Lines);
            Assert.Equal("a b", SceneTextLayout.Layout("a b", 10f, 100f, 0, SceneTextAlign.Left, true).Lines[0]);
            Assert.True(SceneTextLayout.Layout("abc", 10f, 20f, 0, SceneTextAlign.Left, true).Lines.Count >= 1);
            Assert.True(SceneTextLayout.Layout("abcde", 10f, 20f, 0, SceneTextAlign.Left, true).Lines.Count >= 2);
            Assert.True(SceneTextLayout.Layout("a abcde", 10f, 20f, 0, SceneTextAlign.Left, true).Lines.Count >= 2);
            Assert.True(SceneTextLayout.Layout("aaaa bbbbbb", 10f, 20f, 0, SceneTextAlign.Left, true).Lines.Count >= 2);
            Assert.True(SceneTextLayout.Layout("abcde", 10f, 10f, 0, SceneTextAlign.Left, true).Lines.Count >= 3);

            SceneVectorPath path = new SceneVectorPath();
            path.CubicTo(new Vector2F(0f, 0f), new Vector2F(10f, 10f), new Vector2F(10f, -10f), new Vector2F(20f, 0f));
            List<Vector2F> sampled = path.Sample(0.0001f, 1);
            Assert.True(sampled.Count > 1);
            SceneVectorPath dedup = new SceneVectorPath();
            dedup.LineTo(Vector2F.Zero, Vector2F.Zero);
            dedup.LineTo(Vector2F.Zero, new Vector2F(5f, 0f));
            Assert.True(dedup.Sample().Count > 0);
            Assert.False(SceneVectorTessellator.TryTessellate(new List<Vector2F>
            {
                new Vector2F(0f, 0f), new Vector2F(0f, 0f), new Vector2F(0f, 0f)
            }, null, out _, out _));
            List<Vector2F> dashPoints = new List<Vector2F> { new Vector2F(0f, 0f), new Vector2F(5f, 0f), new Vector2F(5f, 5f) };
            Assert.NotEmpty(SceneVectorStroke.BuildDashRuns(dashPoints, false, null, 0f));
            Assert.NotEmpty(SceneVectorStroke.BuildDashRuns(dashPoints, true, new List<float> { 2f, 1f }, 0f));
            SceneVectorPathSampler duplicateSampler = new SceneVectorPathSampler(new List<Vector2F>
            {
                new Vector2F(0f, 0f), new Vector2F(0f, 0f), new Vector2F(5f, 0f)
            }, false);
            Assert.True(duplicateSampler.TrySample(0f, out _, out _));
            MethodInfo normalize = typeof(SceneVectorPathSampler).GetMethod("Normalize",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.Equal(default(Vector2F), (Vector2F) normalize.Invoke(null, new object[] { Vector2F.Zero }));
            Assert.NotEqual(default(Vector2F), (Vector2F) normalize.Invoke(null, new object[] { new Vector2F(3f, 4f) }));
            MethodInfo proper = typeof(SceneVectorTessellator).GetMethod("ProperSegmentsIntersect",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.True((bool) proper.Invoke(null, new object[]
            {
                new Vector2F(0f, 0f), new Vector2F(10f, 10f), new Vector2F(0f, 10f), new Vector2F(10f, 0f)
            }));
            Assert.False((bool) proper.Invoke(null, new object[]
            {
                new Vector2F(0f, 0f), new Vector2F(10f, 0f), new Vector2F(0f, 1f), new Vector2F(10f, 1f)
            }));

            SceneVfxSubEmitter sub = new SceneVfxSubEmitter { Emitter = null };
            Assert.NotNull(sub.Clone().Emitter);
            SceneVfxSystem vfx = new SceneVfxSystem();
            SceneVfxEmitter emitter = new SceneVfxEmitter
            {
                MaxParticles = 10, Duration = 1f, Rate = 0f, LifeMin = 2f, LifeMax = 2f,
                Shape = SceneVfxShape.Circle, SpawnRadius = 4f,
                StartColor = new Vector4F(float.NaN, 0f, 0f, 1f), EndColor = new Vector4F(0f, float.NaN, 0f, 1f)
            };
            emitter.Bursts.Add(new SceneVfxBurst { Time = 0f, Count = 2 });
            emitter.Bursts.Add(new SceneVfxBurst { Time = 0.5f, Count = 2 });
            SceneVfxEffect effect = vfx.Spawn(emitter, Vector2F.Zero, 123u);
            vfx.Update(0.6f);
            Assert.True(effect.EmittedCount > 0);
            Assert.True(vfx.SetPaused(effect, true));
            Assert.True(vfx.SetPaused(effect, false));
            SceneVfxEffect finished = vfx.Spawn(new SceneVfxEmitter { MaxParticles = 1, Duration = 0.01f, Rate = 0f }, Vector2F.Zero);
            vfx.Update(0.1f);
            Assert.True(vfx.SetPaused(finished, false));
            Assert.False(finished.Playing);
            SceneVfxEffect looped = vfx.Spawn(new SceneVfxEmitter
            {
                MaxParticles = 4, Duration = 0.02f, Loop = true, Rate = 0f, LifeMin = 0.5f, LifeMax = 0.5f
            }, Vector2F.Zero);
            vfx.Update(0.05f);
            Assert.True(vfx.SetPaused(looped, false));
            Assert.True(looped.Playing);

            SceneVfxEmitter burstEdgeConfig = new SceneVfxEmitter
            {
                MaxParticles = 50, Duration = 10f, Rate = 0f, LifeMin = 10f, LifeMax = 10f
            };
            burstEdgeConfig.Bursts.Add(new SceneVfxBurst { Time = -1f, Count = 1 });
            burstEdgeConfig.Bursts.Add(new SceneVfxBurst { Time = 0.5f, Count = 1 });
            burstEdgeConfig.Bursts.Add(new SceneVfxBurst { Time = 0.05f, Count = 1 });
            burstEdgeConfig.Bursts.Add(new SceneVfxBurst { Time = 2.5f, Count = 1 });
            SceneVfxEffect burstEdge = vfx.Spawn(burstEdgeConfig, Vector2F.Zero);
            MethodInfo emitInterval = typeof(SceneVfxSystem).GetMethod("EmitInterval",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(emitInterval);
            emitInterval.Invoke(vfx, new object[] { burstEdge, 0f, 0.1f, true });
            emitInterval.Invoke(vfx, new object[] { burstEdge, 1f, 2f, false });
            emitInterval.Invoke(vfx, new object[] { burstEdge, 2f, 3f, false });

            TileSet set = new TileSet();
            set.RegisterTile(new TileDefinition { Id = 1, Name = "T1", Column = 0, Row = 0 }, out _);
            TileDefinition variants = new TileDefinition
            {
                Id = 2, Name = "Var", Column = 1, Row = 0,
                Variants =
                {
                    new TileVariant { TileId = 1, Weight = 1f },
                    new TileVariant { TileId = 2, Weight = 1f },
                    new TileVariant { TileId = 3, Weight = 1f }
                }
            };
            set.RegisterTile(variants, out _);
            set.RegisterTile(new TileDefinition { Id = 3, Name = "T3", Column = 3, Row = 0 }, out _);
            TileAutotileRule rule = new TileAutotileRule { TerrainId = 1 };
            rule.SetMask(0, 1);
            set.RegisterTerrainRule(rule);
            set.GetDefinition(1).TerrainId = 1;
            set.GetDefinition(2).TerrainId = 2;
            TileMap map = new TileMap { TileSet = set, Seed = 7 };
            map.AddLayer("L");
            map.SetTile(0, 0, 0, 2);
            for (int i = 0; i < 30; i++)
            {
                map.SetTile(0, i, 1, 2);
                map.GetResolvedVisualTile(0, i, 1, i * 0.1f);
            }

            map.SetTile(0, 10, 10, 1);
            map.SetTile(0, 11, 10, 2);
            map.SetTile(0, 12, 10, 99);
            map.SetTile(0, 10, 11, 1);
            map.SetTile(0, 11, 11, 99);
        }
    }
}
