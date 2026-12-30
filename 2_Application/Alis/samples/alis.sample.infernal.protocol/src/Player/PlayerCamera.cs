// --------------------------------------------------------------------------
//  File: PlayerCamera.cs
//  Alis: INFERNAL PROTOCOL - first-person camera basis, horizon, shake and recoil math
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>Stateless camera helpers used by projection, raycasting and rendering.</summary>
    public static class PlayerCamera
    {
        /// <summary>
        /// Forwards the yaw
        /// </summary>
        /// <param name="yaw">The yaw</param>
        /// <returns>The vec</returns>
        public static Vec2 Forward(float yaw) => new Vec2((float)Math.Cos(yaw), (float)Math.Sin(yaw));
        /// <summary>
        /// Rights the yaw
        /// </summary>
        /// <param name="yaw">The yaw</param>
        /// <returns>The vec</returns>
        public static Vec2 Right(float yaw) => new Vec2(-(float)Math.Sin(yaw), (float)Math.Cos(yaw));

        /// <summary>
        /// Horizons the y using the specified pitch
        /// </summary>
        /// <param name="pitch">The pitch</param>
        /// <param name="height">The height</param>
        /// <param name="projection">The projection</param>
        /// <returns>The float</returns>
        public static float HorizonY(float pitch, float height = GameConfig.DesignHeight, float projection = 0f)
        {
            if (projection <= 0f) projection = GameConfig.ProjectionDistance();
            return height * 0.5f + (float)Math.Tan(pitch) * projection * 0.62f;
        }

        /// <summary>
        /// Projections the distance using the specified fov degrees
        /// </summary>
        /// <param name="fovDegrees">The fov degrees</param>
        /// <param name="width">The width</param>
        /// <returns>The float</returns>
        public static float ProjectionDistance(float fovDegrees = GameConfig.FieldOfViewDegrees, float width = GameConfig.DesignWidth)
        {
            return GameConfig.ProjectionDistance(fovDegrees, width);
        }

        /// <summary>
        /// Screens the point to floor using the specified camera position
        /// </summary>
        /// <param name="cameraPosition">The camera position</param>
        /// <param name="yaw">The yaw</param>
        /// <param name="cameraZ">The camera</param>
        /// <param name="floorZ">The floor</param>
        /// <param name="screenX">The screen</param>
        /// <param name="screenY">The screen</param>
        /// <param name="horizonY">The horizon</param>
        /// <param name="projection">The projection</param>
        /// <param name="width">The width</param>
        /// <returns>The vec</returns>
        public static Vec2 ScreenPointToFloor(Vec2 cameraPosition, float yaw, float cameraZ, float floorZ, float screenX,
            float screenY, float horizonY, float projection, float width = GameConfig.DesignWidth)
        {
            float denom = screenY - horizonY;
            if (denom <= 0.001f) return cameraPosition;
            float depth = (cameraZ - floorZ) * projection / denom;
            float lateral = (screenX - width * 0.5f) / projection * depth;
            return cameraPosition + Forward(yaw) * depth + Right(yaw) * lateral;
        }

        /// <summary>Computes the projected size of a world unit at a given camera depth.</summary>
        public static float ScaleAtDepth(float depth, float projection = 0f)
        {
            if (projection <= 0f) projection = GameConfig.ProjectionDistance();
            return depth <= 0.05f ? 0f : projection / depth;
        }
    }
}
