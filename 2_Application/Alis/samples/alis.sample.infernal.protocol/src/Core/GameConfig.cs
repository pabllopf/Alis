// --------------------------------------------------------------------------
//  File: GameConfig.cs
//  Alis: INFERNAL PROTOCOL - logical canvas, projection, movement, combat and capacity balance
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>Central constants and balance values for INFERNAL PROTOCOL.</summary>
    public static class GameConfig
    {
        public const float DesignWidth = 1280f;
        public const float DesignHeight = 720f;
        public const float FieldOfViewDegrees = 74f;
        public const int RayColumnWidth = 2;
        public const int RayColumnCount = 640;
        public const float EyeHeight = 1.55f;
        public const float PlayerHeight = 1.72f;
        public const float PlayerRadius = 0.27f;
        public const float Gravity = 16f;
        public const float JumpVelocity = 5.4f;
        public const float DoubleJumpVelocity = 5.0f;
        public const float MoveSpeed = 4.1f;
        public const float SprintSpeed = 6.1f;
        public const float DashSpeed = 18f;
        public const float DashDuration = 0.16f;
        public const float DashCooldown = 0.95f;
        public const float MaxPitch = 0.34f;
        public const float DefaultMouseSensitivity = 0.0022f;
        public const float DefaultFov = FieldOfViewDegrees;
        public const float FogDistance = 26f;
        public const float FogMinFactor = 0.10f;
        public const float MaxHealth = 100f;
        public const float MaxArmor = 100f;
        public const float MaxAmmo = 240f;
        public const float MaxFuel = 120f;
        public const float ArmorAbsorb = 0.62f;
        public const float GloryHeal = 32f;
        public const float ChainsawAmmoRestore = 22f;
        public const float ChainsawFuelPerExecution = 1f;
        public const float FlameFuelPerSecond = 13f;
        public const float BurningArmorReward = 8f;
        public const float GloryRange = 2.35f;
        public const float GloryStaggerHealthRatio = 0.36f;
        public const float GloryDuration = 0.55f;
        public const float ChainsawRange = 2.1f;
        public const float ChainsawKillTime = 0.55f;
        public const int MaxEnemies = 64;
        public const int MaxProjectiles = 256;
        public const int MaxParticleCapacity = 1400;
        public const int MaxWorldEffects = 96;
        public const int MaxNotifications = 6;
        public const int SaveHeaderVersion = 1;
        public const float InteractRange = 2.0f;
        public const float PickupRange = 1.05f;
        public const float FloorStepHeight = 0.15f;
        public const float DefaultRoomCeiling = 2.75f;
        public const float BossCeiling = 4.2f;
        public const float DeathDuration = 0.9f;
        public const float ResultsDelay = 1.1f;
        public const int LevelCount = 8;
        public const int WeaponCount = 8;

        /// <summary>Horizontal projection plane distance in pixels for a vertical field of view derived from horizontal FOV.</summary>
        public static float ProjectionDistance(float fovDegrees = FieldOfViewDegrees, float width = DesignWidth)
        {
            float half = fovDegrees * 0.5f * (float)System.Math.PI / 180f;
            return (width * 0.5f) / (float)System.Math.Tan(half);
        }

        public static float Clamp(float value, float min, float max)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return min;
            return value < min ? min : value > max ? max : value;
        }

        public static int ClampInt(int value, int min, int max) => value < min ? min : value > max ? max : value;
    }
}
