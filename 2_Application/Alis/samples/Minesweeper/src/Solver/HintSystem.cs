// --------------------------------------------------------------------------
//  File:HintSystem.cs
//  Alis: MINESWEEPER EVOLUTION - safe deductions and explanations for hints
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.Minesweeper
{
    /// <summary>
    /// The hint kind enum
    /// </summary>
    public enum HintKind { /// <summary>
/// The none hint kind
/// </summary>
None, /// <summary>
/// The safe cell hint kind
/// </summary>
SafeCell, /// <summary>
/// The mine cell hint kind
/// </summary>
MineCell, /// <summary>
/// The remove flag hint kind
/// </summary>
RemoveFlag, /// <summary>
/// The no logical move hint kind
/// </summary>
NoLogicalMove, /// <summary>
/// The disabled hint kind
/// </summary>
Disabled }

    /// <summary>
    /// The hint result class
    /// </summary>
    public sealed class HintResult
    {
        /// <summary>
        /// The kind
        /// </summary>
        public HintKind Kind;
        /// <summary>
        /// The cell index
        /// </summary>
        public int CellIndex = -1;
        /// <summary>
        /// The empty
        /// </summary>
        public string Message = string.Empty;
        /// <summary>
        /// The deduction
        /// </summary>
        public Deduction Deduction;
    }

    /// <summary>Builds hints exclusively from LogicSolver deductions; never reads hidden mines directly.</summary>
    public static class HintSystem
    {
        /// <summary>
        /// Finds the hint using the specified board
        /// </summary>
        /// <param name="board">The board</param>
        /// <returns>The hint result</returns>
        public static HintResult FindHint(MinesweeperBoard board)
        {
            if (board == null || board.Status == BoardStatus.Won || board.Status == BoardStatus.Lost)
                return new HintResult { Kind = HintKind.None, Message = "The game is over." };
            if (!board.Generated)
                return new HintResult { Kind = HintKind.NoLogicalMove, Message = "Open any cell first: the board is generated safely around your first click." };
            SolverResult analysis = LogicSolver.Analyze(board);
            if (analysis.Inconsistent)
                return new HintResult { Kind = HintKind.NoLogicalMove, Message = "The visible clues are inconsistent with the current assumptions." };

            int[] safe = new int[analysis.KnownSafe.Count];
            analysis.KnownSafe.CopyTo(safe);
            System.Array.Sort(safe);
            for (int i = 0; i < safe.Length; i++)
            {
                int cell = safe[i];
                if (board.IsRevealedAt(cell) || board.MarkAt(cell) == MarkState.Flag) continue;
                Deduction d = analysis.FindDeduction(cell);
                return new HintResult
                {
                    Kind = HintKind.SafeCell, CellIndex = cell, Deduction = d,
                    Message = "Logically safe move at " + board.CoordinateName(cell) + ": " + (d != null ? d.Explanation : "This cell is logically safe.")
                };
            }
            for (int i = 0; i < safe.Length; i++)
            {
                int cell = safe[i];
                if (board.IsRevealedAt(cell) || board.MarkAt(cell) == MarkState.None) continue;
                if (board.MarkAt(cell) == MarkState.Flag)
                {
                    Deduction d = analysis.FindDeduction(cell);
                    return new HintResult
                    {
                        Kind = HintKind.RemoveFlag, CellIndex = cell, Deduction = d,
                        Message = "Remove the flag at " + board.CoordinateName(cell) + ": it is logically safe. " + (d != null ? d.Explanation : string.Empty)
                    };
                }
            }
            int[] mines = new int[analysis.KnownMines.Count];
            analysis.KnownMines.CopyTo(mines);
            System.Array.Sort(mines);
            for (int i = 0; i < mines.Length; i++)
            {
                int cell = mines[i];
                if (board.IsRevealedAt(cell) || board.IsFlagged(cell)) continue;
                Deduction d = analysis.FindDeduction(cell);
                return new HintResult
                {
                    Kind = HintKind.MineCell, CellIndex = cell, Deduction = d,
                    Message = "Logically, " + board.CoordinateName(cell) + " is a mine; flag it. " + (d != null ? d.Explanation : "This cell is logically a mine.")
                };
            }
            return new HintResult
            {
                Kind = HintKind.NoLogicalMove,
                Message = "No immediate logical deduction exists. This position may require guessing."
            };
        }
    }
}
