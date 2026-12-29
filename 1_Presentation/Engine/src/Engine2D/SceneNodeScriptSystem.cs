using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Logging;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     Runtime executor for visual node-script graphs attached to scene objects.
    /// </summary>
    public sealed class SceneNodeScriptSystem
    {
        /// <summary>
        /// The graph runtime state class
        /// </summary>
        private sealed class GraphRuntimeState
        {
            /// <summary>
            /// The started
            /// </summary>
            public bool Started;
            /// <summary>
            /// The dictionary
            /// </summary>
            public readonly Dictionary<int, float> PendingDelays = new Dictionary<int, float>();
        }

        /// <summary>
        /// The graph runtime state
        /// </summary>
        private readonly Dictionary<int, GraphRuntimeState> _states = new Dictionary<int, GraphRuntimeState>();

        /// <summary>Gets the number of node executions during the last simulation step.</summary>
        public int LastExecutedNodes { get; private set; }

        /// <summary>Gets the number of event firings during the last simulation step.</summary>
        public int LastEventFirings { get; private set; }

        /// <summary>Gets the number of completed delay nodes during the last simulation step.</summary>
        public int LastTimersCompleted { get; private set; }

        /// <summary>Gets the number of active node graphs processed in the last step.</summary>
        public int ActiveGraphCount { get; private set; }

        /// <summary>Resets per-play runtime state and counters.</summary>
        public void Reset()
        {
            _states.Clear();
            LastExecutedNodes = 0;
            LastEventFirings = 0;
            LastTimersCompleted = 0;
            ActiveGraphCount = 0;
        }

        /// <summary>
        ///     Runs start/tick/input events and pending delays for every active graph.
        /// </summary>
        public void Step(SceneRuntime runtime, float deltaTime)
        {
            LastExecutedNodes = 0;
            LastEventFirings = 0;
            LastTimersCompleted = 0;
            ActiveGraphCount = 0;
            if (runtime == null || runtime.Scene == null)
            {
                return;
            }

            List<SceneObject> objects = runtime.Scene.Objects;
            for (int i = 0; i < objects.Count; i++)
            {
                SceneObject owner = objects[i];
                if (owner == null || !SceneHierarchy.IsActiveInHierarchy(runtime.Scene, owner))
                {
                    continue;
                }

                SceneNodeGraph graph = owner.NodeGraph;
                if (graph == null || !graph.Enabled || graph.Nodes == null || graph.Nodes.Count == 0)
                {
                    continue;
                }

                if (!graph.Validate(out _))
                {
                    continue;
                }

                ActiveGraphCount++;
                GraphRuntimeState state = GetState(owner.Id);
                if (!state.Started)
                {
                    state.Started = true;
                    FireEventNodes(runtime, owner, graph, state, SceneNodeKind.EventStart, 0);
                }

                FireEventNodes(runtime, owner, graph, state, SceneNodeKind.EventTick, 0);
                for (int n = 0; n < graph.Nodes.Count; n++)
                {
                    SceneGraphNode node = graph.Nodes[n];
                    if (node == null || !node.Enabled || node.Kind != SceneNodeKind.EventInput)
                    {
                        continue;
                    }

                    if (IsInputPressed(runtime, node.InputEvent))
                    {
                        ExecuteOutput(runtime, owner, graph, node, SceneNodePins.ExecOutput, state, 0,
                            new HashSet<int>(), 0);
                        LastEventFirings++;
                    }
                }

                if (state.PendingDelays.Count > 0)
                {
                    ProcessDelays(runtime, owner, graph, state, EngineMathF.Max(0f, deltaTime));
                }
            }
        }

        /// <summary>
        ///     Fires Event Trigger nodes for each trigger-enter event produced by the physics step.
        /// </summary>
        public void ProcessTriggerEvents(SceneRuntime runtime)
        {
            if (runtime == null || runtime.Scene == null || runtime.Physics == null)
            {
                return;
            }

            IReadOnlyList<ScenePhysicsTriggerEvent> events = runtime.Physics.TriggerEvents;
            if (events == null || events.Count == 0)
            {
                return;
            }

            for (int e = 0; e < events.Count; e++)
            {
                ScenePhysicsTriggerEvent triggerEvent = events[e];
                if (!triggerEvent.Entered)
                {
                    continue;
                }

                for (int i = 0; i < runtime.Scene.Objects.Count; i++)
                {
                    SceneObject owner = runtime.Scene.Objects[i];
                    if (owner == null || !SceneHierarchy.IsActiveInHierarchy(runtime.Scene, owner) ||
                        owner.NodeGraph == null || !owner.NodeGraph.Enabled)
                    {
                        continue;
                    }

                    int otherObjectId = 0;
                    if (triggerEvent.BodyAId == owner.Id)
                    {
                        otherObjectId = triggerEvent.BodyBId;
                    }
                    else if (triggerEvent.BodyBId == owner.Id)
                    {
                        otherObjectId = triggerEvent.BodyAId;
                    }
                    else
                    {
                        continue;
                    }

                    GraphRuntimeState state = GetState(owner.Id);
                    FireEventNodes(runtime, owner, owner.NodeGraph, state, SceneNodeKind.EventTrigger, otherObjectId);
                }
            }
        }

        /// <summary>
        /// Processes the delays using the specified runtime
        /// </summary>
        /// <param name="runtime">The runtime</param>
        /// <param name="owner">The owner</param>
        /// <param name="graph">The graph</param>
        /// <param name="state">The state</param>
        /// <param name="deltaTime">The delta time</param>
        private void ProcessDelays(SceneRuntime runtime, SceneObject owner, SceneNodeGraph graph, GraphRuntimeState state, float deltaTime)
        {
            List<int> keys = new List<int>(state.PendingDelays.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                int nodeId = keys[i];
                float remaining = state.PendingDelays[nodeId];
                remaining -= deltaTime;
                if (remaining > 0.0001f)
                {
                    state.PendingDelays[nodeId] = remaining;
                    continue;
                }

                state.PendingDelays.Remove(nodeId);
                LastTimersCompleted++;
                SceneGraphNode node = graph.FindNode(nodeId);
                if (node != null && node.Enabled)
                {
                    ExecuteOutput(runtime, owner, graph, node, SceneNodePins.ExecOutput, state, 0,
                        new HashSet<int>(), 0);
                }
            }
        }

        /// <summary>
        /// Fires the event nodes using the specified runtime
        /// </summary>
        /// <param name="runtime">The runtime</param>
        /// <param name="owner">The owner</param>
        /// <param name="graph">The graph</param>
        /// <param name="state">The state</param>
        /// <param name="kind">The kind</param>
        /// <param name="otherObjectId">The other object id</param>
        private void FireEventNodes(SceneRuntime runtime, SceneObject owner, SceneNodeGraph graph, GraphRuntimeState state,
            SceneNodeKind kind, int otherObjectId)
        {
            for (int n = 0; n < graph.Nodes.Count; n++)
            {
                SceneGraphNode node = graph.Nodes[n];
                if (node == null || !node.Enabled || node.Kind != kind)
                {
                    continue;
                }

                ExecuteOutput(runtime, owner, graph, node, SceneNodePins.ExecOutput, state, otherObjectId,
                    new HashSet<int>(), 0);
                LastEventFirings++;
            }
        }

        /// <summary>
        /// Executes the output using the specified runtime
        /// </summary>
        /// <param name="runtime">The runtime</param>
        /// <param name="owner">The owner</param>
        /// <param name="graph">The graph</param>
        /// <param name="node">The node</param>
        /// <param name="outputPin">The output pin</param>
        /// <param name="state">The state</param>
        /// <param name="otherObjectId">The other object id</param>
        /// <param name="chain">The chain</param>
        /// <param name="depth">The depth</param>
        private void ExecuteOutput(SceneRuntime runtime, SceneObject owner, SceneNodeGraph graph, SceneGraphNode node,
            int outputPin, GraphRuntimeState state, int otherObjectId, HashSet<int> chain, int depth)
        {
            if (depth > 64)
            {
                return;
            }

            List<SceneGraphLink> links = graph.GetOutgoingLinks(node.Id, outputPin);
            for (int i = 0; i < links.Count; i++)
            {
                SceneGraphLink link = links[i];
                SceneGraphNode next = graph.FindNode(link.ToNodeId);
                if (next != null)
                {
                    ExecuteNode(runtime, owner, graph, next, state, otherObjectId, chain, depth + 1);
                }
            }
        }

        /// <summary>
        /// Executes the node using the specified runtime
        /// </summary>
        /// <param name="runtime">The runtime</param>
        /// <param name="owner">The owner</param>
        /// <param name="graph">The graph</param>
        /// <param name="node">The node</param>
        /// <param name="state">The state</param>
        /// <param name="otherObjectId">The other object id</param>
        /// <param name="chain">The chain</param>
        /// <param name="depth">The depth</param>
        private void ExecuteNode(SceneRuntime runtime, SceneObject owner, SceneNodeGraph graph, SceneGraphNode node,
            GraphRuntimeState state, int otherObjectId, HashSet<int> chain, int depth)
        {
            if (node == null || !node.Enabled || depth > 64 || !chain.Add(node.Id))
            {
                return;
            }

            LastExecutedNodes++;
            try
            {
                switch (node.Kind)
                {
                    case SceneNodeKind.Action:
                        runtime.Gameplay.ExecuteAction(runtime, owner, new SceneAction
                        {
                            Kind = node.ActionKind,
                            TargetObjectId = ResolveTarget(node.TargetObjectId, otherObjectId),
                            ClipId = node.ClipId,
                            Value = node.Value,
                            BoolValue = node.BoolValue
                        });
                        ExecuteOutput(runtime, owner, graph, node, SceneNodePins.ExecOutput, state, otherObjectId, chain, depth);
                        break;
                    case SceneNodeKind.Branch:
                        int pin = EvaluateCondition(runtime, owner, node, otherObjectId)
                            ? SceneNodePins.ExecOutput
                            : SceneNodePins.BranchFalseOutput;
                        ExecuteOutput(runtime, owner, graph, node, pin, state, otherObjectId, chain, depth);
                        break;
                    case SceneNodeKind.Delay:
                        if (!state.PendingDelays.ContainsKey(node.Id))
                        {
                            state.PendingDelays[node.Id] = EngineMathF.Max(0.01f, float.IsNaN(node.DelaySeconds) ? 1f : node.DelaySeconds);
                        }

                        break;
                    case SceneNodeKind.Log:
                        string line = "[NodeScript] " + owner.Name + ": " + (node.Message ?? string.Empty);
                        Logger.Info(line);
                        Console.WriteLine("Info: " + line);
                        ExecuteOutput(runtime, owner, graph, node, SceneNodePins.ExecOutput, state, otherObjectId, chain, depth);
                        break;
                }
            }
            catch (Exception exception)
            {
                EngineDiagnostics.Error("NodeGraph", "NODE_EXECUTION_FAILED",
                    "Node " + node.Id + " execution failed.", exception, "object=" + owner.Id + " kind=" + node.Kind);
            }
            finally
            {
                chain.Remove(node.Id);
            }
        }

        /// <summary>
        /// Evaluates the condition using the specified runtime
        /// </summary>
        /// <param name="runtime">The runtime</param>
        /// <param name="owner">The owner</param>
        /// <param name="node">The node</param>
        /// <param name="otherObjectId">The other object id</param>
        /// <returns>The bool</returns>
        private bool EvaluateCondition(SceneRuntime runtime, SceneObject owner, SceneGraphNode node, int otherObjectId)
        {
            switch (node.Condition)
            {
                case SceneNodeConditionKind.InputAction:
                    return runtime.Input != null && runtime.Input.ActionPressed;
                case SceneNodeConditionKind.InputJump:
                    return runtime.Input != null && runtime.Input.JumpPressed;
                case SceneNodeConditionKind.InputFire:
                    return runtime.Input != null && runtime.Input.FirePressed;
                case SceneNodeConditionKind.TargetActive:
                    int targetId = ResolveTarget(node.TargetObjectId, otherObjectId);
                    SceneObject target = runtime.Scene.FindObject(targetId > 0 ? targetId : owner.Id);
                    return target != null && SceneHierarchy.IsActiveInHierarchy(runtime.Scene, target);
                case SceneNodeConditionKind.AlwaysTrue:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Ises the input pressed using the specified runtime
        /// </summary>
        /// <param name="runtime">The runtime</param>
        /// <param name="inputEvent">The input event</param>
        /// <returns>The bool</returns>
        private static bool IsInputPressed(SceneRuntime runtime, SceneNodeInputEvent inputEvent)
        {
            if (runtime.Input == null)
            {
                return false;
            }

            switch (inputEvent)
            {
                case SceneNodeInputEvent.Jump:
                    return runtime.Input.JumpPressed;
                case SceneNodeInputEvent.Fire:
                    return runtime.Input.FirePressed;
                default:
                    return runtime.Input.ActionPressed;
            }
        }

        /// <summary>
        /// Resolves the target using the specified configured target id
        /// </summary>
        /// <param name="configuredTargetId">The configured target id</param>
        /// <param name="otherObjectId">The other object id</param>
        /// <returns>The configured target id</returns>
        private static int ResolveTarget(int configuredTargetId, int otherObjectId)
        {
            if (configuredTargetId < 0)
            {
                return otherObjectId;
            }

            return configuredTargetId;
        }

        /// <summary>
        /// Gets the state using the specified object id
        /// </summary>
        /// <param name="objectId">The object id</param>
        /// <returns>The state</returns>
        private GraphRuntimeState GetState(int objectId)
        {
            if (!_states.TryGetValue(objectId, out GraphRuntimeState state))
            {
                state = new GraphRuntimeState();
                _states[objectId] = state;
            }

            return state;
        }
    }
}
