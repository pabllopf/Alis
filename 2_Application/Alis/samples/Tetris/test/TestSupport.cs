using System;
using System.Collections.Generic;
using Alis.Sample.Tetris;

namespace Alis.Sample.Tetris.Tests
{
    /// <summary>
    /// The test support class
    /// </summary>
    internal static class TestSupport
    {
        /// <summary>
        /// News the game using the specified configure
        /// </summary>
        /// <param name="configure">The configure</param>
        /// <param name="mode">The mode</param>
        /// <returns>The tetris game</returns>
        public static TetrisGame NewGame(Action<TetrisGameOptions> configure = null, GameMode mode = GameMode.Marathon)
        {
            TetrisGameOptions options = TetrisModeCatalog.CreateOptions(mode);
            options.Seed = 123456789UL;
            options.StartLevel = 1;
            options.GravityScale = 1.0;
            options.LevelProgression = false;
            options.GoalLines = 0;
            options.TimeLimitSeconds = 0;
            options.PieceLimit = 0;
            options.LockDelay = 0.5;
            options.MaxLockResets = 15;
            options.NextCount = 5;
            options.FixedPieceSequence = null;
            configure?.Invoke(options);
            return TetrisGame.Create(options);
        }

        /// <summary>
        /// Fills the row except using the specified board
        /// </summary>
        /// <param name="board">The board</param>
        /// <param name="row">The row</param>
        /// <param name="emptyColumns">The empty columns</param>
        public static void FillRowExcept(TetrisBoard board, int row, params int[] emptyColumns)
        {
            HashSet<int> empty = new HashSet<int>(emptyColumns ?? Array.Empty<int>());
            for (int x = 0; x < TetrisBoard.Width; x++) if (!empty.Contains(x)) board.SetCell(x, row, TetrominoType.O);
        }

        /// <summary>
        /// Fills the rows except using the specified board
        /// </summary>
        /// <param name="board">The board</param>
        /// <param name="fromRow">The from row</param>
        /// <param name="toRow">The to row</param>
        /// <param name="emptyColumns">The empty columns</param>
        public static void FillRowsExcept(TetrisBoard board, int fromRow, int toRow, params int[] emptyColumns)
        {
            for (int y = fromRow; y <= toRow; y++) FillRowExcept(board, y, emptyColumns);
        }

        /// <summary>Bottom row except columns 3..6. An extra block above prevents a Perfect Clear bonus.</summary>
        public static void SetupSingleLine(TetrisGame game)
        {
            game.Board.Clear();
            FillRowExcept(game.Board, 21, 3, 4, 5, 6);
            game.Board.SetCell(0, 20, TetrominoType.O);
            game.SetCurrentPiece(TetrominoType.I, 3, 20, RotationState.Spawn);
        }

        /// <summary>
        /// Setup the double line using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        public static void SetupDoubleLine(TetrisGame game)
        {
            game.Board.Clear();
            FillRowExcept(game.Board, 20, 4, 5);
            FillRowExcept(game.Board, 21, 4, 5);
            game.Board.SetCell(0, 18, TetrominoType.O);
            game.SetCurrentPiece(TetrominoType.O, 3, 20, RotationState.Spawn);
        }

        /// <summary>
        /// Setup the triple line using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        public static void SetupTripleLine(TetrisGame game)
        {
            game.Board.Clear();
            FillRowsExcept(game.Board, 18, 20, 9);
            game.Board.SetCell(0, 21, TetrominoType.O);
            game.SetCurrentPiece(TetrominoType.I, 7, 18, RotationState.Right);
        }

        /// <summary>
        /// Setup the tetris using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        public static void SetupTetris(TetrisGame game)
        {
            game.Board.Clear();
            FillRowsExcept(game.Board, 18, 21, 9);
            game.Board.SetCell(0, 17, TetrominoType.O);
            game.SetCurrentPiece(TetrominoType.I, 7, 18, RotationState.Right);
        }

        /// <summary>
        /// Setup the full enclosure using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="piece">The piece</param>
        /// <param name="keepEmpty">The keep empty</param>
        public static void SetupFullEnclosure(TetrisGame game, ActivePiece piece, params BlockOffset[] keepEmpty)
        {
            game.Board.Clear();
            HashSet<int> open = new HashSet<int>();
            foreach (BlockOffset b in keepEmpty) open.Add((piece.Y + b.Y) * TetrisBoard.Width + (piece.X + b.X));
            for (int y = 0; y < TetrisBoard.TotalHeight; y++)
                for (int x = 0; x < TetrisBoard.Width; x++)
                    if (!open.Contains(y * TetrisBoard.Width + x)) game.Board.SetCell(x, y, TetrominoType.O);
            game.SetCurrentPiece(piece.Type, piece.X, piece.Y, piece.Rotation);
        }


        /// <summary>Real SRS rotation into a T-shaped double gap: Right -> CW -> Two, then lock.</summary>
        public static void SetupTSpinDouble(TetrisGame game)
        {
            game.Board.Clear();
            game.Board.SetCell(3, 18, TetrominoType.O);
            FillRowExcept(game.Board, 19, 3, 4, 5);
            FillRowExcept(game.Board, 20, 4);
            // Row 21 is empty; the overhang at (3,18) and the two front corners at row 20 create a full T-Spin.
            game.SetCurrentPiece(TetrominoType.T, 3, 18, RotationState.Right);
        }

        /// <summary>Call after SetupTSpinDouble and a clockwise rotation to lock the prepared T piece.</summary>
        public static void LockPreparedTSpinDouble(TetrisGame game)
        {
            game.HardDrop();
        }

        /// <summary>T-Spin Mini without a line clear: one upper corner filled, bottom wall supplies the other two corners.</summary>
        public static void SetupTSpinMiniNoLine(TetrisGame game, bool lastActionWasRotation = true)
        {
            game.Board.Clear();
            game.Board.SetCell(3, 20, TetrominoType.O);
            game.SetCurrentPiece(TetrominoType.T, 3, 20, RotationState.Spawn, lastActionWasRotation, 0);
        }

        /// <summary>T-Spin Mini with a single line clear: bottom row is full once the T locks.</summary>
        public static void SetupTSpinMiniSingle(TetrisGame game, bool lastActionWasRotation = true)
        {
            game.Board.Clear();
            game.Board.SetCell(3, 20, TetrominoType.O);
            FillRowExcept(game.Board, 21, 3, 4, 5);
            game.SetCurrentPiece(TetrominoType.T, 3, 20, RotationState.Spawn, lastActionWasRotation, 0);
        }

        /// <summary>T-Spin full without a line clear: both upper corners and both wall corners are filled.</summary>
        public static void SetupTSpinFullNoLine(TetrisGame game, bool lastActionWasRotation = true)
        {
            game.Board.Clear();
            game.Board.SetCell(3, 20, TetrominoType.O);
            game.Board.SetCell(5, 20, TetrominoType.O);
            game.SetCurrentPiece(TetrominoType.T, 3, 20, RotationState.Spawn, lastActionWasRotation, 0);
        }

        /// <summary>
        /// Finishes the by top out using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="nextSpawnType">The next spawn type</param>
        public static void FinishByTopOut(TetrisGame game, TetrominoType nextSpawnType)
        {
            // Block the spawn cells of the next piece, then lock a harmless piece far below to trigger the next spawn.
            if (nextSpawnType == TetrominoType.I)
            {
                game.Board.SetCell(3, 1, TetrominoType.O); game.Board.SetCell(4, 1, TetrominoType.O);
                game.Board.SetCell(5, 1, TetrominoType.O); game.Board.SetCell(6, 1, TetrominoType.O);
            }
            else
            {
                game.Board.SetCell(4, 0, TetrominoType.O);
                game.Board.SetCell(3, 1, TetrominoType.O); game.Board.SetCell(4, 1, TetrominoType.O); game.Board.SetCell(5, 1, TetrominoType.O);
            }
            game.SetCurrentPiece(TetrominoType.O, 3, 18, RotationState.Spawn);
            game.ForceLock();
        }

        /// <summary>
        /// Steps the game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="ticks">The ticks</param>
        public static void Step(TetrisGame game, int ticks)
        {
            for (int i = 0; i < ticks; i++) game.Update(TetrisGame.FixedStep);
        }
    }
}
