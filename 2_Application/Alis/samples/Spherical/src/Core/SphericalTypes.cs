// --------------------------------------------------------------------------
//  File:SphericalTypes.cs
//  Alis: SPHERICAL - core types, materials, sphere definitions, settings, events and results
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Spherical
{
    public static class SphericalConstants
    {
        public const int LevelsPerWorld = 10;
        public const int WorldCount = 5;
        public const int TotalCampaignLevels = 50;
        public const float FixedStep = 1f / 120f;
        public const int MaxSubSteps = 4;
        public const float MaxFrameDelta = 0.1f;
        public const float DefaultGravity = 1180f;
        public const float TileSize = 32f;
        public const int SaveVersion = 1;
        public const string SaveHeader = "SPHERICAL_SAVE_V1";
        public const string SaveEnd = "END";
    }

    public enum SphereType { Normal = 0, Heavy = 1, Bouncy = 2, Ice = 3, Magnetic = 4, Fire = 5, Energy = 6 }
    public enum MaterialType { Stone = 0, Metal = 1, Ice = 2, Rubber = 3, Wood = 4, Sand = 5, Crystal = 6, Magnetic = 7, Gel = 8, Adhesive = 9 }
    public enum BodyShape { Circle = 0, Box = 1 }
    public enum GravityZoneMode { Normal = 0, Low = 1, High = 2, Zero = 3, Inverted = 4, Right = 5, Left = 6, Custom = 7 }
    public enum GameMode { Campaign = 0, TimeAttack = 1, PerfectRun = 2, Challenge = 3, Sandbox = 4 }
    public enum SphericalScreen { MainMenu, Worlds, LevelSelect, Challenges, Sandbox, Editor, Settings, Controls, Credits, Game }
    public enum PlayState { Playing = 0, Paused = 1, Completed = 2, Failed = 3 }

    public enum MechanismKind
    {
        PressurePlate = 0, Lever = 1, ProximitySensor = 2, TimerSwitch = 3, Door = 4, MovingPlatform = 5,
        RotatingPlatform = 6, Seesaw = 7, RetractablePlatform = 8, DisappearingPlatform = 9, BreakablePlatform = 10,
        Spring = 11, Launcher = 12, Piston = 13, Fan = 14, Magnet = 15, Conveyor = 16, Pulley = 17, Gear = 18,
        HydraulicPlatform = 19, RopeAnchor = 20
    }

    public enum HazardKind
    {
        Spikes = 0, Laser = 1, Crusher = 2, Saw = 3, ElectricZone = 4, Fire = 5, DeepWater = 6,
        CrushZone = 7, FallingBlock = 8, UnstableGravity = 9
    }

    public enum PickupKind { EnergyOrb = 0, HiddenKey = 1, GoldenSphere = 2 }
    public enum DynamicObjectKind { Crate = 0, Barrel = 1, Boulder = 2, Weight = 3, MetalBox = 4, FrozenBlock = 5, SecondarySphere = 6 }
    public enum WorldTheme { GreenValley = 0, IndustrialComplex = 1, FrozenDomain = 2, MagneticLab = 3, GravityCore = 4 }
    public enum SphericalEventType { Jump, Land, Bounce, Hit, Switch, Door, Platform, Pickup, Hazard, Victory, Defeat, Mechanism, Break, Spring }

    public sealed class MaterialDef
    {
        public MaterialType Type;
        public string Name = string.Empty;
        public float Friction = 0.6f;
        public float Restitution = 0.15f;
        public float Density = 1f;
        public float RollingResistance = 0.02f;
        public bool Breakable;
        public bool Magnetic;
        public bool Adhesive;
        public string RollSound = "Audio/roll_stone.wav";
        public string TileSprite = "Tiles/stone.bmp";
        public int ColorRgb = 0x6C7076;
    }

    public static class MaterialCatalog
    {
        private static readonly MaterialDef[] Defs =
        {
            new MaterialDef { Type = MaterialType.Stone, Name = "Stone", Friction = 0.66f, Restitution = 0.10f, RollingResistance = 0.025f, TileSprite = "Tiles/stone.bmp", RollSound = "Audio/roll_stone.wav", ColorRgb = 0x6C7076 },
            new MaterialDef { Type = MaterialType.Metal, Name = "Metal", Friction = 0.45f, Restitution = 0.20f, RollingResistance = 0.020f, Magnetic = true, TileSprite = "Tiles/metal.bmp", RollSound = "Audio/roll_metal.wav", ColorRgb = 0x687686 },
            new MaterialDef { Type = MaterialType.Ice, Name = "Ice", Friction = 0.035f, Restitution = 0.05f, RollingResistance = 0.009f, TileSprite = "Tiles/ice.bmp", RollSound = "Audio/roll_ice.wav", ColorRgb = 0x98D6EC },
            new MaterialDef { Type = MaterialType.Rubber, Name = "Rubber", Friction = 0.82f, Restitution = 0.86f, RollingResistance = 0.020f, TileSprite = "Tiles/rubber.bmp", RollSound = "Audio/roll_soft.wav", ColorRgb = 0xC44A5C },
            new MaterialDef { Type = MaterialType.Wood, Name = "Wood", Friction = 0.55f, Restitution = 0.18f, RollingResistance = 0.028f, TileSprite = "Tiles/wood.bmp", RollSound = "Audio/roll_wood.wav", ColorRgb = 0x92683E },
            new MaterialDef { Type = MaterialType.Sand, Name = "Sand", Friction = 0.94f, Restitution = 0.02f, RollingResistance = 0.085f, TileSprite = "Tiles/sand.bmp", RollSound = "Audio/roll_stone.wav", ColorRgb = 0xC6AC70 },
            new MaterialDef { Type = MaterialType.Crystal, Name = "Crystal", Friction = 0.35f, Restitution = 0.38f, RollingResistance = 0.015f, Breakable = true, TileSprite = "Tiles/crystal.bmp", RollSound = "Audio/roll_metal.wav", ColorRgb = 0xB084E0 },
            new MaterialDef { Type = MaterialType.Magnetic, Name = "Magnetic", Friction = 0.50f, Restitution = 0.24f, RollingResistance = 0.020f, Magnetic = true, TileSprite = "Tiles/magnetic.bmp", RollSound = "Audio/roll_metal.wav", ColorRgb = 0x8868CA },
            new MaterialDef { Type = MaterialType.Gel, Name = "Gel", Friction = 0.72f, Restitution = 0.48f, RollingResistance = 0.045f, TileSprite = "Tiles/gel.bmp", RollSound = "Audio/roll_soft.wav", ColorRgb = 0x58CEA4 },
            new MaterialDef { Type = MaterialType.Adhesive, Name = "Adhesive", Friction = 0.96f, Restitution = 0.02f, RollingResistance = 0.065f, Adhesive = true, TileSprite = "Tiles/adhesive.bmp", RollSound = "Audio/roll_soft.wav", ColorRgb = 0xBA8048 }
        };

        public static MaterialDef Get(MaterialType type)
        {
            int idx = (int)type;
            return idx >= 0 && idx < Defs.Length ? Defs[idx] : Defs[0];
        }
    }

    public sealed class SphereDef
    {
        public SphereType Type;
        public string Name = string.Empty;
        public string Description = string.Empty;
        public string Sprite = "Spheres/ball_normal.bmp";
        public float Radius = 18f;
        public float Mass = 1f;
        public float Acceleration = 920f;
        public float MaxSpeed = 310f;
        public float JumpImpulse = 400f;
        public float AirControl = 0.62f;
        public float FrictionScale = 1f;
        public float Restitution = 0.15f;
        public float GravityScale = 1f;
        public bool MagneticAbility;
        public bool MeltsIce;
        public bool ConductsEnergy;
        public bool HeavyPlate;
        public int ColorRgb = 0x76BEF6;
        public string RollSound = "Audio/roll_stone.wav";
    }

    public static class SphereCatalog
    {
        public static readonly SphereType[] AllTypes =
        {
            SphereType.Normal, SphereType.Heavy, SphereType.Bouncy, SphereType.Ice, SphereType.Magnetic, SphereType.Fire, SphereType.Energy
        };

        private static readonly SphereDef[] Defs =
        {
            new SphereDef { Type = SphereType.Normal, Name = "Normal Ball", Description = "Balanced weight, bounce, friction and control. The reliable all-rounder.", Sprite = "Spheres/ball_normal.bmp", Radius = 18f, Mass = 1.0f, Acceleration = 920f, MaxSpeed = 310f, JumpImpulse = 405f, AirControl = 0.62f, FrictionScale = 1.0f, Restitution = 0.18f, GravityScale = 1.0f, ColorRgb = 0x76BEF6, RollSound = "Audio/roll_stone.wav" },
            new SphereDef { Type = SphereType.Heavy, Name = "Heavy Ball", Description = "Massive and hard to accelerate. Holds pressure plates, pushes weights and crushes crystal.", Sprite = "Spheres/ball_heavy.bmp", Radius = 23f, Mass = 4.2f, Acceleration = 560f, MaxSpeed = 238f, JumpImpulse = 315f, AirControl = 0.42f, FrictionScale = 1.35f, Restitution = 0.05f, GravityScale = 1.15f, HeavyPlate = true, ColorRgb = 0x808894, RollSound = "Audio/roll_stone.wav" },
            new SphereDef { Type = SphereType.Bouncy, Name = "Bouncy Ball", Description = "Elastic rubber shell. High rebounds reach high ledges and trigger impact sensors.", Sprite = "Spheres/ball_bouncy.bmp", Radius = 17f, Mass = 0.8f, Acceleration = 880f, MaxSpeed = 300f, JumpImpulse = 380f, AirControl = 0.72f, FrictionScale = 0.9f, Restitution = 0.92f, GravityScale = 0.95f, ColorRgb = 0xFF96C6, RollSound = "Audio/roll_soft.wav" },
            new SphereDef { Type = SphereType.Ice, Name = "Ice Ball", Description = "Frozen core with almost no friction. Glides across ice and is difficult to stop.", Sprite = "Spheres/ball_ice.bmp", Radius = 18f, Mass = 1.0f, Acceleration = 880f, MaxSpeed = 330f, JumpImpulse = 395f, AirControl = 0.55f, FrictionScale = 0.12f, Restitution = 0.08f, GravityScale = 1.0f, ColorRgb = 0xA8E6FA, RollSound = "Audio/roll_ice.wav" },
            new SphereDef { Type = SphereType.Magnetic, Name = "Magnetic Ball", Description = "Attracts and repels metal objects and clings to magnetic surfaces. Hold Interact to switch polarity.", Sprite = "Spheres/ball_magnetic.bmp", Radius = 18f, Mass = 1.2f, Acceleration = 880f, MaxSpeed = 300f, JumpImpulse = 390f, AirControl = 0.60f, FrictionScale = 1.0f, Restitution = 0.20f, GravityScale = 1.0f, MagneticAbility = true, ColorRgb = 0xAA7EF4, RollSound = "Audio/roll_metal.wav" },
            new SphereDef { Type = SphereType.Fire, Name = "Fire Ball", Description = "White-hot core. Melts ice obstacles, ignites wooden barriers and triggers thermal switches; immune to fire.", Sprite = "Spheres/ball_fire.bmp", Radius = 18f, Mass = 1.1f, Acceleration = 880f, MaxSpeed = 305f, JumpImpulse = 385f, AirControl = 0.60f, FrictionScale = 1.0f, Restitution = 0.15f, GravityScale = 1.0f, MeltsIce = true, ColorRgb = 0xFFB048, RollSound = "Audio/roll_stone.wav" },
            new SphereDef { Type = SphereType.Energy, Name = "Energy Ball", Description = "Conductive plasma shell. Energizes receivers and circuits and phases through energy barriers while charged.", Sprite = "Spheres/ball_energy.bmp", Radius = 17f, Mass = 0.9f, Acceleration = 940f, MaxSpeed = 320f, JumpImpulse = 405f, AirControl = 0.66f, FrictionScale = 0.95f, Restitution = 0.25f, GravityScale = 0.95f, ConductsEnergy = true, ColorRgb = 0x74F8CA, RollSound = "Audio/roll_metal.wav" }
        };

        public static SphereDef Get(SphereType type)
        {
            int idx = (int)type;
            return idx >= 0 && idx < Defs.Length ? Defs[idx] : Defs[0];
        }
    }

    public sealed class ControlSettings
    {
        public float AccelerationScale = 1f;
        public float MaxSpeedScale = 1f;
        public float JumpScale = 1f;
        public float AirControlScale = 1f;
        public float Sensitivity = 1f;
        public float CameraSmoothing = 7f;
        public bool ScreenShake = true;
        public bool GridSnap = true;
        public int GridSize = 32;
    }

    public sealed class SphericalSettings
    {
        public int MusicVolume = 55;
        public int SfxVolume = 72;
        public bool MusicEnabled = true;
        public bool SfxEnabled = true;
        public bool ShowHud = true;
        public bool ShowParticles = true;
        public ControlSettings Controls = new ControlSettings();

        public void Sanitize()
        {
            MusicVolume = Math.Max(0, Math.Min(100, MusicVolume));
            SfxVolume = Math.Max(0, Math.Min(100, SfxVolume));
            if (Controls == null) Controls = new ControlSettings();
            Controls.AccelerationScale = Clamp(Controls.AccelerationScale, 0.4f, 2.0f);
            Controls.MaxSpeedScale = Clamp(Controls.MaxSpeedScale, 0.5f, 1.8f);
            Controls.JumpScale = Clamp(Controls.JumpScale, 0.5f, 1.8f);
            Controls.AirControlScale = Clamp(Controls.AirControlScale, 0.2f, 1.8f);
            Controls.Sensitivity = Clamp(Controls.Sensitivity, 0.5f, 2.0f);
            Controls.CameraSmoothing = Clamp(Controls.CameraSmoothing, 2f, 18f);
            Controls.GridSize = Math.Max(8, Math.Min(128, Controls.GridSize));
        }

        private static float Clamp(float v, float a, float b) => Math.Max(a, Math.Min(b, v));
    }

    public struct SphericalInput
    {
        public float MoveX;
        public bool JumpHeld;
        public bool JumpPressed;
        public bool InteractHeld;
        public bool InteractPressed;
        public bool RestartPressed;
        public bool BrakeHeld;
    }

    public sealed class SphericalEvent
    {
        public SphericalEventType Type;
        public float X, Y;
        public float Value;
        public string Text = string.Empty;
    }

    public sealed class SphericalRunResult
    {
        public int LevelIndex;
        public string LevelName = string.Empty;
        public WorldTheme Theme;
        public GameMode Mode;
        public float TimeSeconds;
        public int Restarts;
        public int Failures;
        public int Deaths;
        public int Orbs;
        public int TotalOrbs;
        public int TotalKeys;
        public int TotalGolden;
        public int Keys;
        public int GoldenSpheres;
        public int SecretsFound;
        public int TotalSecrets;
        public int Stars;
        public bool Completed;
        public bool NewBestTime;
        public int Score;
        public string ChallengeId = string.Empty;
    }

    public static class SphericalMath
    {
        public static float Clamp(float v, float a, float b) => Math.Max(a, Math.Min(b, v));
        public static float Clamp01(float v) => Math.Max(0f, Math.Min(1f, v));
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float MoveTowards(float current, float target, float maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta) return target;
            return current + Math.Sign(target - current) * maxDelta;
        }
        public static float SmoothStep(float t) { t = Clamp01(t); return t * t * (3f - 2f * t); }
    }
}
