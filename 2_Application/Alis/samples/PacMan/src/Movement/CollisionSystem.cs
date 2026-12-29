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
        public const float CollisionDistance = 0.62f; // Pac-Man and ghost circle radii 0.31 tiles each

        public static bool Overlaps(float pacX, float pacY, float ghostX, float ghostY, int mazeWidth, float distance = CollisionDistance)
        {
            return MazeMath.PeriodicDistanceSquared(pacX, pacY, ghostX, ghostY, mazeWidth) <= distance * distance;
        }

        public static bool Overlaps(PacManActor pac, Ghost ghost, int mazeWidth, float distance = CollisionDistance)
        {
            if (pac == null || ghost == null) return false;
            return Overlaps(pac.X, pac.Y, ghost.X, ghost.Y, mazeWidth, distance);
        }

        public static bool PacAtTile(PacManActor pac, int tileX, int tileY, float radius = 0.55f)
        {
            if (pac == null) return false;
            float dx = pac.X - tileX, dy = pac.Y - tileY;
            return dx * dx + dy * dy <= radius * radius;
        }
    }
}
