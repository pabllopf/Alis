// --------------------------------------------------------------------------
//  File:MazeMath.cs
//  Alis: PAC-MAN THE MAZE MASTER - center-aligned corridor movement helpers
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.PacMan
{
    /// <summary>Tile-center continuous coordinate helpers shared by Pac-Man and ghosts.</summary>
    public static class MazeMath
    {
        public const float CenterEpsilon = 0.0005f;

        public static float DistanceToNextCenter(float x, float y, Direction dir)
        {
            switch (dir)
            {
                case Direction.Right:
                {
                    float target = IsInteger(x) ? x + 1f : (float)Math.Ceiling(x);
                    return Math.Max(0.0001f, target - x);
                }
                case Direction.Left:
                {
                    float target = IsInteger(x) ? x - 1f : (float)Math.Floor(x);
                    return Math.Max(0.0001f, x - target);
                }
                case Direction.Down:
                {
                    float target = IsInteger(y) ? y + 1f : (float)Math.Ceiling(y);
                    return Math.Max(0.0001f, target - y);
                }
                case Direction.Up:
                {
                    float target = IsInteger(y) ? y - 1f : (float)Math.Floor(y);
                    return Math.Max(0.0001f, y - target);
                }
                default: return 0f;
            }
        }

        public static bool IsInteger(float value) => Math.Abs(value - (float)Math.Round(value)) < CenterEpsilon;

        public static bool AtCenter(float x, float y) => IsInteger(x) && IsInteger(y);

        public static float NormalizeX(float x)
        {
            while (x < -0.5f) x += MazeGrid.Width;
            while (x > MazeGrid.Width - 0.5f) x -= MazeGrid.Width;
            if (x >= -0.5f && x < 0f && IsInteger(x + 0.5f)) return x;
            return x;
        }

        public static int TileX(float x) => MazeGrid.WrapX((int)Math.Round(x));
        public static int TileY(float y, int height)
        {
            int yTile = (int)Math.Round(y);
            return Math.Max(0, Math.Min(height - 1, yTile));
        }

        /// <summary>Shortest horizontal distance between two actors, accounting for tunnel wrapping.</summary>
        public static float PeriodicDistance(float x1, float y1, float x2, float y2, int width)
        {
            float dx = Math.Abs(x1 - x2);
            dx = Math.Min(dx, width - dx);
            float dy = y1 - y2;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        public static float PeriodicDistanceSquared(float x1, float y1, float x2, float y2, int width)
        {
            float dx = Math.Abs(x1 - x2);
            dx = Math.Min(dx, width - dx);
            float dy = y1 - y2;
            return dx * dx + dy * dy;
        }
    }
}
