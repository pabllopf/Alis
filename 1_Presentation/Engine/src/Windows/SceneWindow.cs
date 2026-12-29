using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

using Alis.Core.Aspect.Data.Localization;

namespace Alis.App.Engine.Windows
{
    /// <summary>
    ///     The 2D scene view window.
    /// </summary>
    public class SceneWindow : IWindow
    {
        /// <summary>
        ///     The window name.
        /// </summary>
        public static string NameWindow => $"{FontAwesome5.Hashtag} {Loc.T("Scene")}###SceneWindow";

        /// <summary>
        /// The drag mode enum
        /// </summary>
        private enum DragMode
        {
            /// <summary>
            /// The none drag mode
            /// </summary>
            None,
            /// <summary>
            /// The pan drag mode
            /// </summary>
            Pan,
            /// <summary>
            /// The move drag mode
            /// </summary>
            Move,
            /// <summary>
            /// The rotate drag mode
            /// </summary>
            Rotate,
            /// <summary>
            /// The scale drag mode
            /// </summary>
            Scale
        }

        /// <summary>
        /// The drag mode
        /// </summary>
        private DragMode _dragMode;
        /// <summary>
        /// The drag object id
        /// </summary>
        private int _dragObjectId;
        /// <summary>
        /// The drag start mouse
        /// </summary>
        private Vector2F _dragStartMouse;
        /// <summary>
        /// The drag start world
        /// </summary>
        private Vector2F _dragStartWorld;
        /// <summary>
        /// The drag start object position
        /// </summary>
        private Vector2F _dragStartObjectPosition;
        /// <summary>
        /// The drag start object scale
        /// </summary>
        private Vector2F _dragStartObjectScale;
        /// <summary>
        /// The drag start local mouse
        /// </summary>
        private Vector2F _dragStartLocalMouse;
        /// <summary>
        /// The drag start object rotation
        /// </summary>
        private float _dragStartObjectRotation;
        /// <summary>
        /// The drag start angle
        /// </summary>
        private float _dragStartAngle;
        /// <summary>
        /// The drag start view center
        /// </summary>
        private Vector2F _dragStartViewCenter;
        /// <summary>
        /// The drag scale sign
        /// </summary>
        private int _dragScaleSignX;
        /// <summary>
        /// The drag scale sign
        /// </summary>
        private int _dragScaleSignY;
        /// <summary>
        /// The auto fit scene
        /// </summary>
        private bool _autoFitScene = true;
        /// <summary>
        /// The last canvas size
        /// </summary>
        private Vector2F _lastCanvasSize;
        /// <summary>
        /// The object context menu id
        /// </summary>
        private const string ObjectContextMenuId = "SceneObjectContextMenu";
        /// <summary>
        /// The context object id
        /// </summary>
        private int _contextObjectId;
        /// <summary>
        /// The object context menu open
        /// </summary>
        private bool _objectContextMenuOpen;

        /// <summary>Gets the screen-space origin of the most recently rendered scene canvas.</summary>
        internal Vector2F LastCanvasOrigin { get; private set; }

        /// <summary>Gets the size of the most recently rendered scene canvas.</summary>
        internal Vector2F LastCanvasSize { get; private set; }

        /// <summary>Gets the object identifier targeted by the scene context menu.</summary>
        internal int ContextMenuObjectId => _contextObjectId;

        /// <summary>Gets whether the scene object context menu is currently open.</summary>
        internal bool IsObjectContextMenuOpen => _objectContextMenuOpen;

        /// <summary>
        ///     Initializes a new instance of the <see cref="SceneWindow" /> class.
        /// </summary>
        public SceneWindow(SpaceWork spaceWork) => SpaceWork = spaceWork;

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
        ///     Renders the scene window.
        /// </summary>
        public void Render()
        {
            EditorState editor = SpaceWork?.Editor;
            ImGui.Begin(NameWindow, ImGuiWindowFlags.MenuBar | ImGuiWindowFlags.NoCollapse);
            if (editor == null)
            {
                ImGui.End();
                return;
            }

            RenderToolbar(editor);
            ImGui.Separator();
            RenderViewport(editor);
            ImGui.End();
        }

        /// <summary>
        /// Renders the toolbar using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        private static void RenderToolbar(EditorState editor)
        {
            if (EditorUi.ToolbarButton(FontAwesome5.MousePointer, Loc.T("Select (Q)"), editor.Tool == EditorTool.Select))
            {
                editor.Tool = EditorTool.Select;
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.ArrowsAlt, Loc.T("Move (W)"), editor.Tool == EditorTool.Move))
            {
                editor.Tool = EditorTool.Move;
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.Sync, Loc.T("Rotate (E)"), editor.Tool == EditorTool.Rotate))
            {
                editor.Tool = EditorTool.Rotate;
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.ExpandArrowsAlt, Loc.T("Scale (R)"), editor.Tool == EditorTool.Scale))
            {
                editor.Tool = EditorTool.Scale;
            }

            EditorUi.ToolbarSeparator();

            if (EditorUi.ToolbarButton(FontAwesome5.Undo, Loc.T("Undo (Ctrl/Cmd+Z)"), false, editor.CanUndo && !editor.IsPlaying))
            {
                editor.Undo();
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.Redo, Loc.T("Redo (Ctrl/Cmd+Shift+Z)"), false, editor.CanRedo && !editor.IsPlaying))
            {
                editor.Redo();
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.Copy, Loc.T("Duplicate (Ctrl/Cmd+D)"), false, editor.GetSelectedObject() != null && !editor.IsPlaying))
            {
                editor.DuplicateSelected();
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.Trash, Loc.T("Delete selected"), false, editor.GetSelectedObject() != null && !editor.IsPlaying))
            {
                editor.DeleteSelected();
            }

            EditorUi.ToolbarSeparator();

            if (EditorUi.ToolbarButton(FontAwesome5.SearchMinus, Loc.T("Zoom out")))
            {
                editor.ViewZoom = MathF.Max(0.1f, editor.ViewZoom / MathF.Max(1.01f, editor.ZoomStep));
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.CompressArrowsAlt, Loc.T("Reset zoom to 100%")))
            {
                editor.ViewZoom = 1f;
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.SearchPlus, Loc.T("Zoom in")))
            {
                editor.ViewZoom = MathF.Min(8f, editor.ViewZoom * MathF.Max(1.01f, editor.ZoomStep));
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.Crosshairs, Loc.T("Frame scene (Home)")))
            {
                editor.FrameScene();
            }

            bool showGrid = editor.ShowGrid;
            if (ImGui.Checkbox(Loc.T("Grid"), ref showGrid))
            {
                editor.ShowGrid = showGrid;
            }

            ImGui.SameLine();
            bool snap = editor.SnapEnabled;
            if (ImGui.Checkbox(Loc.T("Snap"), ref snap))
            {
                editor.SnapEnabled = snap;
            }

            if (editor.IsPlaying)
            {
                ImGui.SameLine();
                ImGui.TextColored(EditorTheme.Warning, Loc.T("PLAY MODE"));
            }

            ImGui.TextDisabled(Loc.T("Add:"));
            ImGui.SameLine();
            ImGui.BeginDisabled(editor.IsPlaying);
            if (EditorUi.ToolbarButton(FontAwesome5.Plus, Loc.T("Add empty object")))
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
            if (EditorUi.ToolbarButton(FontAwesome5.CaretUp, Loc.T("Add triangle")))
            {
                editor.CreateObject(SceneShapeKind.Triangle);
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.Shapes, Loc.T("Add capsule")))
            {
                editor.CreateObject(SceneShapeKind.Capsule);
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.Minus, Loc.T("Add line")))
            {
                editor.CreateObject(SceneShapeKind.Line);
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.VectorSquare, Loc.T("Add polygon")))
            {
                editor.CreateObject(SceneShapeKind.Polygon);
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.Font, Loc.T("Add text")))
            {
                editor.CreateObject(SceneShapeKind.Text);
            }

            ImGui.EndDisabled();
        }

        /// <summary>
        /// Renders the viewport using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        private void RenderViewport(EditorState editor)
        {
            Vector2F available = ImGui.GetContentRegionAvail();
            if (available.X < 8f || available.Y < 8f)
            {
                return;
            }

            string projectRoot = SpaceWork != null ? SpaceWork.Project.Path : string.Empty;
            Vector2F canvasMin = ImGui.GetCursorScreenPos();
            Vector2F canvasSize = new Vector2F(MathF.Max(1f, available.X), MathF.Max(1f, available.Y));
            LastCanvasOrigin = canvasMin;
            LastCanvasSize = canvasSize;
            ImGui.InvisibleButton(
                "##SceneCanvas",
                canvasSize,
                ImGuiButtonFlags.MouseButtonLeft | ImGuiButtonFlags.MouseButtonRight | ImGuiButtonFlags.MouseButtonMiddle);

            bool hovered = ImGui.IsItemHovered();
            SceneView view = new SceneView
            {
                Origin = canvasMin,
                Size = canvasSize,
                Center = editor.ViewCenter,
                Zoom = editor.ViewZoom
            };

            bool sizeChanged = MathF.Abs(canvasSize.X - _lastCanvasSize.X) > 0.5f ||
                              MathF.Abs(canvasSize.Y - _lastCanvasSize.Y) > 0.5f;
            _lastCanvasSize = canvasSize;
            if (sizeChanged && _autoFitScene)
            {
                editor.FrameSceneRequested = true;
            }

            HandleFrameRequests(editor, view);
            string draggedAsset = HandleAssetDrop(editor, view, projectRoot, out Vector2F dropPreviewPosition);
            HandleInput(editor, view, hovered);

            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            Vector2F canvasMax = new Vector2F(canvasMin.X + canvasSize.X, canvasMin.Y + canvasSize.Y);
            drawList.PushClipRect(canvasMin, canvasMax, true);
            SceneRenderer.DrawCanvasBackground(drawList, view, editor.Scene);
            if (editor.ShowGrid)
            {
                SceneRenderer.DrawGrid(drawList, view, editor.GridSize);
            }

            SceneRenderer.DrawSceneObjects(drawList, editor.Scene, view, true, projectRoot);
            SceneRenderer.DrawJoints(drawList, editor.Scene, view);
            SceneRenderer.DrawCameraMarker(drawList, editor.Scene, view);
            SceneRenderer.DrawAudioListener(drawList, editor.Scene.AudioListenerPosition, view);
            SceneObject selected = editor.GetSelectedObject();
            if (selected != null && editor.ShowSelectionGizmos)
            {
                SceneRenderer.DrawSelection(drawList, selected, view, editor.Tool, editor.Scene);
                for (int i = 0; i < editor.Scene.Objects.Count; i++)
                {
                    SceneObject other = editor.Scene.Objects[i];
                    if (other != null && other.Id != selected.Id && editor.IsSelected(other.Id))
                    {
                        SceneRenderer.DrawSelectionHighlight(drawList, other, view, editor.Scene);
                    }
                }
            }

            DrawHud(drawList, editor, view);
            if (!string.IsNullOrEmpty(draggedAsset))
            {
                DrawAssetDropPreview(drawList, editor, view, draggedAsset, dropPreviewPosition, projectRoot);
            }

            drawList.PopClipRect();
            RenderObjectContextMenu(editor);
        }

        /// <summary>
        /// Handles the asset drop using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="view">The view</param>
        /// <param name="projectRoot">The project root</param>
        /// <param name="snappedWorldPosition">The snapped world position</param>
        /// <returns>The relative path</returns>
        private static string HandleAssetDrop(EditorState editor, SceneView view, string projectRoot,
            out Vector2F snappedWorldPosition)
        {
            snappedWorldPosition = default;
            if (!AssetDragDrop.TryAcceptDrop(out string relativePath, out bool delivery))
            {
                return null;
            }

            Vector2F worldPosition = view.ScreenToWorld(ImGui.GetMousePos());
            snappedWorldPosition = editor.SnapEnabled ? editor.SnapPoint(worldPosition) : worldPosition;
            if (delivery)
            {
                editor.PlaceAsset(relativePath, worldPosition, projectRoot);
                return null;
            }

            return relativePath;
        }

        /// <summary>
        /// Draws the asset drop preview using the specified draw list
        /// </summary>
        /// <param name="drawList">The draw list</param>
        /// <param name="editor">The editor</param>
        /// <param name="view">The view</param>
        /// <param name="relativePath">The relative path</param>
        /// <param name="worldPosition">The world position</param>
        /// <param name="projectRoot">The project root</param>
        private static void DrawAssetDropPreview(ImDrawListPtr drawList, EditorState editor, SceneView view,
            string relativePath, Vector2F worldPosition, string projectRoot)
        {
            Vector4F accent = editor.IsPlaying ? EditorTheme.Warning : EditorTheme.AccentHover;
            uint packed = ImGui.GetColorU32(accent);
            drawList.AddRect(
                new Vector2F(view.Origin.X + 2f, view.Origin.Y + 2f),
                new Vector2F(view.Origin.X + view.Size.X - 2f, view.Origin.Y + view.Size.Y - 2f),
                packed,
                4f,
                ImDrawFlags.None,
                2f);

            if (!editor.IsPlaying)
            {
                DrawDropGhost(drawList, editor, view, relativePath, worldPosition, projectRoot, packed);
                Vector2F screen = view.WorldToScreen(worldPosition);
                drawList.AddLine(new Vector2F(screen.X - 8f, screen.Y), new Vector2F(screen.X + 8f, screen.Y),
                    packed, 1.5f);
                drawList.AddLine(new Vector2F(screen.X, screen.Y - 8f), new Vector2F(screen.X, screen.Y + 8f),
                    packed, 1.5f);
            }

            string text = editor.IsPlaying
                ? Loc.T("Stop play mode to place assets")
                : Loc.F("Drop to place {0}: {1}", EditorIcons.DescribeAssetType(relativePath),
                    Path.GetFileName(relativePath)) +
                  string.Format(CultureInfo.InvariantCulture, "  ({0:0.#}, {1:0.#})", worldPosition.X,
                      worldPosition.Y);
            Vector2F mouse = ImGui.GetMousePos();
            Vector2F textSize = ImGui.CalcTextSize(text);
            float maxX = view.Origin.X + view.Size.X - textSize.X - 20f;
            float maxY = view.Origin.Y + view.Size.Y - textSize.Y - 20f;
            Vector2F labelMin = new Vector2F(
                Math.Clamp(mouse.X + 18f, view.Origin.X + 8f, MathF.Max(view.Origin.X + 8f, maxX)),
                Math.Clamp(mouse.Y + 18f, view.Origin.Y + 8f, MathF.Max(view.Origin.Y + 8f, maxY)));
            Vector2F labelMax = new Vector2F(labelMin.X + textSize.X + 12f, labelMin.Y + textSize.Y + 8f);
            drawList.AddRectFilled(labelMin, labelMax,
                ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.Background, 0.92f)), 4f);
            drawList.AddRect(labelMin, labelMax, packed, 4f, ImDrawFlags.None, 1f);
            drawList.AddText(new Vector2F(labelMin.X + 6f, labelMin.Y + 3f),
                ImGui.GetColorU32(EditorTheme.TextPrimary), text);
        }

        /// <summary>
        /// Draws the drop ghost using the specified draw list
        /// </summary>
        /// <param name="drawList">The draw list</param>
        /// <param name="editor">The editor</param>
        /// <param name="view">The view</param>
        /// <param name="relativePath">The relative path</param>
        /// <param name="worldPosition">The world position</param>
        /// <param name="projectRoot">The project root</param>
        /// <param name="packed">The packed</param>
        private static void DrawDropGhost(ImDrawListPtr drawList, EditorState editor, SceneView view,
            string relativePath, Vector2F worldPosition, string projectRoot, uint packed)
        {
            Vector2F screen = view.WorldToScreen(worldPosition);
            if (EditorIcons.IsImagePath(relativePath))
            {
                EditorState.ResolveSpriteMetrics(relativePath, projectRoot, out int columns, out int rows,
                    out float width, out float height);
                float halfWidth = MathF.Max(8f, width * view.Zoom * 0.5f);
                float halfHeight = MathF.Max(8f, height * view.Zoom * 0.5f);
                Vector2F p1 = new Vector2F(screen.X - halfWidth, screen.Y - halfHeight);
                Vector2F p2 = new Vector2F(screen.X + halfWidth, screen.Y - halfHeight);
                Vector2F p3 = new Vector2F(screen.X + halfWidth, screen.Y + halfHeight);
                Vector2F p4 = new Vector2F(screen.X - halfWidth, screen.Y + halfHeight);
                IntPtr texture = TextureLibrary.GetOrLoad(relativePath, projectRoot);
                if (texture != IntPtr.Zero)
                {
                    drawList.AddImageQuad(texture, p1, p2, p3, p4, new Vector2F(0f, 0f),
                        new Vector2F(1f / columns, 0f), new Vector2F(1f / columns, 1f / rows),
                        new Vector2F(0f, 1f / rows), ImGui.GetColorU32(new Vector4F(1f, 1f, 1f, 0.65f)));
                }

                drawList.AddRect(p1, p4, packed, 0f, ImDrawFlags.None, 1.5f);
                return;
            }

            if (EditorIcons.IsAudioPath(relativePath))
            {
                float radius = MathF.Max(10f, 24f * view.Zoom);
                drawList.AddCircle(screen, radius, packed, 24, 2f);
                return;
            }

            float halfX = EditorIcons.ForPath(relativePath) == EditorIconKind.Text
                ? MathF.Max(10f, 110f * view.Zoom)
                : MathF.Max(8f, 24f * view.Zoom);
            float halfY = EditorIcons.ForPath(relativePath) == EditorIconKind.Text
                ? MathF.Max(8f, 22f * view.Zoom)
                : MathF.Max(8f, 24f * view.Zoom);
            drawList.AddRect(new Vector2F(screen.X - halfX, screen.Y - halfY),
                new Vector2F(screen.X + halfX, screen.Y + halfY), packed, 3f, ImDrawFlags.None, 2f);
        }

        /// <summary>
        /// Handles the frame requests using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="view">The view</param>
        private void HandleFrameRequests(EditorState editor, SceneView view)
        {
            if (editor.FrameSceneRequested)
            {
                editor.FrameSceneRequested = false;
                view.Fit(SceneGeometry.GetSceneBounds(editor.Scene), 36f);
                editor.ViewCenter = view.Center;
                editor.ViewZoom = view.Zoom;
                _autoFitScene = true;
            }

            if (editor.FrameSelectedRequested)
            {
                editor.FrameSelectedRequested = false;
                Bounds2D target = editor.GetSelectedObject() != null
                    ? editor.GetSelectionBounds().Expand(20f)
                    : SceneGeometry.GetSceneBounds(editor.Scene);
                view.Fit(target, 36f);
                editor.ViewCenter = view.Center;
                editor.ViewZoom = view.Zoom;
                _autoFitScene = false;
            }
        }

        /// <summary>
        /// Handles the input using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="view">The view</param>
        /// <param name="hovered">The hovered</param>
        private void HandleInput(EditorState editor, SceneView view, bool hovered)
        {
            ImGuiIoPtr io = ImGui.GetIo();
            Vector2F mouse = io.MousePos;
            Vector2F worldMouse = view.ScreenToWorld(mouse);

            if (hovered && editor.MouseWheelZoom && MathF.Abs(io.MouseWheel) > 0.01f)
            {
                _autoFitScene = false;
                float wheel = editor.InvertZoomDirection ? -io.MouseWheel : io.MouseWheel;
                float zoomFactor = MathF.Pow(MathF.Max(1.01f, editor.ZoomStep), wheel);
                float newZoom = Math.Clamp(view.Zoom * zoomFactor, 0.1f, 8f);
                Vector2F screenOffset = new Vector2F(
                    mouse.X - (view.Origin.X + view.Size.X * 0.5f),
                    mouse.Y - (view.Origin.Y + view.Size.Y * 0.5f));
                Vector2F worldBefore = view.ScreenToWorld(mouse);
                view.Zoom = newZoom;
                view.Center = new Vector2F(
                    worldBefore.X - screenOffset.X / newZoom,
                    worldBefore.Y - screenOffset.Y / newZoom);
                editor.ViewCenter = view.Center;
                editor.ViewZoom = view.Zoom;
                worldMouse = view.ScreenToWorld(mouse);
            }

            if (_dragMode == DragMode.None && hovered)
            {
                if (!editor.IsPlaying && ImGui.IsMouseClicked(ImGuiMouseButton.Right))
                {
                    HandleRightPress(editor, worldMouse);
                }
                else if (ImGui.IsMouseClicked(ImGuiMouseButton.Middle) ||
                         (ImGui.IsMouseClicked(ImGuiMouseButton.Left) && ImGui.IsKeyDown(ImGuiKey.Space)))
                {
                    StartPan(editor, mouse);
                }
                else if (ImGui.IsMouseClicked(ImGuiMouseButton.Left) && !editor.IsPlaying)
                {
                    HandleLeftPress(editor, view, mouse, worldMouse);
                }
            }

            if (_dragMode != DragMode.None)
            {
                UpdateDrag(editor, view, mouse);
            }

            if (ImGui.IsWindowFocused() && !ImGui.IsAnyItemActive())
            {
                HandleShortcuts(editor);
            }

            editor.ViewCenter = view.Center;
            editor.ViewZoom = view.Zoom;
        }

        /// <summary>
        /// Handles the left press using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="view">The view</param>
        /// <param name="screenMouse">The screen mouse</param>
        /// <param name="worldMouse">The world mouse</param>
        private void HandleLeftPress(EditorState editor, SceneView view, Vector2F screenMouse, Vector2F worldMouse)
        {
            SceneObject selected = editor.GetSelectedObject();
            if (selected != null && !selected.Locked && editor.ShowSelectionGizmos)
            {
                if (editor.Tool == EditorTool.Rotate)
                {
                    Vector2F handle = SceneRenderer.GetRotationHandle(selected, view, out _, editor.Scene);
                    if (Distance(handle, screenMouse) <= 12f)
                    {
                        StartRotate(editor, selected, worldMouse);
                        return;
                    }
                }
                else if (editor.Tool == EditorTool.Scale)
                {
                    Vector2F[] handles = SceneRenderer.GetCornerHandles(selected, view, editor.Scene);
                    for (int i = 0; i < handles.Length; i++)
                    {
                        if (Distance(handles[i], screenMouse) <= 12f)
                        {
                            StartScale(editor, selected, view, i, worldMouse);
                            return;
                        }
                    }
                }
            }

            SceneObject picked = PickObject(editor.Scene, worldMouse);
            ImGuiIoPtr io = ImGui.GetIo();
            bool additive = io.KeyCtrl || io.KeySuper || io.KeyShift;
            if (picked == null)
            {
                if (!additive)
                {
                    editor.DeselectAll();
                }

                return;
            }

            if (additive)
            {
                editor.ToggleSelection(picked.Id);
                editor.SetStatus(editor.IsSelected(picked.Id)
                    ? Loc.F("Added {0} to selection.", picked.Name)
                    : Loc.F("Removed {0} from selection.", picked.Name));
                return;
            }

            editor.SelectObject(picked.Id);
            editor.SetStatus(Loc.F("Selected {0}", picked.Name));
            RevealInspectorIfHidden();
            if (editor.Tool == EditorTool.Move && !picked.Locked)
            {
                StartMove(editor, picked, worldMouse);
            }
        }

        /// <summary>
        /// Handles the right press using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="worldMouse">The world mouse</param>
        private void HandleRightPress(EditorState editor, Vector2F worldMouse)
        {
            SceneObject picked = PickObject(editor.Scene, worldMouse);
            if (picked == null)
            {
                return;
            }

            _contextObjectId = picked.Id;
            ImGui.OpenPopup(ObjectContextMenuId);
        }

        /// <summary>
        /// Reveals the inspector if hidden
        /// </summary>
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
        /// Renders the object context menu using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        private void RenderObjectContextMenu(EditorState editor)
        {
            _objectContextMenuOpen = ImGui.BeginPopup(ObjectContextMenuId);
            if (!_objectContextMenuOpen)
            {
                return;
            }

            SceneObject target = editor.Scene.FindObject(_contextObjectId);
            if (target == null)
            {
                ImGui.CloseCurrentPopup();
                ImGui.EndPopup();
                _objectContextMenuOpen = false;
                return;
            }

            GameObjectContextMenu.Render(SpaceWork, editor, target);
            ImGui.EndPopup();
        }

        /// <summary>Duplicates the object targeted by the scene context menu.</summary>
        internal void DuplicateContextObject(EditorState editor)
        {
            SceneObject target = editor?.Scene.FindObject(_contextObjectId);
            if (target == null)
            {
                return;
            }

            editor.SelectObject(target.Id);
            editor.DuplicateSelected();
            RevealInspectorIfHidden();
        }

        /// <summary>Deletes the object targeted by the scene context menu.</summary>
        internal void DeleteContextObject(EditorState editor)
        {
            SceneObject target = editor?.Scene.FindObject(_contextObjectId);
            if (target == null)
            {
                return;
            }

            editor.SelectObject(target.Id);
            editor.DeleteSelected();
            RevealInspectorIfHidden();
        }

        /// <summary>Frames the object targeted by the scene context menu in the scene view.</summary>
        internal void FrameContextObject(EditorState editor)
        {
            SceneObject target = editor?.Scene.FindObject(_contextObjectId);
            if (target == null)
            {
                return;
            }

            editor.SelectObject(target.Id);
            editor.FrameSelected();
            RevealInspectorIfHidden();
        }

        /// <summary>
        /// Starts the pan using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="screenMouse">The screen mouse</param>
        private void StartPan(EditorState editor, Vector2F screenMouse)
        {
            _autoFitScene = false;
            _dragMode = DragMode.Pan;
            _dragStartMouse = screenMouse;
            _dragStartViewCenter = editor.ViewCenter;
        }

        /// <summary>
        /// Starts the move using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="sceneObject">The scene object</param>
        /// <param name="worldMouse">The world mouse</param>
        private void StartMove(EditorState editor, SceneObject sceneObject, Vector2F worldMouse)
        {
            editor.BeforeChange();
            _dragMode = DragMode.Move;
            _dragObjectId = sceneObject.Id;
            _dragStartMouse = ImGui.GetMousePos();
            _dragStartWorld = worldMouse;
            _dragStartObjectPosition = SceneHierarchy.GetWorldPosition(editor.Scene, sceneObject);
            _dragStartObjectScale = sceneObject.Scale;
            _dragStartObjectRotation = SceneHierarchy.GetWorldRotation(editor.Scene, sceneObject);
            _dragStartViewCenter = editor.ViewCenter;
        }

        /// <summary>
        /// Starts the rotate using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="sceneObject">The scene object</param>
        /// <param name="worldMouse">The world mouse</param>
        private void StartRotate(EditorState editor, SceneObject sceneObject, Vector2F worldMouse)
        {
            editor.BeforeChange();
            _dragMode = DragMode.Rotate;
            _dragObjectId = sceneObject.Id;
            _dragStartObjectRotation = SceneHierarchy.GetWorldRotation(editor.Scene, sceneObject);
            Vector2F worldCenter = SceneHierarchy.GetWorldPosition(editor.Scene, sceneObject);
            _dragStartAngle = MathF.Atan2(worldMouse.Y - worldCenter.Y, worldMouse.X - worldCenter.X);
        }

        /// <summary>
        /// Starts the scale using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="sceneObject">The scene object</param>
        /// <param name="view">The view</param>
        /// <param name="cornerIndex">The corner index</param>
        /// <param name="worldMouse">The world mouse</param>
        private void StartScale(EditorState editor, SceneObject sceneObject, SceneView view, int cornerIndex, Vector2F worldMouse)
        {
            _ = view;
            editor.BeforeChange();
            _dragMode = DragMode.Scale;
            _dragObjectId = sceneObject.Id;
            _dragStartObjectScale = sceneObject.Scale;
            _dragStartLocalMouse = ToUnscaledLocal(editor.Scene, sceneObject, worldMouse);
            switch (cornerIndex)
            {
                case 0:
                    _dragScaleSignX = -1;
                    _dragScaleSignY = -1;
                    break;
                case 1:
                    _dragScaleSignX = 1;
                    _dragScaleSignY = -1;
                    break;
                case 2:
                    _dragScaleSignX = 1;
                    _dragScaleSignY = 1;
                    break;
                default:
                    _dragScaleSignX = -1;
                    _dragScaleSignY = 1;
                    break;
            }
        }

        /// <summary>
        /// Updates the drag using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="view">The view</param>
        /// <param name="mouse">The mouse</param>
        private void UpdateDrag(EditorState editor, SceneView view, Vector2F mouse)
        {
            bool released = _dragMode == DragMode.Pan
                ? !ImGui.IsMouseDown(ImGuiMouseButton.Middle) && !ImGui.IsMouseDown(ImGuiMouseButton.Left)
                : ImGui.IsMouseReleased(ImGuiMouseButton.Left);

            if (released)
            {
                _dragMode = DragMode.None;
                _dragObjectId = 0;
                return;
            }

            if (_dragMode == DragMode.Pan)
            {
                Vector2F delta = new Vector2F(mouse.X - _dragStartMouse.X, mouse.Y - _dragStartMouse.Y);
                float zoom = MathF.Max(0.0001f, view.Zoom);
                float panSpeed = EngineMath.Clamp(editor.PanSpeed, 0.1f, 5f);
                view.Center = new Vector2F(
                    _dragStartViewCenter.X - delta.X * panSpeed / zoom,
                    _dragStartViewCenter.Y - delta.Y * panSpeed / zoom);
                editor.ViewCenter = view.Center;
                return;
            }

            if (editor.IsPlaying)
            {
                return;
            }

            SceneObject sceneObject = editor.Scene.FindObject(_dragObjectId);
            if (sceneObject == null)
            {
                _dragMode = DragMode.None;
                _dragObjectId = 0;
                return;
            }

            Vector2F worldMouse = view.ScreenToWorld(mouse);
            bool ctrlSnapInvert = ImGui.GetIo().KeyCtrl;
            bool snap = editor.SnapEnabled ^ ctrlSnapInvert;

            if (_dragMode == DragMode.Move)
            {
                Vector2F delta = new Vector2F(worldMouse.X - _dragStartWorld.X, worldMouse.Y - _dragStartWorld.Y);
                Vector2F position = new Vector2F(
                    _dragStartObjectPosition.X + delta.X,
                    _dragStartObjectPosition.Y + delta.Y);
                if (snap)
                {
                    position = editor.SnapPoint(position);
                }

                SceneWorldTransform current = SceneHierarchy.Resolve(editor.Scene, sceneObject);
                SceneHierarchy.SetWorldTransform(editor.Scene, sceneObject, position, current.Rotation, current.Scale);
                editor.SetStatus($"{sceneObject.Name}  ({position.X:0.0}, {position.Y:0.0})");
            }
            else if (_dragMode == DragMode.Rotate)
            {
                Vector2F worldCenter = SceneHierarchy.GetWorldPosition(editor.Scene, sceneObject);
                float angle = MathF.Atan2(worldMouse.Y - worldCenter.Y, worldMouse.X - worldCenter.X);
                float deltaDegrees = (angle - _dragStartAngle) * 180f / MathF.PI;
                float rotation = _dragStartObjectRotation + deltaDegrees;
                if (snap)
                {
                    rotation = MathF.Round(rotation / 15f) * 15f;
                }

                SceneWorldTransform current = SceneHierarchy.Resolve(editor.Scene, sceneObject);
                SceneHierarchy.SetWorldTransform(editor.Scene, sceneObject, worldCenter, rotation, current.Scale);
                editor.SetStatus($"{sceneObject.Name}  {rotation:0.0}°");
            }
            else if (_dragMode == DragMode.Scale)
            {
                Vector2F localMouse = ToUnscaledLocal(editor.Scene, sceneObject, worldMouse);
                float deltaX = localMouse.X - _dragStartLocalMouse.X;
                float deltaY = localMouse.Y - _dragStartLocalMouse.Y;
                float halfWidth = MathF.Max(1f, sceneObject.Size.X * 0.5f);
                float halfHeight = MathF.Max(1f, sceneObject.Size.Y * 0.5f);
                float scaleX = _dragStartObjectScale.X + deltaX * _dragScaleSignX / halfWidth;
                float scaleY = _dragStartObjectScale.Y + deltaY * _dragScaleSignY / halfHeight;
                scaleX = Math.Clamp(scaleX, 0.05f, 100f);
                scaleY = Math.Clamp(scaleY, 0.05f, 100f);
                sceneObject.Scale = new Vector2F(scaleX, scaleY);
                editor.SetStatus($"{sceneObject.Name}  Scale ({scaleX:0.00}, {scaleY:0.00})");
            }
        }

        /// <summary>
        /// Handles the shortcuts using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        private static void HandleShortcuts(EditorState editor)
        {
            ImGuiIoPtr io = ImGui.GetIo();
            bool modifier = io.KeyCtrl || io.KeySuper;

            if (modifier && ImGui.IsKeyPressed(ImGuiKey.Z))
            {
                if (io.KeyShift)
                {
                    editor.Redo();
                }
                else
                {
                    editor.Undo();
                }

                return;
            }

            if (modifier && ImGui.IsKeyPressed(ImGuiKey.Y))
            {
                editor.Redo();
                return;
            }

            if (ImGui.IsKeyPressed(ImGuiKey.F))
            {
                if (editor.GetSelectedObject() != null)
                {
                    editor.FrameSelected();
                }
                else
                {
                    editor.FrameScene();
                }

                return;
            }

            if (ImGui.IsKeyPressed(ImGuiKey.Home))
            {
                editor.FrameScene();
                return;
            }

            if (editor.IsPlaying)
            {
                return;
            }

            if (modifier && ImGui.IsKeyPressed(ImGuiKey.C))
            {
                editor.CopySelected();
                return;
            }

            if (modifier && ImGui.IsKeyPressed(ImGuiKey.V))
            {
                editor.Paste();
                return;
            }

            if (modifier && ImGui.IsKeyPressed(ImGuiKey.X))
            {
                editor.CutSelected();
                return;
            }

            if (modifier && ImGui.IsKeyPressed(ImGuiKey.D))
            {
                editor.DuplicateSelected();
                return;
            }

            if (ImGui.IsKeyPressed(ImGuiKey.Delete) || ImGui.IsKeyPressed(ImGuiKey.Backspace))
            {
                editor.DeleteSelected();
                return;
            }

            if (ImGui.IsKeyPressed(ImGuiKey.Escape))
            {
                editor.SelectObject(0);
                return;
            }

            if (ImGui.IsKeyPressed(ImGuiKey.Q))
            {
                editor.Tool = EditorTool.Select;
                return;
            }

            if (ImGui.IsKeyPressed(ImGuiKey.W))
            {
                editor.Tool = EditorTool.Move;
                return;
            }

            if (ImGui.IsKeyPressed(ImGuiKey.E))
            {
                editor.Tool = EditorTool.Rotate;
                return;
            }

            if (ImGui.IsKeyPressed(ImGuiKey.R))
            {
                editor.Tool = EditorTool.Scale;
                return;
            }

            float step = editor.SnapEnabled ? editor.SnapSize : 1f;
            if (io.KeyShift)
            {
                step *= 4f;
            }

            if (ImGui.IsKeyPressed(ImGuiKey.LeftArrow))
            {
                editor.NudgeSelected(new Vector2F(-step, 0f));
            }
            else if (ImGui.IsKeyPressed(ImGuiKey.RightArrow))
            {
                editor.NudgeSelected(new Vector2F(step, 0f));
            }
            else if (ImGui.IsKeyPressed(ImGuiKey.UpArrow))
            {
                editor.NudgeSelected(new Vector2F(0f, -step));
            }
            else if (ImGui.IsKeyPressed(ImGuiKey.DownArrow))
            {
                editor.NudgeSelected(new Vector2F(0f, step));
            }
        }

        /// <summary>
        /// Picks the object using the specified scene
        /// </summary>
        /// <param name="scene">The scene</param>
        /// <param name="worldPoint">The world point</param>
        /// <returns>The scene object</returns>
        private static SceneObject PickObject(SceneDocument scene, Vector2F worldPoint)
        {
            List<SceneObject> ordered = new List<SceneObject>(scene.Objects);
            ordered.Sort((a, b) =>
            {
                int order = a.Order.CompareTo(b.Order);
                if (order != 0)
                {
                    return order;
                }

                return a.Id.CompareTo(b.Id);
            });

            for (int i = ordered.Count - 1; i >= 0; i--)
            {
                SceneObject sceneObject = ordered[i];
                if (!SceneHierarchy.IsVisibleInHierarchy(scene, sceneObject))
                {
                    continue;
                }

                if (SceneGeometry.HitTest(sceneObject, worldPoint, scene))
                {
                    return sceneObject;
                }
            }

            return null;
        }

        /// <summary>
        /// Returns the unscaled local using the specified scene object
        /// </summary>
        /// <param name="scene">The owning scene</param>
        /// <param name="sceneObject">The scene object</param>
        /// <param name="worldPoint">The world point</param>
        /// <returns>The vector</returns>
        private static Vector2F ToUnscaledLocal(SceneDocument scene, SceneObject sceneObject, Vector2F worldPoint)
        {
            SceneWorldTransform transform = SceneHierarchy.Resolve(scene, sceneObject);
            Vector2F delta = new Vector2F(worldPoint.X - transform.Position.X, worldPoint.Y - transform.Position.Y);
            Vector2F parentLocal = SceneHierarchy.WorldDeltaToLocalDelta(scene, sceneObject, delta);
            return SceneGeometry.RotateVector(parentLocal, -sceneObject.Rotation);
        }

        /// <summary>
        /// Distances the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The float</returns>
        private static float Distance(Vector2F a, Vector2F b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            return MathF.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>
        /// Draws the hud using the specified draw list
        /// </summary>
        /// <param name="drawList">The draw list</param>
        /// <param name="editor">The editor</param>
        /// <param name="view">The view</param>
        private static void DrawHud(ImDrawListPtr drawList, EditorState editor, SceneView view)
        {
            Vector2F mouse = ImGui.GetMousePos();
            Vector2F world = view.ScreenToWorld(mouse);
            SceneObject selected = editor.GetSelectedObject();
            string selection = selected != null ? Loc.F(" | Selected: {0}", selected.Name) : string.Empty;
            string culling = Loc.F(" | Drawn {0} / Culled {1}", SceneRenderer.LastDrawnObjects, SceneRenderer.LastCulledObjects);
            ScenePhysicsWorld physics = editor.RuntimePhysics;
            string joints = physics != null
                ? Loc.F(" | Bodies {0} Joints {1} Contacts {2}", physics.BodyCount, physics.JointCount, physics.ContactCount)
                : editor.Scene.Joints.Count > 0 ? Loc.F(" | Joints {0}", editor.Scene.Joints.Count) : string.Empty;
            string content = editor.Scene.AnimationClips.Count > 0 || editor.Scene.AudioClips.Count > 0
                ? Loc.F(" | Clips {0} Audio {1}", editor.Scene.AnimationClips.Count, editor.Scene.AudioClips.Count)
                : string.Empty;
            string text = Loc.F("World ({0}, {1})  Zoom {2}%", world.X, world.Y, editor.ViewZoom * 100f) + selection + culling + joints + content;
            Vector2F textSize = ImGui.CalcTextSize(text);
            Vector2F min = new Vector2F(view.Origin.X + 8f, view.Origin.Y + view.Size.Y - textSize.Y - 12f);
            Vector2F max = new Vector2F(min.X + textSize.X + 12f, min.Y + textSize.Y + 6f);
            drawList.AddRectFilled(min, max, ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.Background, 0.78f)), 3f);
            drawList.AddText(new Vector2F(min.X + 6f, min.Y + 3f), ImGui.GetColorU32(EditorTheme.TextPrimary), text);

            string status = editor.StatusMessage ?? string.Empty;
            if (!string.IsNullOrEmpty(status))
            {
                drawList.AddText(
                    new Vector2F(view.Origin.X + 8f, view.Origin.Y + 6f),
                    ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.TextPrimary, 0.75f)),
                    status);
            }
        }
    }
}
