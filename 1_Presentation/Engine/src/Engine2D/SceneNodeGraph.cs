using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>Kind of visual node in a scene script graph.</summary>
    public enum SceneNodeKind
    {
        /// <summary>
        /// The event start scene node kind
        /// </summary>
        EventStart,
        /// <summary>
        /// The event tick scene node kind
        /// </summary>
        EventTick,
        /// <summary>
        /// The event input scene node kind
        /// </summary>
        EventInput,
        /// <summary>
        /// The event trigger scene node kind
        /// </summary>
        EventTrigger,
        /// <summary>
        /// The action scene node kind
        /// </summary>
        Action,
        /// <summary>
        /// The branch scene node kind
        /// </summary>
        Branch,
        /// <summary>
        /// The delay scene node kind
        /// </summary>
        Delay,
        /// <summary>
        /// The log scene node kind
        /// </summary>
        Log
    }

    /// <summary>Input edge that triggers an input event node.</summary>
    public enum SceneNodeInputEvent
    {
        /// <summary>
        /// The action scene node input event
        /// </summary>
        Action,
        /// <summary>
        /// The jump scene node input event
        /// </summary>
        Jump,
        /// <summary>
        /// The fire scene node input event
        /// </summary>
        Fire
    }

    /// <summary>Condition evaluated by a branch node.</summary>
    public enum SceneNodeConditionKind
    {
        /// <summary>
        /// The input action scene node condition kind
        /// </summary>
        InputAction,
        /// <summary>
        /// The input jump scene node condition kind
        /// </summary>
        InputJump,
        /// <summary>
        /// The input fire scene node condition kind
        /// </summary>
        InputFire,
        /// <summary>
        /// The target active scene node condition kind
        /// </summary>
        TargetActive,
        /// <summary>
        /// The always true scene node condition kind
        /// </summary>
        AlwaysTrue,
        /// <summary>
        /// The always false scene node condition kind
        /// </summary>
        AlwaysFalse
    }

    /// <summary>Pin helpers and deterministic attribute ids shared by editor and runtime.</summary>
    public static class SceneNodePins
    {
        /// <summary>Exec input pin index.</summary>
        public const int ExecInput = 0;

        /// <summary>Default/true output pin index.</summary>
        public const int ExecOutput = 0;

        /// <summary>False output pin index for branch nodes.</summary>
        public const int BranchFalseOutput = 1;

        /// <summary>
        /// The attribute base
        /// </summary>
        private const int AttributeBase = 1000000;

        /// <summary>Returns the unique ImNodes attribute id for a node pin.</summary>
        public static int AttributeId(int nodeId, int pin)
        {
            return AttributeBase + (nodeId * 16) + pin;
        }

        /// <summary>Decodes an ImNodes attribute id back into node id and pin index.</summary>
        public static bool TryDecodeAttribute(int attributeId, out int nodeId, out int pin)
        {
            int relative = attributeId - AttributeBase;
            if (relative < 0)
            {
                nodeId = 0;
                pin = 0;
                return false;
            }

            nodeId = relative / 16;
            pin = relative % 16;
            return nodeId > 0;
        }

        /// <summary>Returns whether a node kind accepts an execution input.</summary>
        public static bool HasExecInput(SceneNodeKind kind)
        {
            return kind == SceneNodeKind.Action || kind == SceneNodeKind.Branch ||
                   kind == SceneNodeKind.Delay || kind == SceneNodeKind.Log;
        }

        /// <summary>Returns whether a node kind exposes an execution output.</summary>
        public static bool HasExecOutput(SceneNodeKind kind)
        {
            return true;
        }

        /// <summary>Returns the number of execution output pins for a node kind.</summary>
        public static int GetOutputPinCount(SceneNodeKind kind)
        {
            return kind == SceneNodeKind.Branch ? 2 : 1;
        }

        /// <summary>Returns whether a node pin is a valid execution output.</summary>
        public static bool IsValidOutput(SceneNodeKind kind, int pin)
        {
            return HasExecOutput(kind) && pin >= 0 && pin < GetOutputPinCount(kind);
        }

        /// <summary>Returns whether a node pin is a valid execution input.</summary>
        public static bool IsValidInput(SceneNodeKind kind, int pin)
        {
            return HasExecInput(kind) && pin == ExecInput;
        }
    }

    /// <summary>A single visual scripting node.</summary>
    public sealed class SceneGraphNode
    {
        /// <summary>
        /// Gets or sets the value of the id
        /// </summary>
        public int Id { get; set; }
        /// <summary>
        /// Gets or sets the value of the kind
        /// </summary>
        public SceneNodeKind Kind { get; set; } = SceneNodeKind.EventStart;
        /// <summary>
        /// Gets or sets the value of the title
        /// </summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the position
        /// </summary>
        public Vector2F Position { get; set; }
        /// <summary>
        /// Gets or sets the value of the enabled
        /// </summary>
        public bool Enabled { get; set; } = true;

        // Action node payload.
        /// <summary>
        /// Gets or sets the value of the action kind
        /// </summary>
        public SceneActionKind ActionKind { get; set; } = SceneActionKind.PlayAudio;
        /// <summary>
        /// Gets or sets the value of the target object id
        /// </summary>
        public int TargetObjectId { get; set; }
        /// <summary>
        /// Gets or sets the value of the clip id
        /// </summary>
        public int ClipId { get; set; }
        /// <summary>
        /// Gets or sets the value of the value
        /// </summary>
        public Vector2F Value { get; set; }
        /// <summary>
        /// Gets or sets the value of the bool value
        /// </summary>
        public bool BoolValue { get; set; } = true;

        // Event/condition/log/delay payload.
        /// <summary>
        /// Gets or sets the value of the input event
        /// </summary>
        public SceneNodeInputEvent InputEvent { get; set; } = SceneNodeInputEvent.Action;
        /// <summary>
        /// Gets or sets the value of the condition
        /// </summary>
        public SceneNodeConditionKind Condition { get; set; } = SceneNodeConditionKind.InputAction;
        /// <summary>
        /// Gets or sets the value of the delay seconds
        /// </summary>
        public float DelaySeconds { get; set; } = 1f;
        /// <summary>
        /// Gets or sets the value of the message
        /// </summary>
        public string Message { get; set; } = "Node Script";

        /// <summary>Returns the generated or custom node title.</summary>
        public string GetDisplayTitle()
        {
            if (!string.IsNullOrWhiteSpace(Title))
            {
                return Title;
            }

            switch (Kind)
            {
                case SceneNodeKind.EventStart:
                    return "Event Start";
                case SceneNodeKind.EventTick:
                    return "Event Tick";
                case SceneNodeKind.EventInput:
                    return InputEvent == SceneNodeInputEvent.Action
                        ? "Input: Action"
                        : InputEvent == SceneNodeInputEvent.Jump ? "Input: Jump" : "Input: Fire";
                case SceneNodeKind.EventTrigger:
                    return "On Trigger Enter";
                case SceneNodeKind.Action:
                    return "Action: " + GetActionKindName(ActionKind);
                case SceneNodeKind.Branch:
                    return "Branch";
                case SceneNodeKind.Delay:
                    return "Delay";
                default:
                    return "Log";
            }
        }

        /// <summary>
        /// Gets the action kind name using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <returns>The string</returns>
        private static string GetActionKindName(SceneActionKind kind)
        {
            switch (kind)
            {
                case SceneActionKind.PlayAudio:
                    return "Play Audio";
                case SceneActionKind.PlayAnimation:
                    return "Play Animation";
                case SceneActionKind.SetVelocity:
                    return "Set Velocity";
                case SceneActionKind.ApplyImpulse:
                    return "Apply Impulse";
                case SceneActionKind.SetActive:
                    return "Set Active";
                default:
                    return "Destroy";
            }
        }

        /// <summary>Creates a deep copy of this node.</summary>
        public SceneGraphNode Clone() => new SceneGraphNode
        {
            Id = Id,
            Kind = Kind,
            Title = Title,
            Position = Position,
            Enabled = Enabled,
            ActionKind = ActionKind,
            TargetObjectId = TargetObjectId,
            ClipId = ClipId,
            Value = Value,
            BoolValue = BoolValue,
            InputEvent = InputEvent,
            Condition = Condition,
            DelaySeconds = DelaySeconds,
            Message = Message
        };
    }

    /// <summary>A directed execution wire between two node pins.</summary>
    public sealed class SceneGraphLink
    {
        /// <summary>
        /// Gets or sets the value of the id
        /// </summary>
        public int Id { get; set; }
        /// <summary>
        /// Gets or sets the value of the from node id
        /// </summary>
        public int FromNodeId { get; set; }
        /// <summary>
        /// Gets or sets the value of the from pin
        /// </summary>
        public int FromPin { get; set; }
        /// <summary>
        /// Gets or sets the value of the to node id
        /// </summary>
        public int ToNodeId { get; set; }
        /// <summary>
        /// Gets or sets the value of the to pin
        /// </summary>
        public int ToPin { get; set; }

        /// <summary>Creates a deep copy of this link.</summary>
        public SceneGraphLink Clone() => new SceneGraphLink
        {
            Id = Id,
            FromNodeId = FromNodeId,
            FromPin = FromPin,
            ToNodeId = ToNodeId,
            ToPin = ToPin
        };
    }

    /// <summary>
    ///     Serializable visual script graph attached to a scene object. Execution flows from event
    ///     nodes through action, branch, delay and log nodes.
    /// </summary>
    public sealed class SceneNodeGraph
    {
        /// <summary>
        /// Gets or sets the value of the name
        /// </summary>
        public string Name { get; set; } = "Node Graph";
        /// <summary>
        /// Gets or sets the value of the enabled
        /// </summary>
        public bool Enabled { get; set; } = true;
        /// <summary>
        /// Gets or sets the value of the nodes
        /// </summary>
        public List<SceneGraphNode> Nodes { get; set; } = new List<SceneGraphNode>();
        /// <summary>
        /// Gets or sets the value of the links
        /// </summary>
        public List<SceneGraphLink> Links { get; set; } = new List<SceneGraphLink>();
        /// <summary>
        /// Gets or sets the value of the next node id
        /// </summary>
        public int NextNodeId { get; set; } = 1;
        /// <summary>
        /// Gets or sets the value of the next link id
        /// </summary>
        public int NextLinkId { get; set; } = 1;

        /// <summary>Finds a node by identifier.</summary>
        public SceneGraphNode FindNode(int id)
        {
            for (int i = 0; i < Nodes.Count; i++)
            {
                if (Nodes[i] != null && Nodes[i].Id == id)
                {
                    return Nodes[i];
                }
            }

            return null;
        }

        /// <summary>Finds a link by identifier.</summary>
        public SceneGraphLink FindLink(int id)
        {
            for (int i = 0; i < Links.Count; i++)
            {
                if (Links[i] != null && Links[i].Id == id)
                {
                    return Links[i];
                }
            }

            return null;
        }

        /// <summary>Adds a node with defaults for its kind.</summary>
        public SceneGraphNode AddNode(SceneNodeKind kind, Vector2F position)
        {
            if (NextNodeId <= 0)
            {
                NextNodeId = 1;
            }

            SceneGraphNode node = new SceneGraphNode
            {
                Id = NextNodeId++,
                Kind = kind,
                Position = position,
                Enabled = true
            };
            ApplyNodeDefaults(node);
            Nodes.Add(node);
            return node;
        }

        /// <summary>Removes a node and every wire attached to it.</summary>
        public bool RemoveNode(int nodeId)
        {
            bool removed = false;
            for (int i = Nodes.Count - 1; i >= 0; i--)
            {
                if (Nodes[i] != null && Nodes[i].Id == nodeId)
                {
                    Nodes.RemoveAt(i);
                    removed = true;
                }
            }

            if (removed)
            {
                Links.RemoveAll(link => link == null || link.FromNodeId == nodeId || link.ToNodeId == nodeId);
            }

            return removed;
        }

        /// <summary>Removes a link by identifier.</summary>
        public bool RemoveLink(int linkId)
        {
            for (int i = Links.Count - 1; i >= 0; i--)
            {
                if (Links[i] != null && Links[i].Id == linkId)
                {
                    Links.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        /// <summary>Returns the link feeding a node input pin, if any.</summary>
        public SceneGraphLink GetIncomingLink(int nodeId, int pin)
        {
            for (int i = 0; i < Links.Count; i++)
            {
                SceneGraphLink link = Links[i];
                if (link != null && link.ToNodeId == nodeId && link.ToPin == pin)
                {
                    return link;
                }
            }

            return null;
        }

        /// <summary>Returns outgoing links from a node pin.</summary>
        public List<SceneGraphLink> GetOutgoingLinks(int nodeId, int pin)
        {
            List<SceneGraphLink> result = new List<SceneGraphLink>();
            for (int i = 0; i < Links.Count; i++)
            {
                SceneGraphLink link = Links[i];
                if (link != null && link.FromNodeId == nodeId && link.FromPin == pin)
                {
                    result.Add(link);
                }
            }

            return result;
        }

        /// <summary>Validates whether two pins can be connected without creating a cycle.</summary>
        public bool CanConnect(int fromNodeId, int fromPin, int toNodeId, int toPin, out string error)
        {
            error = string.Empty;
            SceneGraphNode from = FindNode(fromNodeId);
            SceneGraphNode to = FindNode(toNodeId);
            if (from == null || to == null)
            {
                error = "Node not found.";
                return false;
            }

            if (fromNodeId == toNodeId)
            {
                error = "Cannot connect a node to itself.";
                return false;
            }

            if (!SceneNodePins.IsValidOutput(from.Kind, fromPin))
            {
                error = "The output pin is not valid for this node.";
                return false;
            }

            if (!SceneNodePins.IsValidInput(to.Kind, toPin))
            {
                error = "The input pin is not valid for this node.";
                return false;
            }

            if (WouldCreateCycle(fromNodeId, toNodeId))
            {
                error = "The connection would create an execution cycle.";
                return false;
            }

            return true;
        }

        /// <summary>Connects two pins, replacing any existing wire on the destination input.</summary>
        public SceneGraphLink Connect(int fromNodeId, int fromPin, int toNodeId, int toPin)
        {
            if (!CanConnect(fromNodeId, fromPin, toNodeId, toPin, out _))
            {
                return null;
            }

            for (int i = Links.Count - 1; i >= 0; i--)
            {
                SceneGraphLink existing = Links[i];
                if (existing != null && existing.ToNodeId == toNodeId && existing.ToPin == toPin)
                {
                    Links.RemoveAt(i);
                }
            }

            if (NextLinkId <= 0)
            {
                NextLinkId = 1;
            }

            SceneGraphLink link = new SceneGraphLink
            {
                Id = NextLinkId++,
                FromNodeId = fromNodeId,
                FromPin = fromPin,
                ToNodeId = toNodeId,
                ToPin = toPin
            };
            Links.Add(link);
            return link;
        }

        /// <summary>Creates a deep copy of the graph.</summary>
        public SceneNodeGraph Clone()
        {
            SceneNodeGraph clone = new SceneNodeGraph
            {
                Name = Name,
                Enabled = Enabled,
                NextNodeId = NextNodeId,
                NextLinkId = NextLinkId,
                Nodes = new List<SceneGraphNode>(Nodes != null ? Nodes.Count : 0),
                Links = new List<SceneGraphLink>(Links != null ? Links.Count : 0)
            };
            if (Nodes != null)
            {
                for (int i = 0; i < Nodes.Count; i++)
                {
                    clone.Nodes.Add(Nodes[i].Clone());
                }
            }

            if (Links != null)
            {
                for (int i = 0; i < Links.Count; i++)
                {
                    clone.Links.Add(Links[i].Clone());
                }
            }

            return clone;
        }

        /// <summary>
        ///     Finds a free grid position for a new node without overlapping existing nodes.
        /// </summary>
        public Vector2F FindFreeNodePosition()
        {
            for (int row = 0; row < 32; row++)
            {
                for (int column = 0; column < 8; column++)
                {
                    Vector2F candidate = new Vector2F(40f + (column * 240f), 40f + (row * 130f));
                    bool occupied = false;
                    for (int i = 0; i < Nodes.Count; i++)
                    {
                        SceneGraphNode node = Nodes[i];
                        if (node != null &&
                            EngineMathF.Abs(node.Position.X - candidate.X) < 180f &&
                            EngineMathF.Abs(node.Position.Y - candidate.Y) < 90f)
                        {
                            occupied = true;
                            break;
                        }
                    }

                    if (!occupied)
                    {
                        return candidate;
                    }
                }
            }

            return new Vector2F(40f + (Nodes.Count * 24f), 40f + (Nodes.Count * 18f));
        }

        /// <summary>
        ///     Validates node identifiers, pin types, wire endpoints and acyclicity.
        /// </summary>
        public bool Validate(out string error)
        {
            error = string.Empty;
            HashSet<int> ids = new HashSet<int>();
            for (int i = 0; i < Nodes.Count; i++)
            {
                SceneGraphNode node = Nodes[i];
                if (node == null)
                {
                    error = "The graph contains a null node.";
                    return false;
                }

                if (node.Id <= 0 || !ids.Add(node.Id))
                {
                    error = "Node identifiers must be positive and unique.";
                    return false;
                }
            }

            HashSet<int> linkIds = new HashSet<int>();
            for (int i = 0; i < Links.Count; i++)
            {
                SceneGraphLink link = Links[i];
                if (link == null)
                {
                    error = "The graph contains a null link.";
                    return false;
                }

                if (link.Id <= 0 || !linkIds.Add(link.Id))
                {
                    error = "Link identifiers must be positive and unique.";
                    return false;
                }

                SceneGraphNode from = FindNode(link.FromNodeId);
                SceneGraphNode to = FindNode(link.ToNodeId);
                if (from == null || to == null)
                {
                    error = "A link references a missing node.";
                    return false;
                }

                if (!SceneNodePins.IsValidOutput(from.Kind, link.FromPin) ||
                    !SceneNodePins.IsValidInput(to.Kind, link.ToPin))
                {
                    error = "A link references an invalid pin.";
                    return false;
                }
            }

            for (int i = 0; i < Nodes.Count; i++)
            {
                SceneGraphNode node = Nodes[i];
                for (int l = 0; l < Links.Count; l++)
                {
                    SceneGraphLink link = Links[l];
                    if (link != null && link.FromNodeId == node.Id &&
                        (link.ToNodeId == node.Id || WouldCreateCycle(node.Id, link.ToNodeId)))
                    {
                        error = "The graph contains an execution cycle.";
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>Creates a small demonstration graph with Event Start connected to Play Audio.</summary>
        public static SceneNodeGraph CreateStarterGraph()
        {
            SceneNodeGraph graph = new SceneNodeGraph {Name = "Node Script"};
            SceneGraphNode start = graph.AddNode(SceneNodeKind.EventStart, new Vector2F(40f, 60f));
            SceneGraphNode action = graph.AddNode(SceneNodeKind.Action, new Vector2F(320f, 60f));
            action.ActionKind = SceneActionKind.PlayAudio;
            action.TargetObjectId = 0;
            action.ClipId = 0;
            graph.Connect(start.Id, SceneNodePins.ExecOutput, action.Id, SceneNodePins.ExecInput);
            return graph;
        }

        /// <summary>
        /// Applies the node defaults using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        private static void ApplyNodeDefaults(SceneGraphNode node)
        {
            switch (node.Kind)
            {
                case SceneNodeKind.EventInput:
                    node.InputEvent = SceneNodeInputEvent.Action;
                    break;
                case SceneNodeKind.Action:
                    node.ActionKind = SceneActionKind.PlayAudio;
                    node.BoolValue = true;
                    break;
                case SceneNodeKind.Branch:
                    node.Condition = SceneNodeConditionKind.InputAction;
                    break;
                case SceneNodeKind.Delay:
                    node.DelaySeconds = 1f;
                    break;
                case SceneNodeKind.Log:
                    node.Message = "Node Script";
                    break;
            }
        }

        /// <summary>
        /// Woulds the create cycle using the specified from node id
        /// </summary>
        /// <param name="fromNodeId">The from node id</param>
        /// <param name="toNodeId">The to node id</param>
        /// <returns>The bool</returns>
        private bool WouldCreateCycle(int fromNodeId, int toNodeId)
        {
            Stack<int> stack = new Stack<int>();
            HashSet<int> visited = new HashSet<int>();
            stack.Push(toNodeId);
            while (stack.Count > 0)
            {
                int current = stack.Pop();
                if (current == fromNodeId)
                {
                    return true;
                }

                if (!visited.Add(current))
                {
                    continue;
                }

                for (int i = 0; i < Links.Count; i++)
                {
                    SceneGraphLink link = Links[i];
                    if (link != null && link.FromNodeId == current)
                    {
                        stack.Push(link.ToNodeId);
                    }
                }
            }

            return false;
        }
    }
}
