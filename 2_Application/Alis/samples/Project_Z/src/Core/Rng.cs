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
        /// <summary>
        /// The state
        /// </summary>
        public ulong State;

        /// <summary>
        /// Initializes a new instance of the <see cref="Rng"/> class
        /// </summary>
        public Rng() { State = 0x9E3779B97F4A7C15UL; }

        /// <summary>
        /// Initializes a new instance of the <see cref="Rng"/> class
        /// </summary>
        /// <param name="seed">The seed</param>
        public Rng(ulong seed)
        {
            State = seed == 0UL ? 0x9E3779B97F4A7C15UL : seed;
        }

        /// <summary>
        /// Nexts the u int 64
        /// </summary>
        /// <returns>The ulong</returns>
        public ulong NextUInt64()
        {
            State += 0x9E3779B97F4A7C15UL;
            ulong z = State;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        /// <summary>
        /// Nexts the double
        /// </summary>
        /// <returns>The double</returns>
        public double NextDouble() => (NextUInt64() >> 11) * (1.0 / 9007199254740992.0);

        /// <summary>
        /// Nexts the float
        /// </summary>
        /// <returns>The float</returns>
        public float NextFloat() => (float)NextDouble();

        /// <summary>
        /// Ranges the min
        /// </summary>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <returns>The float</returns>
        public float Range(float min, float max) => min + (max - min) * NextFloat();

        /// <summary>
        /// Nexts the int using the specified min inclusive
        /// </summary>
        /// <param name="minInclusive">The min inclusive</param>
        /// <param name="maxExclusive">The max exclusive</param>
        /// <returns>The int</returns>
        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            ulong span = (ulong)(maxExclusive - minInclusive);
            return minInclusive + (int)(NextUInt64() % span);
        }

        /// <summary>
        /// Chances the probability
        /// </summary>
        /// <param name="probability">The probability</param>
        /// <returns>The bool</returns>
        public bool Chance(float probability)
        {
            if (probability <= 0f) return false;
            if (probability >= 1f) return true;
            return NextDouble() < probability;
        }

        /// <summary>
        /// Picks the items
        /// </summary>
        /// <typeparam name="T">The </typeparam>
        /// <param name="items">The items</param>
        /// <returns>The</returns>
        public T Pick<T>(IList<T> items)
        {
            if (items == null || items.Count == 0) return default(T);
            return items[NextInt(0, items.Count)];
        }

        /// <summary>
        /// Shuffles the items
        /// </summary>
        /// <typeparam name="T">The </typeparam>
        /// <param name="items">The items</param>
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
