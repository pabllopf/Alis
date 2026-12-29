using System;
using Alis.Core.Graphic;
using System.Collections.Generic;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Immediate-mode renderer for 2D scenes.
    /// </summary>
    public static class SceneRenderer
    {
        /// <summary>
        /// The canvas
        /// </summary>
        private static readonly Vector4F CanvasColor = EditorTheme.Canvas;
        /// <summary>
        /// The text primary
        /// </summary>
        private static readonly Vector4F GridColor = EditorTheme.WithAlpha(EditorTheme.TextPrimary, 0.07f);
        /// <summary>
        /// The text primary
        /// </summary>
        private static readonly Vector4F GridMajorColor = EditorTheme.WithAlpha(EditorTheme.TextPrimary, 0.13f);
        /// <summary>
        /// The accent
        /// </summary>
        private static readonly Vector4F AxisColor = EditorTheme.WithAlpha(EditorTheme.Accent, 0.55f);
        /// <summary>
        /// The vector
        /// </summary>
        private static readonly Vector4F OutlineColor = new Vector4F(0f, 0f, 0f, 0.55f);
        /// <summary>
        /// The accent hover
        /// </summary>
        private static readonly Vector4F SelectionColor = EditorTheme.AccentHover;
        /// <summary>
        /// The text primary
        /// </summary>
        private static readonly Vector4F HandleColor = EditorTheme.TextPrimary;
        /// <summary>
        /// The vector
        /// </summary>
        private static readonly Vector4F HandleBorderColor = new Vector4F(0f, 0f, 0f, 0.9f);

        /// <summary>
        ///     Gets the number of scene objects drawn during the last scene pass.
        /// </summary>
        public static int LastDrawnObjects { get; private set; }

        /// <summary>
        ///     Gets the number of scene objects culled during the last scene pass.
        /// </summary>
        public static int LastCulledObjects { get; private set; }

        /// <summary>
        ///     Gets the number of sprites drawn during the last scene pass.
        /// </summary>
        public static int LastSpriteObjects { get; private set; }

        /// <summary>
        ///     Gets the number of lines drawn during the last scene pass.
        /// </summary>
        public static int LastLineObjects { get; private set; }

        /// <summary>
        ///     Gets the number of polygons drawn during the last scene pass.
        /// </summary>
        public static int LastPolygonObjects { get; private set; }

        /// <summary>
        ///     Gets the number of joints drawn during the last scene pass.
        /// </summary>
        public static int LastJointsDrawn { get; private set; }

        /// <summary>
        ///     Gets the number of text objects drawn during the last scene pass.
        /// </summary>
        public static int LastTextObjects { get; private set; }

        /// <summary>
        ///     Draws the canvas background and the world bounds.
        /// </summary>
        public static void DrawCanvasBackground(ImDrawListPtr drawList, SceneView view, SceneDocument scene)
        {
            Vector2F canvasMin = view.Origin;
            Vector2F canvasMax = new Vector2F(view.Origin.X + view.Size.X, view.Origin.Y + view.Size.Y);
            drawList.AddRectFilled(canvasMin, canvasMax, ImGui.GetColorU32(CanvasColor));

            Vector2F worldMin = view.WorldToScreen(new Vector2F(0f, 0f));
            Vector2F worldMax = view.WorldToScreen(scene.WorldSize);
            Vector2F rectMin = new Vector2F(MathF.Min(worldMin.X, worldMax.X), MathF.Min(worldMin.Y, worldMax.Y));
            Vector2F rectMax = new Vector2F(MathF.Max(worldMin.X, worldMax.X), MathF.Max(worldMin.Y, worldMax.Y));
            drawList.AddRectFilled(rectMin, rectMax, ImGui.GetColorU32(scene.BackgroundColor));
            drawList.AddRect(rectMin, rectMax, ImGui.GetColorU32(EditorTheme.Border), 0f, ImDrawFlags.None, 1f);
        }

        /// <summary>
        ///     Draws the world grid and the main axes.
        /// </summary>
        public static void DrawGrid(ImDrawListPtr drawList, SceneView view, float baseStep)
        {
            float step = MathF.Max(1f, baseStep);
            float zoom = MathF.Max(0.0001f, view.Zoom);
            while (step * zoom < 18f)
            {
                step *= 2f;
            }

            while (step * zoom > 110f)
            {
                step *= 0.5f;
            }

            Bounds2D visible = view.VisibleWorldBounds;
            float startX = MathF.Floor(visible.Min.X / step) * step;
            float startY = MathF.Floor(visible.Min.Y / step) * step;
            uint minor = ImGui.GetColorU32(GridColor);
            uint major = ImGui.GetColorU32(GridMajorColor);
            uint axis = ImGui.GetColorU32(AxisColor);

            int countX = 0;
            for (float x = startX; x <= visible.Max.X + step && countX < 512; x += step, countX++)
            {
                Vector2F a = view.WorldToScreen(new Vector2F(x, visible.Min.Y));
                Vector2F b = view.WorldToScreen(new Vector2F(x, visible.Max.Y));
                uint color = MathF.Abs(x) < step * 0.001f ? axis : IsMajorStep(x, step) ? major : minor;
                drawList.AddLine(a, b, color, MathF.Abs(x) < step * 0.001f ? 1.5f : 1f);
            }

            int countY = 0;
            for (float y = startY; y <= visible.Max.Y + step && countY < 512; y += step, countY++)
            {
                Vector2F a = view.WorldToScreen(new Vector2F(visible.Min.X, y));
                Vector2F b = view.WorldToScreen(new Vector2F(visible.Max.X, y));
                uint color = MathF.Abs(y) < step * 0.001f ? axis : IsMajorStep(y, step) ? major : minor;
                drawList.AddLine(a, b, color, MathF.Abs(y) < step * 0.001f ? 1.5f : 1f);
            }
        }

        /// <summary>
        ///     Returns the scene objects in layer, order and identifier draw order.
        /// </summary>
        public static List<SceneObject> SortForRendering(SceneDocument scene) =>
            SceneRenderUtility.SortForRendering(scene);

        /// <summary>
        ///     Draws all visible objects in layer/render order, culling objects outside the view.
        /// </summary>
        public static void DrawSceneObjects(ImDrawListPtr drawList, SceneDocument scene, SceneView view, bool editorPreview, string projectRoot = null)
        {
            LastDrawnObjects = 0;
            LastCulledObjects = 0;
            LastSpriteObjects = 0;
            LastLineObjects = 0;
            LastPolygonObjects = 0;
            LastTextObjects = 0;

            List<SceneObject> ordered = SortForRendering(scene);
            Bounds2D cullBounds = view.VisibleWorldBounds.Expand(64f / MathF.Max(0.0001f, view.Zoom));

            for (int i = 0; i < ordered.Count; i++)
            {
                SceneObject sceneObject = ordered[i];
                if (!SceneHierarchy.IsVisibleInHierarchy(scene, sceneObject))
                {
                    continue;
                }

                Bounds2D bounds = SceneGeometry.GetBounds(sceneObject, scene);
                if (!bounds.Intersects(cullBounds))
                {
                    LastCulledObjects++;
                    continue;
                }

                DrawObject(drawList, sceneObject, view, editorPreview, projectRoot, scene);
                LastDrawnObjects++;
            }
        }

        /// <summary>
        ///     Draws joint links and anchor markers for editor previews.
        /// </summary>
        public static void DrawJoints(ImDrawListPtr drawList, SceneDocument scene, SceneView view)
        {
            LastJointsDrawn = 0;
            for (int i = 0; i < scene.Joints.Count; i++)
            {
                SceneJoint joint = scene.Joints[i];
                SceneObject bodyA = scene.FindObject(joint.BodyAId);
                SceneObject bodyB = scene.FindObject(joint.BodyBId);
                if (bodyA == null || bodyB == null)
                {
                    continue;
                }

                Vector2F worldA = SceneGeometry.LocalToWorld(scene, bodyA, joint.AnchorA);
                Vector2F worldB = SceneGeometry.LocalToWorld(scene, bodyB, joint.AnchorB);
                Vector2F pA = view.WorldToScreen(worldA);
                Vector2F pB = view.WorldToScreen(worldB);
                Vector4F color = joint.Kind switch
                {
                    SceneJointKind.Revolute => new Vector4F(0.98f, 0.72f, 0.25f, 0.95f),
                    SceneJointKind.Weld => new Vector4F(0.85f, 0.35f, 0.95f, 0.95f),
                    _ => new Vector4F(0.25f, 0.90f, 0.95f, 0.95f)
                };
                if (!joint.Enabled)
                {
                    color = new Vector4F(color.X, color.Y, color.Z, 0.35f);
                }

                uint packed = ImGui.GetColorU32(color);
                drawList.AddLine(pA, pB, packed, 2f);
                DrawJointMarker(drawList, pA, joint.Kind, packed);
                DrawJointMarker(drawList, pB, joint.Kind, packed);
                LastJointsDrawn++;
            }
        }

        /// <summary>
        /// Draws the joint marker using the specified draw list
        /// </summary>
        /// <param name="drawList">The draw list</param>
        /// <param name="point">The point</param>
        /// <param name="kind">The kind</param>
        /// <param name="color">The color</param>
        private static void DrawJointMarker(ImDrawListPtr drawList, Vector2F point, SceneJointKind kind, uint color)
        {
            if (kind == SceneJointKind.Weld)
            {
                Vector2F min = new Vector2F(point.X - 5f, point.Y - 5f);
                Vector2F max = new Vector2F(point.X + 5f, point.Y + 5f);
                drawList.AddRect(min, max, color, 0f, ImDrawFlags.None, 2f);
                return;
            }

            if (kind == SceneJointKind.Revolute)
            {
                drawList.AddCircleFilled(point, 3.5f, color);
                drawList.AddCircle(point, 6f, color, 16, 2f);
                return;
            }

            drawList.AddCircleFilled(point, 3f, color);
            drawList.AddCircle(point, 5f, color, 14, 1.5f);
        }

        /// <summary>
        ///     Draws the scene camera position and follow link in the scene view.
        /// </summary>
        public static void DrawCameraMarker(ImDrawListPtr drawList, SceneDocument scene, SceneView view)
        {
            SceneCamera2D camera = scene.Camera;
            if (camera == null)
            {
                return;
            }

            Vector2F point = view.WorldToScreen(camera.Position);
            uint color = ImGui.GetColorU32(camera.Enabled
                ? new Vector4F(0.45f, 0.85f, 0.55f, 0.9f)
                : new Vector4F(0.55f, 0.55f, 0.60f, 0.5f));
            drawList.AddRect(
                new Vector2F(point.X - 8f, point.Y - 5f),
                new Vector2F(point.X + 8f, point.Y + 5f),
                color,
                2f,
                ImDrawFlags.None,
                1.5f);
            drawList.AddCircleFilled(point, 2.5f, color);
            if (camera.FollowObjectId > 0)
            {
                SceneObject target = scene.FindObject(camera.FollowObjectId);
                if (target != null)
                {
                    Vector2F targetPoint = view.WorldToScreen(SceneHierarchy.GetWorldPosition(scene, target));
                    drawList.AddLine(point, targetPoint, color, 1f);
                }
            }
        }

        /// <summary>
        ///     Draws the spatial audio listener marker in the scene view.
        /// </summary>
        public static void DrawAudioListener(ImDrawListPtr drawList, Vector2F worldPosition, SceneView view)
        {
            Vector2F point = view.WorldToScreen(worldPosition);
            uint color = ImGui.GetColorU32(new Vector4F(0.98f, 0.72f, 0.25f, 0.9f));
            drawList.AddCircle(point, 8f, color, 20, 1.5f);
            drawList.AddCircleFilled(point, 2.5f, color);
            drawList.AddLine(new Vector2F(point.X - 13f, point.Y), new Vector2F(point.X - 7f, point.Y), color, 1.5f);
            drawList.AddLine(new Vector2F(point.X + 7f, point.Y), new Vector2F(point.X + 13f, point.Y), color, 1.5f);
            drawList.AddLine(new Vector2F(point.X, point.Y - 13f), new Vector2F(point.X, point.Y - 7f), color, 1.5f);
            drawList.AddLine(new Vector2F(point.X, point.Y + 7f), new Vector2F(point.X, point.Y + 13f), color, 1.5f);
        }

        /// <summary>
        ///     Draws only text objects. Used to overlay text on top of the framebuffer-rendered game view.
        /// </summary>
        public static void DrawTextObjects(ImDrawListPtr drawList, SceneDocument scene, SceneView view, bool editorPreview, string projectRoot = null)
        {
            _ = projectRoot;
            List<SceneObject> ordered = SortForRendering(scene);
            Bounds2D cullBounds = view.VisibleWorldBounds.Expand(64f / MathF.Max(0.0001f, view.Zoom));
            for (int i = 0; i < ordered.Count; i++)
            {
                SceneObject sceneObject = ordered[i];
                if (!SceneHierarchy.IsVisibleInHierarchy(scene, sceneObject) || sceneObject.Shape != SceneShapeKind.Text)
                {
                    continue;
                }

                if (!SceneGeometry.GetBounds(sceneObject, scene).Intersects(cullBounds))
                {
                    continue;
                }

                DrawTextObject(drawList, sceneObject, view, editorPreview, scene);
                LastTextObjects++;
            }
        }

        /// <summary>
        ///     Draws one scene object.
        /// </summary>
        public static void DrawObject(ImDrawListPtr drawList, SceneObject sceneObject, SceneView view, bool editorPreview,
            string projectRoot = null, SceneDocument scene = null)
        {
            if (!SceneHierarchy.IsVisibleInHierarchy(scene, sceneObject))
            {
                return;
            }

            if (sceneObject.Shape == SceneShapeKind.Empty)
            {
                if (!editorPreview)
                {
                    return;
                }

                Vector2F center = view.WorldToScreen(SceneHierarchy.GetWorldPosition(scene, sceneObject));
                uint markerColor = ImGui.GetColorU32(SceneHierarchy.IsActiveInHierarchy(scene, sceneObject)
                    ? new Vector4F(0.85f, 0.85f, 0.9f, 0.9f)
                    : new Vector4F(0.85f, 0.85f, 0.9f, 0.3f));
                float radius = 7f;
                drawList.AddLine(new Vector2F(center.X - radius, center.Y), new Vector2F(center.X + radius, center.Y), markerColor, 1.5f);
                drawList.AddLine(new Vector2F(center.X, center.Y - radius), new Vector2F(center.X, center.Y + radius), markerColor, 1.5f);
                drawList.AddCircle(center, radius, markerColor, 12, 1.2f);
                return;
            }

            if (sceneObject.Shape == SceneShapeKind.Text)
            {
                DrawTextObject(drawList, sceneObject, view, editorPreview, scene);
                LastTextObjects++;
                return;
            }

            Vector4F color = sceneObject.Color;
            if (!SceneHierarchy.IsActiveInHierarchy(scene, sceneObject))
            {
                color = new Vector4F(color.X, color.Y, color.Z, color.W * 0.35f);
            }

            bool triggerPreview = sceneObject.IsTrigger && editorPreview;
            if (triggerPreview)
            {
                color = new Vector4F(color.X, color.Y, color.Z, color.W * 0.45f);
            }

            if (!string.IsNullOrWhiteSpace(sceneObject.TexturePath) &&
                sceneObject.Shape != SceneShapeKind.Line &&
                sceneObject.Shape != SceneShapeKind.Text)
            {
                IntPtr texture = TextureLibrary.GetOrLoad(sceneObject.TexturePath, projectRoot);
                if (texture != IntPtr.Zero)
                {
                    DrawSprite(drawList, sceneObject, view, texture, color, editorPreview, scene);
                    LastSpriteObjects++;
                    return;
                }
            }

            if (sceneObject.Shape == SceneShapeKind.Line)
            {
                DrawLineObject(drawList, sceneObject, view, color, scene);
                LastLineObjects++;
                return;
            }

            Vector2F[] worldPolygon = SceneGeometry.GetWorldPolygon(sceneObject, scene);
            if (worldPolygon.Length < 3)
            {
                return;
            }

            Vector2F[] screenPolygon = new Vector2F[worldPolygon.Length];
            for (int i = 0; i < worldPolygon.Length; i++)
            {
                screenPolygon[i] = view.WorldToScreen(worldPolygon[i]);
            }

            if (color.W > 0.001f)
            {
                drawList.AddConvexPolyFilled(ref screenPolygon[0], screenPolygon.Length, ImGui.GetColorU32(color));
            }

            Vector4F outlineColor = triggerPreview
                ? new Vector4F(0.98f, 0.76f, 0.25f, 0.95f)
                : OutlineColor;
            drawList.AddPolyline(
                ref screenPolygon[0],
                screenPolygon.Length,
                ImGui.GetColorU32(outlineColor),
                ImDrawFlags.Closed,
                1.5f);
            LastPolygonObjects++;
        }

        /// <summary>
        ///     Computes the sprite-sheet UV corners. u0/v0 map to the quad's top-left corner.
        /// </summary>
        public static void GetSpriteUV(SceneObject sceneObject, out float u0, out float v0, out float u1, out float v1) =>
            SceneRenderUtility.GetSpriteUV(sceneObject, out u0, out v0, out u1, out v1);

        /// <summary>
        ///     Draws a textured sprite using the four transformed object corners.
        /// </summary>
        private static void DrawSprite(ImDrawListPtr drawList, SceneObject sceneObject, SceneView view, IntPtr texture,
            Vector4F color, bool editorPreview, SceneDocument scene)
        {
            Vector2F[] worldCorners = SceneGeometry.GetWorldCorners(sceneObject, scene);
            Vector2F p1 = view.WorldToScreen(worldCorners[0]);
            Vector2F p2 = view.WorldToScreen(worldCorners[1]);
            Vector2F p3 = view.WorldToScreen(worldCorners[2]);
            Vector2F p4 = view.WorldToScreen(worldCorners[3]);
            GetSpriteUV(sceneObject, out float u0, out float v0, out float u1, out float v1);
            Vector2F uv1 = new Vector2F(u0, v0);
            Vector2F uv2 = new Vector2F(u1, v0);
            Vector2F uv3 = new Vector2F(u1, v1);
            Vector2F uv4 = new Vector2F(u0, v1);
            drawList.AddImageQuad(texture, p1, p2, p3, p4, uv1, uv2, uv3, uv4, ImGui.GetColorU32(color));
            if (editorPreview)
            {
                drawList.AddLine(p1, p2, ImGui.GetColorU32(new Vector4F(0f, 0f, 0f, 0.25f)), 1f);
                drawList.AddLine(p2, p3, ImGui.GetColorU32(new Vector4F(0f, 0f, 0f, 0.25f)), 1f);
                drawList.AddLine(p3, p4, ImGui.GetColorU32(new Vector4F(0f, 0f, 0f, 0.25f)), 1f);
                drawList.AddLine(p4, p1, ImGui.GetColorU32(new Vector4F(0f, 0f, 0f, 0.25f)), 1f);
            }
        }

        /// <summary>
        ///     Draws a line or beam shape.
        /// </summary>
        private static void DrawLineObject(ImDrawListPtr drawList, SceneObject sceneObject, SceneView view,
            Vector4F color, SceneDocument scene)
        {
            SceneGeometry.GetLineEndpoints(sceneObject, out Vector2F worldStart, out Vector2F worldEnd, scene);
            Vector2F start = view.WorldToScreen(worldStart);
            Vector2F end = view.WorldToScreen(worldEnd);
            SceneWorldTransform transform = SceneHierarchy.Resolve(scene, sceneObject);
            float scale = MathF.Max(MathF.Abs(transform.Scale.X), MathF.Abs(transform.Scale.Y));
            float thickness = MathF.Max(1f, sceneObject.LineThickness * scale * view.Zoom);
            uint packed = ImGui.GetColorU32(color);
            drawList.AddLine(start, end, packed, thickness);
            if (thickness > 2f)
            {
                float radius = thickness * 0.5f;
                drawList.AddCircleFilled(start, radius, packed);
                drawList.AddCircleFilled(end, radius, packed);
            }
        }

        /// <summary>
        ///     Draws a text object centered on its transform.
        /// </summary>
        public static void DrawTextObject(ImDrawListPtr drawList, SceneObject sceneObject, SceneView view,
            bool editorPreview, SceneDocument scene = null)
        {
            _ = editorPreview;
            if (string.IsNullOrEmpty(sceneObject.Text))
            {
                return;
            }

            SceneWorldTransform transform = SceneHierarchy.Resolve(scene, sceneObject);
            Vector4F color = sceneObject.Color;
            if (!transform.Active)
            {
                color = new Vector4F(color.X, color.Y, color.Z, color.W * 0.35f);
            }

            float scale = MathF.Max(MathF.Abs(transform.Scale.X), MathF.Abs(transform.Scale.Y));
            float fontSize = MathF.Max(1f, sceneObject.FontSize * scale * view.Zoom);
            float baseFontSize = MathF.Max(1f, ImGui.GetFontSize());
            Vector2F baseSize = ImGui.CalcTextSize(sceneObject.Text);
            float ratio = fontSize / baseFontSize;
            Vector2F scaledSize = new Vector2F(baseSize.X * ratio, baseSize.Y * ratio);
            Vector2F center = view.WorldToScreen(transform.Position);
            Vector2F drawPos = new Vector2F(center.X - scaledSize.X * 0.5f, center.Y - scaledSize.Y * 0.5f);
            drawList.AddText(ImGui.GetFont(), fontSize, drawPos, ImGui.GetColorU32(color), sceneObject.Text);
        }

        /// <summary>
        ///     Draws a lightweight outline for secondary selected objects in a multi-selection.
        /// </summary>
        public static void DrawSelectionHighlight(ImDrawListPtr drawList, SceneObject sceneObject, SceneView view,
            SceneDocument scene = null)
        {
            if (sceneObject == null)
            {
                return;
            }

            Bounds2D bounds = SceneGeometry.GetBounds(sceneObject, scene);
            Vector2F a = view.WorldToScreen(bounds.Min);
            Vector2F b = view.WorldToScreen(bounds.Max);
            Vector2F min = new Vector2F(MathF.Min(a.X, b.X), MathF.Min(a.Y, b.Y));
            Vector2F max = new Vector2F(MathF.Max(a.X, b.X), MathF.Max(a.Y, b.Y));
            drawList.AddRect(min, max, ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.AccentHover, 0.75f)), 0f, ImDrawFlags.None, 1.5f);
        }

        /// <summary>
        ///     Draws the selection outline and the active tool handles.
        /// </summary>
        public static void DrawSelection(ImDrawListPtr drawList, SceneObject sceneObject, SceneView view,
            EditorTool tool, SceneDocument scene = null)
        {
            if (sceneObject == null)
            {
                return;
            }

            SceneWorldTransform transform = SceneHierarchy.Resolve(scene, sceneObject);
            Vector2F[] worldPolygon = SceneGeometry.GetWorldPolygon(sceneObject, scene);
            if (worldPolygon.Length >= 3)
            {
                Vector2F[] screenPolygon = new Vector2F[worldPolygon.Length];
                for (int i = 0; i < worldPolygon.Length; i++)
                {
                    screenPolygon[i] = view.WorldToScreen(worldPolygon[i]);
                }

                drawList.AddPolyline(
                    ref screenPolygon[0],
                    screenPolygon.Length,
                    ImGui.GetColorU32(SelectionColor),
                    ImDrawFlags.Closed,
                    2f);
            }
            else
            {
                Vector2F center = view.WorldToScreen(transform.Position);
                drawList.AddCircle(center, 30f, ImGui.GetColorU32(SelectionColor), 24, 2f);
            }

            if (tool == EditorTool.Scale)
            {
                Vector2F[] corners = GetCornerHandles(sceneObject, view, scene);
                for (int i = 0; i < corners.Length; i++)
                {
                    Vector2F p = corners[i];
                    Vector2F min = new Vector2F(p.X - 4.5f, p.Y - 4.5f);
                    Vector2F max = new Vector2F(p.X + 4.5f, p.Y + 4.5f);
                    drawList.AddRectFilled(min, max, ImGui.GetColorU32(HandleBorderColor));
                    drawList.AddRect(min, max, ImGui.GetColorU32(HandleColor), 0f, ImDrawFlags.None, 1.5f);
                }
            }
            else if (tool == EditorTool.Rotate)
            {
                Vector2F handle = GetRotationHandle(sceneObject, view, out Vector2F basePoint, scene);
                drawList.AddLine(basePoint, handle, ImGui.GetColorU32(SelectionColor), 1.5f);
                drawList.AddCircleFilled(handle, 5f, ImGui.GetColorU32(HandleColor));
                drawList.AddCircle(handle, 5f, ImGui.GetColorU32(HandleBorderColor), 16, 1.5f);
            }
            else if (tool == EditorTool.Move)
            {
                Vector2F center = view.WorldToScreen(transform.Position);
                drawList.AddCircle(center, 3.5f, ImGui.GetColorU32(SelectionColor), 12, 1.5f);
            }
        }

        /// <summary>
        ///     Returns the four screen-space corner handles in top-left, top-right, bottom-right, bottom-left order.
        /// </summary>
        public static Vector2F[] GetCornerHandles(SceneObject sceneObject, SceneView view, SceneDocument scene = null)
        {
            Vector2F[] world = SceneGeometry.GetWorldCorners(sceneObject, scene);
            Vector2F[] screen = new Vector2F[world.Length];
            for (int i = 0; i < world.Length; i++)
            {
                screen[i] = view.WorldToScreen(world[i]);
            }

            return screen;
        }

        /// <summary>
        ///     Returns the screen-space rotation handle and its base point.
        /// </summary>
        public static Vector2F GetRotationHandle(SceneObject sceneObject, SceneView view, out Vector2F basePoint,
            SceneDocument scene = null)
        {
            basePoint = view.WorldToScreen(SceneGeometry.GetTopCenter(sceneObject, scene));
            Vector2F center = view.WorldToScreen(SceneHierarchy.GetWorldPosition(scene, sceneObject));
            float dx = basePoint.X - center.X;
            float dy = basePoint.Y - center.Y;
            float length = MathF.Sqrt(dx * dx + dy * dy);
            if (length < 0.001f)
            {
                return new Vector2F(basePoint.X, basePoint.Y - 28f);
            }

            return new Vector2F(basePoint.X + dx / length * 28f, basePoint.Y + dy / length * 28f);
        }

        /// <summary>
        /// Ises the major step using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="step">The step</param>
        /// <returns>The bool</returns>
        private static bool IsMajorStep(float value, float step)
        {
            float ratio = value / step;
            int rounded = (int) MathF.Round(ratio);
            return MathF.Abs(ratio - rounded) < 0.001f && ((rounded % 4) + 4) % 4 == 0;
        }
    }
}
