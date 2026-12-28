using System;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>Reusable rectangular tile pattern (zero cells are empty).</summary>
    public sealed class TilePattern
    {
        /// <summary>
        /// The cells
        /// </summary>
        private readonly int[] _cells;

        /// <summary>Initializes a pattern from row-major tile identifiers.</summary>
        public TilePattern(int width, int height, int[] cells)
        {
            if (width <= 0 || height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(width), "Pattern dimensions must be positive.");
            }

            if (cells == null || cells.Length != width * height)
            {
                throw new ArgumentException("Pattern cell count does not match width*height.", nameof(cells));
            }

            Width = width;
            Height = height;
            _cells = (int[]) cells.Clone();
        }

        /// <summary>Gets the pattern width in cells.</summary>
        public int Width { get; }

        /// <summary>Gets the pattern height in cells.</summary>
        public int Height { get; }

        /// <summary>Gets the tile identifier at local coordinates or zero.</summary>
        public int Get(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height ? _cells[y * Width + x] : 0;

        /// <summary>Builds a pattern from jagged rows.</summary>
        public static TilePattern FromRows(params int[][] rows)
        {
            if (rows == null || rows.Length == 0 || rows[0] == null)
            {
                throw new ArgumentException("At least one row is required.", nameof(rows));
            }

            int width = rows[0].Length;
            int[] cells = new int[width * rows.Length];
            for (int y = 0; y < rows.Length; y++)
            {
                int[] row = rows[y] ?? Array.Empty<int>();
                for (int x = 0; x < width; x++)
                {
                    cells[y * width + x] = x < row.Length ? row[x] : 0;
                }
            }

            return new TilePattern(width, rows.Length, cells);
        }
    }

    /// <summary>
    ///     Procedural tile stamps (patterns, lines, rectangles and deterministic scatter) that write
    ///     directly into a <see cref="TileMap" /> layer.
    /// </summary>
    public static class TileMapStamps
    {
        /// <summary>Stamps a rectangular pattern at a cell origin; empty pattern cells are skipped unless eraseEmpty is true.</summary>
        public static int Apply(TileMap map, int layerIndex, TilePattern pattern, int originX, int originY, bool eraseEmpty = false)
        {
            if (map == null || pattern == null || map.GetLayer(layerIndex) == null)
            {
                return 0;
            }

            int placed = 0;
            for (int y = 0; y < pattern.Height; y++)
            {
                for (int x = 0; x < pattern.Width; x++)
                {
                    int tileId = pattern.Get(x, y);
                    int cellX = originX + x;
                    int cellY = originY + y;
                    if (tileId == 0)
                    {
                        if (eraseEmpty)
                        {
                            if (map.EraseTile(layerIndex, cellX, cellY))
                            {
                                placed++;
                            }
                        }

                        continue;
                    }

                    map.SetTile(layerIndex, cellX, cellY, tileId);
                    placed++;
                }
            }

            return placed;
        }

        /// <summary>Draws a Bresenham line of tiles and returns the number of cells written.</summary>
        public static int Line(TileMap map, int layerIndex, int tileId, int x0, int y0, int x1, int y1)
        {
            if (map == null || map.GetLayer(layerIndex) == null)
            {
                return 0;
            }

            int dx = Math.Abs(x1 - x0);
            int dy = -Math.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int error = dx + dy;
            int written = 0;
            int x = x0;
            int y = y0;
            while (true)
            {
                if (tileId == 0)
                {
                    if (map.EraseTile(layerIndex, x, y))
                    {
                        written++;
                    }
                }
                else
                {
                    map.SetTile(layerIndex, x, y, tileId);
                    written++;
                }

                if (x == x1 && y == y1)
                {
                    break;
                }

                int doubled = error * 2;
                if (doubled >= dy)
                {
                    error += dy;
                    x += sx;
                }

                if (doubled <= dx)
                {
                    error += dx;
                    y += sy;
                }
            }

            return written;
        }

        /// <summary>Fills or outlines a rectangular tile area.</summary>
        public static int Rectangle(TileMap map, int layerIndex, int tileId, int x, int y, int width, int height, bool outline = false)
        {
            if (map == null || map.GetLayer(layerIndex) == null || width <= 0 || height <= 0)
            {
                return 0;
            }

            int written = 0;
            for (int cy = 0; cy < height; cy++)
            {
                for (int cx = 0; cx < width; cx++)
                {
                    if (outline && cx > 0 && cy > 0 && cx < width - 1 && cy < height - 1)
                    {
                        continue;
                    }

                    map.SetTile(layerIndex, x + cx, y + cy, tileId);
                    written++;
                }
            }

            return written;
        }

        /// <summary>Places tiles deterministically inside a cell rectangle using a seeded LCG and density in (0, 1].</summary>
        public static int Scatter(TileMap map, int layerIndex, int tileId, int x, int y, int width, int height,
            uint seed, float density)
        {
            if (map == null || map.GetLayer(layerIndex) == null || width <= 0 || height <= 0 || density <= 0f || tileId == 0)
            {
                return 0;
            }

            float chance = density >= 1f ? 1f : density;
            uint state = seed == 0u ? 0x9E3779B9u : seed;
            int placed = 0;
            for (int cy = 0; cy < height; cy++)
            {
                for (int cx = 0; cx < width; cx++)
                {
                    state = state * 1664525u + 1013904223u;
                    float normalized = (state & 0x00FFFFFFu) / 16777216f;
                    if (normalized <= chance)
                    {
                        map.SetTile(layerIndex, x + cx, y + cy, tileId);
                        placed++;
                    }
                }
            }

            return placed;
        }
    }
}
