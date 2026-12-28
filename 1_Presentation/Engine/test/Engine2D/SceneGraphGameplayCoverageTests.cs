using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Audio.Interfaces;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>
    ///     Broad unit coverage for visual node graphs, the node-script runtime and gameplay behaviors/actions.
    /// </summary>
    public class SceneGraphGameplayCoverageTests
    {
        /// <summary>
        /// The recording player class
        /// </summary>
        /// <seealso cref="IPlayer"/>
        private sealed class RecordingPlayer : IPlayer
        {
            /// <summary>
            /// Gets or sets the value of the playing
            /// </summary>
            public bool Playing { get; private set; }
            /// <summary>
            /// Gets or sets the value of the paused
            /// </summary>
            public bool Paused { get; private set; }
            /// <summary>
            /// Gets or sets the value of the last play
            /// </summary>
            public string LastPlay { get; private set; }
            public event EventHandler PlaybackFinished;

            /// <summary>
            /// Plays the file name
            /// </summary>
            /// <param name="fileName">The file name</param>
            public Task Play(string fileName)
            {
                LastPlay = fileName;
                Playing = true;
                return Task.CompletedTask;
            }

            /// <summary>
            /// Plays the loop using the specified file name
            /// </summary>
            /// <param name="fileName">The file name</param>
            /// <param name="loop">The loop</param>
            public Task PlayLoop(string fileName, bool loop)
            {
                LastPlay = fileName;
                Playing = true;
                return Task.CompletedTask;
            }

            /// <summary>
            /// Pauses this instance
            /// </summary>
            public Task Pause()
            {
                Paused = true;
                return Task.CompletedTask;
            }

            /// <summary>
            /// Resumes this instance
            /// </summary>
            public Task Resume()
            {
                Paused = false;
                return Task.CompletedTask;
            }

            /// <summary>
            /// Stops this instance
            /// </summary>
            public Task Stop()
            {
                Playing = false;
                return Task.CompletedTask;
            }

            /// <summary>
            /// Sets the volume using the specified percent
            /// </summary>
            /// <param name="percent">The percent</param>
            public Task SetVolume(byte percent) => Task.CompletedTask;
        }

        /// <summary>
        /// The recording player factory class
        /// </summary>
        private sealed class RecordingPlayerFactory
        {
            /// <summary>
            /// Gets the value of the players
            /// </summary>
            public List<RecordingPlayer> Players { get; } = new List<RecordingPlayer>();

            /// <summary>
            /// Creates this instance
            /// </summary>
            /// <returns>The player</returns>
            public IPlayer Create()
            {
                RecordingPlayer player = new RecordingPlayer();
                Players.Add(player);
                return player;
            }
        }

        /// <summary>
        /// Creates the scene using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <returns>The scene document</returns>
        private static SceneDocument CreateScene(string name)
        {
            return new SceneDocument
            {
                Name = name,
                Gravity = 0f,
                Camera = new SceneCamera2D { Enabled = false }
            };
        }

        /// <summary>
        /// Adds the object using the specified scene
        /// </summary>
        /// <param name="scene">The scene</param>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="physics">The physics</param>
        /// <param name="active">The active</param>
        /// <returns>The scene object</returns>
        private static SceneObject AddObject(SceneDocument scene, int id, string name, float x = 0f, float y = 0f,
            bool physics = false, bool active = true)
        {
            SceneObject sceneObject = new SceneObject
            {
                Id = id,
                Name = name,
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(x, y),
                Size = new Vector2F(20f, 20f),
                PhysicsEnabled = physics,
                Active = active,
                Visible = true
            };
            scene.Objects.Add(sceneObject);
            scene.NextId = Math.Max(scene.NextId, id + 1);
            return sceneObject;
        }

        /// <summary>
        /// Tests that scene node pins nodes and links expose defaults titles and deep clones
        /// </summary>
        [Fact]
        public void SceneNodePins_NodesAndLinks_ExposeDefaultsTitlesAndDeepClones()
        {
            Assert.Equal(0, SceneNodePins.ExecInput);
            Assert.Equal(0, SceneNodePins.ExecOutput);
            Assert.Equal(1, SceneNodePins.BranchFalseOutput);

            int attribute = SceneNodePins.AttributeId(5, 3);
            Assert.Equal(1000000 + (5 * 16) + 3, attribute);
            Assert.True(SceneNodePins.TryDecodeAttribute(attribute, out int nodeId, out int pin));
            Assert.Equal(5, nodeId);
            Assert.Equal(3, pin);

            Assert.False(SceneNodePins.TryDecodeAttribute(999999, out nodeId, out pin));
            Assert.Equal(0, nodeId);
            Assert.Equal(0, pin);
            Assert.False(SceneNodePins.TryDecodeAttribute(1000000, out nodeId, out pin));
            Assert.Equal(0, nodeId);
            Assert.Equal(0, pin);

            Assert.True(SceneNodePins.HasExecInput(SceneNodeKind.Action));
            Assert.True(SceneNodePins.HasExecInput(SceneNodeKind.Branch));
            Assert.True(SceneNodePins.HasExecInput(SceneNodeKind.Delay));
            Assert.True(SceneNodePins.HasExecInput(SceneNodeKind.Log));
            Assert.False(SceneNodePins.HasExecInput(SceneNodeKind.EventStart));
            Assert.False(SceneNodePins.HasExecInput(SceneNodeKind.EventTick));
            Assert.False(SceneNodePins.HasExecInput(SceneNodeKind.EventInput));
            Assert.False(SceneNodePins.HasExecInput(SceneNodeKind.EventTrigger));

            foreach (SceneNodeKind kind in Enum.GetValues(typeof(SceneNodeKind)))
            {
                Assert.True(SceneNodePins.HasExecOutput(kind));
                Assert.Equal(kind == SceneNodeKind.Branch ? 2 : 1, SceneNodePins.GetOutputPinCount(kind));
                Assert.True(SceneNodePins.IsValidOutput(kind, 0));
                Assert.True(SceneNodePins.IsValidInput(kind, 0) == SceneNodePins.HasExecInput(kind));
            }

            Assert.True(SceneNodePins.IsValidOutput(SceneNodeKind.Branch, 1));
            Assert.False(SceneNodePins.IsValidOutput(SceneNodeKind.Branch, 2));
            Assert.False(SceneNodePins.IsValidOutput(SceneNodeKind.Action, -1));
            Assert.False(SceneNodePins.IsValidInput(SceneNodeKind.Action, 1));

            SceneNodeGraph graph = new SceneNodeGraph();
            Assert.Equal("Node Graph", graph.Name);
            Assert.True(graph.Enabled);
            Assert.NotNull(graph.Nodes);
            Assert.NotNull(graph.Links);
            Assert.Equal(1, graph.NextNodeId);
            Assert.Equal(1, graph.NextLinkId);

            SceneGraphNode start = graph.AddNode(SceneNodeKind.EventStart, new Vector2F(1f, 2f));
            Assert.Equal(1, start.Id);
            Assert.Equal(SceneNodeKind.EventStart, start.Kind);
            Assert.Equal(new Vector2F(1f, 2f), start.Position);
            Assert.True(start.Enabled);
            Assert.Equal("Event Start", start.GetDisplayTitle());

            SceneGraphNode input = graph.AddNode(SceneNodeKind.EventInput, Vector2F.Zero);
            Assert.Equal(SceneNodeInputEvent.Action, input.InputEvent);
            Assert.Equal("Input: Action", input.GetDisplayTitle());
            input.InputEvent = SceneNodeInputEvent.Jump;
            Assert.Equal("Input: Jump", input.GetDisplayTitle());
            input.InputEvent = SceneNodeInputEvent.Fire;
            Assert.Equal("Input: Fire", input.GetDisplayTitle());

            SceneGraphNode tick = graph.AddNode(SceneNodeKind.EventTick, Vector2F.Zero);
            Assert.Equal("Event Tick", tick.GetDisplayTitle());
            SceneGraphNode trigger = graph.AddNode(SceneNodeKind.EventTrigger, Vector2F.Zero);
            Assert.Equal("On Trigger Enter", trigger.GetDisplayTitle());

            SceneGraphNode action = graph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            Assert.Equal(SceneActionKind.PlayAudio, action.ActionKind);
            Assert.True(action.BoolValue);
            Assert.Equal("Action: Play Audio", action.GetDisplayTitle());
            action.ActionKind = SceneActionKind.PlayAnimation;
            Assert.Equal("Action: Play Animation", action.GetDisplayTitle());
            action.ActionKind = SceneActionKind.SetVelocity;
            Assert.Equal("Action: Set Velocity", action.GetDisplayTitle());
            action.ActionKind = SceneActionKind.ApplyImpulse;
            Assert.Equal("Action: Apply Impulse", action.GetDisplayTitle());
            action.ActionKind = SceneActionKind.SetActive;
            Assert.Equal("Action: Set Active", action.GetDisplayTitle());
            action.ActionKind = SceneActionKind.Destroy;
            Assert.Equal("Action: Destroy", action.GetDisplayTitle());
            action.ActionKind = (SceneActionKind) 99;
            Assert.Equal("Action: Destroy", action.GetDisplayTitle());

            SceneGraphNode branch = graph.AddNode(SceneNodeKind.Branch, Vector2F.Zero);
            Assert.Equal(SceneNodeConditionKind.InputAction, branch.Condition);
            Assert.Equal("Branch", branch.GetDisplayTitle());
            SceneGraphNode delay = graph.AddNode(SceneNodeKind.Delay, Vector2F.Zero);
            Assert.Equal(1f, delay.DelaySeconds);
            Assert.Equal("Delay", delay.GetDisplayTitle());
            SceneGraphNode log = graph.AddNode(SceneNodeKind.Log, Vector2F.Zero);
            Assert.Equal("Node Script", log.Message);
            Assert.Equal("Log", log.GetDisplayTitle());

            log.Title = "   ";
            Assert.Equal("Log", log.GetDisplayTitle());
            log.Title = "Custom Title";
            Assert.Equal("Custom Title", log.GetDisplayTitle());

            SceneGraphNode original = new SceneGraphNode
            {
                Id = 42,
                Kind = SceneNodeKind.Action,
                Title = "Custom",
                Position = new Vector2F(3f, 4f),
                Enabled = false,
                ActionKind = SceneActionKind.ApplyImpulse,
                TargetObjectId = 7,
                ClipId = 8,
                Value = new Vector2F(9f, 10f),
                BoolValue = false,
                InputEvent = SceneNodeInputEvent.Fire,
                Condition = SceneNodeConditionKind.TargetActive,
                DelaySeconds = 2.5f,
                Message = "Message"
            };
            SceneGraphNode nodeClone = original.Clone();
            Assert.NotSame(original, nodeClone);
            Assert.Equal(original.Id, nodeClone.Id);
            Assert.Equal(original.Kind, nodeClone.Kind);
            Assert.Equal(original.Title, nodeClone.Title);
            Assert.Equal(original.Position, nodeClone.Position);
            Assert.Equal(original.Enabled, nodeClone.Enabled);
            Assert.Equal(original.ActionKind, nodeClone.ActionKind);
            Assert.Equal(original.TargetObjectId, nodeClone.TargetObjectId);
            Assert.Equal(original.ClipId, nodeClone.ClipId);
            Assert.Equal(original.Value, nodeClone.Value);
            Assert.Equal(original.BoolValue, nodeClone.BoolValue);
            Assert.Equal(original.InputEvent, nodeClone.InputEvent);
            Assert.Equal(original.Condition, nodeClone.Condition);
            Assert.Equal(original.DelaySeconds, nodeClone.DelaySeconds);
            Assert.Equal(original.Message, nodeClone.Message);

            nodeClone.Title = "Changed";
            nodeClone.Position = new Vector2F(100f, 200f);
            nodeClone.Value = new Vector2F(-1f, -2f);
            nodeClone.Message = "Changed message";
            Assert.Equal("Custom", original.Title);
            Assert.Equal(new Vector2F(3f, 4f), original.Position);
            Assert.Equal(new Vector2F(9f, 10f), original.Value);
            Assert.Equal("Message", original.Message);

            SceneGraphLink link = new SceneGraphLink
            {
                Id = 12,
                FromNodeId = 1,
                FromPin = 0,
                ToNodeId = 2,
                ToPin = 1
            };
            SceneGraphLink linkClone = link.Clone();
            Assert.NotSame(link, linkClone);
            Assert.Equal(link.Id, linkClone.Id);
            Assert.Equal(link.FromNodeId, linkClone.FromNodeId);
            Assert.Equal(link.FromPin, linkClone.FromPin);
            Assert.Equal(link.ToNodeId, linkClone.ToNodeId);
            Assert.Equal(link.ToPin, linkClone.ToPin);
            linkClone.FromPin = 1;
            linkClone.ToNodeId = 99;
            Assert.Equal(0, link.FromPin);
            Assert.Equal(2, link.ToNodeId);
        }

        /// <summary>
        /// Tests that scene node graph connects validates errors removes and clones
        /// </summary>
        [Fact]
        public void SceneNodeGraph_ConnectsValidatesErrorsRemovesAndClones()
        {
            SceneNodeGraph graph = new SceneNodeGraph { Name = "Graph" };
            SceneGraphNode start = graph.AddNode(SceneNodeKind.EventStart, new Vector2F(10f, 20f));
            SceneGraphNode branch = graph.AddNode(SceneNodeKind.Branch, new Vector2F(200f, 20f));
            SceneGraphNode action = graph.AddNode(SceneNodeKind.Action, new Vector2F(400f, 20f));
            SceneGraphNode log = graph.AddNode(SceneNodeKind.Log, new Vector2F(400f, 160f));

            Assert.True(graph.CanConnect(start.Id, SceneNodePins.ExecOutput, branch.Id, SceneNodePins.ExecInput,
                out string error));
            Assert.Equal(string.Empty, error);
            SceneGraphLink startToBranch =
                graph.Connect(start.Id, SceneNodePins.ExecOutput, branch.Id, SceneNodePins.ExecInput);
            Assert.NotNull(startToBranch);
            Assert.Equal(1, startToBranch.Id);
            SceneGraphLink trueLink =
                graph.Connect(branch.Id, SceneNodePins.ExecOutput, action.Id, SceneNodePins.ExecInput);
            SceneGraphLink falseLink =
                graph.Connect(branch.Id, SceneNodePins.BranchFalseOutput, log.Id, SceneNodePins.ExecInput);
            Assert.NotNull(trueLink);
            Assert.NotNull(falseLink);
            Assert.Same(trueLink, graph.FindLink(trueLink.Id));
            Assert.Null(graph.FindLink(9999));

            Assert.False(graph.CanConnect(99, 0, action.Id, 0, out error));
            Assert.Contains("not found", error);
            Assert.False(graph.CanConnect(action.Id, 0, 99, 0, out error));
            Assert.Contains("not found", error);
            Assert.False(graph.CanConnect(action.Id, SceneNodePins.ExecOutput, action.Id,
                SceneNodePins.ExecInput, out error));
            Assert.Contains("itself", error);
            Assert.False(graph.CanConnect(branch.Id, 2, action.Id, SceneNodePins.ExecInput, out error));
            Assert.Contains("output pin", error);
            Assert.False(graph.CanConnect(branch.Id, -1, action.Id, SceneNodePins.ExecInput, out error));
            Assert.Contains("output pin", error);
            Assert.False(graph.CanConnect(action.Id, SceneNodePins.ExecOutput, start.Id,
                SceneNodePins.ExecInput, out error));
            Assert.Contains("input pin", error);
            Assert.False(graph.CanConnect(action.Id, SceneNodePins.ExecOutput, action.Id,
                SceneNodePins.ExecInput, out error));
            Assert.False(graph.CanConnect(action.Id, SceneNodePins.ExecOutput, branch.Id,
                SceneNodePins.ExecInput, out error));
            Assert.Contains("cycle", error);

            int linksBeforeInvalid = graph.Links.Count;
            Assert.Null(graph.Connect(branch.Id, 2, action.Id, SceneNodePins.ExecInput));
            Assert.Null(graph.Connect(action.Id, SceneNodePins.ExecOutput, branch.Id, SceneNodePins.ExecInput));
            Assert.Equal(linksBeforeInvalid, graph.Links.Count);

            Assert.Null(graph.GetIncomingLink(action.Id, 1));
            Assert.Null(graph.GetIncomingLink(999, 0));
            List<SceneGraphLink> falseOutputs = graph.GetOutgoingLinks(branch.Id, SceneNodePins.BranchFalseOutput);
            Assert.Single(falseOutputs);
            Assert.Same(falseLink, falseOutputs[0]);
            falseOutputs.Clear();
            Assert.Single(graph.GetOutgoingLinks(branch.Id, SceneNodePins.BranchFalseOutput));
            Assert.Empty(graph.GetOutgoingLinks(branch.Id, 2));
            Assert.Empty(graph.GetOutgoingLinks(999, 0));

            SceneGraphNode tick = graph.AddNode(SceneNodeKind.EventTick, new Vector2F(10f, 160f));
            int linkCount = graph.Links.Count;
            SceneGraphLink replacement =
                graph.Connect(tick.Id, SceneNodePins.ExecOutput, branch.Id, SceneNodePins.ExecInput);
            Assert.NotNull(replacement);
            Assert.Equal(linkCount, graph.Links.Count);
            Assert.Null(graph.FindLink(startToBranch.Id));
            Assert.Equal(tick.Id, graph.GetIncomingLink(branch.Id, SceneNodePins.ExecInput).FromNodeId);
            Assert.True(graph.Validate(out error), error);

            SceneNodeGraph clone = graph.Clone();
            Assert.NotSame(graph, clone);
            Assert.Equal(graph.Name, clone.Name);
            Assert.Equal(graph.Enabled, clone.Enabled);
            Assert.Equal(graph.NextNodeId, clone.NextNodeId);
            Assert.Equal(graph.NextLinkId, clone.NextLinkId);
            Assert.Equal(graph.Nodes.Count, clone.Nodes.Count);
            Assert.Equal(graph.Links.Count, clone.Links.Count);
            for (int i = 0; i < graph.Nodes.Count; i++)
            {
                Assert.NotSame(graph.Nodes[i], clone.Nodes[i]);
            }

            for (int i = 0; i < graph.Links.Count; i++)
            {
                Assert.NotSame(graph.Links[i], clone.Links[i]);
            }

            clone.Nodes[2].Title = "Cloned";
            clone.Nodes[2].Value = new Vector2F(8f, 9f);
            clone.Nodes[3].Message = "Clone log";
            clone.Links[0].FromPin = 1;
            Assert.Equal(string.Empty, graph.Nodes[2].Title);
            Assert.NotEqual(new Vector2F(8f, 9f), graph.Nodes[2].Value);
            Assert.Equal("Node Script", graph.Nodes[3].Message);
            Assert.Equal(SceneNodePins.ExecOutput, graph.Links[0].FromPin);

            SceneNodeGraph sparse = new SceneNodeGraph
            {
                Name = "Sparse",
                Enabled = false,
                Nodes = null,
                Links = null
            };
            SceneNodeGraph sparseClone = sparse.Clone();
            Assert.Equal("Sparse", sparseClone.Name);
            Assert.False(sparseClone.Enabled);
            Assert.Empty(sparseClone.Nodes);
            Assert.Empty(sparseClone.Links);

            Assert.True(graph.RemoveLink(falseLink.Id));
            Assert.False(graph.RemoveLink(falseLink.Id));
            Assert.False(graph.RemoveLink(9999));
            Assert.True(graph.Validate(out error), error);

            int beforeNodeRemoval = graph.Links.Count;
            Assert.True(graph.RemoveNode(branch.Id));
            Assert.Null(graph.FindNode(branch.Id));
            Assert.True(graph.Links.Count < beforeNodeRemoval);
            Assert.DoesNotContain(graph.Links, link => link != null &&
                                                       (link.FromNodeId == branch.Id || link.ToNodeId == branch.Id));
            Assert.False(graph.RemoveNode(branch.Id));

            graph.Links.Add(null);
            Assert.True(graph.RemoveNode(action.Id));
            Assert.DoesNotContain(graph.Links, link => link == null);
            Assert.True(graph.Validate(out error), error);

            // Validation failures for each structural rule.
            SceneNodeGraph nullNodeGraph = new SceneNodeGraph();
            nullNodeGraph.Nodes.Add(null);
            Assert.False(nullNodeGraph.Validate(out error));
            Assert.Contains("null node", error);

            SceneNodeGraph zeroIdGraph = new SceneNodeGraph();
            zeroIdGraph.Nodes.Add(new SceneGraphNode { Id = 0 });
            Assert.False(zeroIdGraph.Validate(out error));
            Assert.Contains("positive and unique", error);

            SceneNodeGraph duplicateIdGraph = new SceneNodeGraph();
            duplicateIdGraph.Nodes.Add(new SceneGraphNode { Id = 1 });
            duplicateIdGraph.Nodes.Add(new SceneGraphNode { Id = 1 });
            Assert.False(duplicateIdGraph.Validate(out error));
            Assert.Contains("positive and unique", error);

            SceneNodeGraph nullLinkGraph = new SceneNodeGraph();
            nullLinkGraph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            nullLinkGraph.Links.Add(null);
            Assert.False(nullLinkGraph.Validate(out error));
            Assert.Contains("null link", error);

            SceneNodeGraph zeroLinkIdGraph = new SceneNodeGraph();
            SceneGraphNode zeroA = zeroLinkIdGraph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            SceneGraphNode zeroB = zeroLinkIdGraph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            zeroLinkIdGraph.Links.Add(new SceneGraphLink
            {
                Id = 0,
                FromNodeId = zeroA.Id,
                FromPin = SceneNodePins.ExecOutput,
                ToNodeId = zeroB.Id,
                ToPin = SceneNodePins.ExecInput
            });
            Assert.False(zeroLinkIdGraph.Validate(out error));
            Assert.Contains("positive and unique", error);

            SceneNodeGraph duplicateLinkIdGraph = new SceneNodeGraph();
            SceneGraphNode dupA = duplicateLinkIdGraph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            SceneGraphNode dupB = duplicateLinkIdGraph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            SceneGraphNode dupC = duplicateLinkIdGraph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            duplicateLinkIdGraph.Links.Add(new SceneGraphLink
            {
                Id = 1,
                FromNodeId = dupA.Id,
                FromPin = SceneNodePins.ExecOutput,
                ToNodeId = dupB.Id,
                ToPin = SceneNodePins.ExecInput
            });
            duplicateLinkIdGraph.Links.Add(new SceneGraphLink
            {
                Id = 1,
                FromNodeId = dupB.Id,
                FromPin = SceneNodePins.ExecOutput,
                ToNodeId = dupC.Id,
                ToPin = SceneNodePins.ExecInput
            });
            Assert.False(duplicateLinkIdGraph.Validate(out error));
            Assert.Contains("positive and unique", error);

            SceneNodeGraph missingEndpointGraph = new SceneNodeGraph();
            SceneGraphNode missingA = missingEndpointGraph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            missingEndpointGraph.Links.Add(new SceneGraphLink
            {
                Id = 1,
                FromNodeId = missingA.Id,
                FromPin = SceneNodePins.ExecOutput,
                ToNodeId = 999,
                ToPin = SceneNodePins.ExecInput
            });
            Assert.False(missingEndpointGraph.Validate(out error));
            Assert.Contains("missing node", error);

            SceneNodeGraph invalidPinGraph = new SceneNodeGraph();
            SceneGraphNode pinA = invalidPinGraph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            SceneGraphNode pinB = invalidPinGraph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            invalidPinGraph.Links.Add(new SceneGraphLink
            {
                Id = 1,
                FromNodeId = pinA.Id,
                FromPin = 3,
                ToNodeId = pinB.Id,
                ToPin = SceneNodePins.ExecInput
            });
            Assert.False(invalidPinGraph.Validate(out error));
            Assert.Contains("invalid pin", error);

            SceneNodeGraph cycleGraph = new SceneNodeGraph();
            SceneGraphNode cycleA = cycleGraph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            SceneGraphNode cycleB = cycleGraph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            SceneGraphNode cycleC = cycleGraph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            cycleGraph.Links.Add(new SceneGraphLink
            {
                Id = 1,
                FromNodeId = cycleA.Id,
                FromPin = SceneNodePins.ExecOutput,
                ToNodeId = cycleB.Id,
                ToPin = SceneNodePins.ExecInput
            });
            cycleGraph.Links.Add(new SceneGraphLink
            {
                Id = 2,
                FromNodeId = cycleB.Id,
                FromPin = SceneNodePins.ExecOutput,
                ToNodeId = cycleC.Id,
                ToPin = SceneNodePins.ExecInput
            });
            cycleGraph.Links.Add(new SceneGraphLink
            {
                Id = 3,
                FromNodeId = cycleC.Id,
                FromPin = SceneNodePins.ExecOutput,
                ToNodeId = cycleA.Id,
                ToPin = SceneNodePins.ExecInput
            });
            Assert.False(cycleGraph.Validate(out error));
            Assert.Contains("execution cycle", error);

            SceneNodeGraph selfCycleGraph = new SceneNodeGraph();
            SceneGraphNode self = selfCycleGraph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            selfCycleGraph.Links.Add(new SceneGraphLink
            {
                Id = 1,
                FromNodeId = self.Id,
                FromPin = SceneNodePins.ExecOutput,
                ToNodeId = self.Id,
                ToPin = SceneNodePins.ExecInput
            });
            Assert.False(selfCycleGraph.Validate(out error));
            Assert.Contains("execution cycle", error);

            SceneNodeGraph resetIds = new SceneNodeGraph { NextNodeId = 0, NextLinkId = 0 };
            SceneGraphNode resetA = resetIds.AddNode(SceneNodeKind.Log, Vector2F.Zero);
            SceneGraphNode resetB = resetIds.AddNode(SceneNodeKind.Log, Vector2F.Zero);
            Assert.Equal(1, resetA.Id);
            Assert.Equal(2, resetB.Id);
            SceneGraphLink resetLink =
                resetIds.Connect(resetA.Id, SceneNodePins.ExecOutput, resetB.Id, SceneNodePins.ExecInput);
            Assert.NotNull(resetLink);
            Assert.Equal(1, resetLink.Id);
            Assert.True(resetIds.Validate(out error), error);
        }

        /// <summary>
        /// Tests that scene node graph finds free positions and creates starter graph
        /// </summary>
        [Fact]
        public void SceneNodeGraph_FindsFreePositionsAndCreatesStarterGraph()
        {
            SceneNodeGraph graph = new SceneNodeGraph();
            Assert.Equal(new Vector2F(40f, 40f), graph.FindFreeNodePosition());
            graph.AddNode(SceneNodeKind.EventStart, new Vector2F(40f, 40f));
            Assert.Equal(new Vector2F(280f, 40f), graph.FindFreeNodePosition());
            graph.Nodes.Add(null);
            Assert.Equal(new Vector2F(280f, 40f), graph.FindFreeNodePosition());

            SceneNodeGraph full = new SceneNodeGraph();
            for (int row = 0; row < 32; row++)
            {
                for (int column = 0; column < 8; column++)
                {
                    full.AddNode(SceneNodeKind.EventStart,
                        new Vector2F(40f + (column * 240f), 40f + (row * 130f)));
                }
            }

            Assert.Equal(new Vector2F(40f + (full.Nodes.Count * 24f), 40f + (full.Nodes.Count * 18f)),
                full.FindFreeNodePosition());

            SceneNodeGraph starter = SceneNodeGraph.CreateStarterGraph();
            Assert.Equal("Node Script", starter.Name);
            Assert.True(starter.Enabled);
            Assert.Equal(2, starter.Nodes.Count);
            Assert.Single(starter.Links);
            SceneGraphNode start = starter.FindNode(1);
            SceneGraphNode action = starter.FindNode(2);
            Assert.NotNull(start);
            Assert.NotNull(action);
            Assert.Equal(SceneNodeKind.EventStart, start.Kind);
            Assert.Equal(new Vector2F(40f, 60f), start.Position);
            Assert.Equal("Event Start", start.GetDisplayTitle());
            Assert.Equal(SceneNodeKind.Action, action.Kind);
            Assert.Equal(new Vector2F(320f, 60f), action.Position);
            Assert.Equal(SceneActionKind.PlayAudio, action.ActionKind);
            Assert.Equal(0, action.TargetObjectId);
            Assert.Equal(0, action.ClipId);
            Assert.Equal("Action: Play Audio", action.GetDisplayTitle());
            SceneGraphLink link = starter.Links[0];
            Assert.Equal(start.Id, link.FromNodeId);
            Assert.Equal(SceneNodePins.ExecOutput, link.FromPin);
            Assert.Equal(action.Id, link.ToNodeId);
            Assert.Equal(SceneNodePins.ExecInput, link.ToPin);
            Assert.True(starter.Validate(out string error), error);
            Assert.Equal(3, starter.NextNodeId);
            Assert.Equal(2, starter.NextLinkId);
        }

        /// <summary>
        /// Tests that node script runtime fires start tick and input events and resets
        /// </summary>
        [Fact]
        public void NodeScriptRuntime_FiresStartTickAndInputEventsAndResets()
        {
            SceneDocument scene = CreateScene("Script Events");
            SceneObject owner = AddObject(scene, 1, "Owner");
            SceneObject inactiveOwner = AddObject(scene, 4, "Inactive Owner", active: false);
            SceneObject startTarget = AddObject(scene, 3, "Start Target");
            SceneObject actionTarget = AddObject(scene, 10, "Action Target");
            SceneObject jumpTarget = AddObject(scene, 11, "Jump Target");
            SceneObject fireTarget = AddObject(scene, 12, "Fire Target");
            SceneObject disabledTarget = AddObject(scene, 13, "Disabled Target");
            SceneObject inactiveTarget = AddObject(scene, 14, "Inactive Target");

            SceneNodeGraph graph = new SceneNodeGraph { Name = "Events" };
            SceneGraphNode start = graph.AddNode(SceneNodeKind.EventStart, Vector2F.Zero);
            SceneGraphNode tick = graph.AddNode(SceneNodeKind.EventTick, Vector2F.Zero);
            SceneGraphNode inputAction = graph.AddNode(SceneNodeKind.EventInput, Vector2F.Zero);
            inputAction.InputEvent = SceneNodeInputEvent.Action;
            SceneGraphNode inputJump = graph.AddNode(SceneNodeKind.EventInput, Vector2F.Zero);
            inputJump.InputEvent = SceneNodeInputEvent.Jump;
            SceneGraphNode inputFire = graph.AddNode(SceneNodeKind.EventInput, Vector2F.Zero);
            inputFire.InputEvent = SceneNodeInputEvent.Fire;
            SceneGraphNode disabledInput = graph.AddNode(SceneNodeKind.EventInput, Vector2F.Zero);
            disabledInput.InputEvent = SceneNodeInputEvent.Action;
            disabledInput.Enabled = false;

            SceneGraphNode startAction = graph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            startAction.ActionKind = SceneActionKind.SetVelocity;
            startAction.TargetObjectId = 3;
            startAction.Value = new Vector2F(4f, 0f);
            SceneGraphNode actionNode = graph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            actionNode.ActionKind = SceneActionKind.SetVelocity;
            actionNode.TargetObjectId = 10;
            actionNode.Value = new Vector2F(1f, 0f);
            SceneGraphNode jumpNode = graph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            jumpNode.ActionKind = SceneActionKind.SetVelocity;
            jumpNode.TargetObjectId = 11;
            jumpNode.Value = new Vector2F(2f, 0f);
            SceneGraphNode fireNode = graph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            fireNode.ActionKind = SceneActionKind.SetVelocity;
            fireNode.TargetObjectId = 12;
            fireNode.Value = new Vector2F(3f, 0f);
            SceneGraphNode disabledNode = graph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            disabledNode.ActionKind = SceneActionKind.SetVelocity;
            disabledNode.TargetObjectId = 13;
            disabledNode.Value = new Vector2F(9f, 0f);

            Assert.NotNull(graph.Connect(start.Id, SceneNodePins.ExecOutput, startAction.Id,
                SceneNodePins.ExecInput));
            Assert.NotNull(graph.Connect(inputAction.Id, SceneNodePins.ExecOutput, actionNode.Id,
                SceneNodePins.ExecInput));
            Assert.NotNull(graph.Connect(inputJump.Id, SceneNodePins.ExecOutput, jumpNode.Id,
                SceneNodePins.ExecInput));
            Assert.NotNull(graph.Connect(inputFire.Id, SceneNodePins.ExecOutput, fireNode.Id,
                SceneNodePins.ExecInput));
            Assert.NotNull(graph.Connect(disabledInput.Id, SceneNodePins.ExecOutput, disabledNode.Id,
                SceneNodePins.ExecInput));
            Assert.True(graph.Validate(out string error), error);
            owner.NodeGraph = graph;

            SceneNodeGraph inactiveGraph = new SceneNodeGraph();
            SceneGraphNode inactiveStart = inactiveGraph.AddNode(SceneNodeKind.EventStart, Vector2F.Zero);
            SceneGraphNode inactiveAction = inactiveGraph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            inactiveAction.ActionKind = SceneActionKind.Destroy;
            inactiveAction.TargetObjectId = 14;
            Assert.NotNull(inactiveGraph.Connect(inactiveStart.Id, SceneNodePins.ExecOutput, inactiveAction.Id,
                SceneNodePins.ExecInput));
            inactiveOwner.NodeGraph = inactiveGraph;

            using SceneRuntime runtime = new SceneRuntime(scene);
            runtime.Scripts.Step(runtime, 0.05f);
            Assert.Equal(1, runtime.Scripts.ActiveGraphCount);
            Assert.Equal(2, runtime.Scripts.LastEventFirings);
            Assert.Equal(1, runtime.Scripts.LastExecutedNodes);
            Assert.Equal(0, runtime.Scripts.LastTimersCompleted);
            Assert.Equal(new Vector2F(4f, 0f), startTarget.Velocity);
            Assert.True(inactiveTarget.Active);
            Assert.Equal(Vector2F.Zero, actionTarget.Velocity);
            Assert.Equal(Vector2F.Zero, jumpTarget.Velocity);
            Assert.Equal(Vector2F.Zero, fireTarget.Velocity);
            Assert.Equal(Vector2F.Zero, disabledTarget.Velocity);

            startTarget.Velocity = Vector2F.Zero;
            runtime.Scripts.Step(runtime, 0.05f);
            Assert.Equal(1, runtime.Scripts.ActiveGraphCount);
            Assert.Equal(1, runtime.Scripts.LastEventFirings);
            Assert.Equal(0, runtime.Scripts.LastExecutedNodes);
            Assert.Equal(Vector2F.Zero, startTarget.Velocity);

            runtime.Input.Set(new SceneInputState { Action = true, Jump = true, Fire = true });
            runtime.Input.BeginStep();
            runtime.Scripts.Step(runtime, 0.05f);
            Assert.Equal(4, runtime.Scripts.LastEventFirings);
            Assert.Equal(3, runtime.Scripts.LastExecutedNodes);
            Assert.Equal(new Vector2F(1f, 0f), actionTarget.Velocity);
            Assert.Equal(new Vector2F(2f, 0f), jumpTarget.Velocity);
            Assert.Equal(new Vector2F(3f, 0f), fireTarget.Velocity);
            Assert.Equal(Vector2F.Zero, disabledTarget.Velocity);

            // Holding the same inputs does not re-fire pressed edges.
            runtime.Input.BeginStep();
            runtime.Scripts.Step(runtime, 0.05f);
            Assert.Equal(1, runtime.Scripts.LastEventFirings);
            Assert.Equal(0, runtime.Scripts.LastExecutedNodes);

            runtime.Input.Set(default);
            runtime.Input.BeginStep();
            runtime.Scripts.Step(runtime, 0.05f);
            Assert.Equal(1, runtime.Scripts.LastEventFirings);

            runtime.Scripts.Reset();
            Assert.Equal(0, runtime.Scripts.ActiveGraphCount);
            Assert.Equal(0, runtime.Scripts.LastEventFirings);
            Assert.Equal(0, runtime.Scripts.LastExecutedNodes);
            Assert.Equal(0, runtime.Scripts.LastTimersCompleted);

            runtime.Scripts.Step(runtime, 0.05f);
            Assert.Equal(1, runtime.Scripts.ActiveGraphCount);
            Assert.Equal(2, runtime.Scripts.LastEventFirings);
            Assert.Equal(1, runtime.Scripts.LastExecutedNodes);
            Assert.Equal(new Vector2F(4f, 0f), startTarget.Velocity);
        }

        /// <summary>
        /// Tests that node script runtime branches evaluate every condition and route pins
        /// </summary>
        [Fact]
        public void NodeScriptRuntime_BranchesEvaluateEveryConditionAndRoutePins()
        {
            SceneDocument scene = CreateScene("Script Branches");
            SceneObject owner = AddObject(scene, 1, "Owner");
            SceneObject target = AddObject(scene, 20, "Active Target");
            SceneObject[] markers = new SceneObject[10];
            for (int i = 0; i < markers.Length; i++)
            {
                markers[i] = AddObject(scene, 10 + i, "Marker " + i);
            }

            SceneNodeGraph graph = new SceneNodeGraph { Name = "Branches" };
            SceneGraphNode tick = graph.AddNode(SceneNodeKind.EventTick, Vector2F.Zero);
            SceneNodeConditionKind[] conditions =
            {
                SceneNodeConditionKind.InputAction,
                SceneNodeConditionKind.InputJump,
                SceneNodeConditionKind.InputFire,
                SceneNodeConditionKind.TargetActive,
                SceneNodeConditionKind.AlwaysTrue,
                SceneNodeConditionKind.AlwaysFalse,
                SceneNodeConditionKind.TargetActive,
                SceneNodeConditionKind.TargetActive,
                SceneNodeConditionKind.TargetActive,
                (SceneNodeConditionKind) 99
            };
            int[] conditionTargets = { 0, 0, 0, 20, 0, 0, 0, -1, 999, 0 };

            for (int i = 0; i < conditions.Length; i++)
            {
                SceneGraphNode branch = graph.AddNode(SceneNodeKind.Branch, Vector2F.Zero);
                branch.Condition = conditions[i];
                branch.TargetObjectId = conditionTargets[i];

                SceneGraphNode trueAction = graph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
                trueAction.ActionKind = SceneActionKind.SetVelocity;
                trueAction.TargetObjectId = markers[i].Id;
                trueAction.Value = new Vector2F(1f, 0f);
                SceneGraphNode falseAction = graph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
                falseAction.ActionKind = SceneActionKind.SetVelocity;
                falseAction.TargetObjectId = markers[i].Id;
                falseAction.Value = new Vector2F(2f, 0f);

                Assert.NotNull(graph.Connect(tick.Id, SceneNodePins.ExecOutput, branch.Id,
                    SceneNodePins.ExecInput));
                Assert.NotNull(graph.Connect(branch.Id, SceneNodePins.ExecOutput, trueAction.Id,
                    SceneNodePins.ExecInput));
                Assert.NotNull(graph.Connect(branch.Id, SceneNodePins.BranchFalseOutput, falseAction.Id,
                    SceneNodePins.ExecInput));
            }

            Assert.True(graph.Validate(out string error), error);
            owner.NodeGraph = graph;

            using SceneRuntime runtime = new SceneRuntime(scene);
            runtime.Input.Set(new SceneInputState { Action = true, Jump = true, Fire = true });
            runtime.Input.BeginStep();
            runtime.Scripts.Step(runtime, 0.05f);
            Assert.Equal(1, runtime.Scripts.LastEventFirings);
            Assert.Equal(20, runtime.Scripts.LastExecutedNodes);
            float[] expectedPressed = { 1f, 1f, 1f, 1f, 1f, 2f, 1f, 1f, 2f, 2f };
            for (int i = 0; i < expectedPressed.Length; i++)
            {
                Assert.Equal(expectedPressed[i], markers[i].Velocity.X, 3);
            }

            runtime.Input.Set(default);
            runtime.Input.BeginStep();
            runtime.Scripts.Step(runtime, 0.05f);
            Assert.Equal(20, runtime.Scripts.LastExecutedNodes);
            float[] expectedReleased = { 2f, 2f, 2f, 1f, 1f, 2f, 1f, 1f, 2f, 2f };
            for (int i = 0; i < expectedReleased.Length; i++)
            {
                Assert.Equal(expectedReleased[i], markers[i].Velocity.X, 3);
            }

            target.Active = false;
            runtime.Input.BeginStep();
            runtime.Scripts.Step(runtime, 0.05f);
            Assert.Equal(2f, markers[3].Velocity.X, 3);

            target.Active = true;
            runtime.Input.BeginStep();
            runtime.Scripts.Step(runtime, 0.05f);
            Assert.Equal(1f, markers[3].Velocity.X, 3);
        }

        /// <summary>
        /// Tests that node script runtime delays repeat starts na n defaults and disabled completion
        /// </summary>
        [Fact]
        public void NodeScriptRuntime_DelaysRepeatStartsNaNDefaultsAndDisabledCompletion()
        {
            SceneDocument tickScene = CreateScene("Script Delay Tick");
            SceneObject tickOwner = AddObject(tickScene, 1, "Owner");
            SceneObject tickTarget = AddObject(tickScene, 2, "Target");
            SceneNodeGraph tickGraph = new SceneNodeGraph();
            SceneGraphNode tick = tickGraph.AddNode(SceneNodeKind.EventTick, Vector2F.Zero);
            SceneGraphNode delay = tickGraph.AddNode(SceneNodeKind.Delay, Vector2F.Zero);
            delay.DelaySeconds = 0.2f;
            SceneGraphNode delayedAction = tickGraph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            delayedAction.ActionKind = SceneActionKind.SetActive;
            delayedAction.TargetObjectId = 2;
            delayedAction.BoolValue = false;
            Assert.NotNull(tickGraph.Connect(tick.Id, SceneNodePins.ExecOutput, delay.Id,
                SceneNodePins.ExecInput));
            Assert.NotNull(tickGraph.Connect(delay.Id, SceneNodePins.ExecOutput, delayedAction.Id,
                SceneNodePins.ExecInput));
            tickOwner.NodeGraph = tickGraph;
            using (SceneRuntime tickRuntime = new SceneRuntime(tickScene))
            {
                for (int i = 0; i < 3; i++)
                {
                    tickRuntime.Scripts.Step(tickRuntime, 0.05f);
                    Assert.True(tickTarget.Active);
                    Assert.Equal(0, tickRuntime.Scripts.LastTimersCompleted);
                }

                tickRuntime.Scripts.Step(tickRuntime, 0.05f);
                Assert.False(tickTarget.Active);
                Assert.Equal(1, tickRuntime.Scripts.LastTimersCompleted);
                Assert.Equal(2, tickRuntime.Scripts.LastExecutedNodes);
            }

            SceneDocument negativeScene = CreateScene("Script Negative Delay");
            SceneObject negativeOwner = AddObject(negativeScene, 1, "Owner");
            SceneObject negativeTarget = AddObject(negativeScene, 2, "Target");
            SceneNodeGraph negativeGraph = new SceneNodeGraph();
            SceneGraphNode negativeStart = negativeGraph.AddNode(SceneNodeKind.EventStart, Vector2F.Zero);
            SceneGraphNode negativeDelay = negativeGraph.AddNode(SceneNodeKind.Delay, Vector2F.Zero);
            negativeDelay.DelaySeconds = -5f;
            SceneGraphNode negativeAction = negativeGraph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            negativeAction.ActionKind = SceneActionKind.SetActive;
            negativeAction.TargetObjectId = 2;
            negativeAction.BoolValue = false;
            Assert.NotNull(negativeGraph.Connect(negativeStart.Id, SceneNodePins.ExecOutput, negativeDelay.Id,
                SceneNodePins.ExecInput));
            Assert.NotNull(negativeGraph.Connect(negativeDelay.Id, SceneNodePins.ExecOutput, negativeAction.Id,
                SceneNodePins.ExecInput));
            negativeOwner.NodeGraph = negativeGraph;
            using (SceneRuntime negativeRuntime = new SceneRuntime(negativeScene))
            {
                negativeRuntime.Scripts.Step(negativeRuntime, 0.05f);
                Assert.False(negativeTarget.Active);
                Assert.Equal(1, negativeRuntime.Scripts.LastTimersCompleted);
            }

            SceneDocument nanScene = CreateScene("Script NaN Delay");
            SceneObject nanOwner = AddObject(nanScene, 1, "Owner");
            SceneObject nanTarget = AddObject(nanScene, 2, "Target");
            SceneNodeGraph nanGraph = new SceneNodeGraph();
            SceneGraphNode nanStart = nanGraph.AddNode(SceneNodeKind.EventStart, Vector2F.Zero);
            SceneGraphNode nanDelay = nanGraph.AddNode(SceneNodeKind.Delay, Vector2F.Zero);
            nanDelay.DelaySeconds = float.NaN;
            SceneGraphNode nanAction = nanGraph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            nanAction.ActionKind = SceneActionKind.SetActive;
            nanAction.TargetObjectId = 2;
            nanAction.BoolValue = false;
            Assert.NotNull(nanGraph.Connect(nanStart.Id, SceneNodePins.ExecOutput, nanDelay.Id,
                SceneNodePins.ExecInput));
            Assert.NotNull(nanGraph.Connect(nanDelay.Id, SceneNodePins.ExecOutput, nanAction.Id,
                SceneNodePins.ExecInput));
            nanOwner.NodeGraph = nanGraph;
            using (SceneRuntime nanRuntime = new SceneRuntime(nanScene))
            {
                for (int i = 0; i < 19; i++)
                {
                    nanRuntime.Scripts.Step(nanRuntime, 0.05f);
                    Assert.True(nanTarget.Active);
                    Assert.Equal(0, nanRuntime.Scripts.LastTimersCompleted);
                }

                nanRuntime.Scripts.Step(nanRuntime, 0.05f);
                Assert.False(nanTarget.Active);
                Assert.Equal(1, nanRuntime.Scripts.LastTimersCompleted);
            }

            SceneDocument disabledScene = CreateScene("Script Disabled Pending Delay");
            SceneObject disabledOwner = AddObject(disabledScene, 1, "Owner");
            SceneObject disabledTarget = AddObject(disabledScene, 2, "Target");
            SceneNodeGraph disabledGraph = new SceneNodeGraph();
            SceneGraphNode disabledStart = disabledGraph.AddNode(SceneNodeKind.EventStart, Vector2F.Zero);
            SceneGraphNode pendingDelay = disabledGraph.AddNode(SceneNodeKind.Delay, Vector2F.Zero);
            pendingDelay.DelaySeconds = 0.1f;
            SceneGraphNode pendingAction = disabledGraph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            pendingAction.ActionKind = SceneActionKind.SetActive;
            pendingAction.TargetObjectId = 2;
            pendingAction.BoolValue = false;
            Assert.NotNull(disabledGraph.Connect(disabledStart.Id, SceneNodePins.ExecOutput, pendingDelay.Id,
                SceneNodePins.ExecInput));
            Assert.NotNull(disabledGraph.Connect(pendingDelay.Id, SceneNodePins.ExecOutput, pendingAction.Id,
                SceneNodePins.ExecInput));
            disabledOwner.NodeGraph = disabledGraph;
            using (SceneRuntime disabledRuntime = new SceneRuntime(disabledScene))
            {
                disabledRuntime.Scripts.Step(disabledRuntime, 0.05f);
                Assert.True(disabledTarget.Active);
                pendingDelay.Enabled = false;
                disabledRuntime.Scripts.Step(disabledRuntime, 0.05f);
                Assert.True(disabledTarget.Active);
                Assert.Equal(1, disabledRuntime.Scripts.LastTimersCompleted);
            }
        }

        /// <summary>
        /// Tests that node script runtime logs actions disabled nodes and depth limit
        /// </summary>
        [Fact]
        public void NodeScriptRuntime_LogsActionsDisabledNodesAndDepthLimit()
        {
            SceneDocument scene = CreateScene("Script Logs And Actions");
            scene.AnimationClips.Add(new SceneAnimationClip
            {
                Id = 1,
                Name = "Wave",
                Frames = new List<int> { 0, 1 },
                FramesPerSecond = 8f
            });
            SceneObject owner = AddObject(scene, 1, "Owner");
            SceneObject velocityTarget = AddObject(scene, 2, "Velocity Target");
            SceneObject destroyedTarget = AddObject(scene, 3, "Destroyed Target");
            SceneObject animationTarget = AddObject(scene, 4, "Animation Target");
            animationTarget.AnimationClipId = 1;
            animationTarget.AnimationAutoPlay = false;
            SceneObject blockedTarget = AddObject(scene, 5, "Blocked Target");

            SceneNodeGraph graph = new SceneNodeGraph();
            SceneGraphNode start = graph.AddNode(SceneNodeKind.EventStart, Vector2F.Zero);
            SceneGraphNode firstLog = graph.AddNode(SceneNodeKind.Log, Vector2F.Zero);
            firstLog.Message = "first";
            SceneGraphNode setVelocity = graph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            setVelocity.ActionKind = SceneActionKind.SetVelocity;
            setVelocity.TargetObjectId = 2;
            setVelocity.Value = new Vector2F(5f, 6f);
            SceneGraphNode secondLog = graph.AddNode(SceneNodeKind.Log, Vector2F.Zero);
            secondLog.Message = null;
            SceneGraphNode destroyAction = graph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            destroyAction.ActionKind = SceneActionKind.Destroy;
            destroyAction.TargetObjectId = 3;
            SceneGraphNode playAnimation = graph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            playAnimation.ActionKind = SceneActionKind.PlayAnimation;
            playAnimation.TargetObjectId = 4;
            playAnimation.ClipId = 1;
            SceneGraphNode tick = graph.AddNode(SceneNodeKind.EventTick, Vector2F.Zero);
            SceneGraphNode disabledAction = graph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            disabledAction.ActionKind = SceneActionKind.SetVelocity;
            disabledAction.TargetObjectId = 5;
            disabledAction.Value = new Vector2F(9f, 9f);
            disabledAction.Enabled = false;
            SceneGraphNode unreachableAction = graph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            unreachableAction.ActionKind = SceneActionKind.SetVelocity;
            unreachableAction.TargetObjectId = 5;
            unreachableAction.Value = new Vector2F(8f, 8f);

            Assert.NotNull(graph.Connect(start.Id, SceneNodePins.ExecOutput, firstLog.Id,
                SceneNodePins.ExecInput));
            Assert.NotNull(graph.Connect(firstLog.Id, SceneNodePins.ExecOutput, setVelocity.Id,
                SceneNodePins.ExecInput));
            Assert.NotNull(graph.Connect(setVelocity.Id, SceneNodePins.ExecOutput, secondLog.Id,
                SceneNodePins.ExecInput));
            Assert.NotNull(graph.Connect(secondLog.Id, SceneNodePins.ExecOutput, destroyAction.Id,
                SceneNodePins.ExecInput));
            Assert.NotNull(graph.Connect(start.Id, SceneNodePins.ExecOutput, playAnimation.Id,
                SceneNodePins.ExecInput));
            Assert.NotNull(graph.Connect(tick.Id, SceneNodePins.ExecOutput, disabledAction.Id,
                SceneNodePins.ExecInput));
            Assert.NotNull(graph.Connect(disabledAction.Id, SceneNodePins.ExecOutput, unreachableAction.Id,
                SceneNodePins.ExecInput));
            Assert.True(graph.Validate(out string error), error);
            owner.NodeGraph = graph;

            using (SceneRuntime runtime = new SceneRuntime(scene))
            {
                runtime.Scripts.Step(runtime, 0.05f);
                Assert.Equal(2, runtime.Scripts.LastEventFirings);
                Assert.Equal(5, runtime.Scripts.LastExecutedNodes);
                Assert.Equal(new Vector2F(5f, 6f), velocityTarget.Velocity);
                Assert.False(destroyedTarget.Active);
                Assert.False(destroyedTarget.Visible);
                Assert.True(runtime.Animation.IsPlaying(animationTarget.Id));
                Assert.True(blockedTarget.Active);
                Assert.Equal(Vector2F.Zero, blockedTarget.Velocity);
            }

            SceneDocument depthScene = CreateScene("Script Depth");
            SceneObject depthOwner = AddObject(depthScene, 1, "Owner");
            SceneObject depthTarget = AddObject(depthScene, 2, "Target");
            SceneNodeGraph depthGraph = new SceneNodeGraph();
            SceneGraphNode depthStart = depthGraph.AddNode(SceneNodeKind.EventStart, Vector2F.Zero);
            SceneGraphNode previous = depthStart;
            for (int i = 1; i <= 70; i++)
            {
                SceneGraphNode chainAction = depthGraph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
                chainAction.ActionKind = SceneActionKind.SetVelocity;
                chainAction.TargetObjectId = 2;
                chainAction.Value = new Vector2F(i, 0f);
                Assert.NotNull(depthGraph.Connect(previous.Id, SceneNodePins.ExecOutput, chainAction.Id,
                    SceneNodePins.ExecInput));
                previous = chainAction;
            }

            Assert.True(depthGraph.Validate(out error), error);
            depthOwner.NodeGraph = depthGraph;
            using (SceneRuntime depthRuntime = new SceneRuntime(depthScene))
            {
                depthRuntime.Scripts.Step(depthRuntime, 0.05f);
                Assert.Equal(1, depthRuntime.Scripts.LastEventFirings);
                Assert.Equal(64, depthRuntime.Scripts.LastExecutedNodes);
                Assert.Equal(64f, depthTarget.Velocity.X, 3);
            }
        }

        /// <summary>
        /// Tests that node script runtime invalid graphs and null inputs are safe
        /// </summary>
        [Fact]
        public void NodeScriptRuntime_InvalidGraphsAndNullInputsAreSafe()
        {
            SceneNodeScriptSystem standalone = new SceneNodeScriptSystem();
            standalone.Step(null, 0.05f);
            Assert.Equal(0, standalone.ActiveGraphCount);
            Assert.Equal(0, standalone.LastExecutedNodes);
            Assert.Equal(0, standalone.LastEventFirings);
            Assert.Equal(0, standalone.LastTimersCompleted);
            standalone.ProcessTriggerEvents(null);

            SceneDocument scene = CreateScene("Invalid Scripts");
            SceneObject disabledGraphOwner = AddObject(scene, 1, "Disabled Graph");
            SceneNodeGraph disabledGraph = new SceneNodeGraph { Enabled = false };
            SceneGraphNode disabledStart = disabledGraph.AddNode(SceneNodeKind.EventStart, Vector2F.Zero);
            SceneGraphNode disabledAction = disabledGraph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            disabledAction.ActionKind = SceneActionKind.Destroy;
            disabledAction.TargetObjectId = 6;
            Assert.NotNull(disabledGraph.Connect(disabledStart.Id, SceneNodePins.ExecOutput, disabledAction.Id,
                SceneNodePins.ExecInput));
            disabledGraphOwner.NodeGraph = disabledGraph;

            SceneObject emptyGraphOwner = AddObject(scene, 2, "Empty Graph");
            emptyGraphOwner.NodeGraph = new SceneNodeGraph();

            SceneObject nullNodesOwner = AddObject(scene, 3, "Null Nodes");
            nullNodesOwner.NodeGraph = new SceneNodeGraph { Nodes = null };

            SceneObject cyclicOwner = AddObject(scene, 4, "Cyclic Graph");
            SceneNodeGraph cyclic = new SceneNodeGraph();
            SceneGraphNode cycleA = cyclic.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            SceneGraphNode cycleB = cyclic.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            cyclic.Links.Add(new SceneGraphLink
            {
                Id = 1,
                FromNodeId = cycleA.Id,
                FromPin = SceneNodePins.ExecOutput,
                ToNodeId = cycleB.Id,
                ToPin = SceneNodePins.ExecInput
            });
            cyclic.Links.Add(new SceneGraphLink
            {
                Id = 2,
                FromNodeId = cycleB.Id,
                FromPin = SceneNodePins.ExecOutput,
                ToNodeId = cycleA.Id,
                ToPin = SceneNodePins.ExecInput
            });
            cyclicOwner.NodeGraph = cyclic;

            SceneObject inactiveOwner = AddObject(scene, 5, "Inactive Owner", active: false);
            SceneNodeGraph inactiveGraph = new SceneNodeGraph();
            SceneGraphNode inactiveStart = inactiveGraph.AddNode(SceneNodeKind.EventStart, Vector2F.Zero);
            SceneGraphNode inactiveAction = inactiveGraph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            inactiveAction.ActionKind = SceneActionKind.Destroy;
            inactiveAction.TargetObjectId = 6;
            Assert.NotNull(inactiveGraph.Connect(inactiveStart.Id, SceneNodePins.ExecOutput, inactiveAction.Id,
                SceneNodePins.ExecInput));
            inactiveOwner.NodeGraph = inactiveGraph;

            SceneObject marker = AddObject(scene, 6, "Marker");
            AddObject(scene, 7, "No Graph");

            using SceneRuntime runtime = new SceneRuntime(scene);
            runtime.Scripts.Step(runtime, 0.05f);
            Assert.Equal(0, runtime.Scripts.ActiveGraphCount);
            Assert.Equal(0, runtime.Scripts.LastExecutedNodes);
            Assert.Equal(0, runtime.Scripts.LastEventFirings);
            Assert.Equal(0, runtime.Scripts.LastTimersCompleted);
            Assert.True(marker.Active);

            runtime.Scripts.ProcessTriggerEvents(runtime);
            Assert.Equal(0, runtime.Scripts.LastEventFirings);
            Assert.True(marker.Active);
        }

        /// <summary>
        /// Tests that node script runtime trigger events route other object and filter owners and nodes
        /// </summary>
        [Fact]
        public void NodeScriptRuntime_TriggerEventsRouteOtherObjectAndFilterOwnersAndNodes()
        {
            SceneDocument scene = CreateScene("Script Trigger Routing");
            SceneObject sensor = AddObject(scene, 1, "Sensor", 200f, 200f, true);
            sensor.Static = true;
            sensor.IsTrigger = true;
            sensor.Size = new Vector2F(40f, 40f);
            SceneObject mover = AddObject(scene, 2, "Mover", 100f, 200f, true);
            mover.Shape = SceneShapeKind.Circle;
            mover.Size = new Vector2F(20f, 20f);
            mover.Velocity = new Vector2F(200f, 0f);
            mover.Friction = 0f;
            mover.Restitution = 0f;
            SceneObject disabledNodeTarget = AddObject(scene, 3, "Disabled Node Target");
            SceneObject unrelatedTarget = AddObject(scene, 4, "Unrelated Target");
            SceneObject unrelatedOwner = AddObject(scene, 5, "Unrelated Owner", 600f, 600f);

            SceneNodeGraph graph = new SceneNodeGraph();
            SceneGraphNode trigger = graph.AddNode(SceneNodeKind.EventTrigger, Vector2F.Zero);
            SceneGraphNode routedAction = graph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            routedAction.ActionKind = SceneActionKind.SetVelocity;
            routedAction.TargetObjectId = -1;
            routedAction.Value = new Vector2F(7f, -3f);
            SceneGraphNode disabledTrigger = graph.AddNode(SceneNodeKind.EventTrigger, Vector2F.Zero);
            disabledTrigger.Enabled = false;
            SceneGraphNode disabledTriggerAction = graph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            disabledTriggerAction.ActionKind = SceneActionKind.SetActive;
            disabledTriggerAction.TargetObjectId = 3;
            disabledTriggerAction.BoolValue = false;
            Assert.NotNull(graph.Connect(trigger.Id, SceneNodePins.ExecOutput, routedAction.Id,
                SceneNodePins.ExecInput));
            Assert.NotNull(graph.Connect(disabledTrigger.Id, SceneNodePins.ExecOutput, disabledTriggerAction.Id,
                SceneNodePins.ExecInput));
            Assert.True(graph.Validate(out string error), error);
            sensor.NodeGraph = graph;

            SceneNodeGraph unrelatedGraph = new SceneNodeGraph();
            SceneGraphNode unrelatedTrigger = unrelatedGraph.AddNode(SceneNodeKind.EventTrigger, Vector2F.Zero);
            SceneGraphNode unrelatedAction = unrelatedGraph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            unrelatedAction.ActionKind = SceneActionKind.SetActive;
            unrelatedAction.TargetObjectId = 4;
            unrelatedAction.BoolValue = false;
            Assert.NotNull(unrelatedGraph.Connect(unrelatedTrigger.Id, SceneNodePins.ExecOutput,
                unrelatedAction.Id, SceneNodePins.ExecInput));
            unrelatedOwner.NodeGraph = unrelatedGraph;

            using SceneRuntime runtime = new SceneRuntime(scene);
            bool fired = false;
            int firingCount = -1;
            int executedOnFire = -1;
            for (int i = 0; i < 40; i++)
            {
                runtime.Step(0.05f);
                if (runtime.Scripts.LastEventFirings > 0)
                {
                    fired = true;
                    firingCount = runtime.Scripts.LastEventFirings;
                    executedOnFire = runtime.Scripts.LastExecutedNodes;
                    break;
                }
            }

            Assert.True(fired);
            Assert.Equal(1, firingCount);
            Assert.Equal(1, executedOnFire);
            Assert.Equal(new Vector2F(7f, -3f), mover.Velocity);
            Assert.True(disabledNodeTarget.Active);
            Assert.True(unrelatedTarget.Active);
        }

        /// <summary>
        /// Tests that node script runtime trigger exit events are ignored
        /// </summary>
        [Fact]
        public void NodeScriptRuntime_TriggerExitEventsAreIgnored()
        {
            SceneDocument scene = CreateScene("Script Trigger Exit");
            SceneObject sensor = AddObject(scene, 1, "Sensor", 200f, 200f, true);
            sensor.Static = true;
            sensor.IsTrigger = true;
            sensor.Size = new Vector2F(40f, 40f);
            SceneObject mover = AddObject(scene, 2, "Mover", 100f, 200f, true);
            mover.Shape = SceneShapeKind.Circle;
            mover.Size = new Vector2F(20f, 20f);
            mover.Velocity = new Vector2F(200f, 0f);
            mover.Friction = 0f;
            mover.Restitution = 0f;
            SceneObject marker = AddObject(scene, 3, "Marker");

            SceneNodeGraph graph = new SceneNodeGraph();
            SceneGraphNode trigger = graph.AddNode(SceneNodeKind.EventTrigger, Vector2F.Zero);
            SceneGraphNode action = graph.AddNode(SceneNodeKind.Action, Vector2F.Zero);
            action.ActionKind = SceneActionKind.SetActive;
            action.TargetObjectId = 3;
            action.BoolValue = false;
            Assert.NotNull(graph.Connect(trigger.Id, SceneNodePins.ExecOutput, action.Id,
                SceneNodePins.ExecInput));
            sensor.NodeGraph = graph;

            using SceneRuntime runtime = new SceneRuntime(scene);
            bool entered = false;
            bool exited = false;
            for (int i = 0; i < 80; i++)
            {
                runtime.Step(0.05f);
                if (!entered && runtime.Physics.ActiveTriggerCount > 0)
                {
                    entered = true;
                    Assert.False(marker.Active);
                    Assert.True(runtime.Scripts.LastEventFirings > 0);
                    marker.Active = true;
                    continue;
                }

                if (entered && runtime.Physics.ActiveTriggerCount == 0)
                {
                    exited = true;
                    Assert.True(marker.Active);
                    Assert.Equal(0, runtime.Scripts.LastEventFirings);
                    break;
                }
            }

            Assert.True(entered);
            Assert.True(exited);
        }

        /// <summary>
        /// Tests that gameplay player controller moves jumps and runs actions with and without physics
        /// </summary>
        [Fact]
        public void Gameplay_PlayerControllerMovesJumpsAndRunsActionsWithAndWithoutPhysics()
        {
            SceneDocument scene = CreateScene("Player Controller");
            SceneObject physicsPlayer = AddObject(scene, 1, "Physics Player", 100f, 100f, true);
            SceneBehavior physicsBehavior = new SceneBehavior
            {
                Name = "Physics Controller",
                Kind = SceneBehaviorKind.PlayerController,
                Speed = 200f,
                JumpSpeed = 400f,
                Actions = new List<SceneAction>
                {
                    new SceneAction { Kind = SceneActionKind.SetActive, TargetObjectId = 3, BoolValue = false }
                }
            };
            physicsPlayer.Behaviors.Add(physicsBehavior);
            SceneObject visualPlayer = AddObject(scene, 2, "Visual Player", 300f, 300f);
            SceneBehavior visualBehavior = new SceneBehavior
            {
                Name = "Visual Controller",
                Kind = SceneBehaviorKind.PlayerController,
                Speed = 100f,
                JumpSpeed = 400f
            };
            visualPlayer.Behaviors.Add(visualBehavior);
            SceneObject actionMarker = AddObject(scene, 3, "Action Marker");
            SceneObject fireMarker = AddObject(scene, 4, "Fire Marker");

            using SceneRuntime runtime = new SceneRuntime(scene);
            runtime.Input.Set(new SceneInputState { MoveRight = true, Jump = true, Action = true });
            runtime.Input.BeginStep();
            runtime.Gameplay.Step(runtime, 0.05f);

            Assert.True(runtime.Physics.GetLinearVelocity(1, out Vector2F physicsVelocity));
            Assert.Equal(200f, physicsVelocity.X, 3);
            Assert.Equal(-400f, physicsVelocity.Y, 3);
            Assert.Equal(305f, visualPlayer.Position.X, 3);
            Assert.Equal(280f, visualPlayer.Position.Y, 3);
            Assert.Equal(new Vector2F(100f, 0f), visualPlayer.Velocity);
            Assert.False(actionMarker.Active);
            Assert.True(fireMarker.Active);
            Assert.Equal(1, runtime.Gameplay.LastActionsExecuted);
            Assert.Equal(2, runtime.Gameplay.LastBehaviorUpdates);
            Assert.Equal(0, runtime.Gameplay.LastTriggerEvents);

            runtime.Input.Set(new SceneInputState { MoveLeft = true, MoveDown = true });
            runtime.Input.BeginStep();
            runtime.Gameplay.Step(runtime, 0.05f);
            Assert.True(runtime.Physics.GetLinearVelocity(1, out physicsVelocity));
            Assert.Equal(-200f, physicsVelocity.X, 3);
            Assert.Equal(-400f, physicsVelocity.Y, 3);
            Assert.Equal(-200f, physicsPlayer.Velocity.X, 3);
            Assert.Equal(-400f, physicsPlayer.Velocity.Y, 3);
            Assert.Equal(300f, visualPlayer.Position.X, 3);
            Assert.Equal(285f, visualPlayer.Position.Y, 3);
            Assert.Equal(new Vector2F(-100f, 100f), visualPlayer.Velocity);
            Assert.Equal(0, runtime.Gameplay.LastActionsExecuted);

            visualBehavior.Actions.Add(new SceneAction
            {
                Kind = SceneActionKind.SetActive,
                TargetObjectId = 4,
                BoolValue = false
            });
            visualBehavior.Actions.Add(null);
            runtime.Input.Set(new SceneInputState { Fire = true });
            runtime.Input.BeginStep();
            runtime.Gameplay.Step(runtime, 0.05f);
            Assert.False(fireMarker.Active);
            Assert.Equal(2, runtime.Gameplay.LastActionsExecuted);
            Assert.Equal(300f, visualPlayer.Position.X, 3);
            Assert.Equal(285f, visualPlayer.Position.Y, 3);

            runtime.Input.Set(default);
            runtime.Input.BeginStep();
            runtime.Gameplay.Step(runtime, 0.05f);
            Assert.Equal(0, runtime.Gameplay.LastActionsExecuted);
            Assert.True(runtime.Physics.GetLinearVelocity(1, out physicsVelocity));
            Assert.Equal(0f, physicsVelocity.X, 3);
        }

        /// <summary>
        /// Tests that gameplay player controller sanitizes invalid speed and jump values
        /// </summary>
        [Fact]
        public void Gameplay_PlayerControllerSanitizesInvalidSpeedAndJumpValues()
        {
            SceneDocument scene = CreateScene("Player Sanitize");
            SceneObject nanPlayer = AddObject(scene, 1, "NaN Player", 10f, 10f);
            nanPlayer.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.PlayerController,
                Speed = float.NaN,
                JumpSpeed = float.PositiveInfinity
            });
            SceneObject negativePlayer = AddObject(scene, 2, "Negative Player", 50f, 50f);
            negativePlayer.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.PlayerController,
                Speed = -50f,
                JumpSpeed = float.NaN
            });

            using SceneRuntime runtime = new SceneRuntime(scene);
            runtime.Input.Set(new SceneInputState { MoveRight = true, Jump = true });
            runtime.Input.BeginStep();
            runtime.Gameplay.Step(runtime, 0.05f);

            Assert.Equal(17.5f, nanPlayer.Position.X, 3);
            Assert.Equal(-11f, nanPlayer.Position.Y, 3);
            Assert.Equal(150f, nanPlayer.Velocity.X, 3);
            Assert.Equal(52.5f, negativePlayer.Position.X, 3);
            Assert.Equal(29f, negativePlayer.Position.Y, 3);
            Assert.Equal(50f, negativePlayer.Velocity.X, 3);
            Assert.Equal(2, runtime.Gameplay.LastBehaviorUpdates);
        }

        /// <summary>
        /// Tests that gameplay patrol handles range zero speed physics and reset
        /// </summary>
        [Fact]
        public void Gameplay_PatrolHandlesRangeZeroSpeedPhysicsAndReset()
        {
            SceneDocument scene = CreateScene("Patrol");
            SceneObject patrol = AddObject(scene, 1, "Patrol", 100f, 100f);
            patrol.Behaviors.Add(new SceneBehavior { Kind = SceneBehaviorKind.Patrol, Speed = 100f, Range = 50f });
            SceneObject stopped = AddObject(scene, 2, "Stopped", 200f, 200f);
            stopped.Behaviors.Add(new SceneBehavior { Kind = SceneBehaviorKind.Patrol, Speed = 0f, Range = 50f });
            SceneObject negative = AddObject(scene, 3, "Negative", 300f, 300f);
            negative.Behaviors.Add(new SceneBehavior { Kind = SceneBehaviorKind.Patrol, Speed = -50f, Range = 50f });
            SceneObject fallback = AddObject(scene, 4, "Fallback", 400f, 400f);
            fallback.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.Patrol,
                Speed = float.NaN,
                Range = float.NaN
            });
            SceneObject tinyRange = AddObject(scene, 5, "Tiny Range", 500f, 500f);
            tinyRange.Behaviors.Add(new SceneBehavior { Kind = SceneBehaviorKind.Patrol, Speed = 100f, Range = 0f });
            SceneObject disabled = AddObject(scene, 6, "Disabled", 600f, 600f);
            disabled.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.Patrol,
                Speed = 100f,
                Range = 50f,
                Enabled = false
            });
            SceneObject physicsPatrol = AddObject(scene, 7, "Physics Patrol", 100f, 300f, true);
            physicsPatrol.Velocity = new Vector2F(0f, 30f);
            physicsPatrol.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.Patrol,
                Speed = 100f,
                Range = 50f
            });

            using SceneRuntime runtime = new SceneRuntime(scene);
            runtime.Gameplay.Step(runtime, 0.05f);
            Assert.Equal(6, runtime.Gameplay.LastBehaviorUpdates);
            Assert.Equal(105f, patrol.Position.X, 3);
            Assert.Equal(100f, patrol.Position.Y, 3);
            Assert.Equal(new Vector2F(100f, 0f), patrol.Velocity);
            Assert.Equal(200f, stopped.Position.X, 3);
            Assert.Equal(Vector2F.Zero, stopped.Velocity);
            Assert.Equal(302.5f, negative.Position.X, 3);
            Assert.Equal(new Vector2F(50f, 0f), negative.Velocity);
            Assert.Equal(406f, fallback.Position.X, 3);
            Assert.Equal(120f, fallback.Velocity.X, 3);
            Assert.Equal(501f, tinyRange.Position.X, 3);
            Assert.Equal(-100f, tinyRange.Velocity.X, 3);
            Assert.Equal(600f, disabled.Position.X, 3);
            Assert.True(runtime.Physics.GetLinearVelocity(7, out Vector2F physicsVelocity));
            Assert.Equal(100f, physicsVelocity.X, 3);
            Assert.Equal(30f, physicsVelocity.Y, 3);
            Assert.Equal(100f, physicsPatrol.Velocity.X, 3);
            Assert.Equal(30f, physicsPatrol.Velocity.Y, 3);

            physicsPatrol.Position = new Vector2F(150f, 300f);
            runtime.Gameplay.Step(runtime, 0.05f);
            Assert.True(runtime.Physics.GetLinearVelocity(7, out physicsVelocity));
            Assert.Equal(-100f, physicsVelocity.X, 3);
            Assert.Equal(30f, physicsVelocity.Y, 3);

            physicsPatrol.Position = new Vector2F(50f, 300f);
            runtime.Gameplay.Step(runtime, 0.05f);
            Assert.True(runtime.Physics.GetLinearVelocity(7, out physicsVelocity));
            Assert.Equal(100f, physicsVelocity.X, 3);

            for (int i = 0; i < 80; i++)
            {
                runtime.Gameplay.Step(runtime, 0.05f);
                Assert.InRange(patrol.Position.X, 50f, 150f);
            }

            SceneDocument resetScene = CreateScene("Patrol Reset");
            SceneObject resetPatrol = AddObject(resetScene, 1, "Reset Patrol", 100f, 100f);
            resetPatrol.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.Patrol,
                Speed = 100f,
                Range = 10f
            });
            using SceneRuntime resetRuntime = new SceneRuntime(resetScene);
            resetRuntime.Gameplay.Step(resetRuntime, 0.05f);
            resetRuntime.Gameplay.Step(resetRuntime, 0.05f);
            resetRuntime.Gameplay.Step(resetRuntime, 0.05f);
            Assert.Equal(105f, resetPatrol.Position.X, 3);
            resetRuntime.Gameplay.Reset();
            Assert.Equal(0, resetRuntime.Gameplay.LastBehaviorUpdates);
            Assert.Equal(0, resetRuntime.Gameplay.LastActionsExecuted);
            Assert.Equal(0, resetRuntime.Gameplay.LastTriggerEvents);
            resetRuntime.Gameplay.Step(resetRuntime, 0.05f);
            Assert.Equal(110f, resetPatrol.Position.X, 3);
        }

        /// <summary>
        /// Tests that gameplay rotator handles zero invalid negative and physics
        /// </summary>
        [Fact]
        public void Gameplay_RotatorHandlesZeroInvalidNegativeAndPhysics()
        {
            SceneDocument scene = CreateScene("Rotator");
            SceneObject rotator = AddObject(scene, 1, "Rotator", 0f, 0f);
            rotator.Rotation = 10f;
            rotator.Behaviors.Add(new SceneBehavior { Kind = SceneBehaviorKind.Rotator, Speed = 90f });
            SceneObject zero = AddObject(scene, 2, "Zero", 0f, 0f);
            zero.Rotation = 5f;
            zero.Behaviors.Add(new SceneBehavior { Kind = SceneBehaviorKind.Rotator, Speed = 0f });
            SceneObject negative = AddObject(scene, 3, "Negative", 0f, 0f);
            negative.Behaviors.Add(new SceneBehavior { Kind = SceneBehaviorKind.Rotator, Speed = -45f });
            SceneObject nan = AddObject(scene, 4, "NaN", 0f, 0f);
            nan.Behaviors.Add(new SceneBehavior { Kind = SceneBehaviorKind.Rotator, Speed = float.NaN });
            SceneObject infinity = AddObject(scene, 5, "Infinity", 0f, 0f);
            infinity.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.Rotator,
                Speed = float.PositiveInfinity
            });
            SceneObject physicsRotator = AddObject(scene, 6, "Physics Rotator", 100f, 100f, true);
            physicsRotator.Behaviors.Add(new SceneBehavior { Kind = SceneBehaviorKind.Rotator, Speed = 90f });

            using SceneRuntime runtime = new SceneRuntime(scene);
            runtime.Gameplay.Step(runtime, 0.05f);
            Assert.Equal(6, runtime.Gameplay.LastBehaviorUpdates);
            Assert.Equal(14.5f, rotator.Rotation, 3);
            Assert.Equal(90f, rotator.AngularVelocity, 3);
            Assert.Equal(5f, zero.Rotation, 3);
            Assert.Equal(0f, zero.AngularVelocity, 3);
            Assert.Equal(-2.25f, negative.Rotation, 3);
            Assert.Equal(-45f, negative.AngularVelocity, 3);
            Assert.Equal(4.5f, nan.Rotation, 3);
            Assert.Equal(90f, nan.AngularVelocity, 3);
            Assert.Equal(4.5f, infinity.Rotation, 3);
            Assert.Equal(4.5f, physicsRotator.Rotation, 3);
            Assert.Equal(90f, physicsRotator.AngularVelocity, 3);
            Assert.True(runtime.Physics.TryGetBody(6, out var body));
            Assert.Equal(4.5f * MathF.PI / 180f, body.Rotation, 3);

            runtime.Gameplay.Step(runtime, 0.05f);
            Assert.Equal(19f, rotator.Rotation, 3);
            Assert.Equal(9f, physicsRotator.Rotation, 3);
        }

        /// <summary>
        /// Tests that gameplay follow target handles missing zero speed distance physics and sanitization
        /// </summary>
        [Fact]
        public void Gameplay_FollowTargetHandlesMissingZeroSpeedDistancePhysicsAndSanitization()
        {
            SceneDocument scene = CreateScene("Follow");
            SceneObject targetHorizontal = AddObject(scene, 10, "Target Horizontal", 200f, 100f);
            SceneObject samePositionTarget = AddObject(scene, 11, "Same Position Target", 600f, 300f);
            SceneObject diagonalTarget = AddObject(scene, 13, "Diagonal Target", 30f, 40f);
            SceneObject nanTarget = AddObject(scene, 14, "NaN Target", 200f, 200f);

            SceneObject follower = AddObject(scene, 1, "Follower", 100f, 100f);
            follower.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.FollowTarget,
                TargetObjectId = 10,
                Speed = 100f
            });
            SceneObject missing = AddObject(scene, 2, "Missing", 300f, 100f);
            missing.Velocity = new Vector2F(9f, 9f);
            missing.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.FollowTarget,
                TargetObjectId = 999,
                Speed = 100f
            });
            SceneObject stopped = AddObject(scene, 3, "Stopped", 400f, 100f);
            stopped.Velocity = new Vector2F(7f, 7f);
            stopped.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.FollowTarget,
                TargetObjectId = 10,
                Speed = 0f
            });
            SceneObject physicsFollower = AddObject(scene, 4, "Physics Follower", 500f, 100f, true);
            physicsFollower.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.FollowTarget,
                TargetObjectId = 10,
                Speed = 100f
            });
            SceneObject atDistance = AddObject(scene, 5, "At Distance", 600f, 300f);
            atDistance.Velocity = new Vector2F(50f, 50f);
            atDistance.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.FollowTarget,
                TargetObjectId = 11,
                Speed = 100f
            });
            SceneObject physicsAtDistance = AddObject(scene, 6, "Physics At Distance", 600f, 300f, true);
            physicsAtDistance.Velocity = new Vector2F(50f, 50f);
            physicsAtDistance.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.FollowTarget,
                TargetObjectId = 11,
                Speed = 100f
            });
            SceneObject overshoot = AddObject(scene, 7, "Overshoot", 190f, 100f);
            overshoot.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.FollowTarget,
                TargetObjectId = 10,
                Speed = 100f
            });
            SceneObject diagonal = AddObject(scene, 8, "Diagonal", 0f, 0f);
            diagonal.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.FollowTarget,
                TargetObjectId = 13,
                Speed = 100f
            });
            SceneObject nanSpeed = AddObject(scene, 9, "NaN Speed", 100f, 200f);
            nanSpeed.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.FollowTarget,
                TargetObjectId = 14,
                Speed = float.NaN
            });
            SceneObject negativeSpeed = AddObject(scene, 12, "Negative Speed", 600f, 200f);
            negativeSpeed.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.FollowTarget,
                TargetObjectId = 14,
                Speed = -50f
            });

            using SceneRuntime runtime = new SceneRuntime(scene);
            runtime.Gameplay.Step(runtime, 0.05f);
            Assert.Equal(10, runtime.Gameplay.LastBehaviorUpdates);
            Assert.Equal(105f, follower.Position.X, 3);
            Assert.Equal(new Vector2F(100f, 0f), follower.Velocity);
            Assert.Equal(300f, missing.Position.X, 3);
            Assert.Equal(new Vector2F(9f, 9f), missing.Velocity);
            Assert.Equal(400f, stopped.Position.X, 3);
            Assert.Equal(new Vector2F(7f, 7f), stopped.Velocity);
            Assert.True(runtime.Physics.GetLinearVelocity(4, out Vector2F physicsVelocity));
            Assert.Equal(-100f, physicsVelocity.X, 3);
            Assert.Equal(0f, physicsVelocity.Y, 3);
            Assert.Equal(-100f, physicsFollower.Velocity.X, 3);
            Assert.Equal(new Vector2F(0f, 0f), atDistance.Velocity);
            Assert.Equal(600f, atDistance.Position.X, 3);
            Assert.True(runtime.Physics.GetLinearVelocity(6, out physicsVelocity));
            Assert.Equal(0f, physicsVelocity.X, 3);
            Assert.Equal(0f, physicsVelocity.Y, 3);
            Assert.Equal(new Vector2F(0f, 0f), physicsAtDistance.Velocity);
            Assert.Equal(195f, overshoot.Position.X, 3);
            Assert.Equal(new Vector2F(100f, 0f), overshoot.Velocity);
            Assert.Equal(3f, diagonal.Position.X, 3);
            Assert.Equal(4f, diagonal.Position.Y, 3);
            Assert.Equal(60f, diagonal.Velocity.X, 3);
            Assert.Equal(80f, diagonal.Velocity.Y, 3);
            Assert.Equal(106f, nanSpeed.Position.X, 3);
            Assert.Equal(new Vector2F(120f, 0f), nanSpeed.Velocity);
            Assert.Equal(597.5f, negativeSpeed.Position.X, 3);
            Assert.Equal(new Vector2F(-50f, 0f), negativeSpeed.Velocity);

            runtime.Gameplay.Step(runtime, 0.05f);
            Assert.Equal(200f, overshoot.Position.X, 3);
            runtime.Gameplay.Step(runtime, 0.05f);
            Assert.Equal(200f, overshoot.Position.X, 3);
            Assert.Equal(Vector2F.Zero, overshoot.Velocity);
            Assert.Equal(600f, atDistance.Position.X, 3);
            Assert.Equal(Vector2F.Zero, atDistance.Velocity);
        }

        /// <summary>
        /// Tests that gameplay oscillator handles physics fallback negative range and disabled
        /// </summary>
        [Fact]
        public void Gameplay_OscillatorHandlesPhysicsFallbackNegativeRangeAndDisabled()
        {
            SceneDocument scene = CreateScene("Oscillator");
            SceneObject oscillator = AddObject(scene, 1, "Oscillator", 500f, 100f);
            oscillator.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.Oscillator,
                Range = 40f,
                Frequency = 1f
            });
            SceneObject physicsOscillator = AddObject(scene, 2, "Physics Oscillator", 100f, 100f, true);
            physicsOscillator.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.Oscillator,
                Range = 20f,
                Frequency = 1f
            });
            SceneObject fallback = AddObject(scene, 3, "Fallback", 300f, 100f);
            fallback.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.Oscillator,
                Range = float.NaN,
                Frequency = float.NaN
            });
            SceneObject negativeRange = AddObject(scene, 4, "Negative Range", 300f, 300f);
            negativeRange.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.Oscillator,
                Range = -20f,
                Frequency = 1f
            });
            SceneObject disabled = AddObject(scene, 5, "Disabled", 700f, 700f);
            disabled.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.Oscillator,
                Range = 30f,
                Frequency = 1f,
                Enabled = false
            });

            using SceneRuntime runtime = new SceneRuntime(scene);
            runtime.Gameplay.Step(runtime, 0.25f);
            Assert.Equal(4, runtime.Gameplay.LastBehaviorUpdates);
            Assert.Equal(540f, oscillator.Position.X, 3);
            Assert.Equal(100f, oscillator.Position.Y, 3);
            Assert.Equal(0f, oscillator.Velocity.X, 3);
            Assert.Equal(0f, oscillator.Velocity.Y, 3);
            Assert.Equal(120f, physicsOscillator.Position.X, 3);
            Assert.Equal(100f, physicsOscillator.Position.Y, 3);
            Assert.True(runtime.Physics.TryGetBody(2, out var body));
            Assert.Equal(1.2f, body.Position.X, 3);
            Assert.Equal(1f, body.Position.Y, 3);
            Assert.Equal(400f, fallback.Position.X, 3);
            Assert.Equal(280f, negativeRange.Position.X, 3);
            Assert.Equal(700f, disabled.Position.X, 3);

            runtime.Gameplay.Step(runtime, 0.25f);
            Assert.Equal(500f, oscillator.Position.X, 2);
            Assert.InRange(oscillator.Velocity.X, -252f, -251f);
            Assert.Equal(100f, physicsOscillator.Position.X, 2);
            Assert.Equal(300f, negativeRange.Position.X, 2);
        }

        /// <summary>
        /// Tests that gameplay execute action handles all kinds targets and null inputs
        /// </summary>
        [Fact]
        public void Gameplay_ExecuteActionHandlesAllKindsTargetsAndNullInputs()
        {
            SceneDocument scene = CreateScene("Gameplay Actions");
            scene.AudioClips.Add(new SceneAudioClip
            {
                Id = 1,
                Name = "Beep",
                Resource = "Audio/beep.wav",
                BaseVolume = 1f,
                MaxInstances = 8,
                CooldownSeconds = 0f
            });
            scene.NextAudioClipId = 2;
            scene.AnimationClips.Add(new SceneAnimationClip
            {
                Id = 1,
                Name = "Wave",
                Frames = new List<int> { 0, 1 },
                FramesPerSecond = 8f
            });
            scene.NextAnimationClipId = 2;
            scene.AudioListenerPosition = new Vector2F(100f, 100f);

            SceneObject owner = AddObject(scene, 1, "Owner");
            SceneObject target = AddObject(scene, 2, "Target", 100f, 100f);
            target.AudioClipId = 1;
            target.AudioEnabled = true;
            target.AudioSpatial = false;
            target.AudioVolume = 1f;
            target.AudioMaxDistance = 1000f;
            target.AnimationClipId = 1;
            target.AnimationAutoPlay = false;
            SceneObject spatialTarget = AddObject(scene, 3, "Spatial Target", 100f, 100f);
            spatialTarget.AudioClipId = 1;
            spatialTarget.AudioSpatial = true;
            spatialTarget.AudioVolume = 1f;
            spatialTarget.AudioMaxDistance = 1000f;
            spatialTarget.AnimationClipId = 1;
            spatialTarget.AnimationAutoPlay = false;
            SceneObject physicsTarget = AddObject(scene, 4, "Physics Target", 300f, 300f, true);
            SceneObject victim = AddObject(scene, 5, "Victim");

            RecordingPlayerFactory factory = new RecordingPlayerFactory();
            using SceneRuntime runtime = new SceneRuntime(scene, factory.Create);
            runtime.Audio.SpatialAudioEnabled = true;

            Assert.False(runtime.Gameplay.ExecuteAction(null, owner, new SceneAction()));
            Assert.False(runtime.Gameplay.ExecuteAction(runtime, owner, null));
            Assert.False(runtime.Gameplay.ExecuteAction(null, owner, null));
            Assert.Equal(0, runtime.Gameplay.LastActionsExecuted);

            int before = runtime.Gameplay.LastActionsExecuted;
            Assert.True(runtime.Gameplay.ExecuteAction(runtime, owner, new SceneAction
            {
                Kind = SceneActionKind.PlayAudio,
                TargetObjectId = 2,
                ClipId = 1
            }));
            Assert.Equal(before + 1, runtime.Gameplay.LastActionsExecuted);
            Assert.Single(factory.Players);
            Assert.Equal("Audio/beep.wav", factory.Players[0].LastPlay);

            Assert.True(runtime.Gameplay.ExecuteAction(runtime, owner, new SceneAction
            {
                Kind = SceneActionKind.PlayAudio,
                TargetObjectId = 3,
                ClipId = 1
            }));
            Assert.Equal(2, factory.Players.Count);
            Assert.Equal("Audio/beep.wav", factory.Players[1].LastPlay);

            Assert.True(runtime.Gameplay.ExecuteAction(runtime, owner, new SceneAction
            {
                Kind = SceneActionKind.PlayAudio,
                TargetObjectId = 2,
                ClipId = 0
            }));
            Assert.Equal(3, factory.Players.Count);

            Assert.True(runtime.Gameplay.ExecuteAction(runtime, owner, new SceneAction
            {
                Kind = SceneActionKind.PlayAudio,
                TargetObjectId = 999,
                ClipId = 1
            }));
            Assert.Equal(4, factory.Players.Count);

            Assert.True(runtime.Gameplay.ExecuteAction(runtime, owner, new SceneAction
            {
                Kind = SceneActionKind.PlayAudio,
                TargetObjectId = 999,
                ClipId = 0
            }));
            Assert.Equal(4, factory.Players.Count);

            Assert.True(runtime.Gameplay.ExecuteAction(runtime, owner, new SceneAction
            {
                Kind = SceneActionKind.PlayAnimation,
                TargetObjectId = 2,
                ClipId = 1
            }));
            Assert.True(runtime.Animation.IsPlaying(target.Id));

            Assert.True(runtime.Gameplay.ExecuteAction(runtime, owner, new SceneAction
            {
                Kind = SceneActionKind.PlayAnimation,
                TargetObjectId = 3,
                ClipId = 0
            }));
            Assert.True(runtime.Animation.IsPlaying(spatialTarget.Id));

            Assert.True(runtime.Gameplay.ExecuteAction(runtime, owner, new SceneAction
            {
                Kind = SceneActionKind.PlayAnimation,
                TargetObjectId = 999,
                ClipId = 1
            }));
            Assert.True(runtime.Gameplay.ExecuteAction(runtime, owner, new SceneAction
            {
                Kind = SceneActionKind.PlayAnimation,
                TargetObjectId = 2,
                ClipId = 999
            }));

            Assert.True(runtime.Gameplay.ExecuteAction(runtime, owner, new SceneAction
            {
                Kind = SceneActionKind.SetVelocity,
                TargetObjectId = 2,
                Value = new Vector2F(12f, -8f)
            }));
            Assert.Equal(new Vector2F(12f, -8f), target.Velocity);

            Assert.True(runtime.Gameplay.ExecuteAction(runtime, owner, new SceneAction
            {
                Kind = SceneActionKind.SetVelocity,
                TargetObjectId = 4,
                Value = new Vector2F(-30f, 40f)
            }));
            Assert.Equal(new Vector2F(-30f, 40f), physicsTarget.Velocity);
            Assert.True(runtime.Physics.GetLinearVelocity(4, out Vector2F velocity));
            Assert.Equal(-30f, velocity.X, 3);
            Assert.Equal(40f, velocity.Y, 3);

            Assert.True(runtime.Gameplay.ExecuteAction(runtime, owner, new SceneAction
            {
                Kind = SceneActionKind.SetVelocity,
                TargetObjectId = 4,
                Value = Vector2F.Zero
            }));
            Assert.True(runtime.Gameplay.ExecuteAction(runtime, owner, new SceneAction
            {
                Kind = SceneActionKind.ApplyImpulse,
                TargetObjectId = 4,
                Value = new Vector2F(600f, 0f)
            }));
            Assert.True(runtime.Physics.GetLinearVelocity(4, out velocity));
            Assert.True(velocity.X > 0f);

            Assert.True(runtime.Gameplay.ExecuteAction(runtime, owner, new SceneAction
            {
                Kind = SceneActionKind.ApplyImpulse,
                TargetObjectId = 2,
                Value = new Vector2F(100f, 0f)
            }));
            Assert.Equal(new Vector2F(12f, -8f), target.Velocity);
            Assert.True(runtime.Gameplay.ExecuteAction(runtime, owner, new SceneAction
            {
                Kind = SceneActionKind.ApplyImpulse,
                TargetObjectId = 999,
                Value = new Vector2F(100f, 0f)
            }));

            Assert.True(runtime.Gameplay.ExecuteAction(runtime, owner, new SceneAction
            {
                Kind = SceneActionKind.SetActive,
                TargetObjectId = 2,
                BoolValue = false
            }));
            Assert.False(target.Active);
            Assert.True(runtime.Gameplay.ExecuteAction(runtime, owner, new SceneAction
            {
                Kind = SceneActionKind.SetActive,
                TargetObjectId = 2,
                BoolValue = true
            }));
            Assert.True(target.Active);

            Assert.True(runtime.Gameplay.ExecuteAction(runtime, owner, new SceneAction
            {
                Kind = SceneActionKind.SetActive,
                TargetObjectId = 4,
                BoolValue = false
            }));
            Assert.False(physicsTarget.Active);
            Assert.True(runtime.Physics.TryGetBody(4, out var body));
            Assert.False(body.Enabled);
            Assert.True(runtime.Gameplay.ExecuteAction(runtime, owner, new SceneAction
            {
                Kind = SceneActionKind.SetActive,
                TargetObjectId = 4,
                BoolValue = true
            }));
            Assert.True(physicsTarget.Active);
            Assert.True(body.Enabled);

            Assert.True(runtime.Gameplay.ExecuteAction(runtime, owner, new SceneAction
            {
                Kind = SceneActionKind.Destroy,
                TargetObjectId = 5
            }));
            Assert.False(victim.Active);
            Assert.False(victim.Visible);
            Assert.True(runtime.Gameplay.ExecuteAction(runtime, owner, new SceneAction
            {
                Kind = SceneActionKind.Destroy,
                TargetObjectId = 4
            }));
            Assert.False(physicsTarget.Active);
            Assert.False(physicsTarget.Visible);
            Assert.False(body.Enabled);
            Assert.True(runtime.Gameplay.ExecuteAction(runtime, owner, new SceneAction
            {
                Kind = SceneActionKind.Destroy,
                TargetObjectId = 999
            }));

            Assert.True(runtime.Gameplay.ExecuteAction(runtime, owner, new SceneAction
            {
                Kind = SceneActionKind.SetVelocity,
                TargetObjectId = 0,
                Value = new Vector2F(3f, 4f)
            }));
            Assert.Equal(new Vector2F(3f, 4f), owner.Velocity);
            Assert.True(runtime.Gameplay.ExecuteAction(runtime, owner, new SceneAction
            {
                Kind = SceneActionKind.SetVelocity,
                TargetObjectId = -1,
                Value = new Vector2F(2f, 2f)
            }));
            Assert.Equal(new Vector2F(2f, 2f), owner.Velocity);
        }

        /// <summary>
        /// Tests that gameplay process trigger events filters targets disabled behaviors and kinds
        /// </summary>
        [Fact]
        public void Gameplay_ProcessTriggerEventsFiltersTargetsDisabledBehaviorsAndKinds()
        {
            SceneDocument scene = CreateScene("Gameplay Trigger Actions");
            SceneObject sensor = AddObject(scene, 1, "Sensor", 200f, 200f, true);
            sensor.Static = true;
            sensor.IsTrigger = true;
            sensor.Size = new Vector2F(40f, 40f);
            SceneObject mover = AddObject(scene, 2, "Mover", 100f, 200f, true);
            mover.Shape = SceneShapeKind.Circle;
            mover.Size = new Vector2F(20f, 20f);
            mover.Velocity = new Vector2F(200f, 0f);
            mover.Friction = 0f;
            mover.Restitution = 0f;
            SceneObject matchingTarget = AddObject(scene, 3, "Matching Target");
            SceneObject mismatchTarget = AddObject(scene, 4, "Mismatch Target");
            SceneObject disabledTarget = AddObject(scene, 5, "Disabled Target");
            SceneObject wildcardTarget = AddObject(scene, 6, "Wildcard Target");
            SceneObject wrongKindTarget = AddObject(scene, 7, "Wrong Kind Target");

            SceneBehavior wrongKind = new SceneBehavior
            {
                Kind = SceneBehaviorKind.TriggerActions,
                TargetObjectId = 2,
                Actions = new List<SceneAction>
                {
                    new SceneAction { Kind = SceneActionKind.SetActive, TargetObjectId = 7, BoolValue = false }
                }
            };
            sensor.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.TriggerActions,
                TargetObjectId = 2,
                Actions = new List<SceneAction>
                {
                    new SceneAction { Kind = SceneActionKind.SetActive, TargetObjectId = 3, BoolValue = false }
                }
            });
            sensor.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.TriggerActions,
                TargetObjectId = 99,
                Actions = new List<SceneAction>
                {
                    new SceneAction { Kind = SceneActionKind.SetActive, TargetObjectId = 4, BoolValue = false }
                }
            });
            sensor.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.TriggerActions,
                TargetObjectId = 2,
                Enabled = false,
                Actions = new List<SceneAction>
                {
                    new SceneAction { Kind = SceneActionKind.SetActive, TargetObjectId = 5, BoolValue = false }
                }
            });
            sensor.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.TriggerActions,
                TargetObjectId = 0,
                Actions = new List<SceneAction>
                {
                    new SceneAction { Kind = SceneActionKind.SetActive, TargetObjectId = 6, BoolValue = false }
                }
            });
            sensor.Behaviors.Add(null);
            sensor.Behaviors.Add(wrongKind);

            using SceneRuntime runtime = new SceneRuntime(scene);
            wrongKind.Kind = SceneBehaviorKind.Patrol;

            bool fired = false;
            int maxTriggerEvents = 0;
            int maxActions = 0;
            for (int i = 0; i < 40; i++)
            {
                runtime.Step(0.05f);
                if (runtime.Gameplay.LastTriggerEvents > 0)
                {
                    fired = true;
                    maxTriggerEvents = Math.Max(maxTriggerEvents, runtime.Gameplay.LastTriggerEvents);
                    maxActions = Math.Max(maxActions, runtime.Gameplay.LastActionsExecuted);
                }
            }

            Assert.True(fired);
            Assert.Equal(2, maxTriggerEvents);
            Assert.Equal(2, maxActions);
            Assert.False(matchingTarget.Active);
            Assert.False(wildcardTarget.Active);
            Assert.True(mismatchTarget.Active);
            Assert.True(disabledTarget.Active);
            Assert.True(wrongKindTarget.Active);
        }

        /// <summary>
        /// Tests that gameplay null systems and empty trigger events are safe
        /// </summary>
        [Fact]
        public void Gameplay_NullSystemsAndEmptyTriggerEventsAreSafe()
        {
            SceneGameplaySystem standalone = new SceneGameplaySystem();
            standalone.Step(null, 0.05f);
            Assert.Equal(0, standalone.LastActionsExecuted);
            Assert.Equal(0, standalone.LastBehaviorUpdates);
            Assert.Equal(0, standalone.LastTriggerEvents);
            standalone.ProcessTriggerEvents(null);
            Assert.Equal(0, standalone.LastTriggerEvents);
            Assert.False(standalone.ExecuteAction(null, null, new SceneAction()));
            Assert.False(standalone.ExecuteAction(null, null, null));

            SceneDocument scene = CreateScene("No Trigger Events");
            AddObject(scene, 1, "Plain");
            using SceneRuntime runtime = new SceneRuntime(scene);
            runtime.Gameplay.ProcessTriggerEvents(runtime);
            Assert.Equal(0, runtime.Gameplay.LastTriggerEvents);
            runtime.Gameplay.Step(runtime, 0.05f);
            Assert.Equal(0, runtime.Gameplay.LastBehaviorUpdates);
            Assert.Equal(0, runtime.Gameplay.LastActionsExecuted);
            Assert.Equal(0, runtime.Gameplay.LastTriggerEvents);
        }
    }
}
