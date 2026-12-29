// --------------------------------------------------------------------------
//  File:TranspositionTable.cs
//  Alis: GRANDMASTER CHESS - bounded transposition table keyed by Zobrist hash
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.GrandmasterChess
{
    public readonly struct TTEntry
    {
        public readonly ulong Key;
        public readonly int Depth;
        public readonly int Score;
        public readonly byte Flag;
        public readonly ChessMove BestMove;

        public TTEntry(ulong key, int depth, int score, byte flag, ChessMove bestMove)
        {
            Key = key; Depth = depth; Score = score; Flag = flag; BestMove = bestMove;
        }
    }

    /// <summary>Fixed-size direct-mapped transposition table: bounded memory, constant-time probes.</summary>
    public sealed class TranspositionTable
    {
        public const byte Exact = 1;
        public const byte LowerBound = 2;
        public const byte UpperBound = 3;
        private readonly TTEntry[] _entries;
        private readonly int _mask;
        public int Stores { get; private set; }
        public int Hits { get; private set; }

        public TranspositionTable(int sizePowerOfTwo = 17)
        {
            int size = 1 << Math.Max(10, Math.Min(20, sizePowerOfTwo));
            _entries = new TTEntry[size];
            _mask = size - 1;
        }

        public int Capacity => _entries.Length;

        public void Clear() { Array.Clear(_entries, 0, _entries.Length); Stores = 0; Hits = 0; }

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
