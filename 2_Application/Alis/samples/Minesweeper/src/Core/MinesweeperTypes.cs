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
    public enum DifficultyLevel { /// <summary>
/// The beginner difficulty level
/// </summary>
Beginner = 0, /// <summary>
/// The intermediate difficulty level
/// </summary>
Intermediate = 1, /// <summary>
/// The expert difficulty level
/// </summary>
Expert = 2, /// <summary>
/// The master difficulty level
/// </summary>
Master = 3, /// <summary>
/// The insane difficulty level
/// </summary>
Insane = 4, /// <summary>
/// The custom difficulty level
/// </summary>
Custom = 5 }

    /// <summary>Independent game modes.</summary>
    public enum GameMode { /// <summary>
/// The classic game mode
/// </summary>
Classic = 0, /// <summary>
/// The time attack game mode
/// </summary>
TimeAttack = 1, /// <summary>
/// The survival game mode
/// </summary>
Survival = 2, /// <summary>
/// The hardcore game mode
/// </summary>
Hardcore = 3, /// <summary>
/// The daily challenge game mode
/// </summary>
DailyChallenge = 4, /// <summary>
/// The custom game mode
/// </summary>
Custom = 5 }

    /// <summary>Board lifecycle.</summary>
    public enum BoardStatus { /// <summary>
/// The ready board status
/// </summary>
Ready = 0, /// <summary>
/// The playing board status
/// </summary>
Playing = 1, /// <summary>
/// The won board status
/// </summary>
Won = 2, /// <summary>
/// The lost board status
/// </summary>
Lost = 3 }

    /// <summary>Why a board ended in defeat.</summary>
    public enum LossReason { /// <summary>
/// The none loss reason
/// </summary>
None = 0, /// <summary>
/// The mine loss reason
/// </summary>
Mine = 1, /// <summary>
/// The timeout loss reason
/// </summary>
Timeout = 2, /// <summary>
/// The abandoned loss reason
/// </summary>
Abandoned = 3 }

    /// <summary>Player mark on a hidden cell.</summary>
    public enum MarkState : byte { /// <summary>
/// The none mark state
/// </summary>
None = 0, /// <summary>
/// The flag mark state
/// </summary>
Flag = 1, /// <summary>
/// The question mark state
/// </summary>
Question = 2 }

    /// <summary>Visual themes.</summary>
    public enum VisualTheme { /// <summary>
/// The classic visual theme
/// </summary>
Classic = 0, /// <summary>
/// The modern visual theme
/// </summary>
Modern = 1, /// <summary>
/// The dark visual theme
/// </summary>
Dark = 2, /// <summary>
/// The neon visual theme
/// </summary>
Neon = 3, /// <summary>
/// The retro visual theme
/// </summary>
Retro = 4, /// <summary>
/// The high contrast visual theme
/// </summary>
HighContrast = 5 }

    /// <summary>Configurable board cell size (logical pixels before zoom).</summary>
    public enum CellSizeOption { /// <summary>
/// The compact cell size option
/// </summary>
Compact = 0, /// <summary>
/// The normal cell size option
/// </summary>
Normal = 1, /// <summary>
/// The large cell size option
/// </summary>
Large = 2 }

    /// <summary>Simple RGBA color used by theme definitions independent of rendering.</summary>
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
        /// <summary>
        /// Adds the alpha using the specified alpha
        /// </summary>
        /// <param name="alpha">The alpha</param>
        /// <returns>The rgba</returns>
        public Rgba WithAlpha(int alpha) => new Rgba(R, G, B, alpha);
    }

    /// <summary>Complete board generation and rules configuration.</summary>
    public sealed class BoardConfig
    {
        /// <summary>
        /// The width
        /// </summary>
        public int Width = 9;
        /// <summary>
        /// The height
        /// </summary>
        public int Height = 9;
        /// <summary>
        /// The mines
        /// </summary>
        public int Mines = 10;
        /// <summary>
        /// The protect neighbors
        /// </summary>
        public bool ProtectNeighbors = true;
        /// <summary>
        /// The allow question marks
        /// </summary>
        public bool AllowQuestionMarks = true;
        /// <summary>
        /// The no guessing
        /// </summary>
        public bool NoGuessing = false;

        /// <summary>
        /// Gets the value of the cell count
        /// </summary>
        public int CellCount => Width * Height;
        /// <summary>
        /// Gets the value of the density
        /// </summary>
        public double Density => CellCount <= 0 ? 0.0 : (double)Mines / CellCount;
        /// <summary>
        /// Gets the value of the signature
        /// </summary>
        public string Signature => Width + "x" + Height + "/" + Mines;

        /// <summary>
        /// Clones this instance
        /// </summary>
        /// <returns>The board config</returns>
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

        /// <summary>
        /// Equalses the config using the specified other
        /// </summary>
        /// <param name="other">The other</param>
        /// <returns>The bool</returns>
        public bool EqualsConfig(BoardConfig other)
        {
            return other != null && Width == other.Width && Height == other.Height && Mines == other.Mines &&
                   ProtectNeighbors == other.ProtectNeighbors && AllowQuestionMarks == other.AllowQuestionMarks && NoGuessing == other.NoGuessing;
        }
    }

    /// <summary>Predefined difficulty definition.</summary>
    public sealed class DifficultyDefinition
    {
        /// <summary>
        /// The level
        /// </summary>
        public DifficultyLevel Level;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string ShortName = string.Empty;
        /// <summary>
        /// The width
        /// </summary>
        public int Width;
        /// <summary>
        /// The height
        /// </summary>
        public int Height;
        /// <summary>
        /// The mines
        /// </summary>
        public int Mines;
        /// <summary>
        /// The time attack seconds
        /// </summary>
        public int TimeAttackSeconds;
        /// <summary>
        /// The par time seconds
        /// </summary>
        public int ParTimeSeconds;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// Gets the value of the density
        /// </summary>
        public double Density => Width * Height <= 0 ? 0.0 : (double)Mines / (Width * Height);

        /// <summary>
        /// Returns the config
        /// </summary>
        /// <returns>The board config</returns>
        public BoardConfig ToConfig() => new BoardConfig { Width = Width, Height = Height, Mines = Mines, ProtectNeighbors = true, AllowQuestionMarks = true };

        /// <summary>
        /// Returns the string
        /// </summary>
        /// <returns>The string</returns>
        public override string ToString() => Name + " (" + Width + "x" + Height + ", " + Mines + " mines)";
    }

    /// <summary>One recorded reveal result for animations and tests.</summary>
    public sealed class MoveResult
    {
        /// <summary>
        /// The changed
        /// </summary>
        public bool Changed;
        /// <summary>
        /// The won
        /// </summary>
        public bool Won;
        /// <summary>
        /// The lost
        /// </summary>
        public bool Lost;
        /// <summary>
        /// The triggered mine
        /// </summary>
        public int TriggeredMine = -1;
        /// <summary>
        /// The chord opened
        /// </summary>
        public int ChordOpened;
        /// <summary>
        /// The list
        /// </summary>
        public readonly List<int> Revealed = new List<int>();
        /// <summary>
        /// The status
        /// </summary>
        public BoardStatus Status;
        /// <summary>
        /// The reason
        /// </summary>
        public LossReason Reason;

        /// <summary>
        /// Noes the change using the specified status
        /// </summary>
        /// <param name="status">The status</param>
        /// <param name="reason">The reason</param>
        /// <returns>The move result</returns>
        public static MoveResult NoChange(BoardStatus status, LossReason reason = LossReason.None) =>
            new MoveResult { Status = status, Reason = reason };
    }

    /// <summary>Result of cycling a mark.</summary>
    public struct MarkChange
    {
        /// <summary>
        /// The changed
        /// </summary>
        public bool Changed;
        /// <summary>
        /// The old mark
        /// </summary>
        public MarkState OldMark;
        /// <summary>
        /// The new mark
        /// </summary>
        public MarkState NewMark;
    }

    /// <summary>Final session result used by statistics and achievements.</summary>
    public sealed class SessionOutcome
    {
        /// <summary>
        /// The mode
        /// </summary>
        public GameMode Mode;
        /// <summary>
        /// The difficulty
        /// </summary>
        public DifficultyLevel Difficulty;
        /// <summary>
        /// The empty
        /// </summary>
        public string BoardLabel = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string ModeLabel = string.Empty;
        /// <summary>
        /// The won
        /// </summary>
        public bool Won;
        /// <summary>
        /// The reason
        /// </summary>
        public LossReason Reason;
        /// <summary>
        /// The time seconds
        /// </summary>
        public double TimeSeconds;
        /// <summary>
        /// The mines
        /// </summary>
        public int Mines;
        /// <summary>
        /// The width
        /// </summary>
        public int Width;
        /// <summary>
        /// The height
        /// </summary>
        public int Height;
        /// <summary>
        /// The flags placed
        /// </summary>
        public int FlagsPlaced;
        /// <summary>
        /// The mistakes
        /// </summary>
        public int Mistakes;
        /// <summary>
        /// The hints used
        /// </summary>
        public int HintsUsed;
        /// <summary>
        /// The incorrect flags
        /// </summary>
        public int IncorrectFlags;
        /// <summary>
        /// The wrong flag placements
        /// </summary>
        public int WrongFlagPlacements;
        /// <summary>
        /// The correct flags
        /// </summary>
        public int CorrectFlags;
        /// <summary>
        /// The perfect
        /// </summary>
        public bool Perfect;
        /// <summary>
        /// The no guess proven
        /// </summary>
        public bool NoGuessProven;
        /// <summary>
        /// The used no guessing
        /// </summary>
        public bool UsedNoGuessing;
        /// <summary>
        /// The survival level
        /// </summary>
        public int SurvivalLevel;
        /// <summary>
        /// The levels cleared
        /// </summary>
        public int LevelsCleared;
        /// <summary>
        /// The empty
        /// </summary>
        public string DailyKey = string.Empty;
        /// <summary>
        /// The seed
        /// </summary>
        public ulong Seed;
        /// <summary>
        /// The speed demon eligible
        /// </summary>
        public bool SpeedDemonEligible;
    }
}

namespace Alis.Sample.Minesweeper
{
    /// <summary>Result of one player action at session level, including Survival level transitions.</summary>
    public sealed class TurnResult
    {
        /// <summary>
        /// The changed
        /// </summary>
        public bool Changed;
        /// <summary>
        /// The won
        /// </summary>
        public bool Won;
        /// <summary>
        /// The lost
        /// </summary>
        public bool Lost;
        /// <summary>
        /// The level cleared
        /// </summary>
        public bool LevelCleared;
        /// <summary>
        /// The completed level
        /// </summary>
        public int CompletedLevel;
        /// <summary>
        /// The triggered mine
        /// </summary>
        public int TriggeredMine = -1;
        /// <summary>
        /// The chord opened
        /// </summary>
        public int ChordOpened;
        /// <summary>
        /// The list
        /// </summary>
        public readonly List<int> Revealed = new List<int>();
        /// <summary>
        /// The status
        /// </summary>
        public BoardStatus Status;
        /// <summary>
        /// The reason
        /// </summary>
        public LossReason Reason;

        /// <summary>
        /// Noes the change using the specified status
        /// </summary>
        /// <param name="status">The status</param>
        /// <param name="reason">The reason</param>
        /// <returns>The turn result</returns>
        public static TurnResult NoChange(BoardStatus status, LossReason reason = LossReason.None) =>
            new TurnResult { Status = status, Reason = reason };
    }

    /// <summary>Exact resumable state for an interrupted game.</summary>
    public sealed class SessionSnapshot
    {
        /// <summary>
        /// The mode
        /// </summary>
        public GameMode Mode;
        /// <summary>
        /// The difficulty
        /// </summary>
        public DifficultyLevel Difficulty;
        /// <summary>
        /// The board config
        /// </summary>
        public BoardConfig BaseConfig = new BoardConfig();
        /// <summary>
        /// The board config
        /// </summary>
        public BoardConfig Config = new BoardConfig();
        /// <summary>
        /// The seed
        /// </summary>
        public ulong Seed;
        /// <summary>
        /// The empty
        /// </summary>
        public string DailyKey = string.Empty;
        /// <summary>
        /// The survival level
        /// </summary>
        public int SurvivalLevel = 1;
        /// <summary>
        /// The levels cleared
        /// </summary>
        public int LevelsCleared;
        /// <summary>
        /// The elapsed seconds
        /// </summary>
        public double ElapsedSeconds;
        /// <summary>
        /// The time remaining
        /// </summary>
        public double TimeRemaining;
        /// <summary>
        /// The penalty seconds
        /// </summary>
        public double PenaltySeconds;
        /// <summary>
        /// The has time limit
        /// </summary>
        public bool HasTimeLimit;
        /// <summary>
        /// The hints used
        /// </summary>
        public int HintsUsed;
        /// <summary>
        /// The hint penalty seconds
        /// </summary>
        public int HintPenaltySeconds;
        /// <summary>
        /// The flags placed total
        /// </summary>
        public int FlagsPlacedTotal;
        /// <summary>
        /// The wrong flag placements
        /// </summary>
        public int WrongFlagPlacements;
        /// <summary>
        /// The mistakes
        /// </summary>
        public int Mistakes;
        /// <summary>
        /// The generated
        /// </summary>
        public bool Generated;
        /// <summary>
        /// The status
        /// </summary>
        public BoardStatus Status;
        /// <summary>
        /// The reason
        /// </summary>
        public LossReason Reason;
        /// <summary>
        /// The detonated index
        /// </summary>
        public int DetonatedIndex = -1;
        /// <summary>
        /// The first reveal index
        /// </summary>
        public int FirstRevealIndex = -1;
        /// <summary>
        /// The empty
        /// </summary>
        public string MineBits = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string RevealedBits = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string MarkDigits = string.Empty;
        /// <summary>
        /// The no guess proven
        /// </summary>
        public bool NoGuessProven;
        /// <summary>
        /// The no guess attempts
        /// </summary>
        public int NoGuessAttempts;
    }
}
