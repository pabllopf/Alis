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
        private static readonly int[] OffsetsX = { -1, 0, 1, -1, 1, -1, 0, 1 };
        private static readonly int[] OffsetsY = { -1, -1, -1, 0, 0, 1, 1, 1 };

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

        public static bool TryGetNeighbor(int index, int width, int height, int dx, int dy, out int neighbor)
        {
            int x = index % width + dx, y = index / width + dy;
            if (x < 0 || y < 0 || x >= width || y >= height) { neighbor = -1; return false; }
            neighbor = y * width + x;
            return true;
        }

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
