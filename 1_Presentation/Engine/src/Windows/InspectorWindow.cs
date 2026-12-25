using System;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

namespace Alis.App.Engine.Windows
{
    /// <summary>
    ///     The scene and object inspector window.
    /// </summary>
    public class InspectorWindow : IWindow
    {
        /// <summary>
        ///     The window name.
        /// </summary>
        public static readonly string NameWindow = $"{FontAwesome5.InfoCircle} Inspector";

        private readonly UiTextBuffer _sceneNameBuffer = new UiTextBuffer(128);
        private readonly UiTextBuffer _objectNameBuffer = new UiTextBuffer(128);
        private string _syncedSceneName;
        private int _syncedObjectId = -1;
        private string _syncedObjectName;

        /// <summary>
        ///     Initializes a new instance of the <see cref="InspectorWindow" /> class.
        /// </summary>
        public InspectorWindow(SpaceWork spaceWork) => SpaceWork = spaceWork;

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
        ///     Renders the inspector window.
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

            SceneObject selected = editor.GetSelectedObject();
            if (selected == null)
            {
                RenderSceneInspector(editor);
            }
            else
            {
                RenderObjectInspector(editor, selected);
            }

            ImGui.End();
        }

        private void RenderSceneInspector(EditorState editor)
        {
            EditorUi.Section("Scene");
            if (_syncedSceneName != editor.Scene.Name)
            {
                _sceneNameBuffer.Write(editor.Scene.Name);
                _syncedSceneName = editor.Scene.Name;
            }

            ImGui.SetNextItemWidth(-1f);
            bool nameChanged = _sceneNameBuffer.InputText("##SceneName", 128);
            if (ImGui.IsItemActivated())
            {
                editor.BeforeChange();
            }

            if (nameChanged)
            {
                editor.Scene.Name = _sceneNameBuffer.Text;
                _syncedSceneName = editor.Scene.Name;
            }

            Vector2F worldSize = editor.Scene.WorldSize;
            if (DragFloat2(editor, "World Size", ref worldSize, 1f, 16f, 100000f))
            {
                editor.Scene.WorldSize = worldSize;
            }

            Vector4F background = editor.Scene.BackgroundColor;
            if (EditorUi.ColorEdit("Background", ref background))
            {
                if (ImGui.IsItemActivated())
                {
                    editor.BeforeChange();
                }

                editor.Scene.BackgroundColor = background;
            }

            float gravity = editor.Scene.Gravity;
            if (DragFloat(editor, "Gravity", ref gravity, 1f, -10000f, 10000f))
            {
                editor.Scene.Gravity = gravity;
            }

            EditorUi.Section("Details");
            ImGui.Text($"Objects: {editor.Scene.Objects.Count}");
            ImGui.TextDisabled("Select an object in the Scene or Hierarchy to edit its properties.");

            ImGui.Spacing();
            if (ImGui.Button("Frame Scene"))
            {
                editor.FrameScene();
            }

            ImGui.SameLine();
            if (ImGui.Button("Load Sample Scene"))
            {
                editor.LoadSampleScene();
            }
        }

        private void RenderObjectInspector(EditorState editor, SceneObject selected)
        {
            if (_syncedObjectId != selected.Id || _syncedObjectName != selected.Name)
            {
                _objectNameBuffer.Write(selected.Name);
                _syncedObjectId = selected.Id;
                _syncedObjectName = selected.Name;
            }

            EditorUi.Section("Object");
            ImGui.SetNextItemWidth(-1f);
            bool nameChanged = _objectNameBuffer.InputText("##ObjectName", 128);
            if (ImGui.IsItemActivated())
            {
                editor.BeforeChange();
            }

            if (nameChanged)
            {
                selected.Name = _objectNameBuffer.Text;
                _syncedObjectName = selected.Name;
            }

            bool editingEnabled = !editor.IsPlaying;
            bool active = selected.Active;
            if (ImGui.Checkbox("Active", ref active))
            {
                editor.BeforeChange();
                selected.Active = active;
            }

            ImGui.SameLine();
            bool visible = selected.Visible;
            if (ImGui.Checkbox("Visible", ref visible))
            {
                editor.BeforeChange();
                selected.Visible = visible;
            }

            ImGui.SameLine();
            bool locked = selected.Locked;
            if (ImGui.Checkbox("Locked", ref locked))
            {
                editor.BeforeChange();
                selected.Locked = locked;
            }

            EditorUi.Section("Transform");
            Vector2F position = selected.Position;
            if (DragFloat2(editor, "Position", ref position, 1f, -100000f, 100000f))
            {
                selected.Position = position;
            }

            float rotation = selected.Rotation;
            if (DragFloat(editor, "Rotation", ref rotation, 1f, -36000f, 36000f))
            {
                selected.Rotation = rotation;
            }

            Vector2F scale = selected.Scale;
            if (DragFloat2(editor, "Scale", ref scale, 0.01f, 0.05f, 100f))
            {
                selected.Scale = scale;
            }

            if (ImGui.Button("Reset Transform"))
            {
                editor.BeforeChange();
                selected.Position = new Vector2F(0f, 0f);
                selected.Rotation = 0f;
                selected.Scale = new Vector2F(1f, 1f);
            }

            EditorUi.Section("Shape");
            string[] shapeNames = {"Rectangle", "Circle", "Triangle", "Capsule", "Empty"};
            int shapeIndex = (int) selected.Shape;
            if (ImGui.BeginCombo("Shape", shapeNames[Math.Clamp(shapeIndex, 0, shapeNames.Length - 1)]))
            {
                for (int i = 0; i < shapeNames.Length; i++)
                {
                    if (ImGui.Selectable(shapeNames[i], i == shapeIndex))
                    {
                        editor.BeforeChange();
                        selected.Shape = (SceneShapeKind) i;
                    }
                }

                ImGui.EndCombo();
            }

            Vector2F size = selected.Size;
            if (DragFloat2(editor, "Size", ref size, 1f, 1f, 100000f))
            {
                selected.Size = size;
            }

            Vector4F color = selected.Color;
            if (EditorUi.ColorEdit("Color", ref color))
            {
                if (ImGui.IsItemActivated())
                {
                    editor.BeforeChange();
                }

                selected.Color = color;
            }

            if (selected.Shape == SceneShapeKind.Rectangle || selected.Shape == SceneShapeKind.Capsule)
            {
                float cornerRadius = selected.CornerRadius;
                if (DragFloat(editor, "Corner Radius", ref cornerRadius, 0.5f, 0f, 1000f))
                {
                    selected.CornerRadius = cornerRadius;
                }
            }

            EditorUi.Section("Physics 2D");
            bool physicsEnabled = selected.PhysicsEnabled;
            if (ImGui.Checkbox("Physics Enabled", ref physicsEnabled))
            {
                editor.BeforeChange();
                selected.PhysicsEnabled = physicsEnabled;
            }

            ImGui.BeginDisabled(!selected.PhysicsEnabled);
            bool isStatic = selected.Static;
            if (ImGui.Checkbox("Static", ref isStatic))
            {
                editor.BeforeChange();
                selected.Static = isStatic;
            }

            Vector2F velocity = selected.Velocity;
            if (DragFloat2(editor, "Velocity", ref velocity, 1f, -100000f, 100000f))
            {
                selected.Velocity = velocity;
            }

            float angularVelocity = selected.AngularVelocity;
            if (DragFloat(editor, "Angular Velocity", ref angularVelocity, 1f, -36000f, 36000f))
            {
                selected.AngularVelocity = angularVelocity;
            }

            float gravityScale = selected.GravityScale;
            if (DragFloat(editor, "Gravity Scale", ref gravityScale, 0.01f, -100f, 100f))
            {
                selected.GravityScale = gravityScale;
            }

            float restitution = selected.Restitution;
            if (DragFloat(editor, "Restitution", ref restitution, 0.01f, 0f, 1f))
            {
                selected.Restitution = restitution;
            }

            float friction = selected.Friction;
            if (DragFloat(editor, "Friction", ref friction, 0.01f, 0f, 1f))
            {
                selected.Friction = friction;
            }

            ImGui.EndDisabled();

            EditorUi.Section("Order");
            int layer = selected.Layer;
            if (ImGui.DragInt("Layer", ref layer, 0.1f, -1000, 1000))
            {
                if (ImGui.IsItemActivated())
                {
                    editor.BeforeChange();
                }

                selected.Layer = layer;
            }

            int order = selected.Order;
            if (ImGui.DragInt("Order", ref order, 0.1f, -10000, 10000))
            {
                if (ImGui.IsItemActivated())
                {
                    editor.BeforeChange();
                }

                selected.Order = order;
            }

            ImGui.Spacing();
            ImGui.BeginDisabled(!editingEnabled);
            if (ImGui.Button("Duplicate"))
            {
                editor.DuplicateSelected();
            }

            ImGui.SameLine();
            if (ImGui.Button("Delete"))
            {
                editor.DeleteSelected();
                return;
            }

            ImGui.EndDisabled();

            ImGui.SameLine();
            if (ImGui.Button("Frame"))
            {
                editor.FrameSelected();
            }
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
    }
}
