// --------------------------------------------------------------------------
//  File:NoGuessGenerator.cs
//  Alis: MINESWEEPER EVOLUTION - bounded no-guess board generation validated by the logical solver
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;
using System.Diagnostics;

namespace Alis.Sample.Minesweeper
{
    /// <summary>
    ///     Repeatedly generates candidate boards and verifies that a logical solver can clear them after the
    ///     protected first reveal without guessing. A board is only reported as proven when the simulation succeeds.
    /// </summary>
    public static class NoGuessGenerator
    {
        /// <summary>
        /// Tries the generate mines using the specified config
        /// </summary>
        /// <param name="config">The config</param>
        /// <param name="firstIndex">The first index</param>
        /// <param name="seed">The seed</param>
        /// <param name="maxAttempts">The max attempts</param>
        /// <param name="mines">The mines</param>
        /// <param name="attempts">The attempts</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        public static bool TryGenerateMines(BoardConfig config, int firstIndex, ulong seed, int maxAttempts,
            out bool[] mines, out int attempts, out string error)
        {
            mines = null;
            attempts = 0;
            error = string.Empty;
            if (config == null || !config.Validate(out error)) return false;
            if (firstIndex < 0 || firstIndex >= config.CellCount) { error = "Invalid first-click cell."; return false; }
            List<int> protectedSet = MineGenerator.BuildProtectedSet(config, firstIndex, config.ProtectNeighbors);
            if (config.Mines > config.CellCount - protectedSet.Count) protectedSet = new List<int> { firstIndex };
            int limit = System.Math.Max(1, maxAttempts);
            Stopwatch budget = Stopwatch.StartNew();
            for (int attempt = 0; attempt < limit; attempt++)
            {
                if (attempt > 0 && budget.ElapsedMilliseconds >= 1500) { error = "No-guess generation stopped after the time budget."; break; }
                attempts = attempt + 1;
                ulong attemptSeed = SeedService.Mix(seed, (ulong)(attempt + 1) * 0xA0761D6478BD642FUL);
                bool[] candidate = MineGenerator.Generate(config, protectedSet, attemptSeed);
                MinesweeperBoard simulation = MinesweeperBoard.CreatePreset(config, attemptSeed, candidate, true);
                MoveResult first = simulation.Reveal(firstIndex);
                if (first.Lost) continue;
                if (simulation.Status == BoardStatus.Won || CanSolveLogically(simulation))
                {
                    mines = candidate;
                    return true;
                }
            }
            error = "No logically solvable layout was found within " + limit + " attempts.";
            return false;
        }

        /// <summary>Simulates only logically proven safe moves on a board copy.</summary>
        public static bool CanSolveLogically(MinesweeperBoard board)
        {
            if (board == null) return false;
            MinesweeperBoard simulation = board.Clone();
            if (simulation.Status == BoardStatus.Won) return true;
            if (simulation.Status != BoardStatus.Playing) return false;
            int guard = 0;
            while (simulation.Status == BoardStatus.Playing && guard++ < simulation.CellCount + 8)
            {
                SolverResult analysis = LogicSolver.Analyze(simulation);
                if (analysis.KnownSafe.Count == 0) return false;
                List<int> safe = new List<int>(analysis.KnownSafe);
                safe.Sort();
                bool opened = false;
                for (int i = 0; i < safe.Count; i++)
                {
                    int cell = safe[i];
                    if (simulation.IsRevealedAt(cell) || simulation.IsFlagged(cell)) continue;
                    MoveResult result = simulation.Reveal(cell);
                    if (result.Lost) return false;
                    if (result.Changed) opened = true;
                    if (simulation.Status == BoardStatus.Won) return true;
                }
                if (!opened) return false;
            }
            return simulation.Status == BoardStatus.Won;
        }
    }
}
