using System;
using System.Collections.Generic;
using System.Reflection;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Residual coverage for navigation heap/agent/partial paths, navmesh edge guards and node script errors.</summary>
    public class Engine2DNavScriptResidualTests
    {
        /// <summary>
        /// Tests that navigation min heap resize tie break agent waypoint clamp and partial failure
        /// </summary>
        [Fact]
        public void Navigation_MinHeapResizeTieBreakAgentWaypointClampAndPartialFailure()
        {
            SceneNavGrid grid = new SceneNavGrid(5, 5, 1f);
            for (int i = 0; i < 5; i++)
            {
                Assert.True(grid.TryFindPath(0, i, 4, i, new SceneNavPathOptions(), out _, out _));
            }

            Type heapType = typeof(SceneNavGrid).GetNestedType("MinHeap", BindingFlags.NonPublic);
            Assert.NotNull(heapType);
            object heap = Activator.CreateInstance(heapType, new object[] { 4 });
            MethodInfo push = heapType.GetMethod("Push", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.NotNull(push);
            push.Invoke(heap, new object[] { 0, 1f, 1f, 0, 5 });
            push.Invoke(heap, new object[] { 1, 1f, 1f, 0, 1 });
            for (int i = 2; i < 12; i++)
            {
                push.Invoke(heap, new object[] { i, i, 1f, 0, i });
            }

            SceneNavGrid agentGrid = new SceneNavGrid(3, 1, 1f);
            SceneNavAgent agent = new SceneNavAgent { Position = new Vector2F(0.5f, 0.5f) };
            Assert.True(agent.SetDestination(agentGrid, new Vector2F(2.5f, 0.5f), new SceneNavPathOptions(), out string error), error);
            FieldInfo waypointField = typeof(SceneNavAgent).GetField("<WaypointIndex>k__BackingField",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(waypointField);
            waypointField.SetValue(agent, 99);
            agent.Advance(0.016f, agentGrid);
            Assert.Equal(2, agent.WaypointIndex);

            SceneNavGrid blockedGrid = new SceneNavGrid(3, 1, 1f);
            blockedGrid.SetBlocked(2, 0, true);
            MethodInfo build = typeof(SceneNavGrid).GetMethod("BuildPathResult", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(build);
            object[] args =
            {
                blockedGrid, 0, 2, 2, 0, new SceneNavPathOptions { AllowPartial = true }, new SceneNavPath(), string.Empty
            };
            Assert.False((bool) build.Invoke(null, args));
            Assert.NotEmpty((string) args[7]);
        }

        /// <summary>
        /// Tests that nav mesh outside mesh null id polygons shared edge guards and index fallbacks
        /// </summary>
        [Fact]
        public void NavMesh_OutsideMeshNullIdPolygonsSharedEdgeGuardsAndIndexFallbacks()
        {
            SceneNavMesh emptyMesh = new SceneNavMesh();
            MethodInfo findById = typeof(SceneNavMesh).GetMethod("FindPolygonById", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(findById);
            Assert.Null(findById.Invoke(emptyMesh, new object[] { 12345 }));
            MethodInfo indexOf = typeof(SceneNavMesh).GetMethod("IndexOf", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(indexOf);
            SceneNavPolygon stray = new SceneNavPolygon(99, new[]
            {
                new Vector2F(0f, 0f), new Vector2F(1f, 0f), new Vector2F(0f, 1f)
            });
            Assert.Equal(-1, (int) indexOf.Invoke(emptyMesh, new object[] { stray }));

            SceneNavMesh zeroMesh = new SceneNavMesh();
            FieldInfo polygonsField = typeof(SceneNavMesh).GetField("_polygons", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(polygonsField);
            List<SceneNavPolygon> polygons = (List<SceneNavPolygon>) polygonsField.GetValue(zeroMesh);
            polygons.Add(new SceneNavPolygon(0, new[]
            {
                new Vector2F(0f, 0f), new Vector2F(10f, 0f), new Vector2F(10f, 10f), new Vector2F(0f, 10f)
            }));
            Assert.False(zeroMesh.TryFindPath(new Vector2F(-50f, -50f), new Vector2F(5f, 5f), out SceneNavMeshPath startPath, out string error));
            Assert.Contains("Start is outside", startPath.Error);
            Assert.False(zeroMesh.TryFindPath(new Vector2F(5f, 5f), new Vector2F(-50f, -50f), out SceneNavMeshPath goalPath, out error));
            Assert.Contains("Goal is outside", goalPath.Error);

            MethodInfo shared = typeof(SceneNavMesh).GetMethod("TryGetSharedEdge", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(shared);
            object[] nullArgs = { null, null, default(Vector2F), default(Vector2F) };
            Assert.False((bool) shared.Invoke(null, nullArgs));
            SceneNavPolygon degenerate = new SceneNavPolygon(1, new[]
            {
                new Vector2F(0f, 0f), new Vector2F(0f, 0f), new Vector2F(10f, 0f), new Vector2F(10f, 10f), new Vector2F(0f, 10f)
            });
            SceneNavPolygon neighbor = new SceneNavPolygon(2, new[]
            {
                new Vector2F(10f, 0f), new Vector2F(20f, 0f), new Vector2F(20f, 10f), new Vector2F(10f, 10f)
            });
            object[] edgeArgs = { degenerate, neighbor, default(Vector2F), default(Vector2F) };
            Assert.True((bool) shared.Invoke(null, edgeArgs));
        }

        /// <summary>
        /// Tests that node scripts trigger direction disabled node depth limit null link and error branches
        /// </summary>
        [Fact]
        public void NodeScripts_TriggerDirectionDisabledNodeDepthLimitNullLinkAndErrorBranches()
        {
            SceneNodeGraph triggerGraph = new SceneNodeGraph();
            SceneGraphNode trigger = triggerGraph.AddNode(SceneNodeKind.EventTrigger, default);
            SceneGraphNode log = triggerGraph.AddNode(SceneNodeKind.Log, default);
            Assert.NotNull(triggerGraph.Connect(trigger.Id, 0, log.Id, 0));
            SceneDocument scene = new SceneDocument { Gravity = 0f };
            SceneObject owner = new SceneObject { Id = 1, Name = "Owner", NodeGraph = triggerGraph };
            scene.Objects.Add(owner);
            using (SceneRuntime runtime = new SceneRuntime(scene))
            {
                FieldInfo eventsField = typeof(ScenePhysicsWorld).GetField("_triggerEvents", BindingFlags.Instance | BindingFlags.NonPublic);
                List<ScenePhysicsTriggerEvent> events = (List<ScenePhysicsTriggerEvent>) eventsField.GetValue(runtime.Physics);
                events.Add(new ScenePhysicsTriggerEvent(2, 1, true));
                events.Add(new ScenePhysicsTriggerEvent(99, 98, true));
                runtime.Scripts.ProcessTriggerEvents(runtime);
                Assert.Equal(1, runtime.Scripts.LastEventFirings);
            }

            SceneNodeGraph disabledGraph = new SceneNodeGraph();
            SceneGraphNode disabledEvent = disabledGraph.AddNode(SceneNodeKind.EventStart, default);
            disabledEvent.Enabled = false;
            disabledGraph.AddNode(SceneNodeKind.EventTick, default);
            SceneDocument disabledScene = new SceneDocument { Gravity = 0f };
            disabledScene.Objects.Add(new SceneObject { Id = 1, Name = "DisabledEvent", NodeGraph = disabledGraph });
            using (SceneRuntime disabledRuntime = new SceneRuntime(disabledScene))
            {
                disabledRuntime.Scripts.Step(disabledRuntime, 0.016f);
                Assert.Equal(1, disabledRuntime.Scripts.ActiveGraphCount);
            }

            SceneNodeGraph deepGraph = new SceneNodeGraph();
            SceneGraphNode start = deepGraph.AddNode(SceneNodeKind.EventStart, default);
            SceneGraphNode previous = start;
            for (int i = 0; i < 68; i++)
            {
                SceneGraphNode next = deepGraph.AddNode(SceneNodeKind.Action, default);
                Assert.NotNull(deepGraph.Connect(previous.Id, 0, next.Id, 0));
                previous = next;
            }

            SceneDocument deepScene = new SceneDocument { Gravity = 0f };
            deepScene.Objects.Add(new SceneObject { Id = 1, Name = "Deep", NodeGraph = deepGraph });
            using (SceneRuntime deepRuntime = new SceneRuntime(deepScene))
            {
                deepRuntime.Scripts.Step(deepRuntime, 0.016f);
                Assert.True(deepRuntime.Scripts.LastExecutedNodes > 0);
            }

            SceneNodeGraph simpleGraph = new SceneNodeGraph();
            SceneGraphNode action = simpleGraph.AddNode(SceneNodeKind.Action, default);
            MethodInfo executeNode = typeof(SceneNodeScriptSystem).GetMethod("ExecuteNode", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(executeNode);
            Type stateType = typeof(SceneNodeScriptSystem).GetNestedType("GraphRuntimeState", BindingFlags.NonPublic);
            Assert.NotNull(stateType);
            object state = Activator.CreateInstance(stateType);
            SceneNodeScriptSystem scripts = new SceneNodeScriptSystem();
            executeNode.Invoke(scripts, new object[]
            {
                null, new SceneObject { Id = 1, Name = "Owner" }, simpleGraph, action, state, 0, new HashSet<int>(), 0
            });
            MethodInfo isPressed = typeof(SceneNodeScriptSystem).GetMethod("IsInputPressed",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(isPressed);
            using SceneRuntime nullInputRuntime = new SceneRuntime(new SceneDocument { Gravity = 0f });
            FieldInfo inputField = typeof(SceneRuntime).GetField("<Input>k__BackingField",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(inputField);
            inputField.SetValue(nullInputRuntime, null);
            Assert.False((bool) isPressed.Invoke(null, new object[] { nullInputRuntime, SceneNodeInputEvent.Action }));
        }
    }
}
