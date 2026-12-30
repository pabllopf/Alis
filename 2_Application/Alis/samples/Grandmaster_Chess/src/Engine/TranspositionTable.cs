// --------------------------------------------------------------------------
//  File:TranspositionTable.cs
//  Alis: GRANDMASTER CHESS - bounded transposition table keyed by Zobrist hash
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.GrandmasterChess
{
    /// <summary>
    /// The tt entry
    /// </summary>
    public readonly struct TTEntry
    {
        /// <summary>
        /// The key
        /// </summary>
        public readonly ulong Key;
        /// <summary>
        /// The depth
        /// </summary>
        public readonly int Depth;
        /// <summary>
        /// The score
        /// </summary>
        public readonly int Score;
        /// <summary>
        /// The flag
        /// </summary>
        public readonly byte Flag;
        /// <summary>
        /// The best move
        /// </summary>
        public readonly ChessMove BestMove;

        /// <summary>
        /// Initializes a new instance of the <see cref="TTEntry"/> class
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="depth">The depth</param>
        /// <param name="score">The score</param>
        /// <param name="flag">The flag</param>
        /// <param name="bestMove">The best move</param>
        public TTEntry(ulong key, int depth, int score, byte flag, ChessMove bestMove)
        {
            Key = key; Depth = depth; Score = score; Flag = flag; BestMove = bestMove;
        }
    }

    /// <summary>Fixed-size direct-mapped transposition table: bounded memory, constant-time probes.</summary>
    public sealed class TranspositionTable
    {
        /// <summary>
        /// The exact
        /// </summary>
        public const byte Exact = 1;
        /// <summary>
        /// The lower bound
        /// </summary>
        public const byte LowerBound = 2;
        /// <summary>
        /// The upper bound
        /// </summary>
        public const byte UpperBound = 3;
        /// <summary>
        /// The entries
        /// </summary>
        private readonly TTEntry[] _entries;
        /// <summary>
        /// The mask
        /// </summary>
        private readonly int _mask;
        /// <summary>
        /// Gets or sets the value of the stores
        /// </summary>
        public int Stores { get; private set; }
        /// <summary>
        /// Gets or sets the value of the hits
        /// </summary>
        public int Hits { get; private set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="TranspositionTable"/> class
        /// </summary>
        /// <param name="sizePowerOfTwo">The size power of two</param>
        public TranspositionTable(int sizePowerOfTwo = 17)
        {
            int size = 1 << Math.Max(10, Math.Min(20, sizePowerOfTwo));
            _entries = new TTEntry[size];
            _mask = size - 1;
        }

        /// <summary>
        /// Gets the value of the capacity
        /// </summary>
        public int Capacity => _entries.Length;

        /// <summary>
        /// Clears this instance
        /// </summary>
        public void Clear() { Array.Clear(_entries, 0, _entries.Length); Stores = 0; Hits = 0; }

        /// <summary>
        /// Tries the probe using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="entry">The entry</param>
        /// <returns>The bool</returns>
        public bool TryProbe(ulong key, out TTEntry entry)
        {
            TTEntry candidate = _entries[(int)(key & (ulong)_mask)];
            if (candidate.Key == key && key != 0)
            {
                entry = candidate;
                Hits++;
                return true;
            }
            entry = default(TTEntry);
            return false;
        }

        /// <summary>
        /// Stores the key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="depth">The depth</param>
        /// <param name="score">The score</param>
        /// <param name="flag">The flag</param>
        /// <param name="bestMove">The best move</param>
        public void Store(ulong key, int depth, int score, byte flag, ChessMove bestMove)
        {
            if (key == 0) return;
            int idx = (int)(key & (ulong)_mask);
            TTEntry old = _entries[idx];
            if (old.Key == 0 || old.Key == key || depth >= old.Depth)
            {
                _entries[idx] = new TTEntry(key, depth, score, flag, bestMove);
                Stores++;
            }
        }
    }
}
