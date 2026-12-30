// --------------------------------------------------------------------------
//  File:SphericalTypes.cs
//  Alis: SPHERICAL - core types, materials, sphere definitions, settings, events and results
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Spherical
{
    /// <summary>
    /// The spherical constants class
    /// </summary>
    public static class SphericalConstants
    {
        /// <summary>
        /// The levels per world
        /// </summary>
        public const int LevelsPerWorld = 10;
        /// <summary>
        /// The world count
        /// </summary>
        public const int WorldCount = 5;
        /// <summary>
        /// The total campaign levels
        /// </summary>
        public const int TotalCampaignLevels = 50;
        /// <summary>
        /// The fixed step
        /// </summary>
        public const float FixedStep = 1f / 120f;
        /// <summary>
        /// The max sub steps
        /// </summary>
        public const int MaxSubSteps = 4;
        /// <summary>
        /// The max frame delta
        /// </summary>
        public const float MaxFrameDelta = 0.1f;
        /// <summary>
        /// The default gravity
        /// </summary>
        public const float DefaultGravity = 1180f;
        /// <summary>
        /// The tile size
        /// </summary>
        public const float TileSize = 32f;
        /// <summary>
        /// The save version
        /// </summary>
        public const int SaveVersion = 1;
        /// <summary>
        /// The save header
        /// </summary>
        public const string SaveHeader = "SPHERICAL_SAVE_V1";
        /// <summary>
        /// The save end
        /// </summary>
        public const string SaveEnd = "END";
    }

    /// <summary>
    /// The sphere type enum
    /// </summary>
    public enum SphereType { /// <summary>
/// The normal sphere type
/// </summary>
Normal = 0, /// <summary>
/// The heavy sphere type
/// </summary>
Heavy = 1, /// <summary>
/// The bouncy sphere type
/// </summary>
Bouncy = 2, /// <summary>
/// The ice sphere type
/// </summary>
Ice = 3, /// <summary>
/// The magnetic sphere type
/// </summary>
Magnetic = 4, /// <summary>
/// The fire sphere type
/// </summary>
Fire = 5, /// <summary>
/// The energy sphere type
/// </summary>
Energy = 6 }
    /// <summary>
    /// The material type enum
    /// </summary>
    public enum MaterialType { /// <summary>
/// The stone material type
/// </summary>
Stone = 0, /// <summary>
/// The metal material type
/// </summary>
Metal = 1, /// <summary>
/// The ice material type
/// </summary>
Ice = 2, /// <summary>
/// The rubber material type
/// </summary>
Rubber = 3, /// <summary>
/// The wood material type
/// </summary>
Wood = 4, /// <summary>
/// The sand material type
/// </summary>
Sand = 5, /// <summary>
/// The crystal material type
/// </summary>
Crystal = 6, /// <summary>
/// The magnetic material type
/// </summary>
Magnetic = 7, /// <summary>
/// The gel material type
/// </summary>
Gel = 8, /// <summary>
/// The adhesive material type
/// </summary>
Adhesive = 9 }
    /// <summary>
    /// The body shape enum
    /// </summary>
    public enum BodyShape { /// <summary>
/// The circle body shape
/// </summary>
Circle = 0, /// <summary>
/// The box body shape
/// </summary>
Box = 1 }
    /// <summary>
    /// The gravity zone mode enum
    /// </summary>
    public enum GravityZoneMode { /// <summary>
/// The normal gravity zone mode
/// </summary>
Normal = 0, /// <summary>
/// The low gravity zone mode
/// </summary>
Low = 1, /// <summary>
/// The high gravity zone mode
/// </summary>
High = 2, /// <summary>
/// The zero gravity zone mode
/// </summary>
Zero = 3, /// <summary>
/// The inverted gravity zone mode
/// </summary>
Inverted = 4, /// <summary>
/// The right gravity zone mode
/// </summary>
Right = 5, /// <summary>
/// The left gravity zone mode
/// </summary>
Left = 6, /// <summary>
/// The custom gravity zone mode
/// </summary>
Custom = 7 }
    /// <summary>
    /// The game mode enum
    /// </summary>
    public enum GameMode { /// <summary>
/// The campaign game mode
/// </summary>
Campaign = 0, /// <summary>
/// The time attack game mode
/// </summary>
TimeAttack = 1, /// <summary>
/// The perfect run game mode
/// </summary>
PerfectRun = 2, /// <summary>
/// The challenge game mode
/// </summary>
Challenge = 3, /// <summary>
/// The sandbox game mode
/// </summary>
Sandbox = 4 }
    /// <summary>
    /// The spherical screen enum
    /// </summary>
    public enum SphericalScreen { /// <summary>
/// The main menu spherical screen
/// </summary>
MainMenu, /// <summary>
/// The worlds spherical screen
/// </summary>
Worlds, /// <summary>
/// The level select spherical screen
/// </summary>
LevelSelect, /// <summary>
/// The challenges spherical screen
/// </summary>
Challenges, /// <summary>
/// The sandbox spherical screen
/// </summary>
Sandbox, /// <summary>
/// The editor spherical screen
/// </summary>
Editor, /// <summary>
/// The settings spherical screen
/// </summary>
Settings, /// <summary>
/// The controls spherical screen
/// </summary>
Controls, /// <summary>
/// The credits spherical screen
/// </summary>
Credits, /// <summary>
/// The game spherical screen
/// </summary>
Game }
    /// <summary>
    /// The play state enum
    /// </summary>
    public enum PlayState { /// <summary>
/// The playing play state
/// </summary>
Playing = 0, /// <summary>
/// The paused play state
/// </summary>
Paused = 1, /// <summary>
/// The completed play state
/// </summary>
Completed = 2, /// <summary>
/// The failed play state
/// </summary>
Failed = 3 }

    /// <summary>
    /// The mechanism kind enum
    /// </summary>
    public enum MechanismKind
    {
        /// <summary>
        /// The pressure plate mechanism kind
        /// </summary>
        PressurePlate = 0, /// <summary>
/// The lever mechanism kind
/// </summary>
Lever = 1, /// <summary>
/// The proximity sensor mechanism kind
/// </summary>
ProximitySensor = 2, /// <summary>
/// The timer switch mechanism kind
/// </summary>
TimerSwitch = 3, /// <summary>
/// The door mechanism kind
/// </summary>
Door = 4, /// <summary>
/// The moving platform mechanism kind
/// </summary>
MovingPlatform = 5,
        /// <summary>
        /// The rotating platform mechanism kind
        /// </summary>
        RotatingPlatform = 6, /// <summary>
/// The seesaw mechanism kind
/// </summary>
Seesaw = 7, /// <summary>
/// The retractable platform mechanism kind
/// </summary>
RetractablePlatform = 8, /// <summary>
/// The disappearing platform mechanism kind
/// </summary>
DisappearingPlatform = 9, /// <summary>
/// The breakable platform mechanism kind
/// </summary>
BreakablePlatform = 10,
        /// <summary>
        /// The spring mechanism kind
        /// </summary>
        Spring = 11, /// <summary>
/// The launcher mechanism kind
/// </summary>
Launcher = 12, /// <summary>
/// The piston mechanism kind
/// </summary>
Piston = 13, /// <summary>
/// The fan mechanism kind
/// </summary>
Fan = 14, /// <summary>
/// The magnet mechanism kind
/// </summary>
Magnet = 15, /// <summary>
/// The conveyor mechanism kind
/// </summary>
Conveyor = 16, /// <summary>
/// The pulley mechanism kind
/// </summary>
Pulley = 17, /// <summary>
/// The gear mechanism kind
/// </summary>
Gear = 18,
        /// <summary>
        /// The hydraulic platform mechanism kind
        /// </summary>
        HydraulicPlatform = 19, /// <summary>
/// The rope anchor mechanism kind
/// </summary>
RopeAnchor = 20
    }

    /// <summary>
    /// The hazard kind enum
    /// </summary>
    public enum HazardKind
    {
        /// <summary>
        /// The spikes hazard kind
        /// </summary>
        Spikes = 0, /// <summary>
/// The laser hazard kind
/// </summary>
Laser = 1, /// <summary>
/// The crusher hazard kind
/// </summary>
Crusher = 2, /// <summary>
/// The saw hazard kind
/// </summary>
Saw = 3, /// <summary>
/// The electric zone hazard kind
/// </summary>
ElectricZone = 4, /// <summary>
/// The fire hazard kind
/// </summary>
Fire = 5, /// <summary>
/// The deep water hazard kind
/// </summary>
DeepWater = 6,
        /// <summary>
        /// The crush zone hazard kind
        /// </summary>
        CrushZone = 7, /// <summary>
/// The falling block hazard kind
/// </summary>
FallingBlock = 8, /// <summary>
/// The unstable gravity hazard kind
/// </summary>
UnstableGravity = 9
    }

    /// <summary>
    /// The pickup kind enum
    /// </summary>
    public enum PickupKind { /// <summary>
/// The energy orb pickup kind
/// </summary>
EnergyOrb = 0, /// <summary>
/// The hidden key pickup kind
/// </summary>
HiddenKey = 1, /// <summary>
/// The golden sphere pickup kind
/// </summary>
GoldenSphere = 2 }
    /// <summary>
    /// The dynamic object kind enum
    /// </summary>
    public enum DynamicObjectKind { /// <summary>
/// The crate dynamic object kind
/// </summary>
Crate = 0, /// <summary>
/// The barrel dynamic object kind
/// </summary>
Barrel = 1, /// <summary>
/// The boulder dynamic object kind
/// </summary>
Boulder = 2, /// <summary>
/// The weight dynamic object kind
/// </summary>
Weight = 3, /// <summary>
/// The metal box dynamic object kind
/// </summary>
MetalBox = 4, /// <summary>
/// The frozen block dynamic object kind
/// </summary>
FrozenBlock = 5, /// <summary>
/// The secondary sphere dynamic object kind
/// </summary>
SecondarySphere = 6 }
    /// <summary>
    /// The world theme enum
    /// </summary>
    public enum WorldTheme { /// <summary>
/// The green valley world theme
/// </summary>
GreenValley = 0, /// <summary>
/// The industrial complex world theme
/// </summary>
IndustrialComplex = 1, /// <summary>
/// The frozen domain world theme
/// </summary>
FrozenDomain = 2, /// <summary>
/// The magnetic lab world theme
/// </summary>
MagneticLab = 3, /// <summary>
/// The gravity core world theme
/// </summary>
GravityCore = 4 }
    /// <summary>
    /// The spherical event type enum
    /// </summary>
    public enum SphericalEventType { /// <summary>
/// The jump spherical event type
/// </summary>
Jump, /// <summary>
/// The land spherical event type
/// </summary>
Land, /// <summary>
/// The bounce spherical event type
/// </summary>
Bounce, /// <summary>
/// The hit spherical event type
/// </summary>
Hit, /// <summary>
/// The switch spherical event type
/// </summary>
Switch, /// <summary>
/// The door spherical event type
/// </summary>
Door, /// <summary>
/// The platform spherical event type
/// </summary>
Platform, /// <summary>
/// The pickup spherical event type
/// </summary>
Pickup, /// <summary>
/// The hazard spherical event type
/// </summary>
Hazard, /// <summary>
/// The victory spherical event type
/// </summary>
Victory, /// <summary>
/// The defeat spherical event type
/// </summary>
Defeat, /// <summary>
/// The mechanism spherical event type
/// </summary>
Mechanism, /// <summary>
/// The break spherical event type
/// </summary>
Break, /// <summary>
/// The spring spherical event type
/// </summary>
Spring }

    /// <summary>
    /// The material def class
    /// </summary>
    public sealed class MaterialDef
    {
        /// <summary>
        /// The type
        /// </summary>
        public MaterialType Type;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The friction
        /// </summary>
        public float Friction = 0.6f;
        /// <summary>
        /// The restitution
        /// </summary>
        public float Restitution = 0.15f;
        /// <summary>
        /// The density
        /// </summary>
        public float Density = 1f;
        /// <summary>
        /// The rolling resistance
        /// </summary>
        public float RollingResistance = 0.02f;
        /// <summary>
        /// The breakable
        /// </summary>
        public bool Breakable;
        /// <summary>
        /// The magnetic
        /// </summary>
        public bool Magnetic;
        /// <summary>
        /// The adhesive
        /// </summary>
        public bool Adhesive;
        /// <summary>
        /// The roll sound
        /// </summary>
        public string RollSound = "Audio/roll_stone.wav";
        /// <summary>
        /// The tile sprite
        /// </summary>
        public string TileSprite = "Tiles/stone.bmp";
        /// <summary>
        /// The color rgb
        /// </summary>
        public int ColorRgb = 0x6C7076;
    }

    /// <summary>
    /// The material catalog class
    /// </summary>
    public static class MaterialCatalog
    {
        /// <summary>
        /// The color rgb
        /// </summary>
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

        /// <summary>
        /// Gets the type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The material def</returns>
        public static MaterialDef Get(MaterialType type)
        {
            int idx = (int)type;
            return idx >= 0 && idx < Defs.Length ? Defs[idx] : Defs[0];
        }
    }

    /// <summary>
    /// The sphere def class
    /// </summary>
    public sealed class SphereDef
    {
        /// <summary>
        /// The type
        /// </summary>
        public SphereType Type;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The sprite
        /// </summary>
        public string Sprite = "Spheres/ball_normal.bmp";
        /// <summary>
        /// The radius
        /// </summary>
        public float Radius = 18f;
        /// <summary>
        /// The mass
        /// </summary>
        public float Mass = 1f;
        /// <summary>
        /// The acceleration
        /// </summary>
        public float Acceleration = 920f;
        /// <summary>
        /// The max speed
        /// </summary>
        public float MaxSpeed = 310f;
        /// <summary>
        /// The jump impulse
        /// </summary>
        public float JumpImpulse = 400f;
        /// <summary>
        /// The air control
        /// </summary>
        public float AirControl = 0.62f;
        /// <summary>
        /// The friction scale
        /// </summary>
        public float FrictionScale = 1f;
        /// <summary>
        /// The restitution
        /// </summary>
        public float Restitution = 0.15f;
        /// <summary>
        /// The gravity scale
        /// </summary>
        public float GravityScale = 1f;
        /// <summary>
        /// The magnetic ability
        /// </summary>
        public bool MagneticAbility;
        /// <summary>
        /// The melts ice
        /// </summary>
        public bool MeltsIce;
        /// <summary>
        /// The conducts energy
        /// </summary>
        public bool ConductsEnergy;
        /// <summary>
        /// The heavy plate
        /// </summary>
        public bool HeavyPlate;
        /// <summary>
        /// The color rgb
        /// </summary>
        public int ColorRgb = 0x76BEF6;
        /// <summary>
        /// The roll sound
        /// </summary>
        public string RollSound = "Audio/roll_stone.wav";
    }

    /// <summary>
    /// The sphere catalog class
    /// </summary>
    public static class SphereCatalog
    {
        /// <summary>
        /// The energy
        /// </summary>
        public static readonly SphereType[] AllTypes =
        {
            SphereType.Normal, SphereType.Heavy, SphereType.Bouncy, SphereType.Ice, SphereType.Magnetic, SphereType.Fire, SphereType.Energy
        };

        /// <summary>
        /// The roll sound
        /// </summary>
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

        /// <summary>
        /// Gets the type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The sphere def</returns>
        public static SphereDef Get(SphereType type)
        {
            int idx = (int)type;
            return idx >= 0 && idx < Defs.Length ? Defs[idx] : Defs[0];
        }
    }

    /// <summary>
    /// The control settings class
    /// </summary>
    public sealed class ControlSettings
    {
        /// <summary>
        /// The acceleration scale
        /// </summary>
        public float AccelerationScale = 1f;
        /// <summary>
        /// The max speed scale
        /// </summary>
        public float MaxSpeedScale = 1f;
        /// <summary>
        /// The jump scale
        /// </summary>
        public float JumpScale = 1f;
        /// <summary>
        /// The air control scale
        /// </summary>
        public float AirControlScale = 1f;
        /// <summary>
        /// The sensitivity
        /// </summary>
        public float Sensitivity = 1f;
        /// <summary>
        /// The camera smoothing
        /// </summary>
        public float CameraSmoothing = 7f;
        /// <summary>
        /// The screen shake
        /// </summary>
        public bool ScreenShake = true;
        /// <summary>
        /// The grid snap
        /// </summary>
        public bool GridSnap = true;
        /// <summary>
        /// The grid size
        /// </summary>
        public int GridSize = 32;
    }

    /// <summary>
    /// The spherical settings class
    /// </summary>
    public sealed class SphericalSettings
    {
        /// <summary>
        /// The music volume
        /// </summary>
        public int MusicVolume = 55;
        /// <summary>
        /// The sfx volume
        /// </summary>
        public int SfxVolume = 72;
        /// <summary>
        /// The music enabled
        /// </summary>
        public bool MusicEnabled = true;
        /// <summary>
        /// The sfx enabled
        /// </summary>
        public bool SfxEnabled = true;
        /// <summary>
        /// The show hud
        /// </summary>
        public bool ShowHud = true;
        /// <summary>
        /// The show particles
        /// </summary>
        public bool ShowParticles = true;
        /// <summary>
        /// The control settings
        /// </summary>
        public ControlSettings Controls = new ControlSettings();

        /// <summary>
        /// Sanitizes this instance
        /// </summary>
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

        /// <summary>
        /// Clamps the v
        /// </summary>
        /// <param name="v">The </param>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The float</returns>
        private static float Clamp(float v, float a, float b) => Math.Max(a, Math.Min(b, v));
    }

    /// <summary>
    /// The spherical input
    /// </summary>
    public struct SphericalInput
    {
        /// <summary>
        /// The move
        /// </summary>
        public float MoveX;
        /// <summary>
        /// The jump held
        /// </summary>
        public bool JumpHeld;
        /// <summary>
        /// The jump pressed
        /// </summary>
        public bool JumpPressed;
        /// <summary>
        /// The interact held
        /// </summary>
        public bool InteractHeld;
        /// <summary>
        /// The interact pressed
        /// </summary>
        public bool InteractPressed;
        /// <summary>
        /// The restart pressed
        /// </summary>
        public bool RestartPressed;
        /// <summary>
        /// The brake held
        /// </summary>
        public bool BrakeHeld;
    }

    /// <summary>
    /// The spherical event class
    /// </summary>
    public sealed class SphericalEvent
    {
        /// <summary>
        /// The type
        /// </summary>
        public SphericalEventType Type;
        /// <summary>
        /// The 
        /// </summary>
        public float X, Y;
        /// <summary>
        /// The value
        /// </summary>
        public float Value;
        /// <summary>
        /// The empty
        /// </summary>
        public string Text = string.Empty;
    }

    /// <summary>
    /// The spherical run result class
    /// </summary>
    public sealed class SphericalRunResult
    {
        /// <summary>
        /// The level index
        /// </summary>
        public int LevelIndex;
        /// <summary>
        /// The empty
        /// </summary>
        public string LevelName = string.Empty;
        /// <summary>
        /// The theme
        /// </summary>
        public WorldTheme Theme;
        /// <summary>
        /// The mode
        /// </summary>
        public GameMode Mode;
        /// <summary>
        /// The time seconds
        /// </summary>
        public float TimeSeconds;
        /// <summary>
        /// The restarts
        /// </summary>
        public int Restarts;
        /// <summary>
        /// The failures
        /// </summary>
        public int Failures;
        /// <summary>
        /// The deaths
        /// </summary>
        public int Deaths;
        /// <summary>
        /// The orbs
        /// </summary>
        public int Orbs;
        /// <summary>
        /// The total orbs
        /// </summary>
        public int TotalOrbs;
        /// <summary>
        /// The total keys
        /// </summary>
        public int TotalKeys;
        /// <summary>
        /// The total golden
        /// </summary>
        public int TotalGolden;
        /// <summary>
        /// The keys
        /// </summary>
        public int Keys;
        /// <summary>
        /// The golden spheres
        /// </summary>
        public int GoldenSpheres;
        /// <summary>
        /// The secrets found
        /// </summary>
        public int SecretsFound;
        /// <summary>
        /// The total secrets
        /// </summary>
        public int TotalSecrets;
        /// <summary>
        /// The stars
        /// </summary>
        public int Stars;
        /// <summary>
        /// The completed
        /// </summary>
        public bool Completed;
        /// <summary>
        /// The new best time
        /// </summary>
        public bool NewBestTime;
        /// <summary>
        /// The score
        /// </summary>
        public int Score;
        /// <summary>
        /// The empty
        /// </summary>
        public string ChallengeId = string.Empty;
    }

    /// <summary>
    /// The spherical math class
    /// </summary>
    public static class SphericalMath
    {
        /// <summary>
        /// Clamps the v
        /// </summary>
        /// <param name="v">The </param>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The float</returns>
        public static float Clamp(float v, float a, float b) => Math.Max(a, Math.Min(b, v));
        /// <summary>
        /// Clamps the 01 using the specified v
        /// </summary>
        /// <param name="v">The </param>
        /// <returns>The float</returns>
        public static float Clamp01(float v) => Math.Max(0f, Math.Min(1f, v));
        /// <summary>
        /// Lerps the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="t">The </param>
        /// <returns>The float</returns>
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        /// <summary>
        /// Moves the towards using the specified current
        /// </summary>
        /// <param name="current">The current</param>
        /// <param name="target">The target</param>
        /// <param name="maxDelta">The max delta</param>
        /// <returns>The float</returns>
        public static float MoveTowards(float current, float target, float maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta) return target;
            return current + Math.Sign(target - current) * maxDelta;
        }
        /// <summary>
        /// Smooths the step using the specified t
        /// </summary>
        /// <param name="t">The </param>
        /// <returns>The float</returns>
        public static float SmoothStep(float t) { t = Clamp01(t); return t * t * (3f - 2f * t); }
    }
}
