using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

using Alis.Core.Aspect.Data.Localization;

namespace Alis.App.Engine.Windows
{
    /// <summary>
    ///     The scene hierarchy window.
    /// </summary>
    public class SolutionWindow : IWindow
    {
        /// <summary>
        ///     The window name.
        /// </summary>
        internal static string NameWindow => $"{FontAwesome5.ProjectDiagram} {Loc.T("Hierarchy")}###HierarchyWindow";

        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _searchBuffer = new UiTextBuffer(128);
        /// <summary>Objects whose hierarchy subtrees are collapsed.</summary>
        private readonly HashSet<int> _collapsedObjects = new HashSet<int>();
        /// <summary>Whether the active scene root row is collapsed in the hierarchy.</summary>
        private bool _sceneRootCollapsed;
        /// <summary>ImGui drag-drop payload type for hierarchy drag and drop.</summary>
        internal const string HierarchyPayloadType = "ALIS_HIERARCHY_OBJECT";

        /// <summary>Gets or sets whether the scene root row is collapsed; used by tests.</summary>
        internal bool SceneRootCollapsed
        {
            get => _sceneRootCollapsed;
            set => _sceneRootCollapsed = value;
        }

        /// <summary>
        ///     Initializes a new instance of the <see cref="SolutionWindow" /> class.
        /// </summary>
        public SolutionWindow(SpaceWork spaceWork) => SpaceWork = spaceWork;

        /// <summary>
        ///     Gets the space work.
        /// </summary>
        public SpaceWork SpaceWork { get; }

        /// <summary>
        ///     Initializes this instance.
        /// </summary>
        public void Initialize()
        {
        }

        /// <summary>
        ///     Starts this instance.
        /// </summary>
        public void Start()
        {
        }

        /// <summary>
        ///     Renders the hierarchy window.
        /// </summary>
        public void Render()
        {
            ImGui.Begin(NameWindow, ImGuiWindowFlags.NoCollapse);
            EditorState editor = SpaceWork?.Editor;
            if (editor == null)
            {
                ImGui.End();
                return;
            }

            RenderToolbar(editor);

            ImGui.SetNextItemWidth(-1f);
            _searchBuffer.InputText("##HierarchySearch", 128, ImGuiInputTextFlags.None);
            string filter = _searchBuffer.Text.Trim();
            ImGui.Separator();
            ImGui.TextDisabled(Loc.T("Name"));

            ImGui.BeginChild("##HierarchyList", ImGui.GetContentRegionAvail(), false, ImGuiWindowFlags.HorizontalScrollbar);
            RenderObjects(editor, filter);
            ImGui.EndChild();
            ImGui.End();
        }

        /// <summary>
        /// Renders the toolbar using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        private static void RenderToolbar(EditorState editor)
        {
            ImGui.BeginDisabled(editor.IsPlaying);
            if (EditorUi.ToolbarButton(FontAwesome5.Plus, Loc.T("Add empty")))
            {
                editor.CreateObject(SceneShapeKind.Empty);
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.Square, Loc.T("Add rectangle")))
            {
                editor.CreateObject(SceneShapeKind.Rectangle);
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.Circle, Loc.T("Add circle")))
            {
                editor.CreateObject(SceneShapeKind.Circle);
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.DrawPolygon, Loc.T("Add triangle")))
            {
                editor.CreateObject(SceneShapeKind.Triangle);
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.Copy, Loc.T("Duplicate selected"), false, editor.GetSelectedObject() != null))
            {
                editor.DuplicateSelected();
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.Trash, Loc.T("Delete selected"), false, editor.GetSelectedObject() != null))
            {
                editor.DeleteSelected();
            }

            ImGui.EndDisabled();
        }

        /// <summary>
        /// Renders the objects using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="filter">The filter</param>
        private void RenderObjects(EditorState editor, string filter)
        {
            List<SceneObject> roots = SceneHierarchy.GetRoots(editor.Scene);
            bool filtering = !string.IsNullOrEmpty(filter);
            HashSet<int> filterMatches = null;
            if (filtering)
            {
                filterMatches = new HashSet<int>();
                for (int i = 0; i < editor.Scene.Objects.Count; i++)
                {
                    SceneObject candidate = editor.Scene.Objects[i];
                    if (candidate == null)
                    {
                        continue;
                    }

                    bool matches = candidate.Name != null &&
                                   candidate.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!matches)
                    {
                        for (int a = 0; a < editor.Scene.Objects.Count; a++)
                        {
                            SceneObject ancestor = editor.Scene.Objects[a];
                            if (ancestor != null && ancestor.Id != candidate.Id &&
                                ancestor.Name != null &&
                                ancestor.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 &&
                                SceneHierarchy.HasAncestor(editor.Scene, candidate, ancestor.Id))
                            {
                                matches = true;
                                break;
                            }
                        }
                    }

                    if (matches)
                    {
                        for (int a = 0; a < editor.Scene.Objects.Count; a++)
                        {
                            SceneObject ancestor = editor.Scene.Objects[a];
                            if (ancestor != null &&
                                (ancestor.Id == candidate.Id || SceneHierarchy.HasAncestor(editor.Scene, candidate, ancestor.Id)))
                            {
                                filterMatches.Add(ancestor.Id);
                            }
                        }
                    }
                }
            }

            bool sceneExpanded = RenderSceneRootRow(editor, filtering);
            if (!sceneExpanded)
            {
                return;
            }

            if (roots.Count == 0)
            {
                RenderIndentedEmptyMessage(Loc.T("The scene is empty."));
                return;
            }

            bool rendered = false;
            for (int i = 0; i < roots.Count; i++)
            {
                rendered |= RenderObjectNode(editor, roots[i], filterMatches, 1, filtering);
            }

            if (!rendered && filtering)
            {
                RenderIndentedEmptyMessage(Loc.T("No matching objects."));
            }
        }

        /// <summary>Renders the Unity-style scene root row with its scene cube glyph and foldout.</summary>
        private bool RenderSceneRootRow(EditorState editor, bool filtering)
        {
            bool collapsed = _sceneRootCollapsed && !filtering;
            const float iconWidth = 16f;
            ImGui.PushId("HierarchySceneRoot");

            if (ImGui.ArrowButton("##HierarchySceneExpand", collapsed ? ImGuiDir.Right : ImGuiDir.Down) && !filtering)
            {
                _sceneRootCollapsed = !_sceneRootCollapsed;
                collapsed = _sceneRootCollapsed;
            }

            ImGui.SameLine(0f, 4f);
            Vector2F iconMin = ImGui.GetCursorScreenPos();
            float frameHeight = ImGui.GetFrameHeight();
            Vector2F iconMax = new Vector2F(iconMin.X + iconWidth, iconMin.Y + frameHeight);
            ImGui.Dummy(new Vector2F(iconWidth, frameHeight));
            string sceneName = string.IsNullOrWhiteSpace(editor.Scene.Name) ? Loc.T("Untitled Scene") : editor.Scene.Name;
            GameObjectIcons.Draw(ImGui.GetWindowDrawList(), SceneObjectIcon.Cube,
                new Vector2F(iconMin.X + 1f, iconMin.Y + 2f),
                new Vector2F(iconMax.X - 1f, iconMax.Y - 2f),
                EditorTheme.TextPrimary);

            ImGui.SameLine(0f, 4f);
            float available = MathF.Max(80f, ImGui.GetContentRegionAvail().X);
            if (ImGui.Selectable($"{sceneName}##HierarchySceneName", false, ImGuiSelectableFlags.None,
                    new Vector2F(available, 0f)) && !filtering)
            {
                _sceneRootCollapsed = !_sceneRootCollapsed;
                collapsed = _sceneRootCollapsed;
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip(sceneName);
            }

            ImGui.PopId();
            return !collapsed;
        }

        /// <summary>Renders an indented empty-state message below the scene root row.</summary>
        private static void RenderIndentedEmptyMessage(string message)
        {
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + 22f);
            ImGui.TextDisabled(message);
        }

        /// <summary>Renders one hierarchy row and its children recursively.</summary>
        private bool RenderObjectNode(EditorState editor, SceneObject sceneObject, HashSet<int> filterMatches,
            int depth, bool forceExpanded)
        {
            if (sceneObject == null || (filterMatches != null && !filterMatches.Contains(sceneObject.Id)))
            {
                return false;
            }

            List<SceneObject> children = SceneHierarchy.GetChildren(editor.Scene, sceneObject.Id);
            bool hasChildren = children.Count > 0;
            bool collapsed = !forceExpanded && _collapsedObjects.Contains(sceneObject.Id);
            float baseX = ImGui.GetCursorPosX();
            const float arrowWidth = 18f;
            const float indentWidth = 14f;
            ImGui.SetCursorPosX(baseX + depth * indentWidth);
            ImGui.PushId(sceneObject.Id);

            if (hasChildren)
            {
                if (ImGui.ArrowButton($"##HierarchyExpand{sceneObject.Id}",
                        collapsed ? ImGuiDir.Right : ImGuiDir.Down))
                {
                    if (!_collapsedObjects.Add(sceneObject.Id))
                    {
                        _collapsedObjects.Remove(sceneObject.Id);
                    }
                }
            }
            else
            {
                ImGui.Dummy(new Vector2F(arrowWidth, ImGui.GetFrameHeight()));
            }

            ImGui.SameLine(0f, 4f);
            string icon = sceneObject.Icon == SceneObjectIcon.Auto
                ? GetShapeIcon(sceneObject.Shape)
                : GameObjectIcons.GetGlyph(sceneObject.Icon);
            bool selected = editor.IsSelected(sceneObject.Id);
            bool activeInHierarchy = SceneHierarchy.IsActiveInHierarchy(editor.Scene, sceneObject);
            if (!activeInHierarchy)
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextMuted);
            }

            float rowWidth = ImGui.GetContentRegionAvail().X;
            float selectableWidth = MathF.Max(60f, rowWidth - 68f);
            if (ImGui.Selectable($"{icon} {sceneObject.Name}##{sceneObject.Id}", selected, ImGuiSelectableFlags.None,
                    new Vector2F(selectableWidth, 0f)))
            {
                ImGuiIoPtr io = ImGui.GetIo();
                bool additive = io.KeyCtrl || io.KeySuper || io.KeyShift;
                if (additive)
                {
                    editor.ToggleSelection(sceneObject.Id);
                }
                else
                {
                    SelectHierarchyObject(editor, sceneObject);
                    if (ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
                    {
                        editor.FrameSelected();
                    }
                }
            }

            if (!activeInHierarchy)
            {
                ImGui.PopStyleColor();
            }

            if (ImGui.BeginPopupContextItem("##ObjectContext"))
            {
                GameObjectContextMenu.Render(SpaceWork, editor, sceneObject);
                ImGui.EndPopup();
            }

            RenderHierarchyDragDrop(editor, sceneObject);

            ImGui.SameLine();
            string visibleIcon = sceneObject.Visible ? FontAwesome5.Eye : FontAwesome5.EyeSlash;
            if (EditorUi.ToolbarButton($"{visibleIcon}##Vis{sceneObject.Id}",
                    sceneObject.Visible ? Loc.T("Hide") : Loc.T("Show"), false, !editor.IsPlaying))
            {
                editor.BeforeChange();
                sceneObject.Visible = !sceneObject.Visible;
            }

            ImGui.SameLine();
            string lockIcon = sceneObject.Locked ? FontAwesome5.Lock : FontAwesome5.Unlock;
            if (EditorUi.ToolbarButton($"{lockIcon}##Lock{sceneObject.Id}",
                    sceneObject.Locked ? Loc.T("Unlock") : Loc.T("Lock"), false, !editor.IsPlaying))
            {
                editor.BeforeChange();
                sceneObject.Locked = !sceneObject.Locked;
            }

            ImGui.PopId();

            if (hasChildren && !collapsed)
            {
                for (int i = 0; i < children.Count; i++)
                {
                    RenderObjectNode(editor, children[i], filterMatches, depth + 1, forceExpanded);
                }
            }

            return true;
        }

        /// <summary>Allows dragging hierarchy objects onto other objects to parent them.</summary>
        private static void RenderHierarchyDragDrop(EditorState editor, SceneObject sceneObject)
        {
            if (editor == null || sceneObject == null || editor.IsPlaying)
            {
                return;
            }

            if (ImGui.BeginDragDropSource())
            {
                try
                {
                    IntPtr data = Marshal.AllocHGlobal(sizeof(int));
                    try
                    {
                        Marshal.WriteInt32(data, sceneObject.Id);
                        ImGui.SetDragDropPayload(HierarchyPayloadType, data, sizeof(int));
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(data);
                    }

                    ImGui.TextUnformatted(sceneObject.Name);
                }
                finally
                {
                    ImGui.EndDragDropSource();
                }
            }

            if (!ImGui.BeginDragDropTarget())
            {
                return;
            }

            try
            {
                ImGuiPayload payload = ImGui.AcceptDragDropPayload(HierarchyPayloadType,
                    ImGuiDragDropFlags.AcceptBeforeDelivery | ImGuiDragDropFlags.AcceptNoDrawDefaultRect);
                if (payload.Data == IntPtr.Zero || payload.DataSize < sizeof(int))
                {
                    return;
                }

                int draggedId = Marshal.ReadInt32(payload.Data);
                if (payload.Delivery != 0 && draggedId != sceneObject.Id)
                {
                    SceneObject dragged = editor.Scene.FindObject(draggedId);
                    if (dragged != null)
                    {
                        editor.SetParent(dragged, sceneObject, true);
                    }
                }
            }
            finally
            {
                ImGui.EndDragDropTarget();
            }
        }

        /// <summary>
        ///     Clears the hierarchy filter, expands ancestors and selects the requested scene object.
        /// </summary>
        public bool RevealObject(EditorState editor, int objectId)
        {
            if (editor?.Scene == null)
            {
                return false;
            }

            SceneObject sceneObject = editor.Scene.FindObject(objectId);
            if (sceneObject == null)
            {
                return false;
            }

            _searchBuffer.Write(string.Empty);
            _sceneRootCollapsed = false;
            int parentId = sceneObject.ParentId;
            int guard = 0;
            while (parentId != 0 && guard++ < 1024)
            {
                _collapsedObjects.Remove(parentId);
                SceneObject parent = editor.Scene.FindObject(parentId);
                if (parent == null)
                {
                    break;
                }

                parentId = parent.ParentId;
            }

            _collapsedObjects.Remove(sceneObject.Id);
            SelectHierarchyObject(editor, sceneObject);
            return true;
        }

        /// <summary>Selects a hierarchy object and reveals its Inspector components.</summary>
        internal void SelectHierarchyObject(EditorState editor, SceneObject sceneObject)
        {
            if (editor == null || sceneObject == null)
            {
                return;
            }

            editor.SelectObject(sceneObject.Id);
            editor.SetStatus(Loc.F("Selected {0}", sceneObject.Name));
            RevealInspectorIfHidden();
        }

        /// <summary>Shows and focuses the Inspector when a hierarchy object is selected.</summary>
        private void RevealInspectorIfHidden()
        {
            if (SpaceWork?.ToolWindows == null)
            {
                return;
            }

            if (!SpaceWork.ToolWindows.IsVisible(EditorToolWindowId.Inspector))
            {
                SpaceWork.ToolWindows.ShowAndFocus(EditorToolWindowId.Inspector);
            }
        }

        /// <summary>
        /// Gets the shape icon using the specified shape
        /// </summary>
        /// <param name="shape">The shape</param>
        /// <returns>The string</returns>
        private static string GetShapeIcon(SceneShapeKind shape)
        {
            switch (shape)
            {
                case SceneShapeKind.Circle:
                    return FontAwesome5.Circle;
                case SceneShapeKind.Triangle:
                    return FontAwesome5.CaretUp;
                case SceneShapeKind.Capsule:
                    return FontAwesome5.Shapes;
                case SceneShapeKind.Empty:
                    return FontAwesome5.Plus;
                case SceneShapeKind.Line:
                    return FontAwesome5.Minus;
                case SceneShapeKind.Polygon:
                    return FontAwesome5.VectorSquare;
                case SceneShapeKind.Text:
                    return FontAwesome5.Font;
                default:
                    return FontAwesome5.Square;
            }
        }
    }
}
