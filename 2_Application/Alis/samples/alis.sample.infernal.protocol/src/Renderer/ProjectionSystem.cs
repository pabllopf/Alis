// --------------------------------------------------------------------------
//  File: ProjectionSystem.cs
//  Alis: INFERNAL PROTOCOL - billboard projection, scale by depth and visibility culling
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The projected billboard
    /// </summary>
    public struct ProjectedBillboard
    {
        /// <summary>
        /// The visible
        /// </summary>
        public bool Visible;
        /// <summary>
        /// The depth
        /// </summary>
        public float Depth;
        /// <summary>
        /// The lateral
        /// </summary>
        public float Lateral;
        /// <summary>
        /// The screen
        /// </summary>
        public float ScreenX;
        /// <summary>
        /// The top
        /// </summary>
        public float Top;
        /// <summary>
        /// The bottom
        /// </summary>
        public float Bottom;
        /// <summary>
        /// The width
        /// </summary>
        public float Width;
        /// <summary>
        /// The height
        /// </summary>
        public float Height;
        /// <summary>
        /// The scale
        /// </summary>
        public float Scale;
        /// <summary>
        /// The horizontal fraction
        /// </summary>
        public float HorizontalFraction;
    }

    /// <summary>
    /// The projection system class
    /// </summary>
    public static class ProjectionSystem
    {
        /// <summary>
        /// Tans the half fov using the specified fov degrees
        /// </summary>
        /// <param name="fovDegrees">The fov degrees</param>
        /// <returns>The float</returns>
        public static float TanHalfFov(float fovDegrees = GameConfig.FieldOfViewDegrees)
        {
            return (float)Math.Tan(fovDegrees * 0.5f * Math.PI / 180.0);
        }

        /// <summary>
        /// Projects the billboard using the specified player
        /// </summary>
        /// <param name="player">The player</param>
        /// <param name="worldPosition">The world position</param>
        /// <param name="baseZ">The base</param>
        /// <param name="widthUnits">The width units</param>
        /// <param name="heightUnits">The height units</param>
        /// <param name="fovDegrees">The fov degrees</param>
        /// <returns>The result</returns>
        public static ProjectedBillboard ProjectBillboard(PlayerController player, Vec2 worldPosition, float baseZ,
            float widthUnits, float heightUnits, float fovDegrees = GameConfig.FieldOfViewDegrees)
        {
            ProjectedBillboard result = new ProjectedBillboard();
            if (player == null || widthUnits <= 0f || heightUnits <= 0f) return result;
            Vec2 rel = worldPosition - player.Position;
            Vec2 forward = PlayerCamera.Forward(player.Yaw);
            Vec2 right = PlayerCamera.Right(player.Yaw);
            float depth = Vec2.Dot(rel, forward);
            if (depth <= 0.07f) return result;
            float lateral = Vec2.Dot(rel, right);
            float tanHalf = TanHalfFov(fovDegrees);
            float horizontalFraction = lateral / (depth * tanHalf);
            if (horizontalFraction < -1.45f || horizontalFraction > 1.45f) return result;
            float projection = GameConfig.ProjectionDistance(fovDegrees);
            float screenX = GameConfig.DesignWidth * 0.5f + lateral / depth * projection;
            float horizon = PlayerCamera.HorizonY(player.EffectivePitch, GameConfig.DesignHeight, projection);
            float scale = projection / depth;
            float heightPixels = heightUnits * scale;
            float widthPixels = widthUnits * scale;
            float bottom = horizon + (player.EyeZ - baseZ) * scale;
            float top = bottom - heightPixels;
            if (screenX + widthPixels * 0.5f < 0f || screenX - widthPixels * 0.5f > GameConfig.DesignWidth) return result;
            if (bottom < 0f || top > GameConfig.DesignHeight) return result;
            result.Visible = true;
            result.Depth = depth;
            result.Lateral = lateral;
            result.ScreenX = screenX - widthPixels * 0.5f;
            result.Top = top;
            result.Bottom = bottom;
            result.Width = widthPixels;
            result.Height = heightPixels;
            result.Scale = scale;
            result.HorizontalFraction = horizontalFraction;
            return result;
        }

        /// <summary>
        /// Scales the for depth using the specified depth
        /// </summary>
        /// <param name="depth">The depth</param>
        /// <param name="fovDegrees">The fov degrees</param>
        /// <returns>The float</returns>
        public static float ScaleForDepth(float depth, float fovDegrees = GameConfig.FieldOfViewDegrees)
        {
            return depth <= 0.07f ? 0f : GameConfig.ProjectionDistance(fovDegrees) / depth;
        }

        /// <summary>
        /// Ins the view cone using the specified player
        /// </summary>
        /// <param name="player">The player</param>
        /// <param name="worldPosition">The world position</param>
        /// <param name="fovDegrees">The fov degrees</param>
        /// <returns>The bool</returns>
        public static bool InViewCone(PlayerController player, Vec2 worldPosition, float fovDegrees = GameConfig.FieldOfViewDegrees)
        {
            if (player == null) return false;
            Vec2 delta = worldPosition - player.Position;
            float depth = Vec2.Dot(delta, PlayerCamera.Forward(player.Yaw));
            if (depth <= 0.07f) return false;
            float lateral = Vec2.Dot(delta, PlayerCamera.Right(player.Yaw));
            return Math.Abs(lateral) <= depth * TanHalfFov(fovDegrees) * 1.2f;
        }
    }
}
