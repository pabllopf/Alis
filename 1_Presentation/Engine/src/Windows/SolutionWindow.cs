using System;
using System.Collections.Generic;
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
            List<SceneObject> ordered = new List<SceneObject>(editor.Scene.Objects);
            ordered.Sort((a, b) =>
            {
                int order = a.Order.CompareTo(b.Order);
                if (order != 0)
                {
                    return order;
                }

                return a.Id.CompareTo(b.Id);
            });

            if (ordered.Count == 0)
            {
                ImGui.TextDisabled(Loc.T("The scene is empty."));
                return;
            }

            for (int i = 0; i < ordered.Count; i++)
            {
                SceneObject sceneObject = ordered[i];
                if (!string.IsNullOrEmpty(filter) &&
                    sceneObject.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                ImGui.PushId(sceneObject.Id);
                string icon = GetShapeIcon(sceneObject.Shape);
                bool selected = editor.IsSelected(sceneObject.Id);
                float rowWidth = ImGui.GetContentRegionAvail().X;
                float selectableWidth = MathF.Max(60f, rowWidth - 68f);
                if (ImGui.Selectable($"{icon} {sceneObject.Name}##{sceneObject.Id}", selected, ImGuiSelectableFlags.None, new Vector2F(selectableWidth, 0f)))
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

                if (ImGui.BeginPopupContextItem("##ObjectContext"))
                {
                    GameObjectContextMenu.Render(SpaceWork, editor, sceneObject);
                    ImGui.EndPopup();
                }

                ImGui.SameLine();
                string visibleIcon = sceneObject.Visible ? FontAwesome5.Eye : FontAwesome5.EyeSlash;
                if (EditorUi.ToolbarButton($"{visibleIcon}##Vis{sceneObject.Id}", sceneObject.Visible ? Loc.T("Hide") : Loc.T("Show"), false, !editor.IsPlaying))
                {
                    editor.BeforeChange();
                    sceneObject.Visible = !sceneObject.Visible;
                }

                ImGui.SameLine();
                string lockIcon = sceneObject.Locked ? FontAwesome5.Lock : FontAwesome5.Unlock;
                if (EditorUi.ToolbarButton($"{lockIcon}##Lock{sceneObject.Id}", sceneObject.Locked ? Loc.T("Unlock") : Loc.T("Lock"), false, !editor.IsPlaying))
                {
                    editor.BeforeChange();
                    sceneObject.Locked = !sceneObject.Locked;
                }

                ImGui.PopId();
            }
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
