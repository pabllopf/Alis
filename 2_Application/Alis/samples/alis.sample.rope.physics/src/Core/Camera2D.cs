// --------------------------------------------------------------------------
//  File:Camera2D.cs
//  Alis: ROPEBOUND - Physics Adventure - smooth side-view camera with look-ahead
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>
    ///     2D side-view camera with smooth follow, velocity look-ahead, configurable zoom,
    ///     level bounds clamping and world/screen transforms.
    /// </summary>
    public sealed class Camera2D
    {
        /// <summary>
        /// The default camera zoom
        /// </summary>
        private float _zoom = RopeConfig.DefaultCameraZoom;

        /// <summary>Initializes camera at a position.</summary>
        public Camera2D(Vector2F position = default)
        {
            Position = position;
            Bounds = new Aabb(0f, 0f, 640f, 360f);
        }

        /// <summary>Gets or sets camera center world position.</summary>
        public Vector2F Position { get; set; }

        /// <summary>Gets or sets configured world bounds.</summary>
        public Aabb Bounds { get; set; }

        /// <summary>Gets or sets viewport logical width.</summary>
        public float ViewWidth { get; set; } = RopeConfig.DesignWidth;

        /// <summary>Gets or sets viewport logical height.</summary>
        public float ViewHeight { get; set; } = RopeConfig.DesignHeight;

        /// <summary>Gets or sets zoom factor in [MinCameraZoom, MaxCameraZoom].</summary>
        public float Zoom
        {
            get => _zoom;
            set
            {
                _zoom = Vec.Clamp(value, RopeConfig.MinCameraZoom, RopeConfig.MaxCameraZoom);
                Position = ClampToBounds(Position);
            }
        }

        /// <summary>Gets or sets horizontal look-ahead distance in pixels.</summary>
        public float LookAhead { get; set; } = RopeConfig.CameraLookAhead;

        /// <summary>Gets or sets follow smoothing rate.</summary>
        public float SmoothRate { get; set; } = RopeConfig.CameraSmoothRate;

        /// <summary>Gets visible world width at current zoom.</summary>
        public float VisibleWidth => ViewWidth / _zoom;

        /// <summary>Gets visible world height at current zoom.</summary>
        public float VisibleHeight => ViewHeight / _zoom;

        /// <summary>Configures world bounds and snaps to a target.</summary>
        public void Configure(float worldWidth, float worldHeight, Vector2F target)
        {
            Bounds = new Aabb(0f, 0f, Math.Max(ViewWidth, worldWidth), Math.Max(ViewHeight, worldHeight));
            SnapTo(target);
        }

        /// <summary>Immediately centers the camera on a target (clamped).</summary>
        public void SnapTo(Vector2F target)
        {
            Position = ClampToBounds(target);
        }

        /// <summary>Smoothly follows target with velocity look-ahead.</summary>
        /// <param name="target">Followed world point.</param>
        /// <param name="velocity">Target velocity in pixels/second.</param>
        /// <param name="deltaTime">Frame delta.</param>
        public void Follow(Vector2F target, Vector2F velocity, float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            float lookX = Vec.Clamp(velocity.X / RopeConfig.RunSpeed * LookAhead * 0.65f, -LookAhead, LookAhead);
            float lookY = Vec.Clamp(velocity.Y / 420f * 20f, -20f, 20f);
            Vector2F desired = Vec.Add(target, new Vector2F(lookX, lookY));
            desired = ClampToBounds(desired);
            float blend = 1f - (float) Math.Exp(-Math.Max(0.1f, SmoothRate) * Math.Min(deltaTime, 0.1f));
            Position = Vec.Lerp(Position, desired, blend);
            Position = ClampToBounds(Position);
        }

        /// <summary>Converts world point to logical screen point (without shake).</summary>
        public Vector2F WorldToScreen(Vector2F world)
        {
            return new Vector2F((world.X - Position.X) * _zoom + ViewWidth * 0.5f,
                (world.Y - Position.Y) * _zoom + ViewHeight * 0.5f);
        }

        /// <summary>Converts logical screen point to world point.</summary>
        public Vector2F ScreenToWorld(Vector2F screen)
        {
            return new Vector2F((screen.X - ViewWidth * 0.5f) / _zoom + Position.X,
                (screen.Y - ViewHeight * 0.5f) / _zoom + Position.Y);
        }

        /// <summary>Returns whether a world AABB is visible (expanded margin).</summary>
        public bool IsVisible(Aabb worldBounds, float margin = 40f)
        {
            float halfW = VisibleWidth * 0.5f + margin;
            float halfH = VisibleHeight * 0.5f + margin;
            Aabb view = new Aabb(Position.X - halfW, Position.Y - halfH, Position.X + halfW, Position.Y + halfH);
            return view.Intersects(worldBounds);
        }

        /// <summary>Clamps camera position so the view stays inside world bounds.</summary>
        public Vector2F ClampToBounds(Vector2F pos)
        {
            float halfW = ViewWidth / _zoom * 0.5f;
            float halfH = ViewHeight / _zoom * 0.5f;
            float x;
            if (Bounds.Width <= halfW * 2f)
            {
                x = (Bounds.MinX + Bounds.MaxX) * 0.5f;
            }
            else
            {
                x = Math.Max(Bounds.MinX + halfW, Math.Min(Bounds.MaxX - halfW, pos.X));
            }

            float y;
            if (Bounds.Height <= halfH * 2f)
            {
                y = (Bounds.MinY + Bounds.MaxY) * 0.5f;
            }
            else
            {
                y = Math.Max(Bounds.MinY + halfH, Math.Min(Bounds.MaxY - halfH, pos.Y));
            }

            return new Vector2F(x, y);
        }
    }
}
