using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Sample.Tetris;
using Xunit;

namespace Alis.Sample.Tetris.Tests
{
    /// <summary>
    /// The gameplay tests class
    /// </summary>
    public sealed class GameplayTests
    {
        /// <summary>
        /// Tests that lines single line clears and upper rows descend
        /// </summary>
        [Fact]
        public void Lines_SingleLineClearsAndUpperRowsDescend()
        {
            TetrisGame game = TestSupport.NewGame();
            TestSupport.SetupSingleLine(game);
            game.ForceLock();

            Assert.Equal(1, game.LinesCleared);
            Assert.Equal(100, game.Score);
            Assert.Equal(1, game.SingleLines);
            Assert.Equal(0, game.DoubleLines);
            Assert.Equal(0, game.PerfectClears);
            Assert.Equal(1, game.Combo);
            Assert.Equal(1, game.MaxCombo);
            Assert.Equal(1, game.Board.CountOccupiedCells());
            Assert.True(game.Board.IsOccupied(0, 21));
            Assert.Equal(TetrominoType.O, game.Board.CellAt(0, 21).Type);
            Assert.False(game.Board.IsOccupied(0, 20));
            Assert.Equal(1, game.LinesFromPiece((int)TetrominoType.I));
            Assert.Equal(GameStatePlaying(game), game.State);

            List<GameEvent> events = new List<GameEvent>();
            game.DrainEvents(events);
            GameEvent clear = events.Single(e => e.Type == GameEventType.LineClear);
            Assert.Equal(1, clear.Lines);
            Assert.Equal(100, clear.Points);
            Assert.Equal(1, clear.Combo);
            Assert.True((clear.RowMask & (1 << 21)) != 0);
            Assert.DoesNotContain(events, e => e.Type == GameEventType.Tetris);
            Assert.DoesNotContain(events, e => e.Type == GameEventType.TSpin);
        }

        /// <summary>
        /// Tests that lines multiple lines clear simultaneously
        /// </summary>
        [Fact]
        public void Lines_MultipleLinesClearSimultaneously()
        {
            TetrisGame doubles = TestSupport.NewGame();
            TestSupport.SetupDoubleLine(doubles);
            doubles.ForceLock();
            Assert.Equal(2, doubles.LinesCleared);
            Assert.Equal(300, doubles.Score);
            Assert.Equal(1, doubles.DoubleLines);
            Assert.Equal(1, doubles.Board.CountOccupiedCells());
            Assert.True(doubles.Board.IsOccupied(0, 20));
            Assert.False(doubles.Board.IsOccupied(0, 21));
            Assert.True(doubles.CreateResult().ScoredDouble);
            List<GameEvent> de = new List<GameEvent>();
            doubles.DrainEvents(de);
            Assert.Contains(de, e => e.Type == GameEventType.LineClear && e.Lines == 2);
            Assert.DoesNotContain(de, e => e.Type == GameEventType.Tetris);

            TetrisGame triples = TestSupport.NewGame();
            TestSupport.SetupTripleLine(triples);
            triples.ForceLock();
            Assert.Equal(3, triples.LinesCleared);
            Assert.Equal(500, triples.Score);
            Assert.Equal(1, triples.TripleLines);
            Assert.Equal(2, triples.Board.CountOccupiedCells());
            Assert.True(triples.Board.IsOccupied(0, 21));
            Assert.True(triples.Board.IsOccupied(9, 21));
            Assert.False(triples.Board.IsOccupied(9, 20));
            Assert.True(triples.CreateResult().ScoredTriple);
            List<GameEvent> te = new List<GameEvent>();
            triples.DrainEvents(te);
            Assert.Contains(te, e => e.Type == GameEventType.LineClear && e.Lines == 3);
            Assert.DoesNotContain(te, e => e.Type == GameEventType.Tetris);

            TetrisGame tetris = TestSupport.NewGame();
            TestSupport.SetupTetris(tetris);
            tetris.ForceLock();
            Assert.Equal(4, tetris.LinesCleared);
            Assert.Equal(800, tetris.Score);
            Assert.Equal(1, tetris.QuadLines);
            Assert.Equal(1, tetris.Tetrises);
            Assert.Equal(1, tetris.ConsecutiveTetrises);
            Assert.Equal(1, tetris.Board.CountOccupiedCells());
            Assert.True(tetris.Board.IsOccupied(0, 21));
            Assert.True(tetris.CreateResult().ScoredTetris);
            List<GameEvent> qe = new List<GameEvent>();
            tetris.DrainEvents(qe);
            Assert.Contains(qe, e => e.Type == GameEventType.LineClear && e.Lines == 4);
            Assert.Contains(qe, e => e.Type == GameEventType.Tetris);
        }

        /// <summary>
        /// Tests that lines clear full lines shifts only rows above and keeps partial rows
        /// </summary>
        [Fact]
        public void Lines_ClearFullLinesShiftsOnlyRowsAboveAndKeepsPartialRows()
        {
            TetrisBoard board = new TetrisBoard();
            for (int x = 0; x < TetrisBoard.Width; x++) board.SetCell(x, 21, TetrominoType.I);
            board.SetCell(2, 20, TetrominoType.L);
            board.SetCell(9, 19, TetrominoType.T);
            board.SetCell(3, 18, TetrominoType.S);
            int cleared = board.ClearFullLines(out List<int> rows);
            Assert.Equal(1, cleared);
            Assert.Single(rows);
            Assert.Equal(21, rows[0]);
            Assert.Equal(3, board.CountOccupiedCells());
            Assert.Equal(TetrominoType.L, board.CellAt(2, 21).Type);
            Assert.Equal(TetrominoType.T, board.CellAt(9, 20).Type);
            Assert.Equal(TetrominoType.S, board.CellAt(3, 19).Type);
            Assert.False(board.IsOccupied(0, 21));
            Assert.False(board.IsOccupied(2, 20));
            Assert.False(board.IsOccupied(18, 0));

            // No full row leaves every cell untouched.
            string before = board.EncodeCells();
            Assert.Equal(0, board.ClearFullLines(out List<int> none));
            Assert.Empty(none);
            Assert.Equal(before, board.EncodeCells());

            // Four full rows clear together and everything above drops four rows.
            TetrisBoard quad = new TetrisBoard();
            for (int y = 18; y <= 21; y++)
                for (int x = 0; x < TetrisBoard.Width; x++) quad.SetCell(x, y, TetrominoType.Z);
            quad.SetCell(4, 16, TetrominoType.J);
            quad.SetCell(5, 17, TetrominoType.L);
            Assert.Equal(4, quad.ClearFullLines(out List<int> quadRows));
            Assert.Equal(4, quadRows.Count);
            Assert.Equal(TetrominoType.J, quad.CellAt(4, 20).Type);
            Assert.Equal(TetrominoType.L, quad.CellAt(5, 21).Type);
            Assert.Equal(2, quad.CountOccupiedCells());
        }

        /// <summary>
        /// Tests that scoring classic table and level multiplier are exact
        /// </summary>
        [Fact]
        public void Scoring_ClassicTableAndLevelMultiplierAreExact()
        {
            foreach (int level in new[] { 1, 3, 7 })
            {
                TetrisGame one = TestSupport.NewGame(o => { o.StartLevel = level; o.LevelProgression = false; });
                TestSupport.SetupSingleLine(one); one.ForceLock();
                Assert.Equal(100 * level, one.Score);

                TetrisGame two = TestSupport.NewGame(o => { o.StartLevel = level; o.LevelProgression = false; });
                TestSupport.SetupDoubleLine(two); two.ForceLock();
                Assert.Equal(300 * level, two.Score);

                TetrisGame three = TestSupport.NewGame(o => { o.StartLevel = level; o.LevelProgression = false; });
                TestSupport.SetupTripleLine(three); three.ForceLock();
                Assert.Equal(500 * level, three.Score);

                TetrisGame four = TestSupport.NewGame(o => { o.StartLevel = level; o.LevelProgression = false; });
                TestSupport.SetupTetris(four); four.ForceLock();
                Assert.Equal(800 * level, four.Score);
            }

            // Hard drop and soft drop points are additive and configurable.
            TetrisGame drops = TestSupport.NewGame(o => { o.HardDropScorePerCell = 5; o.SoftDropScorePerCell = 3; o.StartLevel = 2; o.LevelProgression = false; o.LockDelay = 10; });
            drops.SetSoftDrop(true);
            drops.Update(0.16); // level 2 gravity is 0.793, soft drop interval is ~0.0397 -> 2 or 3 cells
            int softCells = drops.SoftDropCells;
            Assert.True(softCells >= 2);
            Assert.Equal(softCells * 3, drops.Score);
            drops.SetSoftDrop(false);
            int distance = drops.HardDrop();
            Assert.True(distance > 0);
            Assert.Equal(softCells * 3 + distance * 5, drops.Score);
        }

        /// <summary>
        /// Tests that gravity curve is monotonic safe and driven by level
        /// </summary>
        [Fact]
        public void Gravity_CurveIsMonotonicSafeAndDrivenByLevel()
        {
            double previous = double.MaxValue;
            for (int level = 1; level <= 20; level++)
            {
                double seconds = GravityTable.GetBaseSeconds(level);
                Assert.False(double.IsNaN(seconds));
                Assert.False(double.IsInfinity(seconds));
                Assert.True(seconds > 0);
                Assert.True(seconds <= previous + 1e-12, "Gravity must never slow down at level " + level);
                previous = seconds;
            }
            Assert.Equal(1.0, GravityTable.GetBaseSeconds(1), 6);
            Assert.True(GravityTable.GetBaseSeconds(10) < 0.1);
            Assert.True(GravityTable.GetBaseSeconds(20) < GravityTable.GetBaseSeconds(15));
            Assert.Equal(GravityTable.MinimumGravitySeconds, GravityTable.GetBaseSeconds(1000));
            Assert.Equal(0.05, GravityTable.GetSeconds(1, 0.0), 9); // scale is clamped to a safe positive minimum
            Assert.Equal(GravityTable.MinimumGravitySeconds, GravityTable.GetSeconds(1000, 0.05));
            Assert.True(GravityTable.GetSeconds(5, 2.0) >= GravityTable.GetSeconds(5, 1.0));
            Assert.False(double.IsNaN(GravityTable.GetSeconds(50, double.NaN)));

            TetrisGame slow = TestSupport.NewGame(o => { o.StartLevel = 1; o.GravityScale = 1.0; o.LockDelay = 10; o.LevelProgression = false; });
            Assert.Equal(1.0, slow.GravitySeconds, 6);
            slow.Update(0.999);
            Assert.Equal(0, slow.Current.Y);
            slow.Update(1.0 / 120.0);
            Assert.Equal(1, slow.Current.Y);
            slow.Update(0.99);
            Assert.Equal(1, slow.Current.Y);
            slow.Update(0.02);
            Assert.Equal(2, slow.Current.Y);

            TetrisGame fast = TestSupport.NewGame(o => { o.StartLevel = 10; o.GravityScale = 1.0; o.LockDelay = 10; o.LevelProgression = false; });
            Assert.True(fast.GravitySeconds < 0.1);
            fast.Update(0.07);
            Assert.True(fast.Current.Y >= 1);

            TetrisGame heavy = TestSupport.NewGame(o => { o.StartLevel = 10; o.GravityScale = 2.0; o.LockDelay = 10; o.LevelProgression = false; });
            TetrisGame normal = TestSupport.NewGame(o => { o.StartLevel = 10; o.GravityScale = 1.0; o.LockDelay = 10; o.LevelProgression = false; });
            Assert.True(heavy.GravitySeconds > normal.GravitySeconds);
        }

        /// <summary>
        /// Tests that gravity result is independent of frame rate
        /// </summary>
        [Fact]
        public void Gravity_ResultIsIndependentOfFrameRate()
        {
            TetrisGame a = TestSupport.NewGame(o => { o.LockDelay = 10; o.LevelProgression = false; });
            TetrisGame b = TestSupport.NewGame(o => { o.LockDelay = 10; o.LevelProgression = false; });
            for (int i = 0; i < 63; i++) a.Update(1.0 / 30.0); // 2.1 seconds at 30 FPS
            for (int i = 0; i < 126; i++) b.Update(1.0 / 60.0); // 2.1 seconds at 60 FPS
            Assert.Equal(a.Current.Y, b.Current.Y);
            Assert.Equal(2, a.Current.Y);
            Assert.Equal(a.ElapsedTime, b.ElapsedTime, 9);
            Assert.Equal(a.Score, b.Score);
            Assert.Equal(a.GravitySeconds, b.GravitySeconds);
            Assert.Equal(a.State, b.State);
        }

        /// <summary>
        /// Tests that soft drop accelerates fall scores each cell and stops when released
        /// </summary>
        [Fact]
        public void SoftDrop_AcceleratesFallScoresEachCellAndStopsWhenReleased()
        {
            TetrisGame game = TestSupport.NewGame(o => { o.LockDelay = 10; o.SoftDropScorePerCell = 2; o.StartLevel = 1; o.GravityScale = 1; });
            Assert.Equal(0.05, game.SoftDropSeconds, 6);
            game.SetSoftDrop(true);
            Assert.True(game.SoftDropHeld);
            game.Update(0.049);
            Assert.Equal(0, game.Current.Y);
            Assert.Equal(0, game.Score);
            game.Update(0.002);
            Assert.Equal(1, game.Current.Y);
            Assert.Equal(1, game.SoftDropCells);
            Assert.Equal(2, game.Score);
            game.Update(0.051);
            Assert.Equal(2, game.Current.Y);
            Assert.Equal(2, game.SoftDropCells);
            Assert.Equal(4, game.Score);
            game.SetSoftDrop(false);
            Assert.False(game.SoftDropHeld);
            game.Update(0.5);
            Assert.Equal(2, game.Current.Y);
            Assert.Equal(2, game.SoftDropCells);
            Assert.Equal(4, game.Score);
            List<GameEvent> events = new List<GameEvent>();
            game.DrainEvents(events);
            Assert.Contains(events, e => e.Type == GameEventType.SoftDrop);
        }

        /// <summary>
        /// Tests that hard drop moves to final position locks and spawns next
        /// </summary>
        [Fact]
        public void HardDrop_MovesToFinalPositionLocksAndSpawnsNext()
        {
            TetrisGameOptions options = TetrisModeCatalog.CreateOptions(GameMode.Marathon);
            options.StartLevel = 1;
            options.LockDelay = 10;
            options.HardDropScorePerCell = 3;
            options.FixedPieceSequence = new[] { TetrominoType.T, TetrominoType.O, TetrominoType.I, TetrominoType.S };
            TetrisGame game = TetrisGame.Create(options);
            int expectedDistance = game.Board.GetDropDistance(TetrominoType.T, RotationState.Spawn, game.Current.X, game.Current.Y);
            Assert.Equal(20, expectedDistance);
            int distance = game.HardDrop();
            Assert.Equal(expectedDistance, distance);
            Assert.Equal(60, game.Score);
            Assert.Equal(20, game.HardDropCells);
            Assert.Equal(1, game.PiecesUsed);
            Assert.Equal(4, game.Board.CountOccupiedCells());
            Assert.True(game.Current.Y == 0);
            Assert.Equal(TetrominoType.O, game.Current.Type);
            Assert.False(game.HoldUsed);
            List<GameEvent> events = new List<GameEvent>();
            game.DrainEvents(events);
            GameEvent hard = events.Single(e => e.Type == GameEventType.HardDrop);
            Assert.Equal(60, hard.Points);
            Assert.Contains(events, e => e.Type == GameEventType.PieceLocked && e.Piece == TetrominoType.T);

            // Dropping with zero distance still locks the piece immediately.
            game.SetCurrentPiece(TetrominoType.O, 4, 19, RotationState.Spawn);
            game.Update(0.001); // ensure it is grounded
            int zero = game.HardDrop();
            Assert.Equal(0, zero);
            Assert.Equal(2, game.PiecesUsed);
        }

        /// <summary>
        /// Tests that lock delay waits then locks and resets are limited
        /// </summary>
        [Fact]
        public void LockDelay_WaitsThenLocksAndResetsAreLimited()
        {
            TetrisGame delayed = TestSupport.NewGame(o => { o.LockDelay = 0.5; o.MaxLockResets = 15; o.LevelProgression = false; });
            delayed.SetCurrentPiece(TetrominoType.T, 3, 20, RotationState.Spawn);
            Assert.True(delayed.IsGrounded);
            delayed.Update(0.49);
            Assert.Equal(TetrisGameState.Playing, delayed.State);
            Assert.Equal(0, delayed.PiecesUsed);
            delayed.Update(0.02);
            Assert.Equal(1, delayed.PiecesUsed);

            // Successful grounded movements reset the timer, but only up to MaxLockResets.
            TetrisGame limited = TestSupport.NewGame(o => { o.LockDelay = 0.5; o.MaxLockResets = 2; o.LevelProgression = false; });
            limited.SetCurrentPiece(TetrominoType.T, 3, 20, RotationState.Spawn);
            limited.Update(0.45);
            Assert.True(limited.MoveHorizontal(1));
            Assert.Equal(1, limited.LockResetCount);
            Assert.Equal(0.0, limited.LockTimer, 9);
            limited.Update(0.45);
            Assert.True(limited.MoveHorizontal(-1));
            Assert.Equal(2, limited.LockResetCount);
            Assert.Equal(0.0, limited.LockTimer, 9);
            limited.Update(0.45);
            Assert.Equal(0.45, limited.LockTimer, 6);
            Assert.True(limited.MoveHorizontal(1));
            Assert.Equal(2, limited.LockResetCount);
            Assert.Equal(0.45, limited.LockTimer, 6); // third reset was denied
            limited.Update(0.04);
            Assert.Equal(0, limited.PiecesUsed);
            limited.Update(0.02);
            Assert.Equal(1, limited.PiecesUsed);

            // A grounded rotation also resets the timer while resets remain.
            TetrisGame rotating = TestSupport.NewGame(o => { o.LockDelay = 0.5; o.MaxLockResets = 2; o.LevelProgression = false; });
            rotating.SetCurrentPiece(TetrominoType.T, 3, 20, RotationState.Spawn);
            rotating.Update(0.45);
            Assert.True(rotating.RotateClockwise());
            Assert.Equal(1, rotating.LockResetCount);
            rotating.Update(0.45);
            Assert.Equal(0, rotating.PiecesUsed);
            rotating.Update(0.06);
            Assert.Equal(1, rotating.PiecesUsed);

            // Zero lock delay locks as soon as the piece is grounded for an update.
            TetrisGame instant = TestSupport.NewGame(o => { o.LockDelay = 0.0; o.LevelProgression = false; });
            instant.SetCurrentPiece(TetrominoType.T, 3, 20, RotationState.Spawn);
            instant.Update(0.001);
            Assert.Equal(1, instant.PiecesUsed);
        }

        /// <summary>
        /// Tests that game over is detected when spawn area is blocked
        /// </summary>
        [Fact]
        public void GameOver_IsDetectedWhenSpawnAreaIsBlocked()
        {
            TetrisGame game = TestSupport.NewGame(o => { o.FixedPieceSequence = new[] { TetrominoType.T, TetrominoType.T, TetrominoType.T, TetrominoType.T }; o.LevelProgression = false; });
            // Block the three cells of a spawning T piece that are not under its Spawn origin row alone.
            game.Board.SetCell(4, 0, TetrominoType.O);
            game.Board.SetCell(3, 1, TetrominoType.O);
            game.Board.SetCell(4, 1, TetrominoType.O);
            game.Board.SetCell(5, 1, TetrominoType.O);
            game.SetCurrentPiece(TetrominoType.T, 3, 18, RotationState.Spawn);
            game.ForceLock();
            Assert.Equal(TetrisGameState.GameOver, game.State);
            Assert.True(game.GameEnded);
            Assert.True(game.CreateResult().GameOver);
            Assert.True(game.CreateResult().TopOut);
            Assert.False(game.ChallengeWon);
            List<GameEvent> events = new List<GameEvent>();
            game.DrainEvents(events);
            Assert.Contains(events, e => e.Type == GameEventType.GameOver);
            int score = game.Score;
            game.Update(5.0);
            Assert.Equal(score, game.Score);
            Assert.False(game.PressLeft());
            Assert.Equal(0, game.HardDrop());
        }

        /// <summary>
        /// Tests that game over lock out above visible playfield also ends run
        /// </summary>
        [Fact]
        public void GameOver_LockOutAboveVisiblePlayfieldAlsoEndsRun()
        {
            TetrisGame game = TestSupport.NewGame(o => { o.FixedPieceSequence = new[] { TetrominoType.O, TetrominoType.O, TetrominoType.O }; o.LevelProgression = false; });
            // Support blocks under both halves of the O at row 0 make it grounded while it still sits fully in the two hidden rows.
            game.Board.SetCell(4, 2, TetrominoType.Z);
            game.Board.SetCell(5, 2, TetrominoType.Z);
            game.SetCurrentPiece(TetrominoType.O, 3, 0, RotationState.Spawn);
            Assert.True(game.Board.IsValid(game.Current));
            Assert.True(game.IsGrounded);
            game.ForceLock();
            Assert.Equal(TetrisGameState.GameOver, game.State);
            Assert.True(game.GameEnded);
            Assert.True(game.CreateResult().TopOut);
            Assert.Equal(6, game.Board.CountOccupiedCells());
            Assert.True(game.Board.IsOccupied(4, 0));
            Assert.True(game.Board.IsOccupied(5, 1));
        }

        /// <summary>
        /// Tests that level advances at line threshold and stays fixed when progression disabled
        /// </summary>
        [Fact]
        public void Level_AdvancesAtLineThresholdAndStaysFixedWhenProgressionDisabled()
        {
            TetrisGame game = TestSupport.NewGame(o => { o.StartLevel = 1; o.LinesPerLevel = 2; o.LevelProgression = true; });
            TestSupport.SetupDoubleLine(game);
            game.ForceLock();
            Assert.Equal(2, game.LinesCleared);
            Assert.Equal(2, game.Level);
            double gravityAtLevel2 = game.GravitySeconds;
            TestSupport.SetupDoubleLine(game);
            game.ForceLock();
            Assert.Equal(4, game.LinesCleared);
            Assert.Equal(3, game.Level);
            Assert.True(game.GravitySeconds < gravityAtLevel2);
            List<GameEvent> events = new List<GameEvent>();
            game.DrainEvents(events);
            Assert.Equal(2, events.Count(e => e.Type == GameEventType.LevelUp));

            TetrisGame sprint = TestSupport.NewGame(o => { o.StartLevel = 1; o.LinesPerLevel = 2; o.LevelProgression = false; });
            TestSupport.SetupDoubleLine(sprint);
            sprint.ForceLock();
            Assert.Equal(2, sprint.LinesCleared);
            Assert.Equal(1, sprint.Level);
            Assert.DoesNotContain(Collect(sprint), e => e.Type == GameEventType.LevelUp);
        }

        /// <summary>
        /// Tests that pause freezes gravity lock timers elapsed time and time limit
        /// </summary>
        [Fact]
        public void Pause_FreezesGravityLockTimersElapsedTimeAndTimeLimit()
        {
            TetrisGame game = TestSupport.NewGame(o => { o.TimeLimitSeconds = 10; o.LockDelay = 10; o.LevelProgression = false; o.StartLevel = 1; o.GravityScale = 1; });
            game.Update(0.5);
            Assert.Equal(0.5, game.ElapsedTime, 9);
            Assert.Equal(9.5, game.TimeRemaining, 9);
            Assert.Equal(0, game.Current.Y);
            game.Paused = true;
            Assert.True(game.Paused);
            game.Update(5.0);
            TestSupport.Step(game, 600);
            Assert.Equal(0.5, game.ElapsedTime, 9);
            Assert.Equal(9.5, game.TimeRemaining, 9);
            Assert.Equal(0, game.Current.Y);
            Assert.Equal(TetrisGameState.Playing, game.State);
            Assert.False(game.PressLeft());
            Assert.False(game.RotateClockwise());
            Assert.Equal(0, game.HardDrop());
            Assert.False(game.Hold());
            game.Paused = false;
            game.Update(0.6);
            Assert.Equal(1.1, game.ElapsedTime, 9);
            Assert.Equal(8.9, game.TimeRemaining, 9);
            Assert.Equal(1, game.Current.Y);
            game.Paused = true;
            game.Update(100.0);
            Assert.Equal(8.9, game.TimeRemaining, 9);
            Assert.Equal(TetrisGameState.Playing, game.State);
        }

        /// <summary>
        /// Tests that das arr repeat horizontal movement after configured delays
        /// </summary>
        [Fact]
        public void DasArr_RepeatHorizontalMovementAfterConfiguredDelays()
        {
            TetrisGame game = TestSupport.NewGame(o =>
            {
                o.DasSeconds = 0.10; o.ArrSeconds = 0.03; o.LockDelay = 10; o.StartLevel = 1; o.GravityScale = 1;
                o.FixedPieceSequence = new[] { TetrominoType.T, TetrominoType.T, TetrominoType.T };
            });
            // Current T spawn at x=3 -> cell columns 4,3,4,5. Leftmost valid origin is x=0, rightmost is x=7.
            Assert.True(game.PressLeft());
            Assert.Equal(2, game.Current.X);
            game.Update(0.05);
            Assert.Equal(2, game.Current.X); // DAS not reached
            game.Update(0.06); // das timer 0.11, arr gets 0.06 -> 2 repeats
            Assert.Equal(0, game.Current.X);
            game.Update(0.03); // 1 more repeat attempt but wall blocks, stays at 0
            Assert.Equal(0, game.Current.X);
            game.ReleaseLeft();
            Assert.True(game.PressRight());
            Assert.Equal(1, game.Current.X);
            for (int i = 0; i < 40; i++) game.Update(0.01);
            Assert.Equal(7, game.Current.X); // stops at the right wall without crossing it
            game.ReleaseRight();

            TetrisGame dropping = TestSupport.NewGame(o => { o.DasSeconds = 0; o.ArrSeconds = 0; o.LockDelay = 10; o.StartLevel = 1; o.GravityScale = 1; });
            Assert.True(dropping.PressLeft());
            Assert.Equal(2, dropping.Current.X);
            dropping.Update(0.01);
            Assert.Equal(1, dropping.Current.X);
            dropping.Update(0.01);
            Assert.Equal(0, dropping.Current.X);
            dropping.Update(0.01);
            Assert.Equal(0, dropping.Current.X);
            dropping.ReleaseLeft();
            Assert.False(dropping.PressLeft()); // blocked at the left wall, but the held input is still tracked
        }

        /// <summary>
        /// Games the state playing using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <returns>The tetris game state</returns>
        private static TetrisGameState GameStatePlaying(TetrisGame game) => game.State;

        /// <summary>
        /// Collects the game
        /// </summary>
        /// <param name="game">The game</param>
        /// <returns>The events</returns>
        private static List<GameEvent> Collect(TetrisGame game)
        {
            List<GameEvent> events = new List<GameEvent>();
            game.DrainEvents(events);
            return events;
        }
    }
}
