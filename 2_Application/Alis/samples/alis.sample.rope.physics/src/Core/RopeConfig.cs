// --------------------------------------------------------------------------
//  File:RopeConfig.cs
//  Alis: ROPEBOUND - Physics Adventure - layout, physics and balance constants
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.RopePhysics
{
    /// <summary>Central configuration for the ROPEBOUND sample.</summary>
    public static class RopeConfig
    {
        /// <summary>Logical canvas width.</summary>
        public const float DesignWidth = 640f;

        /// <summary>Logical canvas height.</summary>
        public const float DesignHeight = 360f;

        /// <summary>Fixed physics timestep in seconds (120 Hz).</summary>
        public const float FixedDeltaTime = 1f / 120f;

        /// <summary>Maximum frame delta accepted by the accumulator.</summary>
        public const float MaxFrameDelta = 0.1f;

        /// <summary>Maximum fixed steps per rendered frame.</summary>
        public const int MaxSubSteps = 10;

        /// <summary>Default gravity acceleration in pixels per second squared (y down).</summary>
        public const float DefaultGravity = 980f;

        /// <summary>Minimum allowed solver iterations.</summary>
        public const int MinSolverIterations = 1;

        /// <summary>Maximum allowed solver iterations.</summary>
        public const int MaxSolverIterations = 16;

        /// <summary>Default constraint solver iterations.</summary>
        public const int DefaultSolverIterations = 6;

        /// <summary>Maximum particles allowed in a physics world.</summary>
        public const int MaxParticles = 4000;

        /// <summary>Maximum dynamic bodies allowed in a physics world.</summary>
        public const int MaxBodies = 256;

        /// <summary>Maximum constraints allowed in a solver.</summary>
        public const int MaxConstraints = 4096;

        /// <summary>Maximum speed of a particle/body in pixels per second.</summary>
        public const float MaxSpeed = 2400f;

        /// <summary>Minimum rope length in pixels.</summary>
        public const float MinRopeLength = 12f;

        /// <summary>Maximum rope length in pixels.</summary>
        public const float MaxRopeLength = 640f;

        /// <summary>Minimum segments per rope.</summary>
        public const int MinRopeSegments = 2;

        /// <summary>Maximum segments per rope.</summary>
        public const int MaxRopeSegments = 48;

        /// <summary>Default rope width in pixels.</summary>
        public const float DefaultRopeThickness = 3f;

        /// <summary>Default total rope mass.</summary>
        public const float DefaultRopeMass = 0.65f;

        /// <summary>Default rope stiffness in [0, 1].</summary>
        public const float DefaultRopeStiffness = 1f;

        /// <summary>Default rope elasticity in [0, 1).</summary>
        public const float DefaultRopeElasticity = 0f;

        /// <summary>Default rope damping factor.</summary>
        public const float DefaultRopeDamping = 0.35f;

        /// <summary>Default collision samples per rope segment.</summary>
        public const int DefaultCollisionPrecision = 1;

        /// <summary>Player body mass.</summary>
        public const float PlayerMass = 1.6f;

        /// <summary>Player collision width in pixels.</summary>
        public const float PlayerWidth = 12f;

        /// <summary>Player collision height in pixels.</summary>
        public const float PlayerHeight = 22f;

        /// <summary>Player walking speed in pixels per second.</summary>
        public const float WalkSpeed = 128f;

        /// <summary>Player running speed in pixels per second.</summary>
        public const float RunSpeed = 214f;

        /// <summary>Ground acceleration force factor in pixels per second squared.</summary>
        public const float GroundAcceleration = 1700f;

        /// <summary>Air acceleration factor.</summary>
        public const float AirAcceleration = 760f;

        /// <summary>Gravity multiplier applied to the player.</summary>
        public const float PlayerGravityScale = 1f;

        /// <summary>Jump impulse speed in pixels per second.</summary>
        public const float JumpSpeed = 340f;

        /// <summary>Coyote time after leaving a ledge in seconds.</summary>
        public const float CoyoteTime = 0.1f;

        /// <summary>Jump input buffer in seconds.</summary>
        public const float JumpBufferTime = 0.12f;

        /// <summary>Maximum rope grab distance from player center.</summary>
        public const float RopeGrabRange = 30f;

        /// <summary>Interaction range for anchors, pushable objects and UI prompts.</summary>
        public const float InteractRange = 36f;

        /// <summary>Rope climbing speed in pixels per second.</summary>
        public const float ClimbSpeed = 76f;

        /// <summary>Horizontal swing pumping acceleration.</summary>
        public const float SwingPumpAcceleration = 520f;

        /// <summary>Push impulse applied by interaction.</summary>
        public const float PushImpulse = 260f;

        /// <summary>Distance at which push interaction finds a body.</summary>
        public const float PushRange = 34f;

        /// <summary>Time the player stays in the Release animation.</summary>
        public const float ReleaseStateTime = 0.18f;

        /// <summary>Time the player stays in the Land animation.</summary>
        public const float LandStateTime = 0.14f;

        /// <summary>Player invulnerability after being hurt or respawning.</summary>
        public const float InvulnerableTime = 1.0f;

        /// <summary>Respawn delay after dying.</summary>
        public const float RespawnDelay = 0.75f;

        /// <summary>Player maximum health.</summary>
        public const int MaxHealth = 3;

        /// <summary>Maximum simultaneous floating texts.</summary>
        public const int MaxFloatingTexts = 32;

        /// <summary>Maximum live particle count for ALIS ParticleSystem.</summary>
        public const int ParticleCapacity = 1200;

        /// <summary>Maximum camera follow look-ahead distance.</summary>
        public const float CameraLookAhead = 46f;

        /// <summary>Camera follow smoothing rate.</summary>
        public const float CameraSmoothRate = 6.5f;

        /// <summary>Default camera zoom.</summary>
        public const float DefaultCameraZoom = 1f;

        /// <summary>Minimum camera zoom.</summary>
        public const float MinCameraZoom = 0.65f;

        /// <summary>Maximum camera zoom.</summary>
        public const float MaxCameraZoom = 1.5f;

        /// <summary>Physics Lab world width.</summary>
        public const float LabWidth = 640f;

        /// <summary>Physics Lab world height.</summary>
        public const float LabHeight = 360f;

        /// <summary>Physics Lab floor Y.</summary>
        public const float LabFloorY = 316f;

        /// <summary>Default number of campaign levels.</summary>
        public const int LevelCount = 8;

        /// <summary>Default save folder under local application data.</summary>
        public const string SaveFolderName = "Alis";

        /// <summary>Default progress save file name.</summary>
        public const string SaveFileName = "ropebound-progress.txt";

        /// <summary>Minimum allowed gravity magnitude for lab/UI sliders.</summary>
        public const float MinGravity = 0f;

        /// <summary>Maximum allowed gravity magnitude for lab/UI sliders.</summary>
        public const float MaxGravity = 2200f;

        /// <summary>Minimum allowed body mass.</summary>
        public const float MinMass = 0.05f;

        /// <summary>Maximum allowed body mass.</summary>
        public const float MaxMass = 60f;

        /// <summary>Minimum allowed rope stiffness/elasticity/damping parameter.</summary>
        public const float MinParameter = 0f;

        /// <summary>Maximum allowed stiffness/elasticity/damping parameter.</summary>
        public const float MaxParameter = 1f;

        /// <summary>Default Lab rope length.</summary>
        public const float LabDefaultRopeLength = 130f;

        /// <summary>Default Lab rope segments.</summary>
        public const int LabDefaultRopeSegments = 14;

        /// <summary>Default Lab body mass.</summary>
        public const float LabDefaultMass = 1.3f;
    }
}
