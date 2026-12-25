using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Immediate-mode renderer for 2D scenes.
    /// </summary>
    public static class SceneRenderer
    {
        private static readonly Vector4F CanvasColor = new Vector4F(0.055f, 0.06f, 0.07f, 1f);
        private static readonly Vector4F GridColor = new Vector4F(1f, 1f, 1f, 0.075f);
        private static readonly Vector4F GridMajorColor = new Vector4F(1f, 1f, 1f, 0.14f);
        private static readonly Vector4F AxisColor = new Vector4F(0.35f, 0.55f, 0.85f, 0.55f);
        private static readonly Vector4F OutlineColor = new Vector4F(0f, 0f, 0f, 0.55f);
        private static readonly Vector4F SelectionColor = new Vector4F(0.30f, 0.85f, 1f, 1f);
        private static readonly Vector4F HandleColor = new Vector4F(0.96f, 0.96f, 0.96f, 1f);
        private static readonly Vector4F HandleBorderColor = new Vector4F(0.05f, 0.05f, 0.05f, 0.9f);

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
            drawList.AddRect(rectMin, rectMax, ImGui.GetColorU32(new Vector4F(0.28f, 0.31f, 0.36f, 1f)), 0f, ImDrawFlags.None, 1f);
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
        ///     Draws all visible objects in render order.
        /// </summary>
        public static void DrawSceneObjects(ImDrawListPtr drawList, SceneDocument scene, SceneView view, bool editorPreview)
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

            for (int i = 0; i < ordered.Count; i++)
            {
                SceneObject sceneObject = ordered[i];
                if (!sceneObject.Visible)
                {
                    continue;
                }

                DrawObject(drawList, sceneObject, view, editorPreview);
            }
        }

        /// <summary>
        ///     Draws one scene object.
        /// </summary>
        public static void DrawObject(ImDrawListPtr drawList, SceneObject sceneObject, SceneView view, bool editorPreview)
        {
            if (sceneObject.Shape == SceneShapeKind.Empty)
            {
                if (!editorPreview)
                {
                    return;
                }

                Vector2F center = view.WorldToScreen(sceneObject.Position);
                uint markerColor = ImGui.GetColorU32(sceneObject.Active
                    ? new Vector4F(0.85f, 0.85f, 0.9f, 0.9f)
                    : new Vector4F(0.85f, 0.85f, 0.9f, 0.3f));
                float radius = 7f;
                drawList.AddLine(new Vector2F(center.X - radius, center.Y), new Vector2F(center.X + radius, center.Y), markerColor, 1.5f);
                drawList.AddLine(new Vector2F(center.X, center.Y - radius), new Vector2F(center.X, center.Y + radius), markerColor, 1.5f);
                drawList.AddCircle(center, radius, markerColor, 12, 1.2f);
                return;
            }

            Vector2F[] worldPolygon = SceneGeometry.GetWorldPolygon(sceneObject);
            if (worldPolygon.Length < 3)
            {
                return;
            }

            Vector2F[] screenPolygon = new Vector2F[worldPolygon.Length];
            for (int i = 0; i < worldPolygon.Length; i++)
            {
                screenPolygon[i] = view.WorldToScreen(worldPolygon[i]);
            }

            Vector4F color = sceneObject.Color;
            if (!sceneObject.Active)
            {
                color = new Vector4F(color.X, color.Y, color.Z, color.W * 0.35f);
            }

            if (color.W > 0.001f)
            {
                drawList.AddConvexPolyFilled(ref screenPolygon[0], screenPolygon.Length, ImGui.GetColorU32(color));
            }

            drawList.AddPolyline(
                ref screenPolygon[0],
                screenPolygon.Length,
                ImGui.GetColorU32(OutlineColor),
                ImDrawFlags.Closed,
                1.5f);
        }

        /// <summary>
        ///     Draws the selection outline and the active tool handles.
        /// </summary>
        public static void DrawSelection(ImDrawListPtr drawList, SceneObject sceneObject, SceneView view, EditorTool tool)
        {
            if (sceneObject == null)
            {
                return;
            }

            Vector2F[] worldPolygon = SceneGeometry.GetWorldPolygon(sceneObject);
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
                Vector2F center = view.WorldToScreen(sceneObject.Position);
                drawList.AddCircle(center, 30f, ImGui.GetColorU32(SelectionColor), 24, 2f);
            }

            if (tool == EditorTool.Scale)
            {
                Vector2F[] corners = GetCornerHandles(sceneObject, view);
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
                Vector2F topCenter = view.WorldToScreen(SceneGeometry.GetTopCenter(sceneObject));
                Vector2F handle = GetRotationHandle(sceneObject, view, out Vector2F basePoint);
                drawList.AddLine(basePoint, handle, ImGui.GetColorU32(SelectionColor), 1.5f);
                drawList.AddCircleFilled(handle, 5f, ImGui.GetColorU32(HandleColor));
                drawList.AddCircle(handle, 5f, ImGui.GetColorU32(HandleBorderColor), 16, 1.5f);
                _ = topCenter;
            }
            else if (tool == EditorTool.Move)
            {
                Vector2F center = view.WorldToScreen(sceneObject.Position);
                drawList.AddCircle(center, 3.5f, ImGui.GetColorU32(SelectionColor), 12, 1.5f);
            }
        }

        /// <summary>
        ///     Returns the four screen-space corner handles in top-left, top-right, bottom-right, bottom-left order.
        /// </summary>
        public static Vector2F[] GetCornerHandles(SceneObject sceneObject, SceneView view)
        {
            Vector2F[] world = SceneGeometry.GetWorldCorners(sceneObject);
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
        public static Vector2F GetRotationHandle(SceneObject sceneObject, SceneView view, out Vector2F basePoint)
        {
            basePoint = view.WorldToScreen(SceneGeometry.GetTopCenter(sceneObject));
            Vector2F center = view.WorldToScreen(sceneObject.Position);
            float dx = basePoint.X - center.X;
            float dy = basePoint.Y - center.Y;
            float length = MathF.Sqrt(dx * dx + dy * dy);
            if (length < 0.001f)
            {
                return new Vector2F(basePoint.X, basePoint.Y - 28f);
            }

            return new Vector2F(basePoint.X + dx / length * 28f, basePoint.Y + dy / length * 28f);
        }

        private static bool IsMajorStep(float value, float step)
        {
            float ratio = value / step;
            int rounded = (int) MathF.Round(ratio);
            return MathF.Abs(ratio - rounded) < 0.001f && ((rounded % 4) + 4) % 4 == 0;
        }
    }
}
