// --------------------------------------------------------------------------
//  File:LegalMoveGenerator.cs
//  Alis: GRANDMASTER CHESS - legality facade used by interfaces, AI and puzzles
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.GrandmasterChess
{
    /// <summary>Public legality entry points. Every returned move has been simulated and king-safety checked.</summary>
    public static class LegalMoveGenerator
    {
        /// <summary>
        /// Generates the pos
        /// </summary>
        /// <param name="pos">The pos</param>
        /// <returns>A list of chess move</returns>
        public static List<ChessMove> Generate(ChessPosition pos) => MoveGenerator.GenerateLegalMoves(pos);

        /// <summary>
        /// Ises the legal using the specified pos
        /// </summary>
        /// <param name="pos">The pos</param>
        /// <param name="move">The move</param>
        /// <returns>The bool</returns>
        public static bool IsLegal(ChessPosition pos, ChessMove move)
        {
            return TryCanonicalize(pos, move, out _);
        }

        /// <summary>Finds the canonical legal move matching from/to/promotion, resolving flags such as castling or en passant.</summary>
        public static bool TryCanonicalize(ChessPosition pos, ChessMove move, out ChessMove canonical)
        {
            List<ChessMove> legal = MoveGenerator.GenerateLegalMoves(pos);
            for (int i = 0; i < legal.Count; i++)
            {
                if (legal[i].From == move.From && legal[i].To == move.To && legal[i].Promotion == move.Promotion)
                {
                    canonical = legal[i];
                    return true;
                }
            }
            canonical = default(ChessMove);
            return false;
        }

        /// <summary>
        /// Fors the square using the specified pos
        /// </summary>
        /// <param name="pos">The pos</param>
        /// <param name="square">The square</param>
        /// <returns>The result</returns>
        public static List<ChessMove> ForSquare(ChessPosition pos, int square)
        {
            List<ChessMove> all = MoveGenerator.GenerateLegalMoves(pos);
            List<ChessMove> result = new List<ChessMove>();
            for (int i = 0; i < all.Count; i++)
                if (all[i].From == square) result.Add(all[i]);
            return result;
        }
    }
}
