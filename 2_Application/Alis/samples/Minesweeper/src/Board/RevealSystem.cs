// --------------------------------------------------------------------------
//  File:RevealSystem.cs
//  Alis: MINESWEEPER EVOLUTION - iterative reveal and zero flood expansion
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.Minesweeper
{
    /// <summary>Reveals cells iteratively with a queue; no recursion is used, so large empty boards are safe.</summary>
    public static class RevealSystem
    {
        /// <summary>
        /// Reveals the safe flood using the specified board
        /// </summary>
        /// <param name="board">The board</param>
        /// <param name="start">The start</param>
        /// <param name="result">The result</param>
        public static void RevealSafeFlood(MinesweeperBoard board, int start, MoveResult result)
        {
            Queue<int> frontier = new Queue<int>();
            board.RevealSafeCell(start, result);
            if (board.AdjacentInternal[start] == 0) frontier.Enqueue(start);

            while (frontier.Count > 0)
            {
                int current = frontier.Dequeue();
                int x = current % board.Config.Width, y = current / board.Config.Width;
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= board.Config.Width || ny >= board.Config.Height) continue;
                        int neighbor = ny * board.Config.Width + nx;
                        if (board.RevealedInternal[neighbor]) continue;
                        if (board.MarksInternal[neighbor] != MarkState.None) continue; // flags and question marks are never auto-revealed
                        board.RevealSafeCell(neighbor, result);
                        if (board.AdjacentInternal[neighbor] == 0) frontier.Enqueue(neighbor);
                    }
                }
            }
        }
    }
}
