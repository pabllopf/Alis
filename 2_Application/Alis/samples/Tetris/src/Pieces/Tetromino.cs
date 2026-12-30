// --------------------------------------------------------------------------
//  File:Tetromino.cs
//  Alis: TETRIS BLOCK MASTER - seven tetromino geometries and deterministic 7-bag generator
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Tetris
{
    /// <summary>
    /// The block offset
    /// </summary>
    public readonly struct BlockOffset
    {
        /// <summary>
        /// The 
        /// </summary>
        public readonly int X;
        /// <summary>
        /// The 
        /// </summary>
        public readonly int Y;
        /// <summary>
        /// Initializes a new instance of the <see cref="BlockOffset"/> class
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        public BlockOffset(int x, int y) { X = x; Y = y; }
    }

    /// <summary>Canonical SRS piece geometries in 4x4 local coordinates for all four rotation states.</summary>
    public static class Tetromino
    {
        /// <summary>
        /// The build shapes
        /// </summary>
        private static readonly BlockOffset[][][] Shapes = BuildShapes();

        /// <summary>
        /// Builds the shapes
        /// </summary>
        /// <exception cref="InvalidOperationException">A tetromino must contain exactly four blocks.</exception>
        /// <exception cref="InvalidOperationException">Tetromino matrix row must have four cells.</exception>
        /// <returns>The shapes</returns>
        private static BlockOffset[][][] BuildShapes()
        {
            string[][] text =
            {
                new[] { // I
                    "....", "IIII", "....", "....",
                    "..I.", "..I.", "..I.", "..I.",
                    "....", "....", "IIII", "....",
                    ".I..", ".I..", ".I..", ".I.."
                },
                new[] { // O
                    ".OO.", ".OO.", "....", "....",
                    ".OO.", ".OO.", "....", "....",
                    ".OO.", ".OO.", "....", "....",
                    ".OO.", ".OO.", "....", "...."
                },
                new[] { // T
                    ".T..", "TTT.", "....", "....",
                    ".T..", ".TT.", ".T..", "....",
                    "....", "TTT.", ".T..", "....",
                    ".T..", "TT..", ".T..", "...."
                },
                new[] { // S
                    ".SS.", "SS..", "....", "....",
                    ".S..", ".SS.", "..S.", "....",
                    "....", ".SS.", "SS..", "....",
                    "S...", "SS..", ".S..", "...."
                },
                new[] { // Z
                    "ZZ..", ".ZZ.", "....", "....",
                    "..Z.", ".ZZ.", ".Z..", "....",
                    "....", "ZZ..", ".ZZ.", "....",
                    ".Z..", "ZZ..", "Z...", "...."
                },
                new[] { // J
                    "J...", "JJJ.", "....", "....",
                    ".JJ.", ".J..", ".J..", "....",
                    "....", "JJJ.", "..J.", "....",
                    ".J..", ".J..", "JJ..", "...."
                },
                new[] { // L
                    "..L.", "LLL.", "....", "....",
                    ".L..", ".L..", ".LL.", "....",
                    "....", "LLL.", "L...", "....",
                    "LL..", ".L..", ".L..", "...."
                }
            };
            BlockOffset[][][] shapes = new BlockOffset[7][][];
            for (int t = 0; t < 7; t++)
            {
                shapes[t] = new BlockOffset[4][];
                for (int r = 0; r < 4; r++)
                {
                    List<BlockOffset> blocks = new List<BlockOffset>(4);
                    for (int row = 0; row < 4; row++)
                    {
                        string line = text[t][r * 4 + row];
                        if (line.Length != 4) throw new InvalidOperationException("Tetromino matrix row must have four cells.");
                        for (int col = 0; col < 4; col++)
                            if (line[col] != '.') blocks.Add(new BlockOffset(col, row));
                    }
                    if (blocks.Count != 4) throw new InvalidOperationException("A tetromino must contain exactly four blocks.");
                    shapes[t][r] = blocks.ToArray();
                }
            }
            return shapes;
        }

        /// <summary>
        /// Gets the blocks using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <param name="rotation">The rotation</param>
        /// <returns>The block offset array</returns>
        public static BlockOffset[] GetBlocks(TetrominoType type, RotationState rotation)
        {
            return Shapes[(int)type][(int)rotation];
        }

        /// <summary>
        /// Gets the blocks using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <param name="rotation">The rotation</param>
        /// <returns>The block offset array</returns>
        public static BlockOffset[] GetBlocks(TetrominoType type, int rotation)
        {
            int r = ((rotation % 4) + 4) % 4;
            return Shapes[(int)type][r];
        }

        /// <summary>Returns the four absolute board coordinates of a piece at the supplied position/rotation.</summary>
        public static void GetAbsoluteBlocks(TetrominoType type, RotationState rotation, int x, int y, BlockOffset[] destination)
        {
            BlockOffset[] blocks = GetBlocks(type, rotation);
            for (int i = 0; i < 4; i++) destination[i] = new BlockOffset(x + blocks[i].X, y + blocks[i].Y);
        }

        /// <summary>
        /// Rotates the state
        /// </summary>
        /// <param name="state">The state</param>
        /// <param name="direction">The direction</param>
        /// <returns>The rotation state</returns>
        public static RotationState Rotate(RotationState state, int direction)
        {
            int next = ((int)state + (direction >= 0 ? 1 : 3)) % 4;
            return (RotationState)next;
        }
    }

    /// <summary>Small deterministic PRNG whose state is persisted for exact continue support.</summary>
    public sealed class TetrisRandom
    {
        /// <summary>
        /// The state
        /// </summary>
        private ulong _state;
        /// <summary>
        /// Initializes a new instance of the <see cref="TetrisRandom"/> class
        /// </summary>
        /// <param name="seed">The seed</param>
        public TetrisRandom(ulong seed) { _state = seed; }
        /// <summary>
        /// Gets or sets the value of the state
        /// </summary>
        public ulong State { get { return _state; } set { _state = value; } }
        /// <summary>
        /// Nexts the u int 64
        /// </summary>
        /// <returns>The ulong</returns>
        public ulong NextUInt64()
        {
            _state += 0x9E3779B97F4A7C15UL;
            ulong z = _state;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
        /// <summary>
        /// Nexts the int using the specified max exclusive
        /// </summary>
        /// <param name="maxExclusive">The max exclusive</param>
        /// <returns>The int</returns>
        public int NextInt(int maxExclusive) => maxExclusive <= 0 ? 0 : (int)(NextUInt64() % (ulong)maxExclusive);
    }

    /// <summary>7-bag piece generator: every bag contains each tetromino exactly once, shuffled deterministically.</summary>
    public sealed class PieceGenerator
    {
        /// <summary>
        /// The random
        /// </summary>
        private readonly TetrisRandom _random;
        /// <summary>
        /// The tetromino type
        /// </summary>
        private readonly List<TetrominoType> _queue = new List<TetrominoType>(16);
        /// <summary>
        /// The fixed sequence
        /// </summary>
        private readonly TetrominoType[] _fixedSequence;
        /// <summary>
        /// The fixed index
        /// </summary>
        private int _fixedIndex;

        /// <summary>
        /// Initializes a new instance of the <see cref="PieceGenerator"/> class
        /// </summary>
        /// <param name="seed">The seed</param>
        /// <param name="fixedSequence">The fixed sequence</param>
        public PieceGenerator(ulong seed, TetrominoType[] fixedSequence = null)
        {
            _random = new TetrisRandom(seed != 0 ? seed : 0x9E3779B97F4A7C15UL);
            _fixedSequence = fixedSequence != null && fixedSequence.Length > 0 ? (TetrominoType[])fixedSequence.Clone() : null;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="PieceGenerator"/> class
        /// </summary>
        /// <param name="randomState">The random state</param>
        /// <param name="queue">The queue</param>
        /// <param name="fixedIndex">The fixed index</param>
        /// <param name="fixedSequence">The fixed sequence</param>
        public PieceGenerator(ulong randomState, int[] queue, int fixedIndex, TetrominoType[] fixedSequence = null)
        {
            _random = new TetrisRandom(randomState == 0 ? 1UL : randomState);
            _fixedSequence = fixedSequence != null && fixedSequence.Length > 0 ? (TetrominoType[])fixedSequence.Clone() : null;
            _fixedIndex = Math.Max(0, fixedIndex);
            if (queue != null)
                for (int i = 0; i < queue.Length; i++)
                    if (queue[i] >= 0 && queue[i] <= 6) _queue.Add((TetrominoType)queue[i]);
        }

        /// <summary>
        /// Gets the value of the preview
        /// </summary>
        public IReadOnlyList<TetrominoType> Preview => _queue;
        /// <summary>
        /// Gets the value of the queue count
        /// </summary>
        public int QueueCount => _queue.Count;
        /// <summary>
        /// Gets the value of the random state
        /// </summary>
        public ulong RandomState { get { return _random.State; } }
        /// <summary>
        /// Gets the value of the fixed index
        /// </summary>
        public int FixedIndex { get { return _fixedIndex; } }
        /// <summary>
        /// Gets the value of the is fixed sequence
        /// </summary>
        public bool IsFixedSequence => _fixedSequence != null;
        /// <summary>
        /// Gets the value of the fixed sequence snapshot
        /// </summary>
        public TetrominoType[] FixedSequenceSnapshot => _fixedSequence != null ? (TetrominoType[])_fixedSequence.Clone() : null;

        /// <summary>Ensures at least <paramref name="count"/> upcoming pieces are buffered in preview order.</summary>
        public void EnsurePreview(int count)
        {
            while (_queue.Count < count) AddNextBagOrFixed();
        }

        /// <summary>
        /// Adds the next bag or fixed
        /// </summary>
        private void AddNextBagOrFixed()
        {
            if (_fixedSequence != null)
            {
                _queue.Add(_fixedSequence[_fixedIndex % _fixedSequence.Length]);
                _fixedIndex++;
                return;
            }
            List<TetrominoType> bag = new List<TetrominoType>(TetrominoInfo.AllTypes);
            for (int i = bag.Count - 1; i > 0; i--)
            {
                int j = _random.NextInt(i + 1);
                TetrominoType tmp = bag[i];
                bag[i] = bag[j];
                bag[j] = tmp;
            }
            _queue.AddRange(bag);
        }

        /// <summary>Draws the next piece and refills the preview buffer.</summary>
        public TetrominoType NextType(int previewCount = 0)
        {
            if (_queue.Count == 0) AddNextBagOrFixed();
            TetrominoType next = _queue[0];
            _queue.RemoveAt(0);
            EnsurePreview(previewCount);
            return next;
        }

        /// <summary>
        /// Queues the snapshot
        /// </summary>
        /// <returns>The data</returns>
        public int[] QueueSnapshot()
        {
            int[] data = new int[_queue.Count];
            for (int i = 0; i < data.Length; i++) data[i] = (int)_queue[i];
            return data;
        }
    }
}
