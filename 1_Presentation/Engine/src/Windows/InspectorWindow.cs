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
        /// <summary>Unity-style category rows shown in the component picker popup.</summary>
        private static readonly string[] ComponentCategoryOrder = { "Rendering", "Physics", "Animation", "Audio", "Scripts" };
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
        /// <summary>Current query in the Add Component search field.</summary>
        private string _componentSearch = string.Empty;
        /// <summary>Requests the Add Component popup to open on the next render (used by tests).</summary>
        private bool _requestComponentPopupForTests;
        /// <summary>Requests the GameObject icon popup to open on the next render (used by tests).</summary>
        private bool _requestIconPopupForTests;

        /// <summary>Collapsed inspector component sections, keyed by object and component identifier.</summary>
        private readonly HashSet<string> _collapsedSections = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>Draft name for creating a project tag from the Inspector.</summary>
        private string _newTagName = string.Empty;

        /// <summary>Draft name for creating a project layer from the Inspector.</summary>
        private string _newLayerName = string.Empty;

        /// <summary>Validation message shown in the add-tag popup.</summary>
        private string _tagError = string.Empty;

        /// <summary>Validation message shown in the add-layer popup.</summary>
        private string _layerError = string.Empty;

        /// <summary>Visual icon used by a Unity-style inspector component header.</summary>
        private enum InspectorIconKind
        {
            /// <summary>
            /// The cube inspector icon kind
            /// </summary>
            Cube,
            /// <summary>
            /// The transform inspector icon kind
            /// </summary>
            Transform,
            /// <summary>
            /// The scene inspector icon kind
            /// </summary>
            Scene,
            /// <summary>
            /// The renderer inspector icon kind
            /// </summary>
            Renderer,
            /// <summary>
            /// The physics inspector icon kind
            /// </summary>
            Physics,
            /// <summary>
            /// The animator inspector icon kind
            /// </summary>
            Animator,
            /// <summary>
            /// The audio inspector icon kind
            /// </summary>
            Audio,
            /// <summary>
            /// The gameplay inspector icon kind
            /// </summary>
            Gameplay,
            /// <summary>
            /// The script inspector icon kind
            /// </summary>
            Script,
            /// <summary>
            /// The order inspector icon kind
            /// </summary>
            Order,
            /// <summary>
            /// The camera inspector icon kind
            /// </summary>
            Camera,
            /// <summary>
            /// The details inspector icon kind
            /// </summary>
            Details
        }

        /// <summary>Interaction result of an inspector component header.</summary>
        private struct ComponentHeaderState
        {
            /// <summary>
            /// The open
            /// </summary>
            public bool Open;
            /// <summary>
            /// The check changed
            /// </summary>
            public bool CheckChanged;
            /// <summary>
            /// The remove requested
            /// </summary>
            public bool RemoveRequested;
        }

        /// <summary>
        /// The component header height
        /// </summary>
        private const float ComponentHeaderHeight = 24f;
        /// <summary>
        /// The component body indent
        /// </summary>
        private const float ComponentBodyIndent = 6f;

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
            EditorUi.ObserveToolWindowBounds(SpaceWork, EditorToolWindowId.Inspector);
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
            bool editingEnabled = !editor.IsPlaying;
            if (!editingEnabled)
            {
                ImGui.BeginDisabled();
            }

            if (_syncedSceneName != editor.Scene.Name)
            {
                _sceneNameBuffer.Write(editor.Scene.Name);
                _syncedSceneName = editor.Scene.Name;
            }

            ComponentHeaderState sceneHeader = BeginComponent("scene:main", Loc.T("Scene"), InspectorIconKind.Scene,
                true, true, false, false);
            if (sceneHeader.Open)
            {
                if (InputTextRow(editor, _sceneNameBuffer, Loc.T("Name"), 128))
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
                if (ColorRow(editor, Loc.T("Background"), ref background))
                {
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
            }

            EndComponent(sceneHeader);

            ComponentHeaderState cameraHeader = BeginComponent("scene:camera", Loc.T("Gameplay Camera"),
                InspectorIconKind.Camera, true, true, false, false);
            if (cameraHeader.Open)
            {
                SceneCamera2D camera = editor.Scene.Camera;
                if (camera == null)
                {
                    camera = new SceneCamera2D();
                    editor.Scene.Camera = camera;
                }

                bool cameraEnabled = camera.Enabled;
                if (CheckboxRow(Loc.T("Camera Enabled"), ref cameraEnabled))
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

                if (BeginComboRow(Loc.T("Camera Follow"), followLabel))
                {
                    if (ImGui.Selectable(Loc.T("None"), camera.FollowObjectId == 0))
                    {
                        editor.BeforeChange();
                        camera.FollowObjectId = 0;
                    }

                    for (int i = 0; i < editor.Scene.Objects.Count; i++)
                    {
                        SceneObject candidate = editor.Scene.Objects[i];
                        if (ImGui.Selectable(candidate.Name + "##CameraFollow" + candidate.Id,
                                candidate.Id == camera.FollowObjectId))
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
                if (CheckboxRow(Loc.T("Clamp Camera"), ref clampCamera))
                {
                    editor.BeforeChange();
                    camera.ClampToWorld = clampCamera;
                }
            }

            EndComponent(cameraHeader);

            ComponentHeaderState detailsHeader = BeginComponent("scene:details", Loc.T("Details"),
                InspectorIconKind.Details, true, true, false, false);
            if (detailsHeader.Open)
            {
                ImGui.Text(Loc.F("Objects: {0}", editor.Scene.Objects.Count));
                ImGui.Text(Loc.F("Joints: {0}", editor.Scene.Joints.Count));
                ImGui.Text(Loc.F("Animation Clips: {0}", editor.Scene.AnimationClips.Count));
                ImGui.Text(Loc.F("Audio Clips: {0}", editor.Scene.AudioClips.Count));
                ImGui.TextDisabled(Loc.T("Select an object in the Scene or Hierarchy to edit its properties."));
                ImGui.Dummy(new Vector2F(0f, 2f));
                ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Surface);
                if (ImGui.Button(Loc.T("Frame Scene"),
                        new Vector2F(MathF.Min(220f, ImGui.GetContentRegionAvail().X), 24f)))
                {
                    editor.FrameScene();
                }

                ImGui.PopStyleColor();
                if (EngineBuildInfo.IsDebugBuild)
                {
                    ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Surface);
                    if (ImGui.Button(Loc.T("Load Sample Scene"),
                            new Vector2F(MathF.Min(220f, ImGui.GetContentRegionAvail().X), 24f)))
                    {
                        editor.LoadSampleScene();
                    }

                    ImGui.PopStyleColor();
                }
            }

            EndComponent(detailsHeader);
            if (!editingEnabled)
            {
                ImGui.EndDisabled();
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

            if (selected.Components == null)
            {
                selected.Components = new List<SceneComponentKind>();
            }

            bool editingEnabled = !editor.IsPlaying;
            if (!editingEnabled)
            {
                ImGui.BeginDisabled();
            }

            RenderObjectHeader(editor, selected);
            RenderTransformComponent(editor, selected);

            List<SceneComponentKind> attachedComponents = new List<SceneComponentKind>(selected.Components);
            for (int i = 0; i < attachedComponents.Count; i++)
            {
                switch (attachedComponents[i])
                {
                    case SceneComponentKind.Renderer:
                        RenderRendererComponent(editor, selected);
                        break;
                    case SceneComponentKind.Animator:
                        RenderAnimatorSection(editor, selected);
                        break;
                    case SceneComponentKind.AudioSource:
                        RenderAudioSection(editor, selected);
                        break;
                    case SceneComponentKind.GameplayBehavior:
                        RenderGameplaySection(editor, selected);
                        break;
                    case SceneComponentKind.NodeScript:
                        RenderNodeScriptSection(editor, selected);
                        break;
                    case SceneComponentKind.Physics2D:
                        RenderPhysicsComponent(editor, selected, editingEnabled);
                        break;
                }
            }

            RenderOrderComponent(editor, selected);
            RenderCustomComponentsSection(editor, selected);
            RenderAddComponentButton(editor, selected);
            if (!editingEnabled)
            {
                ImGui.EndDisabled();
            }

            RenderObjectActions(editor, editingEnabled);
        }

        /// <summary>Renders the Unity-style object identity header with active, static, tag and layer controls.</summary>
        private void RenderObjectHeader(EditorState editor, SceneObject selected)
        {
            ImGui.PushId("ObjectHeader" + selected.Id);
            float iconSize = 26f;
            if (ImGui.InvisibleButton("##ObjectIcon", new Vector2F(iconSize, 24f)) || _requestIconPopupForTests)
            {
                _requestIconPopupForTests = false;
                ImGui.OpenPopup("##ObjectIconPicker");
            }

            bool iconHovered = ImGui.IsItemHovered();
            Vector2F iconScreenMin = ImGui.GetItemRectMin();
            Vector2F iconScreenMax = ImGui.GetItemRectMax();
            ImDrawListPtr headerDrawList = ImGui.GetWindowDrawList();
            if (iconHovered)
            {
                headerDrawList.AddRectFilled(iconScreenMin, iconScreenMax,
                    ImGui.GetColorU32(EditorTheme.SurfaceHover), 4f);
                headerDrawList.AddRect(iconScreenMin, iconScreenMax,
                    ImGui.GetColorU32(EditorTheme.BorderStrong), 4f, ImDrawFlags.None, 1f);
            }

            bool neutralIcon = selected.Icon == SceneObjectIcon.Auto || selected.Icon == SceneObjectIcon.Cube;
            bool hasCustomColor = GameObjectIcons.IsValidHexColor(selected.IconColor);
            Vector4F? iconOverride = neutralIcon && iconHovered && !hasCustomColor
                ? EditorTheme.TextPrimary
                : (Vector4F?) null;
            GameObjectIcons.Draw(headerDrawList, selected.Icon,
                new Vector2F(iconScreenMin.X + 2f, iconScreenMin.Y + 1f),
                new Vector2F(iconScreenMax.X - 2f, iconScreenMax.Y - 1f), iconOverride, selected.IconColor);
            if (iconHovered)
            {
                ImGui.SetTooltip(Loc.T("Change icon"));
            }

            ImGui.SameLine(0f, 6f);

            bool active = selected.Active;
            if (ImGui.Checkbox("##ObjectActive", ref active))
            {
                editor.BeforeChange();
                selected.Active = active;
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip(Loc.T("Active"));
            }

            ImGui.SameLine(0f, 6f);
            float staticWidth = ImGui.GetFrameHeight() + EditorUi.MeasureText(Loc.T("Static")).X + 10f;
            float nameWidth = MathF.Max(76f, ImGui.GetContentRegionAvail().X - staticWidth - 6f);
            ImGui.SetNextItemWidth(nameWidth);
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

            ImGui.SameLine(0f, 6f);
            bool isStatic = selected.Static;
            if (ImGui.Checkbox(Loc.T("Static") + "##ObjectStatic", ref isStatic))
            {
                editor.BeforeChange();
                selected.Static = isStatic;
            }

            ImGui.Dummy(new Vector2F(0f, 2f));
            RenderTagAndLayerRow(editor, selected);

            ImGui.Dummy(new Vector2F(0f, 1f));
            bool visible = selected.Visible;
            if (ImGui.Checkbox(Loc.T("Visible") + "##ObjectVisible", ref visible))
            {
                editor.BeforeChange();
                selected.Visible = visible;
            }

            ImGui.SameLine(0f, 12f);
            bool locked = selected.Locked;
            if (ImGui.Checkbox(Loc.T("Locked") + "##ObjectLocked", ref locked))
            {
                editor.BeforeChange();
                selected.Locked = locked;
            }

            ImGui.Dummy(new Vector2F(0f, 2f));
            RenderObjectIconPicker(editor, selected);
            ImGui.PopId();
        }

        /// <summary>Renders the tag and layer dropdowns below the object header.</summary>
        private void RenderTagAndLayerRow(EditorState editor, SceneObject selected)
        {
            ProjectTagLayerSettings settings = SpaceWork?.TagLayerSettings ?? ProjectTagLayerSettings.CreateDefault();
            float available = MathF.Max(160f, ImGui.GetContentRegionAvail().X);
            float tagLabelWidth = EditorUi.MeasureText(Loc.T("Tag")).X;
            float layerLabelWidth = EditorUi.MeasureText(Loc.T("Layer")).X;
            float tagFieldWidth = MathF.Max(64f, (available - tagLabelWidth - layerLabelWidth - 24f) * 0.54f);
            ImGui.AlignTextToFramePadding();
            ImGui.TextColored(EditorTheme.TextSecondary, Loc.T("Tag"));
            ImGui.SameLine(0f, 4f);
            ImGui.SetNextItemWidth(tagFieldWidth);
            string currentTag = string.IsNullOrWhiteSpace(selected.Tag) ? "Untagged" : selected.Tag;
            if (ImGui.BeginCombo("##ObjectTag", currentTag))
            {
                List<string> allTags = settings.GetAllTags();
                bool hasCurrent = false;
                for (int i = 0; i < allTags.Count; i++)
                {
                    string tag = allTags[i];
                    bool isCurrent = string.Equals(tag, currentTag, StringComparison.Ordinal);
                    if (isCurrent)
                    {
                        hasCurrent = true;
                    }

                    if (ImGui.Selectable(tag + "##ObjectTagItem" + i, isCurrent))
                    {
                        editor.BeforeChange();
                        selected.Tag = tag;
                    }
                }

                if (!hasCurrent && ImGui.Selectable(currentTag + "##ObjectTagCustom", true))
                {
                    editor.BeforeChange();
                    selected.Tag = currentTag;
                }

                RenderAddTagControls(editor, selected);
                ImGui.EndCombo();
            }

            ImGui.SameLine(0f, 10f);
            ImGui.AlignTextToFramePadding();
            ImGui.TextColored(EditorTheme.TextSecondary, Loc.T("Layer"));
            ImGui.SameLine(0f, 4f);
            ImGui.SetNextItemWidth(MathF.Max(56f, ImGui.GetContentRegionAvail().X));
            if (ImGui.BeginCombo("##ObjectLayer", LayerName(settings, selected.Layer)))
            {
                for (int i = 0; i < ProjectTagLayerSettings.LayerCount; i++)
                {
                    if (ImGui.Selectable(LayerName(settings, i) + "##ObjectLayerItem" + i, i == selected.Layer))
                    {
                        editor.BeforeChange();
                        selected.Layer = i;
                    }
                }

                RenderAddLayerControls(editor, selected);
                ImGui.EndCombo();
            }
        }

        /// <summary>Renders the icon picker popup opened from the object header icon button.</summary>
        private void RenderObjectIconPicker(EditorState editor, SceneObject selected)
        {
            if (!ImGui.BeginPopup("##ObjectIconPicker"))
            {
                return;
            }

            ImGui.TextDisabled(Loc.T("Change icon"));
            ImGui.Separator();
            const int columns = 6;
            const float cell = 28f;
            ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2F(4f, 4f));
            for (int i = 0; i < GameObjectIcons.Options.Length; i++)
            {
                SceneObjectIcon option = GameObjectIcons.Options[i];
                if (i % columns != 0)
                {
                    ImGui.SameLine();
                }

                ImGui.PushId("ObjectIconOption" + (int) option);
                Vector2F cellMin = ImGui.GetCursorScreenPos();
                bool clicked = ImGui.InvisibleButton("##IconOption", new Vector2F(cell, cell));
                bool hovered = ImGui.IsItemHovered();
                Vector2F cellMax = new Vector2F(cellMin.X + cell, cellMin.Y + cell);
                ImDrawListPtr drawList = ImGui.GetWindowDrawList();
                bool active = option == selected.Icon;
                if (active)
                {
                    drawList.AddRectFilled(cellMin, cellMax, ImGui.GetColorU32(EditorTheme.Selection), 4f);
                    drawList.AddRect(cellMin, cellMax, ImGui.GetColorU32(EditorTheme.Accent), 4f,
                        ImDrawFlags.None, 1f);
                }
                else if (hovered)
                {
                    drawList.AddRectFilled(cellMin, cellMax, ImGui.GetColorU32(EditorTheme.SurfaceHover), 4f);
                    drawList.AddRect(cellMin, cellMax, ImGui.GetColorU32(EditorTheme.BorderStrong), 4f,
                        ImDrawFlags.None, 1f);
                }

                GameObjectIcons.Draw(drawList, option,
                    new Vector2F(cellMin.X + 5f, cellMin.Y + 5f),
                    new Vector2F(cellMax.X - 5f, cellMax.Y - 5f), null,
                    active ? selected.IconColor : null);
                if (hovered)
                {
                    ImGui.SetTooltip(GameObjectIcons.Label(option));
                }

                if (clicked)
                {
                    if (selected.Icon != option)
                    {
                        editor.BeforeChange();
                        selected.Icon = option;
                    }

                    ImGui.CloseCurrentPopup();
                }

                ImGui.PopId();
            }

            ImGui.PopStyleVar();
            RenderObjectIconColorPicker(editor, selected);
            ImGui.EndPopup();
        }

        /// <summary>Renders the palette and custom color picker for the selected object icon.</summary>
        private static void RenderObjectIconColorPicker(EditorState editor, SceneObject selected)
        {
            ImGui.Dummy(new Vector2F(0f, 3f));
            ImGui.TextDisabled(Loc.T("Icon Color"));
            ImGui.Separator();
            const int columns = 7;
            const float swatch = 22f;
            ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2F(4f, 4f));
            for (int i = 0; i < GameObjectIcons.ColorPalette.Length; i++)
            {
                string hex = GameObjectIcons.ColorPalette[i].Hex;
                if (i % columns != 0)
                {
                    ImGui.SameLine();
                }

                ImGui.PushId("IconColorSwatch" + i);
                Vector2F min = ImGui.GetCursorScreenPos();
                bool clicked = ImGui.InvisibleButton("##IconColorSwatch", new Vector2F(swatch, swatch));
                bool hovered = ImGui.IsItemHovered();
                Vector2F max = new Vector2F(min.X + swatch, min.Y + swatch);
                Vector4F color = hex.Length == 0
                    ? GameObjectIcons.ColorFor(selected.Icon)
                    : EditorTheme.FromHex(hex, EditorTheme.TextPrimary);
                ImDrawListPtr drawList = ImGui.GetWindowDrawList();
                drawList.AddRectFilled(min, max, ImGui.GetColorU32(color), 3f);
                bool activeSwatch = hex.Length == 0
                    ? !GameObjectIcons.IsValidHexColor(selected.IconColor)
                    : string.Equals(hex, selected.IconColor, StringComparison.OrdinalIgnoreCase);
                if (activeSwatch)
                {
                    drawList.AddRect(min, max, ImGui.GetColorU32(EditorTheme.TextPrimary), 3f,
                        ImDrawFlags.None, 2f);
                }
                else if (hovered)
                {
                    drawList.AddRect(min, max, ImGui.GetColorU32(EditorTheme.AccentHover), 3f,
                        ImDrawFlags.None, 1.5f);
                }
                else
                {
                    drawList.AddRect(min, max, ImGui.GetColorU32(EditorTheme.BorderStrong), 3f,
                        ImDrawFlags.None, 1f);
                }

                if (hex.Length == 0)
                {
                    drawList.AddLine(new Vector2F(min.X + 5f, max.Y - 5f),
                        new Vector2F(max.X - 5f, min.Y + 5f), ImGui.GetColorU32(EditorTheme.Background), 2f);
                }

                if (hovered)
                {
                    ImGui.SetTooltip(hex.Length == 0 ? Loc.T("Default") : hex);
                }

                if (clicked)
                {
                    if (!string.Equals(selected.IconColor, hex, StringComparison.OrdinalIgnoreCase))
                    {
                        editor.BeforeChange();
                        selected.IconColor = hex;
                    }
                }

                ImGui.PopId();
            }

            ImGui.PopStyleVar();
            Vector4F effective = GameObjectIcons.ResolveColor(selected.Icon, selected.IconColor);
            Vector4F custom = new Vector4F(effective.X, effective.Y, effective.Z, 1f);
            ImGui.Dummy(new Vector2F(0f, 2f));
            ImGui.TextDisabled(Loc.T("Custom Color"));
            bool colorEdited = EditorUi.ColorEdit("##ObjectIconCustomColor", ref custom);
            bool changeStarted = ImGui.IsItemActivated();
            if (changeStarted)
            {
                editor.BeforeChange();
            }

            if (colorEdited)
            {
                string hexColor = EditorTheme.ToHex(new Vector4F(custom.X, custom.Y, custom.Z, 1f));
                if (!string.Equals(selected.IconColor, hexColor, StringComparison.OrdinalIgnoreCase))
                {
                    if (!changeStarted)
                    {
                        editor.BeforeChange();
                    }

                    selected.IconColor = hexColor;
                }
            }
        }

        /// <summary>Renders inline controls to create and assign a new project tag.</summary>
        private void RenderAddTagControls(EditorState editor, SceneObject selected)
        {
            ImGui.Separator();
            ImGui.TextDisabled(Loc.T("Add new tag"));
            ImGui.SetNextItemWidth(176f);
            bool submitted = ImGui.InputTextWithHint("##NewTagName", Loc.T("New tag name"),
                ref _newTagName, (uint) ProjectTagLayerSettings.MaxNameLength,
                ImGuiInputTextFlags.EnterReturnsTrue);
            bool clicked = ImGui.Button(Loc.T("Add") + "##AddTagButton");
            if ((submitted || clicked) && TryAddTagFromInspector(editor, selected))
            {
                ImGui.CloseCurrentPopup();
                return;
            }

            if (!string.IsNullOrEmpty(_tagError))
            {
                ImGui.TextColored(EditorTheme.Error, Loc.T(_tagError));
            }
        }

        /// <summary>Renders inline controls to create and assign a new project layer.</summary>
        private void RenderAddLayerControls(EditorState editor, SceneObject selected)
        {
            ImGui.Separator();
            ImGui.TextDisabled(Loc.T("Add new layer"));
            ImGui.SetNextItemWidth(176f);
            bool submitted = ImGui.InputTextWithHint("##NewLayerName", Loc.T("New layer name"),
                ref _newLayerName, (uint) ProjectTagLayerSettings.MaxNameLength,
                ImGuiInputTextFlags.EnterReturnsTrue);
            bool clicked = ImGui.Button(Loc.T("Add") + "##AddLayerButton");
            if ((submitted || clicked) && TryAddLayerFromInspector(editor, selected))
            {
                ImGui.CloseCurrentPopup();
                return;
            }

            if (!string.IsNullOrEmpty(_layerError))
            {
                ImGui.TextColored(EditorTheme.Error, Loc.T(_layerError));
            }
        }

        /// <summary>
        /// Tries the add tag from inspector using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="selected">The selected</param>
        /// <returns>The bool</returns>
        private bool TryAddTagFromInspector(EditorState editor, SceneObject selected)
        {
            string error = string.Empty;
            if (SpaceWork == null || !SpaceWork.TryAddTag(_newTagName, out string tag, out error))
            {
                _tagError = error ?? string.Empty;
                return false;
            }

            editor.BeforeChange();
            selected.Tag = tag;
            _newTagName = string.Empty;
            _tagError = string.Empty;
            return true;
        }

        /// <summary>
        /// Tries the add layer from inspector using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="selected">The selected</param>
        /// <returns>The bool</returns>
        private bool TryAddLayerFromInspector(EditorState editor, SceneObject selected)
        {
            string error = string.Empty;
            if (SpaceWork == null || !SpaceWork.TryAddLayer(_newLayerName, out int layer, out error))
            {
                _layerError = error ?? string.Empty;
                return false;
            }

            editor.BeforeChange();
            selected.Layer = layer;
            _newLayerName = string.Empty;
            _layerError = string.Empty;
            return true;
        }

        /// <summary>Renders the always-present Transform component as a collapsible Unity-style card.</summary>
        private void RenderTransformComponent(EditorState editor, SceneObject selected)
        {
            ComponentHeaderState header = BeginComponent("obj" + selected.Id + ":transform", Loc.T("Transform"),
                InspectorIconKind.Transform, true, true, false, false);
            if (header.Open)
            {
                float positionX = selected.Position.X;
                float positionY = selected.Position.Y;
                float positionZ = 0f;
                if (DragVector3Row(editor, Loc.T("Position"), ref positionX, true, ref positionY, true,
                        ref positionZ, false, 1f, -100000f, 100000f))
                {
                    selected.Position = new Vector2F(positionX, positionY);
                }

                float rotationX = 0f;
                float rotationY = 0f;
                float rotationZ = selected.Rotation;
                if (DragVector3Row(editor, Loc.T("Rotation"), ref rotationX, false, ref rotationY, false,
                        ref rotationZ, true, 1f, -36000f, 36000f))
                {
                    selected.Rotation = rotationZ;
                }

                float scaleX = selected.Scale.X;
                float scaleY = selected.Scale.Y;
                float scaleZ = 1f;
                if (DragVector3Row(editor, Loc.T("Scale"), ref scaleX, true, ref scaleY, true,
                        ref scaleZ, false, 0.01f, 0.05f, 100f))
                {
                    selected.Scale = new Vector2F(scaleX, scaleY);
                }

                float buttonWidth = MathF.Min(190f, MathF.Max(120f, ImGui.GetContentRegionAvail().X));
                ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0f, ImGui.GetContentRegionAvail().X - buttonWidth));
                ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Surface);
                if (ImGui.Button(Loc.T("Reset Transform") + "##ResetTransform",
                        new Vector2F(buttonWidth, 22f)))
                {
                    editor.BeforeChange();
                    selected.Position = new Vector2F(0f, 0f);
                    selected.Rotation = 0f;
                    selected.Scale = new Vector2F(1f, 1f);
                }

                ImGui.PopStyleColor();
            }

            EndComponent(header);
        }

        /// <summary>Renders the optional Renderer component as a collapsible Unity-style card.</summary>
        private void RenderRendererComponent(EditorState editor, SceneObject selected)
        {
            ComponentHeaderState header = BeginComponent("obj" + selected.Id + ":renderer", Loc.T("Renderer"),
                InspectorIconKind.Renderer, true, true, false, true);
            if (header.RemoveRequested)
            {
                EndComponent(header);
                editor.RemoveComponent(selected, SceneComponentKind.Renderer);
                return;
            }

            if (header.Open)
            {
                string[] shapeNames = {"Rectangle", "Circle", "Triangle", "Capsule", "Empty", "Line", "Polygon", "Text"};
                int shapeIndex = (int) selected.Shape;
                if (BeginComboRow(Loc.T("Shape"), Loc.T(shapeNames[Math.Clamp(shapeIndex, 0, shapeNames.Length - 1)])))
                {
                    for (int i = 0; i < shapeNames.Length; i++)
                    {
                        if (ImGui.Selectable(Loc.T(shapeNames[i]) + "##RendererShape" + i, i == shapeIndex))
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
                if (ColorRow(editor, Loc.T("Color"), ref color))
                {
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
                    if (DragInt(editor, Loc.T("Sides"), ref sides, 0.1f, 3, 64))
                    {
                        selected.PolygonSides = Math.Clamp(sides, 3, 64);
                    }
                }

                if (selected.Shape == SceneShapeKind.Text)
                {
                    if (InputTextRow(editor, _textBuffer, Loc.T("Text"), 256))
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

                if (selected.Shape != SceneShapeKind.Empty && selected.Shape != SceneShapeKind.Line &&
                    selected.Shape != SceneShapeKind.Text)
                {
                    if (InputTextRow(editor, _texturePathBuffer, Loc.T("Sprite / Texture"), 256))
                    {
                        selected.TexturePath = _texturePathBuffer.Text;
                        _syncedTexturePath = selected.TexturePath;
                    }

                    int columns = selected.SpriteColumns;
                    if (DragInt(editor, Loc.T("Sheet Columns"), ref columns, 0.1f, 1, 64))
                    {
                        selected.SpriteColumns = Math.Max(1, columns);
                    }

                    int rows = selected.SpriteRows;
                    if (DragInt(editor, Loc.T("Sheet Rows"), ref rows, 0.1f, 1, 64))
                    {
                        selected.SpriteRows = Math.Max(1, rows);
                    }

                    int frame = selected.SpriteFrame;
                    if (DragInt(editor, Loc.T("Sheet Frame"), ref frame, 0.1f, 0, 4095))
                    {
                        selected.SpriteFrame = Math.Max(0, frame);
                    }

                    bool flipX = selected.FlipX;
                    if (CheckboxRow(Loc.T("Flip X"), ref flipX))
                    {
                        editor.BeforeChange();
                        selected.FlipX = flipX;
                    }

                    bool flipY = selected.FlipY;
                    if (CheckboxRow(Loc.T("Flip Y"), ref flipY))
                    {
                        editor.BeforeChange();
                        selected.FlipY = flipY;
                    }
                }
            }

            EndComponent(header);
        }

        /// <summary>Renders the optional Physics 2D component as a collapsible Unity-style card.</summary>
        private void RenderPhysicsComponent(EditorState editor, SceneObject selected, bool editingEnabled)
        {
            ComponentHeaderState header = BeginComponent("obj" + selected.Id + ":physics2d", Loc.T("Physics 2D"),
                InspectorIconKind.Physics, true, selected.PhysicsEnabled, true, true);
            if (header.CheckChanged)
            {
                editor.BeforeChange();
                selected.PhysicsEnabled = !selected.PhysicsEnabled;
            }

            if (header.RemoveRequested)
            {
                EndComponent(header);
                editor.RemoveComponent(selected, SceneComponentKind.Physics2D);
                return;
            }

            if (header.Open)
            {
                ImGui.BeginDisabled(!selected.PhysicsEnabled);
                bool isTrigger = selected.IsTrigger;
                if (CheckboxRow(Loc.T("Trigger"), ref isTrigger))
                {
                    editor.BeforeChange();
                    selected.IsTrigger = isTrigger;
                }

                bool fixedRotation = selected.FixedRotation;
                if (CheckboxRow(Loc.T("Fixed Rotation"), ref fixedRotation))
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

            EndComponent(header);
        }

        /// <summary>Renders sorting layer, material and draw order as a collapsible card.</summary>
        private void RenderOrderComponent(EditorState editor, SceneObject selected)
        {
            ComponentHeaderState header = BeginComponent("obj" + selected.Id + ":order", Loc.T("Order"),
                InspectorIconKind.Order, true, true, false, false);
            if (header.Open)
            {
                SceneSortingLayer currentSortingLayer = editor.Scene.FindSortingLayer(selected.SortingLayerId);
                string sortingLayerLabel = currentSortingLayer != null
                    ? currentSortingLayer.Name
                    : Loc.T("Default") + " (" + selected.SortingLayerId + ")";
                if (BeginComboRow(Loc.T("Sorting Layer"), sortingLayerLabel))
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
                if (BeginComboRow(Loc.T("Material"), materialLabel))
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

                int order = selected.Order;
                if (DragInt(editor, Loc.T("Order"), ref order, 0.1f, -10000, 10000))
                {
                    selected.Order = order;
                }
            }

            EndComponent(header);
        }

        /// <summary>Renders the centered Unity-style Add Component button and its searchable picker popup.</summary>
        private void RenderAddComponentButton(EditorState editor, SceneObject selected)
        {
            ImGui.Dummy(new Vector2F(0f, 6f));
            float available = MathF.Max(120f, ImGui.GetContentRegionAvail().X);
            float buttonWidth = MathF.Min(available, MathF.Max(180f, available * 0.78f));
            float startX = ImGui.GetCursorPosX();
            ImGui.SetCursorPosX(startX + MathF.Max(0f, (available - buttonWidth) * 0.5f));
            ImGui.BeginDisabled(editor.IsPlaying);
            ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Surface);
            ImGui.PushStyleColor(ImGuiCol.ButtonHovered, EditorTheme.SurfaceHover);
            ImGui.PushStyleColor(ImGuiCol.ButtonActive, EditorTheme.SurfacePressed);
            bool clicked = ImGui.Button(Loc.T("Add Component"), new Vector2F(buttonWidth, 28f));
            ImGui.PopStyleColor(3);
            ImGui.EndDisabled();
            if (clicked || _requestComponentPopupForTests)
            {
                _requestComponentPopupForTests = false;
                ImGui.OpenPopup("AddComponentPopup");
            }

            ImGui.SetNextWindowSizeConstraints(new Vector2F(340f, 180f), new Vector2F(340f, 560f));
            if (ImGui.BeginPopup("AddComponentPopup"))
            {
                RenderAddComponentPickerContents(editor, selected);
                ImGui.EndPopup();
            }
        }

        /// <summary>Renders the searchable Unity-style component picker contents.</summary>
        private void RenderAddComponentPickerContents(EditorState editor, SceneObject selected)
        {
            if (ImGui.IsWindowAppearing())
            {
                _componentSearch = string.Empty;
                ImGui.SetKeyboardFocusHere();
            }

            ImGui.SetNextItemWidth(-1f);
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2F(28f, 6f));
            bool submitted = ImGui.InputTextWithHint("##ComponentSearch", Loc.T("Search components..."),
                ref _componentSearch, 64, ImGuiInputTextFlags.EnterReturnsTrue);
            Vector2F searchMin = ImGui.GetItemRectMin();
            Vector2F searchMax = ImGui.GetItemRectMax();
            float iconTop = searchMin.Y + ((searchMax.Y - searchMin.Y - 14f) * 0.5f);
            EditorIcons.Draw(ImGui.GetWindowDrawList(), EditorIconKind.Search,
                new Vector2F(searchMin.X + 8f, iconTop),
                new Vector2F(searchMin.X + 22f, iconTop + 14f),
                ImGui.GetColorU32(EditorTheme.TextMuted));
            ImGui.PopStyleVar();

            string query = (_componentSearch ?? string.Empty).Trim();
            List<SceneComponentKind> matches = SearchAvailableComponents(query, selected);
            if (submitted && !editor.IsPlaying)
            {
                SceneComponentKind? autoAdd = ResolveEnterAddComponent(query, matches);
                if (autoAdd.HasValue)
                {
                    editor.AddComponent(selected, autoAdd.Value);
                    ImGui.CloseCurrentPopup();
                    return;
                }
            }

            ImGui.Dummy(new Vector2F(0f, 2f));
            DrawCenteredMutedLabel(Loc.T("Component"));
            ImGui.Separator();

            if (query.Length == 0)
            {
                float categoriesHeight = MathF.Min(240f, (ComponentCategoryOrder.Length * 25f) + 4f);
                SceneComponentKind? pickedFromCategory = null;
                if (ImGui.BeginChild("##AddComponentCategories", new Vector2F(0f, categoriesHeight), false))
                {
                    bool anyAvailable = false;
                    for (int c = 0; c < ComponentCategoryOrder.Length; c++)
                    {
                        string category = ComponentCategoryOrder[c];
                        bool categoryAvailable = CategoryHasAvailableComponent(category, selected);
                        anyAvailable |= categoryAvailable;
                        if (!ImGui.BeginMenu(Loc.T(category), categoryAvailable))
                        {
                            continue;
                        }

                        for (int i = 0; i < ComponentCatalog.Length; i++)
                        {
                            SceneComponentKind kind = ComponentCatalog[i];
                            if (!string.Equals(GetComponentCategoryKey(kind), category, StringComparison.Ordinal) ||
                                selected.HasComponent(kind))
                            {
                                continue;
                            }

                            if (ImGui.MenuItem(ComponentLabel(kind) + "##addComponent" + i))
                            {
                                pickedFromCategory = kind;
                                break;
                            }
                        }

                        ImGui.EndMenu();
                        if (pickedFromCategory.HasValue)
                        {
                            break;
                        }
                    }

                    if (!anyAvailable)
                    {
                        ImGui.TextDisabled(Loc.T("All components attached."));
                    }
                }

                ImGui.EndChild();
                if (pickedFromCategory.HasValue)
                {
                    editor.AddComponent(selected, pickedFromCategory.Value);
                    ImGui.CloseCurrentPopup();
                    return;
                }
            }
            else if (matches.Count == 0)
            {
                ImGui.Dummy(new Vector2F(0f, 2f));
                DrawCenteredMutedLabel(Loc.T("No components found."));
                ImGui.Dummy(new Vector2F(0f, 2f));
            }
            else
            {
                float matchesHeight = MathF.Min(240f, MathF.Max(30f, (matches.Count * 25f) + 4f));
                SceneComponentKind? pickedFromSearch = null;
                if (ImGui.BeginChild("##AddComponentResults", new Vector2F(0f, matchesHeight), false))
                {
                    string lastCategory = string.Empty;
                    for (int i = 0; i < matches.Count; i++)
                    {
                        SceneComponentKind kind = matches[i];
                        string category = GetComponentCategoryKey(kind);
                        if (!string.Equals(category, lastCategory, StringComparison.Ordinal))
                        {
                            if (lastCategory.Length > 0)
                            {
                                ImGui.Dummy(new Vector2F(0f, 2f));
                            }

                            ImGui.TextDisabled(Loc.T(category));
                            lastCategory = category;
                        }

                        float rowWidth = MathF.Max(80f, ImGui.GetContentRegionAvail().X);
                        if (ImGui.Selectable(ComponentLabel(kind) + "##addComponentSearch" + i, false,
                                ImGuiSelectableFlags.None, new Vector2F(rowWidth, 0f)))
                        {
                            pickedFromSearch = kind;
                            break;
                        }
                    }
                }

                ImGui.EndChild();
                if (pickedFromSearch.HasValue)
                {
                    editor.AddComponent(selected, pickedFromSearch.Value);
                    ImGui.CloseCurrentPopup();
                    return;
                }
            }

            ImGui.Separator();
            ImGui.TextDisabled(Loc.T("Custom Component"));
            ImGui.SetNextItemWidth(-1f);
            bool customSubmitted = ImGui.InputTextWithHint("##NewCustomComponentName",
                Loc.T("Custom component name"), ref _newCustomComponentName,
                (uint) SceneCustomComponent.MaxNameLength, ImGuiInputTextFlags.EnterReturnsTrue);
            if (customSubmitted && TryAddCustomComponent(editor, selected))
            {
                ImGui.CloseCurrentPopup();
                return;
            }

            bool canAddCustom = !editor.IsPlaying && !string.IsNullOrWhiteSpace(_newCustomComponentName);
            ImGui.BeginDisabled(!canAddCustom);
            if (ImGui.Button(Loc.T("Add Custom Component") + "##AddCustomComponentButton",
                    new Vector2F(MathF.Max(120f, ImGui.GetContentRegionAvail().X), 26f)) &&
                TryAddCustomComponent(editor, selected))
            {
                ImGui.EndDisabled();
                ImGui.CloseCurrentPopup();
                return;
            }

            ImGui.EndDisabled();
        }

        /// <summary>
        /// Tries the add custom component using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="selected">The selected</param>
        /// <returns>The bool</returns>
        private bool TryAddCustomComponent(EditorState editor, SceneObject selected)
        {
            if (editor.IsPlaying || string.IsNullOrWhiteSpace(_newCustomComponentName))
            {
                return false;
            }

            if (editor.AddCustomComponent(selected, _newCustomComponentName) == null)
            {
                return false;
            }

            _newCustomComponentName = string.Empty;
            return true;
        }

        /// <summary>Centers a muted section label across the current content width.</summary>
        private static void DrawCenteredMutedLabel(string text)
        {
            float available = ImGui.GetContentRegionAvail().X;
            float textWidth = EditorUi.MeasureText(text).X;
            float startX = ImGui.GetCursorPosX();
            ImGui.SetCursorPosX(startX + MathF.Max(0f, (available - textWidth) * 0.5f));
            ImGui.TextDisabled(text);
        }

        /// <summary>Returns the Unity-style category key for a built-in component.</summary>
        internal static string GetComponentCategoryKey(SceneComponentKind kind)
        {
            switch (kind)
            {
                case SceneComponentKind.Renderer:
                    return "Rendering";
                case SceneComponentKind.Physics2D:
                    return "Physics";
                case SceneComponentKind.Animator:
                    return "Animation";
                case SceneComponentKind.AudioSource:
                    return "Audio";
                case SceneComponentKind.GameplayBehavior:
                case SceneComponentKind.NodeScript:
                    return "Scripts";
                default:
                    return "Component";
            }
        }

        /// <summary>Returns whether a category has at least one unattached component.</summary>
        private static bool CategoryHasAvailableComponent(string categoryKey, SceneObject selected)
        {
            for (int i = 0; i < ComponentCatalog.Length; i++)
            {
                SceneComponentKind kind = ComponentCatalog[i];
                if (string.Equals(GetComponentCategoryKey(kind), categoryKey, StringComparison.Ordinal) &&
                    !selected.HasComponent(kind))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Filters unattached components by multi-token, case-insensitive name/category query.</summary>
        internal static List<SceneComponentKind> SearchAvailableComponents(string query, SceneObject selected)
        {
            List<SceneComponentKind> matches = new List<SceneComponentKind>();
            string[] tokens = (query ?? string.Empty).Trim().Split(new[] {' ', '\t'}, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < ComponentCatalog.Length; i++)
            {
                SceneComponentKind kind = ComponentCatalog[i];
                if (selected != null && selected.HasComponent(kind))
                {
                    continue;
                }

                string haystack = ComponentLabel(kind) + " " + kind + " " + Loc.T(GetComponentCategoryKey(kind));
                bool match = true;
                for (int t = 0; t < tokens.Length; t++)
                {
                    if (haystack.IndexOf(tokens[t], StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        match = false;
                        break;
                    }
                }

                if (match)
                {
                    matches.Add(kind);
                }
            }

            return matches;
        }

        /// <summary>Selects the single exact/first result when Enter is pressed in the search field.</summary>
        private static SceneComponentKind? ResolveEnterAddComponent(string query, List<SceneComponentKind> matches)
        {
            if (matches.Count == 0)
            {
                return null;
            }

            for (int i = 0; i < matches.Count; i++)
            {
                if (string.Equals(ComponentLabel(matches[i]), query, StringComparison.OrdinalIgnoreCase))
                {
                    return matches[i];
                }
            }

            return matches.Count == 1 ? matches[0] : (SceneComponentKind?) null;
        }

        /// <summary>Opens the GameObject icon popup on the next render; used by native UI tests.</summary>
        internal void RequestIconPickerForTests()
        {
            _requestIconPopupForTests = true;
        }

        /// <summary>Gets or sets the current component search text; used by native UI tests.</summary>
        internal string ComponentSearchText
        {
            get => _componentSearch;
            set => _componentSearch = value ?? string.Empty;
        }

        /// <summary>Opens the picker popup on the next render; used by native UI tests.</summary>
        internal void RequestComponentPickerForTests()
        {
            _requestComponentPopupForTests = true;
        }

        /// <summary>Renders duplicate, delete and frame actions in a compact footer row.</summary>
        private void RenderObjectActions(EditorState editor, bool editingEnabled)
        {
            ImGui.Dummy(new Vector2F(0f, 4f));
            ImGui.BeginDisabled(!editingEnabled);
            if (ImGui.Button(Loc.T("Duplicate") + "##InspectorDuplicate"))
            {
                editor.DuplicateSelected();
            }

            ImGui.SameLine(0f, 6f);
            if (ImGui.Button(Loc.T("Delete") + "##InspectorDelete"))
            {
                editor.DeleteSelected();
                ImGui.EndDisabled();
                return;
            }

            ImGui.EndDisabled();
            ImGui.SameLine(0f, 6f);
            if (ImGui.Button(Loc.T("Frame") + "##InspectorFrame"))
            {
                editor.FrameSelected();
            }
        }

        /// <summary>
        /// Renders the custom components section using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="selected">The selected</param>
        private void RenderCustomComponentsSection(EditorState editor, SceneObject selected)
        {
            if (selected.CustomComponents == null)
            {
                selected.CustomComponents = new List<SceneCustomComponent>();
            }

            for (int i = 0; i < selected.CustomComponents.Count; i++)
            {
                SceneCustomComponent component = selected.CustomComponents[i];
                if (component == null)
                {
                    continue;
                }

                string componentId = "obj" + selected.Id + ":custom" +
                                     (component.LocalId > 0 ? component.LocalId : 1000 + i);
                string title = string.IsNullOrWhiteSpace(component.Name) ? Loc.T("Component") : component.Name;
                ComponentHeaderState header = BeginComponent(componentId, title, InspectorIconKind.Script,
                    true, component.Enabled, true, true);
                if (header.CheckChanged)
                {
                    editor.BeforeChange();
                    component.Enabled = !component.Enabled;
                }

                if (header.RemoveRequested)
                {
                    EndComponent(header);
                    editor.RemoveCustomComponent(selected, component);
                    return;
                }

                if (header.Open)
                {
                    ImGui.BeginDisabled(editor.IsPlaying);
                    string componentName = component.Name ?? string.Empty;
                    if (InputTextRow(editor, ref componentName, Loc.T("Name"),
                            (uint) SceneCustomComponent.MaxNameLength))
                    {
                        string normalized = SceneCustomComponent.NormalizeName(componentName);
                        if (normalized.Length > 0 &&
                            (string.Equals(normalized, component.Name, StringComparison.OrdinalIgnoreCase) ||
                             !selected.HasCustomComponent(normalized)))
                        {
                            component.Name = normalized;
                        }
                    }

                    if (component.Properties == null)
                    {
                        component.Properties = new List<SceneCustomComponentProperty>();
                    }

                    SceneCustomComponentProperty removeProperty = null;
                    for (int propertyIndex = 0; propertyIndex < component.Properties.Count; propertyIndex++)
                    {
                        SceneCustomComponentProperty property = component.Properties[propertyIndex];
                        if (property == null)
                        {
                            continue;
                        }

                        ImGui.PushId(propertyIndex);
                        float available = MathF.Max(100f, ImGui.GetContentRegionAvail().X);
                        float labelWidth = PropertyLabelWidth(available);
                        float removeWidth = 22f;
                        ImGui.SetNextItemWidth(MathF.Max(36f, labelWidth - 4f));
                        string propertyName = property.Name ?? string.Empty;
                        bool propertyNameChanged = ImGui.InputText("##CustomPropertyName", ref propertyName,
                            (uint) SceneCustomComponent.MaxPropertyNameLength);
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

                        ImGui.SameLine(0f, 4f);
                        float valueWidth = MathF.Max(36f, available - labelWidth - removeWidth - 12f);
                        ImGui.SetNextItemWidth(valueWidth);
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

                        ImGui.SameLine(0f, 4f);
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

                    float addRowStartX = ImGui.GetCursorPosX();
                    float addRowWidth = MathF.Max(100f, ImGui.GetContentRegionAvail().X);
                    ImGui.SetCursorPosX(addRowStartX + PropertyLabelWidth(addRowWidth));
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
                }

                EndComponent(header);
            }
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
            string componentId = "obj" + selected.Id + ":animator";
            ComponentHeaderState header = BeginComponent(componentId, Loc.T("Animator"),
                InspectorIconKind.Animator, true, true, false, true);
            if (header.RemoveRequested)
            {
                EndComponent(header);
                editor.RemoveComponent(selected, SceneComponentKind.Animator);
                return;
            }

            if (header.Open)
            {
                SceneAnimationClip clip = selected.AnimationClipId > 0
                    ? editor.Scene.FindAnimationClip(selected.AnimationClipId)
                    : null;
                string clipLabel = clip != null ? clip.Name : Loc.T("None");
                if (BeginComboRow(Loc.T("Animation Clip"), clipLabel))
                {
                    if (ImGui.Selectable(Loc.T("None") + "##AnimatorClipNone", selected.AnimationClipId == 0))
                    {
                        editor.BeforeChange();
                        selected.AnimationClipId = 0;
                    }

                    for (int i = 0; i < editor.Scene.AnimationClips.Count; i++)
                    {
                        SceneAnimationClip candidate = editor.Scene.AnimationClips[i];
                        if (ImGui.Selectable(candidate.Name + "##AnimatorClip" + candidate.Id,
                                candidate.Id == selected.AnimationClipId))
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
                if (CheckboxRow(Loc.T("Animation Auto Play"), ref autoPlay))
                {
                    editor.BeforeChange();
                    selected.AnimationAutoPlay = autoPlay;
                }

                if (!editor.IsPlaying)
                {
                    ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Surface);
                    if (ImGui.Button(Loc.T("New Animation Clip") + "##NewAnimationClip"))
                    {
                        editor.AddAnimationClip(selected);
                    }

                    clip = selected.AnimationClipId > 0
                        ? editor.Scene.FindAnimationClip(selected.AnimationClipId)
                        : null;
                    if (clip != null)
                    {
                        ImGui.SameLine(0f, 6f);
                        if (ImGui.Button(Loc.T("Delete Animation Clip") + "##DeleteAnimationClip"))
                        {
                            editor.DeleteAnimationClip(clip.Id);
                            ImGui.PopStyleColor();
                            EndComponent(header);
                            return;
                        }
                    }

                    ImGui.PopStyleColor();
                }

                if (clip != null)
                {
                    RenderAnimationClipEditor(editor, clip);
                }
            }

            EndComponent(header);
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
            if (InputTextRow(editor, _clipNameBuffer, Loc.T("Name"), 128))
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
            if (CheckboxRow(Loc.T("Clip Loop"), ref loop))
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
            string componentId = "obj" + selected.Id + ":audiosource";
            ComponentHeaderState header = BeginComponent(componentId, Loc.T("Audio Source"),
                InspectorIconKind.Audio, true, selected.AudioEnabled, true, true);
            if (header.CheckChanged)
            {
                editor.BeforeChange();
                selected.AudioEnabled = !selected.AudioEnabled;
            }

            if (header.RemoveRequested)
            {
                EndComponent(header);
                editor.RemoveComponent(selected, SceneComponentKind.AudioSource);
                return;
            }

            if (header.Open)
            {
                SceneAudioClip clip = selected.AudioClipId > 0
                    ? editor.Scene.FindAudioClip(selected.AudioClipId)
                    : null;
                string clipLabel = clip != null ? clip.Name : Loc.T("None");
                if (BeginComboRow(Loc.T("Audio Clip"), clipLabel))
                {
                    if (ImGui.Selectable(Loc.T("None") + "##AudioClipNone", selected.AudioClipId == 0))
                    {
                        editor.BeforeChange();
                        selected.AudioClipId = 0;
                    }

                    for (int i = 0; i < editor.Scene.AudioClips.Count; i++)
                    {
                        SceneAudioClip candidate = editor.Scene.AudioClips[i];
                        if (ImGui.Selectable(candidate.Name + "##SceneAudioClip" + candidate.Id,
                                candidate.Id == selected.AudioClipId))
                        {
                            editor.BeforeChange();
                            selected.AudioClipId = candidate.Id;
                        }
                    }

                    ImGui.EndCombo();
                }

                bool spatial = selected.AudioSpatial;
                if (CheckboxRow(Loc.T("Spatial"), ref spatial))
                {
                    editor.BeforeChange();
                    selected.AudioSpatial = spatial;
                }

                bool playOnStart = selected.AudioPlayOnStart;
                if (CheckboxRow(Loc.T("Play On Start"), ref playOnStart))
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

                ImGui.Dummy(new Vector2F(0f, 2f));
                ImGui.BeginDisabled(!editor.IsPlaying || selected.AudioClipId == 0);
                ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Surface);
                if (ImGui.Button(Loc.T("Play Audio Source") + "##PlayAudioSource"))
                {
                    editor.RuntimeAudio?.PlayObject(selected.Id);
                }

                ImGui.SameLine(0f, 6f);
                if (ImGui.Button(Loc.T("Stop Audio Source") + "##StopAudioSource"))
                {
                    editor.RuntimeAudio?.StopObject(selected.Id);
                }

                ImGui.PopStyleColor();
                ImGui.EndDisabled();

                if (!editor.IsPlaying)
                {
                    ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Surface);
                    if (ImGui.Button(Loc.T("New Audio Clip") + "##NewAudioClip"))
                    {
                        editor.AddAudioClip(selected);
                    }

                    clip = selected.AudioClipId > 0
                        ? editor.Scene.FindAudioClip(selected.AudioClipId)
                        : null;
                    if (clip != null)
                    {
                        ImGui.SameLine(0f, 6f);
                        if (ImGui.Button(Loc.T("Delete Audio Clip") + "##DeleteAudioClip"))
                        {
                            editor.DeleteAudioClip(clip.Id);
                            ImGui.PopStyleColor();
                            EndComponent(header);
                            return;
                        }
                    }

                    ImGui.PopStyleColor();
                }

                if (clip != null)
                {
                    RenderAudioClipEditor(editor, clip);
                }
            }

            EndComponent(header);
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
            if (InputTextRow(editor, _audioClipNameBuffer, Loc.T("Name"), 128))
            {
                clip.Name = _audioClipNameBuffer.Text;
                _syncedAudioClipName = clip.Name;
            }

            if (InputTextRow(editor, _audioResourceBuffer, Loc.T("Resource"), 256))
            {
                clip.Resource = _audioResourceBuffer.Text;
                _syncedAudioResource = clip.Resource;
            }

            int busIndex = (int) clip.Bus;
            if (busIndex < 0 || busIndex >= _audioBusNames.Length)
            {
                busIndex = (int) AudioBus.Effects;
            }

            if (BeginComboRow(Loc.T("Audio Bus"), Loc.T(_audioBusNames[busIndex])))
            {
                for (int i = 0; i < _audioBusNames.Length; i++)
                {
                    if (ImGui.Selectable(Loc.T(_audioBusNames[i]) + "##AudioBus" + i, i == busIndex))
                    {
                        editor.BeforeChange();
                        clip.Bus = (AudioBus) i;
                    }
                }

                ImGui.EndCombo();
            }

            bool loop = clip.Loop;
            if (CheckboxRow(Loc.T("Audio Loop"), ref loop))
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
            if (DragInt(editor, Loc.T("Max Instances"), ref maxInstances, 0.1f, 1, 32))
            {
                clip.MaxInstances = Math.Max(1, maxInstances);
            }

            int priority = clip.Priority;
            if (DragInt(editor, Loc.T("Priority"), ref priority, 0.1f, -100, 100))
            {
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
            string componentId = "obj" + selected.Id + ":nodescript";
            ComponentHeaderState header = BeginComponent(componentId, Loc.T("Node Script"),
                InspectorIconKind.Script, true, true, false, true);
            if (header.RemoveRequested)
            {
                EndComponent(header);
                editor.RemoveComponent(selected, SceneComponentKind.NodeScript);
                return;
            }

            if (header.Open)
            {
                SceneNodeGraph graph = selected.NodeGraph;
                if (graph == null)
                {
                    ImGui.TextDisabled(Loc.T("No visual script attached."));
                    ImGui.BeginDisabled(editor.IsPlaying);
                    ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Surface);
                    if (ImGui.Button(Loc.T("Create Node Graph") + "##CreateNodeGraph"))
                    {
                        editor.EnsureNodeGraph(selected);
                    }

                    ImGui.PopStyleColor();
                    ImGui.EndDisabled();
                    EndComponent(header);
                    return;
                }

                ImGui.Text(Loc.F("Nodes: {0} · Links: {1} · {2}", graph.Nodes.Count, graph.Links.Count,
                    graph.Enabled ? Loc.T("Enabled") : Loc.T("Disabled")));
                ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Surface);
                if (ImGui.Button(Loc.T("Open Node Graph") + "##OpenNodeGraph"))
                {
                    SpaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.NodeGraph);
                }

                ImGui.SameLine(0f, 6f);
                ImGui.BeginDisabled(editor.IsPlaying);
                if (ImGui.Button(Loc.T("Delete Node Graph") + "##DeleteNodeGraph"))
                {
                    editor.DeleteNodeGraph(selected);
                }

                ImGui.EndDisabled();
                ImGui.PopStyleColor();
            }

            EndComponent(header);
        }

        /// <summary>
        /// Renders the gameplay section using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="selected">The selected</param>
        private void RenderGameplaySection(EditorState editor, SceneObject selected)
        {
            string componentId = "obj" + selected.Id + ":gameplay";
            ComponentHeaderState header = BeginComponent(componentId, Loc.T("Gameplay Behaviors"),
                InspectorIconKind.Gameplay, true, true, false, true);
            if (header.RemoveRequested)
            {
                EndComponent(header);
                editor.RemoveComponent(selected, SceneComponentKind.GameplayBehavior);
                return;
            }

            if (!header.Open)
            {
                EndComponent(header);
                return;
            }

            if (selected.Behaviors == null)
            {
                selected.Behaviors = new List<SceneBehavior>();
            }

            ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Surface);
            if (!editor.IsPlaying && ImGui.Button(Loc.T("New Behavior") + "##NewBehavior"))
            {
                editor.AddBehavior(selected, SceneBehaviorKind.PlayerController);
            }

            ImGui.PopStyleColor();
            if (selected.Behaviors.Count == 0)
            {
                ImGui.TextDisabled(Loc.T("No behavior components attached."));
                EndComponent(header);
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

            EndComponent(header);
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

        /// <summary>Draws a collapsible Unity-style component card header and pushes its id scope.</summary>
        private ComponentHeaderState BeginComponent(string id, string title, InspectorIconKind icon, bool checkVisible,
            bool checkValue, bool checkInteractive, bool removable)
        {
            ImGui.PushId(id);
            ComponentHeaderState state = new ComponentHeaderState();
            bool open = !_collapsedSections.Contains(id);
            float width = MathF.Max(120f, ImGui.GetContentRegionAvail().X);
            Vector2F min = ImGui.GetCursorScreenPos();
            Vector2F max = new Vector2F(min.X + width, min.Y + ComponentHeaderHeight);
            ImGui.InvisibleButton("##componentHeader", new Vector2F(width, ComponentHeaderHeight));
            bool hovered = ImGui.IsItemHovered();
            bool clicked = ImGui.IsItemClicked();
            bool rightClicked = ImGui.IsItemClicked(ImGuiMouseButton.Right);

            Vector2F checkMin = new Vector2F(min.X + 42f, min.Y + ((ComponentHeaderHeight - 13f) * 0.5f));
            Vector2F checkMax = new Vector2F(checkMin.X + 13f, checkMin.Y + 13f);
            Vector2F menuMin = new Vector2F(max.X - 24f, min.Y + 2f);
            Vector2F menuMax = new Vector2F(max.X - 2f, max.Y - 2f);

            if (clicked)
            {
                if (checkVisible && ImGui.IsMouseHoveringRect(checkMin, checkMax))
                {
                    if (checkInteractive)
                    {
                        state.CheckChanged = true;
                    }
                }
                else if (removable && ImGui.IsMouseHoveringRect(menuMin, menuMax))
                {
                    ImGui.OpenPopup("##componentMenu");
                }
                else
                {
                    if (open)
                    {
                        _collapsedSections.Add(id);
                    }
                    else
                    {
                        _collapsedSections.Remove(id);
                    }

                    open = !open;
                }
            }

            if (removable && rightClicked)
            {
                ImGui.OpenPopup("##componentMenu");
            }

            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            drawList.AddRectFilled(min, max, ImGui.GetColorU32(hovered ? EditorTheme.SurfaceHover : EditorTheme.PanelAlt), 3f);
            drawList.AddRect(min, max, ImGui.GetColorU32(EditorTheme.Border), 3f, ImDrawFlags.None, 1f);
            DrawFoldout(drawList, new Vector2F(min.X + 11f, min.Y + (ComponentHeaderHeight * 0.5f)), open,
                ImGui.GetColorU32(EditorTheme.TextSecondary));
            DrawComponentIcon(drawList, icon, new Vector2F(min.X + 20f, min.Y + 4f),
                new Vector2F(min.X + 36f, min.Y + 20f));
            float textX = min.X + 42f;
            if (checkVisible)
            {
                DrawInspectorCheckbox(drawList, checkMin, checkMax, checkValue, checkInteractive);
                textX = checkMax.X + 6f;
            }

            float textY = min.Y + ((ComponentHeaderHeight - ImGui.GetFontSize()) * 0.5f);
            float textWidth = MathF.Max(20f, max.X - textX - (removable ? 26f : 8f));
            EditorUi.DrawTextEllipsized(drawList, title, new Vector2F(textX, textY), textWidth,
                ImGui.GetColorU32(EditorTheme.TextPrimary));
            if (removable)
            {
                DrawKebabMenu(drawList, new Vector2F(max.X - 14f, min.Y + (ComponentHeaderHeight * 0.5f)),
                    ImGui.GetColorU32(EditorTheme.TextSecondary));
            }

            state.Open = open;
            if (removable && ImGui.BeginPopup("##componentMenu"))
            {
                if (ImGui.Selectable(Loc.T("Remove") + " " + Loc.T("Component") + "##ComponentMenuRemove"))
                {
                    state.RemoveRequested = true;
                    ImGui.CloseCurrentPopup();
                }

                ImGui.EndPopup();
            }

            if (open)
            {
                ImGui.Indent(ComponentBodyIndent);
                ImGui.Dummy(new Vector2F(0f, 2f));
            }

            return state;
        }

        /// <summary>Closes a component header scope and restores the indentation.</summary>
        private static void EndComponent(ComponentHeaderState state)
        {
            if (state.Open)
            {
                ImGui.Dummy(new Vector2F(0f, 2f));
                ImGui.Unindent(ComponentBodyIndent);
            }

            ImGui.PopId();
            ImGui.Dummy(new Vector2F(0f, 4f));
        }

        /// <summary>Returns the visible portion of an ImGui label that may contain a hidden id suffix.</summary>
        private static string PropertyVisibleLabel(string label)
        {
            if (string.IsNullOrEmpty(label))
            {
                return string.Empty;
            }

            int index = label.IndexOf("##", StringComparison.Ordinal);
            return index >= 0 ? label.Substring(0, index) : label;
        }

        /// <summary>Returns the hidden id portion of an ImGui label.</summary>
        private static string PropertyHiddenLabel(string label)
        {
            if (string.IsNullOrEmpty(label))
            {
                return "##Property";
            }

            int index = label.IndexOf("##", StringComparison.Ordinal);
            return index >= 0 ? label.Substring(index) : "##" + label;
        }

        /// <summary>Returns the width of the inspector label column for the available row width.</summary>
        private static float PropertyLabelWidth(float availableWidth)
        {
            return Math.Clamp(availableWidth * 0.40f, 82f, 150f);
        }

        /// <summary>Starts a Unity-style left-label/right-control row and returns the control width.</summary>
        private static float BeginPropertyRow(string label)
        {
            float startX = ImGui.GetCursorPosX();
            float available = MathF.Max(40f, ImGui.GetContentRegionAvail().X);
            string visible = PropertyVisibleLabel(label);
            float labelWidth = visible.Length > 0 ? PropertyLabelWidth(available) : 0f;
            if (visible.Length > 0)
            {
                ImGui.AlignTextToFramePadding();
                ImGui.TextColored(EditorTheme.TextSecondary, visible);
                ImGui.SameLine(0f, 0f);
                ImGui.SetCursorPosX(startX + labelWidth);
            }

            float controlStart = ImGui.GetCursorPosX();
            float controlWidth = MathF.Max(24f, startX + available - controlStart);
            ImGui.SetNextItemWidth(controlWidth);
            return controlWidth;
        }

        /// <summary>Returns the semantic axis colour used by transform fields.</summary>
        private static Vector4F AxisColor(string axis)
        {
            switch (axis)
            {
                case "X":
                    return EditorTheme.Error;
                case "Y":
                    return EditorTheme.Success;
                default:
                    return EditorTheme.Info;
            }
        }

        /// <summary>Draws an axis label and drag field inside a vector row.</summary>
        private static bool DrawAxisDragFloat(EditorState editor, string axis, string id, ref float value,
            float speed, float min, float max, float fieldWidth, bool enabled)
        {
            ImGui.AlignTextToFramePadding();
            ImGui.TextColored(enabled ? AxisColor(axis) : EditorTheme.TextDisabled, axis);
            ImGui.SameLine(0f, 3f);
            ImGui.SetNextItemWidth(fieldWidth);
            if (!enabled)
            {
                ImGui.BeginDisabled();
            }

            bool changed = ImGui.DragFloat(id, ref value, speed, min, max);
            if (enabled && ImGui.IsItemActivated())
            {
                editor.BeforeChange();
            }

            if (!enabled)
            {
                ImGui.EndDisabled();
            }

            return changed && enabled;
        }

        /// <summary>Draws a three-axis vector row, optionally disabling individual axes.</summary>
        private static bool DragVector3Row(EditorState editor, string label, ref float x, bool xEnabled,
            ref float y, bool yEnabled, ref float z, bool zEnabled, float speed, float min, float max)
        {
            ImGui.PushId(label);
            float width = BeginPropertyRow(label);
            float axisWidth = MathF.Max(EditorUi.MeasureText("X").X, EditorUi.MeasureText("Z").X);
            const float gap = 3f;
            const float between = 6f;
            float fieldWidth = MathF.Max(24f, (width - (axisWidth * 3f) - (gap * 3f) - (between * 2f)) / 3f);
            bool changed = DrawAxisDragFloat(editor, "X", "##x", ref x, speed, min, max, fieldWidth, xEnabled);
            ImGui.SameLine(0f, between);
            changed |= DrawAxisDragFloat(editor, "Y", "##y", ref y, speed, min, max, fieldWidth, yEnabled);
            ImGui.SameLine(0f, between);
            changed |= DrawAxisDragFloat(editor, "Z", "##z", ref z, speed, min, max, fieldWidth, zEnabled);
            ImGui.PopId();
            return changed;
        }

        /// <summary>Draws a collapsed/expanded triangle for collapsible component headers.</summary>
        private static void DrawFoldout(ImDrawListPtr drawList, Vector2F center, bool open, uint color)
        {
            if (open)
            {
                drawList.AddTriangleFilled(new Vector2F(center.X - 4f, center.Y - 2f),
                    new Vector2F(center.X + 4f, center.Y - 2f), new Vector2F(center.X, center.Y + 3f), color);
            }
            else
            {
                drawList.AddTriangleFilled(new Vector2F(center.X - 2f, center.Y - 4f),
                    new Vector2F(center.X - 2f, center.Y + 4f), new Vector2F(center.X + 3f, center.Y), color);
            }
        }

        /// <summary>Draws a Unity-style checkbox glyph inside a component header.</summary>
        private static void DrawInspectorCheckbox(ImDrawListPtr drawList, Vector2F min, Vector2F max, bool value,
            bool interactive)
        {
            drawList.AddRectFilled(min, max, ImGui.GetColorU32(EditorTheme.Background), 2f);
            drawList.AddRect(min, max,
                ImGui.GetColorU32(interactive ? EditorTheme.BorderStrong : EditorTheme.Border),
                2f, ImDrawFlags.None, 1f);
            if (!value)
            {
                return;
            }

            uint check = ImGui.GetColorU32(interactive ? EditorTheme.TextPrimary : EditorTheme.TextSecondary);
            Vector2F p0 = new Vector2F(min.X + 3f, min.Y + 7f);
            Vector2F p1 = new Vector2F(min.X + 5.5f, min.Y + 9.5f);
            Vector2F p2 = new Vector2F(max.X - 3f, min.Y + 3.5f);
            drawList.AddLine(p0, p1, check, 1.8f);
            drawList.AddLine(p1, p2, check, 1.8f);
        }

        /// <summary>Draws the three-dot component menu affordance.</summary>
        private static void DrawKebabMenu(ImDrawListPtr drawList, Vector2F center, uint color)
        {
            for (int i = -1; i <= 1; i++)
            {
                drawList.AddCircleFilled(new Vector2F(center.X, center.Y + (i * 5f)), 1.4f, color);
            }
        }

        /// <summary>Draws the object header cube glyph.</summary>
        private static void DrawObjectCubeIcon(ImDrawListPtr drawList, Vector2F min, Vector2F max)
        {
            uint color = ImGui.GetColorU32(EditorTheme.TextSecondary);
            uint fill = ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.TextSecondary, 0.12f));
            float cx = (min.X + max.X) * 0.5f;
            Vector2F top = new Vector2F(cx, min.Y + 1f);
            Vector2F leftTop = new Vector2F(min.X + 2f, min.Y + 7f);
            Vector2F rightTop = new Vector2F(max.X - 2f, min.Y + 7f);
            Vector2F mid = new Vector2F(cx, min.Y + 13f);
            Vector2F leftBottom = new Vector2F(min.X + 2f, max.Y - 7f);
            Vector2F rightBottom = new Vector2F(max.X - 2f, max.Y - 7f);
            Vector2F bottom = new Vector2F(cx, max.Y - 1f);
            drawList.AddTriangleFilled(top, leftTop, mid, fill);
            drawList.AddTriangleFilled(top, mid, rightTop, fill);
            drawList.AddLine(top, leftTop, color, 1.3f);
            drawList.AddLine(top, rightTop, color, 1.3f);
            drawList.AddLine(leftTop, mid, color, 1.3f);
            drawList.AddLine(rightTop, mid, color, 1.3f);
            drawList.AddLine(mid, leftBottom, color, 1.3f);
            drawList.AddLine(mid, rightBottom, color, 1.3f);
            drawList.AddLine(leftTop, leftBottom, color, 1.3f);
            drawList.AddLine(rightTop, rightBottom, color, 1.3f);
            drawList.AddLine(leftBottom, bottom, color, 1.3f);
            drawList.AddLine(rightBottom, bottom, color, 1.3f);
        }

        /// <summary>Draws the semantic vector icon for a component header.</summary>
        private static void DrawComponentIcon(ImDrawListPtr drawList, InspectorIconKind icon, Vector2F min, Vector2F max)
        {
            switch (icon)
            {
                case InspectorIconKind.Cube:
                    DrawObjectCubeIcon(drawList, min, max);
                    return;
                case InspectorIconKind.Transform:
                    DrawTransformIcon(drawList, min, max);
                    return;
                case InspectorIconKind.Renderer:
                    EditorIcons.Draw(drawList, EditorIconKind.Sprite, min, max, ImGui.GetColorU32(EditorTheme.Cyan));
                    return;
                case InspectorIconKind.Physics:
                    EditorIcons.Draw(drawList, EditorIconKind.Config, min, max, ImGui.GetColorU32(EditorTheme.Warning));
                    return;
                case InspectorIconKind.Animator:
                    EditorIcons.Draw(drawList, EditorIconKind.Play, min, max, ImGui.GetColorU32(EditorTheme.Success));
                    return;
                case InspectorIconKind.Audio:
                    EditorIcons.Draw(drawList, EditorIconKind.Audio, min, max, ImGui.GetColorU32(EditorTheme.Success));
                    return;
                case InspectorIconKind.Gameplay:
                    EditorIcons.Draw(drawList, EditorIconKind.Code, min, max, ImGui.GetColorU32(EditorTheme.Purple));
                    return;
                case InspectorIconKind.Script:
                    EditorIcons.Draw(drawList, EditorIconKind.Code, min, max, ImGui.GetColorU32(EditorTheme.Success));
                    return;
                case InspectorIconKind.Order:
                    EditorIcons.Draw(drawList, EditorIconKind.List, min, max, ImGui.GetColorU32(EditorTheme.Info));
                    return;
                case InspectorIconKind.Camera:
                    EditorIcons.Draw(drawList, EditorIconKind.Camera, min, max, ImGui.GetColorU32(EditorTheme.Cyan));
                    return;
                case InspectorIconKind.Details:
                    EditorIcons.Draw(drawList, EditorIconKind.Info, min, max, ImGui.GetColorU32(EditorTheme.Info));
                    return;
                default:
                    EditorIcons.Draw(drawList, EditorIconKind.Scene, min, max, ImGui.GetColorU32(EditorTheme.TextSecondary));
                    return;
            }
        }

        /// <summary>Draws the colored three-axis Transform glyph.</summary>
        private static void DrawTransformIcon(ImDrawListPtr drawList, Vector2F min, Vector2F max)
        {
            Vector2F center = new Vector2F((min.X + max.X) * 0.5f, (min.Y + max.Y) * 0.5f + 1f);
            drawList.AddLine(center, new Vector2F(max.X - 1f, center.Y + 1f),
                ImGui.GetColorU32(EditorTheme.Error), 1.8f);
            drawList.AddLine(center, new Vector2F(center.X, min.Y + 1f),
                ImGui.GetColorU32(EditorTheme.Success), 1.8f);
            drawList.AddLine(center, new Vector2F(min.X + 3f, max.Y - 2f),
                ImGui.GetColorU32(EditorTheme.Info), 1.8f);
        }

        /// <summary>Returns the display name of a logical layer index, including project custom layers.</summary>
        private string LayerName(ProjectTagLayerSettings settings, int layer)
        {
            string custom = settings != null ? settings.GetCustomLayerName(layer) : string.Empty;
            if (!string.IsNullOrEmpty(custom))
            {
                return custom;
            }

            if (layer == 0)
            {
                return Loc.T("Default");
            }

            string defaultName = ProjectTagLayerSettings.GetDefaultLayerName(layer);
            return defaultName.StartsWith("Layer ", StringComparison.Ordinal)
                ? Loc.T("Layer") + defaultName.Substring(5)
                : defaultName;
        }

        /// <summary>Draws a label/checkbox inspector row.</summary>
        private static bool CheckboxRow(string label, ref bool value, bool enabled = true)
        {
            ImGui.PushId(label);
            BeginPropertyRow(label);
            if (!enabled)
            {
                ImGui.BeginDisabled();
            }

            bool changed = ImGui.Checkbox(PropertyHiddenLabel(label), ref value);
            if (!enabled)
            {
                ImGui.EndDisabled();
            }

            ImGui.PopId();
            return changed;
        }

        /// <summary>Draws a label/input-text inspector row for a native text buffer.</summary>
        private static bool InputTextRow(EditorState editor, UiTextBuffer buffer, string label, uint maxLength)
        {
            ImGui.PushId(label);
            BeginPropertyRow(label);
            bool changed = buffer.InputText(PropertyHiddenLabel(label), maxLength);
            if (ImGui.IsItemActivated())
            {
                editor.BeforeChange();
            }

            ImGui.PopId();
            return changed;
        }

        /// <summary>Draws a label/input-text inspector row for a string value.</summary>
        private static bool InputTextRow(EditorState editor, ref string value, string label, uint maxLength)
        {
            ImGui.PushId(label);
            BeginPropertyRow(label);
            bool changed = ImGui.InputText(PropertyHiddenLabel(label), ref value, maxLength);
            if (ImGui.IsItemActivated())
            {
                editor.BeforeChange();
            }

            ImGui.PopId();
            return changed;
        }

        /// <summary>Begins a label/combo inspector row and returns whether the popup opened.</summary>
        private static bool BeginComboRow(string label, string preview)
        {
            BeginPropertyRow(label);
            return ImGui.BeginCombo(PropertyHiddenLabel(label), preview);
        }

        /// <summary>Draws a label/color inspector row and records undo on activation.</summary>
        private static bool ColorRow(EditorState editor, string label, ref Vector4F color)
        {
            ImGui.PushId(label);
            BeginPropertyRow(label);
            bool changed = EditorUi.ColorEdit(label, ref color);
            if (ImGui.IsItemActivated())
            {
                editor.BeforeChange();
            }

            ImGui.PopId();
            return changed;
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
            ImGui.PushId(label);
            BeginPropertyRow(label);
            bool changed = ImGui.DragFloat(PropertyHiddenLabel(label), ref value, speed, min, max);
            if (ImGui.IsItemActivated())
            {
                editor.BeforeChange();
            }

            ImGui.PopId();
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
            ImGui.PushId(label);
            float width = BeginPropertyRow(label);
            float axisWidth = MathF.Max(EditorUi.MeasureText("X").X, EditorUi.MeasureText("Y").X);
            const float gap = 3f;
            const float between = 6f;
            float fieldWidth = MathF.Max(24f, (width - (axisWidth * 2f) - (gap * 2f) - between) / 2f);
            float x = value.X;
            float y = value.Y;
            bool changed = DrawAxisDragFloat(editor, "X", "##x", ref x, speed, min, max, fieldWidth, true);
            ImGui.SameLine(0f, between);
            changed |= DrawAxisDragFloat(editor, "Y", "##y", ref y, speed, min, max, fieldWidth, true);
            if (changed)
            {
                value = new Vector2F(x, y);
            }

            ImGui.PopId();
            return changed;
        }

        /// <summary>Draws a label/integer drag inspector row and records undo on activation.</summary>
        private static bool DragInt(EditorState editor, string label, ref int value, float speed, int min, int max)
        {
            ImGui.PushId(label);
            BeginPropertyRow(label);
            bool changed = ImGui.DragInt(PropertyHiddenLabel(label), ref value, speed, min, max);
            if (ImGui.IsItemActivated())
            {
                editor.BeforeChange();
            }

            ImGui.PopId();
            return changed;
        }
    }
}
