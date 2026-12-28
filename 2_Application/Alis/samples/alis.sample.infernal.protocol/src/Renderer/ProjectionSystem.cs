// --------------------------------------------------------------------------
//  File: ProjectionSystem.cs
//  Alis: INFERNAL PROTOCOL - billboard projection, scale by depth and visibility culling
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.InfernalProtocol
{
    public struct ProjectedBillboard
    {
        public bool Visible;
        public float Depth;
        public float Lateral;
        public float ScreenX;
        public float Top;
        public float Bottom;
        public float Width;
        public float Height;
        public float Scale;
        public float HorizontalFraction;
    }

    public static class ProjectionSystem
    {
        public static float TanHalfFov(float fovDegrees = GameConfig.FieldOfViewDegrees)
        {
            return (float)Math.Tan(fovDegrees * 0.5f * Math.PI / 180.0);
        }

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

        public static float ScaleForDepth(float depth, float fovDegrees = GameConfig.FieldOfViewDegrees)
        {
            return depth <= 0.07f ? 0f : GameConfig.ProjectionDistance(fovDegrees) / depth;
        }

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
