// --------------------------------------------------------------------------
//  File:MazeNavigation.cs
//  Alis: PAC-MAN THE MAZE MASTER - BFS navigation for eyes and ghost-house exits
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.PacMan
{
    /// <summary>Breadth-first shortest-path helper across the tile grid, including tunnel wrapping.</summary>
    public static class MazeNavigation
    {
        /// <summary>Returns the first direction of a shortest ghost-walkable path, or None if unreachable/same tile.</summary>
        public static Direction NextDirectionBfs(MazeGrid maze, int fromX, int fromY, int toX, int toY, bool allowHouse)
        {
            int startX = MazeGrid.WrapX(fromX);
            int targetX = MazeGrid.WrapX(toX);
            if (startX == targetX && fromY == toY) return Direction.None;
            if (fromY < 0 || fromY >= MazeGrid.Height || toY < 0 || toY >= MazeGrid.Height) return Direction.None;
            if (!maze.IsGhostWalkable(toX, toY, allowHouse)) return Direction.None;

            int[] firstDir = new int[MazeGrid.CellCount];
            bool[] visited = new bool[MazeGrid.CellCount];
            for (int i = 0; i < firstDir.Length; i++) firstDir[i] = -1;
            Queue<int> queue = new Queue<int>();
            int start = fromY * MazeGrid.Width + startX;
            visited[start] = true;
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                int cx = current % MazeGrid.Width, cy = current / MazeGrid.Width;
                for (int d = 0; d < 4; d++)
                {
                    Direction dir = DirectionUtil.TieOrder[d];
                    if (!maze.CanMoveGhost(cx, cy, dir, allowHouse)) continue;
                    int nx = MazeGrid.WrapX(cx + DirectionUtil.DXOf(dir));
                    int ny = cy + DirectionUtil.DYOf(dir);
                    int next = ny * MazeGrid.Width + nx;
                    if (visited[next]) continue;
                    visited[next] = true;
                    firstDir[next] = current == start ? (int)dir : firstDir[current];
                    if (nx == targetX && ny == toY) return (Direction)firstDir[next];
                    queue.Enqueue(next);
                }
            }
            return Direction.None;
        }
    }
}
