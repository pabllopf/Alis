// --------------------------------------------------------------------------
//  File:TetrisTypes.cs
//  Alis: TETRIS BLOCK MASTER - core enums, options, events and value types
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Tetris
{
    /// <summary>
    /// The tetromino type enum
    /// </summary>
    public enum TetrominoType { /// <summary>
/// The  tetromino type
/// </summary>
I = 0, /// <summary>
/// The  tetromino type
/// </summary>
O = 1, /// <summary>
/// The  tetromino type
/// </summary>
T = 2, /// <summary>
/// The  tetromino type
/// </summary>
S = 3, /// <summary>
/// The  tetromino type
/// </summary>
Z = 4, /// <summary>
/// The  tetromino type
/// </summary>
J = 5, /// <summary>
/// The  tetromino type
/// </summary>
L = 6 }

    /// <summary>
    /// The rotation state enum
    /// </summary>
    public enum RotationState { /// <summary>
/// The spawn rotation state
/// </summary>
Spawn = 0, /// <summary>
/// The right rotation state
/// </summary>
Right = 1, /// <summary>
/// The two rotation state
/// </summary>
Two = 2, /// <summary>
/// The left rotation state
/// </summary>
Left = 3 }

    /// <summary>
    /// The game mode enum
    /// </summary>
    public enum GameMode { /// <summary>
/// The marathon game mode
/// </summary>
Marathon = 0, /// <summary>
/// The sprint 40 game mode
/// </summary>
Sprint40 = 1, /// <summary>
/// The ultra game mode
/// </summary>
Ultra = 2, /// <summary>
/// The survival game mode
/// </summary>
Survival = 3, /// <summary>
/// The master game mode
/// </summary>
Master = 4, /// <summary>
/// The custom game mode
/// </summary>
Custom = 5, /// <summary>
/// The challenge game mode
/// </summary>
Challenge = 6 }

    /// <summary>
    /// The tetris game state enum
    /// </summary>
    public enum TetrisGameState { /// <summary>
/// The playing tetris game state
/// </summary>
Playing = 0, /// <summary>
/// The game over tetris game state
/// </summary>
GameOver = 1, /// <summary>
/// The completed tetris game state
/// </summary>
Completed = 2 }

    /// <summary>
    /// The scoring style enum
    /// </summary>
    public enum ScoringStyle { /// <summary>
/// The classic scoring style
/// </summary>
Classic, /// <summary>
/// The modern scoring style
/// </summary>
Modern }

    /// <summary>
    /// The rotation rule enum
    /// </summary>
    public enum RotationRule { /// <summary>
/// The srs rotation rule
/// </summary>
SRS, /// <summary>
/// The simple rotation rule
/// </summary>
Simple }

    /// <summary>
    /// The spin kind enum
    /// </summary>
    public enum TSpinKind { /// <summary>
/// The none spin kind
/// </summary>
None, /// <summary>
/// The mini spin kind
/// </summary>
Mini, /// <summary>
/// The full spin kind
/// </summary>
Full }

    /// <summary>
    /// The visual theme enum
    /// </summary>
    public enum VisualTheme { /// <summary>
/// The classic visual theme
/// </summary>
Classic = 0, /// <summary>
/// The modern visual theme
/// </summary>
Modern = 1, /// <summary>
/// The neon visual theme
/// </summary>
Neon = 2, /// <summary>
/// The retro visual theme
/// </summary>
Retro = 3, /// <summary>
/// The minimal visual theme
/// </summary>
Minimal = 4, /// <summary>
/// The high contrast visual theme
/// </summary>
HighContrast = 5 }

    /// <summary>
    /// The block style enum
    /// </summary>
    public enum BlockStyle { /// <summary>
/// The beveled block style
/// </summary>
Beveled = 0, /// <summary>
/// The flat block style
/// </summary>
Flat = 1, /// <summary>
/// The glow block style
/// </summary>
Glow = 2 }

    /// <summary>
    /// The board size option enum
    /// </summary>
    public enum BoardSizeOption { /// <summary>
/// The compact board size option
/// </summary>
Compact = 0, /// <summary>
/// The normal board size option
/// </summary>
Normal = 1, /// <summary>
/// The large board size option
/// </summary>
Large = 2 }

    /// <summary>
    /// The tetris action enum
    /// </summary>
    public enum TetrisAction
    {
        /// <summary>
        /// The left tetris action
        /// </summary>
        Left = 0, /// <summary>
/// The right tetris action
/// </summary>
Right = 1, /// <summary>
/// The soft drop tetris action
/// </summary>
SoftDrop = 2, /// <summary>
/// The rotate clockwise tetris action
/// </summary>
RotateClockwise = 3, /// <summary>
/// The rotate counter clockwise tetris action
/// </summary>
RotateCounterClockwise = 4,
        /// <summary>
        /// The hard drop tetris action
        /// </summary>
        HardDrop = 5, /// <summary>
/// The hold tetris action
/// </summary>
Hold = 6, /// <summary>
/// The pause tetris action
/// </summary>
Pause = 7, /// <summary>
/// The count tetris action
/// </summary>
Count = 8
    }

    /// <summary>
    /// The game event type enum
    /// </summary>
    public enum GameEventType
    {
        /// <summary>
        /// The piece moved game event type
        /// </summary>
        PieceMoved, /// <summary>
/// The piece rotated game event type
/// </summary>
PieceRotated, /// <summary>
/// The piece locked game event type
/// </summary>
PieceLocked, /// <summary>
/// The soft drop game event type
/// </summary>
SoftDrop, /// <summary>
/// The hard drop game event type
/// </summary>
HardDrop, /// <summary>
/// The hold game event type
/// </summary>
Hold, /// <summary>
/// The line clear game event type
/// </summary>
LineClear, /// <summary>
/// The tetris game event type
/// </summary>
Tetris, /// <summary>
/// The spin game event type
/// </summary>
TSpin,
        /// <summary>
        /// The perfect clear game event type
        /// </summary>
        PerfectClear, /// <summary>
/// The level up game event type
/// </summary>
LevelUp, /// <summary>
/// The game over game event type
/// </summary>
GameOver, /// <summary>
/// The completed game event type
/// </summary>
Completed, /// <summary>
/// The piece spawn game event type
/// </summary>
PieceSpawn, /// <summary>
/// The invalid action game event type
/// </summary>
InvalidAction, /// <summary>
/// The ui tick game event type
/// </summary>
UiTick
    }

    /// <summary>
    /// The game event
    /// </summary>
    public struct GameEvent
    {
        /// <summary>
        /// The type
        /// </summary>
        public GameEventType Type;
        /// <summary>
        /// The points
        /// </summary>
        public int Points;
        /// <summary>
        /// The lines
        /// </summary>
        public int Lines;
        /// <summary>
        /// The piece
        /// </summary>
        public TetrominoType Piece;
        /// <summary>
        /// The combo
        /// </summary>
        public int Combo;
        /// <summary>
        /// The back to back
        /// </summary>
        public int BackToBack;
        /// <summary>
        /// The spin
        /// </summary>
        public TSpinKind TSpin;
        /// <summary>
        /// The perfect clear
        /// </summary>
        public bool PerfectClear;
        /// <summary>
        /// The row mask
        /// </summary>
        public int RowMask;
    }

    /// <summary>
    /// The rgba
    /// </summary>
    public struct Rgba
    {
        /// <summary>
        /// The 
        /// </summary>
        public byte R, G, B, A;
        /// <summary>
        /// Initializes a new instance of the <see cref="Rgba"/> class
        /// </summary>
        /// <param name="r">The </param>
        /// <param name="g">The </param>
        /// <param name="b">The </param>
        /// <param name="a">The </param>
        public Rgba(int r, int g, int b, int a = 255) { R = (byte)r; G = (byte)g; B = (byte)b; A = (byte)a; }
    }

    /// <summary>
    /// The tetromino info class
    /// </summary>
    public static class TetrominoInfo
    {
        /// <summary>
        /// The 
        /// </summary>
        public static readonly TetrominoType[] AllTypes = { TetrominoType.I, TetrominoType.O, TetrominoType.T, TetrominoType.S, TetrominoType.Z, TetrominoType.J, TetrominoType.L };

        /// <summary>
        /// Names the type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The string</returns>
        public static string Name(TetrominoType type)
        {
            switch (type)
            {
                case TetrominoType.I: return "I";
                case TetrominoType.O: return "O";
                case TetrominoType.T: return "T";
                case TetrominoType.S: return "S";
                case TetrominoType.Z: return "Z";
                case TetrominoType.J: return "J";
                default: return "L";
            }
        }

        /// <summary>
        /// Modes the name using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The string</returns>
        public static string ModeName(GameMode mode)
        {
            switch (mode)
            {
                case GameMode.Marathon: return "Classic Marathon";
                case GameMode.Sprint40: return "Sprint 40 Lines";
                case GameMode.Ultra: return "Ultra";
                case GameMode.Survival: return "Survival";
                case GameMode.Master: return "Master";
                case GameMode.Custom: return "Custom";
                default: return "Challenge";
            }
        }

        /// <summary>
        /// Modes the description using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The string</returns>
        public static string ModeDescription(GameMode mode)
        {
            switch (mode)
            {
                case GameMode.Marathon: return "The classic endless climb. Gravity increases every 10 lines; chase high scores and levels.";
                case GameMode.Sprint40: return "Clear 40 lines as fast as possible. Level stays fixed so the race is about speed and efficiency.";
                case GameMode.Ultra: return "Maximize score inside a two-minute countdown. The run ends when time runs out or the stack tops out.";
                case GameMode.Survival: return "Start at high gravity and survive as long as possible. Level rises every five lines.";
                case GameMode.Master: return "High starting gravity, faster level pacing and a tighter lock delay for expert play.";
                default: return "Choose starting level, gravity scale, line/time goals, HOLD, ghost piece, scoring style and rotation rule.";
            }
        }

        /// <summary>
        /// Themes the name using the specified theme
        /// </summary>
        /// <param name="theme">The theme</param>
        /// <returns>The string</returns>
        public static string ThemeName(VisualTheme theme)
        {
            switch (theme)
            {
                case VisualTheme.Modern: return "Modern";
                case VisualTheme.Neon: return "Neon";
                case VisualTheme.Retro: return "Retro";
                case VisualTheme.Minimal: return "Minimal";
                case VisualTheme.HighContrast: return "High Contrast";
                default: return "Classic";
            }
        }

        /// <summary>
        /// Parses the c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The tetromino type</returns>
        public static TetrominoType Parse(char c)
        {
            switch (char.ToUpperInvariant(c))
            {
                case 'I': return TetrominoType.I;
                case 'O': return TetrominoType.O;
                case 'T': return TetrominoType.T;
                case 'S': return TetrominoType.S;
                case 'Z': return TetrominoType.Z;
                case 'J': return TetrominoType.J;
                default: return TetrominoType.L;
            }
        }
    }

    /// <summary>All gameplay options for a run. Mode presets are applied by the UI; the simulation reads this directly.</summary>
    public sealed class TetrisGameOptions
    {
        /// <summary>
        /// The marathon
        /// </summary>
        public GameMode Mode = GameMode.Marathon;
        /// <summary>
        /// The start level
        /// </summary>
        public int StartLevel = 1;
        /// <summary>Multiplier applied to seconds per row: 1.0 is standard and values below 1.0 fall faster.</summary>
        public double GravityScale = 1.0;
        /// <summary>
        /// The lines per level
        /// </summary>
        public int LinesPerLevel = 10;
        /// <summary>
        /// The level progression
        /// </summary>
        public bool LevelProgression = true;
        /// <summary>
        /// The goal lines
        /// </summary>
        public int GoalLines = 0;
        /// <summary>
        /// The time limit seconds
        /// </summary>
        public double TimeLimitSeconds = 0.0;
        /// <summary>
        /// The piece limit
        /// </summary>
        public int PieceLimit = 0;
        /// <summary>
        /// The hold enabled
        /// </summary>
        public bool HoldEnabled = true;
        /// <summary>
        /// The ghost enabled
        /// </summary>
        public bool GhostEnabled = true;
        /// <summary>
        /// The ghost opacity
        /// </summary>
        public double GhostOpacity = 0.35;
        /// <summary>
        /// The modern
        /// </summary>
        public ScoringStyle Scoring = ScoringStyle.Modern;
        /// <summary>
        /// The srs
        /// </summary>
        public RotationRule Rotation = RotationRule.SRS;
        /// <summary>
        /// The lock delay
        /// </summary>
        public double LockDelay = 0.5;
        /// <summary>
        /// The max lock resets
        /// </summary>
        public int MaxLockResets = 15;
        /// <summary>
        /// The next count
        /// </summary>
        public int NextCount = 5;
        /// <summary>
        /// The das seconds
        /// </summary>
        public double DasSeconds = 0.167;
        /// <summary>
        /// The arr seconds
        /// </summary>
        public double ArrSeconds = 0.033;
        /// <summary>
        /// The soft drop score per cell
        /// </summary>
        public int SoftDropScorePerCell = 1;
        /// <summary>
        /// The hard drop score per cell
        /// </summary>
        public int HardDropScorePerCell = 2;
        /// <summary>
        /// The seed
        /// </summary>
        public ulong? Seed;
        /// <summary>
        /// The challenge
        /// </summary>
        public TetrisChallengeDefinition Challenge;
        /// <summary>
        /// The fixed piece sequence
        /// </summary>
        public TetrominoType[] FixedPieceSequence;

        /// <summary>
        /// Clones this instance
        /// </summary>
        /// <returns>The tetris game options</returns>
        public TetrisGameOptions Clone()
        {
            return new TetrisGameOptions
            {
                Mode = Mode, StartLevel = StartLevel, GravityScale = GravityScale, LinesPerLevel = LinesPerLevel,
                LevelProgression = LevelProgression, GoalLines = GoalLines, TimeLimitSeconds = TimeLimitSeconds,
                PieceLimit = PieceLimit, HoldEnabled = HoldEnabled, GhostEnabled = GhostEnabled, GhostOpacity = GhostOpacity,
                Scoring = Scoring, Rotation = Rotation, LockDelay = LockDelay, MaxLockResets = MaxLockResets, NextCount = NextCount,
                DasSeconds = DasSeconds, ArrSeconds = ArrSeconds, SoftDropScorePerCell = SoftDropScorePerCell,
                HardDropScorePerCell = HardDropScorePerCell, Seed = Seed, Challenge = Challenge != null ? Challenge.Clone() : null,
                FixedPieceSequence = FixedPieceSequence != null ? (TetrominoType[])FixedPieceSequence.Clone() : null
            };
        }
    }
}
