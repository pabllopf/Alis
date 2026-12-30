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
        /// <summary>
        /// The design width
        /// </summary>
        public const float DesignWidth = 1280f;
        /// <summary>
        /// The design height
        /// </summary>
        public const float DesignHeight = 720f;
        /// <summary>
        /// The field of view degrees
        /// </summary>
        public const float FieldOfViewDegrees = 74f;
        /// <summary>
        /// The ray column width
        /// </summary>
        public const int RayColumnWidth = 2;
        /// <summary>
        /// The ray column count
        /// </summary>
        public const int RayColumnCount = 640;
        /// <summary>
        /// The eye height
        /// </summary>
        public const float EyeHeight = 1.55f;
        /// <summary>
        /// The player height
        /// </summary>
        public const float PlayerHeight = 1.72f;
        /// <summary>
        /// The player radius
        /// </summary>
        public const float PlayerRadius = 0.27f;
        /// <summary>
        /// The gravity
        /// </summary>
        public const float Gravity = 16f;
        /// <summary>
        /// The jump velocity
        /// </summary>
        public const float JumpVelocity = 5.4f;
        /// <summary>
        /// The double jump velocity
        /// </summary>
        public const float DoubleJumpVelocity = 5.0f;
        /// <summary>
        /// The move speed
        /// </summary>
        public const float MoveSpeed = 4.1f;
        /// <summary>
        /// The sprint speed
        /// </summary>
        public const float SprintSpeed = 6.1f;
        /// <summary>
        /// The dash speed
        /// </summary>
        public const float DashSpeed = 18f;
        /// <summary>
        /// The dash duration
        /// </summary>
        public const float DashDuration = 0.16f;
        /// <summary>
        /// The dash cooldown
        /// </summary>
        public const float DashCooldown = 0.95f;
        /// <summary>
        /// The max pitch
        /// </summary>
        public const float MaxPitch = 0.34f;
        /// <summary>
        /// The default mouse sensitivity
        /// </summary>
        public const float DefaultMouseSensitivity = 0.0022f;
        /// <summary>
        /// The field of view degrees
        /// </summary>
        public const float DefaultFov = FieldOfViewDegrees;
        /// <summary>
        /// The fog distance
        /// </summary>
        public const float FogDistance = 26f;
        /// <summary>
        /// The fog min factor
        /// </summary>
        public const float FogMinFactor = 0.10f;
        /// <summary>
        /// The max health
        /// </summary>
        public const float MaxHealth = 100f;
        /// <summary>
        /// The max armor
        /// </summary>
        public const float MaxArmor = 100f;
        /// <summary>
        /// The max ammo
        /// </summary>
        public const float MaxAmmo = 240f;
        /// <summary>
        /// The max fuel
        /// </summary>
        public const float MaxFuel = 120f;
        /// <summary>
        /// The armor absorb
        /// </summary>
        public const float ArmorAbsorb = 0.62f;
        /// <summary>
        /// The glory heal
        /// </summary>
        public const float GloryHeal = 32f;
        /// <summary>
        /// The chainsaw ammo restore
        /// </summary>
        public const float ChainsawAmmoRestore = 22f;
        /// <summary>
        /// The chainsaw fuel per execution
        /// </summary>
        public const float ChainsawFuelPerExecution = 1f;
        /// <summary>
        /// The flame fuel per second
        /// </summary>
        public const float FlameFuelPerSecond = 13f;
        /// <summary>
        /// The burning armor reward
        /// </summary>
        public const float BurningArmorReward = 8f;
        /// <summary>
        /// The glory range
        /// </summary>
        public const float GloryRange = 2.35f;
        /// <summary>
        /// The glory stagger health ratio
        /// </summary>
        public const float GloryStaggerHealthRatio = 0.36f;
        /// <summary>
        /// The glory duration
        /// </summary>
        public const float GloryDuration = 0.55f;
        /// <summary>
        /// The chainsaw range
        /// </summary>
        public const float ChainsawRange = 2.1f;
        /// <summary>
        /// The chainsaw kill time
        /// </summary>
        public const float ChainsawKillTime = 0.55f;
        /// <summary>
        /// The max enemies
        /// </summary>
        public const int MaxEnemies = 64;
        /// <summary>
        /// The max projectiles
        /// </summary>
        public const int MaxProjectiles = 256;
        /// <summary>
        /// The max particle capacity
        /// </summary>
        public const int MaxParticleCapacity = 1400;
        /// <summary>
        /// The max world effects
        /// </summary>
        public const int MaxWorldEffects = 96;
        /// <summary>
        /// The max notifications
        /// </summary>
        public const int MaxNotifications = 6;
        /// <summary>
        /// The save header version
        /// </summary>
        public const int SaveHeaderVersion = 1;
        /// <summary>
        /// The interact range
        /// </summary>
        public const float InteractRange = 2.0f;
        /// <summary>
        /// The pickup range
        /// </summary>
        public const float PickupRange = 1.05f;
        /// <summary>
        /// The floor step height
        /// </summary>
        public const float FloorStepHeight = 0.15f;
        /// <summary>
        /// The default room ceiling
        /// </summary>
        public const float DefaultRoomCeiling = 2.75f;
        /// <summary>
        /// The boss ceiling
        /// </summary>
        public const float BossCeiling = 4.2f;
        /// <summary>
        /// The death duration
        /// </summary>
        public const float DeathDuration = 0.9f;
        /// <summary>
        /// The results delay
        /// </summary>
        public const float ResultsDelay = 1.1f;
        /// <summary>
        /// The level count
        /// </summary>
        public const int LevelCount = 8;
        /// <summary>
        /// The weapon count
        /// </summary>
        public const int WeaponCount = 8;

        /// <summary>Horizontal projection plane distance in pixels for a vertical field of view derived from horizontal FOV.</summary>
        public static float ProjectionDistance(float fovDegrees = FieldOfViewDegrees, float width = DesignWidth)
        {
            float half = fovDegrees * 0.5f * (float)System.Math.PI / 180f;
            return (width * 0.5f) / (float)System.Math.Tan(half);
        }

        /// <summary>
        /// Clamps the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <returns>The float</returns>
        public static float Clamp(float value, float min, float max)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return min;
            return value < min ? min : value > max ? max : value;
        }

        /// <summary>
        /// Clamps the int using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <returns>The int</returns>
        public static int ClampInt(int value, int min, int max) => value < min ? min : value > max ? max : value;
    }
}
