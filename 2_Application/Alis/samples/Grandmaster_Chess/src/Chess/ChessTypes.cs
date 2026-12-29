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
    public enum PieceColor { None = 0, White = 1, Black = 2 }

    /// <summary>Type of a chess piece.</summary>
    public enum PieceType { None = 0, Pawn = 1, Knight = 2, Bishop = 3, Rook = 4, Queen = 5, King = 6 }

    /// <summary>Special properties of a move.</summary>
    [Flags]
    public enum MoveFlags
    {
        None = 0,
        Capture = 1,
        EnPassant = 2,
        CastleKingSide = 4,
        CastleQueenSide = 8,
        DoublePawnPush = 16,
        Promotion = 32
    }

    /// <summary>Immutable board occupant.</summary>
    public readonly struct Piece : IEquatable<Piece>
    {
        public readonly PieceType Type;
        public readonly PieceColor Color;

        public Piece(PieceType type, PieceColor color) { Type = type; Color = color; }

        public static Piece None => new Piece(PieceType.None, PieceColor.None);
        public bool IsNone => Type == PieceType.None || Color == PieceColor.None;
        public bool Is(PieceColor color, PieceType type) => Color == color && Type == type;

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

        public bool Equals(Piece other) => Type == other.Type && Color == other.Color;
        public override bool Equals(object obj) => obj is Piece p && Equals(p);
        public override int GetHashCode() => ((int)Type * 3) + (int)Color;
        public override string ToString() => ToChar().ToString();
    }

    /// <summary>A complete chess move, including promotion and special flags.</summary>
    public readonly struct ChessMove : IEquatable<ChessMove>
    {
        public readonly int From;
        public readonly int To;
        public readonly PieceType Promotion;
        public readonly MoveFlags Flags;

        public ChessMove(int from, int to, PieceType promotion = PieceType.None, MoveFlags flags = MoveFlags.None)
        {
            From = from; To = to; Promotion = promotion; Flags = flags;
        }

        public bool IsCapture => (Flags & MoveFlags.Capture) != 0;
        public bool IsPromotion => (Flags & MoveFlags.Promotion) != 0;
        public bool IsEnPassant => (Flags & MoveFlags.EnPassant) != 0;
        public bool IsCastle => (Flags & (MoveFlags.CastleKingSide | MoveFlags.CastleQueenSide)) != 0;

        public static string SquareName(int square)
        {
            if (square < 0 || square > 63) return "-";
            return ((char)('a' + (square & 7))).ToString() + (8 - (square >> 3));
        }

        public static int ParseSquare(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || text.Length < 2) return -1;
            char f = text[0], r = text[1];
            if (f < 'a' || f > 'h' || r < '1' || r > '8') return -1;
            return ((8 - (r - '0')) << 3) + (f - 'a');
        }

        public string ToUci()
        {
            string s = SquareName(From) + SquareName(To);
            if (Promotion != PieceType.None)
                s += char.ToLowerInvariant(PromotionChar(Promotion)).ToString();
            return s;
        }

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

        public bool Equals(ChessMove other) => From == other.From && To == other.To && Promotion == other.Promotion && Flags == other.Flags;
        public override bool Equals(object obj) => obj is ChessMove m && Equals(m);
        public override int GetHashCode() => (From * 397) ^ (To * 31) ^ (int)Promotion ^ ((int)Flags << 8);
        public override string ToString() => ToUci();
    }

    /// <summary>Reason a game ended or can be claimed.</summary>
    public enum TerminationReason
    {
        None, Checkmate, Stalemate, InsufficientMaterial, FiftyMoveClaim, SeventyFiveMove,
        ThreefoldClaim, FivefoldRepetition, Timeout, Resignation, Agreement, Abandoned
    }

    /// <summary>Evaluated state of a chess game.</summary>
    public sealed class GameStatus
    {
        public GameResultKind Result = GameResultKind.Ongoing;
        public TerminationReason Reason = TerminationReason.None;
        public bool IsCheck;
        public bool IsCheckmate;
        public bool IsStalemate;
        public bool IsOngoing => Result == GameResultKind.Ongoing;
        public bool IsDraw => Result == GameResultKind.Draw;
        public bool IsOver => Result != GameResultKind.Ongoing;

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

    public enum GameResultKind { Ongoing, WhiteWins, BlackWins, Draw }

    public enum GameMode { VsAI, Local, Analysis, FreePlay, Puzzle, Training, Opening }

    public enum DifficultyLevel { Beginner = 1, Easy = 2, Normal = 3, Hard = 4, Expert = 5, Master = 6 }

    public enum BotTheme { ClassicWood, Marble, DarkTournament, ModernBlue, Emerald, RoyalGold }

    public enum TimeControlKind { NoClock, Bullet, Blitz, Rapid, Classical, Custom }

    /// <summary>Time control configuration in seconds.</summary>
    public sealed class TimeControl
    {
        public TimeControlKind Kind = TimeControlKind.NoClock;
        public string Name = "No clock";
        public int InitialSeconds = 300;
        public int IncrementSeconds;

        public static TimeControl None() => new TimeControl { Kind = TimeControlKind.NoClock, Name = "No clock", InitialSeconds = 0, IncrementSeconds = 0 };
        public static TimeControl Preset(TimeControlKind kind, string name, int seconds, int increment) =>
            new TimeControl { Kind = kind, Name = name, InitialSeconds = seconds, IncrementSeconds = increment };
        public override string ToString() => InitialSeconds <= 0 ? Name : InitialSeconds / 60 + "+" + IncrementSeconds + " " + Name;
    }

    /// <summary>Result metadata attached to a finished game.</summary>
    public sealed class GameOutcome
    {
        public GameResultKind Result;
        public TerminationReason Reason;
        public string WinnerName = string.Empty;
        public string Summary = string.Empty;
        public int Plies;
        public float DurationSeconds;
        public bool PlayerWon;
        public int RatingBefore;
        public int RatingAfter;
    }

    /// <summary>Per-side captured material and move data.</summary>
    public sealed class CapturedSet
    {
        public readonly List<PieceType> Pieces = new List<PieceType>();
        public int MaterialValue()
        {
            int v = 0;
            foreach (PieceType p in Pieces) v += PieceValues.Value(p);
            return v;
        }
    }

    public static class PieceValues
    {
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
