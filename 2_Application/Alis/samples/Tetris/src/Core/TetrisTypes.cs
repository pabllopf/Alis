// --------------------------------------------------------------------------
//  File:TetrisTypes.cs
//  Alis: TETRIS BLOCK MASTER - core enums, options, events and value types
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Tetris
{
    public enum TetrominoType { I = 0, O = 1, T = 2, S = 3, Z = 4, J = 5, L = 6 }

    public enum RotationState { Spawn = 0, Right = 1, Two = 2, Left = 3 }

    public enum GameMode { Marathon = 0, Sprint40 = 1, Ultra = 2, Survival = 3, Master = 4, Custom = 5, Challenge = 6 }

    public enum TetrisGameState { Playing = 0, GameOver = 1, Completed = 2 }

    public enum ScoringStyle { Classic, Modern }

    public enum RotationRule { SRS, Simple }

    public enum TSpinKind { None, Mini, Full }

    public enum VisualTheme { Classic = 0, Modern = 1, Neon = 2, Retro = 3, Minimal = 4, HighContrast = 5 }

    public enum BlockStyle { Beveled = 0, Flat = 1, Glow = 2 }

    public enum BoardSizeOption { Compact = 0, Normal = 1, Large = 2 }

    public enum TetrisAction
    {
        Left = 0, Right = 1, SoftDrop = 2, RotateClockwise = 3, RotateCounterClockwise = 4,
        HardDrop = 5, Hold = 6, Pause = 7, Count = 8
    }

    public enum GameEventType
    {
        PieceMoved, PieceRotated, PieceLocked, SoftDrop, HardDrop, Hold, LineClear, Tetris, TSpin,
        PerfectClear, LevelUp, GameOver, Completed, PieceSpawn, InvalidAction, UiTick
    }

    public struct GameEvent
    {
        public GameEventType Type;
        public int Points;
        public int Lines;
        public TetrominoType Piece;
        public int Combo;
        public int BackToBack;
        public TSpinKind TSpin;
        public bool PerfectClear;
        public int RowMask;
    }

    public struct Rgba
    {
        public byte R, G, B, A;
        public Rgba(int r, int g, int b, int a = 255) { R = (byte)r; G = (byte)g; B = (byte)b; A = (byte)a; }
    }

    public static class TetrominoInfo
    {
        public static readonly TetrominoType[] AllTypes = { TetrominoType.I, TetrominoType.O, TetrominoType.T, TetrominoType.S, TetrominoType.Z, TetrominoType.J, TetrominoType.L };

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
        public GameMode Mode = GameMode.Marathon;
        public int StartLevel = 1;
        /// <summary>Multiplier applied to seconds per row: 1.0 is standard and values below 1.0 fall faster.</summary>
        public double GravityScale = 1.0;
        public int LinesPerLevel = 10;
        public bool LevelProgression = true;
        public int GoalLines = 0;
        public double TimeLimitSeconds = 0.0;
        public int PieceLimit = 0;
        public bool HoldEnabled = true;
        public bool GhostEnabled = true;
        public double GhostOpacity = 0.35;
        public ScoringStyle Scoring = ScoringStyle.Modern;
        public RotationRule Rotation = RotationRule.SRS;
        public double LockDelay = 0.5;
        public int MaxLockResets = 15;
        public int NextCount = 5;
        public double DasSeconds = 0.167;
        public double ArrSeconds = 0.033;
        public int SoftDropScorePerCell = 1;
        public int HardDropScorePerCell = 2;
        public ulong? Seed;
        public TetrisChallengeDefinition Challenge;
        public TetrominoType[] FixedPieceSequence;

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
