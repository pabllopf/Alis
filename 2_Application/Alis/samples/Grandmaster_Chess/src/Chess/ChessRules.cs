// --------------------------------------------------------------------------
//  File:ChessRules.cs
//  Alis: GRANDMASTER CHESS - official check, mate, draw and claim rules
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.GrandmasterChess
{
    /// <summary>Official chess terminal rules, separating claimable and automatic draws.</summary>
    public static class ChessRules
    {
        /// <summary>
        /// Evaluates the pos
        /// </summary>
        /// <param name="pos">The pos</param>
        /// <returns>The status</returns>
        public static GameStatus Evaluate(ChessPosition pos)
        {
            GameStatus status = new GameStatus();
            PieceColor side = pos.SideToMove;
            bool inCheck = MoveGenerator.InCheck(pos, side);
            status.IsCheck = inCheck;
            List<ChessMove> legal = MoveGenerator.GenerateLegalMoves(pos);
            if (legal.Count == 0)
            {
                if (inCheck)
                {
                    status.IsCheckmate = true;
                    status.Reason = TerminationReason.Checkmate;
                    status.Result = side == PieceColor.White ? GameResultKind.BlackWins : GameResultKind.WhiteWins;
                }
                else
                {
                    status.IsStalemate = true;
                    status.Reason = TerminationReason.Stalemate;
                    status.Result = GameResultKind.Draw;
                }
                return status;
            }
            if (IsInsufficientMaterial(pos))
            {
                status.Reason = TerminationReason.InsufficientMaterial;
                status.Result = GameResultKind.Draw;
                return status;
            }
            if (pos.HalfmoveClock >= 150)
            {
                status.Reason = TerminationReason.SeventyFiveMove;
                status.Result = GameResultKind.Draw;
                return status;
            }
            if (pos.RepetitionCount() >= 5)
            {
                status.Reason = TerminationReason.FivefoldRepetition;
                status.Result = GameResultKind.Draw;
                return status;
            }
            return status;
        }

        /// <summary>Returns a claimable draw reason or None when no claim is available.</summary>
        public static TerminationReason ClaimableDraw(ChessPosition pos)
        {
            GameStatus status = Evaluate(pos);
            if (!status.IsOngoing) return TerminationReason.None;
            if (pos.HalfmoveClock >= 100) return TerminationReason.FiftyMoveClaim;
            if (pos.RepetitionCount() >= 3) return TerminationReason.ThreefoldClaim;
            return TerminationReason.None;
        }

        /// <summary>
        /// Cans the claim draw using the specified pos
        /// </summary>
        /// <param name="pos">The pos</param>
        /// <returns>The bool</returns>
        public static bool CanClaimDraw(ChessPosition pos) => ClaimableDraw(pos) != TerminationReason.None;

        /// <summary>Dead-position test per FIDE: no possible sequence of legal moves can lead to mate.</summary>
        public static bool IsInsufficientMaterial(ChessPosition pos)
        {
            int knights = 0, bishops = 0, bishopSquareColor = -1;
            bool sameColorBishops = true;
            for (int i = 0; i < 64; i++)
            {
                Piece p = pos.Get(i);
                if (p.IsNone || p.Type == PieceType.King) continue;
                if (p.Type == PieceType.Pawn || p.Type == PieceType.Rook || p.Type == PieceType.Queen) return false;
                if (p.Type == PieceType.Knight) knights++;
                else if (p.Type == PieceType.Bishop)
                {
                    bishops++;
                    int color = ((i >> 3) + (i & 7)) & 1;
                    if (bishopSquareColor < 0) bishopSquareColor = color;
                    else if (bishopSquareColor != color) sameColorBishops = false;
                }
            }
            if (knights == 0 && bishops == 0) return true;                       // K vs K
            if (knights == 1 && bishops == 0) return true;                       // K+N vs K
            if (knights == 0 && bishops == 1) return true;                       // K+B vs K
            if (knights == 0 && bishops > 1 && sameColorBishops) return true;    // bishops locked on one color complex
            return false;
        }

        /// <summary>
        /// Reasons the text using the specified reason
        /// </summary>
        /// <param name="reason">The reason</param>
        /// <returns>The string</returns>
        public static string ReasonText(TerminationReason reason)
        {
            switch (reason)
            {
                case TerminationReason.Checkmate: return "Checkmate";
                case TerminationReason.Stalemate: return "Stalemate";
                case TerminationReason.InsufficientMaterial: return "Draw by insufficient material";
                case TerminationReason.FiftyMoveClaim: return "Draw claimed by the fifty-move rule";
                case TerminationReason.SeventyFiveMove: return "Draw by the seventy-five-move rule";
                case TerminationReason.ThreefoldClaim: return "Draw claimed by threefold repetition";
                case TerminationReason.FivefoldRepetition: return "Draw by fivefold repetition";
                case TerminationReason.Timeout: return "Win on time";
                case TerminationReason.Resignation: return "Resignation";
                case TerminationReason.Agreement: return "Draw by agreement";
                case TerminationReason.Abandoned: return "Game abandoned";
                default: return "Game in progress";
            }
        }
    }

    /// <summary>Validates positions for FEN import and the position editor.</summary>
    public static class GameValidator
    {
        /// <summary>
        /// Validates the pos
        /// </summary>
        /// <param name="pos">The pos</param>
        /// <param name="sideToMove">The side to move</param>
        /// <returns>The issues</returns>
        public static List<string> Validate(ChessPosition pos, PieceColor sideToMove)
        {
            List<string> issues = new List<string>();
            int whiteKings = 0, blackKings = 0;
            for (int i = 0; i < 64; i++)
            {
                Piece p = pos.Get(i);
                if (p.IsNone) continue;
                if (p.Type == PieceType.King)
                {
                    if (p.Color == PieceColor.White) whiteKings++; else blackKings++;
                }
                if (p.Type == PieceType.Pawn && ((i >> 3) == 0 || (i >> 3) == 7))
                    issues.Add("Pawns cannot stand on the first or eighth rank (" + ChessMove.SquareName(i) + ").");
            }
            if (whiteKings != 1) issues.Add("White must have exactly one king (found " + whiteKings + ").");
            if (blackKings != 1) issues.Add("Black must have exactly one king (found " + blackKings + ").");
            if (issues.Count == 0)
            {
                PieceColor opponent = sideToMove == PieceColor.White ? PieceColor.Black : PieceColor.White;
                int opponentKing = pos.FindKing(opponent);
                if (MoveGenerator.IsSquareAttacked(pos, opponentKing, sideToMove))
                    issues.Add("The side that just moved is still in check; the position is impossible.");
            }
            if ((pos.CastlingRights & ChessPosition.CastleWhiteKing) != 0 && !(pos.Get(60).Is(PieceColor.White, PieceType.King) && pos.Get(63).Is(PieceColor.White, PieceType.Rook)))
                issues.Add("White kingside castling rights require the king on e1 and a rook on h1.");
            if ((pos.CastlingRights & ChessPosition.CastleWhiteQueen) != 0 && !(pos.Get(60).Is(PieceColor.White, PieceType.King) && pos.Get(56).Is(PieceColor.White, PieceType.Rook)))
                issues.Add("White queenside castling rights require the king on e1 and a rook on a1.");
            if ((pos.CastlingRights & ChessPosition.CastleBlackKing) != 0 && !(pos.Get(4).Is(PieceColor.Black, PieceType.King) && pos.Get(7).Is(PieceColor.Black, PieceType.Rook)))
                issues.Add("Black kingside castling rights require the king on e8 and a rook on h8.");
            if ((pos.CastlingRights & ChessPosition.CastleBlackQueen) != 0 && !(pos.Get(4).Is(PieceColor.Black, PieceType.King) && pos.Get(0).Is(PieceColor.Black, PieceType.Rook)))
                issues.Add("Black queenside castling rights require the king on e8 and a rook on a8.");
            if (pos.EnPassantSquare >= 0)
            {
                int ep = pos.EnPassantSquare, rank = ep >> 3;
                if (rank != 2 && rank != 5) issues.Add("The en-passant square must be on rank 3 or rank 6.");
                else if (sideToMove == PieceColor.White && (rank != 2 || !pos.Get(ep + 8).Is(PieceColor.Black, PieceType.Pawn)))
                    issues.Add("The en-passant square is inconsistent with the side to move or the captured pawn.");
                else if (sideToMove == PieceColor.Black && (rank != 5 || !pos.Get(ep - 8).Is(PieceColor.White, PieceType.Pawn)))
                    issues.Add("The en-passant square is inconsistent with the side to move or the captured pawn.");
            }
            return issues;
        }
    }
}
