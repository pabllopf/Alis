// --------------------------------------------------------------------------
//  File:BreakoutTypes.cs
//  Alis: BREAKOUT ULTIMATE ARCADE EDITION - core enums, models and settings
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Breakout
{
    /// <summary>
    /// The breakout screen enum
    /// </summary>
    public enum BreakoutScreen
    {
        /// <summary>
        /// The main menu breakout screen
        /// </summary>
        MainMenu, /// <summary>
/// The mode select breakout screen
/// </summary>
ModeSelect, /// <summary>
/// The level select breakout screen
/// </summary>
LevelSelect, /// <summary>
/// The challenge select breakout screen
/// </summary>
ChallengeSelect, /// <summary>
/// The records breakout screen
/// </summary>
Records, /// <summary>
/// The options breakout screen
/// </summary>
Options, /// <summary>
/// The playing breakout screen
/// </summary>
Playing, /// <summary>
/// The paused breakout screen
/// </summary>
Paused, /// <summary>
/// The victory breakout screen
/// </summary>
Victory, /// <summary>
/// The game over breakout screen
/// </summary>
GameOver
    }

    /// <summary>
    /// The breakout mode enum
    /// </summary>
    public enum BreakoutMode
    {
        /// <summary>
        /// The classic breakout mode
        /// </summary>
        Classic, /// <summary>
/// The time attack breakout mode
/// </summary>
TimeAttack, /// <summary>
/// The survival breakout mode
/// </summary>
Survival, /// <summary>
/// The hardcore breakout mode
/// </summary>
Hardcore, /// <summary>
/// The endless breakout mode
/// </summary>
Endless, /// <summary>
/// The challenge breakout mode
/// </summary>
Challenge
    }

    /// <summary>
    /// The block type enum
    /// </summary>
    public enum BlockType
    {
        /// <summary>
        /// The basic block type
        /// </summary>
        Basic, /// <summary>
/// The resistant block type
/// </summary>
Resistant, /// <summary>
/// The armored block type
/// </summary>
Armored, /// <summary>
/// The explosive block type
/// </summary>
Explosive, /// <summary>
/// The indestructible block type
/// </summary>
Indestructible, /// <summary>
/// The bonus block type
/// </summary>
Bonus, /// <summary>
/// The power up block type
/// </summary>
PowerUp, /// <summary>
/// The regenerative block type
/// </summary>
Regenerative, /// <summary>
/// The electric block type
/// </summary>
Electric, /// <summary>
/// The multicolor block type
/// </summary>
Multicolor
    }

    /// <summary>
    /// The power up type enum
    /// </summary>
    public enum PowerUpType
    {
        /// <summary>
        /// The expand power up type
        /// </summary>
        Expand, /// <summary>
/// The shrink power up type
/// </summary>
Shrink, /// <summary>
/// The multiball power up type
/// </summary>
Multiball, /// <summary>
/// The slow ball power up type
/// </summary>
SlowBall, /// <summary>
/// The fast ball power up type
/// </summary>
FastBall, /// <summary>
/// The fireball power up type
/// </summary>
Fireball, /// <summary>
/// The laser power up type
/// </summary>
Laser, /// <summary>
/// The extra life power up type
/// </summary>
ExtraLife, /// <summary>
/// The magnet power up type
/// </summary>
Magnet, /// <summary>
/// The shield power up type
/// </summary>
Shield, /// <summary>
/// The bonus power up type
/// </summary>
Bonus
    }

    /// <summary>
    /// The obstacle type enum
    /// </summary>
    public enum ObstacleType
    {
        /// <summary>
        /// The moving barrier obstacle type
        /// </summary>
        MovingBarrier, /// <summary>
/// The internal wall obstacle type
/// </summary>
InternalWall, /// <summary>
/// The rotating barrier obstacle type
/// </summary>
RotatingBarrier, /// <summary>
/// The sliding block obstacle type
/// </summary>
SlidingBlock, /// <summary>
/// The bounce field obstacle type
/// </summary>
BounceField, /// <summary>
/// The portal obstacle type
/// </summary>
Portal, /// <summary>
/// The temporary barrier obstacle type
/// </summary>
TemporaryBarrier, /// <summary>
/// The speed zone obstacle type
/// </summary>
SpeedZone
    }

    /// <summary>
    /// The ball state enum
    /// </summary>
    public enum BallState
    {
        /// <summary>
        /// The stuck ball state
        /// </summary>
        Stuck, /// <summary>
/// The active ball state
/// </summary>
Active, /// <summary>
/// The lost ball state
/// </summary>
Lost
    }

    /// <summary>
    /// The particle kind enum
    /// </summary>
    public enum ParticleKind
    {
        /// <summary>
        /// The spark particle kind
        /// </summary>
        Spark, /// <summary>
/// The shard particle kind
/// </summary>
Shard, /// <summary>
/// The glow particle kind
/// </summary>
Glow, /// <summary>
/// The ring particle kind
/// </summary>
Ring, /// <summary>
/// The smoke particle kind
/// </summary>
Smoke, /// <summary>
/// The star particle kind
/// </summary>
Star
    }

    /// <summary>
    /// The block class
    /// </summary>
    public sealed class Block
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The type
        /// </summary>
        public BlockType Type;
        /// <summary>
        /// The 
        /// </summary>
        public float X;
        /// <summary>
        /// The 
        /// </summary>
        public float Y;
        /// <summary>
        /// The width
        /// </summary>
        public float Width;
        /// <summary>
        /// The height
        /// </summary>
        public float Height;
        /// <summary>
        /// The hp
        /// </summary>
        public int Hp = 1;
        /// <summary>
        /// The max hp
        /// </summary>
        public int MaxHp = 1;
        /// <summary>
        /// The alive
        /// </summary>
        public bool Alive = true;
        /// <summary>
        /// The base score
        /// </summary>
        public int BaseScore = 10;
        /// <summary>
        /// The hit flash
        /// </summary>
        public float HitFlash;
        /// <summary>
        /// The shake timer
        /// </summary>
        public float ShakeTimer;
        /// <summary>
        /// The spawn delay
        /// </summary>
        public float SpawnDelay;
        /// <summary>
        /// The destroy anim
        /// </summary>
        public float DestroyAnim;
        /// <summary>
        /// The regen timer
        /// </summary>
        public float RegenTimer;
        /// <summary>
        /// The regen interval
        /// </summary>
        public float RegenInterval = 5.5f;
        /// <summary>
        /// The color phase
        /// </summary>
        public int ColorPhase;
        /// <summary>
        /// The color timer
        /// </summary>
        public float ColorTimer;
        /// <summary>
        /// The grid row
        /// </summary>
        public int GridRow;
        /// <summary>
        /// The grid col
        /// </summary>
        public int GridCol;
        /// <summary>
        /// The multiball
        /// </summary>
        public PowerUpType DropPowerUp = PowerUpType.Multiball;
        /// <summary>
        /// The has drop override
        /// </summary>
        public bool HasDropOverride;

        /// <summary>
        /// Gets the value of the center x
        /// </summary>
        public float CenterX => X + Width * 0.5f;
        /// <summary>
        /// Gets the value of the center y
        /// </summary>
        public float CenterY => Y + Height * 0.5f;
        /// <summary>
        /// Gets the value of the right
        /// </summary>
        public float Right => X + Width;
        /// <summary>
        /// Gets the value of the bottom
        /// </summary>
        public float Bottom => Y + Height;
    }

    /// <summary>
    /// The ball class
    /// </summary>
    public sealed class Ball
    {
        /// <summary>
        /// The 
        /// </summary>
        public float X;
        /// <summary>
        /// The 
        /// </summary>
        public float Y;
        /// <summary>
        /// The vx
        /// </summary>
        public float VX;
        /// <summary>
        /// The vy
        /// </summary>
        public float VY;
        /// <summary>
        /// The radius
        /// </summary>
        public float Radius = 8f;
        /// <summary>
        /// The stuck
        /// </summary>
        public BallState State = BallState.Stuck;
        /// <summary>
        /// The stuck offset
        /// </summary>
        public float StuckOffset;
        /// <summary>
        /// The portal cooldown
        /// </summary>
        public float PortalCooldown;
        /// <summary>
        /// The trail timer
        /// </summary>
        public float TrailTimer;
        /// <summary>
        /// The speed zone timer
        /// </summary>
        public float SpeedZoneTimer;
        /// <summary>
        /// The last hit block id
        /// </summary>
        public float LastHitBlockId = -1;
        /// <summary>
        /// The last hit timer
        /// </summary>
        public float LastHitTimer;
        /// <summary>
        /// The glow phase
        /// </summary>
        public float GlowPhase;
        /// <summary>
        /// The last zone id
        /// </summary>
        public int LastZoneId = -1;
        /// <summary>
        /// The trail point
        /// </summary>
        public readonly List<TrailPoint> Trail = new List<TrailPoint>();

        /// <summary>
        /// Gets the value of the speed
        /// </summary>
        public float Speed => (float)Math.Sqrt(VX * VX + VY * VY);

        /// <summary>
        /// Clears the trail
        /// </summary>
        public void ClearTrail() => Trail.Clear();
    }

    /// <summary>
    /// The trail point
    /// </summary>
    public struct TrailPoint
    {
        /// <summary>
        /// The 
        /// </summary>
        public float X;
        /// <summary>
        /// The 
        /// </summary>
        public float Y;
        /// <summary>
        /// The life
        /// </summary>
        public float Life;
        /// <summary>
        /// The size
        /// </summary>
        public float Size;
    }

    /// <summary>
    /// The paddle class
    /// </summary>
    public sealed class Paddle
    {
        /// <summary>
        /// The field width
        /// </summary>
        public float X = BreakoutGame.FieldWidth * 0.5f;
        /// <summary>
        /// The field height
        /// </summary>
        public float Y = BreakoutGame.FieldHeight - 40f;
        /// <summary>
        /// The width
        /// </summary>
        public float Width = 120f;
        /// <summary>
        /// The height
        /// </summary>
        public float Height = 14f;
        /// <summary>
        /// The velocity
        /// </summary>
        public float Velocity;
        /// <summary>
        /// The hit flash
        /// </summary>
        public float HitFlash;
        /// <summary>
        /// The impact pulse
        /// </summary>
        public float ImpactPulse;
        /// <summary>
        /// The glow
        /// </summary>
        public float Glow;
        /// <summary>
        /// Gets the value of the left
        /// </summary>
        public float Left => X - Width * 0.5f;
        /// <summary>
        /// Gets the value of the right
        /// </summary>
        public float Right => X + Width * 0.5f;
        /// <summary>
        /// Gets the value of the top
        /// </summary>
        public float Top => Y - Height * 0.5f;
        /// <summary>
        /// Gets the value of the bottom
        /// </summary>
        public float Bottom => Y + Height * 0.5f;
    }

    /// <summary>
    /// The power up drop class
    /// </summary>
    public sealed class PowerUpDrop
    {
        /// <summary>
        /// The type
        /// </summary>
        public PowerUpType Type;
        /// <summary>
        /// The 
        /// </summary>
        public float X;
        /// <summary>
        /// The 
        /// </summary>
        public float Y;
        /// <summary>
        /// The vy
        /// </summary>
        public float VY = 130f;
        /// <summary>
        /// The radius
        /// </summary>
        public float Radius = 20f;
        /// <summary>
        /// The spin
        /// </summary>
        public float Spin;
        /// <summary>
        /// The life
        /// </summary>
        public float Life = 18f;
        /// <summary>
        /// The active
        /// </summary>
        public bool Active = true;
    }

    /// <summary>
    /// The laser shot class
    /// </summary>
    public sealed class LaserShot
    {
        /// <summary>
        /// The 
        /// </summary>
        public float X;
        /// <summary>
        /// The 
        /// </summary>
        public float Y;
        /// <summary>
        /// The vy
        /// </summary>
        public float VY = -760f;
        /// <summary>
        /// The radius
        /// </summary>
        public float Radius = 4f;
        /// <summary>
        /// The active
        /// </summary>
        public bool Active = true;
    }

    /// <summary>
    /// The obstacle definition class
    /// </summary>
    public sealed class ObstacleDefinition
    {
        /// <summary>
        /// The type
        /// </summary>
        public ObstacleType Type;
        /// <summary>
        /// The 
        /// </summary>
        public float X;
        /// <summary>
        /// The 
        /// </summary>
        public float Y;
        /// <summary>
        /// The width
        /// </summary>
        public float Width;
        /// <summary>
        /// The height
        /// </summary>
        public float Height;
        /// <summary>
        /// The move axis
        /// </summary>
        public float MoveAxisX;
        /// <summary>
        /// The move axis
        /// </summary>
        public float MoveAxisY;
        /// <summary>
        /// The move range
        /// </summary>
        public float MoveRange = 120f;
        /// <summary>
        /// The move speed
        /// </summary>
        public float MoveSpeed = 90f;
        /// <summary>
        /// The phase
        /// </summary>
        public float Phase;
        /// <summary>
        /// The angle speed
        /// </summary>
        public float AngleSpeed;
        /// <summary>
        /// The period
        /// </summary>
        public float Period = 4f;
        /// <summary>
        /// The on fraction
        /// </summary>
        public float OnFraction = 0.5f;
        /// <summary>
        /// The linked index
        /// </summary>
        public int LinkedIndex = -1;
        /// <summary>
        /// The strength
        /// </summary>
        public float Strength = 1.35f;
        /// <summary>
        /// The empty
        /// </summary>
        public string Label = string.Empty;
    }

    /// <summary>
    /// The obstacle class
    /// </summary>
    public sealed class Obstacle
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The type
        /// </summary>
        public ObstacleType Type;
        /// <summary>
        /// The base
        /// </summary>
        public float BaseX;
        /// <summary>
        /// The base
        /// </summary>
        public float BaseY;
        /// <summary>
        /// The 
        /// </summary>
        public float X;
        /// <summary>
        /// The 
        /// </summary>
        public float Y;
        /// <summary>
        /// The width
        /// </summary>
        public float Width;
        /// <summary>
        /// The height
        /// </summary>
        public float Height;
        /// <summary>
        /// The angle
        /// </summary>
        public float Angle;
        /// <summary>
        /// The angle speed
        /// </summary>
        public float AngleSpeed;
        /// <summary>
        /// The move axis
        /// </summary>
        public float MoveAxisX;
        /// <summary>
        /// The move axis
        /// </summary>
        public float MoveAxisY;
        /// <summary>
        /// The move range
        /// </summary>
        public float MoveRange;
        /// <summary>
        /// The move speed
        /// </summary>
        public float MoveSpeed;
        /// <summary>
        /// The phase
        /// </summary>
        public float Phase;
        /// <summary>
        /// The period
        /// </summary>
        public float Period = 4f;
        /// <summary>
        /// The on fraction
        /// </summary>
        public float OnFraction = 0.5f;
        /// <summary>
        /// The linked obstacle id
        /// </summary>
        public int LinkedObstacleId = -1;
        /// <summary>
        /// The strength
        /// </summary>
        public float Strength = 1.35f;
        /// <summary>
        /// The empty
        /// </summary>
        public string Label = string.Empty;
        /// <summary>
        /// The pulse
        /// </summary>
        public float Pulse;

        /// <summary>
        /// Gets the value of the is solid
        /// </summary>
        public bool IsSolid
        {
            get
            {
                if (Type == ObstacleType.BounceField || Type == ObstacleType.SpeedZone || Type == ObstacleType.Portal) return false;
                if (Type == ObstacleType.TemporaryBarrier)
                {
                    float p = Period <= 0.01f ? 0f : (Phase % Period) / Period;
                    return p < OnFraction;
                }
                return true;
            }
        }

        /// <summary>
        /// Gets the value of the is circle zone
        /// </summary>
        public bool IsCircleZone => Type == ObstacleType.Portal || Type == ObstacleType.BounceField;
        /// <summary>
        /// Gets the value of the center x
        /// </summary>
        public float CenterX => X + Width * 0.5f;
        /// <summary>
        /// Gets the value of the center y
        /// </summary>
        public float CenterY => Y + Height * 0.5f;
    }

    /// <summary>
    /// The particle class
    /// </summary>
    public sealed class Particle
    {
        /// <summary>
        /// The 
        /// </summary>
        public float X;
        /// <summary>
        /// The 
        /// </summary>
        public float Y;
        /// <summary>
        /// The vx
        /// </summary>
        public float VX;
        /// <summary>
        /// The vy
        /// </summary>
        public float VY;
        /// <summary>
        /// The life
        /// </summary>
        public float Life;
        /// <summary>
        /// The max life
        /// </summary>
        public float MaxLife;
        /// <summary>
        /// The size
        /// </summary>
        public float Size;
        /// <summary>
        /// The color
        /// </summary>
        public ColorRgba Color;
        /// <summary>
        /// The kind
        /// </summary>
        public ParticleKind Kind;
        /// <summary>
        /// The rotation
        /// </summary>
        public float Rotation;
        /// <summary>
        /// The rotation speed
        /// </summary>
        public float RotationSpeed;
        /// <summary>
        /// The gravity
        /// </summary>
        public float Gravity = 160f;
        /// <summary>
        /// The drag
        /// </summary>
        public float Drag = 0.6f;
    }

    /// <summary>
    /// The color rgba
    /// </summary>
    public struct ColorRgba
    {
        /// <summary>
        /// The 
        /// </summary>
        public byte R, G, B, A;
        /// <summary>
        /// Initializes a new instance of the <see cref="ColorRgba"/> class
        /// </summary>
        /// <param name="r">The </param>
        /// <param name="g">The </param>
        /// <param name="b">The </param>
        /// <param name="a">The </param>
        public ColorRgba(byte r, byte g, byte b, byte a = 255) { R = r; G = g; B = b; A = a; }
        /// <summary>
        /// Initializes a new instance of the <see cref="ColorRgba"/> class
        /// </summary>
        /// <param name="r">The </param>
        /// <param name="g">The </param>
        /// <param name="b">The </param>
        /// <param name="a">The </param>
        public ColorRgba(int r, int g, int b, int a = 255) : this((byte)r, (byte)g, (byte)b, (byte)a) { }
    }

    /// <summary>
    /// The floating text class
    /// </summary>
    public sealed class FloatingText
    {
        /// <summary>
        /// The 
        /// </summary>
        public float X;
        /// <summary>
        /// The 
        /// </summary>
        public float Y;
        /// <summary>
        /// The vy
        /// </summary>
        public float VY = -46f;
        /// <summary>
        /// The life
        /// </summary>
        public float Life;
        /// <summary>
        /// The max life
        /// </summary>
        public float MaxLife;
        /// <summary>
        /// The empty
        /// </summary>
        public string Text = string.Empty;
        /// <summary>
        /// The color rgba
        /// </summary>
        public ColorRgba Color = new ColorRgba(255, 240, 180);
        /// <summary>
        /// The scale
        /// </summary>
        public float Scale = 1f;
    }

    /// <summary>
    /// The level definition class
    /// </summary>
    public sealed class LevelDefinition
    {
        /// <summary>
        /// The index
        /// </summary>
        public int Index;
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Formation = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string PaletteName = string.Empty;
        /// <summary>
        /// The background style
        /// </summary>
        public string BackgroundStyle = "neon";
        /// <summary>
        /// The color rgba
        /// </summary>
        public ColorRgba PrimaryColor = new ColorRgba(62, 205, 255);
        /// <summary>
        /// The color rgba
        /// </summary>
        public ColorRgba AccentColor = new ColorRgba(255, 86, 168);
        /// <summary>
        /// The color rgba
        /// </summary>
        public ColorRgba SecondaryColor = new ColorRgba(255, 198, 72);
        /// <summary>
        /// The empty
        /// </summary>
        public string[] Layout = Array.Empty<string>();
        /// <summary>
        /// The obstacle definition
        /// </summary>
        public List<ObstacleDefinition> Obstacles = new List<ObstacleDefinition>();
        /// <summary>
        /// The power up type
        /// </summary>
        public List<PowerUpType> AvailablePowerups = new List<PowerUpType>();
        /// <summary>
        /// The initial speed
        /// </summary>
        public float InitialSpeed = 350f;
        /// <summary>
        /// The speed multiplier
        /// </summary>
        public float SpeedMultiplier = 1f;
        /// <summary>
        /// The empty
        /// </summary>
        public string Hint = string.Empty;
        /// <summary>
        /// The difficulty
        /// </summary>
        public int Difficulty = 1;
        /// <summary>
        /// The generated
        /// </summary>
        public bool Generated;
        /// <summary>
        /// The wave seed
        /// </summary>
        public int WaveSeed;
    }

    /// <summary>
    /// The challenge definition class
    /// </summary>
    public sealed class ChallengeDefinition
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string ObjectiveText = string.Empty;
        /// <summary>
        /// The level number
        /// </summary>
        public int LevelNumber = 1;
        /// <summary>
        /// The lives
        /// </summary>
        public int Lives = 3;
        /// <summary>
        /// The max time
        /// </summary>
        public float MaxTime;
        /// <summary>
        /// The min score
        /// </summary>
        public int MinScore;
        /// <summary>
        /// The max launches
        /// </summary>
        public int MaxLaunches;
        /// <summary>
        /// The no life loss
        /// </summary>
        public bool NoLifeLoss;
        /// <summary>
        /// The score multiplier
        /// </summary>
        public float ScoreMultiplier = 1f;
    }

    /// <summary>
    /// The breakout settings class
    /// </summary>
    public sealed class BreakoutSettings
    {
        /// <summary>
        /// The music volume
        /// </summary>
        public int MusicVolume = 55;
        /// <summary>
        /// The sfx volume
        /// </summary>
        public int SfxVolume = 80;
        /// <summary>
        /// The paddle speed
        /// </summary>
        public float PaddleSpeed = 760f;
        /// <summary>
        /// The paddle acceleration
        /// </summary>
        public float PaddleAcceleration = 5200f;
        /// <summary>
        /// The paddle deceleration
        /// </summary>
        public float PaddleDeceleration = 6200f;
        /// <summary>
        /// The mouse sensitivity
        /// </summary>
        public float MouseSensitivity = 1f;
        /// <summary>
        /// The use mouse
        /// </summary>
        public bool UseMouse = true;
        /// <summary>
        /// The acceleration enabled
        /// </summary>
        public bool AccelerationEnabled = true;
        /// <summary>
        /// The show trails
        /// </summary>
        public bool ShowTrails = true;
        /// <summary>
        /// The particles enabled
        /// </summary>
        public bool ParticlesEnabled = true;
        /// <summary>
        /// The screen shake
        /// </summary>
        public bool ScreenShake = true;
    }

    /// <summary>
    /// The breakout records class
    /// </summary>
    public sealed class BreakoutRecords
    {
        /// <summary>
        /// The high score
        /// </summary>
        public int HighScore;
        /// <summary>
        /// The best level
        /// </summary>
        public int BestLevel = 1;
        /// <summary>
        /// The total play time
        /// </summary>
        public float TotalPlayTime;
        /// <summary>
        /// The total blocks destroyed
        /// </summary>
        public int TotalBlocksDestroyed;
        /// <summary>
        /// The games won
        /// </summary>
        public int GamesWon;
        /// <summary>
        /// The games lost
        /// </summary>
        public int GamesLost;
        /// <summary>
        /// The max combo
        /// </summary>
        public int MaxCombo;
        /// <summary>
        /// The runs played
        /// </summary>
        public int RunsPlayed;
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        public Dictionary<string, int> ChallengeScores = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        public HashSet<string> CompletedChallenges = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The breakout save data class
    /// </summary>
    public sealed class BreakoutSaveData
    {
        /// <summary>
        /// The breakout settings
        /// </summary>
        public BreakoutSettings Settings = new BreakoutSettings();
        /// <summary>
        /// The breakout records
        /// </summary>
        public BreakoutRecords Records = new BreakoutRecords();
        /// <summary>
        /// The continue run
        /// </summary>
        public BreakoutRunSnapshot ContinueRun;
    }

    /// <summary>
    /// The breakout run snapshot class
    /// </summary>
    public sealed class BreakoutRunSnapshot
    {
        /// <summary>
        /// The mode
        /// </summary>
        public BreakoutMode Mode;
        /// <summary>
        /// The empty
        /// </summary>
        public string ChallengeId = string.Empty;
        /// <summary>
        /// The level number
        /// </summary>
        public int LevelNumber = 1;
        /// <summary>
        /// The level index
        /// </summary>
        public int LevelIndex;
        /// <summary>
        /// The generated seed
        /// </summary>
        public int GeneratedSeed;
        /// <summary>
        /// The generated wave
        /// </summary>
        public int GeneratedWave;
        /// <summary>
        /// The score
        /// </summary>
        public double Score;
        /// <summary>
        /// The lives
        /// </summary>
        public int Lives;
        /// <summary>
        /// The combo
        /// </summary>
        public int Combo;
        /// <summary>
        /// The blocks destroyed
        /// </summary>
        public int BlocksDestroyed;
        /// <summary>
        /// The launches
        /// </summary>
        public int Launches;
        /// <summary>
        /// The elapsed time
        /// </summary>
        public float ElapsedTime;
        /// <summary>
        /// The level time
        /// </summary>
        public float LevelTime;
        /// <summary>
        /// The time remaining
        /// </summary>
        public float TimeRemaining;
        /// <summary>
        /// The survival timer
        /// </summary>
        public float SurvivalTimer;
        /// <summary>
        /// The paddle
        /// </summary>
        public float PaddleX;
        /// <summary>
        /// The level initial speed
        /// </summary>
        public float LevelInitialSpeed = 350f;
        /// <summary>
        /// The empty
        /// </summary>
        public string LevelName = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string LevelFormation = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string LevelPalette = string.Empty;
        /// <summary>
        /// The level background
        /// </summary>
        public string LevelBackground = "neon";
        /// <summary>
        /// The empty
        /// </summary>
        public string LevelHint = string.Empty;
        /// <summary>
        /// The block
        /// </summary>
        public List<Block> Blocks = new List<Block>();
        /// <summary>
        /// The power up type
        /// </summary>
        public Dictionary<PowerUpType, float> Effects = new Dictionary<PowerUpType, float>();
    }

    /// <summary>
    /// The breakout diagnostics class
    /// </summary>
    public sealed class BreakoutDiagnostics
    {
        /// <summary>
        /// Formats the time using the specified seconds
        /// </summary>
        /// <param name="seconds">The seconds</param>
        /// <returns>The string</returns>
        public static string FormatTime(float seconds)
        {
            if (seconds < 0f) seconds = 0f;
            int total = (int)seconds;
            int m = total / 60;
            int s = total % 60;
            return m.ToString("00") + ":" + s.ToString("00");
        }
    }
}
