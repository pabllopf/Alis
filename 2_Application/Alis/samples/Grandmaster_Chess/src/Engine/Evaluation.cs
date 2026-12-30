// --------------------------------------------------------------------------
//  File:Evaluation.cs
//  Alis: GRANDMASTER CHESS - material, positional and tactical static evaluation
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.GrandmasterChess
{
    /// <summary>Static evaluation in centipawns. Positive values favour the side to move in search.</summary>
    public static class Evaluation
    {
        /// <summary>
        /// Evaluates the for side to move using the specified pos
        /// </summary>
        /// <param name="pos">The pos</param>
        /// <returns>The int</returns>
        public static int EvaluateForSideToMove(ChessPosition pos)
        {
            int white = EvaluateWhite(pos);
            return pos.SideToMove == PieceColor.White ? white : -white;
        }

        /// <summary>Evaluates from White's perspective; 100 centipawns equals one pawn.</summary>
        public static int EvaluateWhite(ChessPosition pos)
        {
            int score = 0;
            int whiteMaterial = 0, blackMaterial = 0, nonPawnMaterial = 0;
            int whiteBishops = 0, blackBishops = 0;
            int[] whitePawnFiles = new int[8];
            int[] blackPawnFiles = new int[8];

            for (int sq = 0; sq < 64; sq++)
            {
                Piece p = pos.Get(sq);
                if (p.IsNone) continue;
                int f = sq & 7, r = sq >> 3;
                int value = PieceValues.Value(p.Type);
                if (p.Type != PieceType.King && p.Type != PieceType.Pawn) nonPawnMaterial += value;
                bool white = p.Color == PieceColor.White;
                if (white) whiteMaterial += value; else blackMaterial += value;
                int sign = white ? 1 : -1;
                int ownRow = white ? r : 7 - r; // 7 = home rank, 0 = promotion rank

                switch (p.Type)
                {
                    case PieceType.Pawn:
                        if (white) whitePawnFiles[f]++; else blackPawnFiles[f]++;
                        score += sign * (value + PawnAdvance(ownRow) + CenterFileBonus(f) + ((ownRow == 6) ? -4 : 0));
                        break;
                    case PieceType.Knight:
                        score += sign * (value + KnightPosition(f, r) + DevelopmentBonus(ownRow, 7, 10));
                        break;
                    case PieceType.Bishop:
                        if (white) whiteBishops++; else blackBishops++;
                        score += sign * (value + BishopPosition(f, r) + DevelopmentBonus(ownRow, 7, 12));
                        break;
                    case PieceType.Rook:
                        score += sign * (value + RookPosition(f, r, ownRow) + (ownRow == 1 ? 18 : 0));
                        break;
                    case PieceType.Queen:
                        score += sign * (value + 6 - 2 * (Math.Abs(f * 2 - 7) + Math.Abs(r * 2 - 7)) / 2);
                        break;
                    case PieceType.King:
                        score += sign * KingPosition(pos, sq, white, nonPawnMaterial > 2400);
                        break;
                }
            }

            if (whiteBishops >= 2) score += 34;
            if (blackBishops >= 2) score -= 34;

            // Pawn structure: doubled, isolated and passed pawns.
            for (int f = 0; f < 8; f++)
            {
                if (whitePawnFiles[f] > 1) score -= 14 * (whitePawnFiles[f] - 1);
                if (blackPawnFiles[f] > 1) score += 14 * (blackPawnFiles[f] - 1);
                bool whiteIsolated = whitePawnFiles[f] > 0 && (f == 0 || whitePawnFiles[f - 1] == 0) && (f == 7 || whitePawnFiles[f + 1] == 0);
                bool blackIsolated = blackPawnFiles[f] > 0 && (f == 0 || blackPawnFiles[f - 1] == 0) && (f == 7 || blackPawnFiles[f + 1] == 0);
                if (whiteIsolated) score -= 12 * whitePawnFiles[f];
                if (blackIsolated) score += 12 * blackPawnFiles[f];
            }
            for (int sq = 0; sq < 64; sq++)
            {
                Piece p = pos.Get(sq);
                if (p.Type != PieceType.Pawn) continue;
                int f = sq & 7, r = sq >> 3;
                bool passed = true;
                if (p.Color == PieceColor.White)
                {
                    for (int ff = Math.Max(0, f - 1); ff <= Math.Min(7, f + 1) && passed; ff++)
                        for (int rr = 0; rr < r; rr++)
                            if (pos.Get(rr * 8 + ff).Is(PieceColor.Black, PieceType.Pawn)) { passed = false; break; }
                    if (passed) score += PassedPawnBonus(r);
                }
                else
                {
                    for (int ff = Math.Max(0, f - 1); ff <= Math.Min(7, f + 1) && passed; ff++)
                        for (int rr = r + 1; rr < 8; rr++)
                            if (pos.Get(rr * 8 + ff).Is(PieceColor.White, PieceType.Pawn)) { passed = false; break; }
                    if (passed) score -= PassedPawnBonus(7 - r);
                }
            }

            // Centre occupation/control: d4, e4, d5, e5.
            int[] center = { 27, 28, 35, 36 };
            for (int i = 0; i < center.Length; i++)
            {
                Piece occupant = pos.Get(center[i]);
                if (occupant.Type == PieceType.Pawn) score += occupant.Color == PieceColor.White ? 14 : -14;
                else if (!occupant.IsNone && occupant.Type != PieceType.King) score += occupant.Color == PieceColor.White ? 5 : -5;
                if (MoveGenerator.IsSquareAttacked(pos, center[i], PieceColor.White)) score += 5;
                if (MoveGenerator.IsSquareAttacked(pos, center[i], PieceColor.Black)) score -= 5;
            }

            // Mobility (pseudo-legal rays/jumps, enough as a positional signal).
            score += Mobility(pos, PieceColor.White, 2) - Mobility(pos, PieceColor.Black, 2);

            // Small bias for the player to move discourages pointless shuffling.
            if (pos.SideToMove == PieceColor.White) score += 8; else score -= 8;
            return score;
        }

        /// <summary>
        /// Mobilities the pos
        /// </summary>
        /// <param name="pos">The pos</param>
        /// <param name="color">The color</param>
        /// <param name="weight">The weight</param>
        /// <returns>The int</returns>
        private static int Mobility(ChessPosition pos, PieceColor color, int weight)
        {
            int total = 0;
            for (int sq = 0; sq < 64; sq++)
            {
                Piece p = pos.Get(sq);
                if (p.IsNone || p.Color != color || p.Type == PieceType.Pawn || p.Type == PieceType.King) continue;
                int f = sq & 7, r = sq >> 3;
                if (p.Type == PieceType.Knight)
                {
                    int[] off = { -17, -15, -10, -6, 6, 10, 15, 17 };
                    for (int i = 0; i < off.Length; i++)
                    {
                        int to = sq + off[i];
                        if (to < 0 || to > 63) continue;
                        int df = Math.Abs((to & 7) - f), dr = Math.Abs((to >> 3) - r);
                        if (!((df == 1 && dr == 2) || (df == 2 && dr == 1))) continue;
                        Piece t = pos.Get(to);
                        if (t.IsNone || t.Color != color) total++;
                    }
                }
                else
                {
                    int[][] dirs = p.Type == PieceType.Bishop
                        ? new[] { new[] { -1, -1 }, new[] { 1, -1 }, new[] { -1, 1 }, new[] { 1, 1 } }
                        : p.Type == PieceType.Rook
                            ? new[] { new[] { -1, 0 }, new[] { 1, 0 }, new[] { 0, -1 }, new[] { 0, 1 } }
                            : new[] { new[] { -1, -1 }, new[] { 1, -1 }, new[] { -1, 1 }, new[] { 1, 1 }, new[] { -1, 0 }, new[] { 1, 0 }, new[] { 0, -1 }, new[] { 0, 1 } };
                    for (int d = 0; d < dirs.Length; d++)
                    {
                        int tf = f + dirs[d][0], tr = r + dirs[d][1];
                        while (tf >= 0 && tf < 8 && tr >= 0 && tr < 8)
                        {
                            Piece t = pos.Get(tr * 8 + tf);
                            if (t.IsNone) total++;
                            else { if (t.Color != color) total++; break; }
                            tf += dirs[d][0]; tr += dirs[d][1];
                        }
                    }
                }
            }
            return total * weight;
        }

        /// <summary>
        /// Pawns the advance using the specified own row
        /// </summary>
        /// <param name="ownRow">The own row</param>
        /// <returns>The int</returns>
        private static int PawnAdvance(int ownRow)
        {
            switch (ownRow)
            {
                case 1: return 80;
                case 2: return 45;
                case 3: return 25;
                case 4: return 12;
                case 5: return 4;
                default: return 0;
            }
        }

        /// <summary>
        /// Passeds the pawn bonus using the specified row
        /// </summary>
        /// <param name="row">The row</param>
        /// <returns>The int</returns>
        private static int PassedPawnBonus(int row)
        {
            // row is absolute row (0 = eighth rank), white pawns advance toward 0.
            int advance = 6 - row;
            switch (advance)
            {
                case 1: return 10;
                case 2: return 22;
                case 3: return 42;
                case 4: return 70;
                case 5: return 110;
                case 6: return 160;
                default: return 0;
            }
        }

        /// <summary>
        /// Centers the file bonus using the specified f
        /// </summary>
        /// <param name="f">The </param>
        /// <returns>The int</returns>
        private static int CenterFileBonus(int f) => (f == 3 || f == 4) ? 14 : (f == 2 || f == 5) ? 6 : 0;
        /// <summary>
        /// Developments the bonus using the specified own row
        /// </summary>
        /// <param name="ownRow">The own row</param>
        /// <param name="homeRow">The home row</param>
        /// <param name="value">The value</param>
        /// <returns>The int</returns>
        private static int DevelopmentBonus(int ownRow, int homeRow, int value) => ownRow == homeRow ? -value : 0;

        /// <summary>
        /// Knights the position using the specified f
        /// </summary>
        /// <param name="f">The </param>
        /// <param name="r">The </param>
        /// <returns>The int</returns>
        private static int KnightPosition(int f, int r)
        {
            double distance = Math.Abs(f - 3.5) + Math.Abs(r - 3.5);
            return (int)Math.Round(28 - distance * 6);
        }

        /// <summary>
        /// Bishops the position using the specified f
        /// </summary>
        /// <param name="f">The </param>
        /// <param name="r">The </param>
        /// <returns>The int</returns>
        private static int BishopPosition(int f, int r)
        {
            double distance = Math.Abs(f - 3.5) + Math.Abs(r - 3.5);
            return (int)Math.Round(12 - distance * 1.5);
        }

        /// <summary>
        /// Rooks the position using the specified f
        /// </summary>
        /// <param name="f">The </param>
        /// <param name="r">The </param>
        /// <param name="ownRow">The own row</param>
        /// <returns>The bonus</returns>
        private static int RookPosition(int f, int r, int ownRow)
        {
            int bonus = 0;
            if (f == 3 || f == 4) bonus += 8;
            if (ownRow == 1) bonus += 16;
            return bonus;
        }

        /// <summary>
        /// Kings the position using the specified pos
        /// </summary>
        /// <param name="pos">The pos</param>
        /// <param name="sq">The sq</param>
        /// <param name="white">The white</param>
        /// <param name="middlegame">The middlegame</param>
        /// <returns>The score</returns>
        private static int KingPosition(ChessPosition pos, int sq, bool white, bool middlegame)
        {
            int f = sq & 7, r = sq >> 3;
            if (!middlegame)
            {
                double distance = Math.Abs(f - 3.5) + Math.Abs(r - 3.5);
                return 10 - (int)(distance * 4);
            }
            // Prefer a castled king behind pawns; penalise the exposed centre.
            int ownRow = white ? r : 7 - r;
            int score = 0;
            if (ownRow != 7) score -= 30;
            if (f == 6 || f == 2) score += 18;
            else if (f == 4) score -= 18;
            int forward = white ? -1 : 1;
            if (ownRow == 7)
            {
                for (int df = -1; df <= 1; df++)
                {
                    int pf = f + df, pr = r + forward;
                    if (pf < 0 || pf > 7 || pr < 0 || pr > 7) continue;
                    if (pos.Get(pr * 8 + pf).Is(white ? PieceColor.White : PieceColor.Black, PieceType.Pawn)) score += 12;
                    else score -= 10;
                }
            }
            return score;
        }
    }
}
