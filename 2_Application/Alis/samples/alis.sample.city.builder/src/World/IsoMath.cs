// --------------------------------------------------------------------------
//  File: IsoMath.cs
//  Alis: METROPOLIS - CITY ARCHITECT - isometric coordinate transforms and grid math
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Bidirectional conversions between grid cells, isometric world pixels and screen coordinates.</summary>
    public static class IsoMath
    {
        /// <summary>Converts grid cell coordinates to isometric world coordinates (cell centre).</summary>
        public static Vector2F GridToWorld(int gx, int gy)
        {
            return new Vector2F((gx - gy) * (CityConfig.TileWidth * 0.5f),
                (gx + gy) * (CityConfig.TileHeight * 0.5f));
        }

        /// <summary>Converts fractional grid coordinates to isometric world coordinates.</summary>
        public static Vector2F GridToWorld(float gx, float gy)
        {
            return new Vector2F((gx - gy) * (CityConfig.TileWidth * 0.5f),
                (gx + gy) * (CityConfig.TileHeight * 0.5f));
        }

        /// <summary>Converts world coordinates to fractional grid coordinates.</summary>
        public static Vector2F WorldToGridFractional(Vector2F world)
        {
            float gx = world.X / CityConfig.TileWidth + world.Y / CityConfig.TileHeight;
            float gy = world.Y / CityConfig.TileHeight - world.X / CityConfig.TileWidth;
            return new Vector2F(gx, gy);
        }

        /// <summary>Converts world coordinates to the nearest grid cell coordinate.</summary>
        public static GridPos WorldToGrid(Vector2F world)
        {
            Vector2F f = WorldToGridFractional(world);
            int gx = (int) Math.Floor(f.X + 0.5f);
            int gy = (int) Math.Floor(f.Y + 0.5f);
            return new GridPos(gx, gy);
        }

        /// <summary>Converts fractional grid coordinates directly to screen coordinates.</summary>
        public static Vector2F GridToScreen(float gx, float gy, CityCamera camera)
        {
            return camera.WorldToScreen(GridToWorld(gx, gy));
        }

        /// <summary>Converts screen coordinates to the nearest grid cell.</summary>
        public static GridPos ScreenToGrid(Vector2F screen, CityCamera camera)
        {
            return WorldToGrid(camera.ScreenToWorld(screen));
        }

        /// <summary>Returns the four isometric diamond corners around a cell centre.</summary>
        public static void TileCorners(Vector2F center, out Vector2F top, out Vector2F right, out Vector2F bottom,
            out Vector2F left)
        {
            float halfW = CityConfig.TileWidth * 0.5f;
            float halfH = CityConfig.TileHeight * 0.5f;
            top = new Vector2F(center.X, center.Y - halfH);
            right = new Vector2F(center.X + halfW, center.Y);
            bottom = new Vector2F(center.X, center.Y + halfH);
            left = new Vector2F(center.X - halfW, center.Y);
        }

        /// <summary>Computes depth sorting key for a cell.</summary>
        public static int DepthKey(int gx, int gy)
        {
            return gx + gy;
        }

        /// <summary>Chebyshev grid distance between two cells.</summary>
        public static int Chebyshev(int x1, int y1, int x2, int y2)
        {
            return Math.Max(Math.Abs(x1 - x2), Math.Abs(y1 - y2));
        }

        /// <summary>Manhattan grid distance between two cells.</summary>
        public static int Manhattan(int x1, int y1, int x2, int y2)
        {
            return Math.Abs(x1 - x2) + Math.Abs(y1 - y2);
        }

        /// <summary>Euclidean distance between two cells.</summary>
        public static float Distance(int x1, int y1, int x2, int y2)
        {
            float dx = x1 - x2;
            float dy = y1 - y2;
            return (float) Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>Minimum Chebyshev distance between two cell rectangles.</summary>
        public static int FootprintGap(int ax, int ay, int aw, int ah, int bx, int by, int bw, int bh)
        {
            int dx = 0;
            if (bx >= ax + aw) dx = bx - (ax + aw - 1);
            else if (bx + bw - 1 < ax) dx = ax - (bx + bw - 1);
            int dy = 0;
            if (by >= ay + ah) dy = by - (ay + ah - 1);
            else if (by + bh - 1 < ay) dy = ay - (by + bh - 1);
            return Math.Max(dx, dy);
        }

        /// <summary>Returns whether a point lies within a rotated diamond tile centred at world.</summary>
        public static bool PointInTile(Vector2F world, Vector2F tileCenter)
        {
            float dx = Math.Abs(world.X - tileCenter.X);
            float dy = Math.Abs(world.Y - tileCenter.Y);
            return dx / (CityConfig.TileWidth * 0.5f) + dy / (CityConfig.TileHeight * 0.5f) <= 1f;
        }
    }
}
