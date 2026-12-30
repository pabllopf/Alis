using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Sample.Tetris;
using Xunit;

namespace Alis.Sample.Tetris.Tests
{
    /// <summary>
    /// The rotation tests class
    /// </summary>
    public sealed class RotationTests
    {
        /// <summary>
        /// Asserts the kicks using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <param name="from">The from</param>
        /// <param name="to">The to</param>
        /// <param name="expected">The expected</param>
        private static void AssertKicks(TetrominoType type, RotationState from, RotationState to, params int[][] expected)
        {
            int[][] actual = RotationSystem.GetKickTests(type, from, to);
            Assert.Equal(expected.Length, actual.Length);
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.Equal(expected[i][0], actual[i][0]);
                Assert.Equal(expected[i][1], actual[i][1]);
            }
        }

        /// <summary>
        /// Ks the values
        /// </summary>
        /// <param name="values">The values</param>
        /// <returns>The int array array</returns>
        private static int[][] K(params int[][] values) => values;

        /// <summary>
        /// Tests that srs jlstz kick tables match official displacements
        /// </summary>
        [Fact]
        public void Srs_JlstzKickTablesMatchOfficialDisplacements()
        {
            AssertKicks(TetrominoType.T, RotationState.Spawn, RotationState.Right, K(new[] { 0, 0 }, new[] { -1, 0 }, new[] { -1, 1 }, new[] { 0, -2 }, new[] { -1, -2 }));
            AssertKicks(TetrominoType.T, RotationState.Right, RotationState.Spawn, K(new[] { 0, 0 }, new[] { 1, 0 }, new[] { 1, -1 }, new[] { 0, 2 }, new[] { 1, 2 }));
            AssertKicks(TetrominoType.T, RotationState.Right, RotationState.Two, K(new[] { 0, 0 }, new[] { 1, 0 }, new[] { 1, -1 }, new[] { 0, 2 }, new[] { 1, 2 }));
            AssertKicks(TetrominoType.T, RotationState.Two, RotationState.Right, K(new[] { 0, 0 }, new[] { -1, 0 }, new[] { -1, 1 }, new[] { 0, -2 }, new[] { -1, -2 }));
            AssertKicks(TetrominoType.T, RotationState.Two, RotationState.Left, K(new[] { 0, 0 }, new[] { 1, 0 }, new[] { 1, 1 }, new[] { 0, -2 }, new[] { 1, -2 }));
            AssertKicks(TetrominoType.T, RotationState.Left, RotationState.Two, K(new[] { 0, 0 }, new[] { -1, 0 }, new[] { -1, -1 }, new[] { 0, 2 }, new[] { -1, 2 }));
            AssertKicks(TetrominoType.T, RotationState.Left, RotationState.Spawn, K(new[] { 0, 0 }, new[] { -1, 0 }, new[] { -1, -1 }, new[] { 0, 2 }, new[] { -1, 2 }));
            AssertKicks(TetrominoType.T, RotationState.Spawn, RotationState.Left, K(new[] { 0, 0 }, new[] { 1, 0 }, new[] { 1, 1 }, new[] { 0, -2 }, new[] { 1, -2 }));
            foreach (TetrominoType type in new[] { TetrominoType.J, TetrominoType.L, TetrominoType.S, TetrominoType.Z })
            {
                AssertKicks(type, RotationState.Spawn, RotationState.Right, K(new[] { 0, 0 }, new[] { -1, 0 }, new[] { -1, 1 }, new[] { 0, -2 }, new[] { -1, -2 }));
                AssertKicks(type, RotationState.Spawn, RotationState.Left, K(new[] { 0, 0 }, new[] { 1, 0 }, new[] { 1, 1 }, new[] { 0, -2 }, new[] { 1, -2 }));
            }
        }

        /// <summary>
        /// Tests that srs i kick tables and o behaviour match official displacements
        /// </summary>
        [Fact]
        public void Srs_IKickTablesAndOBehaviourMatchOfficialDisplacements()
        {
            AssertKicks(TetrominoType.I, RotationState.Spawn, RotationState.Right, K(new[] { 0, 0 }, new[] { -2, 0 }, new[] { 1, 0 }, new[] { -2, -1 }, new[] { 1, 2 }));
            AssertKicks(TetrominoType.I, RotationState.Right, RotationState.Spawn, K(new[] { 0, 0 }, new[] { 2, 0 }, new[] { -1, 0 }, new[] { 2, 1 }, new[] { -1, -2 }));
            AssertKicks(TetrominoType.I, RotationState.Right, RotationState.Two, K(new[] { 0, 0 }, new[] { -1, 0 }, new[] { 2, 0 }, new[] { -1, 2 }, new[] { 2, -1 }));
            AssertKicks(TetrominoType.I, RotationState.Two, RotationState.Right, K(new[] { 0, 0 }, new[] { 1, 0 }, new[] { -2, 0 }, new[] { 1, -2 }, new[] { -2, 1 }));
            AssertKicks(TetrominoType.I, RotationState.Two, RotationState.Left, K(new[] { 0, 0 }, new[] { 2, 0 }, new[] { -1, 0 }, new[] { 2, 1 }, new[] { -1, -2 }));
            AssertKicks(TetrominoType.I, RotationState.Left, RotationState.Two, K(new[] { 0, 0 }, new[] { -2, 0 }, new[] { 1, 0 }, new[] { -2, -1 }, new[] { 1, 2 }));
            AssertKicks(TetrominoType.I, RotationState.Left, RotationState.Spawn, K(new[] { 0, 0 }, new[] { 1, 0 }, new[] { -2, 0 }, new[] { 1, -2 }, new[] { -2, 1 }));
            AssertKicks(TetrominoType.I, RotationState.Spawn, RotationState.Left, K(new[] { 0, 0 }, new[] { -1, 0 }, new[] { 2, 0 }, new[] { -1, 2 }, new[] { 2, -1 }));
            foreach (RotationState from in new[] { RotationState.Spawn, RotationState.Right, RotationState.Two, RotationState.Left })
            {
                RotationState to = Tetromino.Rotate(from, 1);
                AssertKicks(TetrominoType.O, from, to, K(new[] { 0, 0 }));
            }
        }

        /// <summary>
        /// Tests that srs i wall kick works against left and right walls
        /// </summary>
        [Fact]
        public void Srs_IWallKickWorksAgainstLeftAndRightWalls()
        {
            // Vertical I at column 1 (origin x=-1) rotating clockwise to horizontal must kick +2.
            TetrisBoard leftBoard = new TetrisBoard();
            ActivePiece left = new ActivePiece(TetrominoType.I, -1, 5) { Rotation = RotationState.Right };
            Assert.True(leftBoard.IsValid(left));
            RotationResult leftResult = RotationSystem.TryRotate(leftBoard, left, true, RotationRule.SRS);
            Assert.True(leftResult.Success);
            Assert.Equal(RotationState.Two, leftResult.To);
            Assert.Equal(2, leftResult.KickX);
            Assert.Equal(0, leftResult.KickY);
            Assert.Equal(2, leftResult.KickIndex);
            Assert.Equal(1, leftResult.FinalX);
            Assert.Equal(5, leftResult.FinalY);
            Assert.True(leftBoard.IsValid(TetrominoType.I, RotationState.Two, 1, 5));
            Assert.True(RotationSystem.Apply(leftBoard, left, true, RotationRule.SRS));
            Assert.Equal(1, left.X);
            Assert.Equal(RotationState.Two, left.Rotation);
            Assert.True(left.LastActionWasRotation);

            // Vertical I at column 10 (origin x=7) rotating clockwise to horizontal must kick -1.
            TetrisBoard rightBoard = new TetrisBoard();
            ActivePiece right = new ActivePiece(TetrominoType.I, 7, 5) { Rotation = RotationState.Right };
            Assert.True(rightBoard.IsValid(right));
            RotationResult rightResult = RotationSystem.TryRotate(rightBoard, right, true, RotationRule.SRS);
            Assert.True(rightResult.Success);
            Assert.Equal(-1, rightResult.KickX);
            Assert.Equal(0, rightResult.KickY);
            Assert.Equal(1, rightResult.KickIndex);
            Assert.Equal(6, rightResult.FinalX);
            Assert.True(rightBoard.IsValid(TetrominoType.I, RotationState.Two, 6, 5));

            // The same left-wall rotation is rejected when the rule disables kicks.
            RotationResult simpleResult = RotationSystem.TryRotate(leftBoard, new ActivePiece(TetrominoType.I, -1, 5) { Rotation = RotationState.Right }, true, RotationRule.Simple);
            Assert.False(simpleResult.Success);
        }

        /// <summary>
        /// Tests that rotation blocked by walls and blocks is cancelled without changing piece
        /// </summary>
        [Fact]
        public void Rotation_BlockedByWallsAndBlocksIsCancelledWithoutChangingPiece()
        {
            TetrisBoard board = new TetrisBoard();
            ActivePiece piece = new ActivePiece(TetrominoType.T, 3, 5);
            BlockOffset[] cells = Tetromino.GetBlocks(TetrominoType.T, RotationState.Spawn);
            HashSet<int> keep = new HashSet<int>(cells.Select(b => (5 + b.Y) * TetrisBoard.Width + (3 + b.X)));
            for (int y = 0; y < TetrisBoard.TotalHeight; y++)
                for (int x = 0; x < TetrisBoard.Width; x++)
                    if (!keep.Contains(y * TetrisBoard.Width + x)) board.SetCell(x, y, TetrominoType.Z);
            Assert.True(board.IsValid(piece));

            foreach (bool clockwise in new[] { true, false })
            {
                RotationResult result = RotationSystem.TryRotate(board, piece, clockwise, RotationRule.SRS);
                Assert.False(result.Success);
                Assert.False(RotationSystem.Apply(board, piece, clockwise, RotationRule.SRS));
                Assert.Equal(RotationState.Spawn, piece.Rotation);
                Assert.Equal(3, piece.X);
                Assert.Equal(5, piece.Y);
                Assert.False(piece.LastActionWasRotation);
            }

            // An O piece can rotate inside a tight two-by-two cavity because its shape is rotationally symmetric.
            TetrisBoard cavity = new TetrisBoard();
            ActivePiece o = new ActivePiece(TetrominoType.O, 3, 5);
            BlockOffset[] oCells = Tetromino.GetBlocks(TetrominoType.O, RotationState.Spawn);
            HashSet<int> keepO = new HashSet<int>(oCells.Select(b => (5 + b.Y) * TetrisBoard.Width + (3 + b.X)));
            for (int y = 0; y < TetrisBoard.TotalHeight; y++)
                for (int x = 0; x < TetrisBoard.Width; x++)
                    if (!keepO.Contains(y * TetrisBoard.Width + x)) cavity.SetCell(x, y, TetrominoType.Z);
            RotationResult oResult = RotationSystem.TryRotate(cavity, o, true, RotationRule.SRS);
            Assert.True(oResult.Success);
            Assert.Equal(0, oResult.KickX);
            Assert.Equal(0, oResult.KickY);
            Assert.Equal(RotationState.Right, oResult.To);
            Assert.Equal(3, oResult.FinalX);
            Assert.Equal(5, oResult.FinalY);
        }

        /// <summary>
        /// Tests that rotation engine cancels invalid rotation and keeps state
        /// </summary>
        [Fact]
        public void Rotation_EngineCancelsInvalidRotationAndKeepsState()
        {
            TetrisGame game = TestSupport.NewGame();
            ActivePiece piece = new ActivePiece(TetrominoType.T, 3, 5);
            TestSupport.SetupFullEnclosure(game, piece, Tetromino.GetBlocks(TetrominoType.T, RotationState.Spawn));
            Assert.True(game.RotateClockwise() == false);
            Assert.Equal(RotationState.Spawn, game.Current.Rotation);
            Assert.Equal(3, game.Current.X);
            Assert.Equal(5, game.Current.Y);
            Assert.Equal(0, game.Score);
            Assert.True(game.RotateCounterClockwise() == false);
            Assert.Equal(RotationState.Spawn, game.Current.Rotation);
            List<GameEvent> events = new List<GameEvent>();
            game.DrainEvents(events);
            Assert.Contains(events, e => e.Type == GameEventType.InvalidAction);
            Assert.DoesNotContain(events, e => e.Type == GameEventType.PieceRotated);
        }

        /// <summary>
        /// Tests that rotation near wall bottom and between blocks only succeeds when result is valid
        /// </summary>
        [Fact]
        public void Rotation_NearWallBottomAndBetweenBlocksOnlySucceedsWhenResultIsValid()
        {
            TetrisBoard board = new TetrisBoard();
            // T at the left wall: the direct rotation is blocked by a block below the pivot, so SRS kicks left.
            board.SetCell(1, 7, TetrominoType.Z);
            ActivePiece piece = new ActivePiece(TetrominoType.T, 0, 5) { Rotation = RotationState.Spawn };
            Assert.True(board.IsValid(piece));
            RotationResult result = RotationSystem.TryRotate(board, piece, true, RotationRule.SRS);
            Assert.True(result.Success);
            Assert.Equal(1, result.KickIndex);
            Assert.Equal(-1, result.KickX);
            Assert.Equal(0, result.KickY);
            Assert.Equal(-1, result.FinalX);
            Assert.True(board.IsValid(TetrominoType.T, result.To, result.FinalX, result.FinalY));

            // Rotating a flat S at the floor must keep every block inside the matrix; SRS kicks it up.
            TetrisBoard bottom = new TetrisBoard();
            ActivePiece s = new ActivePiece(TetrominoType.S, 3, 20) { Rotation = RotationState.Spawn };
            Assert.True(bottom.IsValid(s));
            RotationResult floor = RotationSystem.TryRotate(bottom, s, true, RotationRule.SRS);
            Assert.True(floor.Success);
            Assert.Equal(2, floor.KickIndex);
            Assert.Equal(-1, floor.KickY);
            Assert.Equal(19, floor.FinalY);
            Assert.True(bottom.IsValid(TetrominoType.S, floor.To, floor.FinalX, floor.FinalY));

            // A piece in a completely sealed cavity cannot rotate in any direction.
            TetrisBoard sealedBoard = new TetrisBoard();
            ActivePiece sealedPiece = new ActivePiece(TetrominoType.L, 3, 5) { Rotation = RotationState.Spawn };
            foreach (int y in Enumerable.Range(0, TetrisBoard.TotalHeight))
                foreach (int x in Enumerable.Range(0, TetrisBoard.Width))
                    sealedBoard.SetCell(x, y, TetrominoType.O);
            foreach (BlockOffset b in Tetromino.GetBlocks(TetrominoType.L, RotationState.Spawn))
                sealedBoard.ClearCell(3 + b.X, 5 + b.Y);
            Assert.True(sealedBoard.IsValid(sealedPiece));
            Assert.False(RotationSystem.TryRotate(sealedBoard, sealedPiece, true, RotationRule.SRS).Success);
            Assert.False(RotationSystem.TryRotate(sealedBoard, sealedPiece, false, RotationRule.SRS).Success);
        }
    }
}
