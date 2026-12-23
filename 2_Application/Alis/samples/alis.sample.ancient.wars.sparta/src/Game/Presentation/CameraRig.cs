//  --------------------------------------------------------------------------
//  File:CameraRig.cs
//  Alis Sample RTS - RTS camera: pan, cursor-anchored zoom and map clamping
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Numerics;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs;
using Alis.Core.Ecs.Components;
using Alis.Core.Ecs.Components.Render;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Presentation
{
    /// <summary>
    ///     Camera model of the RTS. Simulation coordinates use tiles (1 tile = 1 unit) with the
    ///     origin at the top-left corner and Y pointing down. A tile is drawn 32 * zoom pixels wide
    ///     (1 world unit = 32 pixels at zoom 1).
    /// </summary>
    public sealed class CameraRig
    {
        /// <summary>Minimum zoom: the whole map is visible.</summary>
        public const float MinZoom = 0.6f;

        /// <summary>Maximum zoom.</summary>
        public const float MaxZoom = 2.6f;

        /// <summary>Zoom used when a mission starts.</summary>
        public const float DefaultZoom = 1.25f;

        /// <summary>Screen pixels per world unit per zoom level (32 * zoom).</summary>
        public const float PixelsPerTilePerZoom = 32f;

        /// <summary>
        /// Initializes a new instance of the <see cref="CameraRig"/> class
        /// </summary>
        /// <param name="viewportWidth">The viewport width</param>
        /// <param name="viewportHeight">The viewport height</param>
        /// <param name="mapWidth">The map width</param>
        /// <param name="mapHeight">The map height</param>
        public CameraRig(int viewportWidth, int viewportHeight, int mapWidth, int mapHeight)
        {
            ViewportWidth = viewportWidth;
            ViewportHeight = viewportHeight;
            MapWidth = mapWidth;
            MapHeight = mapHeight;
            Zoom = DefaultZoom;
            CenterX = mapWidth * 0.5f;
            CenterY = mapHeight * 0.5f;
            Clamp();
        }

        /// <summary>Logical viewport width in pixels.</summary>
        public int ViewportWidth { get; set; }

        /// <summary>Logical viewport height in pixels.</summary>
        public int ViewportHeight { get; set; }

        /// <summary>Map height in tiles.</summary>
        public int MapHeight { get; private set; }

        /// <summary>Map width in tiles.</summary>
        public int MapWidth { get; private set; }

        /// <summary>Camera centre X in simulation coordinates.</summary>
        public float CenterX { get; private set; }

        /// <summary>Camera centre Y in simulation coordinates.</summary>
        public float CenterY { get; private set; }

        /// <summary>Zoom factor (1 = whole map, 2 = default close view).</summary>
        public float Zoom { get; private set; }

        /// <summary>Left HUD-safe margin in logical screen pixels that the camera may expose.</summary>
        public float ScreenMarginLeft { get; private set; }

        /// <summary>Top HUD-safe margin in logical screen pixels that the camera may expose.</summary>
        public float ScreenMarginTop { get; private set; }

        /// <summary>Right HUD-safe margin in logical screen pixels that the camera may expose.</summary>
        public float ScreenMarginRight { get; private set; }

        /// <summary>Bottom HUD-safe margin in logical screen pixels that the camera may expose.</summary>
        public float ScreenMarginBottom { get; private set; }

        /// <summary>Visible width of the world in tiles.</summary>
        public float VisibleWidth => ViewportWidth / (PixelsPerTilePerZoom * Zoom);

        /// <summary>Visible height of the world in tiles.</summary>
        public float VisibleHeight => ViewportHeight / (PixelsPerTilePerZoom * Zoom);

        /// <summary>Screen pixels per tile at the current zoom.</summary>
        public float PixelsPerTile => PixelsPerTilePerZoom * Zoom;

        /// <summary>Converts a screen position in logical pixels to simulation coordinates.</summary>
        public Vector2 ScreenToSim(float screenX, float screenY)
        {
            float simX = CenterX + (screenX - ViewportWidth * 0.5f) / PixelsPerTile;
            float simY = CenterY + (screenY - ViewportHeight * 0.5f) / PixelsPerTile;
            return new Vector2(simX, simY);
        }

        /// <summary>Converts simulation coordinates to a screen position in logical pixels.</summary>
        public Vector2 SimToScreen(Vector2 sim)
        {
            float sx = ViewportWidth * 0.5f + (sim.X - CenterX) * PixelsPerTile;
            float sy = ViewportHeight * 0.5f + (sim.Y - CenterY) * PixelsPerTile;
            return new Vector2(sx, sy);
        }

        /// <summary>Pans the camera by a delta expressed in simulation units.</summary>
        public void Pan(float deltaX, float deltaY)
        {
            CenterX += deltaX;
            CenterY += deltaY;
            Clamp();
        }

        /// <summary>Moves the camera centre to a simulation position, clamped to the map.</summary>
        public void MoveTo(float simX, float simY)
        {
            CenterX = simX;
            CenterY = simY;
            Clamp();
        }

        /// <summary>Changes the zoom level, keeping the world point under the cursor fixed on screen.</summary>
        public void ZoomAt(float screenX, float screenY, float deltaZoom)
        {
            Vector2 anchor = ScreenToSim(screenX, screenY);
            float newZoom = SimMathClamp(Zoom + deltaZoom, MinZoom, MaxZoom);
            if (MathF.Abs(newZoom - Zoom) < 0.0001f)
            {
                return;
            }

            Zoom = newZoom;
            CenterX = anchor.X - (screenX - ViewportWidth * 0.5f) / PixelsPerTile;
            CenterY = anchor.Y - (screenY - ViewportHeight * 0.5f) / PixelsPerTile;
            Clamp();
        }

        /// <summary>Sets the zoom level clamped to [MinZoom, MaxZoom].</summary>
        /// <param name="zoom">Requested zoom.</param>
        public void SetZoom(float zoom)
        {
            Zoom = SimMathClamp(zoom, MinZoom, MaxZoom);
            Clamp();
        }

        /// <summary>
        ///     Sets HUD-safe screen margins in logical pixels. The camera may pan the map edges
        ///     inward by these margins so border tiles are not trapped under fixed overlays.
        /// </summary>
        /// <param name="left">Left inset in logical pixels.</param>
        /// <param name="top">Top inset in logical pixels.</param>
        /// <param name="right">Right inset in logical pixels.</param>
        /// <param name="bottom">Bottom inset in logical pixels.</param>
        public void SetScreenMargins(float left, float top, float right, float bottom)
        {
            ScreenMarginLeft = Math.Max(0f, left);
            ScreenMarginTop = Math.Max(0f, top);
            ScreenMarginRight = Math.Max(0f, right);
            ScreenMarginBottom = Math.Max(0f, bottom);
            Clamp();
        }

        /// <summary>
        ///     Keeps the camera inside the map when zoomed in, or centred when the map fits.
        ///     Configured screen margins widen the pan range so map edges can clear fixed HUD panels.
        /// </summary>
        public void Clamp()
        {
            float halfW = VisibleWidth * 0.5f;
            float halfH = VisibleHeight * 0.5f;
            float minX = halfW - ScreenMarginLeft / PixelsPerTile;
            float maxX = MapWidth - halfW + ScreenMarginRight / PixelsPerTile;
            if (minX > maxX)
            {
                CenterX = MapWidth * 0.5f;
            }
            else
            {
                CenterX = SimMathClamp(CenterX, minX, maxX);
            }

            float minY = halfH - ScreenMarginTop / PixelsPerTile;
            float maxY = MapHeight - halfH + ScreenMarginBottom / PixelsPerTile;
            if (minY > maxY)
            {
                CenterY = MapHeight * 0.5f;
            }
            else
            {
                CenterY = SimMathClamp(CenterY, minY, maxY);
            }
        }

        /// <summary>Updates the engine camera entity transform and view size.</summary>
        /// <param name="engineCamera">Camera entity.</param>
        public void Apply(GameObject engineCamera)
        {
            Clamp();
            ref Transform transform = ref engineCamera.Get<Transform>();
            transform.Position = new Vector2F(CenterX, MapHeight - CenterY);
            ref Camera camera = ref engineCamera.Get<Camera>();
            camera.Position = transform.Position;
            camera.Resolution = new Vector2F(ViewportWidth / Zoom, ViewportHeight / Zoom);
        }

        /// <summary>
        ///     Updates the logical viewport size after a window/resolution change while preserving
        ///     the camera centre and zoom, then clamps to the map bounds.
        /// </summary>
        /// <param name="width">New logical viewport width.</param>
        /// <param name="height">New logical viewport height.</param>
        public void SetViewportSize(int width, int height)
        {
            if (width <= 0 || height <= 0)
            {
                return;
            }

            ViewportWidth = width;
            ViewportHeight = height;
            Clamp();
        }

        /// <summary>Updates map height after a mission reload.</summary>
        /// <param name="mapHeight">New map height in tiles.</param>
        public void Resize(int mapWidth, int mapHeight)
        {
            MapWidth = mapWidth;
            MapHeight = mapHeight;
            CenterX = mapWidth * 0.5f;
            CenterY = mapHeight * 0.5f;
            Zoom = DefaultZoom;
            Clamp();
        }

        /// <summary>
        /// Sims the math clamp using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <returns>The float</returns>
        private static float SimMathClamp(float value, float min, float max) => value < min ? min : value > max ? max : value;
    }
}
