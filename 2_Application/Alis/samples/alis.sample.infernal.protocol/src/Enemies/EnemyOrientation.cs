// --------------------------------------------------------------------------
//  File: EnemyOrientation.cs
//  Alis: INFERNAL PROTOCOL - eight-way billboard orientation selection
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>Maps the relative angle between an enemy facing and the viewer into eight sprite orientations.</summary>
    public static class EnemyOrientationSystem
    {
        /// <summary>
        /// Relatives the degrees using the specified enemy facing yaw
        /// </summary>
        /// <param name="enemyFacingYaw">The enemy facing yaw</param>
        /// <param name="enemyPosition">The enemy position</param>
        /// <param name="viewerPosition">The viewer position</param>
        /// <returns>The float</returns>
        public static float RelativeDegrees(float enemyFacingYaw, Vec2 enemyPosition, Vec2 viewerPosition)
        {
            Vec2 toViewer = viewerPosition - enemyPosition;
            float viewerYaw = (float)Math.Atan2(toViewer.Y, toViewer.X);
            float rel = viewerYaw - enemyFacingYaw;
            while (rel > Math.PI) rel -= (float)Math.PI * 2f;
            while (rel < -Math.PI) rel += (float)Math.PI * 2f;
            return rel * 180f / (float)Math.PI;
        }

        /// <summary>
        /// Computes the enemy facing yaw
        /// </summary>
        /// <param name="enemyFacingYaw">The enemy facing yaw</param>
        /// <param name="enemyPosition">The enemy position</param>
        /// <param name="viewerPosition">The viewer position</param>
        /// <returns>The enemy orientation</returns>
        public static EnemyOrientation Compute(float enemyFacingYaw, Vec2 enemyPosition, Vec2 viewerPosition)
        {
            float degrees = RelativeDegrees(enemyFacingYaw, enemyPosition, viewerPosition);
            if (degrees >= -22.5f && degrees < 22.5f) return EnemyOrientation.Front;
            if (degrees >= -67.5f && degrees < -22.5f) return EnemyOrientation.FrontLeft;
            if (degrees >= 22.5f && degrees < 67.5f) return EnemyOrientation.FrontRight;
            if (degrees >= -112.5f && degrees < -67.5f) return EnemyOrientation.SideLeft;
            if (degrees >= 67.5f && degrees < 112.5f) return EnemyOrientation.SideRight;
            if (degrees >= -157.5f && degrees < -112.5f) return EnemyOrientation.BackLeft;
            if (degrees >= 112.5f && degrees < 157.5f) return EnemyOrientation.BackRight;
            return EnemyOrientation.Back;
        }

        /// <summary>
        /// Columns the orientation
        /// </summary>
        /// <param name="orientation">The orientation</param>
        /// <returns>The int</returns>
        public static int Column(EnemyOrientation orientation) => (int)orientation;

        /// <summary>
        /// Yaws the for orientation using the specified orientation
        /// </summary>
        /// <param name="orientation">The orientation</param>
        /// <param name="enemyFacingYaw">The enemy facing yaw</param>
        /// <returns>The float</returns>
        public static float YawForOrientation(EnemyOrientation orientation, float enemyFacingYaw)
        {
            switch (orientation)
            {
                case EnemyOrientation.Front: return enemyFacingYaw;
                case EnemyOrientation.FrontLeft: return enemyFacingYaw - 45f * (float)Math.PI / 180f;
                case EnemyOrientation.FrontRight: return enemyFacingYaw + 45f * (float)Math.PI / 180f;
                case EnemyOrientation.SideLeft: return enemyFacingYaw - 90f * (float)Math.PI / 180f;
                case EnemyOrientation.SideRight: return enemyFacingYaw + 90f * (float)Math.PI / 180f;
                case EnemyOrientation.BackLeft: return enemyFacingYaw - 135f * (float)Math.PI / 180f;
                case EnemyOrientation.BackRight: return enemyFacingYaw + 135f * (float)Math.PI / 180f;
                default: return enemyFacingYaw + (float)Math.PI;
            }
        }
    }
}
