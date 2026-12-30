using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Sample.Tetris;
using Xunit;

namespace Alis.Sample.Tetris.Tests
{
    /// <summary>
    /// The advanced system tests class
    /// </summary>
    public sealed class AdvancedSystemTests
    {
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

        /// <summary>
        /// Tests that t spin full double is detected after real rotation and scores correctly
        /// </summary>
        [Fact]
        public void TSpin_FullDoubleIsDetectedAfterRealRotationAndScoresCorrectly()
        {
            TetrisGame game = TestSupport.NewGame();
            TestSupport.SetupTSpinDouble(game);
            Assert.True(game.Board.IsValid(game.Current));
            Assert.False(game.Current.LastActionWasRotation);
            game.DrainEvents(new List<GameEvent>());
            Assert.True(game.RotateClockwise()); // Right -> Two, no kick needed
            Assert.Equal(RotationState.Two, game.Current.Rotation);
            Assert.True(game.Current.LastActionWasRotation);
            Assert.True(game.IsGrounded);
            game.HardDrop();

            Assert.Equal(2, game.LinesCleared);
            Assert.Equal(1200, game.Score);
            Assert.Equal(1, game.TSpinsTotal);
            Assert.Equal(1, game.TSpinFulls);
            Assert.Equal(0, game.TSpinMinis);
            Assert.Equal(1, game.TSpinsWithLines);
            Assert.Equal(0, game.TSpinsNoLines);
            Assert.Equal(TSpinKind.Full, game.LastTSpinKind);
            Assert.Equal(2, game.LastClearLines);
            Assert.Equal(0, game.Tetrises);
            Assert.Equal(1, game.Board.CountOccupiedCells()); // overhang at (3,18) dropped to row 20
            Assert.True(game.Board.IsOccupied(3, 20));

            List<GameEvent> events = Collect(game);
            GameEvent clear = events.Single(e => e.Type == GameEventType.LineClear);
            Assert.Equal(2, clear.Lines);
            Assert.Equal(1200, clear.Points);
            Assert.Equal(TSpinKind.Full, clear.TSpin);
            GameEvent spin = events.Single(e => e.Type == GameEventType.TSpin);
            Assert.Equal(TSpinKind.Full, spin.TSpin);
            Assert.Equal(2, spin.Lines);
            Assert.Contains(events, e => e.Type == GameEventType.PieceLocked && e.TSpin == TSpinKind.Full);
            Assert.True(game.CreateResult().UsedTSpin);
        }

        /// <summary>
        /// Tests that t spin mini no line and mini single are detected and scored
        /// </summary>
        [Fact]
        public void TSpin_MiniNoLineAndMiniSingleAreDetectedAndScored()
        {
            TetrisGame noLine = TestSupport.NewGame();
            TestSupport.SetupTSpinMiniNoLine(noLine);
            noLine.HardDrop();
            Assert.Equal(TSpinKind.Mini, noLine.LastTSpinKind);
            Assert.Equal(0, noLine.LinesCleared);
            Assert.Equal(100, noLine.Score); // Mini without lines: 100 x level 1
            Assert.Equal(1, noLine.TSpinMinis);
            Assert.Equal(0, noLine.TSpinFulls);
            Assert.Equal(1, noLine.TSpinsNoLines);
            Assert.Equal(0, noLine.TSpinsWithLines);
            Assert.Equal(0, noLine.Combo);
            List<GameEvent> noLineEvents = Collect(noLine);
            Assert.DoesNotContain(noLineEvents, e => e.Type == GameEventType.LineClear);
            GameEvent noLineSpin = noLineEvents.Single(e => e.Type == GameEventType.TSpin);
            Assert.Equal(TSpinKind.Mini, noLineSpin.TSpin);
            Assert.Equal(0, noLineSpin.Lines);
            Assert.Equal(100, noLineSpin.Points);

            TetrisGame single = TestSupport.NewGame();
            TestSupport.SetupTSpinMiniSingle(single);
            single.HardDrop();
            Assert.Equal(TSpinKind.Mini, single.LastTSpinKind);
            Assert.Equal(1, single.LinesCleared);
            Assert.Equal(200, single.Score); // Mini single: 200 x level 1
            Assert.Equal(1, single.TSpinMinis);
            Assert.Equal(1, single.TSpinsWithLines);
            Assert.Equal(1, single.TSpinsTotal);
            List<GameEvent> singleEvents = Collect(single);
            GameEvent clear = singleEvents.Single(e => e.Type == GameEventType.LineClear);
            Assert.Equal(1, clear.Lines);
            Assert.Equal(200, clear.Points);
            Assert.Equal(TSpinKind.Mini, clear.TSpin);
            Assert.Contains(singleEvents, e => e.Type == GameEventType.TSpin && e.TSpin == TSpinKind.Mini && e.Lines == 1);
        }

        /// <summary>
        /// Tests that t spin full without line and without rotation are handled correctly
        /// </summary>
        [Fact]
        public void TSpin_FullWithoutLineAndWithoutRotationAreHandledCorrectly()
        {
            TetrisGame fullNoLine = TestSupport.NewGame();
            TestSupport.SetupTSpinFullNoLine(fullNoLine);
            fullNoLine.HardDrop();
            Assert.Equal(TSpinKind.Full, fullNoLine.LastTSpinKind);
            Assert.Equal(0, fullNoLine.LinesCleared);
            Assert.Equal(400, fullNoLine.Score);
            Assert.Equal(1, fullNoLine.TSpinFulls);
            Assert.Equal(1, fullNoLine.TSpinsNoLines);

            // Identical corner layout, but the last action was not a rotation: it must not be reported as a T-Spin.
            TetrisGame noRotation = TestSupport.NewGame();
            TestSupport.SetupTSpinFullNoLine(noRotation, false);
            noRotation.HardDrop();
            Assert.Equal(TSpinKind.None, noRotation.LastTSpinKind);
            Assert.Equal(0, noRotation.TSpinsTotal);
            Assert.Equal(0, noRotation.Score);
            Assert.DoesNotContain(Collect(noRotation), e => e.Type == GameEventType.TSpin);
        }

        /// <summary>
        /// Tests that combos increment on consecutive clears apply bonus and reset on no line lock
        /// </summary>
        [Fact]
        public void Combos_IncrementOnConsecutiveClearsApplyBonusAndResetOnNoLineLock()
        {
            TetrisGame game = TestSupport.NewGame();
            TestSupport.SetupSingleLine(game);
            game.ForceLock();
            Assert.Equal(1, game.Combo);
            Assert.Equal(1, game.MaxCombo);
            Assert.Equal(100, game.Score);
            List<GameEvent> first = Collect(game);
            Assert.Equal(1, first.Single(e => e.Type == GameEventType.LineClear).Combo);

            // Rebuild a second single after the first clear; the extra block from (0,20) is now at (0,21).
            game.Board.Clear();
            for (int x = 0; x <= 2; x++) game.Board.SetCell(x, 21, TetrominoType.O);
            for (int x = 7; x <= 9; x++) game.Board.SetCell(x, 21, TetrominoType.O);
            game.Board.SetCell(0, 20, TetrominoType.O);
            game.SetCurrentPiece(TetrominoType.I, 3, 20, RotationState.Spawn);
            game.ForceLock();
            Assert.Equal(2, game.LinesCleared);
            Assert.Equal(2, game.Combo);
            Assert.Equal(2, game.MaxCombo);
            Assert.Equal(250, game.Score); // 100 + (100 base + 50 x 1 combo)
            List<GameEvent> second = Collect(game);
            GameEvent line = second.Single(e => e.Type == GameEventType.LineClear);
            Assert.Equal(150, line.Points);
            Assert.Equal(2, line.Combo);

            // A lock with no line clear breaks the chain but preserves the maximum.
            game.Board.Clear();
            game.SetCurrentPiece(TetrominoType.O, 3, 18, RotationState.Spawn);
            game.ForceLock();
            Assert.Equal(0, game.Combo);
            Assert.Equal(2, game.MaxCombo);
            Assert.Equal(250, game.Score);

            // Three clears in a row produce combo 3 and +100 bonus on the third clear.
            TetrisGame triple = TestSupport.NewGame();
            TestSupport.SetupSingleLine(triple); triple.ForceLock();
            triple.Board.Clear(); TestSupport.FillRowExcept(triple.Board, 21, 3, 4, 5, 6); triple.Board.SetCell(0, 20, TetrominoType.O);
            triple.SetCurrentPiece(TetrominoType.I, 3, 20, RotationState.Spawn); triple.ForceLock();
            triple.Board.Clear(); TestSupport.FillRowExcept(triple.Board, 21, 3, 4, 5, 6); triple.Board.SetCell(0, 20, TetrominoType.O);
            triple.SetCurrentPiece(TetrominoType.I, 3, 20, RotationState.Spawn); triple.ForceLock();
            Assert.Equal(3, triple.Combo);
            Assert.Equal(3, triple.MaxCombo);
            Assert.Equal(100 + 150 + 200, triple.Score);
            Assert.Equal(200, Collect(triple).Last(e => e.Type == GameEventType.LineClear).Points);
        }

        /// <summary>
        /// Tests that back to back tetrises get bonus persist across no line locks and reset on single
        /// </summary>
        [Fact]
        public void BackToBack_TetrisesGetBonusPersistAcrossNoLineLocksAndResetOnSingle()
        {
            TetrisGame game = TestSupport.NewGame();
            TestSupport.SetupTetris(game);
            game.ForceLock();
            Assert.Equal(1, game.BackToBackChain);
            Assert.Equal(1, game.MaxBackToBack);
            Assert.Equal(800, game.Score);
            Assert.Equal(1, game.Tetrises);

            // No-line lock: combo resets, difficult-clear chain is preserved.
            game.Board.Clear();
            game.SetCurrentPiece(TetrominoType.O, 3, 18, RotationState.Spawn);
            game.ForceLock();
            Assert.Equal(0, game.Combo);
            Assert.Equal(1, game.BackToBackChain);

            // Second consecutive Tetris: 800 base + 400 back-to-back bonus.
            Collect(game); // discard events from the first Tetris and the no-line lock
            TestSupport.SetupTetris(game);
            game.ForceLock();
            Assert.Equal(2, game.Tetrises);
            Assert.Equal(2, game.BackToBackChain);
            Assert.Equal(2, game.MaxBackToBack);
            Assert.Equal(800 + 1200, game.Score); // no-line lock reset combo, so no combo bonus on this clear
            List<GameEvent> events = Collect(game);
            GameEvent line = events.Single(e => e.Type == GameEventType.LineClear);
            Assert.Equal(1200, line.Points);
            Assert.Equal(2, line.BackToBack);
            Assert.Contains(events, e => e.Type == GameEventType.Tetris);

            // A single line clear is not a difficult clear and resets the chain.
            TestSupport.SetupSingleLine(game);
            game.ForceLock();
            Assert.Equal(0, game.BackToBackChain);
            Assert.Equal(2, game.MaxBackToBack);
            Assert.Equal(2, game.Combo); // consecutive clear from previous Tetris
            Assert.Equal(2000 + 150, game.Score);

            // Next Tetris starts a fresh chain and receives no bonus.
            TestSupport.SetupTetris(game);
            game.ForceLock();
            Assert.Equal(1, game.BackToBackChain);
            Assert.Equal(3, game.Tetrises);
            Assert.Equal(3, game.Combo);
            // 800 base + 50 x 2 combo = 900; no back-to-back bonus.
            Assert.Equal(2150 + 900, game.Score);
        }

        /// <summary>
        /// Tests that perfect clear is detected when clear empties the board
        /// </summary>
        [Fact]
        public void PerfectClear_IsDetectedWhenClearEmptiesTheBoard()
        {
            TetrisGame game = TestSupport.NewGame();
            game.Board.Clear();
            TestSupport.FillRowExcept(game.Board, 21, 3, 4, 5, 6);
            game.SetCurrentPiece(TetrominoType.I, 3, 20, RotationState.Spawn);
            Assert.Equal(6, game.Board.CountOccupiedCells());
            game.ForceLock();
            Assert.True(game.Board.IsEmpty());
            Assert.Equal(1, game.LinesCleared);
            Assert.Equal(1, game.PerfectClears);
            Assert.Equal(900, game.Score); // 100 line + 800 Perfect Clear bonus
            List<GameEvent> events = Collect(game);
            GameEvent clear = events.Single(e => e.Type == GameEventType.LineClear);
            Assert.True(clear.PerfectClear);
            Assert.Equal(900, clear.Points);
            GameEvent pc = events.Single(e => e.Type == GameEventType.PerfectClear);
            Assert.Equal(800, pc.Points);
            Assert.True(game.CreateResult().HadPerfectClear);
        }

        /// <summary>
        /// Tests that scoring classic style keeps base table and disables modern combo and back to back bonuses
        /// </summary>
        [Fact]
        public void Scoring_ClassicStyleKeepsBaseTableAndDisablesModernComboAndBackToBackBonuses()
        {
            TetrisGame game = TestSupport.NewGame(o => { o.Scoring = ScoringStyle.Classic; });
            TestSupport.SetupTetris(game);
            game.ForceLock();
            game.Board.Clear();
            game.SetCurrentPiece(TetrominoType.O, 3, 18, RotationState.Spawn);
            game.ForceLock();
            TestSupport.SetupTetris(game);
            game.ForceLock();
            Assert.Equal(1600, game.Score); // 800 + 800, no +400 bonus
            Assert.Equal(2, game.Tetrises);
            Assert.Equal(1, game.Combo); // no-line lock reset the chain; tracked for stats but not added to score
            Assert.Equal(2, game.BackToBackChain);
            Assert.Equal(2, game.MaxBackToBack);

            // T-Spin mini single under Classic scoring: 100 base line + 50% = 150.
            TetrisGame mini = TestSupport.NewGame(o => { o.Scoring = ScoringStyle.Classic; o.LockDelay = 0.5; });
            TestSupport.SetupTSpinMiniSingle(mini);
            mini.ForceLock();
            Assert.Equal(150, mini.Score);
            Assert.Equal(TSpinKind.Mini, mini.LastTSpinKind);

            // No-line T-Spins still use their fixed tables in Classic mode.
            TetrisGame miniNoLine = TestSupport.NewGame(o => { o.Scoring = ScoringStyle.Classic; });
            TestSupport.SetupTSpinFullNoLine(miniNoLine);
            miniNoLine.ForceLock();
            Assert.Equal(400, miniNoLine.Score);
        }
    }
}
