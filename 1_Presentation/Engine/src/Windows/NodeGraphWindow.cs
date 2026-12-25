using System;
using System.Collections.Generic;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Extras.Node;
using Alis.Extension.Graphic.Ui.Fonts;

namespace Alis.App.Engine.Windows
{
    /// <summary>
    ///     Visual scripting tool window: an Unreal-Blueprints-style node graph editor for
    ///     <see cref="SceneNodeGraph" /> attached to the selected scene object.
    /// </summary>
    public class NodeGraphWindow : IWindow, IDisposable
    {
        /// <summary>
        ///     The node graph window title.
        /// </summary>
        public static readonly string WindowName = $"{FontAwesome5.ProjectDiagram} Node Graph";

        /// <summary>
        ///     Window flags.
        /// </summary>
        internal readonly ImGuiWindowFlags flags = ImGuiWindowFlags.NoCollapse;

        private static readonly string[] InputEventNames = {"Action", "Jump", "Fire"};
        private static readonly string[] ConditionNames =
        {
            "Input Action", "Input Jump", "Input Fire", "Target Active", "Always True", "Always False"
        };

        private readonly UiTextBuffer _graphNameBuffer = new UiTextBuffer(128);
        private readonly UiTextBuffer _nodeTitleBuffer = new UiTextBuffer(128);
        private readonly UiTextBuffer _nodeMessageBuffer = new UiTextBuffer(256);
        private readonly HashSet<int> _placedNodes = new HashSet<int>();
        private string _syncedGraphName;
        private string _syncedNodeTitle;
        private string _syncedNodeMessage;
        private int _syncedNodeId = -1;
        private int _boundOwnerId = -1;
        private SceneNodeGraph _boundGraph;
        private int _selectedNodeId;
        private int _selectedLinkId;
        private int _pendingSelectNodeId;
        private string _feedback = string.Empty;
        private bool _disposed;

        /// <summary>
        ///     Initializes a new instance of the <see cref="NodeGraphWindow" /> class.
        /// </summary>
        public NodeGraphWindow(SpaceWork spaceWork)
        {
            SpaceWork = spaceWork;
        }

        /// <summary>Gets the owning space work.</summary>
        public SpaceWork SpaceWork { get; }

        /// <summary>Gets the selected node identifier, or zero when none is selected.</summary>
        public int SelectedNodeId => _selectedNodeId;

        /// <summary>Gets the selected link identifier, or zero when none is selected.</summary>
        public int SelectedLinkId => _selectedLinkId;

        /// <summary>Gets the last editor feedback message shown by the window.</summary>
        public string Feedback => _feedback;

        /// <summary>Initializes this instance.</summary>
        public void Initialize()
        {
        }

        /// <summary>Starts this instance.</summary>
        public void Start()
        {
        }

        /// <summary>Renders the node graph editor window.</summary>
        public void Render()
        {
            bool open = ImGui.Begin(WindowName, flags);
            if (open)
            {
                RenderContent();
            }

            ImGui.End();
        }

        /// <summary>Releases the native text buffers.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _graphNameBuffer.Dispose();
            _nodeTitleBuffer.Dispose();
            _nodeMessageBuffer.Dispose();
        }

        private void RenderContent()
        {
            EditorState editor = SpaceWork?.Editor;
            if (editor == null)
            {
                ImGui.TextDisabled("No editor state available.");
                return;
            }

            SceneObject owner = editor.GetSelectedObject();
            Bind(owner, owner?.NodeGraph);
            if (owner == null)
            {
                ImGui.TextDisabled("Select an object in Scene or Hierarchy to edit its node script.");
                return;
            }

            RenderToolbar(editor, owner);
            SceneNodeGraph graph = owner.NodeGraph;
            Bind(owner, graph);

            Vector2F available = ImGui.GetContentRegionAvail();
            float contentHeight = MathF.Max(160f, available.Y);
            float inspectorWidth = Math.Clamp(available.X * 0.29f, 180f, 330f);
            float canvasWidth = MathF.Max(80f, available.X - inspectorWidth - 8f);

            if (ImGui.BeginChild("##NodeGraphCanvas", new Vector2F(canvasWidth, contentHeight), true))
            {
                RenderCanvas(editor, owner, graph);
            }

            ImGui.EndChild();
            ImGui.SameLine();
            if (ImGui.BeginChild("##NodeGraphInspector", new Vector2F(0f, contentHeight), true))
            {
                bool editingEnabled = !editor.IsPlaying;
                RenderInspectorHeader(editor, owner, graph);
                ImGui.BeginDisabled(!editingEnabled);
                RenderInspectorBody(editor, owner, graph);
                ImGui.EndDisabled();
            }

            ImGui.EndChild();
        }

        private void Bind(SceneObject owner, SceneNodeGraph graph)
        {
            int ownerId = owner?.Id ?? 0;
            if (_boundOwnerId == ownerId && ReferenceEquals(_boundGraph, graph))
            {
                return;
            }

            _boundOwnerId = ownerId;
            _boundGraph = graph;
            _placedNodes.Clear();
            _selectedNodeId = 0;
            _selectedLinkId = 0;
            _pendingSelectNodeId = 0;
            _syncedNodeId = -1;
            _syncedGraphName = null;
            _syncedNodeTitle = null;
            _syncedNodeMessage = null;
            _feedback = string.Empty;
        }

        private void RenderToolbar(EditorState editor, SceneObject owner)
        {
            SceneNodeGraph graph = owner.NodeGraph;
            ImGui.TextUnformatted($"Object: {owner.Name} (#{owner.Id})");
            ImGui.SameLine();
            if (graph == null)
            {
                ImGui.TextDisabled("· no node script");
            }
            else
            {
                ImGui.TextDisabled($"· {graph.Nodes.Count} nodes / {graph.Links.Count} links");
            }

            bool editingEnabled = !editor.IsPlaying;
            if (graph == null)
            {
                ImGui.BeginDisabled(!editingEnabled);
                if (ImGui.Button("Create Node Graph"))
                {
                    SceneNodeGraph created = editor.EnsureNodeGraph(owner);
                    if (created != null)
                    {
                        Bind(owner, created);
                        _selectedNodeId = created.Nodes.Count > 0 ? created.Nodes[0].Id : 0;
                        _pendingSelectNodeId = _selectedNodeId;
                        _feedback = "Created a starter node graph.";
                    }
                }

                ImGui.EndDisabled();
                DrawTooltip("Creates a graph with Event Start connected to a Play Audio action, ready to run in Play mode.");
                return;
            }

            ImGui.BeginDisabled(!editingEnabled);
            if (ImGui.Button("Delete Graph"))
            {
                if (editor.DeleteNodeGraph(owner))
                {
                    Bind(owner, null);
                    _feedback = $"Removed node graph from {owner.Name}.";
                }
            }

            ImGui.EndDisabled();
            DrawTooltip("Removes the node script attached to this object.");

            ImGui.SameLine();
            ImGui.BeginDisabled(!editingEnabled);
            bool enabled = graph.Enabled;
            if (ImGui.Checkbox("Enabled", ref enabled))
            {
                editor.BeforeChange();
                graph.Enabled = enabled;
            }

            ImGui.EndDisabled();
            DrawTooltip("Disabled graphs stay attached but do not execute in Play mode.");

            ImGui.SameLine();
            ImGui.TextDisabled("|");
            ImGui.SameLine();

            ImGui.BeginDisabled(!editingEnabled);
            AddNodeButton(editor, owner, "Start", SceneNodeKind.EventStart, "Runs once when Play starts.");
            AddNodeButton(editor, owner, "Tick", SceneNodeKind.EventTick, "Runs every simulation frame.");
            AddNodeButton(editor, owner, "Input", SceneNodeKind.EventInput, "Runs when Action, Jump or Fire is pressed.");
            AddNodeButton(editor, owner, "Trigger", SceneNodeKind.EventTrigger, "Runs when a physics trigger of this object is entered.");
            AddNodeButton(editor, owner, "Action", SceneNodeKind.Action, "Plays audio/animation, changes velocity, toggles active or destroys a target.");
            AddNodeButton(editor, owner, "Branch", SceneNodeKind.Branch, "Routes execution through True or False.");
            AddNodeButton(editor, owner, "Delay", SceneNodeKind.Delay, "Waits and then continues from Then.");
            AddNodeButton(editor, owner, "Log", SceneNodeKind.Log, "Writes a message to Console and Logger.");
            ImGui.EndDisabled();

            ImGui.SameLine();
            if (ImGui.Button("Arrange"))
            {
                ArrangeNodes(editor, graph);
            }

            DrawTooltip("Places all nodes on a tidy grid.");

            if (editor.IsPlaying && editor.Runtime != null)
            {
                SceneNodeScriptSystem scripts = editor.Runtime.Scripts;
                ImGui.TextDisabled($"Play mode: {scripts.ActiveGraphCount} active graphs · {scripts.LastExecutedNodes} nodes/frame · {scripts.LastEventFirings} events · {scripts.LastTimersCompleted} timers");
            }
            else
            {
                ImGui.TextDisabled("Drag from an output pin (right) to an input pin (left) of another node. Select a node to edit it in the inspector.");
            }

            if (!string.IsNullOrEmpty(_feedback))
            {
                bool error = _feedback.StartsWith("Connection rejected", StringComparison.OrdinalIgnoreCase) ||
                             _feedback.StartsWith("No node graph", StringComparison.OrdinalIgnoreCase) ||
                             _feedback.StartsWith("Stop play", StringComparison.OrdinalIgnoreCase);
                if (error)
                {
                    ImGui.PushStyleColor(ImGuiCol.Text, new Vector4F(0.96f, 0.52f, 0.42f, 1f));
                    ImGui.TextWrapped(_feedback);
                    ImGui.PopStyleColor();
                }
                else
                {
                    ImGui.TextDisabled(_feedback);
                }
            }

            ImGui.Separator();
        }

        private void AddNodeButton(EditorState editor, SceneObject owner, string label, SceneNodeKind kind, string tooltip)
        {
            if (ImGui.Button($"+ {label}"))
            {
                SceneGraphNode node = editor.AddGraphNode(owner, kind);
                if (node != null)
                {
                    _selectedNodeId = node.Id;
                    _selectedLinkId = 0;
                    _pendingSelectNodeId = node.Id;
                    _feedback = $"Added {label} node #{node.Id}.";
                }
            }

            DrawTooltip(tooltip);
            ImGui.SameLine();
        }

        private void ArrangeNodes(EditorState editor, SceneNodeGraph graph)
        {
            if (editor.IsPlaying || graph == null)
            {
                return;
            }

            if (graph.Nodes.Count == 0)
            {
                _feedback = "No nodes to arrange.";
                return;
            }

            editor.BeforeChange();
            for (int i = 0; i < graph.Nodes.Count; i++)
            {
                SceneGraphNode node = graph.Nodes[i];
                if (node == null)
                {
                    continue;
                }

                node.Position = new Vector2F(20f + ((i % 3) * 280f), 30f + ((i / 3) * 140f));
            }

            _placedNodes.Clear();
            _feedback = "Arranged nodes.";
        }

        private void RenderCanvas(EditorState editor, SceneObject owner, SceneNodeGraph graph)
        {
            if (graph == null)
            {
                ImGui.TextWrapped("No node graph attached to this object. Use 'Create Node Graph' in the toolbar to start visual scripting.");
                return;
            }

            bool editingEnabled = !editor.IsPlaying;
            if (!editingEnabled)
            {
                ImGui.TextDisabled("Play mode: execution is live and the graph is read-only.");
                ImGui.Separator();
            }

            ImNodes.PushStyleVar(ImNodesStyleVar.NodeCornerRounding, 6f);
            ImNodes.PushStyleVar(ImNodesStyleVar.LinkThickness, 2.5f);
            ImNodes.PushStyleVar(ImNodesStyleVar.PinCircleRadius, 4f);
            ImNodes.PushColorStyle(ImNodesCol.GridBackground, ImGui.GetColorU32(new Vector4F(0.075f, 0.085f, 0.105f, 1f)));
            ImNodes.PushColorStyle(ImNodesCol.GridLine, ImGui.GetColorU32(new Vector4F(0.14f, 0.16f, 0.20f, 0.75f)));
            ImNodes.PushColorStyle(ImNodesCol.GridLinePrimary, ImGui.GetColorU32(new Vector4F(0.20f, 0.24f, 0.31f, 0.85f)));
            ImNodes.PushColorStyle(ImNodesCol.Link, ImGui.GetColorU32(new Vector4F(0.74f, 0.78f, 0.86f, 1f)));
            ImNodes.PushColorStyle(ImNodesCol.LinkHovered, ImGui.GetColorU32(new Vector4F(0.98f, 0.76f, 0.32f, 1f)));
            ImNodes.PushColorStyle(ImNodesCol.LinkSelected, ImGui.GetColorU32(new Vector4F(0.32f, 0.72f, 1f, 1f)));
            ImNodes.PushColorStyle(ImNodesCol.Pin, ImGui.GetColorU32(new Vector4F(0.76f, 0.80f, 0.88f, 1f)));
            ImNodes.PushColorStyle(ImNodesCol.PinHovered, ImGui.GetColorU32(new Vector4F(1f, 0.82f, 0.36f, 1f)));

            ImNodes.BeginNodeEditor();

            for (int i = 0; i < graph.Nodes.Count; i++)
            {
                SceneGraphNode node = graph.Nodes[i];
                if (node == null)
                {
                    continue;
                }

                if (!_placedNodes.Contains(node.Id))
                {
                    ImNodes.SetNodeEditorSpacePos(node.Id, node.Position);
                    _placedNodes.Add(node.Id);
                }

                RenderNode(editor, node);
            }

            for (int i = 0; i < graph.Links.Count; i++)
            {
                SceneGraphLink link = graph.Links[i];
                if (link == null || graph.FindNode(link.FromNodeId) == null || graph.FindNode(link.ToNodeId) == null)
                {
                    continue;
                }

                ImNodes.Link(link.Id,
                    SceneNodePins.AttributeId(link.FromNodeId, link.FromPin),
                    SceneNodePins.AttributeId(link.ToNodeId, link.ToPin));
            }

            bool canvasHovered = ImNodes.IsEditorHovered();
            ImNodes.EndNodeEditor();

            ProcessCanvasEvents(editor, owner, graph, editingEnabled, canvasHovered);

            if (editingEnabled)
            {
                for (int i = 0; i < graph.Nodes.Count; i++)
                {
                    SceneGraphNode node = graph.Nodes[i];
                    if (node == null)
                    {
                        continue;
                    }

                    node.Position = ImNodes.GetNodeEditorSpacePos(node.Id);
                }
            }

            ImNodes.PopColorStyle();
            ImNodes.PopColorStyle();
            ImNodes.PopColorStyle();
            ImNodes.PopColorStyle();
            ImNodes.PopColorStyle();
            ImNodes.PopColorStyle();
            ImNodes.PopColorStyle();
            ImNodes.PopColorStyle();
            ImNodes.PopStyleVar(3);
        }

        private void RenderNode(EditorState editor, SceneGraphNode node)
        {
            bool enabled = node.Enabled;
            Vector4F background;
            Vector4F title;
            Vector4F outline;
            ResolveNodeColors(node.Kind, out background, out title, out outline);
            if (!enabled)
            {
                background = Mute(background, 0.45f);
                title = Mute(title, 0.45f);
                outline = Mute(outline, 0.45f);
            }

            uint backgroundHovered = ImGui.GetColorU32(Lighten(background, 0.07f));
            uint backgroundSelected = ImGui.GetColorU32(Lighten(background, 0.13f));
            uint titleHovered = ImGui.GetColorU32(Lighten(title, 0.08f));
            uint titleSelected = ImGui.GetColorU32(Lighten(title, 0.14f));

            ImNodes.PushColorStyle(ImNodesCol.NodeBackground, ImGui.GetColorU32(background));
            ImNodes.PushColorStyle(ImNodesCol.NodeBackgroundHovered, backgroundHovered);
            ImNodes.PushColorStyle(ImNodesCol.NodeBackgroundSelected, backgroundSelected);
            ImNodes.PushColorStyle(ImNodesCol.TitleBar, ImGui.GetColorU32(title));
            ImNodes.PushColorStyle(ImNodesCol.TitleBarHovered, titleHovered);
            ImNodes.PushColorStyle(ImNodesCol.TitleBarSelected, titleSelected);
            ImNodes.PushColorStyle(ImNodesCol.NodeOutline, ImGui.GetColorU32(outline));

            string nodeTitle = enabled ? node.GetDisplayTitle() : node.GetDisplayTitle() + " (off)";
            string summary = DescribeNode(editor, node);
            float nodeWidth = MathF.Max(150f, EditorUi.MeasureText(nodeTitle).X + 48f);
            if (!string.IsNullOrEmpty(summary))
            {
                nodeWidth = MathF.Max(nodeWidth, EditorUi.MeasureText(summary).X + 48f);
            }

            nodeWidth = Math.Min(nodeWidth, 280f);

            ImNodes.BeginNode(node.Id);

            ImNodes.BeginNodeTitleBar();
            ImGui.TextUnformatted(nodeTitle);
            ImNodes.EndNodeTitleBar();
            ImGui.Dummy(new Vector2F(nodeWidth, 1f));

            if (SceneNodePins.HasExecInput(node.Kind))
            {
                ImNodes.BeginInputAttribute(SceneNodePins.AttributeId(node.Id, SceneNodePins.ExecInput));
                ImGui.TextUnformatted("Exec");
                ImNodes.EndInputAttribute();
            }

            if (node.Kind == SceneNodeKind.Branch)
            {
                for (int pin = 0; pin < SceneNodePins.GetOutputPinCount(node.Kind); pin++)
                {
                    ImNodes.BeginOutputAttribute(SceneNodePins.AttributeId(node.Id, pin));
                    ImGui.TextUnformatted(pin == SceneNodePins.ExecOutput ? "True" : "False");
                    ImNodes.EndOutputAttribute();
                }
            }
            else
            {
                ImNodes.BeginOutputAttribute(SceneNodePins.AttributeId(node.Id, SceneNodePins.ExecOutput));
                ImGui.TextUnformatted("Then");
                ImNodes.EndOutputAttribute();
            }

            if (!string.IsNullOrEmpty(summary))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4F(0.80f, 0.84f, 0.90f, enabled ? 1f : 0.55f));
                ImGui.TextUnformatted(summary);
                ImGui.PopStyleColor();
            }

            ImNodes.EndNode();

            ImNodes.PopColorStyle();
            ImNodes.PopColorStyle();
            ImNodes.PopColorStyle();
            ImNodes.PopColorStyle();
            ImNodes.PopColorStyle();
            ImNodes.PopColorStyle();
            ImNodes.PopColorStyle();
        }

        private void ProcessCanvasEvents(EditorState editor, SceneObject owner, SceneNodeGraph graph, bool editingEnabled,
            bool canvasHovered)
        {
            int selectedNode = 0;
            for (int i = 0; i < graph.Nodes.Count; i++)
            {
                SceneGraphNode node = graph.Nodes[i];
                if (node != null && ImNodes.IsNodeSelected(node.Id))
                {
                    selectedNode = node.Id;
                }
            }

            _selectedNodeId = selectedNode;

            int selectedLink = 0;
            for (int i = 0; i < graph.Links.Count; i++)
            {
                SceneGraphLink link = graph.Links[i];
                if (link != null && ImNodes.IsLinkSelected(link.Id))
                {
                    selectedLink = link.Id;
                    break;
                }
            }

            _selectedLinkId = selectedLink;

            if (editingEnabled && _pendingSelectNodeId != 0)
            {
                ImNodes.ClearNodeSelection();
                ImNodes.SelectNode(_pendingSelectNodeId);
                _selectedNodeId = _pendingSelectNodeId;
                _pendingSelectNodeId = 0;
            }

            if (!editingEnabled)
            {
                return;
            }

            int startAttribute = 0;
            int endAttribute = 0;
            if (ImNodes.IsLinkCreated(ref startAttribute, ref endAttribute))
            {
                ConnectFromAttributes(editor, owner, graph, startAttribute, endAttribute);
            }

            int destroyedLinkId = 0;
            if (ImNodes.IsLinkDestroyed(ref destroyedLinkId) && destroyedLinkId != 0)
            {
                if (editor.RemoveGraphLink(owner, destroyedLinkId))
                {
                    if (_selectedLinkId == destroyedLinkId)
                    {
                        _selectedLinkId = 0;
                    }

                    _feedback = $"Removed link #{destroyedLinkId}.";
                }
            }

            if (canvasHovered && !ImGui.IsAnyItemActive() && ImGui.IsKeyPressed(ImGuiKey.Delete))
            {
                if (_selectedNodeId != 0 && editor.RemoveGraphNode(owner, _selectedNodeId))
                {
                    _feedback = $"Removed node #{_selectedNodeId}.";
                    _selectedNodeId = 0;
                }
                else if (_selectedLinkId != 0 && editor.RemoveGraphLink(owner, _selectedLinkId))
                {
                    _feedback = $"Removed link #{_selectedLinkId}.";
                    _selectedLinkId = 0;
                }
            }
        }

        private void ConnectFromAttributes(EditorState editor, SceneObject owner, SceneNodeGraph graph, int attributeA,
            int attributeB)
        {
            if (!SceneNodePins.TryDecodeAttribute(attributeA, out int nodeA, out int pinA) ||
                !SceneNodePins.TryDecodeAttribute(attributeB, out int nodeB, out int pinB))
            {
                _feedback = "Connection rejected: invalid pin.";
                return;
            }

            SceneGraphNode first = graph.FindNode(nodeA);
            SceneGraphNode second = graph.FindNode(nodeB);
            if (first == null || second == null)
            {
                _feedback = "Connection rejected: node not found.";
                return;
            }

            int fromNode;
            int fromPin;
            int toNode;
            int toPin;
            if (SceneNodePins.IsValidOutput(first.Kind, pinA) && SceneNodePins.IsValidInput(second.Kind, pinB))
            {
                fromNode = first.Id;
                fromPin = pinA;
                toNode = second.Id;
                toPin = pinB;
            }
            else if (SceneNodePins.IsValidOutput(second.Kind, pinB) && SceneNodePins.IsValidInput(first.Kind, pinA))
            {
                fromNode = second.Id;
                fromPin = pinB;
                toNode = first.Id;
                toPin = pinA;
            }
            else
            {
                _feedback = "Connection rejected: connect an execution output to an execution input of another node.";
                return;
            }

            SceneGraphLink link = editor.ConnectGraphNodes(owner, fromNode, fromPin, toNode, toPin, out string error);
            if (link != null)
            {
                _feedback = $"Wired node #{fromNode}:{fromPin} -> node #{toNode}:{toPin}.";
            }
            else
            {
                _feedback = "Connection rejected: " + error;
            }
        }

        private void RenderInspectorHeader(EditorState editor, SceneObject owner, SceneNodeGraph graph)
        {
            ImGui.TextUnformatted($"Inspector · {owner.Name}");
            if (graph == null)
            {
                ImGui.Separator();
                return;
            }

            if (!string.Equals(_syncedGraphName, graph.Name, StringComparison.Ordinal))
            {
                _graphNameBuffer.Write(graph.Name ?? string.Empty);
                _syncedGraphName = graph.Name ?? string.Empty;
            }

            ImGui.BeginDisabled(editor.IsPlaying);
            ImGui.SetNextItemWidth(-1f);
            bool nameChanged = _graphNameBuffer.InputText("##GraphName", 128);
            if (ImGui.IsItemActivated())
            {
                editor.BeforeChange();
            }

            if (nameChanged)
            {
                graph.Name = _graphNameBuffer.Text;
                _syncedGraphName = graph.Name;
            }

            ImGui.EndDisabled();

            ImGui.TextDisabled($"Graph · {graph.Nodes.Count} nodes · {graph.Links.Count} links");
            ImGui.Separator();
        }

        private void RenderInspectorBody(EditorState editor, SceneObject owner, SceneNodeGraph graph)
        {
            if (graph == null)
            {
                ImGui.TextWrapped("No script graph on this object yet.");
                return;
            }

            SceneGraphNode node = _selectedNodeId != 0 ? graph.FindNode(_selectedNodeId) : null;
            if (node != null)
            {
                RenderNodeInspector(editor, owner, graph, node);
                return;
            }

            SceneGraphLink link = _selectedLinkId != 0 ? graph.FindLink(_selectedLinkId) : null;
            if (link != null)
            {
                RenderLinkInspector(editor, owner, graph, link);
                return;
            }

            ImGui.TextWrapped("Select a node or a link in the canvas to inspect its properties.");
            ImGui.Spacing();
            ImGui.TextDisabled("Quick tips");
            ImGui.TextWrapped("• Wire Then/True/False outputs to Exec inputs.");
            ImGui.TextWrapped("• Branch evaluates input or target-active conditions.");
            ImGui.TextWrapped("• Delay resumes the chain after the configured seconds.");
            ImGui.TextWrapped("• Target -1 means the object that triggered this event.");
            ImGui.TextWrapped("• Press Delete over the canvas to remove a selected node or link.");
            ImGui.Spacing();
            ImGui.Text($"Nodes: {graph.Nodes.Count}");
            ImGui.Text($"Links: {graph.Links.Count}");
            ImGui.Text($"Next node id: {graph.NextNodeId}");
            ImGui.Text($"Next link id: {graph.NextLinkId}");
        }

        private void RenderNodeInspector(EditorState editor, SceneObject owner, SceneNodeGraph graph, SceneGraphNode node)
        {
            if (_syncedNodeId != node.Id || !string.Equals(_syncedNodeTitle, node.Title, StringComparison.Ordinal))
            {
                _nodeTitleBuffer.Write(node.Title ?? string.Empty);
                _syncedNodeId = node.Id;
                _syncedNodeTitle = node.Title ?? string.Empty;
            }

            if (!string.Equals(_syncedNodeMessage, node.Message, StringComparison.Ordinal))
            {
                _nodeMessageBuffer.Write(node.Message ?? string.Empty);
                _syncedNodeMessage = node.Message ?? string.Empty;
            }

            ImGui.TextDisabled($"Node #{node.Id} · {node.Kind}");
            ImGui.TextUnformatted("Title override");
            ImGui.SetNextItemWidth(-1f);
            bool titleChanged = _nodeTitleBuffer.InputText("##NodeTitle", 128);
            if (ImGui.IsItemActivated())
            {
                editor.BeforeChange();
            }

            if (titleChanged)
            {
                node.Title = _nodeTitleBuffer.Text;
                _syncedNodeTitle = node.Title;
            }

            bool enabled = node.Enabled;
            if (ImGui.Checkbox("Enabled", ref enabled))
            {
                editor.BeforeChange();
                node.Enabled = enabled;
            }

            ImGui.Separator();
            RenderNodePayload(editor, owner, node);
            ImGui.Separator();

            if (ImGui.Button("Delete Node"))
            {
                if (editor.RemoveGraphNode(owner, node.Id))
                {
                    _feedback = $"Removed node #{node.Id}.";
                    _selectedNodeId = 0;
                    _syncedNodeId = -1;
                }
            }

            DrawTooltip("Deletes the node and all wires attached to it.");
        }

        private void RenderNodePayload(EditorState editor, SceneObject owner, SceneGraphNode node)
        {
            switch (node.Kind)
            {
                case SceneNodeKind.EventStart:
                    ImGui.TextWrapped("Runs once when Play starts. Wire 'Then' to the first action.");
                    break;
                case SceneNodeKind.EventTick:
                    ImGui.TextWrapped("Runs every simulation frame. Wire 'Then' to continuous logic.");
                    break;
                case SceneNodeKind.EventInput:
                    int inputIndex = Math.Clamp((int) node.InputEvent, 0, InputEventNames.Length - 1);
                    ImGui.SetNextItemWidth(160f);
                    if (ImGui.BeginCombo("Input Event", InputEventNames[inputIndex]))
                    {
                        for (int i = 0; i < InputEventNames.Length; i++)
                        {
                            if (ImGui.Selectable(InputEventNames[i], i == inputIndex))
                            {
                                editor.BeforeChange();
                                node.InputEvent = (SceneNodeInputEvent) i;
                            }
                        }

                        ImGui.EndCombo();
                    }

                    ImGui.TextWrapped("Fires on the press edge of the selected gameplay input.");
                    break;
                case SceneNodeKind.EventTrigger:
                    ImGui.TextWrapped("Fires when a physics body enters this object's trigger volume.");
                    ImGui.TextWrapped("Inside downstream nodes, target -1 refers to the other body.");
                    break;
                case SceneNodeKind.Action:
                    RenderActionPayload(editor, node);
                    break;
                case SceneNodeKind.Branch:
                    int conditionIndex = Math.Clamp((int) node.Condition, 0, ConditionNames.Length - 1);
                    ImGui.SetNextItemWidth(160f);
                    if (ImGui.BeginCombo("Condition", ConditionNames[conditionIndex]))
                    {
                        for (int i = 0; i < ConditionNames.Length; i++)
                        {
                            if (ImGui.Selectable(ConditionNames[i], i == conditionIndex))
                            {
                                editor.BeforeChange();
                                node.Condition = (SceneNodeConditionKind) i;
                            }
                        }

                        ImGui.EndCombo();
                    }

                    if (node.Condition == SceneNodeConditionKind.TargetActive)
                    {
                        RenderTargetCombo(editor, node);
                    }

                    ImGui.TextWrapped("True continues through the top pin, False through the bottom pin.");
                    break;
                case SceneNodeKind.Delay:
                    float delay = node.DelaySeconds;
                    if (DragFloat(editor, "Delay (seconds)", ref delay, 0.05f, 0.01f, 60f))
                    {
                        node.DelaySeconds = delay;
                    }

                    ImGui.TextWrapped("Execution pauses here and resumes from 'Then' after the delay.");
                    break;
                case SceneNodeKind.Log:
                    ImGui.SetNextItemWidth(-1f);
                    bool messageChanged = _nodeMessageBuffer.InputText("##NodeMessage", 256);
                    if (ImGui.IsItemActivated())
                    {
                        editor.BeforeChange();
                    }

                    if (messageChanged)
                    {
                        node.Message = _nodeMessageBuffer.Text;
                        _syncedNodeMessage = node.Message;
                    }

                    ImGui.TextWrapped("Writes the message to Logger and Console while in Play mode.");
                    break;
            }
        }

        private void RenderActionPayload(EditorState editor, SceneGraphNode node)
        {
            int actionIndex = Math.Clamp((int) node.ActionKind, 0, 5);
            string[] actionNames =
            {
                "Play Audio", "Play Animation", "Set Velocity", "Apply Impulse", "Set Active", "Destroy"
            };
            ImGui.SetNextItemWidth(160f);
            if (ImGui.BeginCombo("Action", actionNames[actionIndex]))
            {
                for (int i = 0; i < actionNames.Length; i++)
                {
                    if (ImGui.Selectable(actionNames[i], i == actionIndex))
                    {
                        editor.BeforeChange();
                        node.ActionKind = (SceneActionKind) i;
                    }
                }

                ImGui.EndCombo();
            }

            RenderTargetCombo(editor, node);

            switch (node.ActionKind)
            {
                case SceneActionKind.PlayAudio:
                    RenderAudioClipCombo(editor, node);
                    ImGui.TextWrapped("Clip 'Assigned' uses the object's audio clip. Target coordinates spatial playback.");
                    break;
                case SceneActionKind.PlayAnimation:
                    RenderAnimationClipCombo(editor, node);
                    ImGui.TextWrapped("Clip 'Assigned' restarts the object's assigned animation.");
                    break;
                case SceneActionKind.SetVelocity:
                    Vector2F velocity = node.Value;
                    if (DragFloat2(editor, "Velocity", ref velocity, 1f, -100000f, 100000f))
                    {
                        node.Value = velocity;
                    }

                    ImGui.TextWrapped("Sets linear velocity in pixels per second.");
                    break;
                case SceneActionKind.ApplyImpulse:
                    Vector2F impulse = node.Value;
                    if (DragFloat2(editor, "Impulse", ref impulse, 1f, -100000f, 100000f))
                    {
                        node.Value = impulse;
                    }

                    ImGui.TextWrapped("Applies an instant physics impulse to a dynamic body.");
                    break;
                case SceneActionKind.SetActive:
                    bool active = node.BoolValue;
                    if (ImGui.Checkbox("Active", ref active))
                    {
                        editor.BeforeChange();
                        node.BoolValue = active;
                    }

                    ImGui.TextWrapped("Enables or disables the target object and its physics body.");
                    break;
                case SceneActionKind.Destroy:
                    ImGui.TextWrapped("Marks the target inactive and hidden and disables its physics body.");
                    break;
            }
        }

        private static void RenderTargetCombo(EditorState editor, SceneGraphNode node)
        {
            string preview = DescribeTarget(editor, node.TargetObjectId);
            if (!ImGui.BeginCombo("Target", preview))
            {
                return;
            }

            if (ImGui.Selectable("This Object (0)", node.TargetObjectId == 0))
            {
                editor.BeforeChange();
                node.TargetObjectId = 0;
            }

            if (ImGui.Selectable("Triggering Object (-1)", node.TargetObjectId == -1))
            {
                editor.BeforeChange();
                node.TargetObjectId = -1;
            }

            for (int i = 0; i < editor.Scene.Objects.Count; i++)
            {
                SceneObject candidate = editor.Scene.Objects[i];
                if (candidate == null)
                {
                    continue;
                }

                if (ImGui.Selectable($"{candidate.Name} (#{candidate.Id})##target{candidate.Id}", node.TargetObjectId == candidate.Id))
                {
                    editor.BeforeChange();
                    node.TargetObjectId = candidate.Id;
                }
            }

            ImGui.EndCombo();
        }

        private static void RenderAudioClipCombo(EditorState editor, SceneGraphNode node)
        {
            string preview = "Object's Assigned Clip";
            if (node.ClipId != 0)
            {
                SceneAudioClip clip = editor.Scene.FindAudioClip(node.ClipId);
                preview = clip != null ? clip.Name : $"Missing #{node.ClipId}";
            }

            if (!ImGui.BeginCombo("Audio Clip", preview))
            {
                return;
            }

            if (ImGui.Selectable("Object's Assigned Clip", node.ClipId == 0))
            {
                editor.BeforeChange();
                node.ClipId = 0;
            }

            for (int i = 0; i < editor.Scene.AudioClips.Count; i++)
            {
                SceneAudioClip clip = editor.Scene.AudioClips[i];
                if (clip != null && ImGui.Selectable($"{clip.Name}##nodeAudioClip{clip.Id}", node.ClipId == clip.Id))
                {
                    editor.BeforeChange();
                    node.ClipId = clip.Id;
                }
            }

            ImGui.EndCombo();
        }

        private static void RenderAnimationClipCombo(EditorState editor, SceneGraphNode node)
        {
            string preview = "Object's Assigned Clip";
            if (node.ClipId != 0)
            {
                SceneAnimationClip clip = editor.Scene.FindAnimationClip(node.ClipId);
                preview = clip != null ? clip.Name : $"Missing #{node.ClipId}";
            }

            if (!ImGui.BeginCombo("Animation Clip", preview))
            {
                return;
            }

            if (ImGui.Selectable("Object's Assigned Clip", node.ClipId == 0))
            {
                editor.BeforeChange();
                node.ClipId = 0;
            }

            for (int i = 0; i < editor.Scene.AnimationClips.Count; i++)
            {
                SceneAnimationClip clip = editor.Scene.AnimationClips[i];
                if (clip != null && ImGui.Selectable($"{clip.Name}##nodeAnimationClip{clip.Id}", node.ClipId == clip.Id))
                {
                    editor.BeforeChange();
                    node.ClipId = clip.Id;
                }
            }

            ImGui.EndCombo();
        }

        private void RenderLinkInspector(EditorState editor, SceneObject owner, SceneNodeGraph graph, SceneGraphLink link)
        {
            SceneGraphNode from = graph.FindNode(link.FromNodeId);
            SceneGraphNode to = graph.FindNode(link.ToNodeId);
            ImGui.TextDisabled($"Link #{link.Id}");
            ImGui.TextWrapped($"From: {from?.GetDisplayTitle() ?? "Missing"} (#{link.FromNodeId}) pin {link.FromPin}");
            ImGui.TextWrapped($"To: {to?.GetDisplayTitle() ?? "Missing"} (#{link.ToNodeId}) pin {link.ToPin}");
            ImGui.Separator();
            if (ImGui.Button("Delete Link"))
            {
                if (editor.RemoveGraphLink(owner, link.Id))
                {
                    _feedback = $"Removed link #{link.Id}.";
                    _selectedLinkId = 0;
                }
            }
        }

        private string DescribeNode(EditorState editor, SceneGraphNode node)
        {
            switch (node.Kind)
            {
                case SceneNodeKind.EventInput:
                    return "On " + InputEventNames[Math.Clamp((int) node.InputEvent, 0, InputEventNames.Length - 1)];
                case SceneNodeKind.Action:
                    return EditorUi.Ellipsize(DescribeAction(editor, node), 210f);
                case SceneNodeKind.Branch:
                    string condition = ConditionNames[Math.Clamp((int) node.Condition, 0, ConditionNames.Length - 1)];
                    string branchText = node.Condition == SceneNodeConditionKind.TargetActive
                        ? condition + ": " + DescribeTarget(editor, node.TargetObjectId)
                        : condition;
                    return EditorUi.Ellipsize(branchText, 210f);
                case SceneNodeKind.Delay:
                    return $"Wait {node.DelaySeconds:0.##} s";
                case SceneNodeKind.Log:
                    return EditorUi.Ellipsize(node.Message ?? string.Empty, 200f);
                default:
                    return string.Empty;
            }
        }

        private static string DescribeAction(EditorState editor, SceneGraphNode node)
        {
            string target = DescribeTarget(editor, node.TargetObjectId);
            switch (node.ActionKind)
            {
                case SceneActionKind.PlayAudio:
                    string audio = "Assigned Clip";
                    if (node.ClipId != 0)
                    {
                        SceneAudioClip clip = editor.Scene.FindAudioClip(node.ClipId);
                        audio = clip != null ? clip.Name : $"Missing #{node.ClipId}";
                    }

                    return $"Audio: {audio} -> {target}";
                case SceneActionKind.PlayAnimation:
                    string animation = "Assigned Clip";
                    if (node.ClipId != 0)
                    {
                        SceneAnimationClip clip = editor.Scene.FindAnimationClip(node.ClipId);
                        animation = clip != null ? clip.Name : $"Missing #{node.ClipId}";
                    }

                    return $"Anim: {animation} -> {target}";
                case SceneActionKind.SetVelocity:
                    return $"Velocity ({node.Value.X:0.#}, {node.Value.Y:0.#}) -> {target}";
                case SceneActionKind.ApplyImpulse:
                    return $"Impulse ({node.Value.X:0.#}, {node.Value.Y:0.#}) -> {target}";
                case SceneActionKind.SetActive:
                    return $"Active {(node.BoolValue ? "On" : "Off")} -> {target}";
                default:
                    return $"Destroy -> {target}";
            }
        }

        private static string DescribeTarget(EditorState editor, int targetObjectId)
        {
            if (targetObjectId == 0)
            {
                return "This Object";
            }

            if (targetObjectId < 0)
            {
                return "Triggering Object";
            }

            for (int i = 0; i < editor.Scene.Objects.Count; i++)
            {
                SceneObject candidate = editor.Scene.Objects[i];
                if (candidate != null && candidate.Id == targetObjectId)
                {
                    return $"{candidate.Name} (#{candidate.Id})";
                }
            }

            return $"Missing #{targetObjectId}";
        }

        private static bool DragFloat(EditorState editor, string label, ref float value, float speed, float min, float max)
        {
            bool changed = ImGui.DragFloat(label, ref value, speed, min, max);
            if (ImGui.IsItemActivated())
            {
                editor.BeforeChange();
            }

            return changed;
        }

        private static bool DragFloat2(EditorState editor, string label, ref Vector2F value, float speed, float min, float max)
        {
            bool changed = ImGui.DragFloat2(label, ref value, speed, min, max);
            if (ImGui.IsItemActivated())
            {
                editor.BeforeChange();
            }

            return changed;
        }

        private static void DrawTooltip(string tooltip)
        {
            if (!string.IsNullOrEmpty(tooltip) && ImGui.IsItemHovered())
            {
                ImGui.BeginTooltip();
                ImGui.TextUnformatted(tooltip);
                ImGui.EndTooltip();
            }
        }

        private static void ResolveNodeColors(SceneNodeKind kind, out Vector4F background, out Vector4F title,
            out Vector4F outline)
        {
            switch (kind)
            {
                case SceneNodeKind.EventStart:
                case SceneNodeKind.EventTick:
                case SceneNodeKind.EventInput:
                case SceneNodeKind.EventTrigger:
                    background = new Vector4F(0.27f, 0.12f, 0.16f, 1f);
                    title = new Vector4F(0.58f, 0.19f, 0.25f, 1f);
                    outline = new Vector4F(0.86f, 0.36f, 0.42f, 1f);
                    break;
                case SceneNodeKind.Action:
                    background = new Vector4F(0.10f, 0.18f, 0.30f, 1f);
                    title = new Vector4F(0.14f, 0.36f, 0.61f, 1f);
                    outline = new Vector4F(0.32f, 0.62f, 0.96f, 1f);
                    break;
                case SceneNodeKind.Branch:
                case SceneNodeKind.Delay:
                    background = new Vector4F(0.10f, 0.21f, 0.18f, 1f);
                    title = new Vector4F(0.15f, 0.43f, 0.33f, 1f);
                    outline = new Vector4F(0.36f, 0.82f, 0.61f, 1f);
                    break;
                default:
                    background = new Vector4F(0.16f, 0.17f, 0.22f, 1f);
                    title = new Vector4F(0.28f, 0.31f, 0.40f, 1f);
                    outline = new Vector4F(0.55f, 0.60f, 0.72f, 1f);
                    break;
            }
        }

        private static Vector4F Lighten(Vector4F color, float amount)
        {
            return new Vector4F(
                MathF.Min(1f, color.X + amount),
                MathF.Min(1f, color.Y + amount),
                MathF.Min(1f, color.Z + amount),
                color.W);
        }

        private static Vector4F Mute(Vector4F color, float factor)
        {
            return new Vector4F(color.X * factor, color.Y * factor, color.Z * factor, color.W);
        }
    }
}
