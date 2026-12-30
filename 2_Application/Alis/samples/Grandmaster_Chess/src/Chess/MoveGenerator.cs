// --------------------------------------------------------------------------
//  File:MoveGenerator.cs
//  Alis: GRANDMASTER CHESS - pseudo-legal move generation, attack maps and perft
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.GrandmasterChess
{
    /// <summary>Generates all legal and pseudo-legal chess moves without external libraries.</summary>
    public static class MoveGenerator
    {
        /// <summary>
        /// The knight offsets
        /// </summary>
        private static readonly int[] KnightOffsets = { -17, -15, -10, -6, 6, 10, 15, 17 };
        /// <summary>
        /// The king offsets
        /// </summary>
        private static readonly int[] KingOffsets = { -9, -8, -7, -1, 1, 7, 8, 9 };
        /// <summary>
        /// The bishop dirs
        /// </summary>
        private static readonly int[] BishopDirs = { -9, -7, 7, 9 };
        /// <summary>
        /// The rook dirs
        /// </summary>
        private static readonly int[] RookDirs = { -8, -1, 1, 8 };
        /// <summary>
        /// The queen dirs
        /// </summary>
        private static readonly int[] QueenDirs = { -9, -8, -7, -1, 1, 7, 8, 9 };
        /// <summary>
        /// The knight
        /// </summary>
        private static readonly PieceType[] PromotionTypes = { PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight };

        /// <summary>
        /// Files the of using the specified square
        /// </summary>
        /// <param name="square">The square</param>
        /// <returns>The int</returns>
        public static int FileOf(int square) => square & 7;
        /// <summary>
        /// Ranks the of using the specified square
        /// </summary>
        /// <param name="square">The square</param>
        /// <returns>The int</returns>
        public static int RankOf(int square) => square >> 3;
        /// <summary>
        /// Ons the board using the specified file
        /// </summary>
        /// <param name="file">The file</param>
        /// <param name="rank">The rank</param>
        /// <returns>The bool</returns>
        public static bool OnBoard(int file, int rank) => file >= 0 && file < 8 && rank >= 0 && rank < 8;

        /// <summary>Returns true when a square is attacked by any piece of the supplied color.</summary>
        public static bool IsSquareAttacked(ChessPosition pos, int square, PieceColor byColor)
        {
            if (square < 0 || square > 63) return false;
            int f = FileOf(square), r = RankOf(square);

            // Pawns.
            if (byColor == PieceColor.White)
            {
                if (r < 7)
                {
                    if (f > 0 && pos.Get(square + 7).Is(PieceColor.White, PieceType.Pawn)) return true;
                    if (f < 7 && pos.Get(square + 9).Is(PieceColor.White, PieceType.Pawn)) return true;
                }
            }
            else
            {
                if (r > 0)
                {
                    if (f > 0 && pos.Get(square - 9).Is(PieceColor.Black, PieceType.Pawn)) return true;
                    if (f < 7 && pos.Get(square - 7).Is(PieceColor.Black, PieceType.Pawn)) return true;
                }
            }

            // Knights.
            for (int i = 0; i < KnightOffsets.Length; i++)
            {
                int s = square + KnightOffsets[i];
                if (s < 0 || s > 63) continue;
                int df = Math.Abs(FileOf(s) - f), dr = Math.Abs(RankOf(s) - r);
                if ((df == 1 && dr == 2) || (df == 2 && dr == 1))
                    if (pos.Get(s).Is(byColor, PieceType.Knight)) return true;
            }

            // King.
            for (int i = 0; i < KingOffsets.Length; i++)
            {
                int s = square + KingOffsets[i];
                if (s < 0 || s > 63) continue;
                if (Math.Abs(FileOf(s) - f) <= 1 && Math.Abs(RankOf(s) - r) <= 1 && pos.Get(s).Is(byColor, PieceType.King))
                    return true;
            }

            // Sliding pieces: bishops/queens then rooks/queens.
            for (int i = 0; i < BishopDirs.Length; i++)
            {
                int s = square, cf = f, cr = r;
                while (true)
                {
                    cf += BishopDirs[i] % 3 == 0 ? (BishopDirs[i] / 3) : 0;
                    // Direction mapping is expressed through target coordinates to avoid misplaced wrap-around.
                    break;
                }
                int dx = (BishopDirs[i] == -9 || BishopDirs[i] == 7) ? ((BishopDirs[i] == -9) ? -1 : 1) : ((BishopDirs[i] == -7) ? 1 : -1);
                int dy = BishopDirs[i] < 0 ? -1 : 1;
                int tf = f + dx, tr = r + dy;
                while (OnBoard(tf, tr))
                {
                    int idx = tr * 8 + tf;
                    Piece p = pos.Get(idx);
                    if (!p.IsNone)
                    {
                        if (p.Color == byColor && (p.Type == PieceType.Bishop || p.Type == PieceType.Queen)) return true;
                        break;
                    }
                    tf += dx; tr += dy;
                }
            }
            for (int i = 0; i < RookDirs.Length; i++)
            {
                int dx = RookDirs[i] == -1 ? -1 : (RookDirs[i] == 1 ? 1 : 0);
                int dy = RookDirs[i] == -8 ? -1 : (RookDirs[i] == 8 ? 1 : 0);
                int tf = f + dx, tr = r + dy;
                while (OnBoard(tf, tr))
                {
                    int idx = tr * 8 + tf;
                    Piece p = pos.Get(idx);
                    if (!p.IsNone)
                    {
                        if (p.Color == byColor && (p.Type == PieceType.Rook || p.Type == PieceType.Queen)) return true;
                        break;
                    }
                    tf += dx; tr += dy;
                }
            }
            return false;
        }

        /// <summary>
        /// Ins the check using the specified pos
        /// </summary>
        /// <param name="pos">The pos</param>
        /// <param name="color">The color</param>
        /// <returns>The bool</returns>
        public static bool InCheck(ChessPosition pos, PieceColor color)
        {
            int king = pos.FindKing(color);
            return king >= 0 && IsSquareAttacked(pos, king, pos.Opponent(color));
        }

        /// <summary>Generates legal moves for the side to move.</summary>
        public static List<ChessMove> GenerateLegalMoves(ChessPosition pos)
        {
            List<ChessMove> legal = new List<ChessMove>(48);
            List<ChessMove> pseudo = GeneratePseudoLegalMoves(pos, pos.SideToMove);
            PieceColor us = pos.SideToMove;
            for (int i = 0; i < pseudo.Count; i++)
            {
                ChessMove m = pseudo[i];
                pos.MakeMove(m);
                int king = pos.FindKing(us);
                bool safe = king >= 0 && !IsSquareAttacked(pos, king, pos.Opponent(us));
                pos.UndoMove();
                if (safe) legal.Add(m);
            }
            return legal;
        }

        /// <summary>Generates pseudo-legal moves for a color (may leave own king in check).</summary>
        public static List<ChessMove> GeneratePseudoLegalMoves(ChessPosition pos, PieceColor color)
        {
            List<ChessMove> moves = new List<ChessMove>(64);
            for (int from = 0; from < 64; from++)
            {
                Piece p = pos.Get(from);
                if (p.IsNone || p.Color != color) continue;
                switch (p.Type)
                {
                    case PieceType.Pawn: GeneratePawn(pos, from, p, moves); break;
                    case PieceType.Knight: GenerateJumps(pos, from, p, KnightOffsets, moves); break;
                    case PieceType.Bishop: GenerateSlides(pos, from, p, BishopDirs, moves); break;
                    case PieceType.Rook: GenerateSlides(pos, from, p, RookDirs, moves); break;
                    case PieceType.Queen: GenerateSlides(pos, from, p, QueenDirs, moves); break;
                    case PieceType.King:
                        GenerateJumps(pos, from, p, KingOffsets, moves);
                        GenerateCastling(pos, from, p, moves);
                        break;
                }
            }
            return moves;
        }

        /// <summary>
        /// Generates the pawn using the specified pos
        /// </summary>
        /// <param name="pos">The pos</param>
        /// <param name="from">The from</param>
        /// <param name="p">The </param>
        /// <param name="moves">The moves</param>
        private static void GeneratePawn(ChessPosition pos, int from, Piece p, List<ChessMove> moves)
        {
            int file = FileOf(from), rank = RankOf(from);
            bool white = p.Color == PieceColor.White;
            int dir = white ? -8 : 8;
            int startRank = white ? 6 : 1;
            int promoRank = white ? 0 : 7;

            int one = from + dir;
            if (one >= 0 && one < 64 && pos.Get(one).IsNone)
            {
                AddPawnMove(from, one, MoveFlags.None, one >> 3 == promoRank, moves);
                int two = from + dir * 2;
                if (rank == startRank && pos.Get(two).IsNone)
                    moves.Add(new ChessMove(from, two, PieceType.None, MoveFlags.DoublePawnPush));
            }

            for (int df = -1; df <= 1; df += 2)
            {
                int nf = file + df;
                if (nf < 0 || nf > 7) continue;
                int to = (rank + (white ? -1 : 1)) * 8 + nf;
                if (to < 0 || to > 63) continue;
                Piece target = pos.Get(to);
                if (!target.IsNone && target.Color != p.Color)
                    AddPawnMove(from, to, MoveFlags.Capture, to >> 3 == promoRank, moves);
                else if (target.IsNone && to == pos.EnPassantSquare)
                {
                    int captured = to - dir;
                    if (pos.Get(captured).Is(pos.Opponent(p.Color), PieceType.Pawn))
                        moves.Add(new ChessMove(from, to, PieceType.None, MoveFlags.Capture | MoveFlags.EnPassant));
                }
            }
        }

        /// <summary>
        /// Adds the pawn move using the specified from
        /// </summary>
        /// <param name="from">The from</param>
        /// <param name="to">The to</param>
        /// <param name="flags">The flags</param>
        /// <param name="promotion">The promotion</param>
        /// <param name="moves">The moves</param>
        private static void AddPawnMove(int from, int to, MoveFlags flags, bool promotion, List<ChessMove> moves)
        {
            if (!promotion)
            {
                moves.Add(new ChessMove(from, to, PieceType.None, flags));
                return;
            }
            for (int i = 0; i < PromotionTypes.Length; i++)
                moves.Add(new ChessMove(from, to, PromotionTypes[i], flags | MoveFlags.Promotion));
        }

        /// <summary>
        /// Generates the jumps using the specified pos
        /// </summary>
        /// <param name="pos">The pos</param>
        /// <param name="from">The from</param>
        /// <param name="p">The </param>
        /// <param name="offsets">The offsets</param>
        /// <param name="moves">The moves</param>
        private static void GenerateJumps(ChessPosition pos, int from, Piece p, int[] offsets, List<ChessMove> moves)
        {
            int f = FileOf(from), r = RankOf(from);
            for (int i = 0; i < offsets.Length; i++)
            {
                int to = from + offsets[i];
                if (to < 0 || to > 63) continue;
                int tf = FileOf(to), tr = RankOf(to);
                int df = Math.Abs(tf - f), dr = Math.Abs(tr - r);
                if (p.Type == PieceType.Knight && !((df == 1 && dr == 2) || (df == 2 && dr == 1))) continue;
                if (p.Type == PieceType.King && !(df <= 1 && dr <= 1)) continue;
                Piece target = pos.Get(to);
                if (!target.IsNone && target.Color == p.Color) continue;
                moves.Add(new ChessMove(from, to, PieceType.None, target.IsNone ? MoveFlags.None : MoveFlags.Capture));
            }
        }

        /// <summary>
        /// Generates the slides using the specified pos
        /// </summary>
        /// <param name="pos">The pos</param>
        /// <param name="from">The from</param>
        /// <param name="p">The </param>
        /// <param name="dirs">The dirs</param>
        /// <param name="moves">The moves</param>
        private static void GenerateSlides(ChessPosition pos, int from, Piece p, int[] dirs, List<ChessMove> moves)
        {
            for (int i = 0; i < dirs.Length; i++)
            {
                int dif = dirs[i];
                int dx, dy;
                if (dif == -9) { dx = -1; dy = -1; }
                else if (dif == -8) { dx = 0; dy = -1; }
                else if (dif == -7) { dx = 1; dy = -1; }
                else if (dif == -1) { dx = -1; dy = 0; }
                else if (dif == 1) { dx = 1; dy = 0; }
                else if (dif == 7) { dx = -1; dy = 1; }
                else if (dif == 8) { dx = 0; dy = 1; }
                else { dx = 1; dy = 1; }
                int tf = FileOf(from) + dx, tr = RankOf(from) + dy;
                while (OnBoard(tf, tr))
                {
                    int to = tr * 8 + tf;
                    Piece target = pos.Get(to);
                    if (target.IsNone) moves.Add(new ChessMove(from, to));
                    else
                    {
                        if (target.Color != p.Color) moves.Add(new ChessMove(from, to, PieceType.None, MoveFlags.Capture));
                        break;
                    }
                    tf += dx; tr += dy;
                }
            }
        }

        /// <summary>
        /// Generates the castling using the specified pos
        /// </summary>
        /// <param name="pos">The pos</param>
        /// <param name="from">The from</param>
        /// <param name="king">The king</param>
        /// <param name="moves">The moves</param>
        private static void GenerateCastling(ChessPosition pos, int from, Piece king, List<ChessMove> moves)
        {
            if (king.Type != PieceType.King) return;
            PieceColor us = king.Color;
            int home = us == PieceColor.White ? ChessPosition.WhiteKingStart : ChessPosition.BlackKingStart;
            if (from != home) return;
            int ksRight = us == PieceColor.White ? ChessPosition.CastleWhiteKing : ChessPosition.CastleBlackKing;
            int qsRight = us == PieceColor.White ? ChessPosition.CastleWhiteQueen : ChessPosition.CastleBlackQueen;
            PieceColor them = pos.Opponent(us);
            if (IsSquareAttacked(pos, home, them)) return;

            if ((pos.CastlingRights & ksRight) != 0 && pos.Get(home + 3).Is(us, PieceType.Rook) &&
                pos.Get(home + 1).IsNone && pos.Get(home + 2).IsNone &&
                !IsSquareAttacked(pos, home + 1, them) && !IsSquareAttacked(pos, home + 2, them))
                moves.Add(new ChessMove(home, home + 2, PieceType.None, MoveFlags.CastleKingSide));

            if ((pos.CastlingRights & qsRight) != 0 && pos.Get(home - 4).Is(us, PieceType.Rook) &&
                pos.Get(home - 1).IsNone && pos.Get(home - 2).IsNone && pos.Get(home - 3).IsNone &&
                !IsSquareAttacked(pos, home - 1, them) && !IsSquareAttacked(pos, home - 2, them))
                moves.Add(new ChessMove(home, home - 2, PieceType.None, MoveFlags.CastleQueenSide));
        }

        /// <summary>Counts leaf nodes of the legal move tree at a fixed depth (standard perft).</summary>
        public static long Perft(ChessPosition pos, int depth)
        {
            if (depth <= 0) return 1;
            List<ChessMove> moves = GenerateLegalMoves(pos);
            if (depth == 1) return moves.Count;
            long nodes = 0;
            for (int i = 0; i < moves.Count; i++)
            {
                pos.MakeMove(moves[i]);
                nodes += Perft(pos, depth - 1);
                pos.UndoMove();
            }
            return nodes;
        }
    }
}
