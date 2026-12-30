// --------------------------------------------------------------------------
//  File:ChessTypes.cs
//  Alis: GRANDMASTER CHESS - core piece, move, result and configuration types
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.GrandmasterChess
{
    /// <summary>Color of a chess piece or side to move.</summary>
    public enum PieceColor { /// <summary>
/// The none piece color
/// </summary>
None = 0, /// <summary>
/// The white piece color
/// </summary>
White = 1, /// <summary>
/// The black piece color
/// </summary>
Black = 2 }

    /// <summary>Type of a chess piece.</summary>
    public enum PieceType { /// <summary>
/// The none piece type
/// </summary>
None = 0, /// <summary>
/// The pawn piece type
/// </summary>
Pawn = 1, /// <summary>
/// The knight piece type
/// </summary>
Knight = 2, /// <summary>
/// The bishop piece type
/// </summary>
Bishop = 3, /// <summary>
/// The rook piece type
/// </summary>
Rook = 4, /// <summary>
/// The queen piece type
/// </summary>
Queen = 5, /// <summary>
/// The king piece type
/// </summary>
King = 6 }

    /// <summary>Special properties of a move.</summary>
    [Flags]
    public enum MoveFlags
    {
        /// <summary>
        /// The none move flags
        /// </summary>
        None = 0,
        /// <summary>
        /// The capture move flags
        /// </summary>
        Capture = 1,
        /// <summary>
        /// The en passant move flags
        /// </summary>
        EnPassant = 2,
        /// <summary>
        /// The castle king side move flags
        /// </summary>
        CastleKingSide = 4,
        /// <summary>
        /// The castle queen side move flags
        /// </summary>
        CastleQueenSide = 8,
        /// <summary>
        /// The double pawn push move flags
        /// </summary>
        DoublePawnPush = 16,
        /// <summary>
        /// The promotion move flags
        /// </summary>
        Promotion = 32
    }

    /// <summary>Immutable board occupant.</summary>
    public readonly struct Piece : IEquatable<Piece>
    {
        /// <summary>
        /// The type
        /// </summary>
        public readonly PieceType Type;
        /// <summary>
        /// The color
        /// </summary>
        public readonly PieceColor Color;

        /// <summary>
        /// Initializes a new instance of the <see cref="Piece"/> class
        /// </summary>
        /// <param name="type">The type</param>
        /// <param name="color">The color</param>
        public Piece(PieceType type, PieceColor color) { Type = type; Color = color; }

        /// <summary>
        /// Gets the value of the none
        /// </summary>
        public static Piece None => new Piece(PieceType.None, PieceColor.None);
        /// <summary>
        /// Gets the value of the is none
        /// </summary>
        public bool IsNone => Type == PieceType.None || Color == PieceColor.None;
        /// <summary>
        /// Ises the color
        /// </summary>
        /// <param name="color">The color</param>
        /// <param name="type">The type</param>
        /// <returns>The bool</returns>
        public bool Is(PieceColor color, PieceType type) => Color == color && Type == type;

        /// <summary>
        /// Returns the char
        /// </summary>
        /// <returns>The char</returns>
        public char ToChar()
        {
            if (IsNone) return '.';
            char c;
            switch (Type)
            {
                case PieceType.Knight: c = 'n'; break;
                case PieceType.Bishop: c = 'b'; break;
                case PieceType.Rook: c = 'r'; break;
                case PieceType.Queen: c = 'q'; break;
                case PieceType.King: c = 'k'; break;
                default: c = 'p'; break;
            }
            return Color == PieceColor.White ? char.ToUpperInvariant(c) : c;
        }

        /// <summary>
        /// Tries the from char using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="piece">The piece</param>
        /// <returns>The bool</returns>
        public static bool TryFromChar(char c, out Piece piece)
        {
            PieceColor color = char.IsUpper(c) ? PieceColor.White : PieceColor.Black;
            switch (char.ToLowerInvariant(c))
            {
                case 'p': piece = new Piece(PieceType.Pawn, color); return true;
                case 'n': piece = new Piece(PieceType.Knight, color); return true;
                case 'b': piece = new Piece(PieceType.Bishop, color); return true;
                case 'r': piece = new Piece(PieceType.Rook, color); return true;
                case 'q': piece = new Piece(PieceType.Queen, color); return true;
                case 'k': piece = new Piece(PieceType.King, color); return true;
                default: piece = None; return false;
            }
        }

        /// <summary>
        /// Sprites the name
        /// </summary>
        /// <returns>The string</returns>
        public string SpriteName()
        {
            if (IsNone) return string.Empty;
            string c = Color == PieceColor.White ? "white" : "black";
            string t;
            switch (Type)
            {
                case PieceType.Knight: t = "knight"; break;
                case PieceType.Bishop: t = "bishop"; break;
                case PieceType.Rook: t = "rook"; break;
                case PieceType.Queen: t = "queen"; break;
                case PieceType.King: t = "king"; break;
                default: t = "pawn"; break;
            }
            return "Pieces/" + c + "_" + t + ".bmp";
        }

        /// <summary>
        /// Equalses the other
        /// </summary>
        /// <param name="other">The other</param>
        /// <returns>The bool</returns>
        public bool Equals(Piece other) => Type == other.Type && Color == other.Color;
        /// <summary>
        /// Equalses the obj
        /// </summary>
        /// <param name="obj">The obj</param>
        /// <returns>The bool</returns>
        public override bool Equals(object obj) => obj is Piece p && Equals(p);
        /// <summary>
        /// Gets the hash code
        /// </summary>
        /// <returns>The int</returns>
        public override int GetHashCode() => ((int)Type * 3) + (int)Color;
        /// <summary>
        /// Returns the string
        /// </summary>
        /// <returns>The string</returns>
        public override string ToString() => ToChar().ToString();
    }

    /// <summary>A complete chess move, including promotion and special flags.</summary>
    public readonly struct ChessMove : IEquatable<ChessMove>
    {
        /// <summary>
        /// The from
        /// </summary>
        public readonly int From;
        /// <summary>
        /// The to
        /// </summary>
        public readonly int To;
        /// <summary>
        /// The promotion
        /// </summary>
        public readonly PieceType Promotion;
        /// <summary>
        /// The flags
        /// </summary>
        public readonly MoveFlags Flags;

        /// <summary>
        /// Initializes a new instance of the <see cref="ChessMove"/> class
        /// </summary>
        /// <param name="from">The from</param>
        /// <param name="to">The to</param>
        /// <param name="promotion">The promotion</param>
        /// <param name="flags">The flags</param>
        public ChessMove(int from, int to, PieceType promotion = PieceType.None, MoveFlags flags = MoveFlags.None)
        {
            From = from; To = to; Promotion = promotion; Flags = flags;
        }

        /// <summary>
        /// Gets the value of the is capture
        /// </summary>
        public bool IsCapture => (Flags & MoveFlags.Capture) != 0;
        /// <summary>
        /// Gets the value of the is promotion
        /// </summary>
        public bool IsPromotion => (Flags & MoveFlags.Promotion) != 0;
        /// <summary>
        /// Gets the value of the is en passant
        /// </summary>
        public bool IsEnPassant => (Flags & MoveFlags.EnPassant) != 0;
        /// <summary>
        /// Gets the value of the is castle
        /// </summary>
        public bool IsCastle => (Flags & (MoveFlags.CastleKingSide | MoveFlags.CastleQueenSide)) != 0;

        /// <summary>
        /// Squares the name using the specified square
        /// </summary>
        /// <param name="square">The square</param>
        /// <returns>The string</returns>
        public static string SquareName(int square)
        {
            if (square < 0 || square > 63) return "-";
            return ((char)('a' + (square & 7))).ToString() + (8 - (square >> 3));
        }

        /// <summary>
        /// Parses the square using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <returns>The int</returns>
        public static int ParseSquare(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || text.Length < 2) return -1;
            char f = text[0], r = text[1];
            if (f < 'a' || f > 'h' || r < '1' || r > '8') return -1;
            return ((8 - (r - '0')) << 3) + (f - 'a');
        }

        /// <summary>
        /// Returns the uci
        /// </summary>
        /// <returns>The </returns>
        public string ToUci()
        {
            string s = SquareName(From) + SquareName(To);
            if (Promotion != PieceType.None)
                s += char.ToLowerInvariant(PromotionChar(Promotion)).ToString();
            return s;
        }

        /// <summary>
        /// Promotions the char using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The char</returns>
        public static char PromotionChar(PieceType type)
        {
            switch (type)
            {
                case PieceType.Queen: return 'Q';
                case PieceType.Rook: return 'R';
                case PieceType.Bishop: return 'B';
                case PieceType.Knight: return 'N';
                default: return '\0';
            }
        }

        /// <summary>
        /// Tries the parse promotion using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="type">The type</param>
        /// <returns>The bool</returns>
        public static bool TryParsePromotion(char c, out PieceType type)
        {
            switch (char.ToUpperInvariant(c))
            {
                case 'Q': type = PieceType.Queen; return true;
                case 'R': type = PieceType.Rook; return true;
                case 'B': type = PieceType.Bishop; return true;
                case 'N': type = PieceType.Knight; return true;
                default: type = PieceType.None; return false;
            }
        }

        /// <summary>
        /// Tries the parse uci using the specified uci
        /// </summary>
        /// <param name="uci">The uci</param>
        /// <param name="move">The move</param>
        /// <returns>The bool</returns>
        public static bool TryParseUci(string uci, out ChessMove move)
        {
            move = default(ChessMove);
            if (string.IsNullOrWhiteSpace(uci) || uci.Length < 4) return false;
            int from = ParseSquare(uci.Substring(0, 2));
            int to = ParseSquare(uci.Substring(2, 2));
            if (from < 0 || to < 0) return false;
            PieceType promo = PieceType.None;
            if (uci.Length >= 5 && !TryParsePromotion(uci[4], out promo)) return false;
            move = new ChessMove(from, to, promo);
            return true;
        }

        /// <summary>
        /// Equalses the other
        /// </summary>
        /// <param name="other">The other</param>
        /// <returns>The bool</returns>
        public bool Equals(ChessMove other) => From == other.From && To == other.To && Promotion == other.Promotion && Flags == other.Flags;
        /// <summary>
        /// Equalses the obj
        /// </summary>
        /// <param name="obj">The obj</param>
        /// <returns>The bool</returns>
        public override bool Equals(object obj) => obj is ChessMove m && Equals(m);
        /// <summary>
        /// Gets the hash code
        /// </summary>
        /// <returns>The int</returns>
        public override int GetHashCode() => (From * 397) ^ (To * 31) ^ (int)Promotion ^ ((int)Flags << 8);
        /// <summary>
        /// Returns the string
        /// </summary>
        /// <returns>The string</returns>
        public override string ToString() => ToUci();
    }

    /// <summary>Reason a game ended or can be claimed.</summary>
    public enum TerminationReason
    {
        /// <summary>
        /// The none termination reason
        /// </summary>
        None, /// <summary>
/// The checkmate termination reason
/// </summary>
Checkmate, /// <summary>
/// The stalemate termination reason
/// </summary>
Stalemate, /// <summary>
/// The insufficient material termination reason
/// </summary>
InsufficientMaterial, /// <summary>
/// The fifty move claim termination reason
/// </summary>
FiftyMoveClaim, /// <summary>
/// The seventy five move termination reason
/// </summary>
SeventyFiveMove,
        /// <summary>
        /// The threefold claim termination reason
        /// </summary>
        ThreefoldClaim, /// <summary>
/// The fivefold repetition termination reason
/// </summary>
FivefoldRepetition, /// <summary>
/// The timeout termination reason
/// </summary>
Timeout, /// <summary>
/// The resignation termination reason
/// </summary>
Resignation, /// <summary>
/// The agreement termination reason
/// </summary>
Agreement, /// <summary>
/// The abandoned termination reason
/// </summary>
Abandoned
    }

    /// <summary>Evaluated state of a chess game.</summary>
    public sealed class GameStatus
    {
        /// <summary>
        /// The ongoing
        /// </summary>
        public GameResultKind Result = GameResultKind.Ongoing;
        /// <summary>
        /// The none
        /// </summary>
        public TerminationReason Reason = TerminationReason.None;
        /// <summary>
        /// The is check
        /// </summary>
        public bool IsCheck;
        /// <summary>
        /// The is checkmate
        /// </summary>
        public bool IsCheckmate;
        /// <summary>
        /// The is stalemate
        /// </summary>
        public bool IsStalemate;
        /// <summary>
        /// Gets the value of the is ongoing
        /// </summary>
        public bool IsOngoing => Result == GameResultKind.Ongoing;
        /// <summary>
        /// Gets the value of the is draw
        /// </summary>
        public bool IsDraw => Result == GameResultKind.Draw;
        /// <summary>
        /// Gets the value of the is over
        /// </summary>
        public bool IsOver => Result != GameResultKind.Ongoing;

        /// <summary>
        /// Results the text
        /// </summary>
        /// <returns>The string</returns>
        public string ResultText()
        {
            switch (Result)
            {
                case GameResultKind.WhiteWins: return "1-0";
                case GameResultKind.BlackWins: return "0-1";
                case GameResultKind.Draw: return "1/2-1/2";
                default: return "*";
            }
        }
    }

    /// <summary>
    /// The game result kind enum
    /// </summary>
    public enum GameResultKind { /// <summary>
/// The ongoing game result kind
/// </summary>
Ongoing, /// <summary>
/// The white wins game result kind
/// </summary>
WhiteWins, /// <summary>
/// The black wins game result kind
/// </summary>
BlackWins, /// <summary>
/// The draw game result kind
/// </summary>
Draw }

    /// <summary>
    /// The game mode enum
    /// </summary>
    public enum GameMode { /// <summary>
/// The vs ai game mode
/// </summary>
VsAI, /// <summary>
/// The local game mode
/// </summary>
Local, /// <summary>
/// The analysis game mode
/// </summary>
Analysis, /// <summary>
/// The free play game mode
/// </summary>
FreePlay, /// <summary>
/// The puzzle game mode
/// </summary>
Puzzle, /// <summary>
/// The training game mode
/// </summary>
Training, /// <summary>
/// The opening game mode
/// </summary>
Opening }

    /// <summary>
    /// The difficulty level enum
    /// </summary>
    public enum DifficultyLevel { /// <summary>
/// The beginner difficulty level
/// </summary>
Beginner = 1, /// <summary>
/// The easy difficulty level
/// </summary>
Easy = 2, /// <summary>
/// The normal difficulty level
/// </summary>
Normal = 3, /// <summary>
/// The hard difficulty level
/// </summary>
Hard = 4, /// <summary>
/// The expert difficulty level
/// </summary>
Expert = 5, /// <summary>
/// The master difficulty level
/// </summary>
Master = 6 }

    /// <summary>
    /// The bot theme enum
    /// </summary>
    public enum BotTheme { /// <summary>
/// The classic wood bot theme
/// </summary>
ClassicWood, /// <summary>
/// The marble bot theme
/// </summary>
Marble, /// <summary>
/// The dark tournament bot theme
/// </summary>
DarkTournament, /// <summary>
/// The modern blue bot theme
/// </summary>
ModernBlue, /// <summary>
/// The emerald bot theme
/// </summary>
Emerald, /// <summary>
/// The royal gold bot theme
/// </summary>
RoyalGold }

    /// <summary>
    /// The time control kind enum
    /// </summary>
    public enum TimeControlKind { /// <summary>
/// The no clock time control kind
/// </summary>
NoClock, /// <summary>
/// The bullet time control kind
/// </summary>
Bullet, /// <summary>
/// The blitz time control kind
/// </summary>
Blitz, /// <summary>
/// The rapid time control kind
/// </summary>
Rapid, /// <summary>
/// The classical time control kind
/// </summary>
Classical, /// <summary>
/// The custom time control kind
/// </summary>
Custom }

    /// <summary>Time control configuration in seconds.</summary>
    public sealed class TimeControl
    {
        /// <summary>
        /// The no clock
        /// </summary>
        public TimeControlKind Kind = TimeControlKind.NoClock;
        /// <summary>
        /// The name
        /// </summary>
        public string Name = "No clock";
        /// <summary>
        /// The initial seconds
        /// </summary>
        public int InitialSeconds = 300;
        /// <summary>
        /// The increment seconds
        /// </summary>
        public int IncrementSeconds;

        /// <summary>
        /// Nones
        /// </summary>
        /// <returns>The time control</returns>
        public static TimeControl None() => new TimeControl { Kind = TimeControlKind.NoClock, Name = "No clock", InitialSeconds = 0, IncrementSeconds = 0 };
        /// <summary>
        /// Presets the kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="name">The name</param>
        /// <param name="seconds">The seconds</param>
        /// <param name="increment">The increment</param>
        /// <returns>The time control</returns>
        public static TimeControl Preset(TimeControlKind kind, string name, int seconds, int increment) =>
            new TimeControl { Kind = kind, Name = name, InitialSeconds = seconds, IncrementSeconds = increment };
        /// <summary>
        /// Returns the string
        /// </summary>
        /// <returns>The string</returns>
        public override string ToString() => InitialSeconds <= 0 ? Name : InitialSeconds / 60 + "+" + IncrementSeconds + " " + Name;
    }

    /// <summary>Result metadata attached to a finished game.</summary>
    public sealed class GameOutcome
    {
        /// <summary>
        /// The result
        /// </summary>
        public GameResultKind Result;
        /// <summary>
        /// The reason
        /// </summary>
        public TerminationReason Reason;
        /// <summary>
        /// The empty
        /// </summary>
        public string WinnerName = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Summary = string.Empty;
        /// <summary>
        /// The plies
        /// </summary>
        public int Plies;
        /// <summary>
        /// The duration seconds
        /// </summary>
        public float DurationSeconds;
        /// <summary>
        /// The player won
        /// </summary>
        public bool PlayerWon;
        /// <summary>
        /// The rating before
        /// </summary>
        public int RatingBefore;
        /// <summary>
        /// The rating after
        /// </summary>
        public int RatingAfter;
    }

    /// <summary>Per-side captured material and move data.</summary>
    public sealed class CapturedSet
    {
        /// <summary>
        /// The piece type
        /// </summary>
        public readonly List<PieceType> Pieces = new List<PieceType>();
        /// <summary>
        /// Materials the value
        /// </summary>
        /// <returns>The </returns>
        public int MaterialValue()
        {
            int v = 0;
            foreach (PieceType p in Pieces) v += PieceValues.Value(p);
            return v;
        }
    }

    /// <summary>
    /// The piece values class
    /// </summary>
    public static class PieceValues
    {
        /// <summary>
        /// Values the type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The int</returns>
        public static int Value(PieceType type)
        {
            switch (type)
            {
                case PieceType.Pawn: return 100;
                case PieceType.Knight: return 320;
                case PieceType.Bishop: return 330;
                case PieceType.Rook: return 500;
                case PieceType.Queen: return 900;
                case PieceType.King: return 20000;
                default: return 0;
            }
        }
    }
}
