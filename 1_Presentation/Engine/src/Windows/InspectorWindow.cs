using System;
using System.Collections.Generic;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Audio;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

using Alis.Core.Aspect.Data.Localization;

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
        public static string NameWindow => $"{FontAwesome5.InfoCircle} {Loc.T("Inspector")}###InspectorWindow";

        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _sceneNameBuffer = new UiTextBuffer(128);
        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _objectNameBuffer = new UiTextBuffer(128);
        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _texturePathBuffer = new UiTextBuffer(256);
        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _textBuffer = new UiTextBuffer(256);
        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _clipNameBuffer = new UiTextBuffer(128);
        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _audioClipNameBuffer = new UiTextBuffer(128);
        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _audioResourceBuffer = new UiTextBuffer(256);
        /// <summary>
        /// The audio bus names
        /// </summary>
        private readonly string[] _audioBusNames = {"Master", "Music", "Ambience", "Effects", "Voices"};
        /// <summary>
        /// The node script
        /// </summary>
        private static readonly SceneComponentKind[] ComponentCatalog =
        {
            SceneComponentKind.Renderer,
            SceneComponentKind.Physics2D,
            SceneComponentKind.Animator,
            SceneComponentKind.AudioSource,
            SceneComponentKind.GameplayBehavior,
            SceneComponentKind.NodeScript
        };
        /// <summary>
        /// The behavior kind names
        /// </summary>
        private static readonly string[] BehaviorKindNames = {"Player Controller", "Patrol", "Rotator", "Follow Target", "Oscillator", "Trigger Actions"};
        /// <summary>
        /// The action kind names
        /// </summary>
        private static readonly string[] ActionKindNames = {"Play Audio", "Play Animation", "Set Velocity", "Apply Impulse", "Set Active", "Destroy"};
        /// <summary>
        /// The synced scene name
        /// </summary>
        private string _syncedSceneName;
        /// <summary>
        /// The synced object id
        /// </summary>
        private int _syncedObjectId = -1;
        /// <summary>
        /// The synced object name
        /// </summary>
        private string _syncedObjectName;
        /// <summary>
        /// The synced texture path
        /// </summary>
        private string _syncedTexturePath;
        /// <summary>
        /// The synced text
        /// </summary>
        private string _syncedText;
        /// <summary>
        /// The joint target id
        /// </summary>
        private int _jointTargetId;
        /// <summary>
        /// The synced clip id
        /// </summary>
        private int _syncedClipId = -1;
        /// <summary>
        /// The synced clip name
        /// </summary>
        private string _syncedClipName;
        /// <summary>
        /// The synced audio clip id
        /// </summary>
        private int _syncedAudioClipId = -1;
        /// <summary>
        /// The synced audio clip name
        /// </summary>
        private string _syncedAudioClipName;
        /// <summary>
        /// The synced audio resource
        /// </summary>
        private string _syncedAudioResource;
        /// <summary>
        /// The empty
        /// </summary>
        private string _newCustomComponentName = string.Empty;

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

        /// <summary>
        /// Renders the scene inspector using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        private void RenderSceneInspector(EditorState editor)
        {
            EditorUi.Section(Loc.T("Scene"));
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
            if (DragFloat2(editor, Loc.T("World Size"), ref worldSize, 1f, 16f, 100000f))
            {
                editor.Scene.WorldSize = worldSize;
            }

            Vector4F background = editor.Scene.BackgroundColor;
            if (EditorUi.ColorEdit(Loc.T("Background"), ref background))
            {
                if (ImGui.IsItemActivated())
                {
                    editor.BeforeChange();
                }

                editor.Scene.BackgroundColor = background;
            }

            float gravity = editor.Scene.Gravity;
            if (DragFloat(editor, Loc.T("Gravity"), ref gravity, 1f, -10000f, 10000f))
            {
                editor.Scene.Gravity = gravity;
            }

            Vector2F listener = editor.Scene.AudioListenerPosition;
            if (DragFloat2(editor, Loc.T("Audio Listener"), ref listener, 1f, -100000f, 100000f))
            {
                editor.Scene.AudioListenerPosition = listener;
            }

            EditorUi.Section(Loc.T("Gameplay Camera"));
            SceneCamera2D camera = editor.Scene.Camera;
            if (camera == null)
            {
                camera = new SceneCamera2D();
                editor.Scene.Camera = camera;
            }

            bool cameraEnabled = camera.Enabled;
            if (ImGui.Checkbox(Loc.T("Camera Enabled"), ref cameraEnabled))
            {
                editor.BeforeChange();
                camera.Enabled = cameraEnabled;
            }

            Vector2F cameraPosition = camera.Position;
            if (DragFloat2(editor, Loc.T("Camera Position"), ref cameraPosition, 1f, -100000f, 100000f))
            {
                camera.Position = cameraPosition;
            }

            float cameraZoom = camera.Zoom;
            if (DragFloat(editor, Loc.T("Camera Zoom"), ref cameraZoom, 0.01f, 0.05f, 16f))
            {
                camera.Zoom = cameraZoom;
            }

            string followLabel = Loc.T("None");
            for (int i = 0; i < editor.Scene.Objects.Count; i++)
            {
                if (editor.Scene.Objects[i].Id == camera.FollowObjectId)
                {
                    followLabel = editor.Scene.Objects[i].Name;
                    break;
                }
            }

            if (ImGui.BeginCombo(Loc.T("Camera Follow"), followLabel))
            {
                if (ImGui.Selectable(Loc.T("None"), camera.FollowObjectId == 0))
                {
                    editor.BeforeChange();
                    camera.FollowObjectId = 0;
                }

                for (int i = 0; i < editor.Scene.Objects.Count; i++)
                {
                    SceneObject candidate = editor.Scene.Objects[i];
                    if (ImGui.Selectable(candidate.Name, candidate.Id == camera.FollowObjectId))
                    {
                        editor.BeforeChange();
                        camera.FollowObjectId = candidate.Id;
                    }
                }

                ImGui.EndCombo();
            }

            Vector2F followOffset = camera.FollowOffset;
            if (DragFloat2(editor, Loc.T("Camera Offset"), ref followOffset, 1f, -100000f, 100000f))
            {
                camera.FollowOffset = followOffset;
            }

            float smoothing = camera.Smoothing;
            if (DragFloat(editor, Loc.T("Camera Smoothing"), ref smoothing, 0.1f, 0f, 50f))
            {
                camera.Smoothing = smoothing;
            }

            bool clampCamera = camera.ClampToWorld;
            if (ImGui.Checkbox(Loc.T("Clamp Camera"), ref clampCamera))
            {
                editor.BeforeChange();
                camera.ClampToWorld = clampCamera;
            }

            EditorUi.Section(Loc.T("Details"));
            ImGui.Text(Loc.F("Objects: {0}", editor.Scene.Objects.Count));
            ImGui.Text(Loc.F("Joints: {0}", editor.Scene.Joints.Count));
            ImGui.Text(Loc.F("Animation Clips: {0}", editor.Scene.AnimationClips.Count));
            ImGui.Text(Loc.F("Audio Clips: {0}", editor.Scene.AudioClips.Count));
            ImGui.TextDisabled(Loc.T("Select an object in the Scene or Hierarchy to edit its properties."));

            ImGui.Spacing();
            if (ImGui.Button(Loc.T("Frame Scene")))
            {
                editor.FrameScene();
            }

            if (EngineBuildInfo.IsDebugBuild)
            {
                ImGui.SameLine();
                if (ImGui.Button(Loc.T("Load Sample Scene")))
                {
                    editor.LoadSampleScene();
                }
            }
        }

        /// <summary>
        /// Renders the object inspector using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="selected">The selected</param>
        private void RenderObjectInspector(EditorState editor, SceneObject selected)
        {
            if (_syncedObjectId != selected.Id || _syncedObjectName != selected.Name)
            {
                _objectNameBuffer.Write(selected.Name);
                _syncedObjectId = selected.Id;
                _syncedObjectName = selected.Name;
            }

            if (_syncedTexturePath != selected.TexturePath)
            {
                _texturePathBuffer.Write(selected.TexturePath ?? string.Empty);
                _syncedTexturePath = selected.TexturePath ?? string.Empty;
            }

            if (_syncedText != selected.Text)
            {
                _textBuffer.Write(selected.Text ?? string.Empty);
                _syncedText = selected.Text ?? string.Empty;
            }

            EditorUi.Section(Loc.T("Object"));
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
            if (ImGui.Checkbox(Loc.T("Active"), ref active))
            {
                editor.BeforeChange();
                selected.Active = active;
            }

            ImGui.SameLine();
            bool visible = selected.Visible;
            if (ImGui.Checkbox(Loc.T("Visible"), ref visible))
            {
                editor.BeforeChange();
                selected.Visible = visible;
            }

            ImGui.SameLine();
            bool locked = selected.Locked;
            if (ImGui.Checkbox(Loc.T("Locked"), ref locked))
            {
                editor.BeforeChange();
                selected.Locked = locked;
            }

            EditorUi.Section(Loc.T("Transform"));
            Vector2F position = selected.Position;
            if (DragFloat2(editor, Loc.T("Position"), ref position, 1f, -100000f, 100000f))
            {
                selected.Position = position;
            }

            float rotation = selected.Rotation;
            if (DragFloat(editor, Loc.T("Rotation"), ref rotation, 1f, -36000f, 36000f))
            {
                selected.Rotation = rotation;
            }

            Vector2F scale = selected.Scale;
            if (DragFloat2(editor, Loc.T("Scale"), ref scale, 0.01f, 0.05f, 100f))
            {
                selected.Scale = scale;
            }

            if (ImGui.Button(Loc.T("Reset Transform")))
            {
                editor.BeforeChange();
                selected.Position = new Vector2F(0f, 0f);
                selected.Rotation = 0f;
                selected.Scale = new Vector2F(1f, 1f);
            }

            RenderComponentsSection(editor, selected);

            if (selected.HasComponent(SceneComponentKind.Renderer))
            {
                EditorUi.Section(Loc.T("Shape"));
                string[] shapeNames = {"Rectangle", "Circle", "Triangle", "Capsule", "Empty", "Line", "Polygon", "Text"};
                int shapeIndex = (int) selected.Shape;
                if (ImGui.BeginCombo(Loc.T("Shape"), Loc.T(shapeNames[Math.Clamp(shapeIndex, 0, shapeNames.Length - 1)])))
                {
                    for (int i = 0; i < shapeNames.Length; i++)
                    {
                        if (ImGui.Selectable(Loc.T(shapeNames[i]), i == shapeIndex))
                        {
                            editor.BeforeChange();
                            selected.Shape = (SceneShapeKind) i;
                        }
                    }

                    ImGui.EndCombo();
                }

                Vector2F size = selected.Size;
                if (DragFloat2(editor, Loc.T("Size"), ref size, 1f, 1f, 100000f))
                {
                    selected.Size = size;
                }

                Vector4F color = selected.Color;
                if (EditorUi.ColorEdit(Loc.T("Color"), ref color))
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
                    if (DragFloat(editor, Loc.T("Corner Radius"), ref cornerRadius, 0.5f, 0f, 1000f))
                    {
                        selected.CornerRadius = cornerRadius;
                    }
                }

                if (selected.Shape == SceneShapeKind.Line)
                {
                    float thickness = selected.LineThickness;
                    if (DragFloat(editor, Loc.T("Thickness"), ref thickness, 0.1f, 0.5f, 500f))
                    {
                        selected.LineThickness = thickness;
                    }
                }

                if (selected.Shape == SceneShapeKind.Polygon)
                {
                    int sides = selected.PolygonSides;
                    if (ImGui.DragInt(Loc.T("Sides"), ref sides, 0.1f, 3, 64))
                    {
                        if (ImGui.IsItemActivated())
                        {
                            editor.BeforeChange();
                        }

                        selected.PolygonSides = Math.Clamp(sides, 3, 64);
                    }
                }

                if (selected.Shape == SceneShapeKind.Text)
                {
                    ImGui.SetNextItemWidth(-1f);
                    bool textChanged = _textBuffer.InputText("##TextContent", 256);
                    if (ImGui.IsItemActivated())
                    {
                        editor.BeforeChange();
                    }

                    if (textChanged)
                    {
                        selected.Text = _textBuffer.Text;
                        _syncedText = selected.Text;
                    }

                    float fontSize = selected.FontSize;
                    if (DragFloat(editor, Loc.T("Font Size"), ref fontSize, 0.5f, 4f, 400f))
                    {
                        selected.FontSize = fontSize;
                    }
                }

                if (selected.Shape != SceneShapeKind.Empty && selected.Shape != SceneShapeKind.Line && selected.Shape != SceneShapeKind.Text)
                {
                    EditorUi.Section(Loc.T("Sprite / Texture"));
                    ImGui.SetNextItemWidth(-1f);
                    bool pathChanged = _texturePathBuffer.InputText("##TexturePath", 256);
                    if (ImGui.IsItemActivated())
                    {
                        editor.BeforeChange();
                    }

                    if (pathChanged)
                    {
                        selected.TexturePath = _texturePathBuffer.Text;
                        _syncedTexturePath = selected.TexturePath;
                    }

                    int columns = selected.SpriteColumns;
                    if (ImGui.DragInt(Loc.T("Sheet Columns"), ref columns, 0.1f, 1, 64))
                    {
                        if (ImGui.IsItemActivated())
                        {
                            editor.BeforeChange();
                        }

                        selected.SpriteColumns = Math.Max(1, columns);
                    }

                    int rows = selected.SpriteRows;
                    if (ImGui.DragInt(Loc.T("Sheet Rows"), ref rows, 0.1f, 1, 64))
                    {
                        if (ImGui.IsItemActivated())
                        {
                            editor.BeforeChange();
                        }

                        selected.SpriteRows = Math.Max(1, rows);
                    }

                    int frame = selected.SpriteFrame;
                    if (ImGui.DragInt(Loc.T("Sheet Frame"), ref frame, 0.1f, 0, 4095))
                    {
                        if (ImGui.IsItemActivated())
                        {
                            editor.BeforeChange();
                        }

                        selected.SpriteFrame = Math.Max(0, frame);
                    }

                    bool flipX = selected.FlipX;
                    if (ImGui.Checkbox(Loc.T("Flip X"), ref flipX))
                    {
                        editor.BeforeChange();
                        selected.FlipX = flipX;
                    }

                    ImGui.SameLine();
                    bool flipY = selected.FlipY;
                    if (ImGui.Checkbox(Loc.T("Flip Y"), ref flipY))
                    {
                        editor.BeforeChange();
                        selected.FlipY = flipY;
                    }
                }

            }

            if (selected.HasComponent(SceneComponentKind.Animator))
            {
                RenderAnimatorSection(editor, selected);
            }

            if (selected.HasComponent(SceneComponentKind.AudioSource))
            {
                RenderAudioSection(editor, selected);
            }

            if (selected.HasComponent(SceneComponentKind.GameplayBehavior))
            {
                RenderGameplaySection(editor, selected);
            }

            if (selected.HasComponent(SceneComponentKind.NodeScript))
            {
                RenderNodeScriptSection(editor, selected);
            }

            if (selected.HasComponent(SceneComponentKind.Physics2D))
            {
                EditorUi.Section(Loc.T("Physics 2D"));
                bool physicsEnabled = selected.PhysicsEnabled;
                if (ImGui.Checkbox(Loc.T("Physics Enabled"), ref physicsEnabled))
                {
                    editor.BeforeChange();
                    selected.PhysicsEnabled = physicsEnabled;
                }

                ImGui.BeginDisabled(!selected.PhysicsEnabled);
                bool isStatic = selected.Static;
                if (ImGui.Checkbox(Loc.T("Static"), ref isStatic))
                {
                    editor.BeforeChange();
                    selected.Static = isStatic;
                }

                ImGui.SameLine();
                bool isTrigger = selected.IsTrigger;
                if (ImGui.Checkbox(Loc.T("Trigger"), ref isTrigger))
                {
                    editor.BeforeChange();
                    selected.IsTrigger = isTrigger;
                }

                ImGui.SameLine();
                bool fixedRotation = selected.FixedRotation;
                if (ImGui.Checkbox(Loc.T("Fixed Rotation"), ref fixedRotation))
                {
                    editor.BeforeChange();
                    selected.FixedRotation = fixedRotation;
                }

                float density = selected.Density;
                if (DragFloat(editor, Loc.T("Density"), ref density, 0.01f, 0.0001f, 1000f))
                {
                    selected.Density = density;
                }

                Vector2F velocity = selected.Velocity;
                if (DragFloat2(editor, Loc.T("Velocity"), ref velocity, 1f, -100000f, 100000f))
                {
                    selected.Velocity = velocity;
                }

                float angularVelocity = selected.AngularVelocity;
                if (DragFloat(editor, Loc.T("Angular Velocity"), ref angularVelocity, 1f, -36000f, 36000f))
                {
                    selected.AngularVelocity = angularVelocity;
                }

                float gravityScale = selected.GravityScale;
                if (DragFloat(editor, Loc.T("Gravity Scale"), ref gravityScale, 0.01f, -100f, 100f))
                {
                    selected.GravityScale = gravityScale;
                }

                float restitution = selected.Restitution;
                if (DragFloat(editor, Loc.T("Restitution"), ref restitution, 0.01f, 0f, 1f))
                {
                    selected.Restitution = restitution;
                }

                float friction = selected.Friction;
                if (DragFloat(editor, Loc.T("Friction"), ref friction, 0.01f, 0f, 1f))
                {
                    selected.Friction = friction;
                }

                ImGui.EndDisabled();

                RenderJointsSection(editor, selected, editingEnabled);

            }

            EditorUi.Section(Loc.T("Order"));
            SceneSortingLayer currentSortingLayer = editor.Scene.FindSortingLayer(selected.SortingLayerId);
            string sortingLayerLabel = currentSortingLayer != null
                ? currentSortingLayer.Name
                : Loc.T("Default") + " (" + selected.SortingLayerId + ")";
            if (ImGui.BeginCombo(Loc.T("Sorting Layer"), sortingLayerLabel))
            {
                if (editor.Scene.SortingLayers != null)
                {
                    for (int i = 0; i < editor.Scene.SortingLayers.Count; i++)
                    {
                        SceneSortingLayer sortingLayer = editor.Scene.SortingLayers[i];
                        if (sortingLayer == null)
                        {
                            continue;
                        }

                        if (ImGui.Selectable(sortingLayer.Name + "##SortingLayer" + sortingLayer.Id,
                                sortingLayer.Id == selected.SortingLayerId))
                        {
                            editor.BeforeChange();
                            selected.SortingLayerId = sortingLayer.Id;
                        }
                    }
                }

                ImGui.EndCombo();
            }

            SceneMaterial2D currentMaterial = editor.Scene.FindMaterial(selected.MaterialId);
            string materialLabel = currentMaterial != null ? currentMaterial.Name : Loc.T("None");
            if (ImGui.BeginCombo(Loc.T("Material"), materialLabel))
            {
                if (ImGui.Selectable(Loc.T("None") + "##MaterialNone", selected.MaterialId == 0))
                {
                    editor.BeforeChange();
                    selected.MaterialId = 0;
                }

                if (editor.Scene.MaterialLibrary != null)
                {
                    for (int i = 0; i < editor.Scene.MaterialLibrary.Materials.Count; i++)
                    {
                        SceneMaterial2D material = editor.Scene.MaterialLibrary.Materials[i];
                        if (material == null)
                        {
                            continue;
                        }

                        if (ImGui.Selectable(material.Name + "##Material" + material.Id,
                                material.Id == selected.MaterialId))
                        {
                            editor.BeforeChange();
                            selected.MaterialId = material.Id;
                        }
                    }
                }

                ImGui.EndCombo();
            }

            int layer = selected.Layer;
            if (ImGui.DragInt(Loc.T("Layer"), ref layer, 0.1f, -1000, 1000))
            {
                if (ImGui.IsItemActivated())
                {
                    editor.BeforeChange();
                }

                selected.Layer = layer;
            }

            int order = selected.Order;
            if (ImGui.DragInt(Loc.T("Order"), ref order, 0.1f, -10000, 10000))
            {
                if (ImGui.IsItemActivated())
                {
                    editor.BeforeChange();
                }

                selected.Order = order;
            }

            ImGui.Spacing();
            ImGui.BeginDisabled(!editingEnabled);
            if (ImGui.Button(Loc.T("Duplicate")))
            {
                editor.DuplicateSelected();
            }

            ImGui.SameLine();
            if (ImGui.Button(Loc.T("Delete")))
            {
                editor.DeleteSelected();
                return;
            }

            ImGui.EndDisabled();

            ImGui.SameLine();
            if (ImGui.Button(Loc.T("Frame")))
            {
                editor.FrameSelected();
            }
        }

        /// <summary>
        /// Renders the components section using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="selected">The selected</param>
        private void RenderComponentsSection(EditorState editor, SceneObject selected)
        {
            EditorUi.Section(Loc.T("Components"));
            if (selected.Components == null)
            {
                selected.Components = new List<SceneComponentKind>();
            }

            SceneComponentKind? removeKind = null;
            for (int i = 0; i < selected.Components.Count; i++)
            {
                SceneComponentKind kind = selected.Components[i];
                ImGui.TextUnformatted(ComponentLabel(kind));
                ImGui.SameLine();
                ImGui.BeginDisabled(editor.IsPlaying);
                if (ImGui.SmallButton(Loc.T("Remove") + "##componentRemove" + i))
                {
                    removeKind = kind;
                }

                ImGui.EndDisabled();
            }

            if (removeKind.HasValue)
            {
                editor.RemoveComponent(selected, removeKind.Value);
                return;
            }

            if (selected.Components.Count == 0)
            {
                ImGui.TextDisabled(Loc.T("No optional components attached."));
            }

            ImGui.BeginDisabled(editor.IsPlaying);
            if (ImGui.Button(Loc.T("Add Component")))
            {
                ImGui.OpenPopup("AddComponentPopup");
            }

            ImGui.EndDisabled();
            if (ImGui.BeginPopup("AddComponentPopup"))
            {
                bool anyAvailable = false;
                for (int i = 0; i < ComponentCatalog.Length; i++)
                {
                    SceneComponentKind kind = ComponentCatalog[i];
                    if (selected.HasComponent(kind))
                    {
                        continue;
                    }

                    anyAvailable = true;
                    if (ImGui.Selectable(ComponentLabel(kind) + "##addComponent" + i))
                    {
                        editor.AddComponent(selected, kind);
                        ImGui.CloseCurrentPopup();
                        break;
                    }
                }

                if (!anyAvailable)
                {
                    ImGui.TextDisabled(Loc.T("All components attached."));
                }

                ImGui.EndPopup();
            }

            RenderCustomComponentsSection(editor, selected);
        }

        /// <summary>
        /// Renders the custom components section using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="selected">The selected</param>
        private void RenderCustomComponentsSection(EditorState editor, SceneObject selected)
        {
            EditorUi.Section(Loc.T("Custom Components"));
            if (selected.CustomComponents == null)
            {
                selected.CustomComponents = new List<SceneCustomComponent>();
            }

            if (selected.CustomComponents.Count == 0)
            {
                ImGui.TextDisabled(Loc.T("No custom components attached."));
            }

            SceneCustomComponent removeCustom = null;
            for (int i = 0; i < selected.CustomComponents.Count; i++)
            {
                SceneCustomComponent component = selected.CustomComponents[i];
                if (component == null)
                {
                    continue;
                }

                ImGui.PushId(component.LocalId > 0 ? component.LocalId : 1000 + i);
                ImGui.BeginDisabled(editor.IsPlaying);
                bool enabled = component.Enabled;
                if (ImGui.Checkbox(Loc.T("Enabled") + "##customEnabled", ref enabled))
                {
                    editor.BeforeChange();
                    component.Enabled = enabled;
                }

                ImGui.SameLine();
                ImGui.SetNextItemWidth(140f);
                string componentName = component.Name ?? string.Empty;
                bool componentNameChanged = ImGui.InputText("##CustomComponentName", ref componentName,
                    SceneCustomComponent.MaxNameLength);
                if (ImGui.IsItemActivated())
                {
                    editor.BeforeChange();
                }

                if (componentNameChanged)
                {
                    string normalized = SceneCustomComponent.NormalizeName(componentName);
                    if (normalized.Length > 0 &&
                        (string.Equals(normalized, component.Name, StringComparison.OrdinalIgnoreCase) ||
                         !selected.HasCustomComponent(normalized)))
                    {
                        component.Name = normalized;
                    }
                }

                ImGui.SameLine();
                if (ImGui.SmallButton(Loc.T("Remove") + "##customComponentRemove"))
                {
                    removeCustom = component;
                }

                SceneCustomComponentProperty removeProperty = null;
                if (component.Properties == null)
                {
                    component.Properties = new List<SceneCustomComponentProperty>();
                }

                for (int propertyIndex = 0; propertyIndex < component.Properties.Count; propertyIndex++)
                {
                    SceneCustomComponentProperty property = component.Properties[propertyIndex];
                    if (property == null)
                    {
                        continue;
                    }

                    ImGui.PushId(propertyIndex);
                    ImGui.SetNextItemWidth(100f);
                    string propertyName = property.Name ?? string.Empty;
                    bool propertyNameChanged = ImGui.InputText("##CustomPropertyName", ref propertyName,
                        SceneCustomComponent.MaxPropertyNameLength);
                    if (ImGui.IsItemActivated())
                    {
                        editor.BeforeChange();
                    }

                    if (propertyNameChanged)
                    {
                        string normalizedProperty = SceneCustomComponent.NormalizePropertyName(propertyName);
                        if (normalizedProperty.Length > 0 &&
                            (string.Equals(normalizedProperty, property.Name, StringComparison.OrdinalIgnoreCase) ||
                             !component.HasProperty(normalizedProperty)))
                        {
                            property.Name = normalizedProperty;
                        }
                    }

                    ImGui.SameLine();
                    ImGui.SetNextItemWidth(120f);
                    string propertyValue = property.Value ?? string.Empty;
                    bool propertyValueChanged = ImGui.InputText("##CustomPropertyValue", ref propertyValue, 128);
                    if (ImGui.IsItemActivated())
                    {
                        editor.BeforeChange();
                    }

                    if (propertyValueChanged)
                    {
                        property.Value = propertyValue;
                    }

                    ImGui.SameLine();
                    if (ImGui.SmallButton("x##CustomPropertyRemove"))
                    {
                        removeProperty = property;
                    }

                    ImGui.PopId();
                }

                if (removeProperty != null)
                {
                    editor.RemoveCustomComponentProperty(selected, component, removeProperty.Name);
                }

                if (ImGui.SmallButton(Loc.T("Add Property") + "##CustomPropertyAdd"))
                {
                    string propertyName = "Property";
                    int suffix = 2;
                    while (component.HasProperty(propertyName))
                    {
                        propertyName = "Property " + suffix;
                        suffix++;
                    }

                    editor.AddCustomComponentProperty(selected, component, propertyName, string.Empty);
                }

                ImGui.EndDisabled();
                ImGui.PopId();
                ImGui.Separator();
            }

            if (removeCustom != null)
            {
                editor.RemoveCustomComponent(selected, removeCustom);
                return;
            }

            ImGui.BeginDisabled(editor.IsPlaying);
            ImGui.SetNextItemWidth(-1f);
            bool submitted = ImGui.InputTextWithHint("##NewCustomComponentName", Loc.T("Custom component name"),
                ref _newCustomComponentName, SceneCustomComponent.MaxNameLength,
                ImGuiInputTextFlags.EnterReturnsTrue);
            if (submitted && !string.IsNullOrWhiteSpace(_newCustomComponentName))
            {
                if (editor.AddCustomComponent(selected, _newCustomComponentName) != null)
                {
                    _newCustomComponentName = string.Empty;
                }
            }

            ImGui.BeginDisabled(string.IsNullOrWhiteSpace(_newCustomComponentName));
            if (ImGui.Button(Loc.T("Add Custom Component") + "##AddCustomComponentButton"))
            {
                if (editor.AddCustomComponent(selected, _newCustomComponentName) != null)
                {
                    _newCustomComponentName = string.Empty;
                }
            }

            ImGui.EndDisabled();
            ImGui.EndDisabled();
        }

        /// <summary>
        /// Components the label using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <returns>The string</returns>
        private static string ComponentLabel(SceneComponentKind kind)
        {
            switch (kind)
            {
                case SceneComponentKind.Renderer:
                    return Loc.T("Renderer");
                case SceneComponentKind.Physics2D:
                    return Loc.T("Physics 2D");
                case SceneComponentKind.Animator:
                    return Loc.T("Animator");
                case SceneComponentKind.AudioSource:
                    return Loc.T("Audio Source");
                case SceneComponentKind.GameplayBehavior:
                    return Loc.T("Gameplay Behaviors");
                case SceneComponentKind.NodeScript:
                    return Loc.T("Node Script");
                default:
                    return kind.ToString();
            }
        }

        /// <summary>
        /// Renders the animator section using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="selected">The selected</param>
        private void RenderAnimatorSection(EditorState editor, SceneObject selected)
        {
            EditorUi.Section(Loc.T("Animator"));
            SceneAnimationClip clip = selected.AnimationClipId > 0 ? editor.Scene.FindAnimationClip(selected.AnimationClipId) : null;
            string clipLabel = clip != null ? clip.Name : Loc.T("None");
            if (ImGui.BeginCombo(Loc.T("Animation Clip"), clipLabel))
            {
                if (ImGui.Selectable(Loc.T("None"), selected.AnimationClipId == 0))
                {
                    editor.BeforeChange();
                    selected.AnimationClipId = 0;
                }

                for (int i = 0; i < editor.Scene.AnimationClips.Count; i++)
                {
                    SceneAnimationClip candidate = editor.Scene.AnimationClips[i];
                    if (ImGui.Selectable(candidate.Name, candidate.Id == selected.AnimationClipId))
                    {
                        editor.BeforeChange();
                        selected.AnimationClipId = candidate.Id;
                    }
                }

                ImGui.EndCombo();
            }

            float speed = selected.AnimationSpeed;
            if (DragFloat(editor, Loc.T("Animation Speed"), ref speed, 0.05f, 0f, 20f))
            {
                selected.AnimationSpeed = speed;
            }

            bool autoPlay = selected.AnimationAutoPlay;
            if (ImGui.Checkbox(Loc.T("Animation Auto Play"), ref autoPlay))
            {
                editor.BeforeChange();
                selected.AnimationAutoPlay = autoPlay;
            }

            if (!editor.IsPlaying)
            {
                if (ImGui.Button(Loc.T("New Animation Clip")))
                {
                    editor.AddAnimationClip(selected);
                }

                clip = selected.AnimationClipId > 0 ? editor.Scene.FindAnimationClip(selected.AnimationClipId) : null;
                if (clip != null)
                {
                    ImGui.SameLine();
                    if (ImGui.Button(Loc.T("Delete Animation Clip")))
                    {
                        editor.DeleteAnimationClip(clip.Id);
                        return;
                    }
                }
            }

            if (clip != null)
            {
                RenderAnimationClipEditor(editor, clip);
            }
        }

        /// <summary>
        /// Renders the animation clip editor using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="clip">The clip</param>
        private void RenderAnimationClipEditor(EditorState editor, SceneAnimationClip clip)
        {
            if (_syncedClipId != clip.Id || _syncedClipName != clip.Name)
            {
                _clipNameBuffer.Write(clip.Name ?? string.Empty);
                _syncedClipId = clip.Id;
                _syncedClipName = clip.Name ?? string.Empty;
            }

            ImGui.Separator();
            ImGui.SetNextItemWidth(-1f);
            bool nameChanged = _clipNameBuffer.InputText("##ClipName", 128);
            if (ImGui.IsItemActivated())
            {
                editor.BeforeChange();
            }

            if (nameChanged)
            {
                clip.Name = _clipNameBuffer.Text;
                _syncedClipName = clip.Name;
            }

            float fps = clip.FramesPerSecond;
            if (DragFloat(editor, Loc.T("Clip FPS"), ref fps, 0.1f, 0.1f, 120f))
            {
                clip.FramesPerSecond = fps;
            }

            bool loop = clip.Loop;
            if (ImGui.Checkbox(Loc.T("Clip Loop"), ref loop))
            {
                editor.BeforeChange();
                clip.Loop = loop;
            }

            ImGui.Text(Loc.F("Frames ({0})", clip.Frames.Count));
            int removeFrameIndex = -1;
            for (int i = 0; i < clip.Frames.Count; i++)
            {
                int frame = clip.Frames[i];
                if (ImGui.DragInt(Loc.F("Frame {0}", i) + $"##clipFrame{i}", ref frame, 0.1f, 0, 4095))
                {
                    if (ImGui.IsItemActivated())
                    {
                        editor.BeforeChange();
                    }

                    clip.Frames[i] = Math.Max(0, frame);
                }

                ImGui.SameLine();
                ImGui.BeginDisabled(clip.Frames.Count <= 1);
                if (ImGui.SmallButton($"x##clipFrameRemove{i}"))
                {
                    removeFrameIndex = i;
                }

                ImGui.EndDisabled();
            }

            if (removeFrameIndex >= 0)
            {
                editor.BeforeChange();
                clip.Frames.RemoveAt(removeFrameIndex);
            }

            if (ImGui.SmallButton(Loc.T("+ Frame")))
            {
                editor.BeforeChange();
                int next = clip.Frames.Count > 0 ? clip.Frames[clip.Frames.Count - 1] + 1 : 0;
                clip.Frames.Add(next);
            }

            ImGui.Text(Loc.F("Events ({0})", clip.Events.Count));
            int removeEventIndex = -1;
            int maxEventFrame = Math.Max(0, clip.Frames.Count - 1);
            for (int i = 0; i < clip.Events.Count; i++)
            {
                SceneAnimationEvent animationEvent = clip.Events[i];
                if (animationEvent == null)
                {
                    continue;
                }

                ImGui.Text(Loc.F("Event {0}: {1}", i + 1, animationEvent.Name));
                int eventFrame = Math.Clamp(animationEvent.Frame, 0, maxEventFrame);
                ImGui.SetNextItemWidth(80f);
                if (ImGui.DragInt($"##evtFrame{i}", ref eventFrame, 0.1f, 0, maxEventFrame))
                {
                    if (ImGui.IsItemActivated())
                    {
                        editor.BeforeChange();
                    }

                    animationEvent.Frame = Math.Clamp(eventFrame, 0, maxEventFrame);
                }

                ImGui.SameLine();
                ImGui.Text(Loc.T("Audio"));
                ImGui.SameLine();
                SceneAudioClip eventAudioClip = animationEvent.AudioClipId > 0
                    ? editor.Scene.FindAudioClip(animationEvent.AudioClipId)
                    : null;
                string eventAudioLabel = eventAudioClip != null ? eventAudioClip.Name : Loc.T("None");
                ImGui.SetNextItemWidth(120f);
                if (ImGui.BeginCombo($"##evtAudio{i}", eventAudioLabel))
                {
                    if (ImGui.Selectable(Loc.T("None"), animationEvent.AudioClipId == 0))
                    {
                        editor.BeforeChange();
                        animationEvent.AudioClipId = 0;
                    }

                    for (int a = 0; a < editor.Scene.AudioClips.Count; a++)
                    {
                        SceneAudioClip candidate = editor.Scene.AudioClips[a];
                        if (ImGui.Selectable(candidate.Name, candidate.Id == animationEvent.AudioClipId))
                        {
                            editor.BeforeChange();
                            animationEvent.AudioClipId = candidate.Id;
                        }
                    }

                    ImGui.EndCombo();
                }

                ImGui.SameLine();
                if (ImGui.SmallButton($"x##evtRemove{i}"))
                {
                    removeEventIndex = i;
                }
            }

            if (removeEventIndex >= 0)
            {
                editor.BeforeChange();
                clip.Events.RemoveAt(removeEventIndex);
            }

            if (ImGui.SmallButton(Loc.T("+ Event")))
            {
                editor.BeforeChange();
                clip.Events.Add(new SceneAnimationEvent
                {
                    Frame = 0,
                    Name = $"Event {clip.Events.Count + 1}",
                    AudioClipId = 0
                });
            }
        }

        /// <summary>
        /// Renders the audio section using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="selected">The selected</param>
        private void RenderAudioSection(EditorState editor, SceneObject selected)
        {
            EditorUi.Section(Loc.T("Audio 2D / Spatial"));
            SceneAudioClip clip = selected.AudioClipId > 0 ? editor.Scene.FindAudioClip(selected.AudioClipId) : null;
            string clipLabel = clip != null ? clip.Name : Loc.T("None");
            if (ImGui.BeginCombo(Loc.T("Audio Clip"), clipLabel))
            {
                if (ImGui.Selectable(Loc.T("None"), selected.AudioClipId == 0))
                {
                    editor.BeforeChange();
                    selected.AudioClipId = 0;
                }

                for (int i = 0; i < editor.Scene.AudioClips.Count; i++)
                {
                    SceneAudioClip candidate = editor.Scene.AudioClips[i];
                    if (ImGui.Selectable(candidate.Name, candidate.Id == selected.AudioClipId))
                    {
                        editor.BeforeChange();
                        selected.AudioClipId = candidate.Id;
                    }
                }

                ImGui.EndCombo();
            }

            bool enabled = selected.AudioEnabled;
            if (ImGui.Checkbox(Loc.T("Audio Enabled"), ref enabled))
            {
                editor.BeforeChange();
                selected.AudioEnabled = enabled;
            }

            ImGui.SameLine();
            bool spatial = selected.AudioSpatial;
            if (ImGui.Checkbox(Loc.T("Spatial"), ref spatial))
            {
                editor.BeforeChange();
                selected.AudioSpatial = spatial;
            }

            ImGui.SameLine();
            bool playOnStart = selected.AudioPlayOnStart;
            if (ImGui.Checkbox(Loc.T("Play On Start"), ref playOnStart))
            {
                editor.BeforeChange();
                selected.AudioPlayOnStart = playOnStart;
            }

            float volume = selected.AudioVolume;
            if (DragFloat(editor, Loc.T("Source Volume"), ref volume, 0.01f, 0f, 1f))
            {
                selected.AudioVolume = volume;
            }

            float maxDistance = selected.AudioMaxDistance;
            if (DragFloat(editor, Loc.T("Max Distance"), ref maxDistance, 1f, 1f, 100000f))
            {
                selected.AudioMaxDistance = maxDistance;
            }

            ImGui.BeginDisabled(!editor.IsPlaying || selected.AudioClipId == 0);
            if (ImGui.Button(Loc.T("Play Audio Source")))
            {
                editor.RuntimeAudio?.PlayObject(selected.Id);
            }

            ImGui.SameLine();
            if (ImGui.Button(Loc.T("Stop Audio Source")))
            {
                editor.RuntimeAudio?.StopObject(selected.Id);
            }

            ImGui.EndDisabled();

            if (!editor.IsPlaying)
            {
                if (ImGui.Button(Loc.T("New Audio Clip")))
                {
                    editor.AddAudioClip(selected);
                }

                clip = selected.AudioClipId > 0 ? editor.Scene.FindAudioClip(selected.AudioClipId) : null;
                if (clip != null)
                {
                    ImGui.SameLine();
                    if (ImGui.Button(Loc.T("Delete Audio Clip")))
                    {
                        editor.DeleteAudioClip(clip.Id);
                        return;
                    }
                }
            }

            if (clip != null)
            {
                RenderAudioClipEditor(editor, clip);
            }
        }

        /// <summary>
        /// Renders the audio clip editor using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="clip">The clip</param>
        private void RenderAudioClipEditor(EditorState editor, SceneAudioClip clip)
        {
            if (_syncedAudioClipId != clip.Id || _syncedAudioClipName != clip.Name)
            {
                _audioClipNameBuffer.Write(clip.Name ?? string.Empty);
                _syncedAudioClipId = clip.Id;
                _syncedAudioClipName = clip.Name ?? string.Empty;
            }

            if (_syncedAudioResource != clip.Resource)
            {
                _audioResourceBuffer.Write(clip.Resource ?? string.Empty);
                _syncedAudioResource = clip.Resource ?? string.Empty;
            }

            ImGui.Separator();
            ImGui.SetNextItemWidth(-1f);
            bool nameChanged = _audioClipNameBuffer.InputText("##AudioClipName", 128);
            if (ImGui.IsItemActivated())
            {
                editor.BeforeChange();
            }

            if (nameChanged)
            {
                clip.Name = _audioClipNameBuffer.Text;
                _syncedAudioClipName = clip.Name;
            }

            ImGui.SetNextItemWidth(-1f);
            bool resourceChanged = _audioResourceBuffer.InputText("##AudioResource", 256);
            if (ImGui.IsItemActivated())
            {
                editor.BeforeChange();
            }

            if (resourceChanged)
            {
                clip.Resource = _audioResourceBuffer.Text;
                _syncedAudioResource = clip.Resource;
            }

            int busIndex = (int) clip.Bus;
            if (busIndex < 0 || busIndex >= _audioBusNames.Length)
            {
                busIndex = (int) AudioBus.Effects;
            }

            if (ImGui.BeginCombo(Loc.T("Audio Bus"), Loc.T(_audioBusNames[busIndex])))
            {
                for (int i = 0; i < _audioBusNames.Length; i++)
                {
                    if (ImGui.Selectable(Loc.T(_audioBusNames[i]), i == busIndex))
                    {
                        editor.BeforeChange();
                        clip.Bus = (AudioBus) i;
                    }
                }

                ImGui.EndCombo();
            }

            bool loop = clip.Loop;
            if (ImGui.Checkbox(Loc.T("Audio Loop"), ref loop))
            {
                editor.BeforeChange();
                clip.Loop = loop;
            }

            float baseVolume = clip.BaseVolume;
            if (DragFloat(editor, Loc.T("Base Volume"), ref baseVolume, 0.01f, 0f, 1f))
            {
                clip.BaseVolume = baseVolume;
            }

            float cooldown = clip.CooldownSeconds;
            if (DragFloat(editor, Loc.T("Cooldown"), ref cooldown, 0.01f, 0f, 30f))
            {
                clip.CooldownSeconds = cooldown;
            }

            int maxInstances = clip.MaxInstances;
            if (ImGui.DragInt(Loc.T("Max Instances"), ref maxInstances, 0.1f, 1, 32))
            {
                if (ImGui.IsItemActivated())
                {
                    editor.BeforeChange();
                }

                clip.MaxInstances = Math.Max(1, maxInstances);
            }

            int priority = clip.Priority;
            if (ImGui.DragInt(Loc.T("Priority"), ref priority, 0.1f, -100, 100))
            {
                if (ImGui.IsItemActivated())
                {
                    editor.BeforeChange();
                }

                clip.Priority = priority;
            }
        }

        /// <summary>
        /// Renders the node script section using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="selected">The selected</param>
        private void RenderNodeScriptSection(EditorState editor, SceneObject selected)
        {
            EditorUi.Section(Loc.T("Node Script"));
            SceneNodeGraph graph = selected.NodeGraph;
            if (graph == null)
            {
                ImGui.TextDisabled(Loc.T("No visual script attached."));
                ImGui.BeginDisabled(editor.IsPlaying);
                if (ImGui.Button(Loc.T("Create Node Graph")))
                {
                    editor.EnsureNodeGraph(selected);
                }

                ImGui.EndDisabled();
                return;
            }

            ImGui.Text(Loc.F("Nodes: {0} · Links: {1} · {2}", graph.Nodes.Count, graph.Links.Count, graph.Enabled ? Loc.T("Enabled") : Loc.T("Disabled")));
            if (ImGui.Button(Loc.T("Open Node Graph")))
            {
                SpaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.NodeGraph);
            }

            ImGui.SameLine();
            ImGui.BeginDisabled(editor.IsPlaying);
            if (ImGui.Button(Loc.T("Delete Node Graph")))
            {
                editor.DeleteNodeGraph(selected);
            }

            ImGui.EndDisabled();
        }

        /// <summary>
        /// Renders the gameplay section using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="selected">The selected</param>
        private void RenderGameplaySection(EditorState editor, SceneObject selected)
        {
            EditorUi.Section(Loc.T("Gameplay Behaviors"));
            if (selected.Behaviors == null)
            {
                selected.Behaviors = new List<SceneBehavior>();
            }

            if (!editor.IsPlaying && ImGui.Button(Loc.T("New Behavior")))
            {
                editor.AddBehavior(selected, SceneBehaviorKind.PlayerController);
            }

            if (selected.Behaviors.Count == 0)
            {
                ImGui.TextDisabled(Loc.T("No behavior components attached."));
                return;
            }

            int removeBehaviorIndex = -1;
            for (int i = 0; i < selected.Behaviors.Count; i++)
            {
                SceneBehavior behavior = selected.Behaviors[i];
                if (behavior == null)
                {
                    continue;
                }

                ImGui.Separator();
                ImGui.Text(Loc.F("Behavior {0}: {1}", i + 1, behavior.Name));
                int kindIndex = Math.Clamp((int) behavior.Kind, 0, BehaviorKindNames.Length - 1);
                ImGui.SetNextItemWidth(160f);
                if (ImGui.BeginCombo($"##behaviorKind{i}", Loc.T(BehaviorKindNames[kindIndex])))
                {
                    for (int k = 0; k < BehaviorKindNames.Length; k++)
                    {
                        if (ImGui.Selectable(Loc.T(BehaviorKindNames[k]), k == kindIndex))
                        {
                            editor.BeforeChange();
                            behavior.Kind = (SceneBehaviorKind) k;
                        }
                    }

                    ImGui.EndCombo();
                }

                ImGui.SameLine();
                bool enabled = behavior.Enabled;
                if (ImGui.Checkbox(Loc.T("Enabled") + $"##behaviorEnabled{i}", ref enabled))
                {
                    editor.BeforeChange();
                    behavior.Enabled = enabled;
                }

                ImGui.SameLine();
                ImGui.BeginDisabled(editor.IsPlaying);
                if (ImGui.SmallButton($"x##behaviorRemove{i}"))
                {
                    removeBehaviorIndex = i;
                }

                ImGui.EndDisabled();

                float speed = behavior.Speed;
                string speedLabel = behavior.Kind == SceneBehaviorKind.Rotator ? Loc.T("Degrees / s") : Loc.T("Speed");
                if (DragFloat(editor, $"{speedLabel}##behaviorSpeed{i}", ref speed, 1f, -10000f, 10000f))
                {
                    behavior.Speed = speed;
                }

                if (behavior.Kind == SceneBehaviorKind.PlayerController)
                {
                    float jumpSpeed = behavior.JumpSpeed;
                    if (DragFloat(editor, Loc.T("Jump Speed") + $"##behaviorJump{i}", ref jumpSpeed, 1f, 0f, 10000f))
                    {
                        behavior.JumpSpeed = jumpSpeed;
                    }
                }

                if (behavior.Kind == SceneBehaviorKind.Patrol || behavior.Kind == SceneBehaviorKind.Oscillator)
                {
                    float range = behavior.Range;
                    if (DragFloat(editor, Loc.T("Range") + $"##behaviorRange{i}", ref range, 1f, 0f, 100000f))
                    {
                        behavior.Range = range;
                    }
                }

                if (behavior.Kind == SceneBehaviorKind.Oscillator)
                {
                    float frequency = behavior.Frequency;
                    if (DragFloat(editor, Loc.T("Frequency") + $"##behaviorFreq{i}", ref frequency, 0.01f, 0f, 100f))
                    {
                        behavior.Frequency = frequency;
                    }
                }

                if (behavior.Kind == SceneBehaviorKind.FollowTarget || behavior.Kind == SceneBehaviorKind.TriggerActions)
                {
                    string targetLabel = behavior.TargetObjectId > 0 ? "#" + behavior.TargetObjectId : Loc.T("None");
                    for (int t = 0; t < editor.Scene.Objects.Count; t++)
                    {
                        if (editor.Scene.Objects[t].Id == behavior.TargetObjectId)
                        {
                            targetLabel = editor.Scene.Objects[t].Name;
                            break;
                        }
                    }

                    if (ImGui.BeginCombo(Loc.T("Behavior Target") + $"##behaviorTarget{i}", targetLabel))
                    {
                        if (ImGui.Selectable(Loc.T("None"), behavior.TargetObjectId == 0))
                        {
                            editor.BeforeChange();
                            behavior.TargetObjectId = 0;
                        }

                        for (int t = 0; t < editor.Scene.Objects.Count; t++)
                        {
                            SceneObject candidate = editor.Scene.Objects[t];
                            if (ImGui.Selectable(candidate.Name, candidate.Id == behavior.TargetObjectId))
                            {
                                editor.BeforeChange();
                                behavior.TargetObjectId = candidate.Id;
                            }
                        }

                        ImGui.EndCombo();
                    }
                }

                RenderBehaviorActions(editor, behavior, i);
            }

            if (removeBehaviorIndex >= 0)
            {
                editor.DeleteBehavior(selected, removeBehaviorIndex);
            }
        }

        /// <summary>
        /// Renders the behavior actions using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="behavior">The behavior</param>
        /// <param name="behaviorIndex">The behavior index</param>
        private void RenderBehaviorActions(EditorState editor, SceneBehavior behavior, int behaviorIndex)
        {
            if (behavior.Actions == null)
            {
                behavior.Actions = new List<SceneAction>();
            }

            ImGui.Text(Loc.F("Actions ({0})", behavior.Actions.Count));
            int removeActionIndex = -1;
            for (int a = 0; a < behavior.Actions.Count; a++)
            {
                SceneAction action = behavior.Actions[a];
                if (action == null)
                {
                    continue;
                }

                int actionKindIndex = Math.Clamp((int) action.Kind, 0, ActionKindNames.Length - 1);
                ImGui.SetNextItemWidth(130f);
                if (ImGui.BeginCombo($"##actionKind{behaviorIndex}_{a}", Loc.T(ActionKindNames[actionKindIndex])))
                {
                    for (int k = 0; k < ActionKindNames.Length; k++)
                    {
                        if (ImGui.Selectable(Loc.T(ActionKindNames[k]), k == actionKindIndex))
                        {
                            editor.BeforeChange();
                            action.Kind = (SceneActionKind) k;
                        }
                    }

                    ImGui.EndCombo();
                }

                ImGui.SameLine();
                ImGui.SetNextItemWidth(120f);
                string targetLabel = action.TargetObjectId > 0 ? "#" + action.TargetObjectId : Loc.T("Owner");
                for (int t = 0; t < editor.Scene.Objects.Count; t++)
                {
                    if (editor.Scene.Objects[t].Id == action.TargetObjectId)
                    {
                        targetLabel = editor.Scene.Objects[t].Name;
                        break;
                    }
                }

                if (ImGui.BeginCombo($"##actionTarget{behaviorIndex}_{a}", targetLabel))
                {
                    if (ImGui.Selectable(Loc.T("Owner"), action.TargetObjectId == 0))
                    {
                        editor.BeforeChange();
                        action.TargetObjectId = 0;
                    }

                    for (int t = 0; t < editor.Scene.Objects.Count; t++)
                    {
                        SceneObject candidate = editor.Scene.Objects[t];
                        if (ImGui.Selectable(candidate.Name, candidate.Id == action.TargetObjectId))
                        {
                            editor.BeforeChange();
                            action.TargetObjectId = candidate.Id;
                        }
                    }

                    ImGui.EndCombo();
                }

                ImGui.SameLine();
                ImGui.BeginDisabled(editor.IsPlaying);
                if (ImGui.SmallButton($"x##actionRemove{behaviorIndex}_{a}"))
                {
                    removeActionIndex = a;
                }

                ImGui.EndDisabled();

                if (action.Kind == SceneActionKind.PlayAudio || action.Kind == SceneActionKind.PlayAnimation)
                {
                    bool audio = action.Kind == SceneActionKind.PlayAudio;
                    string clipLabel = action.ClipId > 0 ? "#" + action.ClipId : Loc.T("None");
                    if (audio)
                    {
                        for (int c = 0; c < editor.Scene.AudioClips.Count; c++)
                        {
                            if (editor.Scene.AudioClips[c].Id == action.ClipId)
                            {
                                clipLabel = editor.Scene.AudioClips[c].Name;
                                break;
                            }
                        }
                    }
                    else
                    {
                        for (int c = 0; c < editor.Scene.AnimationClips.Count; c++)
                        {
                            if (editor.Scene.AnimationClips[c].Id == action.ClipId)
                            {
                                clipLabel = editor.Scene.AnimationClips[c].Name;
                                break;
                            }
                        }
                    }

                    if (ImGui.BeginCombo(Loc.T("Clip") + $"##actionClip{behaviorIndex}_{a}", clipLabel))
                    {
                        if (ImGui.Selectable(Loc.T("None"), action.ClipId == 0))
                        {
                            editor.BeforeChange();
                            action.ClipId = 0;
                        }

                        if (audio)
                        {
                            for (int c = 0; c < editor.Scene.AudioClips.Count; c++)
                            {
                                SceneAudioClip clip = editor.Scene.AudioClips[c];
                                if (ImGui.Selectable(clip.Name, clip.Id == action.ClipId))
                                {
                                    editor.BeforeChange();
                                    action.ClipId = clip.Id;
                                }
                            }
                        }
                        else
                        {
                            for (int c = 0; c < editor.Scene.AnimationClips.Count; c++)
                            {
                                SceneAnimationClip clip = editor.Scene.AnimationClips[c];
                                if (ImGui.Selectable(clip.Name, clip.Id == action.ClipId))
                                {
                                    editor.BeforeChange();
                                    action.ClipId = clip.Id;
                                }
                            }
                        }

                        ImGui.EndCombo();
                    }
                }
                else if (action.Kind == SceneActionKind.SetVelocity || action.Kind == SceneActionKind.ApplyImpulse)
                {
                    Vector2F value = action.Value;
                    if (DragFloat2(editor, $"##actionValue{behaviorIndex}_{a}", ref value, 1f, -100000f, 100000f))
                    {
                        action.Value = value;
                    }
                }
                else if (action.Kind == SceneActionKind.SetActive)
                {
                    bool active = action.BoolValue;
                    if (ImGui.Checkbox(Loc.T("Active") + $"##actionActive{behaviorIndex}_{a}", ref active))
                    {
                        editor.BeforeChange();
                        action.BoolValue = active;
                    }
                }
            }

            if (removeActionIndex >= 0)
            {
                editor.BeforeChange();
                behavior.Actions.RemoveAt(removeActionIndex);
            }

            if (!editor.IsPlaying && ImGui.SmallButton(Loc.T("Add Action") + $"##behaviorAddAction{behaviorIndex}"))
            {
                editor.BeforeChange();
                behavior.Actions.Add(new SceneAction {Kind = SceneActionKind.PlayAudio});
            }
        }

        /// <summary>
        /// Renders the joints section using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="selected">The selected</param>
        /// <param name="editingEnabled">The editing enabled</param>
        private void RenderJointsSection(EditorState editor, SceneObject selected, bool editingEnabled)
        {
            EditorUi.Section(Loc.T("Joints"));

            SceneObject target = _jointTargetId != 0 && _jointTargetId != selected.Id
                ? editor.Scene.FindObject(_jointTargetId)
                : null;
            if (target == null || !target.PhysicsEnabled)
            {
                _jointTargetId = 0;
                for (int i = 0; i < editor.Scene.Objects.Count; i++)
                {
                    SceneObject candidate = editor.Scene.Objects[i];
                    if (candidate.Id != selected.Id && candidate.PhysicsEnabled)
                    {
                        _jointTargetId = candidate.Id;
                        target = candidate;
                        break;
                    }
                }
            }

            bool canAdd = editingEnabled && selected.PhysicsEnabled && target != null;
            ImGui.BeginDisabled(!canAdd);
            string targetName = target != null ? target.Name : Loc.T("None");
            if (ImGui.BeginCombo(Loc.T("Joint Target"), targetName))
            {
                for (int i = 0; i < editor.Scene.Objects.Count; i++)
                {
                    SceneObject candidate = editor.Scene.Objects[i];
                    if (candidate.Id == selected.Id || !candidate.PhysicsEnabled)
                    {
                        continue;
                    }

                    if (ImGui.Selectable(candidate.Name, candidate.Id == _jointTargetId))
                    {
                        _jointTargetId = candidate.Id;
                    }
                }

                ImGui.EndCombo();
            }

            if (ImGui.Button(Loc.T("Distance")))
            {
                editor.AddJoint(SceneJointKind.Distance, selected.Id, _jointTargetId);
            }

            ImGui.SameLine();
            if (ImGui.Button(Loc.T("Revolute")))
            {
                editor.AddJoint(SceneJointKind.Revolute, selected.Id, _jointTargetId);
            }

            ImGui.SameLine();
            if (ImGui.Button(Loc.T("Weld")))
            {
                editor.AddJoint(SceneJointKind.Weld, selected.Id, _jointTargetId);
            }

            ImGui.EndDisabled();

            bool hasJoints = false;
            int removeJointId = 0;
            for (int i = editor.Scene.Joints.Count - 1; i >= 0; i--)
            {
                SceneJoint joint = editor.Scene.Joints[i];
                if (joint.BodyAId != selected.Id && joint.BodyBId != selected.Id)
                {
                    continue;
                }

                hasJoints = true;
                int otherId = joint.BodyAId == selected.Id ? joint.BodyBId : joint.BodyAId;
                SceneObject other = editor.Scene.FindObject(otherId);
                string otherName = other != null ? other.Name : $"#{otherId}";
                ImGui.Separator();
                ImGui.Text($"{joint.Name} [{joint.Kind}] -> {otherName}");

                bool enabled = joint.Enabled;
                if (ImGui.Checkbox(Loc.T("Enabled"), ref enabled))
                {
                    editor.BeforeChange();
                    joint.Enabled = enabled;
                }

                ImGui.SameLine();
                bool collide = joint.CollideConnected;
                if (ImGui.Checkbox(Loc.T("Collide Connected"), ref collide))
                {
                    editor.BeforeChange();
                    joint.CollideConnected = collide;
                }

                if (joint.Kind == SceneJointKind.Distance || joint.Kind == SceneJointKind.Weld)
                {
                    float frequency = joint.Frequency;
                    if (DragFloat(editor, Loc.T("Frequency"), ref frequency, 0.05f, 0f, 100f))
                    {
                        joint.Frequency = frequency;
                    }

                    float damping = joint.DampingRatio;
                    if (DragFloat(editor, Loc.T("Damping"), ref damping, 0.01f, 0f, 1f))
                    {
                        joint.DampingRatio = damping;
                    }
                }

                if (joint.Kind == SceneJointKind.Revolute)
                {
                    bool motor = joint.MotorEnabled;
                    if (ImGui.Checkbox(Loc.T("Motor"), ref motor))
                    {
                        editor.BeforeChange();
                        joint.MotorEnabled = motor;
                    }

                    float speed = joint.MotorSpeed;
                    if (DragFloat(editor, Loc.T("Motor Speed"), ref speed, 1f, -3600f, 3600f))
                    {
                        joint.MotorSpeed = speed;
                    }

                    float torque = joint.MaxMotorTorque;
                    if (DragFloat(editor, Loc.T("Max Torque"), ref torque, 100f, 0f, 100000000f))
                    {
                        joint.MaxMotorTorque = torque;
                    }
                }

                if (ImGui.Button(Loc.T("Remove Joint")))
                {
                    removeJointId = joint.Id;
                }
            }

            if (removeJointId != 0)
            {
                editor.DeleteJoint(removeJointId);
            }

            if (!hasJoints)
            {
                ImGui.TextDisabled(Loc.T("No joints attached to this object."));
            }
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
    }
}
