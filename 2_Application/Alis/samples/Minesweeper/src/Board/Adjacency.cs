// --------------------------------------------------------------------------
//  File:Adjacency.cs
//  Alis: MINESWEEPER EVOLUTION - eight-neighbour mine counts
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.Minesweeper
{
    /// <summary>Computes adjacent mine values once per generation/load. Edge and corner cells are handled by bounds checks.</summary>
    public static class Adjacency
    {
        /// <summary>
        /// The offsets
        /// </summary>
        private static readonly int[] OffsetsX = { -1, 0, 1, -1, 1, -1, 0, 1 };
        /// <summary>
        /// The offsets
        /// </summary>
        private static readonly int[] OffsetsY = { -1, -1, -1, 0, 0, 1, 1, 1 };

        /// <summary>
        /// Computes the mines
        /// </summary>
        /// <param name="mines">The mines</param>
        /// <param name="adjacency">The adjacency</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        public static void Compute(bool[] mines, byte[] adjacency, int width, int height)
        {
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int count = 0;
                    for (int k = 0; k < 8; k++)
                    {
                        int nx = x + OffsetsX[k], ny = y + OffsetsY[k];
                        if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
                        if (mines[ny * width + nx]) count++;
                    }
                    adjacency[y * width + x] = (byte)count;
                }
            }
        }

        /// <summary>
        /// Counts the mines
        /// </summary>
        /// <param name="mines">The mines</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="index">The index</param>
        /// <returns>The count</returns>
        public static int Count(bool[] mines, int width, int height, int index)
        {
            if (index < 0 || index >= width * height) return 0;
            int x = index % width, y = index / width, count = 0;
            for (int k = 0; k < 8; k++)
            {
                int nx = x + OffsetsX[k], ny = y + OffsetsY[k];
                if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
                if (mines[ny * width + nx]) count++;
            }
            return count;
        }

        /// <summary>
        /// Tries the get neighbor using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        /// <param name="neighbor">The neighbor</param>
        /// <returns>The bool</returns>
        public static bool TryGetNeighbor(int index, int width, int height, int dx, int dy, out int neighbor)
        {
            int x = index % width + dx, y = index / width + dy;
            if (x < 0 || y < 0 || x >= width || y >= height) { neighbor = -1; return false; }
            neighbor = y * width + x;
            return true;
        }

        /// <summary>
        /// Fors the each neighbor using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="action">The action</param>
        /// <returns>The count</returns>
        public static int ForEachNeighbor(int index, int width, int height, System.Action<int> action)
        {
            int count = 0;
            int x = index % width, y = index / width;
            for (int k = 0; k < 8; k++)
            {
                int nx = x + OffsetsX[k], ny = y + OffsetsY[k];
                if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
                action(ny * width + nx);
                count++;
            }
            return count;
        }
    }
}
