// --------------------------------------------------------------------------
//  File:MinesweeperTypes.cs
//  Alis: MINESWEEPER EVOLUTION - core enums, board configuration and result models
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Minesweeper
{
    /// <summary>Visual/logical difficulty presets. Custom is used only for user-defined boards.</summary>
    public enum DifficultyLevel { Beginner = 0, Intermediate = 1, Expert = 2, Master = 3, Insane = 4, Custom = 5 }

    /// <summary>Independent game modes.</summary>
    public enum GameMode { Classic = 0, TimeAttack = 1, Survival = 2, Hardcore = 3, DailyChallenge = 4, Custom = 5 }

    /// <summary>Board lifecycle.</summary>
    public enum BoardStatus { Ready = 0, Playing = 1, Won = 2, Lost = 3 }

    /// <summary>Why a board ended in defeat.</summary>
    public enum LossReason { None = 0, Mine = 1, Timeout = 2, Abandoned = 3 }

    /// <summary>Player mark on a hidden cell.</summary>
    public enum MarkState : byte { None = 0, Flag = 1, Question = 2 }

    /// <summary>Visual themes.</summary>
    public enum VisualTheme { Classic = 0, Modern = 1, Dark = 2, Neon = 3, Retro = 4, HighContrast = 5 }

    /// <summary>Configurable board cell size (logical pixels before zoom).</summary>
    public enum CellSizeOption { Compact = 0, Normal = 1, Large = 2 }

    /// <summary>Simple RGBA color used by theme definitions independent of rendering.</summary>
    public struct Rgba
    {
        public byte R, G, B, A;
        public Rgba(int r, int g, int b, int a = 255) { R = (byte)r; G = (byte)g; B = (byte)b; A = (byte)a; }
        public Rgba WithAlpha(int alpha) => new Rgba(R, G, B, alpha);
    }

    /// <summary>Complete board generation and rules configuration.</summary>
    public sealed class BoardConfig
    {
        public int Width = 9;
        public int Height = 9;
        public int Mines = 10;
        public bool ProtectNeighbors = true;
        public bool AllowQuestionMarks = true;
        public bool NoGuessing = false;

        public int CellCount => Width * Height;
        public double Density => CellCount <= 0 ? 0.0 : (double)Mines / CellCount;
        public string Signature => Width + "x" + Height + "/" + Mines;

        public BoardConfig Clone() => new BoardConfig
        {
            Width = Width, Height = Height, Mines = Mines, ProtectNeighbors = ProtectNeighbors,
            AllowQuestionMarks = AllowQuestionMarks, NoGuessing = NoGuessing
        };

        /// <summary>Validates dimensions, mine count and generation feasibility.</summary>
        public bool Validate(out string error)
        {
            error = string.Empty;
            if (Width < 2 || Width > 60) { error = "Width must be between 2 and 60."; return false; }
            if (Height < 2 || Height > 40) { error = "Height must be between 2 and 40."; return false; }
            if (CellCount > 2400) { error = "Board area cannot exceed 2400 cells."; return false; }
            if (Mines < 0) { error = "Mine count cannot be negative."; return false; }
            if (Mines > CellCount - 1) { error = "At least one safe cell must remain (mines <= cells - 1)."; return false; }
            return true;
        }

        public bool EqualsConfig(BoardConfig other)
        {
            return other != null && Width == other.Width && Height == other.Height && Mines == other.Mines &&
                   ProtectNeighbors == other.ProtectNeighbors && AllowQuestionMarks == other.AllowQuestionMarks && NoGuessing == other.NoGuessing;
        }
    }

    /// <summary>Predefined difficulty definition.</summary>
    public sealed class DifficultyDefinition
    {
        public DifficultyLevel Level;
        public string Name = string.Empty;
        public string ShortName = string.Empty;
        public int Width;
        public int Height;
        public int Mines;
        public int TimeAttackSeconds;
        public int ParTimeSeconds;
        public string Description = string.Empty;
        public double Density => Width * Height <= 0 ? 0.0 : (double)Mines / (Width * Height);

        public BoardConfig ToConfig() => new BoardConfig { Width = Width, Height = Height, Mines = Mines, ProtectNeighbors = true, AllowQuestionMarks = true };

        public override string ToString() => Name + " (" + Width + "x" + Height + ", " + Mines + " mines)";
    }

    /// <summary>One recorded reveal result for animations and tests.</summary>
    public sealed class MoveResult
    {
        public bool Changed;
        public bool Won;
        public bool Lost;
        public int TriggeredMine = -1;
        public int ChordOpened;
        public readonly List<int> Revealed = new List<int>();
        public BoardStatus Status;
        public LossReason Reason;

        public static MoveResult NoChange(BoardStatus status, LossReason reason = LossReason.None) =>
            new MoveResult { Status = status, Reason = reason };
    }

    /// <summary>Result of cycling a mark.</summary>
    public struct MarkChange
    {
        public bool Changed;
        public MarkState OldMark;
        public MarkState NewMark;
    }

    /// <summary>Final session result used by statistics and achievements.</summary>
    public sealed class SessionOutcome
    {
        public GameMode Mode;
        public DifficultyLevel Difficulty;
        public string BoardLabel = string.Empty;
        public string ModeLabel = string.Empty;
        public bool Won;
        public LossReason Reason;
        public double TimeSeconds;
        public int Mines;
        public int Width;
        public int Height;
        public int FlagsPlaced;
        public int Mistakes;
        public int HintsUsed;
        public int IncorrectFlags;
        public int WrongFlagPlacements;
        public int CorrectFlags;
        public bool Perfect;
        public bool NoGuessProven;
        public bool UsedNoGuessing;
        public int SurvivalLevel;
        public int LevelsCleared;
        public string DailyKey = string.Empty;
        public ulong Seed;
        public bool SpeedDemonEligible;
    }
}

namespace Alis.Sample.Minesweeper
{
    /// <summary>Result of one player action at session level, including Survival level transitions.</summary>
    public sealed class TurnResult
    {
        public bool Changed;
        public bool Won;
        public bool Lost;
        public bool LevelCleared;
        public int CompletedLevel;
        public int TriggeredMine = -1;
        public int ChordOpened;
        public readonly List<int> Revealed = new List<int>();
        public BoardStatus Status;
        public LossReason Reason;

        public static TurnResult NoChange(BoardStatus status, LossReason reason = LossReason.None) =>
            new TurnResult { Status = status, Reason = reason };
    }

    /// <summary>Exact resumable state for an interrupted game.</summary>
    public sealed class SessionSnapshot
    {
        public GameMode Mode;
        public DifficultyLevel Difficulty;
        public BoardConfig BaseConfig = new BoardConfig();
        public BoardConfig Config = new BoardConfig();
        public ulong Seed;
        public string DailyKey = string.Empty;
        public int SurvivalLevel = 1;
        public int LevelsCleared;
        public double ElapsedSeconds;
        public double TimeRemaining;
        public double PenaltySeconds;
        public bool HasTimeLimit;
        public int HintsUsed;
        public int HintPenaltySeconds;
        public int FlagsPlacedTotal;
        public int WrongFlagPlacements;
        public int Mistakes;
        public bool Generated;
        public BoardStatus Status;
        public LossReason Reason;
        public int DetonatedIndex = -1;
        public int FirstRevealIndex = -1;
        public string MineBits = string.Empty;
        public string RevealedBits = string.Empty;
        public string MarkDigits = string.Empty;
        public bool NoGuessProven;
        public int NoGuessAttempts;
    }
}
