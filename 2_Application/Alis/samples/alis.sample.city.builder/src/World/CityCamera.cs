// --------------------------------------------------------------------------
//  File: CityCamera.cs
//  Alis: METROPOLIS - CITY ARCHITECT - smooth isometric camera
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Isometric camera with smooth panning, zoom, map bounds clamping and screen/world transforms.</summary>
    public sealed class CityCamera
    {
        /// <summary>
        /// The target
        /// </summary>
        private Vector2F _target;
        /// <summary>
        /// The zoom
        /// </summary>
        private float _zoom = 1f;
        /// <summary>
        /// The bounds
        /// </summary>
        private Aabb _bounds;

        /// <summary>Initializes the camera at design centre.</summary>
        public CityCamera()
        {
            ViewWidth = CityConfig.DesignWidth;
            ViewHeight = CityConfig.DesignHeight;
            _bounds = new Aabb(-640f, -160f, 640f, 640f);
            Position = Vec.Zero;
            _target = Vec.Zero;
        }

        /// <summary>Gets or sets current smoothed camera centre in world pixels.</summary>
        public Vector2F Position { get; set; }

        /// <summary>Gets target camera centre used by smoothing.</summary>
        public Vector2F Target => _target;

        /// <summary>Gets or sets viewport logical width.</summary>
        public float ViewWidth { get; set; }

        /// <summary>Gets or sets viewport logical height.</summary>
        public float ViewHeight { get; set; }

        /// <summary>Gets world bounds used to clamp the camera.</summary>
        public Aabb Bounds => _bounds;

        /// <summary>Gets or sets zoom clamped to the configured range.</summary>
        public float Zoom
        {
            get => _zoom;
            set
            {
                _zoom = CityConfig.Clamp(value, CityConfig.MinCameraZoom, CityConfig.MaxCameraZoom);
                _target = Clamp(_target);
                Position = Clamp(Position);
            }
        }

        /// <summary>Gets zoomed visible world width.</summary>
        public float VisibleWidth => ViewWidth / _zoom;

        /// <summary>Gets zoomed visible world height.</summary>
        public float VisibleHeight => ViewHeight / _zoom;

        /// <summary>Configures camera bounds for a map and centres it.</summary>
        public void Configure(CityMap map)
        {
            if (map == null)
            {
                return;
            }

            float minX = -map.Height * CityConfig.TileWidth * 0.5f;
            float maxX = map.Width * CityConfig.TileWidth * 0.5f;
            float minY = -CityConfig.TileHeight * 0.5f;
            float maxY = (map.Width + map.Height - 1) * CityConfig.TileHeight * 0.5f;
            _bounds = new Aabb(minX, minY, maxX, maxY);
            Vector2F center = IsoMath.GridToWorld(map.Width / 2, map.Height / 2);
            SnapTo(center);
        }

        /// <summary>Immediately centres the camera on a world point.</summary>
        public void SnapTo(Vector2F world)
        {
            _target = Clamp(world);
            Position = _target;
        }

        /// <summary>Immediately centres the camera on a grid cell.</summary>
        public void FocusCell(int gx, int gy)
        {
            SnapTo(IsoMath.GridToWorld(gx, gy));
        }

        /// <summary>Pans the target by a world-space delta.</summary>
        public void PanWorld(float dx, float dy)
        {
            _target = Clamp(new Vector2F(_target.X + dx, _target.Y + dy));
        }

        /// <summary>Applies frame input panning and smoothing.</summary>
        public void Update(float deltaTime, float inputX, float inputY)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            float speed = 520f / Math.Max(0.5f, _zoom);
            if (Math.Abs(inputX) > 0.001f || Math.Abs(inputY) > 0.001f)
            {
                PanWorld(inputX * speed * deltaTime, inputY * speed * deltaTime);
            }

            float blend = 1f - (float) Math.Exp(-10f * Math.Min(deltaTime, 0.1f));
            Position = Vec.Lerp(Position, _target, blend);
            Position = Clamp(Position);
        }

        /// <summary>Adjusts zoom by a multiplicative step around the camera centre.</summary>
        public void ZoomBy(float steps)
        {
            Zoom = _zoom * (1f + steps * 0.12f);
        }

        /// <summary>Converts a world point to logical screen coordinates.</summary>
        public Vector2F WorldToScreen(Vector2F world)
        {
            return new Vector2F((world.X - Position.X) * _zoom + ViewWidth * 0.5f,
                (world.Y - Position.Y) * _zoom + ViewHeight * 0.5f);
        }

        /// <summary>Converts logical screen coordinates to world coordinates.</summary>
        public Vector2F ScreenToWorld(Vector2F screen)
        {
            return new Vector2F((screen.X - ViewWidth * 0.5f) / _zoom + Position.X,
                (screen.Y - ViewHeight * 0.5f) / _zoom + Position.Y);
        }

        /// <summary>Returns whether a world point is inside the visible viewport with margin.</summary>
        public bool IsPointVisible(Vector2F world, float margin = 80f)
        {
            Vector2F screen = WorldToScreen(world);
            return screen.X >= -margin && screen.X <= ViewWidth + margin && screen.Y >= -margin &&
                   screen.Y <= ViewHeight + margin;
        }

        /// <summary>Clamps a world point so the viewport stays inside map bounds.</summary>
        public Vector2F Clamp(Vector2F world)
        {
            float halfW = VisibleWidth * 0.5f;
            float halfH = VisibleHeight * 0.5f;
            float x;
            if (_bounds.Width <= halfW * 2f)
            {
                x = (_bounds.MinX + _bounds.MaxX) * 0.5f;
            }
            else
            {
                x = Math.Max(_bounds.MinX + halfW, Math.Min(_bounds.MaxX - halfW, world.X));
            }

            float y;
            if (_bounds.Height <= halfH * 2f)
            {
                y = (_bounds.MinY + _bounds.MaxY) * 0.5f;
            }
            else
            {
                y = Math.Max(_bounds.MinY + halfH, Math.Min(_bounds.MaxY - halfH, world.Y));
            }

            return new Vector2F(x, y);
        }
    }
}
