using System;
using System.Collections.Generic;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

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
        internal static readonly string NameWindow = $"{FontAwesome5.ProjectDiagram} Hierarchy";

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

        private static void RenderToolbar(EditorState editor)
        {
            ImGui.BeginDisabled(editor.IsPlaying);
            if (EditorUi.ToolbarButton(FontAwesome5.Plus, "Add empty"))
            {
                editor.CreateObject(SceneShapeKind.Empty);
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.Square, "Add rectangle"))
            {
                editor.CreateObject(SceneShapeKind.Rectangle);
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.Circle, "Add circle"))
            {
                editor.CreateObject(SceneShapeKind.Circle);
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.DrawPolygon, "Add triangle"))
            {
                editor.CreateObject(SceneShapeKind.Triangle);
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.Copy, "Duplicate selected", false, editor.GetSelectedObject() != null))
            {
                editor.DuplicateSelected();
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.Trash, "Delete selected", false, editor.GetSelectedObject() != null))
            {
                editor.DeleteSelected();
            }

            ImGui.EndDisabled();
        }

        private static void RenderObjects(EditorState editor, string filter)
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
                ImGui.TextDisabled("The scene is empty.");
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
                bool selected = editor.SelectedObjectId == sceneObject.Id;
                float rowWidth = ImGui.GetContentRegionAvail().X;
                float selectableWidth = MathF.Max(60f, rowWidth - 68f);
                if (ImGui.Selectable($"{icon} {sceneObject.Name}##{sceneObject.Id}", selected, ImGuiSelectableFlags.None, new Vector2F(selectableWidth, 0f)))
                {
                    editor.SelectObject(sceneObject.Id);
                    if (ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
                    {
                        editor.FrameSelected();
                    }
                }

                if (ImGui.BeginPopupContextItem("##ObjectContext"))
                {
                    if (ImGui.MenuItem("Duplicate"))
                    {
                        editor.SelectObject(sceneObject.Id);
                        editor.DuplicateSelected();
                    }

                    if (ImGui.MenuItem("Delete"))
                    {
                        editor.SelectObject(sceneObject.Id);
                        editor.DeleteSelected();
                    }

                    ImGui.Separator();
                    if (ImGui.MenuItem("Frame"))
                    {
                        editor.SelectObject(sceneObject.Id);
                        editor.FrameSelected();
                    }

                    ImGui.EndPopup();
                }

                ImGui.SameLine();
                string visibleIcon = sceneObject.Visible ? FontAwesome5.Eye : FontAwesome5.EyeSlash;
                if (EditorUi.ToolbarButton($"{visibleIcon}##Vis{sceneObject.Id}", sceneObject.Visible ? "Hide" : "Show", false, !editor.IsPlaying))
                {
                    editor.BeforeChange();
                    sceneObject.Visible = !sceneObject.Visible;
                }

                ImGui.SameLine();
                string lockIcon = sceneObject.Locked ? FontAwesome5.Lock : FontAwesome5.Unlock;
                if (EditorUi.ToolbarButton($"{lockIcon}##Lock{sceneObject.Id}", sceneObject.Locked ? "Unlock" : "Lock", false, !editor.IsPlaying))
                {
                    editor.BeforeChange();
                    sceneObject.Locked = !sceneObject.Locked;
                }

                ImGui.PopId();
            }
        }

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
