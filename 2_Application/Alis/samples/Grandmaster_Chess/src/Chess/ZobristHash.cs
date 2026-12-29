// --------------------------------------------------------------------------
//  File:ZobristHash.cs
//  Alis: GRANDMASTER CHESS - deterministic Zobrist keys for transpositions and repetition
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.GrandmasterChess
{
    /// <summary>Deterministic Zobrist key table shared by the position, repetition detector and engine table.</summary>
    public static class ZobristHash
    {
        public static readonly ulong[,] PieceKeys = new ulong[12, 64];
        public static readonly ulong SideKey;
        public static readonly ulong[] CastlingKeys = new ulong[16];
        public static readonly ulong[] EnPassantKeys = new ulong[8];

        static ZobristHash()
        {
            Random rng = new Random(0x5A17C0DE);
            for (int p = 0; p < 12; p++)
                for (int s = 0; s < 64; s++)
                    PieceKeys[p, s] = Next(rng);
            SideKey = Next(rng);
            for (int i = 0; i < 16; i++) CastlingKeys[i] = Next(rng);
            for (int i = 0; i < 8; i++) EnPassantKeys[i] = Next(rng);
        }

        private static ulong Next(Random rng)
        {
            ulong a = (ulong)(uint)rng.Next();
            ulong b = (ulong)(uint)rng.Next();
            return (a << 32) | b;
        }

        public static int PieceIndex(Piece piece)
        {
            if (piece.IsNone) return -1;
            return (piece.Color == PieceColor.White ? 0 : 6) + ((int)piece.Type - 1);
        }
    }
}
