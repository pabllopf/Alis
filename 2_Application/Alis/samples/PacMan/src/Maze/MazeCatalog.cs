// --------------------------------------------------------------------------
//  File:MazeCatalog.cs
//  Alis: PAC-MAN THE MAZE MASTER - data-driven 28x30 classic maze layouts
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.PacMan
{
    /// <summary>ASCII maze data and documented variant openings. Rendering never hardcodes cell positions.</summary>
    public static class MazeCatalog
    {
        /// <summary>
        /// The width
        /// </summary>
        public const int Width = 28;
        /// <summary>
        /// The height
        /// </summary>
        public const int Height = 30;

        /// <summary>
        /// The classic rows
        /// </summary>
        private static readonly string[] ClassicRows =
        {
            "############################",
            "#............##............#",
            "#.####.#####.##.#####.####.#",
            "#o####.#####.##.#####.####o#",
            "#.####.#####.##.#####.####.#",
            "#..........................#",
            "#.####.##.########.##.####.#",
            "#.####.##.########.##.####.#",
            "#......##....##....##......#",
            "######.##### ## #####.######",
            "     #.##### ## #####.#     ",
            "     #.##          ##.#     ",
            "     #.## ###--### ##.#     ",
            "######.## #HHHHHH# ##.######",
            "TTTTTT....#HHHHHH#....TTTTTT",
            "######.## #HHHHHH# ##.######",
            "     #.## ######## ##.#     ",
            "     #.##    *     ##.#     ",
            "     #.## ######## ##.#     ",
            "######.## ######## ##.######",
            "#............##............#",
            "#.####.#####.##.#####.####.#",
            "#.####.#####.##.#####.####.#",
            "#o..##.......S .......##..o#",
            "###.##.##.########.##.##.###",
            "###.##.##.########.##.##.###",
            "#......##....##....##......#",
            "#.##########.##.##########.#",
            "#..........................#",
            "############################"
        };

        /// <summary>
        /// The tile point
        /// </summary>
        private static readonly TilePoint[] OpenCoreWalls =
        {
            new TilePoint(4, 2), new TilePoint(4, 3), new TilePoint(4, 4),
            new TilePoint(23, 2), new TilePoint(23, 3), new TilePoint(23, 4)
        };

        /// <summary>
        /// The tile point
        /// </summary>
        private static readonly TilePoint[] TwinLanesExtraWalls =
        {
            new TilePoint(10, 6), new TilePoint(10, 7),
            new TilePoint(17, 6), new TilePoint(17, 7)
        };

        /// <summary>
        /// Gets the value of the variants
        /// </summary>
        public static IReadOnlyList<MazeVariant> Variants { get; } = new[] { MazeVariant.Classic, MazeVariant.OpenCore, MazeVariant.TwinLanes };

        /// <summary>Returns the layout rows for a variant. Variants only open walls, so original pellet cells stay connected.</summary>
        public static string[] LayoutRows(MazeVariant variant)
        {
            string[] rows = (string[])ClassicRows.Clone();
            if (variant == MazeVariant.Classic) return rows;
            OpenWalls(rows, OpenCoreWalls);
            if (variant == MazeVariant.TwinLanes) OpenWalls(rows, TwinLanesExtraWalls);
            return rows;
        }

        /// <summary>
        /// Opens the walls using the specified rows
        /// </summary>
        /// <param name="rows">The rows</param>
        /// <param name="points">The points</param>
        private static void OpenWalls(string[] rows, TilePoint[] points)
        {
            for (int i = 0; i < points.Length; i++)
            {
                int x = points[i].X, y = points[i].Y;
                if (y <= 0 || y >= Height - 1 || x <= 0 || x >= Width - 1) continue; // never touch the outer border
                if (y >= 9 && y <= 19 && x >= 9 && x <= 18) continue; // never touch the ghost-house region
                char[] row = rows[y].ToCharArray();
                if (row[x] == '#') row[x] = ' ';
                rows[y] = new string(row);
            }
        }
    }
}
