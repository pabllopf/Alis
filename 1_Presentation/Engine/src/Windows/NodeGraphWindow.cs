using System;
using System.Collections.Generic;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Extras.Node;
using Alis.Extension.Graphic.Ui.Fonts;

using Alis.Core.Aspect.Data.Localization;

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
        public static string WindowName => $"{FontAwesome5.ProjectDiagram} {Loc.T("Node Graph")}###NodeGraphWindow";

        /// <summary>
        ///     Window flags.
        /// </summary>
        internal readonly ImGuiWindowFlags flags = ImGuiWindowFlags.NoCollapse;

        /// <summary>
        /// The input event names
        /// </summary>
        private static readonly string[] InputEventNames = {"Action", "Jump", "Fire"};
        /// <summary>
        /// The condition names
        /// </summary>
        private static readonly string[] ConditionNames =
        {
            "Input Action", "Input Jump", "Input Fire", "Target Active", "Always True", "Always False"
        };

        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _graphNameBuffer = new UiTextBuffer(128);
        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _nodeTitleBuffer = new UiTextBuffer(128);
        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _nodeMessageBuffer = new UiTextBuffer(256);
        /// <summary>
        /// The hash set
        /// </summary>
        private readonly HashSet<int> _placedNodes = new HashSet<int>();
        /// <summary>
        /// The vector
        /// </summary>
        private readonly Dictionary<int, Vector2F> _nodeRawPositions = new Dictionary<int, Vector2F>();
        /// <summary>
        /// The node move speed
        /// </summary>
        private float _nodeMoveSpeed = 0.35f;
        /// <summary>
        /// The node drag history recorded
        /// </summary>
        private bool _nodeDragHistoryRecorded;
        /// <summary>
        /// The dragging node id
        /// </summary>
        private int _draggingNodeId;
        /// <summary>
        /// The node drag panning
        /// </summary>
        private Vector2F _nodeDragPanning;
        /// <summary>
        /// The node drag panning locked
        /// </summary>
        private bool _nodeDragPanningLocked;
        /// <summary>
        /// The synced graph name
        /// </summary>
        private string _syncedGraphName;
        /// <summary>
        /// The synced node title
        /// </summary>
        private string _syncedNodeTitle;
        /// <summary>
        /// The synced node message
        /// </summary>
        private string _syncedNodeMessage;
        /// <summary>
        /// The synced node id
        /// </summary>
        private int _syncedNodeId = -1;
        /// <summary>
        /// The bound owner id
        /// </summary>
        private int _boundOwnerId = -1;
        /// <summary>
        /// The bound graph
        /// </summary>
        private SceneNodeGraph _boundGraph;
        /// <summary>
        /// The selected node id
        /// </summary>
        private int _selectedNodeId;
        /// <summary>
        /// The selected link id
        /// </summary>
        private int _selectedLinkId;
        /// <summary>
        /// The pending select node id
        /// </summary>
        private int _pendingSelectNodeId;
        /// <summary>
        /// The empty
        /// </summary>
        private string _feedback = string.Empty;
        /// <summary>
        /// The feedback is error
        /// </summary>
        private bool _feedbackIsError;
        /// <summary>
        /// The disposed
        /// </summary>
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
            EditorUi.ObserveToolWindowBounds(SpaceWork, EditorToolWindowId.NodeGraph);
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

        /// <summary>
        /// Renders the content
        /// </summary>
        private void RenderContent()
        {
            EditorState editor = SpaceWork?.Editor;
            if (editor == null)
            {
                ImGui.TextDisabled(Loc.T("No editor state available."));
                return;
            }

            SceneObject owner = editor.GetSelectedObject();
            Bind(owner, owner?.NodeGraph);
            if (owner == null)
            {
                ImGui.TextDisabled(Loc.T("Select an object in Scene or Hierarchy to edit its node script."));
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

        /// <summary>
        /// Binds the owner
        /// </summary>
        /// <param name="owner">The owner</param>
        /// <param name="graph">The graph</param>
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
            _nodeRawPositions.Clear();
            _nodeDragHistoryRecorded = false;
            _draggingNodeId = 0;
            _nodeDragPanningLocked = false;
            _nodeDragPanning = default;
            _selectedNodeId = 0;
            _selectedLinkId = 0;
            _pendingSelectNodeId = 0;
            _syncedNodeId = -1;
            _syncedGraphName = null;
            _syncedNodeTitle = null;
            _syncedNodeMessage = null;
            _feedback = string.Empty;
            _feedbackIsError = false;
        }

        /// <summary>
        /// Renders the toolbar using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="owner">The owner</param>
        private void RenderToolbar(EditorState editor, SceneObject owner)
        {
            SceneNodeGraph graph = owner.NodeGraph;
            ImGui.TextUnformatted(Loc.F("Object: {0} (#{1})", owner.Name, owner.Id));
            ImGui.SameLine();
            if (graph == null)
            {
                ImGui.TextDisabled("· " + Loc.T("no node script"));
            }
            else
            {
                ImGui.TextDisabled(Loc.F("· {0} nodes / {1} links", graph.Nodes.Count, graph.Links.Count));
            }

            bool editingEnabled = !editor.IsPlaying;
            if (graph == null)
            {
                ImGui.BeginDisabled(!editingEnabled);
                if (ImGui.Button(Loc.T("Create Node Graph")))
                {
                    SceneNodeGraph created = editor.EnsureNodeGraph(owner);
                    if (created != null)
                    {
                        Bind(owner, created);
                        _selectedNodeId = created.Nodes.Count > 0 ? created.Nodes[0].Id : 0;
                        _pendingSelectNodeId = _selectedNodeId;
                        _feedback = Loc.T("Created a starter node graph.");
                        _feedbackIsError = false;
                    }
                }

                ImGui.EndDisabled();
                DrawTooltip(Loc.T("Creates a graph with Event Start connected to a Play Audio action, ready to run in Play mode."));
                return;
            }

            ImGui.BeginDisabled(!editingEnabled);
            if (ImGui.Button(Loc.T("Delete Graph")))
            {
                if (editor.DeleteNodeGraph(owner))
                {
                    Bind(owner, null);
                    _feedback = Loc.F("Removed node graph from {0}.", owner.Name);
                    _feedbackIsError = false;
                }
            }

            ImGui.EndDisabled();
            DrawTooltip(Loc.T("Removes the node script attached to this object."));

            ImGui.SameLine();
            ImGui.BeginDisabled(!editingEnabled);
            bool enabled = graph.Enabled;
            if (ImGui.Checkbox(Loc.T("Enabled"), ref enabled))
            {
                editor.BeforeChange();
                graph.Enabled = enabled;
            }

            ImGui.EndDisabled();
            DrawTooltip(Loc.T("Disabled graphs stay attached but do not execute in Play mode."));

            ImGui.SameLine();
            ImGui.TextDisabled("|");
            ImGui.SameLine();

            ImGui.BeginDisabled(!editingEnabled);
            AddNodeButton(editor, owner, Loc.T("Start"), SceneNodeKind.EventStart, Loc.T("Runs once when Play starts."));
            AddNodeButton(editor, owner, Loc.T("Tick"), SceneNodeKind.EventTick, Loc.T("Runs every simulation frame."));
            AddNodeButton(editor, owner, Loc.T("Input"), SceneNodeKind.EventInput, Loc.T("Runs when Action, Jump or Fire is pressed."));
            AddNodeButton(editor, owner, Loc.T("Trigger"), SceneNodeKind.EventTrigger, Loc.T("Runs when a physics trigger of this object is entered."));
            AddNodeButton(editor, owner, Loc.T("Action"), SceneNodeKind.Action, Loc.T("Plays audio/animation, changes velocity, toggles active or destroys a target."));
            AddNodeButton(editor, owner, Loc.T("Branch"), SceneNodeKind.Branch, Loc.T("Routes execution through True or False."));
            AddNodeButton(editor, owner, Loc.T("Delay"), SceneNodeKind.Delay, Loc.T("Waits and then continues from Then."));
            AddNodeButton(editor, owner, Loc.T("Log"), SceneNodeKind.Log, Loc.T("Writes a message to Console and Logger."));
            ImGui.EndDisabled();

            ImGui.SameLine();
            if (ImGui.Button(Loc.T("Arrange")))
            {
                ArrangeNodes(editor, graph);
            }

            DrawTooltip(Loc.T("Places all nodes on a tidy grid."));

            ImGui.SameLine();
            ImGui.SetNextItemWidth(96f);
            float moveSpeed = _nodeMoveSpeed;
            if (ImGui.DragFloat(Loc.T("Node move speed") + "##nodeMoveSpeed", ref moveSpeed, 0.005f, 0.05f, 1f, "%.2fx"))
            {
                _nodeMoveSpeed = Math.Clamp(moveSpeed, 0.05f, 1f);
            }

            DrawTooltip(Loc.T("Adjusts how quickly nodes follow the mouse. Hold Shift for finer movement."));

            if (editor.IsPlaying && editor.Runtime != null)
            {
                SceneNodeScriptSystem scripts = editor.Runtime.Scripts;
                ImGui.TextDisabled(Loc.F("Play mode: {0} active graphs · {1} nodes/frame · {2} events · {3} timers", scripts.ActiveGraphCount, scripts.LastExecutedNodes, scripts.LastEventFirings, scripts.LastTimersCompleted));
            }
            else
            {
                ImGui.TextDisabled(Loc.T("Drag from an output pin (right) to an input pin (left) of another node. Select a node to edit it in the inspector."));
            }

            if (!string.IsNullOrEmpty(_feedback))
            {
                if (_feedbackIsError)
                {
                    ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.Error);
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

        /// <summary>
        /// Adds the node button using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="owner">The owner</param>
        /// <param name="label">The label</param>
        /// <param name="kind">The kind</param>
        /// <param name="tooltip">The tooltip</param>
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
                    _feedback = Loc.F("Added {0} node #{1}.", label, node.Id);
                    _feedbackIsError = false;
                }
            }

            DrawTooltip(tooltip);
            ImGui.SameLine();
        }

        /// <summary>
        /// Arranges the nodes using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="graph">The graph</param>
        private void ArrangeNodes(EditorState editor, SceneNodeGraph graph)
        {
            if (editor.IsPlaying || graph == null)
            {
                return;
            }

            if (graph.Nodes.Count == 0)
            {
                _feedback = Loc.T("No nodes to arrange.");
                _feedbackIsError = false;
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

                node.Position = new Vector2F(20f + ((i % 2) * 240f), 30f + ((i / 2) * 130f));
            }

            _placedNodes.Clear();
            _nodeRawPositions.Clear();
            _nodeDragHistoryRecorded = false;
            _draggingNodeId = 0;
            _nodeDragPanningLocked = false;
            _nodeDragPanning = default;
            _feedback = Loc.T("Arranged nodes.");
            _feedbackIsError = false;
        }

        /// <summary>
        /// Renders the canvas using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="owner">The owner</param>
        /// <param name="graph">The graph</param>
        private void RenderCanvas(EditorState editor, SceneObject owner, SceneNodeGraph graph)
        {
            if (graph == null)
            {
                ImGui.TextWrapped(Loc.T("No node graph attached to this object. Use 'Create Node Graph' in the toolbar to start visual scripting."));
                return;
            }

            bool editingEnabled = !editor.IsPlaying;
            if (!editingEnabled)
            {
                ImGui.TextDisabled(Loc.T("Play mode: execution is live and the graph is read-only."));
                ImGui.Separator();
            }

            ImNodes.PushStyleVar(ImNodesStyleVar.NodeCornerRounding, 4f);
            ImNodes.PushStyleVar(ImNodesStyleVar.LinkThickness, 2f);
            ImNodes.PushStyleVar(ImNodesStyleVar.PinCircleRadius, 4f);
            ImNodes.PushColorStyle(ImNodesCol.GridBackground, ImGui.GetColorU32(EditorTheme.Canvas));
            ImNodes.PushColorStyle(ImNodesCol.GridLine, ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.TextPrimary, 0.08f)));
            ImNodes.PushColorStyle(ImNodesCol.GridLinePrimary, ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.TextPrimary, 0.14f)));
            ImNodes.PushColorStyle(ImNodesCol.Link, ImGui.GetColorU32(EditorTheme.TextSecondary));
            ImNodes.PushColorStyle(ImNodesCol.LinkHovered, ImGui.GetColorU32(EditorTheme.Warning));
            ImNodes.PushColorStyle(ImNodesCol.LinkSelected, ImGui.GetColorU32(EditorTheme.AccentHover));
            ImNodes.PushColorStyle(ImNodesCol.Pin, ImGui.GetColorU32(EditorTheme.TextSecondary));
            ImNodes.PushColorStyle(ImNodesCol.PinHovered, ImGui.GetColorU32(EditorTheme.Warning));

            if (_draggingNodeId != 0 && ImNodes.IsAnyAttributeActive())
            {
                _draggingNodeId = 0;
                _nodeDragHistoryRecorded = false;
                _nodeDragPanningLocked = false;
            }

            Vector2F dragStep = default;
            bool dragPointerHeld = _draggingNodeId != 0 && editingEnabled &&
                                   (ImGui.IsMouseDown(ImGuiMouseButton.Left) ||
                                    ImGui.IsMouseReleased(ImGuiMouseButton.Left));
            if (_draggingNodeId != 0 && dragPointerHeld)
            {
                Vector2F mouseDelta = ImGui.GetIo().MouseDelta;
                float sensitivity = ComputeNodeDragSensitivity();
                dragStep = new Vector2F(mouseDelta.X * sensitivity, mouseDelta.Y * sensitivity);
                if (MathF.Abs(dragStep.X) <= 0.0001f && MathF.Abs(dragStep.Y) <= 0.0001f)
                {
                    dragStep = default;
                }
            }

            if (_nodeDragPanningLocked)
            {
                ImNodes.EditorContextResetPanning(_nodeDragPanning);
            }

            ImNodes.BeginNodeEditor();

            for (int i = 0; i < graph.Nodes.Count; i++)
            {
                SceneGraphNode node = graph.Nodes[i];
                if (node == null)
                {
                    continue;
                }

                if (_draggingNodeId == node.Id && _placedNodes.Contains(node.Id))
                {
                    if (!_nodeDragHistoryRecorded &&
                        (MathF.Abs(dragStep.X) > 0.0001f || MathF.Abs(dragStep.Y) > 0.0001f))
                    {
                        editor.BeforeChange();
                        _nodeDragHistoryRecorded = true;
                    }

                    if (MathF.Abs(dragStep.X) > 0.0001f || MathF.Abs(dragStep.Y) > 0.0001f)
                    {
                        node.Position = new Vector2F(node.Position.X + dragStep.X, node.Position.Y + dragStep.Y);
                        ImNodes.SetNodeEditorSpacePos(node.Id, node.Position);
                        _nodeRawPositions[node.Id] = node.Position;
                    }
                }
                else if (!_placedNodes.Contains(node.Id))
                {
                    ImNodes.SetNodeEditorSpacePos(node.Id, node.Position);
                    _placedNodes.Add(node.Id);
                }

                RenderNode(editor, node, editingEnabled);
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
            if (_nodeDragPanningLocked)
            {
                // ImNodes auto-pans the canvas when a node interaction pointer leaves the canvas.
                // Node dragging is handled manually, so keep the canvas anchored while dragging.
                ImNodes.EditorContextResetPanning(_nodeDragPanning);
            }

            ProcessCanvasEvents(editor, owner, graph, editingEnabled, canvasHovered);

            UpdateNodePositions(editor, graph, editingEnabled);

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

        /// <summary>
        /// Computes the node drag sensitivity
        /// </summary>
        /// <returns>The float</returns>
        private float ComputeNodeDragSensitivity()
        {
            float sensitivity = _nodeMoveSpeed;
            if (ImGui.GetIo().KeyShift)
            {
                sensitivity *= 0.35f;
            }

            return Math.Clamp(sensitivity, 0.01f, 1f);
        }

        /// <summary>
        /// Updates the node positions using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="graph">The graph</param>
        /// <param name="editingEnabled">The editing enabled</param>
        private void UpdateNodePositions(EditorState editor, SceneNodeGraph graph, bool editingEnabled)
        {
            bool mouseDown = ImGui.IsMouseDown(ImGuiMouseButton.Left);
            for (int i = 0; i < graph.Nodes.Count; i++)
            {
                SceneGraphNode node = graph.Nodes[i];
                if (node == null)
                {
                    continue;
                }

                Vector2F rawPosition = ImNodes.GetNodeEditorSpacePos(node.Id);
                if (!_nodeRawPositions.TryGetValue(node.Id, out Vector2F previousRaw))
                {
                    _nodeRawPositions[node.Id] = rawPosition;
                    if (!editingEnabled)
                    {
                        node.Position = rawPosition;
                    }

                    continue;
                }

                Vector2F delta = new Vector2F(rawPosition.X - previousRaw.X, rawPosition.Y - previousRaw.Y);
                if (MathF.Abs(delta.X) <= 0.001f && MathF.Abs(delta.Y) <= 0.001f)
                {
                    continue;
                }

                if (editingEnabled && (mouseDown || _nodeDragHistoryRecorded))
                {
                    if (!_nodeDragHistoryRecorded)
                    {
                        editor.BeforeChange();
                        _nodeDragHistoryRecorded = true;
                    }

                    // Manual dragging in RenderCanvas already applied the scaled movement;
                    // keep the serialized position in sync with the ImNodes position.
                    node.Position = rawPosition;
                    _nodeRawPositions[node.Id] = rawPosition;
                }
                else
                {
                    node.Position = rawPosition;
                    _nodeRawPositions[node.Id] = rawPosition;
                }
            }

            if (!mouseDown)
            {
                _nodeDragHistoryRecorded = false;
            }
        }

        /// <summary>
        /// Renders the node using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="node">The node</param>
        /// <param name="editingEnabled">The editing enabled</param>
        private void RenderNode(EditorState editor, SceneGraphNode node, bool editingEnabled)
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

            string nodeTitle = GetNodeTitle(node) + (enabled ? string.Empty : " " + Loc.T("(off)"));
            string summary = DescribeNode(editor, node);
            float nodeWidth = MathF.Max(140f, EditorUi.MeasureText(nodeTitle).X + 44f);
            if (!string.IsNullOrEmpty(summary))
            {
                nodeWidth = MathF.Max(nodeWidth, EditorUi.MeasureText(summary).X + 44f);
            }

            nodeWidth = Math.Min(nodeWidth, 200f);

            ImNodes.BeginNode(node.Id);
            ImNodes.SetNodeDraggable(node.Id, false);

            ImNodes.BeginNodeTitleBar();
            ImGui.TextUnformatted(nodeTitle);
            ImNodes.EndNodeTitleBar();
            ImGui.Dummy(new Vector2F(nodeWidth, 1f));

            if (SceneNodePins.HasExecInput(node.Kind))
            {
                ImNodes.BeginInputAttribute(SceneNodePins.AttributeId(node.Id, SceneNodePins.ExecInput));
                ImGui.TextUnformatted(Loc.T("Exec"));
                ImNodes.EndInputAttribute();
            }

            if (node.Kind == SceneNodeKind.Branch)
            {
                for (int pin = 0; pin < SceneNodePins.GetOutputPinCount(node.Kind); pin++)
                {
                    ImNodes.BeginOutputAttribute(SceneNodePins.AttributeId(node.Id, pin));
                    ImGui.TextUnformatted(pin == SceneNodePins.ExecOutput ? Loc.T("True") : Loc.T("False"));
                    ImNodes.EndOutputAttribute();
                }
            }
            else
            {
                ImNodes.BeginOutputAttribute(SceneNodePins.AttributeId(node.Id, SceneNodePins.ExecOutput));
                ImGui.TextUnformatted(Loc.T("Then"));
                ImNodes.EndOutputAttribute();
            }

            if (!string.IsNullOrEmpty(summary))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.WithAlpha(enabled ? EditorTheme.TextSecondary : EditorTheme.TextDisabled, enabled ? 1f : 0.55f));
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

        /// <summary>
        /// Processes the canvas events using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="owner">The owner</param>
        /// <param name="graph">The graph</param>
        /// <param name="editingEnabled">The editing enabled</param>
        /// <param name="canvasHovered">The canvas hovered</param>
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

            UpdateNodeDragState(graph, editingEnabled, canvasHovered);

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

                    _feedback = Loc.F("Removed link #{0}.", destroyedLinkId);
                    _feedbackIsError = false;
                }
            }

            if (canvasHovered && !ImGui.IsAnyItemActive() && ImGui.IsKeyPressed(ImGuiKey.Delete))
            {
                if (_selectedNodeId != 0 && editor.RemoveGraphNode(owner, _selectedNodeId))
                {
                    _feedback = Loc.F("Removed node #{0}.", _selectedNodeId);
                    _feedbackIsError = false;
                    _selectedNodeId = 0;
                }
                else if (_selectedLinkId != 0 && editor.RemoveGraphLink(owner, _selectedLinkId))
                {
                    _feedback = Loc.F("Removed link #{0}.", _selectedLinkId);
                    _feedbackIsError = false;
                    _selectedLinkId = 0;
                }
            }
        }

        /// <summary>
        /// Updates the node drag state using the specified graph
        /// </summary>
        /// <param name="graph">The graph</param>
        /// <param name="editingEnabled">The editing enabled</param>
        /// <param name="canvasHovered">The canvas hovered</param>
        private void UpdateNodeDragState(SceneNodeGraph graph, bool editingEnabled, bool canvasHovered)
        {
            bool mouseDown = ImGui.IsMouseDown(ImGuiMouseButton.Left);
            if (_draggingNodeId != 0 &&
                (!editingEnabled || !mouseDown || graph.FindNode(_draggingNodeId) == null))
            {
                _draggingNodeId = 0;
                _nodeDragHistoryRecorded = false;
                _nodeDragPanningLocked = false;
            }

            if (!editingEnabled || !canvasHovered || _draggingNodeId != 0 ||
                !ImGui.IsMouseClicked(ImGuiMouseButton.Left) || ImGui.IsAnyItemActive() ||
                ImNodes.IsAnyAttributeActive())
            {
                return;
            }

            int hoveredNodeId = 0;
            if (!ImNodes.IsNodeHovered(ref hoveredNodeId) || hoveredNodeId == 0 ||
                graph.FindNode(hoveredNodeId) == null)
            {
                return;
            }

            if (!ImNodes.IsNodeSelected(hoveredNodeId))
            {
                ImNodes.ClearNodeSelection();
                ImNodes.SelectNode(hoveredNodeId);
            }

            _selectedNodeId = hoveredNodeId;
            _pendingSelectNodeId = 0;
            _draggingNodeId = hoveredNodeId;
            _nodeDragHistoryRecorded = false;
            _nodeDragPanning = ImNodes.EditorContextGetPanning();
            _nodeDragPanningLocked = true;
        }

        /// <summary>
        /// Connects the from attributes using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="owner">The owner</param>
        /// <param name="graph">The graph</param>
        /// <param name="attributeA">The attribute</param>
        /// <param name="attributeB">The attribute</param>
        private void ConnectFromAttributes(EditorState editor, SceneObject owner, SceneNodeGraph graph, int attributeA,
            int attributeB)
        {
            if (!SceneNodePins.TryDecodeAttribute(attributeA, out int nodeA, out int pinA) ||
                !SceneNodePins.TryDecodeAttribute(attributeB, out int nodeB, out int pinB))
            {
                _feedback = Loc.T("Connection rejected: invalid pin.");
                _feedbackIsError = true;
                return;
            }

            SceneGraphNode first = graph.FindNode(nodeA);
            SceneGraphNode second = graph.FindNode(nodeB);
            if (first == null || second == null)
            {
                _feedback = Loc.T("Connection rejected: node not found.");
                _feedbackIsError = true;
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
                _feedback = Loc.T("Connection rejected: connect an execution output to an execution input of another node.");
                _feedbackIsError = true;
                return;
            }

            SceneGraphLink link = editor.ConnectGraphNodes(owner, fromNode, fromPin, toNode, toPin, out string error);
            if (link != null)
            {
                _feedback = Loc.F("Wired node #{0}:{1} -> node #{2}:{3}.", fromNode, fromPin, toNode, toPin);
                _feedbackIsError = false;
            }
            else
            {
                _feedback = Loc.F("Connection rejected: {0}", error);
                _feedbackIsError = true;
            }
        }

        /// <summary>
        /// Renders the inspector header using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="owner">The owner</param>
        /// <param name="graph">The graph</param>
        private void RenderInspectorHeader(EditorState editor, SceneObject owner, SceneNodeGraph graph)
        {
            ImGui.TextUnformatted(Loc.F("Inspector · {0}", owner.Name));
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

            ImGui.TextDisabled(Loc.F("Graph · {0} nodes · {1} links", graph.Nodes.Count, graph.Links.Count));
            ImGui.Separator();
        }

        /// <summary>
        /// Renders the inspector body using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="owner">The owner</param>
        /// <param name="graph">The graph</param>
        private void RenderInspectorBody(EditorState editor, SceneObject owner, SceneNodeGraph graph)
        {
            if (graph == null)
            {
                ImGui.TextWrapped(Loc.T("No script graph on this object yet."));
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

            ImGui.TextWrapped(Loc.T("Select a node or a link in the canvas to inspect its properties."));
            ImGui.Spacing();
            ImGui.TextDisabled(Loc.T("Quick tips"));
            ImGui.TextWrapped(Loc.T("• Wire Then/True/False outputs to Exec inputs."));
            ImGui.TextWrapped(Loc.T("• Branch evaluates input or target-active conditions."));
            ImGui.TextWrapped(Loc.T("• Delay resumes the chain after the configured seconds."));
            ImGui.TextWrapped(Loc.T("• Target -1 means the object that triggered this event."));
            ImGui.TextWrapped(Loc.T("• Press Delete over the canvas to remove a selected node or link."));
            ImGui.Spacing();
            ImGui.Text(Loc.F("Nodes: {0}", graph.Nodes.Count));
            ImGui.Text(Loc.F("Links: {0}", graph.Links.Count));
            ImGui.Text(Loc.F("Next node id: {0}", graph.NextNodeId));
            ImGui.Text(Loc.F("Next link id: {0}", graph.NextLinkId));
        }

        /// <summary>
        /// Renders the node inspector using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="owner">The owner</param>
        /// <param name="graph">The graph</param>
        /// <param name="node">The node</param>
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

            ImGui.TextDisabled(Loc.F("Node #{0} · {1}", node.Id, node.Kind));
            ImGui.TextUnformatted(Loc.T("Title override"));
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
            if (ImGui.Checkbox(Loc.T("Enabled"), ref enabled))
            {
                editor.BeforeChange();
                node.Enabled = enabled;
            }

            ImGui.Separator();
            RenderNodePayload(editor, owner, node);
            ImGui.Separator();

            if (ImGui.Button(Loc.T("Delete Node")))
            {
                if (editor.RemoveGraphNode(owner, node.Id))
                {
                    _feedback = Loc.F("Removed node #{0}.", node.Id);
                    _feedbackIsError = false;
                    _selectedNodeId = 0;
                    _syncedNodeId = -1;
                }
            }

            DrawTooltip(Loc.T("Deletes the node and all wires attached to it."));
        }

        /// <summary>
        /// Renders the node payload using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="owner">The owner</param>
        /// <param name="node">The node</param>
        private void RenderNodePayload(EditorState editor, SceneObject owner, SceneGraphNode node)
        {
            switch (node.Kind)
            {
                case SceneNodeKind.EventStart:
                    ImGui.TextWrapped(Loc.T("Runs once when Play starts. Wire 'Then' to the first action."));
                    break;
                case SceneNodeKind.EventTick:
                    ImGui.TextWrapped(Loc.T("Runs every simulation frame. Wire 'Then' to continuous logic."));
                    break;
                case SceneNodeKind.EventInput:
                    int inputIndex = Math.Clamp((int) node.InputEvent, 0, InputEventNames.Length - 1);
                    ImGui.SetNextItemWidth(160f);
                    if (ImGui.BeginCombo(Loc.T("Input Event"), Loc.T(InputEventNames[inputIndex])))
                    {
                        for (int i = 0; i < InputEventNames.Length; i++)
                        {
                            if (ImGui.Selectable(Loc.T(InputEventNames[i]), i == inputIndex))
                            {
                                editor.BeforeChange();
                                node.InputEvent = (SceneNodeInputEvent) i;
                            }
                        }

                        ImGui.EndCombo();
                    }

                    ImGui.TextWrapped(Loc.T("Fires on the press edge of the selected gameplay input."));
                    break;
                case SceneNodeKind.EventTrigger:
                    ImGui.TextWrapped(Loc.T("Fires when a physics body enters this object's trigger volume."));
                    ImGui.TextWrapped(Loc.T("Inside downstream nodes, target -1 refers to the other body."));
                    break;
                case SceneNodeKind.Action:
                    RenderActionPayload(editor, node);
                    break;
                case SceneNodeKind.Branch:
                    int conditionIndex = Math.Clamp((int) node.Condition, 0, ConditionNames.Length - 1);
                    ImGui.SetNextItemWidth(160f);
                    if (ImGui.BeginCombo(Loc.T("Condition"), Loc.T(ConditionNames[conditionIndex])))
                    {
                        for (int i = 0; i < ConditionNames.Length; i++)
                        {
                            if (ImGui.Selectable(Loc.T(ConditionNames[i]), i == conditionIndex))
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

                    ImGui.TextWrapped(Loc.T("True continues through the top pin, False through the bottom pin."));
                    break;
                case SceneNodeKind.Delay:
                    float delay = node.DelaySeconds;
                    if (DragFloat(editor, Loc.T("Delay (seconds)"), ref delay, 0.05f, 0.01f, 60f))
                    {
                        node.DelaySeconds = delay;
                    }

                    ImGui.TextWrapped(Loc.T("Execution pauses here and resumes from 'Then' after the delay."));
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

                    ImGui.TextWrapped(Loc.T("Writes the message to Logger and Console while in Play mode."));
                    break;
            }
        }

        /// <summary>
        /// Renders the action payload using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="node">The node</param>
        private void RenderActionPayload(EditorState editor, SceneGraphNode node)
        {
            int actionIndex = Math.Clamp((int) node.ActionKind, 0, 5);
            string[] actionNames =
            {
                "Play Audio", "Play Animation", "Set Velocity", "Apply Impulse", "Set Active", "Destroy"
            };
            ImGui.SetNextItemWidth(160f);
            if (ImGui.BeginCombo(Loc.T("Action"), Loc.T(actionNames[actionIndex])))
            {
                for (int i = 0; i < actionNames.Length; i++)
                {
                    if (ImGui.Selectable(Loc.T(actionNames[i]), i == actionIndex))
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
                    ImGui.TextWrapped(Loc.T("Clip 'Assigned' uses the object's audio clip. Target coordinates spatial playback."));
                    break;
                case SceneActionKind.PlayAnimation:
                    RenderAnimationClipCombo(editor, node);
                    ImGui.TextWrapped(Loc.T("Clip 'Assigned' restarts the object's assigned animation."));
                    break;
                case SceneActionKind.SetVelocity:
                    Vector2F velocity = node.Value;
                    if (DragFloat2(editor, Loc.T("Velocity"), ref velocity, 1f, -100000f, 100000f))
                    {
                        node.Value = velocity;
                    }

                    ImGui.TextWrapped(Loc.T("Sets linear velocity in pixels per second."));
                    break;
                case SceneActionKind.ApplyImpulse:
                    Vector2F impulse = node.Value;
                    if (DragFloat2(editor, Loc.T("Impulse"), ref impulse, 1f, -100000f, 100000f))
                    {
                        node.Value = impulse;
                    }

                    ImGui.TextWrapped(Loc.T("Applies an instant physics impulse to a dynamic body."));
                    break;
                case SceneActionKind.SetActive:
                    bool active = node.BoolValue;
                    if (ImGui.Checkbox(Loc.T("Active"), ref active))
                    {
                        editor.BeforeChange();
                        node.BoolValue = active;
                    }

                    ImGui.TextWrapped(Loc.T("Enables or disables the target object and its physics body."));
                    break;
                case SceneActionKind.Destroy:
                    ImGui.TextWrapped(Loc.T("Marks the target inactive and hidden and disables its physics body."));
                    break;
            }
        }

        /// <summary>
        /// Renders the target combo using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="node">The node</param>
        private static void RenderTargetCombo(EditorState editor, SceneGraphNode node)
        {
            string preview = DescribeTarget(editor, node.TargetObjectId);
            if (!ImGui.BeginCombo(Loc.T("Target"), preview))
            {
                return;
            }

            if (ImGui.Selectable(Loc.T("This Object (0)"), node.TargetObjectId == 0))
            {
                editor.BeforeChange();
                node.TargetObjectId = 0;
            }

            if (ImGui.Selectable(Loc.T("Triggering Object (-1)"), node.TargetObjectId == -1))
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

        /// <summary>
        /// Renders the audio clip combo using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="node">The node</param>
        private static void RenderAudioClipCombo(EditorState editor, SceneGraphNode node)
        {
            string preview = Loc.T("Object's Assigned Clip");
            if (node.ClipId != 0)
            {
                SceneAudioClip clip = editor.Scene.FindAudioClip(node.ClipId);
                preview = clip != null ? clip.Name : Loc.F("Missing #{0}", node.ClipId);
            }

            if (!ImGui.BeginCombo(Loc.T("Audio Clip"), preview))
            {
                return;
            }

            if (ImGui.Selectable(Loc.T("Object's Assigned Clip"), node.ClipId == 0))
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

        /// <summary>
        /// Renders the animation clip combo using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="node">The node</param>
        private static void RenderAnimationClipCombo(EditorState editor, SceneGraphNode node)
        {
            string preview = Loc.T("Object's Assigned Clip");
            if (node.ClipId != 0)
            {
                SceneAnimationClip clip = editor.Scene.FindAnimationClip(node.ClipId);
                preview = clip != null ? clip.Name : Loc.F("Missing #{0}", node.ClipId);
            }

            if (!ImGui.BeginCombo(Loc.T("Animation Clip"), preview))
            {
                return;
            }

            if (ImGui.Selectable(Loc.T("Object's Assigned Clip"), node.ClipId == 0))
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

        /// <summary>
        /// Renders the link inspector using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="owner">The owner</param>
        /// <param name="graph">The graph</param>
        /// <param name="link">The link</param>
        private void RenderLinkInspector(EditorState editor, SceneObject owner, SceneNodeGraph graph, SceneGraphLink link)
        {
            SceneGraphNode from = graph.FindNode(link.FromNodeId);
            SceneGraphNode to = graph.FindNode(link.ToNodeId);
            ImGui.TextDisabled(Loc.F("Link #{0}", link.Id));
            ImGui.TextWrapped(Loc.F("From: {0} (#{1}) pin {2}", from != null ? GetNodeTitle(from) : Loc.T("Missing"), link.FromNodeId, link.FromPin));
            ImGui.TextWrapped(Loc.F("To: {0} (#{1}) pin {2}", to != null ? GetNodeTitle(to) : Loc.T("Missing"), link.ToNodeId, link.ToPin));
            ImGui.Separator();
            if (ImGui.Button(Loc.T("Delete Link")))
            {
                if (editor.RemoveGraphLink(owner, link.Id))
                {
                    _feedback = Loc.F("Removed link #{0}.", link.Id);
                    _feedbackIsError = false;
                    _selectedLinkId = 0;
                }
            }
        }

        /// <summary>
        /// Gets the node title using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <returns>The string</returns>
        private static string GetNodeTitle(SceneGraphNode node)
        {
            if (!string.IsNullOrWhiteSpace(node.Title))
            {
                return node.Title;
            }

            return Loc.T(node.GetDisplayTitle());
        }

        /// <summary>
        /// Describes the node using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="node">The node</param>
        /// <returns>The string</returns>
        private string DescribeNode(EditorState editor, SceneGraphNode node)
        {
            switch (node.Kind)
            {
                case SceneNodeKind.EventInput:
                    return Loc.F("On {0}", Loc.T(InputEventNames[Math.Clamp((int) node.InputEvent, 0, InputEventNames.Length - 1)]));
                case SceneNodeKind.Action:
                    return EditorUi.Ellipsize(DescribeAction(editor, node), 150f);
                case SceneNodeKind.Branch:
                    string condition = Loc.T(ConditionNames[Math.Clamp((int) node.Condition, 0, ConditionNames.Length - 1)]);
                    string branchText = node.Condition == SceneNodeConditionKind.TargetActive
                        ? Loc.F("{0}: {1}", condition, DescribeTarget(editor, node.TargetObjectId))
                        : condition;
                    return EditorUi.Ellipsize(branchText, 150f);
                case SceneNodeKind.Delay:
                    return Loc.F("Wait {0:0.##} s", node.DelaySeconds);
                case SceneNodeKind.Log:
                    return EditorUi.Ellipsize(node.Message ?? string.Empty, 145f);
                default:
                    return string.Empty;
            }
        }

        /// <summary>
        /// Describes the action using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="node">The node</param>
        /// <returns>The string</returns>
        private static string DescribeAction(EditorState editor, SceneGraphNode node)
        {
            string target = DescribeTarget(editor, node.TargetObjectId);
            switch (node.ActionKind)
            {
                case SceneActionKind.PlayAudio:
                    string audio = Loc.T("Assigned Clip");
                    if (node.ClipId != 0)
                    {
                        SceneAudioClip clip = editor.Scene.FindAudioClip(node.ClipId);
                        audio = clip != null ? clip.Name : Loc.F("Missing #{0}", node.ClipId);
                    }

                    return Loc.F("Audio: {0} -> {1}", audio, target);
                case SceneActionKind.PlayAnimation:
                    string animation = Loc.T("Assigned Clip");
                    if (node.ClipId != 0)
                    {
                        SceneAnimationClip clip = editor.Scene.FindAnimationClip(node.ClipId);
                        animation = clip != null ? clip.Name : Loc.F("Missing #{0}", node.ClipId);
                    }

                    return Loc.F("Anim: {0} -> {1}", animation, target);
                case SceneActionKind.SetVelocity:
                    return Loc.F("Velocity ({0:0.#}, {1:0.#}) -> {2}", node.Value.X, node.Value.Y, target);
                case SceneActionKind.ApplyImpulse:
                    return Loc.F("Impulse ({0:0.#}, {1:0.#}) -> {2}", node.Value.X, node.Value.Y, target);
                case SceneActionKind.SetActive:
                    return Loc.F("Active {0} -> {1}", node.BoolValue ? Loc.T("On") : Loc.T("Off"), target);
                default:
                    return Loc.F("Destroy -> {0}", target);
            }
        }

        /// <summary>
        /// Describes the target using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="targetObjectId">The target object id</param>
        /// <returns>The string</returns>
        private static string DescribeTarget(EditorState editor, int targetObjectId)
        {
            if (targetObjectId == 0)
            {
                return Loc.T("This Object");
            }

            if (targetObjectId < 0)
            {
                return Loc.T("Triggering Object");
            }

            for (int i = 0; i < editor.Scene.Objects.Count; i++)
            {
                SceneObject candidate = editor.Scene.Objects[i];
                if (candidate != null && candidate.Id == targetObjectId)
                {
                    return Loc.F("{0} (#{1})", candidate.Name, candidate.Id);
                }
            }

            return Loc.F("Missing #{0}", targetObjectId);
        }

        /// <summary>
        /// Drags the float using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="speed">The speed</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <returns>The changed</returns>
        private static bool DragFloat(EditorState editor, string label, ref float value, float speed, float min, float max)
        {
            bool changed = ImGui.DragFloat(label, ref value, speed, min, max);
            if (ImGui.IsItemActivated())
            {
                editor.BeforeChange();
            }

            return changed;
        }

        /// <summary>
        /// Drags the float 2 using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="speed">The speed</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <returns>The changed</returns>
        private static bool DragFloat2(EditorState editor, string label, ref Vector2F value, float speed, float min, float max)
        {
            bool changed = ImGui.DragFloat2(label, ref value, speed, min, max);
            if (ImGui.IsItemActivated())
            {
                editor.BeforeChange();
            }

            return changed;
        }

        /// <summary>
        /// Draws the tooltip using the specified tooltip
        /// </summary>
        /// <param name="tooltip">The tooltip</param>
        private static void DrawTooltip(string tooltip)
        {
            if (!string.IsNullOrEmpty(tooltip) && ImGui.IsItemHovered())
            {
                ImGui.BeginTooltip();
                ImGui.TextUnformatted(tooltip);
                ImGui.EndTooltip();
            }
        }

        /// <summary>
        /// Resolves the node colors using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="background">The background</param>
        /// <param name="title">The title</param>
        /// <param name="outline">The outline</param>
        private static void ResolveNodeColors(SceneNodeKind kind, out Vector4F background, out Vector4F title,
            out Vector4F outline)
        {
            switch (kind)
            {
                case SceneNodeKind.EventStart:
                case SceneNodeKind.EventTick:
                case SceneNodeKind.EventInput:
                case SceneNodeKind.EventTrigger:
                    background = EditorTheme.WithAlpha(EditorTheme.Error, 0.18f);
                    title = EditorTheme.WithAlpha(EditorTheme.Error, 0.35f);
                    outline = EditorTheme.Error;
                    break;
                case SceneNodeKind.Action:
                    background = EditorTheme.WithAlpha(EditorTheme.Accent, 0.16f);
                    title = EditorTheme.WithAlpha(EditorTheme.Accent, 0.38f);
                    outline = EditorTheme.AccentHover;
                    break;
                case SceneNodeKind.Branch:
                case SceneNodeKind.Delay:
                    background = EditorTheme.WithAlpha(EditorTheme.Success, 0.16f);
                    title = EditorTheme.WithAlpha(EditorTheme.Success, 0.38f);
                    outline = EditorTheme.Success;
                    break;
                default:
                    background = EditorTheme.Panel;
                    title = EditorTheme.PanelAlt;
                    outline = EditorTheme.BorderStrong;
                    break;
            }
        }

        /// <summary>
        /// Lightens the color
        /// </summary>
        /// <param name="color">The color</param>
        /// <param name="amount">The amount</param>
        /// <returns>The vector</returns>
        private static Vector4F Lighten(Vector4F color, float amount)
        {
            return new Vector4F(
                MathF.Min(1f, color.X + amount),
                MathF.Min(1f, color.Y + amount),
                MathF.Min(1f, color.Z + amount),
                color.W);
        }

        /// <summary>
        /// Mutes the color
        /// </summary>
        /// <param name="color">The color</param>
        /// <param name="factor">The factor</param>
        /// <returns>The vector</returns>
        private static Vector4F Mute(Vector4F color, float factor)
        {
            return new Vector4F(color.X * factor, color.Y * factor, color.Z * factor, color.W);
        }
    }
}
