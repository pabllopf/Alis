// --------------------------------------------------------------------------
//  File:HintSystem.cs
//  Alis: MINESWEEPER EVOLUTION - safe deductions and explanations for hints
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.Minesweeper
{
    public enum HintKind { None, SafeCell, MineCell, RemoveFlag, NoLogicalMove, Disabled }

    public sealed class HintResult
    {
        public HintKind Kind;
        public int CellIndex = -1;
        public string Message = string.Empty;
        public Deduction Deduction;
    }

    /// <summary>Builds hints exclusively from LogicSolver deductions; never reads hidden mines directly.</summary>
    public static class HintSystem
    {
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
