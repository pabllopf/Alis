// --------------------------------------------------------------------------
//  File:MineGenerator.cs
//  Alis: MINESWEEPER EVOLUTION - deterministic mine placement with protected cells
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Minesweeper
{
    /// <summary>Small deterministic SplitMix64 generator, stable across .NET versions.</summary>
    public sealed class DeterministicRandom
    {
        /// <summary>
        /// The state
        /// </summary>
        private ulong _state;
        /// <summary>
        /// Initializes a new instance of the <see cref="DeterministicRandom"/> class
        /// </summary>
        /// <param name="seed">The seed</param>
        public DeterministicRandom(ulong seed) { _state = seed; }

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
        /// <exception cref="ArgumentOutOfRangeException"></exception>
        /// <returns>The int</returns>
        public int NextInt(int maxExclusive)
        {
            if (maxExclusive <= 0) throw new ArgumentOutOfRangeException(nameof(maxExclusive));
            return (int)(NextUInt64() % (ulong)maxExclusive);
        }
    }

    /// <summary>Creates mine layouts with exact counts and no duplicates.</summary>
    public static class MineGenerator
    {
        /// <summary>Returns the cells that must stay mine-free for the first click (always the cell itself).</summary>
        public static List<int> BuildProtectedSet(BoardConfig config, int firstIndex, bool protectNeighbors)
        {
            List<int> result = new List<int>(9);
            if (firstIndex < 0 || firstIndex >= config.CellCount) return result;
            result.Add(firstIndex);
            if (!protectNeighbors) return result;
            int fx = firstIndex % config.Width, fy = firstIndex / config.Width;
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int nx = fx + dx, ny = fy + dy;
                    if (nx < 0 || ny < 0 || nx >= config.Width || ny >= config.Height) continue;
                    result.Add(ny * config.Width + nx);
                }
            }
            return result;
        }

        /// <summary>Generates exactly config.Mines distinct cells outside the protected set.</summary>
        public static bool[] Generate(BoardConfig config, IReadOnlyCollection<int> protectedCells, ulong seed)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (!config.Validate(out string error)) throw new ArgumentException(error, nameof(config));
            bool[] mines = new bool[config.CellCount];
            if (config.Mines == 0) return mines;
            bool[] blocked = new bool[config.CellCount];
            if (protectedCells != null)
            {
                foreach (int cell in protectedCells)
                    if (cell >= 0 && cell < config.CellCount) blocked[cell] = true;
            }
            List<int> eligible = new List<int>(config.CellCount);
            for (int i = 0; i < config.CellCount; i++) if (!blocked[i]) eligible.Add(i);
            if (eligible.Count < config.Mines)
                throw new InvalidOperationException("Not enough cells remain outside the protected set for " + config.Mines + " mines.");
            DeterministicRandom rng = new DeterministicRandom(seed);
            for (int i = 0; i < config.Mines; i++)
            {
                int j = i + rng.NextInt(eligible.Count - i);
                int tmp = eligible[i];
                eligible[i] = eligible[j];
                eligible[j] = tmp;
                mines[eligible[i]] = true;
            }
            return mines;
        }

        /// <summary>Normal generation with automatic fallback to protecting only the clicked cell on tiny dense boards.</summary>
        public static bool[] GenerateForFirstClick(BoardConfig config, int firstIndex, ulong seed, out bool neighborhoodProtected)
        {
            List<int> protectedCells = BuildProtectedSet(config, firstIndex, config.ProtectNeighbors);
            if (config.Mines <= config.CellCount - protectedCells.Count)
            {
                neighborhoodProtected = config.ProtectNeighbors && protectedCells.Count > 1;
                return Generate(config, protectedCells, seed);
            }
            neighborhoodProtected = false;
            return Generate(config, new[] { firstIndex }, seed);
        }
    }
}
