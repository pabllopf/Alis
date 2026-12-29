// --------------------------------------------------------------------------
//  File:LogicSolver.cs
//  Alis: MINESWEEPER EVOLUTION - independent logical solver: single clues, subset rules and small combinations
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Minesweeper
{
    public sealed class Deduction
    {
        public int Cell = -1;
        public bool IsMine;
        public string Rule = string.Empty;
        public string Explanation = string.Empty;
    }

    public sealed class SolverResult
    {
        public readonly HashSet<int> KnownMines = new HashSet<int>();
        public readonly HashSet<int> KnownSafe = new HashSet<int>();
        public readonly List<Deduction> Deductions = new List<Deduction>();
        public bool Inconsistent;
        public bool HasProgress => KnownSafe.Count > 0 || KnownMines.Count > 0;

        public Deduction FindDeduction(int cell)
        {
            for (int i = 0; i < Deductions.Count; i++) if (Deductions[i].Cell == cell) return Deductions[i];
            return null;
        }
    }

    /// <summary>
    ///     Derives logically certain safe cells and mines from revealed clues only. Player flags are never
    ///     trusted as facts, so wrong flags cannot trick the hint engine into declaring a mine safe.
    /// </summary>
    public static class LogicSolver
    {
        private sealed class Constraint
        {
            public int Clue;
            public int[] Cells;
            public int Remaining;
        }

        public static SolverResult Analyze(MinesweeperBoard board)
        {
            SolverResult result = new SolverResult();
            if (board == null || !board.Generated || board.Status == BoardStatus.Won || board.Status == BoardStatus.Ready) return result;

            int maxIterations = board.CellCount + 16;
            int iteration = 0;
            while (iteration++ < maxIterations)
            {
                List<Constraint> constraints = BuildConstraints(board, result.KnownMines, result.KnownSafe, out bool inconsistent);
                if (inconsistent) { result.Inconsistent = true; return result; }

                bool added = ApplySingleAndSubsetRules(board, constraints, result);
                if (added) continue;

                // Only spend work on small combination checks when simpler rules are exhausted.
                added = ApplySmallCombinationRules(board, constraints, result);
                if (!added) break;
            }
            return result;
        }

        private static List<Constraint> BuildConstraints(MinesweeperBoard board, HashSet<int> knownMines, HashSet<int> knownSafe, out bool inconsistent)
        {
            inconsistent = false;
            List<Constraint> constraints = new List<Constraint>();
            int width = board.Width, height = board.Height;
            for (int clue = 0; clue < board.CellCount; clue++)
            {
                if (!board.IsRevealedAt(clue)) continue;
                int adjacent = board.AdjacentAt(clue);
                if (adjacent == 0) continue;
                List<int> unknown = new List<int>(8);
                int knownMineNeighbors = 0;
                int x = clue % width, y = clue / width;
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
                        int n = ny * width + nx;
                        if (board.IsRevealedAt(n)) continue;
                        if (knownMines.Contains(n)) { knownMineNeighbors++; continue; }
                        if (knownSafe.Contains(n)) continue;
                        unknown.Add(n);
                    }
                }
                int remaining = adjacent - knownMineNeighbors;
                if (remaining < 0 || remaining > unknown.Count) { inconsistent = true; return constraints; }
                if (unknown.Count == 0)
                {
                    if (remaining != 0) { inconsistent = true; return constraints; }
                    continue;
                }
                unknown.Sort();
                constraints.Add(new Constraint { Clue = clue, Cells = unknown.ToArray(), Remaining = remaining });
            }
            return constraints;
        }

        private static bool ApplySingleAndSubsetRules(MinesweeperBoard board, List<Constraint> constraints, SolverResult result)
        {
            bool added = false;
            for (int i = 0; i < constraints.Count; i++)
            {
                Constraint c = constraints[i];
                if (c.Remaining == 0)
                {
                    for (int k = 0; k < c.Cells.Length; k++)
                        if (AddDeduction(result, c.Cells[k], false, "Saturated clue",
                            "Clue at " + board.CoordinateName(c.Clue) + " already has all its mines accounted for, so " + board.CoordinateName(c.Cells[k]) + " is safe."))
                            added = true;
                }
                else if (c.Remaining == c.Cells.Length)
                {
                    for (int k = 0; k < c.Cells.Length; k++)
                        if (AddDeduction(result, c.Cells[k], true, "All remaining neighbours are mines",
                            "Clue at " + board.CoordinateName(c.Clue) + " needs " + c.Remaining + " mines and has exactly " + c.Cells.Length + " hidden neighbours, so " + board.CoordinateName(c.Cells[k]) + " is a mine."))
                            added = true;
                }
            }
            if (added) return true;

            Dictionary<int, List<int>> byCell = BuildConstraintIndex(constraints);
            HashSet<long> tested = new HashSet<long>();
            for (int i = 0; i < constraints.Count; i++)
            {
                Constraint small = constraints[i];
                for (int ci = 0; ci < small.Cells.Length; ci++)
                {
                    if (!byCell.TryGetValue(small.Cells[ci], out List<int> owners)) continue;
                    for (int oi = 0; oi < owners.Count; oi++)
                    {
                        int j = owners[oi];
                        if (j == i) continue;
                        long pairKey = i < j ? ((long)i << 32) | (uint)j : ((long)j << 32) | (uint)i;
                        if (!tested.Add(pairKey)) continue;
                        Constraint big = constraints[j];
                        if (small.Cells.Length >= big.Cells.Length) continue;
                        if (!IsSubset(small.Cells, big.Cells)) continue;
                        int diffCount = big.Cells.Length - small.Cells.Length;
                        int diffMines = big.Remaining - small.Remaining;
                        if (diffMines < 0 || diffMines > diffCount) continue;
                        if (diffMines != 0 && diffMines != diffCount) continue;
                        bool mines = diffMines == diffCount && diffCount > 0;
                        for (int b = 0; b < big.Cells.Length; b++)
                        {
                            int cell = big.Cells[b];
                            if (Array.BinarySearch(small.Cells, cell) >= 0) continue;
                            if (AddDeduction(result, cell, mines, "Subset comparison",
                                "Comparing clue " + board.CoordinateName(small.Clue) + " with clue " + board.CoordinateName(big.Clue) +
                                " isolates " + board.CoordinateName(cell) + " as " + (mines ? "a mine" : "safe") + "."))
                                added = true;
                        }
                    }
                }
            }
            return added;
        }

        private static bool ApplySmallCombinationRules(MinesweeperBoard board, List<Constraint> constraints, SolverResult result)
        {
            Dictionary<int, List<int>> byCell = BuildConstraintIndex(constraints);
            HashSet<long> tested = new HashSet<long>();
            bool added = false;
            const int maxUnion = 10;
            List<int> union = new List<int>(maxUnion);
            for (int i = 0; i < constraints.Count; i++)
            {
                for (int j = i + 1; j < constraints.Count; j++)
                {
                    Constraint a = constraints[i], b = constraints[j];
                    bool share = false;
                    for (int k = 0; k < a.Cells.Length && !share; k++)
                        if (byCell.TryGetValue(a.Cells[k], out List<int> owners) && owners.Contains(j)) share = true;
                    if (!share) continue;
                    union.Clear();
                    MergeUnion(a.Cells, b.Cells, union);
                    if (union.Count > maxUnion) continue;
                    long key = ((long)i << 32) | (uint)j;
                    if (!tested.Add(key)) continue;
                    int n = union.Count;
                    int solutions = 0;
                    int[] mineVotes = new int[n];
                    int[] safeVotes = new int[n];
                    int totalMasks = 1 << n;
                    for (int mask = 0; mask < totalMasks; mask++)
                    {
                        if (CountSelectedLocal(mask, union, a.Cells) != a.Remaining) continue;
                        if (CountSelectedLocal(mask, union, b.Cells) != b.Remaining) continue;
                        solutions++;
                        for (int u = 0; u < n; u++)
                        {
                            if ((mask & (1 << u)) != 0) mineVotes[u]++; else safeVotes[u]++;
                        }
                    }
                    if (solutions == 0) continue;
                    for (int u = 0; u < n; u++)
                    {
                        if (mineVotes[u] == solutions)
                        {
                            if (AddDeduction(result, union[u], true, "Small combination",
                                "Enumerating every valid assignment for clues " + board.CoordinateName(a.Clue) + " and " + board.CoordinateName(b.Clue) + " proves " + board.CoordinateName(union[u]) + " is a mine."))
                                added = true;
                        }
                        else if (safeVotes[u] == solutions)
                        {
                            if (AddDeduction(result, union[u], false, "Small combination",
                                "Enumerating every valid assignment for clues " + board.CoordinateName(a.Clue) + " and " + board.CoordinateName(b.Clue) + " proves " + board.CoordinateName(union[u]) + " is safe."))
                                added = true;
                        }
                    }
                }
            }
            return added;
        }

        private static int CountSelectedLocal(int mask, List<int> union, int[] cells)
        {
            int count = 0;
            for (int i = 0; i < cells.Length; i++)
            {
                int local = union.BinarySearch(cells[i]);
                if (local < 0) return -1;
                if ((mask & (1 << local)) != 0) count++;
            }
            return count;
        }

        private static void MergeUnion(int[] a, int[] b, List<int> result)
        {
            int i = 0, j = 0;
            while (i < a.Length && j < b.Length)
            {
                if (a[i] < b[j]) result.Add(a[i++]);
                else if (b[j] < a[i]) result.Add(b[j++]);
                else { result.Add(a[i]); i++; j++; }
            }
            while (i < a.Length) result.Add(a[i++]);
            while (j < b.Length) result.Add(b[j++]);
        }

        private static Dictionary<int, List<int>> BuildConstraintIndex(List<Constraint> constraints)
        {
            Dictionary<int, List<int>> index = new Dictionary<int, List<int>>();
            for (int i = 0; i < constraints.Count; i++)
            {
                for (int k = 0; k < constraints[i].Cells.Length; k++)
                {
                    int cell = constraints[i].Cells[k];
                    if (!index.TryGetValue(cell, out List<int> list)) { list = new List<int>(); index[cell] = list; }
                    list.Add(i);
                }
            }
            return index;
        }

        private static bool IsSubset(int[] small, int[] big)
        {
            int i = 0, j = 0;
            while (i < small.Length && j < big.Length)
            {
                if (small[i] == big[j]) { i++; j++; }
                else if (small[i] > big[j]) j++;
                else return false;
            }
            return i == small.Length;
        }

        private static bool AddDeduction(SolverResult result, int cell, bool isMine, string rule, string explanation)
        {
            if (isMine)
            {
                if (result.KnownMines.Contains(cell) || result.KnownSafe.Contains(cell)) return false;
                result.KnownMines.Add(cell);
            }
            else
            {
                if (result.KnownSafe.Contains(cell) || result.KnownMines.Contains(cell)) return false;
                result.KnownSafe.Add(cell);
            }
            result.Deductions.Add(new Deduction { Cell = cell, IsMine = isMine, Rule = rule, Explanation = explanation });
            return true;
        }
    }
}
