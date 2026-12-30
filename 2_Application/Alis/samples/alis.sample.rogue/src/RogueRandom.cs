// --------------------------------------------------------------------------
//  File:RogueRandom.cs
//  Alis: Rogue sample - deterministic linear congruential random source
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.Rogue
{
    /// <summary>
    ///     Small deterministic linear congruential generator used for dungeon generation,
    ///     loot and critical hits so runs and tests remain reproducible.
    /// </summary>
    public struct RogueRandom
    {
        /// <summary>
        /// The state
        /// </summary>
        private uint _state;

        /// <summary>Initializes the generator with a seed.</summary>
        /// <param name="seed">Non-zero seed; zero is remapped to a fixed non-zero value.</param>
        public RogueRandom(uint seed)
        {
            _state = seed == 0u ? 0x20C0E026u : seed;
        }

        /// <summary>Returns the next 32-bit pseudo-random value.</summary>
        /// <returns>Next random value.</returns>
        public uint Next()
        {
            _state = _state * 1664525u + 1013904223u;
            return _state;
        }

        /// <summary>Returns a pseudo-random integer in the half-open range.</summary>
        /// <param name="minInclusive">Inclusive lower bound.</param>
        /// <param name="maxExclusive">Exclusive upper bound.</param>
        /// <returns>Random integer.</returns>
        public int Range(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
            {
                return minInclusive;
            }

            uint span = (uint) (maxExclusive - minInclusive);
            return minInclusive + (int) (Next() % span);
        }
    }
}
