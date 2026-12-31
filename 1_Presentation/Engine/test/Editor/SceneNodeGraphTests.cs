using System;
using System.Collections.Generic;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Editor
{
    /// <summary>
    ///     Tests for visual script node graphs: model validation, serialization, runtime execution and editor operations.
    /// </summary>
    public class SceneNodeGraphTests
    {
        /// <summary>
        /// Adds the script object using the specified scene
        /// </summary>
        /// <param name="scene">The scene</param>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="physicsEnabled">The physics enabled</param>
        /// <param name="active">The active</param>
        /// <returns>The scene object</returns>
        private static SceneObject AddScriptObject(SceneDocument scene, int id, string name, bool physicsEnabled = false,
            bool active = true)
        {
            SceneObject sceneObject = new SceneObject
            {
                Id = id,
                Name = name,
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(100f + (id * 50f), 100f),
                Size = new Vector2F(20f, 20f),
                PhysicsEnabled = physicsEnabled,
                Active = active,
                Visible = true
            };
            scene.Objects.Add(sceneObject);
            scene.NextId = Math.Max(scene.NextId, id + 1);
            return sceneObject;
        }

        /// <summary>
        /// Tests that node graph connects validates cycles removes and clones
        /// </summary>
        [Fact]
        public void NodeGraph_ConnectsValidatesCyclesRemovesAndClones()
        {
            SceneNodeGraph graph = new SceneNodeGraph {Name = "Graph"};
            SceneGraphNode start = graph.AddNode(SceneNodeKind.EventStart, new Vector2F(10f, 20f));
            SceneGraphNode branch = graph.AddNode(SceneNodeKind.Branch, new Vector2F(200f, 20f));
            SceneGraphNode action = graph.AddNode(SceneNodeKind.Action, new Vector2F(400f, 20f));
            SceneGraphNode log = graph.AddNode(SceneNodeKind.Log, new Vector2F(400f, 160f));
            action.Title = "Play";
            log.Message = "hello";

            Assert.Equal(1, start.Id);
            Assert.Equal(2, branch.Id);
            Assert.Equal(3, action.Id);
            Assert.Equal(4, log.Id);

            Assert.True(graph.CanConnect(start.Id, SceneNodePins.ExecOutput, branch.Id, SceneNodePins.ExecInput,
                out string error), error);
            SceneGraphLink first = graph.Connect(start.Id, SceneNodePins.ExecOutput, branch.Id, SceneNodePins.ExecInput);
            Assert.NotNull(first);
            Assert.Equal(1, first.Id);
            Assert.NotNull(graph.Connect(branch.Id, SceneNodePins.ExecOutput, action.Id, SceneNodePins.ExecInput));
            Assert.NotNull(graph.Connect(branch.Id, SceneNodePins.BranchFalseOutput, log.Id, SceneNodePins.ExecInput));

            Assert.False(graph.CanConnect(action.Id, SceneNodePins.ExecOutput, branch.Id, SceneNodePins.ExecInput,
                out error));
            Assert.Contains("cycle", error, StringComparison.OrdinalIgnoreCase);
            Assert.False(graph.CanConnect(action.Id, SceneNodePins.ExecOutput, action.Id, SceneNodePins.ExecInput,
                out error));
            Assert.Contains("itself", error, StringComparison.OrdinalIgnoreCase);
            Assert.False(graph.CanConnect(branch.Id, 2, action.Id, SceneNodePins.ExecInput, out error));
            Assert.Contains("output pin", error, StringComparison.OrdinalIgnoreCase);
            Assert.False(graph.CanConnect(action.Id, SceneNodePins.ExecOutput, start.Id, SceneNodePins.ExecInput,
                out error));
            Assert.Contains("input pin", error, StringComparison.OrdinalIgnoreCase);
            Assert.False(graph.CanConnect(99, 0, action.Id, 0, out error));
            Assert.Contains("not found", error, StringComparison.OrdinalIgnoreCase);

            Assert.True(graph.Validate(out error), error);

            SceneGraphNode tick = graph.AddNode(SceneNodeKind.EventTick, new Vector2F(10f, 160f));
            int linkCount = graph.Links.Count;
            SceneGraphLink replacement = graph.Connect(tick.Id, SceneNodePins.ExecOutput, branch.Id,
                SceneNodePins.ExecInput);
            Assert.NotNull(replacement);
            Assert.Equal(linkCount, graph.Links.Count);
            Assert.Equal(tick.Id, graph.GetIncomingLink(branch.Id, SceneNodePins.ExecInput).FromNodeId);
            Assert.Single(graph.GetOutgoingLinks(branch.Id, SceneNodePins.BranchFalseOutput));

            SceneNodeGraph clone = graph.Clone();
            Assert.NotSame(graph, clone);
            Assert.NotSame(graph.Nodes[0], clone.Nodes[0]);
            Assert.NotSame(graph.Links[0], clone.Links[0]);
            clone.Nodes[2].Title = "Cloned title";
            clone.Nodes[2].Value = new Vector2F(9f, 8f);
            clone.Nodes[3].Message = "changed";
            clone.Links[0].FromPin = 1;
            Assert.Equal("Play", graph.Nodes[2].Title);
            Assert.NotEqual(new Vector2F(9f, 8f), graph.Nodes[2].Value);
            Assert.Equal("hello", graph.Nodes[3].Message);
            Assert.Equal(0, graph.Links[0].FromPin);
            Assert.True(clone.Validate(out error), error);

            int linksBeforeRemove = graph.Links.Count;
            Assert.True(graph.RemoveNode(action.Id));
            Assert.Null(graph.FindNode(action.Id));
            Assert.True(graph.Links.Count < linksBeforeRemove);
            Assert.DoesNotContain(graph.Links, link => link.FromNodeId == action.Id || link.ToNodeId == action.Id);
            Assert.False(graph.RemoveNode(action.Id));
            Assert.False(graph.RemoveLink(9999));
            Assert.True(graph.Validate(out error), error);
        }

        /// <summary>
        /// Tests that node graph serialization round trips and clones scene object
        /// </summary>
        [Fact]
        public void NodeGraph_SerializationRoundTripsAndClonesSceneObject()
        {
            SceneDocument scene = new SceneDocument {Name = "Graph Scene", Gravity = 0f};
            SceneNodeGraph graph = new SceneNodeGraph {Name = "Script Graph", Enabled = false};
            SceneGraphNode start = graph.AddNode(SceneNodeKind.EventStart, new Vector2F(12.5f, 34.25f));
            SceneGraphNode branch = graph.AddNode(SceneNodeKind.Branch, new Vector2F(250f, 60f));
            branch.Condition = SceneNodeConditionKind.TargetActive;
            branch.TargetObjectId = 7;
            branch.Title = "If Target";
            SceneGraphNode action = graph.AddNode(SceneNodeKind.Action, new Vector2F(480f, 90f));
            action.ActionKind = SceneActionKind.ApplyImpulse;
            action.TargetObjectId = -1;
            action.ClipId = 3;
            action.Value = new Vector2F(120.5f, -60.25f);
            action.BoolValue = false;
            action.Enabled = false;
            SceneGraphNode input = graph.AddNode(SceneNodeKind.EventInput, new Vector2F(20f, 220f));
            input.InputEvent = SceneNodeInputEvent.Fire;
            SceneGraphNode delay = graph.AddNode(SceneNodeKind.Delay, new Vector2F(260f, 240f));
            delay.DelaySeconds = 2.75f;
            SceneGraphNode log = graph.AddNode(SceneNodeKind.Log, new Vector2F(500f, 300f));
            log.Message = "Timer & done";
            Assert.NotNull(graph.Connect(start.Id, SceneNodePins.ExecOutput, branch.Id, SceneNodePins.ExecInput));
            Assert.NotNull(graph.Connect(branch.Id, SceneNodePins.ExecOutput, action.Id, SceneNodePins.ExecInput));
            Assert.NotNull(graph.Connect(input.Id, SceneNodePins.ExecOutput, delay.Id, SceneNodePins.ExecInput));
            Assert.NotNull(graph.Connect(delay.Id, SceneNodePins.ExecOutput, log.Id, SceneNodePins.ExecInput));

            SceneObject owner = AddScriptObject(scene, 1, "Owner");
            owner.NodeGraph = graph;
            string json = SceneDocumentCodec.Serialize(scene);
            Assert.Contains("NodeGraph", json);
            Assert.True(SceneDocumentCodec.TryDeserialize(json, out SceneDocument loaded));
            SceneObject loadedOwner = loaded.FindObject(1);
            Assert.NotNull(loadedOwner?.NodeGraph);
            SceneNodeGraph restored = loadedOwner.NodeGraph;
            Assert.Equal("Script Graph", restored.Name);
            Assert.False(restored.Enabled);
            Assert.Equal(graph.Nodes.Count, restored.Nodes.Count);
            Assert.Equal(graph.Links.Count, restored.Links.Count);
            Assert.Equal(graph.NextNodeId, restored.NextNodeId);
            Assert.Equal(graph.NextLinkId, restored.NextLinkId);
            Assert.True(restored.Validate(out string error), error);

            SceneGraphNode restoredBranch = restored.FindNode(branch.Id);
            Assert.Equal(SceneNodeConditionKind.TargetActive, restoredBranch.Condition);
            Assert.Equal(7, restoredBranch.TargetObjectId);
            Assert.Equal("If Target", restoredBranch.Title);
            Assert.Equal(12.5f, restored.FindNode(start.Id).Position.X, 3);
            Assert.Equal(34.25f, restored.FindNode(start.Id).Position.Y, 3);
            SceneGraphNode restoredAction = restored.FindNode(action.Id);
            Assert.Equal(SceneActionKind.ApplyImpulse, restoredAction.ActionKind);
            Assert.Equal(-1, restoredAction.TargetObjectId);
            Assert.Equal(3, restoredAction.ClipId);
            Assert.Equal(120.5f, restoredAction.Value.X, 3);
            Assert.Equal(-60.25f, restoredAction.Value.Y, 3);
            Assert.False(restoredAction.BoolValue);
            Assert.False(restoredAction.Enabled);
            Assert.Equal(SceneNodeInputEvent.Fire, restored.FindNode(input.Id).InputEvent);
            Assert.Equal(2.75f, restored.FindNode(delay.Id).DelaySeconds, 3);
            Assert.Equal("Timer & done", restored.FindNode(log.Id).Message);

            SceneObject clone = owner.Clone();
            Assert.NotSame(graph, clone.NodeGraph);
            Assert.NotSame(graph.Nodes[0], clone.NodeGraph.Nodes[0]);
            clone.NodeGraph.Nodes[0].Title = "Changed";
            clone.NodeGraph.Links[0].ToPin = 1;
            Assert.Equal(string.Empty, owner.NodeGraph.Nodes[0].Title);
            Assert.Equal(SceneNodePins.ExecInput, owner.NodeGraph.Links[0].ToPin);
            Assert.Equal("Action: Play Audio", SceneNodeGraph.CreateStarterGraph().FindNode(2).GetDisplayTitle());
        }

        /// <summary>
        /// Tests that sample scene contains valid goal blueprint
        /// </summary>
        [Fact]
        public void SampleScene_ContainsValidGoalBlueprint()
        {
            SceneDocument scene = SceneDocument.CreateSampleScene();
            SceneObject goal = scene.FindObject(15);
            Assert.NotNull(goal?.NodeGraph);
            Assert.Equal("Goal Blueprint", goal.NodeGraph.Name);
            Assert.Equal(7, goal.NodeGraph.Nodes.Count);
            Assert.Equal(5, goal.NodeGraph.Links.Count);
            Assert.True(goal.NodeGraph.Validate(out string error), error);
            Assert.Contains(goal.NodeGraph.Nodes, node => node.Kind == SceneNodeKind.EventTrigger);
            Assert.Contains(goal.NodeGraph.Nodes, node => node.Kind == SceneNodeKind.Branch &&
                                                         node.Condition == SceneNodeConditionKind.TargetActive);
            Assert.Contains(goal.NodeGraph.Nodes, node => node.Kind == SceneNodeKind.Action &&
                                                         node.ActionKind == SceneActionKind.PlayAnimation);
        }

        /// <summary>
        /// Tests that node script runtime executes events branches fanout and delays
        /// </summary>
        [Fact]
        public void NodeScriptRuntime_ExecutesEventsBranchesFanoutAndDelays()
        {
            SceneDocument scene = new SceneDocument
            {
                Name = "Node Runtime",
                Gravity = 0f,
                Camera = new SceneCamera2D {Enabled = false}
            };
            SceneObject owner = AddScriptObject(scene, 1, "Script Owner");
            SceneObject deactivated = AddScriptObject(scene, 2, "Deactivate Me");
            SceneObject mover = AddScriptObject(scene, 3, "Velocity Target");
            SceneObject delayed = AddScriptObject(scene, 4, "Delay Target");
            SceneObject victim = AddScriptObject(scene, 5, "Destroy Me");

            SceneNodeGraph graph = new SceneNodeGraph {Name = "Runtime Graph"};
            SceneGraphNode start = graph.AddNode(SceneNodeKind.EventStart, new Vector2F(0f, 0f));
            SceneGraphNode setActive = graph.AddNode(SceneNodeKind.Action, new Vector2F(220f, 0f));
            setActive.ActionKind = SceneActionKind.SetActive;
            setActive.TargetObjectId = 2;
            setActive.BoolValue = false;
            SceneGraphNode destroy = graph.AddNode(SceneNodeKind.Action, new Vector2F(220f, 120f));
            destroy.ActionKind = SceneActionKind.Destroy;
            destroy.TargetObjectId = 5;
            SceneGraphNode tick = graph.AddNode(SceneNodeKind.EventTick, new Vector2F(0f, 240f));
            SceneGraphNode branch = graph.AddNode(SceneNodeKind.Branch, new Vector2F(220f, 240f));
            branch.Condition = SceneNodeConditionKind.InputJump;
            SceneGraphNode jumpTrue = graph.AddNode(SceneNodeKind.Action, new Vector2F(460f, 210f));
            jumpTrue.ActionKind = SceneActionKind.SetVelocity;
            jumpTrue.TargetObjectId = 3;
            jumpTrue.Value = new Vector2F(25f, -30f);
            SceneGraphNode jumpFalse = graph.AddNode(SceneNodeKind.Action, new Vector2F(460f, 320f));
            jumpFalse.ActionKind = SceneActionKind.SetVelocity;
            jumpFalse.TargetObjectId = 3;
            jumpFalse.Value = new Vector2F(-10f, 0f);
            SceneGraphNode delay = graph.AddNode(SceneNodeKind.Delay, new Vector2F(220f, 450f));
            delay.DelaySeconds = 0.15f;
            SceneGraphNode delayedAction = graph.AddNode(SceneNodeKind.Action, new Vector2F(460f, 450f));
            delayedAction.ActionKind = SceneActionKind.SetActive;
            delayedAction.TargetObjectId = 4;
            delayedAction.BoolValue = false;

            Assert.NotNull(graph.Connect(start.Id, SceneNodePins.ExecOutput, setActive.Id, SceneNodePins.ExecInput));
            Assert.NotNull(graph.Connect(start.Id, SceneNodePins.ExecOutput, destroy.Id, SceneNodePins.ExecInput));
            Assert.NotNull(graph.Connect(tick.Id, SceneNodePins.ExecOutput, branch.Id, SceneNodePins.ExecInput));
            Assert.NotNull(graph.Connect(branch.Id, SceneNodePins.ExecOutput, jumpTrue.Id, SceneNodePins.ExecInput));
            Assert.NotNull(graph.Connect(branch.Id, SceneNodePins.BranchFalseOutput, jumpFalse.Id,
                SceneNodePins.ExecInput));
            Assert.NotNull(graph.Connect(tick.Id, SceneNodePins.ExecOutput, delay.Id, SceneNodePins.ExecInput));
            Assert.NotNull(graph.Connect(delay.Id, SceneNodePins.ExecOutput, delayedAction.Id,
                SceneNodePins.ExecInput));
            Assert.True(graph.Validate(out string error), error);
            owner.NodeGraph = graph;

            using SceneRuntime runtime = new SceneRuntime(scene);
            runtime.Step(0.05f);

            Assert.Equal(1, runtime.Scripts.ActiveGraphCount);
            Assert.Equal(2, runtime.Scripts.LastEventFirings);
            Assert.True(runtime.Scripts.LastExecutedNodes >= 3);
            Assert.False(deactivated.Active);
            Assert.False(victim.Active);
            Assert.False(victim.Visible);
            Assert.True(delayed.Active);
            Assert.Equal(new Vector2F(-10f, 0f), mover.Velocity);
            Assert.Equal(0, runtime.Scripts.LastTimersCompleted);

            runtime.Input.Set(new SceneInputState {Jump = true});
            runtime.Step(0.05f);
            Assert.Equal(25f, mover.Velocity.X, 3);
            Assert.Equal(-30f, mover.Velocity.Y, 3);
            Assert.Equal(1, runtime.Scripts.LastEventFirings);
            Assert.True(delayed.Active);
            Assert.Equal(0, runtime.Scripts.LastTimersCompleted);

            runtime.Step(0.05f);
            Assert.Equal(-10f, mover.Velocity.X, 3);
            Assert.Equal(0f, mover.Velocity.Y, 3);
            Assert.False(delayed.Active);
            Assert.Equal(1, runtime.Scripts.LastTimersCompleted);
        }

        /// <summary>
        /// Tests that node script runtime trigger event targets triggering object
        /// </summary>
        [Fact]
        public void NodeScriptRuntime_TriggerEventTargetsTriggeringObject()
        {
            SceneDocument scene = new SceneDocument
            {
                Name = "Node Trigger Runtime",
                Gravity = 0f,
                Camera = new SceneCamera2D {Enabled = false}
            };
            SceneObject sensor = AddScriptObject(scene, 1, "Sensor", true);
            sensor.Static = true;
            sensor.IsTrigger = true;
            sensor.Position = new Vector2F(200f, 200f);
            sensor.Size = new Vector2F(40f, 40f);
            SceneObject mover = AddScriptObject(scene, 2, "Mover", true);
            mover.Shape = SceneShapeKind.Circle;
            mover.Position = new Vector2F(100f, 200f);
            mover.Size = new Vector2F(20f, 20f);
            mover.Velocity = new Vector2F(200f, 0f);
            mover.Friction = 0f;
            mover.Restitution = 0f;

            SceneNodeGraph graph = new SceneNodeGraph {Name = "Door Trap"};
            SceneGraphNode trigger = graph.AddNode(SceneNodeKind.EventTrigger, new Vector2F(20f, 20f));
            SceneGraphNode blind = graph.AddNode(SceneNodeKind.Action, new Vector2F(260f, 20f));
            blind.ActionKind = SceneActionKind.SetActive;
            blind.TargetObjectId = -1;
            blind.BoolValue = false;
            Assert.NotNull(graph.Connect(trigger.Id, SceneNodePins.ExecOutput, blind.Id, SceneNodePins.ExecInput));
            sensor.NodeGraph = graph;

            bool fired = false;
            using SceneRuntime runtime = new SceneRuntime(scene);
            for (int i = 0; i < 40 && mover.Active; i++)
            {
                runtime.Step(0.05f);
                if (runtime.Scripts.LastEventFirings > 0)
                {
                    fired = true;
                }
            }

            Assert.False(mover.Active);
            Assert.True(fired);
        }

        /// <summary>
        /// Tests that node script runtime ignores disabled graphs and nodes
        /// </summary>
        [Fact]
        public void NodeScriptRuntime_IgnoresDisabledGraphsAndNodes()
        {
            SceneDocument scene = new SceneDocument
            {
                Name = "Disabled Graph",
                Gravity = 0f,
                Camera = new SceneCamera2D {Enabled = false}
            };
            SceneObject owner = AddScriptObject(scene, 1, "Owner");
            SceneObject target = AddScriptObject(scene, 2, "Target");
            SceneNodeGraph graph = new SceneNodeGraph {Name = "Disabled", Enabled = false};
            SceneGraphNode start = graph.AddNode(SceneNodeKind.EventStart, Vector2F.Zero);
            SceneGraphNode action = graph.AddNode(SceneNodeKind.Action, new Vector2F(200f, 0f));
            action.ActionKind = SceneActionKind.Destroy;
            action.TargetObjectId = 2;
            Assert.NotNull(graph.Connect(start.Id, SceneNodePins.ExecOutput, action.Id, SceneNodePins.ExecInput));
            owner.NodeGraph = graph;

            using (SceneRuntime runtime = new SceneRuntime(scene))
            {
                runtime.Step(0.05f);
                Assert.Equal(0, runtime.Scripts.ActiveGraphCount);
                Assert.True(target.Active);
            }

            graph.Enabled = true;
            action.Enabled = false;
            using (SceneRuntime runtime = new SceneRuntime(scene))
            {
                runtime.Step(0.05f);
                Assert.Equal(1, runtime.Scripts.ActiveGraphCount);
                Assert.Equal(1, runtime.Scripts.LastEventFirings);
                Assert.True(target.Active);
            }
        }

        /// <summary>
        /// Tests that editor state creates etches edits undoes and blocks graphs while playing
        /// </summary>
        [Fact]
        public void EditorState_CreatesEtchesEditsUndoesAndBlocksGraphsWhilePlaying()
        {
            EditorState editor = TestEditorScenes.CreateWithSampleScene();
            SceneObject owner = editor.Scene.FindObject(16);
            Assert.NotNull(owner);
            Assert.Null(owner.NodeGraph);

            SceneNodeGraph graph = editor.EnsureNodeGraph(owner);
            Assert.NotNull(graph);
            Assert.Equal("Patrol Drone Nodes", graph.Name);
            Assert.Equal(2, graph.Nodes.Count);
            Assert.Single(graph.Links);
            Assert.True(graph.Validate(out string error), error);
            Assert.Same(graph, editor.EnsureNodeGraph(owner));

            SceneGraphNode branch = editor.AddGraphNode(owner, SceneNodeKind.Branch);
            Assert.NotNull(branch);
            Assert.Equal(3, graph.Nodes.Count);
            SceneGraphLink extra = editor.ConnectGraphNodes(owner, 2, SceneNodePins.ExecOutput, branch.Id,
                SceneNodePins.ExecInput, out error);
            Assert.NotNull(extra);
            Assert.Equal(2, graph.Links.Count);

            Assert.Null(editor.ConnectGraphNodes(owner, branch.Id, SceneNodePins.ExecOutput, 2,
                SceneNodePins.ExecInput, out error));
            Assert.Contains("cycle", error, StringComparison.OrdinalIgnoreCase);
            Assert.Null(editor.ConnectGraphNodes(owner, 2, SceneNodePins.ExecOutput, 1, SceneNodePins.ExecInput,
                out error));
            Assert.Contains("input pin", error, StringComparison.OrdinalIgnoreCase);

            Assert.True(editor.RemoveGraphNode(owner, branch.Id));
            Assert.Equal(2, graph.Nodes.Count);
            Assert.Single(graph.Links);
            Assert.True(editor.Undo());
            SceneNodeGraph restored = editor.Scene.FindObject(16).NodeGraph;
            Assert.NotNull(restored);
            Assert.Equal(3, restored.Nodes.Count);
            Assert.Equal(2, restored.Links.Count);
            Assert.True(restored.Validate(out error), error);

            Assert.True(editor.DeleteNodeGraph(editor.Scene.FindObject(16)));
            Assert.Null(editor.Scene.FindObject(16).NodeGraph);
            Assert.True(editor.Undo());
            Assert.NotNull(editor.Scene.FindObject(16).NodeGraph);

            editor.Play();
            SceneObject playingOwner = editor.Scene.FindObject(16);
            Assert.Null(editor.AddGraphNode(playingOwner, SceneNodeKind.Log));
            Assert.False(editor.RemoveGraphNode(playingOwner, 1));
            Assert.False(editor.DeleteNodeGraph(playingOwner));
            Assert.Null(editor.EnsureNodeGraph(editor.Scene.FindObject(1)));
            Assert.Null(editor.ConnectGraphNodes(playingOwner, 1, 0, 2, 0, out error));
            Assert.Contains("Stop play", error, StringComparison.OrdinalIgnoreCase);
            editor.Stop();
        }
    }
}
