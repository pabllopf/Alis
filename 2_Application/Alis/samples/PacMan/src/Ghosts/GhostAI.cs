// --------------------------------------------------------------------------
//  File:GhostAI.cs
//  Alis: PAC-MAN THE MAZE MASTER - classic personality targets and deterministic intersection decisions
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.PacMan
{
    /// <summary>Pure ghost target and direction logic separated from movement and rendering.</summary>
    public static class GhostAI
    {
        /// <summary>
        /// The default clyde distance
        /// </summary>
        public const float DefaultClydeDistance = 8f;

        /// <summary>
        /// Scatters the target using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <returns>The tile point</returns>
        public static TilePoint ScatterTarget(GhostId id, int width, int height)
        {
            switch (id)
            {
                case GhostId.Blinky: return new TilePoint(width - 3, -3);
                case GhostId.Pinky: return new TilePoint(2, -3);
                case GhostId.Inky: return new TilePoint(width - 1, height);
                default: return new TilePoint(0, height);
            }
        }

        /// <summary>
        ///     Chase targets: Blinky targets Pac-Man directly, Pinky four tiles ahead with the arcade Up overflow,
        ///     Inky doubles the vector from Blinky through the tile two ahead of Pac-Man, and Clyde switches to his
        ///     scatter corner when within clydeDistance tiles of Pac-Man.
        /// </summary>
        public static TilePoint ChaseTarget(GhostId id, int pacX, int pacY, Direction pacDir, int blinkyX, int blinkyY,
            int selfX, int selfY, int width, int height, float clydeDistance = DefaultClydeDistance)
        {
            switch (id)
            {
                case GhostId.Blinky:
                    return new TilePoint(pacX, pacY);
                case GhostId.Pinky:
                    return AheadOfPac(pacX, pacY, pacDir, 4);
                case GhostId.Inky:
                {
                    TilePoint pivot = AheadOfPac(pacX, pacY, pacDir, 2);
                    return new TilePoint(pivot.X * 2 - blinkyX, pivot.Y * 2 - blinkyY);
                }
                default:
                {
                    double dx = selfX - pacX, dy = selfY - pacY;
                    if (dx * dx + dy * dy > clydeDistance * clydeDistance) return new TilePoint(pacX, pacY);
                    return ScatterTarget(GhostId.Clyde, width, height);
                }
            }
        }

        /// <summary>
        /// Aheads the of pac using the specified pac x
        /// </summary>
        /// <param name="pacX">The pac</param>
        /// <param name="pacY">The pac</param>
        /// <param name="pacDir">The pac dir</param>
        /// <param name="tiles">The tiles</param>
        /// <returns>The tile point</returns>
        public static TilePoint AheadOfPac(int pacX, int pacY, Direction pacDir, int tiles)
        {
            if (pacDir == Direction.Up)
                return new TilePoint(pacX - tiles, pacY - tiles); // classic arcade overflow when facing up
            return new TilePoint(pacX + DirectionUtil.DXOf(pacDir) * tiles, pacY + DirectionUtil.DYOf(pacDir) * tiles);
        }

        /// <summary>
        /// Targets the ghost
        /// </summary>
        /// <param name="ghost">The ghost</param>
        /// <param name="pac">The pac</param>
        /// <param name="blinky">The blinky</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="clydeDistance">The clyde distance</param>
        /// <returns>The tile point</returns>
        public static TilePoint Target(Ghost ghost, PacManActor pac, Ghost blinky, int width, int height, float clydeDistance = DefaultClydeDistance)
        {
            if (ghost.State == GhostState.Scatter) return ScatterTarget(ghost.Id, width, height);
            return ChaseTarget(ghost.Id, pac.TileX, pac.TileY, pac.CurrentDir, blinky.TileX, blinky.TileY,
                ghost.TileX, ghost.TileY, width, height, clydeDistance);
        }

        /// <summary>Chooses an intersection direction. BFS is used for Exiting/Eaten; classic squared distance elsewhere.</summary>
        public static Direction ChooseDirection(MazeGrid maze, int tileX, int tileY, Direction currentDir, GhostState state,
            TilePoint target, int pacX, int pacY)
        {
            bool allowHouse = state == GhostState.Exiting || state == GhostState.Eaten;
            if (state == GhostState.Exiting) return MazeNavigation.NextDirectionBfs(maze, tileX, tileY, maze.GhostExit.X, maze.GhostExit.Y, true);
            if (state == GhostState.Eaten) return MazeNavigation.NextDirectionBfs(maze, tileX, tileY, maze.GhostHome.X, maze.GhostHome.Y, true);

            Direction reverse = DirectionUtil.Opposite(currentDir);
            Direction[] candidates = new Direction[4];
            int count = 0;
            for (int i = 0; i < 4; i++)
            {
                Direction dir = DirectionUtil.TieOrder[i];
                if (!maze.CanMoveGhost(tileX, tileY, dir, allowHouse)) continue;
                if (currentDir != Direction.None && dir == reverse) continue;
                candidates[count++] = dir;
            }
            if (count == 0 && currentDir != Direction.None && maze.CanMoveGhost(tileX, tileY, reverse, allowHouse))
            {
                candidates[count++] = reverse; // dead end: reversing is the only legal move
            }
            if (count == 0) return Direction.None;
            if (state == GhostState.Frightened)
            {
                Direction bestFlee = candidates[0];
                float bestDistance = -1f;
                for (int i = 0; i < count; i++)
                {
                    Direction dir = candidates[i];
                    int nx = MazeGrid.WrapX(tileX + DirectionUtil.DXOf(dir));
                    int ny = tileY + DirectionUtil.DYOf(dir);
                    float d = PeriodicDistanceSq(nx, ny, pacX, pacY, MazeGrid.Width);
                    if (d > bestDistance) { bestDistance = d; bestFlee = dir; }
                }
                return bestFlee;
            }
            Direction best = candidates[0];
            long bestDist = long.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Direction dir = candidates[i];
                int nx = MazeGrid.WrapX(tileX + DirectionUtil.DXOf(dir));
                int ny = tileY + DirectionUtil.DYOf(dir);
                long dx = nx - target.X, dy = ny - target.Y;
                long d = dx * dx + dy * dy;
                if (d < bestDist) { bestDist = d; best = dir; }
            }
            return best;
        }

        /// <summary>
        /// Periodics the distance sq using the specified x 1
        /// </summary>
        /// <param name="x1">The </param>
        /// <param name="y1">The </param>
        /// <param name="x2">The </param>
        /// <param name="y2">The </param>
        /// <param name="width">The width</param>
        /// <returns>The float</returns>
        private static float PeriodicDistanceSq(int x1, int y1, int x2, int y2, int width)
        {
            float dx = Math.Abs(x1 - x2);
            dx = Math.Min(dx, width - dx);
            float dy = y1 - y2;
            return dx * dx + dy * dy;
        }
    }
}
