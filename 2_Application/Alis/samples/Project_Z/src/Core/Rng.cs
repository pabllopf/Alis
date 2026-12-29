// --------------------------------------------------------------------------
//  File:Rng.cs
//  Alis: PROJECT Z - serializable deterministic random generator
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    /// <summary>SplitMix64 generator. Its single state field is stored in the world save for exact continuation.</summary>
    public sealed class Rng
    {
        public ulong State;

        public Rng() { State = 0x9E3779B97F4A7C15UL; }

        public Rng(ulong seed)
        {
            State = seed == 0UL ? 0x9E3779B97F4A7C15UL : seed;
        }

        public ulong NextUInt64()
        {
            State += 0x9E3779B97F4A7C15UL;
            ulong z = State;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        public double NextDouble() => (NextUInt64() >> 11) * (1.0 / 9007199254740992.0);

        public float NextFloat() => (float)NextDouble();

        public float Range(float min, float max) => min + (max - min) * NextFloat();

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            ulong span = (ulong)(maxExclusive - minInclusive);
            return minInclusive + (int)(NextUInt64() % span);
        }

        public bool Chance(float probability)
        {
            if (probability <= 0f) return false;
            if (probability >= 1f) return true;
            return NextDouble() < probability;
        }

        public T Pick<T>(IList<T> items)
        {
            if (items == null || items.Count == 0) return default(T);
            return items[NextInt(0, items.Count)];
        }

        public void Shuffle<T>(IList<T> items)
        {
            if (items == null) return;
            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = NextInt(0, i + 1);
                T temp = items[i];
                items[i] = items[j];
                items[j] = temp;
            }
        }
    }
}
