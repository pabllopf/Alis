// --------------------------------------------------------------------------
//  File: Raycaster.cs
//  Alis: INFERNAL PROTOCOL - DDA column raycasting, fisheye correction and projection helpers
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The raycaster class
    /// </summary>
    public static class Raycaster
    {
        /// <summary>
        /// Columns the ray direction using the specified yaw
        /// </summary>
        /// <param name="yaw">The yaw</param>
        /// <param name="columnIndex">The column index</param>
        /// <param name="columnCount">The column count</param>
        /// <param name="fovDegrees">The fov degrees</param>
        /// <returns>The vec</returns>
        public static Vec2 ColumnRayDirection(float yaw, int columnIndex, int columnCount, float fovDegrees = GameConfig.FieldOfViewDegrees)
        {
            float cameraX = 2f * (columnIndex + 0.5f) / Math.Max(1, columnCount) - 1f;
            float tanHalf = (float)Math.Tan(fovDegrees * 0.5f * Math.PI / 180.0);
            Vec2 forward = PlayerCamera.Forward(yaw);
            Vec2 right = PlayerCamera.Right(yaw);
            return forward + right * (cameraX * tanHalf);
        }

        /// <summary>Casts a renderer column ray; returned distance is already perpendicular (fisheye corrected).</summary>
        public static RayTraceHit CastColumn(WorldMap map, Vec2 origin, float yaw, int columnIndex, int columnCount,
            float fovDegrees = GameConfig.FieldOfViewDegrees, float maxDistance = 64f)
        {
            if (map == null) return new RayTraceHit { Hit = false, Distance = maxDistance, Material = WallMaterial.None, DoorId = -1 };
            Vec2 dir = ColumnRayDirection(yaw, columnIndex, columnCount, fovDegrees);
            return map.TraceRay(origin, dir, maxDistance);
        }

        /// <summary>Casts a normalized ray at an explicit angle and applies standard cosine fisheye correction.</summary>
        public static RayTraceHit CastAngle(WorldMap map, Vec2 origin, float rayAngle, float viewYaw, float maxDistance, out float correctedDistance)
        {
            Vec2 dir = Vec2.FromAngle(rayAngle);
            RayTraceHit hit = map.TraceRay(origin, dir, maxDistance);
            correctedDistance = CorrectFisheye(hit.Distance, rayAngle, viewYaw);
            return hit;
        }

        /// <summary>
        /// Corrects the fisheye using the specified ray distance
        /// </summary>
        /// <param name="rayDistance">The ray distance</param>
        /// <param name="rayAngle">The ray angle</param>
        /// <param name="viewYaw">The view yaw</param>
        /// <returns>The float</returns>
        public static float CorrectFisheye(float rayDistance, float rayAngle, float viewYaw)
        {
            return rayDistance * (float)Math.Cos(rayAngle - viewYaw);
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
        /// Horizons the y using the specified player
        /// </summary>
        /// <param name="player">The player</param>
        /// <returns>The float</returns>
        public static float HorizonY(PlayerController player)
        {
            return PlayerCamera.HorizonY(player.EffectivePitch, GameConfig.DesignHeight, ProjectionDistance());
        }

        /// <summary>
        /// Projects the point using the specified player
        /// </summary>
        /// <param name="player">The player</param>
        /// <param name="worldPosition">The world position</param>
        /// <param name="worldZ">The world</param>
        /// <param name="depth">The depth</param>
        /// <param name="screenX">The screen</param>
        /// <param name="screenY">The screen</param>
        /// <param name="scale">The scale</param>
        /// <param name="columnCount">The column count</param>
        /// <returns>The bool</returns>
        public static bool ProjectPoint(PlayerController player, Vec2 worldPosition, float worldZ, out float depth,
            out float screenX, out float screenY, out float scale, int columnCount = GameConfig.RayColumnCount)
        {
            _ = columnCount;
            depth = 0f; screenX = 0f; screenY = 0f; scale = 0f;
            if (player == null) return false;
            Vec2 rel = worldPosition - player.Position;
            Vec2 forward = PlayerCamera.Forward(player.Yaw);
            Vec2 right = PlayerCamera.Right(player.Yaw);
            depth = Vec2.Dot(rel, forward);
            if (depth <= 0.08f) return false;
            float lateral = Vec2.Dot(rel, right);
            float projection = ProjectionDistance();
            screenX = GameConfig.DesignWidth * 0.5f + lateral / depth * projection;
            screenY = HorizonY(player) - (worldZ - player.EyeZ) * projection / depth;
            scale = projection / depth;
            return true;
        }

        /// <summary>
        /// Screens the floor point using the specified player
        /// </summary>
        /// <param name="player">The player</param>
        /// <param name="screenX">The screen</param>
        /// <param name="screenY">The screen</param>
        /// <param name="planeZ">The plane</param>
        /// <param name="horizonY">The horizon</param>
        /// <returns>The vec</returns>
        public static Vec2 ScreenFloorPoint(PlayerController player, float screenX, float screenY, float planeZ, float horizonY)
        {
            return PlayerCamera.ScreenPointToFloor(player.Position, player.Yaw, player.EyeZ, planeZ, screenX, screenY, horizonY, ProjectionDistance());
        }
    }
}
