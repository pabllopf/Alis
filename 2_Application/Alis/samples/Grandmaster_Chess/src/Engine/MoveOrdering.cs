// --------------------------------------------------------------------------
//  File:MoveOrdering.cs
//  Alis: GRANDMASTER CHESS - TT, MVV-LVA, killer and history move ordering
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.GrandmasterChess
{
    /// <summary>
    /// The move ordering class
    /// </summary>
    public static class MoveOrdering
    {
        /// <summary>
        /// Scores the pos
        /// </summary>
        /// <param name="pos">The pos</param>
        /// <param name="move">The move</param>
        /// <param name="ttMove">The tt move</param>
        /// <param name="killers">The killers</param>
        /// <param name="history">The history</param>
        /// <param name="ply">The ply</param>
        /// <returns>The score</returns>
        public static int Score(ChessPosition pos, ChessMove move, ChessMove ttMove, ChessMove[,] killers, int[,] history, int ply)
        {
            if (move.Equals(ttMove)) return 2_000_000;
            Piece mover = pos.Get(move.From);
            int score = 0;
            if (move.IsCapture)
            {
                Piece victim = move.IsEnPassant ? new Piece(PieceType.Pawn, pos.Opponent(mover.Color)) : pos.Get(move.To);
                int victimValue = victim.IsNone ? 100 : PieceValues.Value(victim.Type);
                int attackerValue = PieceValues.Value(mover.Type);
                score += 1_000_000 + victimValue * 10 - attackerValue;
                if (move.IsPromotion) score += PieceValues.Value(move.Promotion);
            }
            else if (move.IsPromotion)
            {
                score += 900_000 + PieceValues.Value(move.Promotion);
            }
            else
            {
                if (killers != null && ply >= 0 && ply < killers.GetLength(0))
                {
                    if (move.Equals(killers[ply, 0])) score += 800_000;
                    else if (move.Equals(killers[ply, 1])) score += 700_000;
                }
                if (history != null) score += history[move.From, move.To];
            }
            return score;
        }

        /// <summary>
        /// Orders the pos
        /// </summary>
        /// <param name="pos">The pos</param>
        /// <param name="moves">The moves</param>
        /// <param name="ttMove">The tt move</param>
        /// <param name="killers">The killers</param>
        /// <param name="history">The history</param>
        /// <param name="ply">The ply</param>
        public static void Order(ChessPosition pos, List<ChessMove> moves, ChessMove ttMove, ChessMove[,] killers, int[,] history, int ply)
        {
            if (moves.Count < 2) return;
            int[] scores = new int[moves.Count];
            for (int i = 0; i < moves.Count; i++) scores[i] = Score(pos, moves[i], ttMove, killers, history, ply);
            // Stable insertion sort is fast for the small move list and avoids allocations.
            for (int i = 1; i < moves.Count; i++)
            {
                ChessMove move = moves[i];
                int score = scores[i];
                int j = i - 1;
                while (j >= 0 && scores[j] < score)
                {
                    moves[j + 1] = moves[j];
                    scores[j + 1] = scores[j];
                    j--;
                }
                moves[j + 1] = move;
                scores[j + 1] = score;
            }
        }
    }
}
