using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Alis.Sample.Minesweeper;
using Xunit;

namespace Alis.Sample.Minesweeper.Tests
{
    /// <summary>
    /// The board logic tests class
    /// </summary>
    public sealed class BoardLogicTests
    {
        /// <summary>
        /// Configs the w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="mines">The mines</param>
        /// <param name="protectNeighbors">The protect neighbors</param>
        /// <param name="questions">The questions</param>
        /// <returns>The board config</returns>
        private static BoardConfig Config(int w, int h, int mines, bool protectNeighbors = true, bool questions = true)
            => new BoardConfig { Width = w, Height = h, Mines = mines, ProtectNeighbors = protectNeighbors, AllowQuestionMarks = questions };

        /// <summary>
        /// Mineses the width
        /// </summary>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="indices">The indices</param>
        /// <returns>The mines</returns>
        private static bool[] Mines(int width, int height, params int[] indices)
        {
            bool[] mines = new bool[width * height];
            foreach (int i in indices) mines[i] = true;
            return mines;
        }

        /// <summary>
        /// Presets the width
        /// </summary>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="mineIndices">The mine indices</param>
        /// <returns>The minesweeper board</returns>
        private static MinesweeperBoard Preset(int width, int height, params int[] mineIndices)
            => MinesweeperBoard.CreatePreset(Config(width, height, mineIndices.Length), 1, Mines(width, height, mineIndices));

        /// <summary>
        /// Tests that generator should place exact mine count without duplicates or out of bounds cells
        /// </summary>
        [Fact]
        public void Generator_ShouldPlaceExactMineCountWithoutDuplicatesOrOutOfBoundsCells()
        {
            foreach (DifficultyDefinition def in DifficultyCatalog.All)
            {
                BoardConfig cfg = def.ToConfig();
                bool[] mines = MineGenerator.Generate(cfg, MineGenerator.BuildProtectedSet(cfg, 0, true), 123456789UL);
                Assert.Equal(cfg.CellCount, mines.Length);
                Assert.Equal(cfg.Mines, mines.Count(m => m));
                HashSet<int> seen = new HashSet<int>();
                for (int i = 0; i < mines.Length; i++)
                    if (mines[i]) Assert.True(seen.Add(i));
                Assert.Equal(cfg.Mines, seen.Count);
                Assert.All(seen, i => Assert.InRange(i, 0, cfg.CellCount - 1));
            }
        }

        /// <summary>
        /// Tests that generator should keep protected cells mine free
        /// </summary>
        [Fact]
        public void Generator_ShouldKeepProtectedCellsMineFree()
        {
            BoardConfig cfg = Config(9, 9, 10);
            int first = 40;
            List<int> protectedCells = MineGenerator.BuildProtectedSet(cfg, first, true);
            Assert.Equal(9, protectedCells.Count);
            bool[] mines = MineGenerator.Generate(cfg, protectedCells, 77UL);
            Assert.All(protectedCells, c => Assert.False(mines[c]));
            Assert.Equal(10, mines.Count(m => m));
        }

        /// <summary>
        /// Tests that generator should be deterministic for the same seed
        /// </summary>
        [Fact]
        public void Generator_ShouldBeDeterministicForTheSameSeed()
        {
            BoardConfig cfg = Config(16, 16, 40);
            List<int> protectedCells = MineGenerator.BuildProtectedSet(cfg, 100, true);
            bool[] a = MineGenerator.Generate(cfg, protectedCells, 987654321UL);
            bool[] b = MineGenerator.Generate(cfg, protectedCells, 987654321UL);
            bool[] c = MineGenerator.Generate(cfg, protectedCells, 987654322UL);
            Assert.Equal(a, b);
            Assert.NotEqual(a, c);
        }

        /// <summary>
        /// Tests that first reveal should never hit a mine even on tiny dense boards
        /// </summary>
        [Fact]
        public void FirstReveal_ShouldNeverHitAMine_EvenOnTinyDenseBoards()
        {
            BoardConfig[] configs =
            {
                Config(9, 9, 10), Config(16, 16, 40), Config(2, 2, 3), Config(2, 3, 5), Config(3, 3, 8),
                Config(4, 4, 15), Config(5, 5, 24), Config(40, 30, 300)
            };
            foreach (BoardConfig cfg in configs)
            {
                for (int first = 0; first < cfg.CellCount; first += Math.Max(1, cfg.CellCount / 11))
                {
                    for (ulong seed = 1; seed <= 3; seed++)
                    {
                        MinesweeperBoard board = new MinesweeperBoard(cfg, seed * 1009UL + (ulong)first);
                        MoveResult r = board.Reveal(first);
                        Assert.False(r.Lost, "First click hit a mine at " + first + " on " + cfg.Signature);
                        Assert.True(board.Generated);
                        Assert.False(board.IsMineAt(first));
                        if (board.MineCount == board.CellCount - 1) Assert.Equal(BoardStatus.Won, board.Status);
                        else if (board.MineCount > 0) Assert.Equal(BoardStatus.Playing, board.Status);
                    }
                }
            }
        }

        /// <summary>
        /// Tests that first reveal should protect neighbours when capacity allows and fallback on dense boards
        /// </summary>
        [Fact]
        public void FirstReveal_ShouldProtectNeighboursWhenCapacityAllowsAndFallbackOnDenseBoards()
        {
            BoardConfig cfg = Config(9, 9, 10);
            MinesweeperBoard board = new MinesweeperBoard(cfg, 55UL);
            int first = 40;
            board.Reveal(first);
            List<int> protectedCells = MineGenerator.BuildProtectedSet(cfg, first, true);
            foreach (int c in protectedCells) Assert.False(board.IsMineAt(c));
            Assert.True(board.Generated);

            BoardConfig tight = Config(3, 3, 8);
            for (int f = 0; f < 9; f++)
            {
                MinesweeperBoard dense = new MinesweeperBoard(tight, 100UL + (ulong)f);
                MoveResult r = dense.Reveal(f);
                Assert.False(r.Lost);
                Assert.False(dense.IsMineAt(f));
                Assert.Equal(8, Enumerable.Range(0, 9).Count(i => dense.IsMineAt(i)));
            }
        }

        /// <summary>
        /// Tests that adjacency should count all eight neighbours and handle edges corner and isolated mines
        /// </summary>
        [Fact]
        public void Adjacency_ShouldCountAllEightNeighboursAndHandleEdgesCornerAndIsolatedMines()
        {
            MinesweeperBoard corner = Preset(3, 3, 0, 1, 3);
            Assert.Equal(2, corner.AdjacentAt(0));
            Assert.Equal(2, corner.AdjacentAt(1));
            Assert.Equal(1, corner.AdjacentAt(2));
            Assert.Equal(2, corner.AdjacentAt(3));
            Assert.Equal(3, corner.AdjacentAt(4));
            Assert.Equal(1, corner.AdjacentAt(5));
            Assert.Equal(1, corner.AdjacentAt(6));
            Assert.Equal(1, corner.AdjacentAt(7));
            Assert.Equal(0, corner.AdjacentAt(8));

            MinesweeperBoard isolated = Preset(4, 3, 6); // interior mine at (2,1) in 4x3 has eight neighbours
            int total = 0;
            for (int i = 0; i < isolated.CellCount; i++)
            {
                total += isolated.AdjacentAt(i);
                Assert.InRange(isolated.AdjacentAt(i), 0, 8);
            }
            Assert.Equal(8, total);
            Assert.Equal(1, isolated.AdjacentAt(1));
            Assert.Equal(1, isolated.AdjacentAt(2));
            Assert.Equal(1, isolated.AdjacentAt(3));
            Assert.Equal(1, isolated.AdjacentAt(5));
            Assert.Equal(1, isolated.AdjacentAt(7));
            Assert.Equal(0, isolated.AdjacentAt(0));
            Assert.Equal(0, isolated.AdjacentAt(4));
            Assert.Equal(0, isolated.AdjacentAt(8));
            Assert.Equal(0, isolated.AdjacentAt(6)); // the mine cell itself does not count itself
        }

        /// <summary>
        /// Tests that empty expansion should reveal all connected zeros and their numbered frontier
        /// </summary>
        [Fact]
        public void EmptyExpansion_ShouldRevealAllConnectedZerosAndTheirNumberedFrontier()
        {
            MinesweeperBoard board = Preset(6, 6, 35); // single mine at bottom-right corner
            MoveResult result = board.Reveal(0);
            Assert.True(result.Changed);
            Assert.True(result.Won);
            Assert.Equal(BoardStatus.Won, board.Status);
            Assert.Equal(35, result.Revealed.Count);
            Assert.Equal(35, board.RevealedSafeCount);
            for (int i = 0; i < 36; i++)
            {
                if (i == 35) Assert.True(board.IsMineAt(i));
                else Assert.True(board.IsRevealedAt(i));
            }
        }

        /// <summary>
        /// Tests that expansion should be iterative and reveal large empty areas in stable time
        /// </summary>
        [Fact]
        public void Expansion_ShouldBeIterativeAndRevealLargeEmptyAreasInStableTime()
        {
            MinesweeperBoard board = Preset(40, 30, 1199); // only bottom-right cell is a mine
            Stopwatch watch = Stopwatch.StartNew();
            MoveResult result = board.Reveal(0);
            watch.Stop();
            Assert.True(result.Won);
            Assert.Equal(1199, result.Revealed.Count);
            Assert.True(watch.ElapsedMilliseconds < 2000, "Flood expansion took too long: " + watch.ElapsedMilliseconds + " ms");
            Assert.Equal(40, board.Width);
            Assert.Equal(30, board.Height);
        }

        /// <summary>
        /// Tests that flags and question marks should cycle without revealing or changing mines
        /// </summary>
        [Fact]
        public void FlagsAndQuestionMarks_ShouldCycleWithoutRevealingOrChangingMines()
        {
            MinesweeperBoard board = new MinesweeperBoard(Config(3, 3, 1), 1UL);
            string minesBefore = board.MineBits();
            MarkChange first = board.CycleMark(0);
            Assert.True(first.Changed);
            Assert.Equal(MarkState.Flag, board.MarkAt(0));
            Assert.Equal(1, board.FlagsPlaced);
            Assert.Equal(0, board.MinesRemaining);
            Assert.False(board.IsRevealedAt(0));
            MoveResult blocked = board.Reveal(0);
            Assert.False(blocked.Changed);
            Assert.False(board.Generated); // clicking a flagged cell does not generate/consume the first click
            MarkChange second = board.CycleMark(0);
            Assert.Equal(MarkState.Question, board.MarkAt(0));
            Assert.Equal(0, board.FlagsPlaced);
            Assert.Equal(1, board.QuestionsPlaced);
            Assert.Equal(1, board.MinesRemaining);
            MarkChange third = board.CycleMark(0);
            Assert.Equal(MarkState.None, board.MarkAt(0));
            Assert.Equal(0, board.QuestionsPlaced);
            Assert.Equal(minesBefore, board.MineBits());
            Assert.False(board.IsRevealedAt(0));

            board.ToggleFlag(1);
            Assert.Equal(MarkState.Flag, board.MarkAt(1));
            board.ToggleFlag(1);
            Assert.Equal(MarkState.None, board.MarkAt(1));
            board.ToggleQuestion(2);
            Assert.Equal(MarkState.Question, board.MarkAt(2));
            board.ToggleQuestion(2);
            Assert.Equal(MarkState.None, board.MarkAt(2));
        }

        /// <summary>
        /// Tests that flags only configuration should not allow questions
        /// </summary>
        [Fact]
        public void FlagsOnlyConfiguration_ShouldNotAllowQuestions()
        {
            BoardConfig cfg = Config(4, 4, 3, true, false);
            MinesweeperBoard board = new MinesweeperBoard(cfg, 5UL);
            board.CycleMark(0);
            Assert.Equal(MarkState.Flag, board.MarkAt(0));
            board.CycleMark(0);
            Assert.Equal(MarkState.None, board.MarkAt(0));
            MarkChange q = board.ToggleQuestion(1);
            Assert.False(q.Changed);
            Assert.Equal(MarkState.None, board.MarkAt(1));
        }

        /// <summary>
        /// Tests that revealed cells should not accept marks and flagged cells must not auto reveal
        /// </summary>
        [Fact]
        public void RevealedCells_ShouldNotAcceptMarksAndFlaggedCellsMustNotAutoReveal()
        {
            MinesweeperBoard board = Preset(6, 6, 35);
            board.ToggleFlag(20); // safe frontier/empty cell
            MoveResult r = board.Reveal(0);
            Assert.True(r.Changed);
            Assert.False(board.IsRevealedAt(20));
            Assert.Equal(MarkState.Flag, board.MarkAt(20));
            Assert.False(board.Status == BoardStatus.Won);
            Assert.True(board.CycleMark(20).Changed); // flag -> question
            Assert.Equal(MarkState.Question, board.MarkAt(20));
            Assert.False(board.IsRevealedAt(20));
            board.CycleMark(20); // question -> none
            Assert.Equal(MarkState.None, board.MarkAt(20));
            Assert.False(board.IsRevealedAt(20));
            MoveResult win = board.Reveal(20);
            Assert.True(win.Won);
            Assert.Equal(BoardStatus.Won, board.Status);
            Assert.False(board.CycleMark(0).Changed);
            Assert.Equal(MarkState.None, board.MarkAt(0));
        }

        /// <summary>
        /// Tests that flag counter should track placement removal and surplus
        /// </summary>
        [Fact]
        public void FlagCounter_ShouldTrackPlacementRemovalAndSurplus()
        {
            MinesweeperBoard board = Preset(3, 3, 7, 8);
            Assert.Equal(2, board.MinesRemaining);
            board.ToggleFlag(1);
            board.ToggleFlag(2);
            Assert.Equal(2, board.FlagsPlaced);
            Assert.Equal(0, board.MinesRemaining);
            board.ToggleFlag(4);
            Assert.Equal(3, board.FlagsPlaced);
            Assert.Equal(-1, board.MinesRemaining);
            board.ToggleFlag(2);
            Assert.Equal(2, board.FlagsPlaced);
            Assert.Equal(0, board.MinesRemaining);
            board.Reveal(0); // zero expansion skips flagged cells
            Assert.False(board.IsRevealedAt(1));
            Assert.False(board.IsRevealedAt(4));
            Assert.Equal(2, board.FlagsPlaced);
        }

        /// <summary>
        /// Tests that chord should open unflagged neighbours only when flag count matches
        /// </summary>
        [Fact]
        public void Chord_ShouldOpenUnflaggedNeighboursOnlyWhenFlagCountMatches()
        {
            MinesweeperBoard board = Preset(3, 3, 1, 3); // mines at (1,0) and (0,1); clue at (0,0) = 2
            board.Reveal(0);
            Assert.Equal(2, board.AdjacentAt(0));
            Assert.False(board.Chord(0).Changed); // no flags yet
            board.CycleMark(1); // correct flag
            Assert.False(board.Chord(0).Changed); // only one flag for clue 2
            board.CycleMark(3); // second correct flag
            MoveResult chord = board.Chord(0);
            Assert.True(chord.Changed);
            Assert.Equal(1, chord.ChordOpened);
            Assert.Contains(4, chord.Revealed); // (1,1) is the only hidden unflagged neighbour
            Assert.True(board.IsRevealedAt(4));
            Assert.False(board.IsRevealedAt(1));
            Assert.False(board.IsRevealedAt(3));
            Assert.Equal(BoardStatus.Playing, board.Status);
            Assert.False(board.Chord(0).Changed); // nothing left to open
            Assert.False(board.Chord(8).Changed); // chord on unrevealed cell does nothing
        }

        /// <summary>
        /// Tests that chord with incorrect flag placement can detonate a mine
        /// </summary>
        [Fact]
        public void Chord_WithIncorrectFlagPlacementCanDetonateAMine()
        {
            MinesweeperBoard board = Preset(3, 3, 1, 3); // mines at (1,0), (0,1); clue at (0,0)=2
            board.Reveal(0);
            board.CycleMark(4); // wrong flag on safe (1,1)
            board.CycleMark(3); // correct flag on (0,1)
            MoveResult chord = board.Chord(0); // opens (1,0), which is a mine
            Assert.True(chord.Lost);
            Assert.Equal(1, chord.TriggeredMine);
            Assert.Equal(BoardStatus.Lost, board.Status);
            Assert.Equal(LossReason.Mine, board.LossReason);
            Assert.Equal(1, chord.ChordOpened);
            Assert.False(board.Chord(0).Changed);
        }

        /// <summary>
        /// Tests that victory should only trigger when every safe cell is revealed
        /// </summary>
        [Fact]
        public void Victory_ShouldOnlyTriggerWhenEverySafeCellIsRevealed()
        {
            MinesweeperBoard board = Preset(4, 4, 15); // bottom-right mine; reveal corner opens all 15 safe cells
            MoveResult r = board.Reveal(0);
            Assert.True(r.Won);
            Assert.Equal(BoardStatus.Won, board.Status);
            Assert.Equal(0, board.UnrevealedSafeCount());

            MinesweeperBoard partial = Preset(3, 3, 1);
            partial.Reveal(0); // numbered cell, does not flood
            Assert.False(partial.Status == BoardStatus.Won);
            Assert.Equal(7, partial.UnrevealedSafeCount());

            MinesweeperBoard flagged = Preset(4, 4, 15);
            flagged.ToggleFlag(1); // safe cell blocks flood and remains unrevealed
            flagged.Reveal(0);
            Assert.False(flagged.Status == BoardStatus.Won);
            Assert.Equal(1, flagged.UnrevealedSafeCount());
            flagged.CycleMark(1); // flagged -> question
            flagged.CycleMark(1); // question -> none
            MoveResult finish = flagged.Reveal(1);
            Assert.True(finish.Won);
            Assert.Equal(BoardStatus.Won, flagged.Status);
        }

        /// <summary>
        /// Tests that player loss should expose detonated mine and keep counts for presentation
        /// </summary>
        [Fact]
        public void PlayerLoss_ShouldExposeDetonatedMineAndKeepCountsForPresentation()
        {
            MinesweeperBoard board = Preset(3, 3, 1, 8);
            board.Reveal(0);
            board.CycleMark(2); // wrong flag on safe cell (2,0)
            MoveResult loss = board.Reveal(8);
            Assert.True(loss.Lost);
            Assert.Equal(8, loss.TriggeredMine);
            Assert.Equal(BoardStatus.Lost, board.Status);
            Assert.Equal(LossReason.Mine, board.LossReason);
            Assert.Equal(1, board.IncorrectFlagCount());
            Assert.Equal(0, board.CorrectFlagCount());
            Assert.True(board.IsMineAt(8));
            Assert.True(board.IsRevealedAt(8));
            Assert.False(board.IsRevealedAt(2)); // safe cells stay hidden
            Assert.False(board.CycleMark(2).Changed);
            Assert.False(board.Reveal(2).Changed);
        }

        /// <summary>
        /// Tests that restart and reset should produce fresh valid boards
        /// </summary>
        [Fact]
        public void RestartAndReset_ShouldProduceFreshValidBoards()
        {
            BoardConfig cfg = Config(9, 9, 10);
            MinesweeperBoard board = new MinesweeperBoard(cfg, 111UL);
            board.Reveal(40);
            board.ToggleFlag(0);
            long revision = board.Revision;
            board.Reset(222UL);
            Assert.Equal(222UL, board.Seed);
            Assert.False(board.Generated);
            Assert.Equal(BoardStatus.Ready, board.Status);
            Assert.Equal(0, board.FlagsPlaced);
            Assert.Equal(0, board.RevealedSafeCount);
            Assert.All(Enumerable.Range(0, 81), i => { Assert.False(board.IsRevealedAt(i)); Assert.False(board.IsMineAt(i)); });
            Assert.True(board.Revision > revision);
            Assert.False(board.Reveal(40).Lost);
            Assert.Equal(10, Enumerable.Range(0, 81).Count(i => board.IsMineAt(i)));
        }

        /// <summary>
        /// Tests that large board should keep generation and expansion responsive
        /// </summary>
        [Fact]
        public void LargeBoard_ShouldKeepGenerationAndExpansionResponsive()
        {
            BoardConfig cfg = Config(40, 30, 300);
            Stopwatch watch = Stopwatch.StartNew();
            MinesweeperBoard board = new MinesweeperBoard(cfg, 2026UL);
            board.Reveal(615);
            Assert.Equal(300, Enumerable.Range(0, 1200).Count(i => board.IsMineAt(i)));
            for (int i = 0; i < board.CellCount; i++) Assert.InRange(board.AdjacentAt(i), 0, 8);
            watch.Stop();
            Assert.True(watch.ElapsedMilliseconds < 2000, "Large-board generation was too slow: " + watch.ElapsedMilliseconds + " ms");
            Assert.Equal(30, board.Height);
            Assert.Equal(40, board.Width);
        }

        /// <summary>
        /// Tests that validation should reject impossible configurations
        /// </summary>
        [Fact]
        public void Validation_ShouldRejectImpossibleConfigurations()
        {
            Assert.False(Config(1, 9, 2).Validate(out _));
            Assert.False(Config(9, 1, 2).Validate(out _));
            Assert.False(Config(61, 9, 10).Validate(out _));
            Assert.False(Config(9, 41, 10).Validate(out _));
            Assert.False(Config(9, 9, -1).Validate(out _));
            Assert.False(Config(9, 9, 81).Validate(out _));
            Assert.True(Config(60, 40, 10).Validate(out _)); // maximum allowed area is exactly 2400 cells
            Assert.True(Config(9, 9, 10).Validate(out _));
            Assert.True(Config(2, 2, 3).Validate(out _));
            Assert.True(Config(2, 2, 0).Validate(out _));
        }
    }
}
