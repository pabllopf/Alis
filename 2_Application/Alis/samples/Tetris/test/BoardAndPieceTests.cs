using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Sample.Tetris;
using Xunit;

namespace Alis.Sample.Tetris.Tests
{
    /// <summary>
    /// The board and piece tests class
    /// </summary>
    public sealed class BoardAndPieceTests
    {
        /// <summary>
        /// Cellses the blocks
        /// </summary>
        /// <param name="blocks">The blocks</param>
        /// <returns>The string</returns>
        private static string Cells(BlockOffset[] blocks)
        {
            return string.Join(",", blocks.OrderBy(b => b.Y).ThenBy(b => b.X).Select(b => "(" + b.X + "," + b.Y + ")"));
        }

        /// <summary>
        /// Tests that board has correct dimensions and cell model
        /// </summary>
        [Fact]
        public void Board_HasCorrectDimensionsAndCellModel()
        {
            TetrisBoard board = new TetrisBoard();
            Assert.Equal(10, TetrisBoard.Width);
            Assert.Equal(20, TetrisBoard.VisibleHeight);
            Assert.Equal(2, TetrisBoard.HiddenRows);
            Assert.Equal(22, TetrisBoard.TotalHeight);
            Assert.Equal(220, TetrisBoard.CellCount);
            Assert.Equal(0, board.CountOccupiedCells());
            Assert.True(board.IsValid(TetrominoType.T, RotationState.Spawn, 3, 0));
            Assert.True(board.IsValid(TetrominoType.I, RotationState.Spawn, 3, 0));
            Assert.Null(board.CellAt(-1, 0));
            Assert.Null(board.CellAt(10, 5));
            Assert.Null(board.CellAt(0, 22));
            Assert.NotNull(board.CellAt(9, 21));
            board.SetCell(4, 21, TetrominoType.J);
            Assert.True(board.IsOccupied(4, 21));
            Assert.Equal(TetrominoType.J, board.CellAt(4, 21).Type);
            board.ClearCell(4, 21);
            Assert.False(board.IsOccupied(4, 21));
        }

        /// <summary>
        /// Tests that board rejects walls floor and occupied blocks
        /// </summary>
        [Fact]
        public void Board_RejectsWallsFloorAndOccupiedBlocks()
        {
            TetrisBoard board = new TetrisBoard();
            // Horizontal limits.
            Assert.False(board.IsValid(TetrominoType.T, RotationState.Spawn, -1, 5));
            Assert.False(board.IsValid(TetrominoType.T, RotationState.Spawn, 8, 5));
            Assert.True(board.IsValid(TetrominoType.T, RotationState.Spawn, 0, 5));
            Assert.True(board.IsValid(TetrominoType.T, RotationState.Spawn, 7, 5));
            // Floor limit (row 22 is the first row outside the 10x22 matrix).
            Assert.False(board.IsValid(TetrominoType.O, RotationState.Spawn, 4, 21));
            Assert.True(board.IsValid(TetrominoType.O, RotationState.Spawn, 4, 20));
            Assert.Equal(20, board.GetDropY(new ActivePiece(TetrominoType.O, 4, 0)));
            // Occupied cells block movement in every direction and rotation.
            board.SetCell(4, 10, TetrominoType.S);
            Assert.False(board.IsValid(TetrominoType.O, RotationState.Spawn, 3, 9));
            Assert.False(board.IsValid(TetrominoType.T, RotationState.Spawn, 3, 10));
            Assert.False(board.IsValid(TetrominoType.O, RotationState.Right, 3, 9));
            Assert.True(board.IsValid(TetrominoType.O, RotationState.Spawn, 5, 9));
            // Rows above the hidden spawn rows are outside the matrix, while rows 0 and 1 are valid hidden rows.
            Assert.True(board.IsValid(TetrominoType.T, RotationState.Spawn, 3, 0));
            Assert.False(board.IsValid(TetrominoType.T, RotationState.Spawn, 3, -1));
            Assert.False(board.IsValid(TetrominoType.T, RotationState.Spawn, 3, -3));
        }

        /// <summary>
        /// Tests that board lock updates matrix with piece type
        /// </summary>
        [Fact]
        public void Board_LockUpdatesMatrixWithPieceType()
        {
            TetrisBoard board = new TetrisBoard();
            ActivePiece piece = new ActivePiece(TetrominoType.L, 3, 5);
            bool lockOut = board.LockPiece(piece);
            Assert.False(lockOut);
            Assert.Equal(4, board.CountOccupiedCells());
            Assert.True(board.IsOccupied(5, 5));
            Assert.True(board.IsOccupied(3, 6));
            Assert.True(board.IsOccupied(4, 6));
            Assert.True(board.IsOccupied(5, 6));
            Assert.Equal(TetrominoType.L, board.CellAt(5, 5).Type);
            Assert.Equal(TetrominoType.L, board.CellAt(4, 6).Type);
            Assert.False(board.IsOccupied(4, 5));
        }

        /// <summary>
        /// Tests that pieces all seven have exact four block spawn geometry
        /// </summary>
        [Fact]
        public void Pieces_AllSevenHaveExactFourBlockSpawnGeometry()
        {
            Dictionary<TetrominoType, string> expected = new Dictionary<TetrominoType, string>
            {
                [TetrominoType.I] = "(0,1),(1,1),(2,1),(3,1)",
                [TetrominoType.O] = "(1,0),(2,0),(1,1),(2,1)",
                [TetrominoType.T] = "(1,0),(0,1),(1,1),(2,1)",
                [TetrominoType.S] = "(1,0),(2,0),(0,1),(1,1)",
                [TetrominoType.Z] = "(0,0),(1,0),(1,1),(2,1)",
                [TetrominoType.J] = "(0,0),(0,1),(1,1),(2,1)",
                [TetrominoType.L] = "(2,0),(0,1),(1,1),(2,1)"
            };
            Assert.Equal(7, TetrominoInfo.AllTypes.Length);
            foreach (TetrominoType type in TetrominoInfo.AllTypes)
            {
                BlockOffset[] spawn = Tetromino.GetBlocks(type, RotationState.Spawn);
                Assert.Equal(4, spawn.Length);
                Assert.Equal(expected[type], Cells(spawn));
                for (int r = 0; r < 4; r++)
                {
                    BlockOffset[] blocks = Tetromino.GetBlocks(type, r);
                    Assert.Equal(4, blocks.Length);
                    Assert.Equal(4, blocks.Select(b => b.X + "," + b.Y).Distinct().Count());
                    Assert.All(blocks, b => Assert.InRange(b.X, 0, 3));
                    Assert.All(blocks, b => Assert.InRange(b.Y, 0, 3));
                }
            }
        }

        /// <summary>
        /// Tests that rotations preserve geometry and cycle back to spawn
        /// </summary>
        [Fact]
        public void Rotations_PreserveGeometryAndCycleBackToSpawn()
        {
            foreach (TetrominoType type in TetrominoInfo.AllTypes)
            {
                BlockOffset[] original = Tetromino.GetBlocks(type, RotationState.Spawn);
                RotationState state = RotationState.Spawn;
                for (int i = 0; i < 4; i++)
                {
                    BlockOffset[] blocks = Tetromino.GetBlocks(type, state);
                    Assert.Equal(4, blocks.Length);
                    Assert.Equal(4, blocks.Select(b => b.X + "," + b.Y).Distinct().Count());
                    // Every rotation keeps all four cells edge-connected as one tetromino.
                    HashSet<int> set = new HashSet<int>(blocks.Select(b => b.Y * 4 + b.X));
                    Queue<int> queue = new Queue<int>();
                    queue.Enqueue(set.First());
                    HashSet<int> visited = new HashSet<int>();
                    while (queue.Count > 0)
                    {
                        int cur = queue.Dequeue();
                        if (!visited.Add(cur)) continue;
                        int cx = cur % 4, cy = cur / 4;
                        int[] next = { cur + 1, cur - 1, cur + 4, cur - 4 };
                        for (int k = 0; k < 4; k++)
                        {
                            int nx = next[k] % 4, ny = next[k] / 4;
                            if (Math.Abs(nx - cx) + Math.Abs(ny - cy) != 1) continue;
                            if (next[k] >= 0 && next[k] < 16 && set.Contains(next[k])) queue.Enqueue(next[k]);
                        }
                    }
                    Assert.Equal(4, visited.Count);
                    state = Tetromino.Rotate(state, 1);
                }
                Assert.Equal(RotationState.Spawn, state);
                Assert.Equal(Cells(original), Cells(Tetromino.GetBlocks(type, state)));
                // Bounding box dimensions swap or stay consistent, never distort the piece.
                foreach (RotationState rot in new[] { RotationState.Spawn, RotationState.Right, RotationState.Two, RotationState.Left })
                {
                    BlockOffset[] blocks = Tetromino.GetBlocks(type, rot);
                    int w = blocks.Max(b => b.X) - blocks.Min(b => b.X) + 1;
                    int h = blocks.Max(b => b.Y) - blocks.Min(b => b.Y) + 1;
                    if (type == TetrominoType.I) Assert.True((w == 4 && h == 1) || (w == 1 && h == 4));
                    else if (type == TetrominoType.O) Assert.True(w == 2 && h == 2);
                    else Assert.True((w == 3 && h == 2) || (w == 2 && h == 3));
                }
            }
        }

        /// <summary>
        /// Tests that piece generator seven bag contains every piece once per bag
        /// </summary>
        [Fact]
        public void PieceGenerator_SevenBagContainsEveryPieceOncePerBag()
        {
            for (ulong seed = 1; seed <= 25; seed++)
            {
                PieceGenerator generator = new PieceGenerator(seed);
                for (int bag = 0; bag < 8; bag++)
                {
                    HashSet<TetrominoType> seen = new HashSet<TetrominoType>();
                    for (int i = 0; i < 7; i++)
                    {
                        TetrominoType next = generator.NextType(0);
                        Assert.True(seen.Add(next), "Piece repeated inside a 7-bag for seed " + seed);
                    }
                    Assert.Equal(7, seen.Count);
                    foreach (TetrominoType type in TetrominoInfo.AllTypes) Assert.Contains(type, seen);
                }
            }
        }

        /// <summary>
        /// Tests that piece generator is deterministic from seed and next queue works
        /// </summary>
        [Fact]
        public void PieceGenerator_IsDeterministicFromSeedAndNextQueueWorks()
        {
            PieceGenerator a = new PieceGenerator(424242UL);
            PieceGenerator b = new PieceGenerator(424242UL);
            a.EnsurePreview(5);
            b.EnsurePreview(5);
            Assert.True(a.QueueCount >= 5);
            Assert.Equal(a.QueueSnapshot(), b.QueueSnapshot());
            for (int i = 0; i < 21; i++) Assert.Equal(a.NextType(5), b.NextType(5));
            Assert.Equal(a.QueueSnapshot(), b.QueueSnapshot());
            Assert.Equal(a.RandomState, b.RandomState);

            // Queue ordering matches NextType and preview buffer is replenished.
            PieceGenerator q = new PieceGenerator(7UL);
            q.EnsurePreview(5);
            TetrominoType expected = q.Preview[0];
            TetrominoType actual = q.NextType(5);
            Assert.Equal(expected, actual);
            Assert.True(q.QueueCount >= 5);
            for (int i = 0; i < 5; i++)
            {
                TetrominoType front = q.Preview[0];
                Assert.Equal(front, q.NextType(5));
            }
            Assert.True(q.QueueCount >= 5);

            // Fixed sequence support is deterministic and repeating.
            PieceGenerator fixedGen = new PieceGenerator(1UL, new[] { TetrominoType.T, TetrominoType.O, TetrominoType.I });
            Assert.Equal(TetrominoType.T, fixedGen.NextType(2));
            Assert.Equal(TetrominoType.O, fixedGen.NextType(2));
            Assert.Equal(TetrominoType.I, fixedGen.NextType(2));
            Assert.Equal(TetrominoType.T, fixedGen.NextType(2));
        }

        /// <summary>
        /// Tests that hold stores swaps and limits once per locked piece
        /// </summary>
        [Fact]
        public void Hold_StoresSwapsAndLimitsOncePerLockedPiece()
        {
            TetrisGameOptions options = TetrisModeCatalog.CreateOptions(GameMode.Marathon);
            options.StartLevel = 1;
            options.FixedPieceSequence = new[] { TetrominoType.T, TetrominoType.S, TetrominoType.Z, TetrominoType.J, TetrominoType.L, TetrominoType.O, TetrominoType.I };
            options.Seed = 1;
            TetrisGame game = TetrisGame.Create(options);
            Assert.Equal(TetrominoType.T, game.Current.Type);
            Assert.Null(game.HoldPiece);
            Assert.False(game.HoldUsed);
            Assert.Equal(TetrominoType.S, game.NextPreview[0]);
            Assert.Equal(TetrominoType.Z, game.NextPreview[1]);

            Assert.True(game.Hold());
            Assert.Equal(TetrominoType.T, game.HoldPiece);
            Assert.Equal(TetrominoType.S, game.Current.Type);
            Assert.True(game.HoldUsed);
            Assert.Equal(1, game.HoldUses);
            Assert.False(game.Hold()); // only one hold per piece
            Assert.Equal(TetrominoType.S, game.Current.Type);
            Assert.Equal(1, game.HoldUses);

            game.HardDrop(); // lock S, spawn Z and restore hold permission
            Assert.Equal(TetrominoType.Z, game.Current.Type);
            Assert.False(game.HoldUsed);
            Assert.False(game.HoldEnabled == false);
            Assert.True(game.Hold());
            Assert.Equal(TetrominoType.Z, game.HoldPiece);
            Assert.Equal(TetrominoType.T, game.Current.Type);
            Assert.Equal(2, game.HoldUses);
            Assert.False(game.Hold());

            // A disabled HOLD rule never reaches the hold slot.
            TetrisGameOptions disabled = options.Clone();
            disabled.HoldEnabled = false;
            TetrisGame noHold = TetrisGame.Create(disabled);
            Assert.False(noHold.Hold());
            Assert.Null(noHold.HoldPiece);
            Assert.Equal(TetrominoType.T, noHold.Current.Type);
            Assert.Equal(0, noHold.HoldUses);
        }

        /// <summary>
        /// Tests that hold first use and swap keep queue order
        /// </summary>
        [Fact]
        public void Hold_FirstUseAndSwapKeepQueueOrder()
        {
            TetrisGameOptions options = TetrisModeCatalog.CreateOptions(GameMode.Marathon);
            options.FixedPieceSequence = new[] { TetrominoType.I, TetrominoType.O, TetrominoType.T, TetrominoType.S, TetrominoType.Z };
            TetrisGame game = TetrisGame.Create(options);
            Assert.True(game.Hold());
            Assert.Equal(TetrominoType.I, game.HoldPiece);
            Assert.Equal(TetrominoType.O, game.Current.Type);
            game.HardDrop();
            Assert.Equal(TetrominoType.T, game.Current.Type);
            // Queue is T, S, Z after O was spawned; swapping with hold keeps upcoming order intact.
            Assert.True(game.Hold());
            Assert.Equal(TetrominoType.T, game.HoldPiece);
            Assert.Equal(TetrominoType.I, game.Current.Type);
            Assert.Equal(TetrominoType.S, game.NextPreview[0]);
            Assert.Equal(TetrominoType.Z, game.NextPreview[1]);
        }
    }
}
