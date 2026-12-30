// --------------------------------------------------------------------------
//  File:CollisionSystem.cs
//  Alis: PAC-MAN THE MAZE MASTER - circle overlap collision using periodic tunnel distance
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.PacMan
{
    /// <summary>Logical actor collision independent from rendering.</summary>
    public static class CollisionSystem
    {
        /// <summary>
        /// The collision distance
        /// </summary>
        public const float CollisionDistance = 0.62f; // Pac-Man and ghost circle radii 0.31 tiles each

        /// <summary>
        /// Overlapses the pac x
        /// </summary>
        /// <param name="pacX">The pac</param>
        /// <param name="pacY">The pac</param>
        /// <param name="ghostX">The ghost</param>
        /// <param name="ghostY">The ghost</param>
        /// <param name="mazeWidth">The maze width</param>
        /// <param name="distance">The distance</param>
        /// <returns>The bool</returns>
        public static bool Overlaps(float pacX, float pacY, float ghostX, float ghostY, int mazeWidth, float distance = CollisionDistance)
        {
            return MazeMath.PeriodicDistanceSquared(pacX, pacY, ghostX, ghostY, mazeWidth) <= distance * distance;
        }

        /// <summary>
        /// Overlapses the pac
        /// </summary>
        /// <param name="pac">The pac</param>
        /// <param name="ghost">The ghost</param>
        /// <param name="mazeWidth">The maze width</param>
        /// <param name="distance">The distance</param>
        /// <returns>The bool</returns>
        public static bool Overlaps(PacManActor pac, Ghost ghost, int mazeWidth, float distance = CollisionDistance)
        {
            if (pac == null || ghost == null) return false;
            return Overlaps(pac.X, pac.Y, ghost.X, ghost.Y, mazeWidth, distance);
        }

        /// <summary>
        /// Pacs the at tile using the specified pac
        /// </summary>
        /// <param name="pac">The pac</param>
        /// <param name="tileX">The tile</param>
        /// <param name="tileY">The tile</param>
        /// <param name="radius">The radius</param>
        /// <returns>The bool</returns>
        public static bool PacAtTile(PacManActor pac, int tileX, int tileY, float radius = 0.55f)
        {
            if (pac == null) return false;
            float dx = pac.X - tileX, dy = pac.Y - tileY;
            return dx * dx + dy * dy <= radius * radius;
        }
    }
}
