// --------------------------------------------------------------------------
//  File:BreakoutTypes.cs
//  Alis: BREAKOUT ULTIMATE ARCADE EDITION - core enums, models and settings
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Breakout
{
    public enum BreakoutScreen
    {
        MainMenu, ModeSelect, LevelSelect, ChallengeSelect, Records, Options, Playing, Paused, Victory, GameOver
    }

    public enum BreakoutMode
    {
        Classic, TimeAttack, Survival, Hardcore, Endless, Challenge
    }

    public enum BlockType
    {
        Basic, Resistant, Armored, Explosive, Indestructible, Bonus, PowerUp, Regenerative, Electric, Multicolor
    }

    public enum PowerUpType
    {
        Expand, Shrink, Multiball, SlowBall, FastBall, Fireball, Laser, ExtraLife, Magnet, Shield, Bonus
    }

    public enum ObstacleType
    {
        MovingBarrier, InternalWall, RotatingBarrier, SlidingBlock, BounceField, Portal, TemporaryBarrier, SpeedZone
    }

    public enum BallState
    {
        Stuck, Active, Lost
    }

    public enum ParticleKind
    {
        Spark, Shard, Glow, Ring, Smoke, Star
    }

    public sealed class Block
    {
        public int Id;
        public BlockType Type;
        public float X;
        public float Y;
        public float Width;
        public float Height;
        public int Hp = 1;
        public int MaxHp = 1;
        public bool Alive = true;
        public int BaseScore = 10;
        public float HitFlash;
        public float ShakeTimer;
        public float SpawnDelay;
        public float DestroyAnim;
        public float RegenTimer;
        public float RegenInterval = 5.5f;
        public int ColorPhase;
        public float ColorTimer;
        public int GridRow;
        public int GridCol;
        public PowerUpType DropPowerUp = PowerUpType.Multiball;
        public bool HasDropOverride;

        public float CenterX => X + Width * 0.5f;
        public float CenterY => Y + Height * 0.5f;
        public float Right => X + Width;
        public float Bottom => Y + Height;
    }

    public sealed class Ball
    {
        public float X;
        public float Y;
        public float VX;
        public float VY;
        public float Radius = 8f;
        public BallState State = BallState.Stuck;
        public float StuckOffset;
        public float PortalCooldown;
        public float TrailTimer;
        public float SpeedZoneTimer;
        public float LastHitBlockId = -1;
        public float LastHitTimer;
        public float GlowPhase;
        public int LastZoneId = -1;
        public readonly List<TrailPoint> Trail = new List<TrailPoint>();

        public float Speed => (float)Math.Sqrt(VX * VX + VY * VY);

        public void ClearTrail() => Trail.Clear();
    }

    public struct TrailPoint
    {
        public float X;
        public float Y;
        public float Life;
        public float Size;
    }

    public sealed class Paddle
    {
        public float X = BreakoutGame.FieldWidth * 0.5f;
        public float Y = BreakoutGame.FieldHeight - 40f;
        public float Width = 120f;
        public float Height = 14f;
        public float Velocity;
        public float HitFlash;
        public float ImpactPulse;
        public float Glow;
        public float Left => X - Width * 0.5f;
        public float Right => X + Width * 0.5f;
        public float Top => Y - Height * 0.5f;
        public float Bottom => Y + Height * 0.5f;
    }

    public sealed class PowerUpDrop
    {
        public PowerUpType Type;
        public float X;
        public float Y;
        public float VY = 130f;
        public float Radius = 20f;
        public float Spin;
        public float Life = 18f;
        public bool Active = true;
    }

    public sealed class LaserShot
    {
        public float X;
        public float Y;
        public float VY = -760f;
        public float Radius = 4f;
        public bool Active = true;
    }

    public sealed class ObstacleDefinition
    {
        public ObstacleType Type;
        public float X;
        public float Y;
        public float Width;
        public float Height;
        public float MoveAxisX;
        public float MoveAxisY;
        public float MoveRange = 120f;
        public float MoveSpeed = 90f;
        public float Phase;
        public float AngleSpeed;
        public float Period = 4f;
        public float OnFraction = 0.5f;
        public int LinkedIndex = -1;
        public float Strength = 1.35f;
        public string Label = string.Empty;
    }

    public sealed class Obstacle
    {
        public int Id;
        public ObstacleType Type;
        public float BaseX;
        public float BaseY;
        public float X;
        public float Y;
        public float Width;
        public float Height;
        public float Angle;
        public float AngleSpeed;
        public float MoveAxisX;
        public float MoveAxisY;
        public float MoveRange;
        public float MoveSpeed;
        public float Phase;
        public float Period = 4f;
        public float OnFraction = 0.5f;
        public int LinkedObstacleId = -1;
        public float Strength = 1.35f;
        public string Label = string.Empty;
        public float Pulse;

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

        public bool IsCircleZone => Type == ObstacleType.Portal || Type == ObstacleType.BounceField;
        public float CenterX => X + Width * 0.5f;
        public float CenterY => Y + Height * 0.5f;
    }

    public sealed class Particle
    {
        public float X;
        public float Y;
        public float VX;
        public float VY;
        public float Life;
        public float MaxLife;
        public float Size;
        public ColorRgba Color;
        public ParticleKind Kind;
        public float Rotation;
        public float RotationSpeed;
        public float Gravity = 160f;
        public float Drag = 0.6f;
    }

    public struct ColorRgba
    {
        public byte R, G, B, A;
        public ColorRgba(byte r, byte g, byte b, byte a = 255) { R = r; G = g; B = b; A = a; }
        public ColorRgba(int r, int g, int b, int a = 255) : this((byte)r, (byte)g, (byte)b, (byte)a) { }
    }

    public sealed class FloatingText
    {
        public float X;
        public float Y;
        public float VY = -46f;
        public float Life;
        public float MaxLife;
        public string Text = string.Empty;
        public ColorRgba Color = new ColorRgba(255, 240, 180);
        public float Scale = 1f;
    }

    public sealed class LevelDefinition
    {
        public int Index;
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Formation = string.Empty;
        public string PaletteName = string.Empty;
        public string BackgroundStyle = "neon";
        public ColorRgba PrimaryColor = new ColorRgba(62, 205, 255);
        public ColorRgba AccentColor = new ColorRgba(255, 86, 168);
        public ColorRgba SecondaryColor = new ColorRgba(255, 198, 72);
        public string[] Layout = Array.Empty<string>();
        public List<ObstacleDefinition> Obstacles = new List<ObstacleDefinition>();
        public List<PowerUpType> AvailablePowerups = new List<PowerUpType>();
        public float InitialSpeed = 350f;
        public float SpeedMultiplier = 1f;
        public string Hint = string.Empty;
        public int Difficulty = 1;
        public bool Generated;
        public int WaveSeed;
    }

    public sealed class ChallengeDefinition
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Description = string.Empty;
        public string ObjectiveText = string.Empty;
        public int LevelNumber = 1;
        public int Lives = 3;
        public float MaxTime;
        public int MinScore;
        public int MaxLaunches;
        public bool NoLifeLoss;
        public float ScoreMultiplier = 1f;
    }

    public sealed class BreakoutSettings
    {
        public int MusicVolume = 55;
        public int SfxVolume = 80;
        public float PaddleSpeed = 760f;
        public float PaddleAcceleration = 5200f;
        public float PaddleDeceleration = 6200f;
        public float MouseSensitivity = 1f;
        public bool UseMouse = true;
        public bool AccelerationEnabled = true;
        public bool ShowTrails = true;
        public bool ParticlesEnabled = true;
        public bool ScreenShake = true;
    }

    public sealed class BreakoutRecords
    {
        public int HighScore;
        public int BestLevel = 1;
        public float TotalPlayTime;
        public int TotalBlocksDestroyed;
        public int GamesWon;
        public int GamesLost;
        public int MaxCombo;
        public int RunsPlayed;
        public Dictionary<string, int> ChallengeScores = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> CompletedChallenges = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    }

    public sealed class BreakoutSaveData
    {
        public BreakoutSettings Settings = new BreakoutSettings();
        public BreakoutRecords Records = new BreakoutRecords();
        public BreakoutRunSnapshot ContinueRun;
    }

    public sealed class BreakoutRunSnapshot
    {
        public BreakoutMode Mode;
        public string ChallengeId = string.Empty;
        public int LevelNumber = 1;
        public int LevelIndex;
        public int GeneratedSeed;
        public int GeneratedWave;
        public double Score;
        public int Lives;
        public int Combo;
        public int BlocksDestroyed;
        public int Launches;
        public float ElapsedTime;
        public float LevelTime;
        public float TimeRemaining;
        public float SurvivalTimer;
        public float PaddleX;
        public float LevelInitialSpeed = 350f;
        public string LevelName = string.Empty;
        public string LevelFormation = string.Empty;
        public string LevelPalette = string.Empty;
        public string LevelBackground = "neon";
        public string LevelHint = string.Empty;
        public List<Block> Blocks = new List<Block>();
        public Dictionary<PowerUpType, float> Effects = new Dictionary<PowerUpType, float>();
    }

    public sealed class BreakoutDiagnostics
    {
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
