// --------------------------------------------------------------------------
//  File:RackSystem.cs
//  Alis: POOL LEGENDS - deterministic racking, respotting, re-rack and legal ball placement helpers
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.PoolLegends
{
    /// <summary>
    /// The rack system class
    /// </summary>
    public static class RackSystem
    {
        /// <summary>
        /// The split mix class
        /// </summary>
        private sealed class SplitMix
        {
            /// <summary>
            /// The state
            /// </summary>
            private ulong _state;
            /// <summary>
            /// Initializes a new instance of the <see cref="SplitMix"/> class
            /// </summary>
            /// <param name="seed">The seed</param>
            public SplitMix(int seed) { _state = (ulong)(uint)seed + 0x9E3779B97F4A7C15UL; }
            /// <summary>
            /// Nexts this instance
            /// </summary>
            /// <returns>The ulong</returns>
            public ulong Next()
            {
                _state += 0x9E3779B97F4A7C15UL;
                ulong z = _state;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
            /// <summary>
            /// Nexts the double
            /// </summary>
            /// <returns>The double</returns>
            public double NextDouble() => (Next() >> 11) * (1.0 / 9007199254740992.0);
            /// <summary>
            /// Ranges the min inclusive
            /// </summary>
            /// <param name="minInclusive">The min inclusive</param>
            /// <param name="maxExclusive">The max exclusive</param>
            /// <returns>The int</returns>
            public int Range(int minInclusive, int maxExclusive) => maxExclusive <= minInclusive ? minInclusive : minInclusive + (int)(Next() % (ulong)(maxExclusive - minInclusive));
        }

        /// <summary>
        /// Maxes the object ball using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The int</returns>
        public static int MaxObjectBall(RulesMode mode)
        {
            if (mode == RulesMode.NineBall || mode == RulesMode.QuickNine) return 9;
            if (mode == RulesMode.TenBall) return 10;
            return 15;
        }

        /// <summary>
        /// Actives the ball ids using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The ids</returns>
        public static int[] ActiveBallIds(RulesMode mode)
        {
            int max = MaxObjectBall(mode);
            int[] ids = new int[max + 1];
            for (int i = 0; i <= max; i++) ids[i] = i;
            return ids;
        }

        /// <summary>
        /// Cues the start using the specified table
        /// </summary>
        /// <param name="table">The table</param>
        /// <returns>The float float</returns>
        public static (float x, float y) CueStart(PoolTable table) => (table.HeadSpotX, table.CenterY);

        /// <summary>
        /// Triangles the positions using the specified table
        /// </summary>
        /// <param name="table">The table</param>
        /// <param name="rows">The rows</param>
        /// <returns>The list</returns>
        public static List<(float x, float y)> TrianglePositions(PoolTable table, int rows)
        {
            List<(float x, float y)> list = new List<(float x, float y)>();
            float r = table.BallRadius;
            float dx = (float)(Math.Sqrt(3.0) * r) + 0.0012f;
            float dy = 2f * r + 0.0012f;
            float apexX = table.FootSpotX, apexY = table.CenterY;
            for (int row = 0; row < rows; row++)
                for (int j = 0; j <= row; j++)
                    list.Add((apexX + row * dx, apexY + (j - row * 0.5f) * dy));
            return list;
        }

        /// <summary>
        /// Diamonds the 9 positions using the specified table
        /// </summary>
        /// <param name="table">The table</param>
        /// <returns>A list of float x and float y</returns>
        public static List<(float x, float y)> Diamond9Positions(PoolTable table)
        {
            float r = table.BallRadius;
            float dx = (float)(Math.Sqrt(3.0) * r) + 0.0010f;
            float dy = r + 0.0005f;
            float x0 = table.FootSpotX, y0 = table.CenterY;
            return new List<(float x, float y)>
            {
                (x0, y0),
                (x0 + dx, y0 - dy), (x0 + dx, y0 + dy),
                (x0 + 2f * dx, y0 - 2f * dy), (x0 + 2f * dx, y0), (x0 + 2f * dx, y0 + 2f * dy),
                (x0 + 3f * dx, y0 - dy), (x0 + 3f * dx, y0 + dy),
                (x0 + 4f * dx, y0)
            };
        }

        /// <summary>
        /// Racks the mode using the specified phys
        /// </summary>
        /// <param name="phys">The phys</param>
        /// <param name="mode">The mode</param>
        /// <param name="seed">The seed</param>
        public static void RackMode(PoolPhysics phys, RulesMode mode, int seed = 20260501)
        {
            phys.ClearAll();
            PoolTable t = phys.Table;
            (float cx, float cy) = CueStart(t);
            phys.ActivateBall(0, cx, cy);
            SplitMix rng = new SplitMix(seed);
            int[] ids = Enumerable.Range(1, MaxObjectBall(mode)).ToArray();
            if (mode == RulesMode.NineBall || mode == RulesMode.QuickNine)
            {
                List<(float x, float y)> pos = Diamond9Positions(t);
                int[] order = new int[9];
                order[0] = 1; order[4] = 9;
                int[] rest = Shuffle(ids.Where(i => i != 1 && i != 9).ToArray(), rng);
                int k = 0;
                for (int i = 0; i < 9; i++) { if (i == 0 || i == 4) continue; order[i] = rest[k++]; }
                for (int i = 0; i < 9; i++) phys.ActivateBall(order[i], pos[i].x, pos[i].y);
                return;
            }
            if (mode == RulesMode.TenBall)
            {
                List<(float x, float y)> pos = TrianglePositions(t, 4);
                int[] order = new int[10];
                order[0] = 1; order[4] = 10;
                int[] rest = Shuffle(ids.Where(i => i != 1 && i != 10).ToArray(), rng);
                int k = 0;
                for (int i = 0; i < 10; i++) { if (i == 0 || i == 4) continue; order[i] = rest[k++]; }
                for (int i = 0; i < 10; i++) phys.ActivateBall(order[i], pos[i].x, pos[i].y);
                return;
            }
            List<(float x, float y)> tri = TrianglePositions(t, 5);
            int[] fullOrder = new int[15];
            if (mode == RulesMode.EightBall || mode == RulesMode.SimplifiedEightBall)
            {
                int[] solids = Shuffle(Enumerable.Range(1, 7).ToArray(), rng);
                int[] stripes = Shuffle(Enumerable.Range(9, 7).ToArray(), rng);
                fullOrder[4] = 8;
                bool solidFirstCorner = rng.NextDouble() < 0.5;
                int si = 0, ti = 0;
                if (solidFirstCorner) { fullOrder[10] = solids[si++]; fullOrder[14] = stripes[ti++]; }
                else { fullOrder[10] = stripes[ti++]; fullOrder[14] = solids[si++]; }
                List<int> remaining = new List<int>();
                while (si < solids.Length) remaining.Add(solids[si++]);
                while (ti < stripes.Length) remaining.Add(stripes[ti++]);
                // Interleave remaining groups for a balanced deterministic rack.
                remaining = Shuffle(remaining.ToArray(), rng).ToList();
                int r = 0;
                for (int i = 0; i < 15; i++)
                {
                    if (i == 4 || i == 10 || i == 14) continue;
                    fullOrder[i] = remaining[r++];
                }
            }
            else
            {
                fullOrder = Shuffle(ids, rng);
            }
            for (int i = 0; i < 15; i++) phys.ActivateBall(fullOrder[i], tri[i].x, tri[i].y);
        }

        /// <summary>
        /// Res the rack 14 using the specified phys
        /// </summary>
        /// <param name="phys">The phys</param>
        /// <param name="seed">The seed</param>
        public static void ReRack14(PoolPhysics phys, int seed = 99)
        {
            PoolTable t = phys.Table;
            PoolBall cue = phys.CueBall;
            List<PoolBall> remainingOnTable = phys.Balls.Where(b => b.Id != 0 && b.Active).ToList();
            if (remainingOnTable.Count == 0)
            {
                // Nothing remains: full rack of all object balls while preserving cue ball.
                List<(float x, float y)> all = TrianglePositions(t, 5);
                int[] sh = Shuffle(Enumerable.Range(1, 15).ToArray(), new SplitMix(seed));
                for (int i = 0; i < 15; i++) phys.ActivateBall(sh[i], all[i].x, all[i].y);
                return;
            }
            PoolBall keep = remainingOnTable[0];
            List<(float x, float y)> slots = TrianglePositions(t, 5);
            List<(float x, float y)> rackSlots = slots.Skip(1).ToList(); // apex spot remains empty
            // If the remaining ball sits inside the rack area, move it to a clear head-side position.
            bool keepBlocking = rackSlots.Any(s => Dist(keep.X, keep.Y, s.x, s.y) < keep.Radius * 2f + 0.002f);
            if (keepBlocking)
            {
                (float px, float py) = FindFreeSpot(t, phys, t.Width * 0.25f, t.Height * 0.33f, keep.Radius, keep.Id);
                keep.X = px; keep.Y = py;
            }
            List<int> rackIds = Enumerable.Range(1, 15).Where(id => id != keep.Id).ToList();
            int[] sh2 = Shuffle(rackIds.ToArray(), new SplitMix(seed));
            for (int i = 0; i < 14 && i < sh2.Length && i < rackSlots.Count; i++) phys.ActivateBall(sh2[i], rackSlots[i].x, rackSlots[i].y);
            // Ensure cue stays on table if present.
            if (cue != null && !cue.Active && !cue.Pocketed) phys.ActivateBall(0, t.HeadSpotX, t.CenterY);
        }

        /// <summary>
        /// Dists the ax
        /// </summary>
        /// <param name="ax">The ax</param>
        /// <param name="ay">The ay</param>
        /// <param name="bx">The bx</param>
        /// <param name="by">The by</param>
        /// <returns>The float</returns>
        private static float Dist(float ax, float ay, float bx, float by) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));

        /// <summary>
        /// Shuffles the source
        /// </summary>
        /// <param name="source">The source</param>
        /// <param name="rng">The rng</param>
        /// <returns>The </returns>
        private static int[] Shuffle(int[] source, SplitMix rng = null)
        {
            int[] a = source.ToArray();
            if (rng == null) rng = new SplitMix(1337);
            for (int i = a.Length - 1; i > 0; i--)
            {
                int j = rng.Range(0, i + 1);
                int tmp = a[i]; a[i] = a[j]; a[j] = tmp;
            }
            return a;
        }

        /// <summary>
        /// Ises the inside table using the specified t
        /// </summary>
        /// <param name="t">The </param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="radius">The radius</param>
        /// <returns>The bool</returns>
        public static bool IsInsideTable(PoolTable t, float x, float y, float radius = -1f)
        {
            if (radius <= 0f) radius = t.BallRadius;
            return x >= radius + 0.0005f && x <= t.Width - radius - 0.0005f && y >= radius + 0.0005f && y <= t.Height - radius - 0.0005f;
        }

        /// <summary>
        /// Ises the position free using the specified phys
        /// </summary>
        /// <param name="phys">The phys</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="radius">The radius</param>
        /// <param name="ignoreBallId">The ignore ball id</param>
        /// <param name="avoidPockets">The avoid pockets</param>
        /// <returns>The bool</returns>
        public static bool IsPositionFree(PoolPhysics phys, float x, float y, float radius = -1f, int ignoreBallId = -1, bool avoidPockets = true)
        {
            PoolTable t = phys.Table;
            if (radius <= 0f) radius = t.BallRadius;
            if (!IsInsideTable(t, x, y, radius)) return false;
            if (avoidPockets)
            {
                for (int i = 0; i < t.Pockets.Length; i++)
                {
                    PocketDef p = t.Pockets[i];
                    if (Dist(x, y, p.X, p.Y) < p.CaptureRadius + radius * 1.2f) return false;
                }
            }
            for (int i = 0; i < phys.Balls.Count; i++)
            {
                PoolBall b = phys.Balls[i];
                if (!b.Active || b.Id == ignoreBallId) continue;
                if (Dist(x, y, b.X, b.Y) < radius + b.Radius + 0.0015f) return false;
            }
            return true;
        }

        /// <summary>
        /// Finds the free spot using the specified t
        /// </summary>
        /// <param name="t">The </param>
        /// <param name="phys">The phys</param>
        /// <param name="preferredX">The preferred</param>
        /// <param name="preferredY">The preferred</param>
        /// <param name="radius">The radius</param>
        /// <param name="ignoreBallId">The ignore ball id</param>
        /// <param name="avoidPockets">The avoid pockets</param>
        /// <returns>The float float</returns>
        public static (float x, float y) FindFreeSpot(PoolTable t, PoolPhysics phys, float preferredX, float preferredY, float radius = -1f, int ignoreBallId = -1, bool avoidPockets = true)
        {
            if (radius <= 0f) radius = t.BallRadius;
            List<(float x, float y)> candidates = new List<(float x, float y)>
            {
                (preferredX, preferredY), (t.FootSpotX, t.CenterY), (t.HeadSpotX, t.CenterY), (t.Width * 0.5f, t.CenterY)
            };
            float tx = t.FootSpotX, ty = t.CenterY;
            for (int i = 1; i <= 30; i++)
            {
                float off = i * (radius * 2.4f);
                candidates.Add((tx + off, ty)); candidates.Add((tx - off, ty));
                if (i % 2 == 0) { candidates.Add((tx, ty + off * 0.55f)); candidates.Add((tx, ty - off * 0.55f)); }
            }
            for (int i = 0; i < candidates.Count; i++)
                if (IsPositionFree(phys, candidates[i].x, candidates[i].y, radius, ignoreBallId, avoidPockets)) return candidates[i];
            // Last resort: scan a grid.
            for (int gy = 2; gy < 24; gy++)
                for (int gx = 2; gx < 48; gx++)
                {
                    float gxp = t.Width * gx / 48f, gyp = t.Height * gy / 24f;
                    if (IsPositionFree(phys, gxp, gyp, radius, ignoreBallId, avoidPockets)) return (gxp, gyp);
                }
            return (t.CenterY, t.CenterY);
        }

        /// <summary>
        /// Respots the ball using the specified phys
        /// </summary>
        /// <param name="phys">The phys</param>
        /// <param name="ballId">The ball id</param>
        /// <returns>The float float</returns>
        public static (float x, float y) RespotBall(PoolPhysics phys, int ballId)
        {
            PoolTable t = phys.Table;
            (float x, float y) = FindFreeSpot(t, phys, t.FootSpotX, t.CenterY, t.BallRadius, -1, true);
            phys.ActivateBall(ballId, x, y);
            return (x, y);
        }

        /// <summary>
        /// Cans the place cue using the specified phys
        /// </summary>
        /// <param name="phys">The phys</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="behindHeadString">The behind head string</param>
        /// <returns>The bool</returns>
        public static bool CanPlaceCue( PoolPhysics phys, float x, float y, bool behindHeadString = false)
        {
            PoolTable t = phys.Table;
            if (!IsPositionFree(phys, x, y, t.BallRadius, 0, true)) return false;
            if (behindHeadString && x > t.HeadSpotX + 0.0005f) return false;
            return true;
        }

        /// <summary>
        /// Places the cue ball using the specified phys
        /// </summary>
        /// <param name="phys">The phys</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="behindHeadString">The behind head string</param>
        /// <returns>The bool</returns>
        public static bool PlaceCueBall(PoolPhysics phys, float x, float y, bool behindHeadString = false)
        {
            if (!CanPlaceCue(phys, x, y, behindHeadString)) return false;
            phys.ActivateBall(0, x, y);
            phys.Events.Add(new PoolEvent { Type = PoolEventType.BallPlace, Text = "Cue ball placed", X = x, Y = y });
            return true;
        }

        /// <summary>
        /// Finds the cue ball spot using the specified phys
        /// </summary>
        /// <param name="phys">The phys</param>
        /// <param name="behindHeadString">The behind head string</param>
        /// <returns>The float float</returns>
        public static (float x, float y) FindCueBallSpot(PoolPhysics phys, bool behindHeadString = false)
        {
            PoolTable t = phys.Table;
            float maxX = behindHeadString ? t.HeadSpotX : t.Width - t.BallRadius * 2f;
            List<(float x, float y)> candidates = new List<(float x, float y)>
            {
                (t.HeadSpotX, t.CenterY), (t.HeadSpotX, t.CenterY + 0.16f), (t.HeadSpotX, t.CenterY - 0.16f),
                (t.HeadSpotX * 0.6f, t.CenterY), (t.HeadSpotX * 0.6f, t.CenterY + 0.2f), (t.HeadSpotX * 0.6f, t.CenterY - 0.2f),
                (t.Width * 0.5f, t.CenterY), (t.Width * 0.5f, t.CenterY + 0.2f), (t.Width * 0.5f, t.CenterY - 0.2f)
            };
            for (int i = 0; i < candidates.Count; i++)
                if (candidates[i].x <= maxX + 0.0001f && IsPositionFree(phys, candidates[i].x, candidates[i].y, t.BallRadius, 0, true)) return candidates[i];
            for (int gx = 1; gx < 30; gx++)
                for (int gy = 1; gy < 14; gy++)
                {
                    float x = Math.Min(maxX, t.Width * gx / 30f), y = t.Height * gy / 14f;
                    if (IsPositionFree(phys, x, y, t.BallRadius, 0, true)) return (x, y);
                }
            return (t.HeadSpotX, t.CenterY);
        }
    }
}
