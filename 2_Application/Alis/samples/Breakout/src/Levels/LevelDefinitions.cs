// --------------------------------------------------------------------------
//  File:LevelDefinitions.cs
//  Alis: BREAKOUT ULTIMATE ARCADE EDITION - 30 designed levels, formations and generator
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.Breakout
{
    /// <summary>
    /// The level definitions class
    /// </summary>
    public static class LevelDefinitions
    {
        /// <summary>
        /// The columns
        /// </summary>
        public const int Columns = 14;
        /// <summary>
        /// The block width
        /// </summary>
        public const float BlockWidth = 64f;
        /// <summary>
        /// The block height
        /// </summary>
        public const float BlockHeight = 26f;
        /// <summary>
        /// The grid start
        /// </summary>
        public const float GridStartX = 32f;
        /// <summary>
        /// The grid start
        /// </summary>
        public const float GridStartY = 58f;
        /// <summary>
        /// The row step
        /// </summary>
        public const float RowStep = 28f;

        /// <summary>
        /// The levels
        /// </summary>
        private static List<LevelDefinition> Levels;
        /// <summary>
        /// Gets the value of the all
        /// </summary>
        public static IReadOnlyList<LevelDefinition> All => Levels ?? (Levels = BuildAll());
        /// <summary>
        /// Gets the one based level
        /// </summary>
        /// <param name="oneBasedLevel">The one based level</param>
        /// <returns>The level definition</returns>
        public static LevelDefinition Get(int oneBasedLevel)
        {
            IReadOnlyList<LevelDefinition> all = All;
            int index = Math.Max(0, Math.Min(all.Count - 1, oneBasedLevel - 1));
            return all[index];
        }

        /// <summary>
        /// The formation names
        /// </summary>
        private static readonly string[] FormationNames =
        {
            "Rectangular Wall", "Pyramid", "Staircase", "Diamond", "Cross",
            "Spiral", "Zigzag", "Armored Wall", "Symmetrical", "Irregular"
        };

        /// <summary>
        /// The background styles
        /// </summary>
        private static readonly string[] BackgroundStyles = { "neon", "sunset", "ocean", "forest", "void" };

        /// <summary>
        /// The level names
        /// </summary>
        private static readonly string[] LevelNames =
        {
            "Neon Gate", "Crimson Curtain", "First Light", "Golden Pyramid", "Cobalt Steps", "Sunset Ascent",
            "Midnight Stairs", "Diamond Core", "Prism Vault", "Crystal Crown", "Chrome Cross", "Plasma Cross",
            "Voltage Cross", "Spiral Nebula", "Helix Rush", "Vortex Edge", "Zigzag Circuit", "Lightning Path",
            "Sawtooth Run", "Iron Bastion", "Titan Shield", "Fortress Zero", "Twin Wings", "Mirror Crown",
            "Symmetry Heart", "Fracture Field", "Chaos Bloom", "Static Maze", "Ultimate Grid", "Empire Core"
        };

        /// <summary>
        /// Hsls the h
        /// </summary>
        /// <param name="h">The </param>
        /// <param name="s">The </param>
        /// <param name="l">The </param>
        /// <returns>The color rgba</returns>
        private static ColorRgba Hsl(float h, float s, float l)
        {
            h = ((h % 360f) + 360f) % 360f / 360f;
            float r, g, b;
            if (Math.Abs(s) < 0.001f) r = g = b = l;
            else
            {
                float q = l < 0.5f ? l * (1f + s) : l + s - l * s;
                float p = 2f * l - q;
                r = Hue(p, q, h + 1f / 3f); g = Hue(p, q, h); b = Hue(p, q, h - 1f / 3f);
            }
            return new ColorRgba((int)(r * 255f), (int)(g * 255f), (int)(b * 255f));
        }

        /// <summary>
        /// Hues the p
        /// </summary>
        /// <param name="p">The </param>
        /// <param name="q">The </param>
        /// <param name="t">The </param>
        /// <returns>The </returns>
        private static float Hue(float p, float q, float t)
        {
            if (t < 0f) t += 1f;
            if (t > 1f) t -= 1f;
            if (t < 1f / 6f) return p + (q - p) * 6f * t;
            if (t < 1f / 2f) return q;
            if (t < 2f / 3f) return p + (q - p) * (2f / 3f - t) * 6f;
            return p;
        }

        /// <summary>
        /// Alloweds the powerups using the specified level index
        /// </summary>
        /// <param name="levelIndex">The level index</param>
        /// <returns>The list</returns>
        private static List<PowerUpType> AllowedPowerups(int levelIndex)
        {
            List<PowerUpType> list = new List<PowerUpType> { PowerUpType.Expand, PowerUpType.Bonus, PowerUpType.Multiball, PowerUpType.SlowBall };
            if (levelIndex >= 3) list.Add(PowerUpType.FastBall);
            if (levelIndex >= 5) list.Add(PowerUpType.ExtraLife);
            if (levelIndex >= 7) list.Add(PowerUpType.Laser);
            if (levelIndex >= 9) list.Add(PowerUpType.Fireball);
            if (levelIndex >= 12) list.Add(PowerUpType.Magnet);
            if (levelIndex >= 14) list.Add(PowerUpType.Shield);
            if (levelIndex >= 17) list.Add(PowerUpType.Shrink);
            return list;
        }

        /// <summary>
        /// Obs the type
        /// </summary>
        /// <param name="type">The type</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="label">The label</param>
        /// <param name="strength">The strength</param>
        /// <returns>The obstacle definition</returns>
        private static ObstacleDefinition Ob(ObstacleType type, float x, float y, float w, float h, string label = "", float strength = 1.35f)
        {
            return new ObstacleDefinition { Type = type, X = x, Y = y, Width = w, Height = h, Label = label, Strength = strength };
        }

        /// <summary>
        /// Obstacleses the for using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The list</returns>
        private static List<ObstacleDefinition> ObstaclesFor(int index)
        {
            List<ObstacleDefinition> list = new List<ObstacleDefinition>();
            switch (index)
            {
                case 3:
                    var mb = Ob(ObstacleType.MovingBarrier, 280f, 515f, 160f, 12f, "Moving Barrier");
                    mb.MoveAxisX = 1f; mb.MoveRange = 210f; mb.MoveSpeed = 75f; list.Add(mb);
                    break;
                case 5:
                    list.Add(Ob(ObstacleType.InternalWall, 473f, 425f, 14f, 110f, "Internal Wall"));
                    break;
                case 7:
                    var rot = Ob(ObstacleType.RotatingBarrier, 405f, 475f, 150f, 12f, "Rotating Arm");
                    rot.AngleSpeed = 1.25f; list.Add(rot);
                    break;
                case 9:
                    var slide = Ob(ObstacleType.SlidingBlock, 340f, 485f, 64f, 24f, "Sliding Block");
                    slide.MoveAxisX = 1f; slide.MoveRange = 190f; slide.MoveSpeed = 105f; list.Add(slide);
                    break;
                case 11:
                    list.Add(Ob(ObstacleType.BounceField, 350f, 475f, 220f, 80f, "Bounce Field", 1.35f));
                    break;
                case 13:
                    var p1 = Ob(ObstacleType.Portal, 130f, 480f, 46f, 46f, "Portal A"); p1.LinkedIndex = 1; list.Add(p1);
                    var p2 = Ob(ObstacleType.Portal, 784f, 480f, 46f, 46f, "Portal B"); p2.LinkedIndex = 0; list.Add(p2);
                    break;
                case 15:
                    var temp = Ob(ObstacleType.TemporaryBarrier, 360f, 495f, 220f, 12f, "Temporary Barrier");
                    temp.Period = 4f; temp.OnFraction = 0.55f; list.Add(temp);
                    break;
                case 17:
                    list.Add(Ob(ObstacleType.SpeedZone, 330f, 490f, 260f, 75f, "Speed Zone", 1.38f));
                    break;
                case 19:
                    var b2 = Ob(ObstacleType.MovingBarrier, 290f, 510f, 150f, 12f, "Moving Barrier");
                    b2.MoveAxisX = 1f; b2.MoveRange = 220f; b2.MoveSpeed = 95f; list.Add(b2);
                    list.Add(Ob(ObstacleType.InternalWall, 473f, 410f, 14f, 80f, "Internal Wall"));
                    break;
                case 21:
                    var r2 = Ob(ObstacleType.RotatingBarrier, 405f, 470f, 180f, 12f, "Rotating Arm");
                    r2.AngleSpeed = -1.45f; list.Add(r2);
                    list.Add(Ob(ObstacleType.TemporaryBarrier, 300f, 545f, 180f, 10f, "Pulse Barrier"));
                    break;
                case 23:
                    var s2 = Ob(ObstacleType.SlidingBlock, 300f, 470f, 56f, 24f, "Sliding Block");
                    s2.MoveAxisY = 1f; s2.MoveRange = 55f; s2.MoveSpeed = 80f; list.Add(s2);
                    list.Add(Ob(ObstacleType.BounceField, 600f, 480f, 180f, 66f, "Bounce Field", 1.3f));
                    break;
                case 25:
                    var a = Ob(ObstacleType.Portal, 174f, 472f, 44f, 44f, "Portal A"); a.LinkedIndex = 1; list.Add(a);
                    var bb = Ob(ObstacleType.Portal, 690f, 472f, 44f, 44f, "Portal B"); bb.LinkedIndex = 0; list.Add(bb);
                    list.Add(Ob(ObstacleType.SpeedZone, 360f, 535f, 200f, 55f, "Speed Zone", 1.3f));
                    break;
                case 27:
                    var mb2 = Ob(ObstacleType.MovingBarrier, 250f, 520f, 170f, 12f, "Moving Barrier");
                    mb2.MoveAxisX = 1f; mb2.MoveRange = 260f; mb2.MoveSpeed = 120f; list.Add(mb2);
                    list.Add(Ob(ObstacleType.BounceField, 600f, 475f, 170f, 70f, "Bounce Field", 1.32f));
                    break;
                case 29:
                    var r3 = Ob(ObstacleType.RotatingBarrier, 405f, 475f, 160f, 12f, "Rotating Arm");
                    r3.AngleSpeed = 1.5f; list.Add(r3);
                    var t2 = Ob(ObstacleType.TemporaryBarrier, 365f, 545f, 210f, 10f, "Pulse Barrier");
                    t2.Period = 3.4f; t2.OnFraction = 0.5f; list.Add(t2);
                    break;
            }
            if (index == 28)
            {
                list.Add(Ob(ObstacleType.SpeedZone, 350f, 535f, 230f, 55f, "Speed Zone", 1.28f));
            }
            return list;
        }

        /// <summary>
        /// Makes the index
        /// </summary>
        /// <param name="index">The index</param>
        /// <param name="formation">The formation</param>
        /// <param name="grid">The grid</param>
        /// <param name="difficulty">The difficulty</param>
        /// <param name="hint">The hint</param>
        /// <returns>The level</returns>
        private static LevelDefinition Make(int index, string formation, char[][] grid, int difficulty, string hint)
        {
            string[] layout = new string[grid.Length];
            for (int r = 0; r < grid.Length; r++) layout[r] = new string(grid[r]).PadRight(Columns, '.').Substring(0, Columns);
            float hue = (index * 37f + 190f) % 360f;
            LevelDefinition level = new LevelDefinition
            {
                Index = index, Id = "level_" + (index + 1).ToString("00"), Name = LevelNames[Math.Min(index, LevelNames.Length - 1)],
                Formation = formation, PaletteName = "Palette " + (index + 1).ToString("00"),
                BackgroundStyle = BackgroundStyles[(index / 3) % BackgroundStyles.Length],
                PrimaryColor = Hsl(hue, 0.82f, 0.56f), AccentColor = Hsl(hue + 145f, 0.84f, 0.58f),
                SecondaryColor = Hsl(hue + 255f, 0.78f, 0.62f),
                Layout = layout, Obstacles = ObstaclesFor(index), AvailablePowerups = AllowedPowerups(index),
                InitialSpeed = 340f + index * 6.5f, SpeedMultiplier = 1f + index * 0.008f,
                Hint = hint, Difficulty = difficulty
            };
            return level;
        }

        /// <summary>
        /// News the grid using the specified rows
        /// </summary>
        /// <param name="rows">The rows</param>
        /// <returns>The </returns>
        private static char[][] NewGrid(int rows)
        {
            char[][] g = new char[rows][];
            for (int r = 0; r < rows; r++) { g[r] = new char[Columns]; for (int c = 0; c < Columns; c++) g[r][c] = '.'; }
            return g;
        }

        /// <summary>
        /// Puts the g
        /// </summary>
        /// <param name="g">The </param>
        /// <param name="r">The </param>
        /// <param name="c">The </param>
        /// <param name="ch">The ch</param>
        private static void Put(char[][] g, int r, int c, char ch)
        {
            if (r >= 0 && r < g.Length && c >= 0 && c < Columns) g[r][c] = ch;
        }

        /// <summary>
        /// Specials the for using the specified seed
        /// </summary>
        /// <param name="seed">The seed</param>
        /// <param name="r">The </param>
        /// <param name="c">The </param>
        /// <returns>The char</returns>
        private static char SpecialFor(int seed, int r, int c)
        {
            int v = Math.Abs((seed * 37 + r * 17 + c * 31) % 29);
            if (v == 0) return 'P';
            if (v == 1) return 'O';
            if (v == 2) return 'X';
            if (v == 3) return 'R';
            if (v == 4) return 'A';
            if (v == 5) return 'E';
            if (v == 6) return 'G';
            if (v == 7) return 'M';
            return 'B';
        }

        /// <summary>
        /// Builds the wall using the specified rows
        /// </summary>
        /// <param name="rows">The rows</param>
        /// <param name="cols">The cols</param>
        /// <param name="seed">The seed</param>
        /// <param name="armorRows">The armor rows</param>
        /// <returns>The </returns>
        private static char[][] BuildWall(int rows, int cols, int seed, int armorRows = 0)
        {
            char[][] g = NewGrid(rows);
            int start = (Columns - cols) / 2;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    char ch = SpecialFor(seed + r * 3, r, c);
                    if (ch == 'A' && r >= armorRows) ch = 'R';
                    if (r >= rows - armorRows) ch = (c + r) % 3 == 0 ? 'A' : 'R';
                    if ((seed % 2 == 0) && (r + c) % 7 == 0) ch = 'X';
                    Put(g, r, start + c, ch);
                }
            }
            return g;
        }

        /// <summary>
        /// Builds the pyramid using the specified height
        /// </summary>
        /// <param name="height">The height</param>
        /// <param name="seed">The seed</param>
        /// <param name="jagged">The jagged</param>
        /// <returns>The </returns>
        private static char[][] BuildPyramid(int height, int seed, bool jagged)
        {
            char[][] g = NewGrid(height);
            int center = Columns / 2;
            for (int r = 0; r < height; r++)
            {
                int half = height - r - 1;
                if (jagged && r % 2 == 1) half = Math.Max(0, half - 1);
                for (int c = center - half; c <= center + half; c++)
                {
                    char ch = (r + c) % 4 == 0 ? 'R' : (r == 0 ? 'A' : 'B');
                    if (r == height - 1 && c == center) ch = 'P';
                    if ((seed + r * 5 + c) % 11 == 0) ch = 'O';
                    if ((seed + r + c) % 13 == 0) ch = 'X';
                    Put(g, r, c, ch);
                }
            }
            return g;
        }

        /// <summary>
        /// Builds the stairs using the specified height
        /// </summary>
        /// <param name="height">The height</param>
        /// <param name="step">The step</param>
        /// <param name="seed">The seed</param>
        /// <param name="mirrored">The mirrored</param>
        /// <returns>The </returns>
        private static char[][] BuildStairs(int height, int step, int seed, bool mirrored)
        {
            char[][] g = NewGrid(height);
            for (int r = 0; r < height; r++)
            {
                int band = r / Math.Max(1, step);
                int start = mirrored ? Math.Max(0, Columns - 2 - band * 2) : Math.Min(Columns - 2, 1 + band * 2);
                int width = 3 + band % 5;
                for (int c = start; c < Math.Min(Columns, start + width); c++)
                {
                    char ch = (r + c + seed) % 6 == 0 ? 'R' : 'B';
                    if ((r * 3 + c + seed) % 9 == 0) ch = 'R';
                    if ((r + c * 2 + seed) % 17 == 0) ch = 'P';
                    if ((r + c * 3 + seed) % 19 == 0) ch = 'X';
                    Put(g, r, c, ch);
                }
            }
            return g;
        }

        /// <summary>
        /// Builds the diamond using the specified radius
        /// </summary>
        /// <param name="radius">The radius</param>
        /// <param name="seed">The seed</param>
        /// <returns>The </returns>
        private static char[][] BuildDiamond(int radius, int seed)
        {
            int rows = radius * 2 + 1;
            char[][] g = NewGrid(Math.Min(13, rows));
            int cy = g.Length / 2, cx = Columns / 2;
            for (int r = 0; r < g.Length; r++)
            {
                for (int c = 0; c < Columns; c++)
                {
                    int d = Math.Abs(r - cy) + Math.Abs(c - cx);
                    if (d > radius) continue;
                    char ch;
                    if (d == radius) ch = 'R';
                    else if (d == radius - 1) ch = (Math.Abs(r - cy) == Math.Abs(c - cx)) ? 'A' : 'B';
                    else if (d == 0) ch = 'P';
                    else ch = (r + c + seed) % 5 == 0 ? 'X' : 'B';
                    if ((seed + r * 3 + c * 5) % 11 == 0) ch = 'O';
                    if (d > 0 && (r + c + seed) % 13 == 0) ch = 'E';
                    Put(g, r, c, ch);
                }
            }
            return g;
        }

        /// <summary>
        /// Builds the cross using the specified rows
        /// </summary>
        /// <param name="rows">The rows</param>
        /// <param name="thickness">The thickness</param>
        /// <param name="seed">The seed</param>
        /// <param name="doubleBar">The double bar</param>
        /// <returns>The </returns>
        private static char[][] BuildCross(int rows, int thickness, int seed, bool doubleBar)
        {
            char[][] g = NewGrid(rows);
            int cy = rows / 2, cx = Columns / 2;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 2; c < Columns - 2; c++)
                {
                    bool vertical = Math.Abs(c - cx) <= thickness / 2;
                    bool horizontal = Math.Abs(r - cy) <= thickness / 2;
                    bool second = doubleBar && (Math.Abs(c - cx) == thickness + 2);
                    if (!vertical && !horizontal && !second) continue;
                    char ch = (r + c + seed) % 4 == 0 ? 'R' : 'B';
                    if ((r + c) == cy + cx) ch = 'P';
                    if ((r + c + seed) % 7 == 0) ch = 'E';
                    if (vertical && horizontal) ch = 'A';
                    if (second && (r + c + seed) % 5 == 0) ch = 'M';
                    Put(g, r, c, ch);
                }
            }
            return g;
        }

        /// <summary>
        /// Builds the spiral using the specified rows
        /// </summary>
        /// <param name="rows">The rows</param>
        /// <param name="seed">The seed</param>
        /// <param name="gap">The gap</param>
        /// <returns>The </returns>
        private static char[][] BuildSpiral(int rows, int seed, int gap)
        {
            char[][] g = NewGrid(rows);
            int top = 0, bottom = rows - 1, left = 1, right = Columns - 2;
            int layer = 0, step = 0;
            while (top <= bottom && left <= right)
            {
                for (int c = left; c <= right; c++) { if ((c - left) % Math.Max(1, gap) == 0 || true) SetSpiral(g, top, c, layer, step++, seed); }
                top++;
                for (int r = top; r <= bottom; r++) SetSpiral(g, r, right, layer, step++, seed);
                right--;
                if (top <= bottom && left <= right)
                {
                    for (int c = right; c >= left; c--) SetSpiral(g, bottom, c, layer, step++, seed);
                    bottom--;
                    for (int r = bottom; r >= top; r--) SetSpiral(g, r, left, layer, step++, seed);
                    left++;
                }
                layer++;
                if (gap > 1) { left++; right--; }
            }
            return g;
        }

        /// <summary>
        /// Sets the spiral using the specified g
        /// </summary>
        /// <param name="g">The </param>
        /// <param name="r">The </param>
        /// <param name="c">The </param>
        /// <param name="layer">The layer</param>
        /// <param name="step">The step</param>
        /// <param name="seed">The seed</param>
        private static void SetSpiral(char[][] g, int r, int c, int layer, int step, int seed)
        {
            char ch = (layer + seed) % 3 == 0 ? 'R' : 'B';
            if (step % 17 == 0) ch = 'P';
            if (step % 23 == 0) ch = 'O';
            if (step % 29 == 0) ch = 'X';
            if (step % 31 == 0) ch = 'E';
            if (layer % 3 == 2 && step % 5 == 0) ch = 'A';
            Put(g, r, c, ch);
        }

        /// <summary>
        /// Builds the zigzag using the specified rows
        /// </summary>
        /// <param name="rows">The rows</param>
        /// <param name="width">The width</param>
        /// <param name="seed">The seed</param>
        /// <param name="reverse">The reverse</param>
        /// <returns>The </returns>
        private static char[][] BuildZigzag(int rows, int width, int seed, bool reverse)
        {
            char[][] g = NewGrid(rows);
            for (int r = 0; r < rows; r++)
            {
                int direction = reverse ? -1 : 1;
                int offset = (int)((r * width) % 12);
                int start = direction > 0 ? offset : Columns - offset - width - 1;
                start = Math.Max(0, Math.Min(Columns - 1, start));
                for (int k = 0; k < width; k++)
                {
                    char ch = (r + k + seed) % 5 == 0 ? 'R' : 'B';
                    if ((r + k + seed) % 11 == 0) ch = 'M';
                    if ((r + k + seed) % 13 == 0) ch = 'P';
                    if ((r + k + seed) % 17 == 0) ch = 'X';
                    if ((r + k + seed) % 19 == 0) ch = 'E';
                    Put(g, r, start + k, ch);
                }
            }
            return g;
        }

        /// <summary>
        /// Builds the armored wall using the specified rows
        /// </summary>
        /// <param name="rows">The rows</param>
        /// <param name="seed">The seed</param>
        /// <param name="armorDensity">The armor density</param>
        /// <param name="indestructibleCols">The indestructible cols</param>
        /// <returns>The </returns>
        private static char[][] BuildArmoredWall(int rows, int seed, int armorDensity, int indestructibleCols)
        {
            char[][] g = NewGrid(rows);
            for (int r = 0; r < rows; r++)
            {
                for (int c = 2; c < Columns - 2; c++)
                {
                    if (indestructibleCols > 0 && (c - 2) % indestructibleCols == indestructibleCols - 1 && r < rows - 1) { Put(g, r, c, 'I'); continue; }
                    char ch = 'B';
                    int v = Math.Abs(seed + r * 13 + c * 7) % 10;
                    if (r == 0 || r == rows - 1) ch = v < armorDensity ? 'A' : 'R';
                    else if (v < armorDensity / 2) ch = 'A';
                    else if (v < armorDensity) ch = 'R';
                    if ((r * 5 + c + seed) % 9 == 0) ch = 'E';
                    if ((r * 7 + c + seed) % 11 == 0) ch = 'P';
                    if ((r * 3 + c * 2 + seed) % 13 == 0) ch = 'G';
                    if ((r * 11 + c + seed) % 17 == 0) ch = 'X';
                    Put(g, r, c, ch);
                }
            }
            return g;
        }

        /// <summary>
        /// Builds the symmetric using the specified rows
        /// </summary>
        /// <param name="rows">The rows</param>
        /// <param name="seed">The seed</param>
        /// <param name="variant">The variant</param>
        /// <returns>The </returns>
        private static char[][] BuildSymmetric(int rows, int seed, int variant)
        {
            char[][] g = NewGrid(rows);
            int center = Columns / 2;
            for (int r = 0; r < rows; r++)
            {
                int half = variant == 0 ? (rows - r) : variant == 1 ? Math.Abs((rows / 2) - r) + 1 : ((r / 2) + 1) * 2;
                half = Math.Max(1, Math.Min(center, half));
                for (int c = center - half; c <= center + half - 1; c++)
                {
                    if (c < 0 || c >= Columns) continue;
                    int mirror = Columns - 1 - c;
                    bool edge = c == center - half || c == center + half - 1;
                    char ch = edge ? 'R' : 'B';
                    if (r == 0 && (c == center || c == center - 1)) ch = 'A';
                    if ((c == mirror || Math.Abs(c - center) == 1) && r == rows / 2) ch = 'P';
                    if ((seed + r * 3 + c) % 13 == 0) ch = 'O';
                    if ((seed + r + c * 3) % 17 == 0) ch = 'X';
                    if (variant == 1 && !edge && (r + c) % 5 == 0) ch = 'M';
                    if (variant == 2 && !edge && (r + c) % 7 == 0) ch = 'E';
                    Put(g, r, c, ch);
                    if (mirror >= 0 && mirror < Columns && mirror != c && (variant != 2 || r % 2 == 0)) Put(g, r, mirror, ch);
                }
            }
            return g;
        }

        /// <summary>
        /// Builds the irregular using the specified rows
        /// </summary>
        /// <param name="rows">The rows</param>
        /// <param name="seed">The seed</param>
        /// <param name="density">The density</param>
        /// <param name="tier">The tier</param>
        /// <returns>The </returns>
        private static char[][] BuildIrregular(int rows, int seed, float density, int tier)
        {
            char[][] g = NewGrid(rows);
            Random rng = new Random(seed);
            for (int r = 0; r < rows; r++)
            {
                for (int c = 1; c < Columns - 1; c++)
                {
                    if (rng.NextDouble() > density) continue;
                    double roll = rng.NextDouble();
                    char ch = 'B';
                    if (roll > 0.90) ch = 'P';
                    else if (roll > 0.82) ch = 'O';
                    else if (roll > 0.74) ch = 'X';
                    else if (roll > 0.65) ch = 'E';
                    else if (roll > 0.58) ch = 'G';
                    else if (roll > 0.52) ch = 'M';
                    else if (roll > 0.40) ch = tier >= 2 ? 'A' : 'R';
                    else if (roll > 0.32) ch = 'R';
                    Put(g, r, c, ch);
                }
            }
            if (CountDestructible(g) < 10)
                for (int c = 2; c < 12 && CountDestructible(g) < 12; c++) Put(g, rows / 2, c, c % 3 == 0 ? 'R' : 'B');
            return g;
        }

        /// <summary>
        /// Counts the destructible using the specified g
        /// </summary>
        /// <param name="g">The </param>
        /// <returns>The </returns>
        private static int CountDestructible(char[][] g)
        {
            int n = 0;
            foreach (char[] row in g) foreach (char ch in row) if (ch != '.' && ch != 'I') n++;
            return n;
        }

        /// <summary>
        /// Builds the all
        /// </summary>
        /// <returns>The all</returns>
        private static List<LevelDefinition> BuildAll()
        {
            List<LevelDefinition> all = new List<LevelDefinition>();
            // 1-3 Rectangular wall
            all.Add(Make(0, FormationNames[0], BuildWall(4, 10, 1, 0), 1, "Move with ARROWS or A/D, press SPACE to launch the ball."));
            all.Add(Make(1, FormationNames[0], BuildWall(5, 12, 2, 0), 1, "Hit the glowing POWER-UP blocks to release helpful capsules."));
            all.Add(Make(2, FormationNames[0], BuildWall(6, 12, 3, 1), 1, "Armored blocks need several hits. Use the combo multiplier for higher scores."));
            // 4-6 Pyramid
            all.Add(Make(3, FormationNames[1], BuildPyramid(5, 4, false), 2, "New obstacle: the moving barrier reflects the ball. Time your shots."));
            all.Add(Make(4, FormationNames[1], BuildPyramid(6, 5, true), 2, "Jagged pyramids create gaps that send the ball behind the wall."));
            all.Add(Make(5, FormationNames[1], BuildPyramid(7, 6, false), 2, "An internal wall divides the field. Aim through the open lanes."));
            // 7-9 Staircase
            all.Add(Make(6, FormationNames[2], BuildStairs(7, 1, 7, false), 2, "Staircase formation: bounce from the right wall to reach the lower steps."));
            all.Add(Make(7, FormationNames[2], BuildStairs(8, 2, 8, true), 3, "Rotating arm obstacle: its collision is exact and predictable."));
            all.Add(Make(8, FormationNames[2], BuildStairs(8, 1, 9, true), 3, "Mirror stairs with a denser core."));
            // 10-12 Diamond
            all.Add(Make(9, FormationNames[3], BuildDiamond(3, 10), 3, "Sliding block obstacle patrols the lower field."));
            all.Add(Make(10, FormationNames[3], BuildDiamond(4, 11), 3, "Diamond core with armored sides."));
            all.Add(Make(11, FormationNames[3], BuildDiamond(5, 12), 3, "Bounce field accelerates the ball inside the marked zone."));
            // 13-15 Cross
            all.Add(Make(12, FormationNames[4], BuildCross(8, 3, 13, false), 3, "Electric blocks shock nearby bricks when destroyed."));
            all.Add(Make(13, FormationNames[4], BuildCross(9, 5, 14, true), 4, "Portals teleport the ball between linked rings."));
            all.Add(Make(14, FormationNames[4], BuildCross(10, 3, 15, true), 4, "Use the portal lanes to reach both sides of the cross."));
            // 16-18 Spiral
            all.Add(Make(15, FormationNames[5], BuildSpiral(8, 16, 1), 4, "Temporary barrier turns solid and transparent on a timer."));
            all.Add(Make(16, FormationNames[5], BuildSpiral(9, 17, 2), 4, "Spiral path with regenerative bricks."));
            all.Add(Make(17, FormationNames[5], BuildSpiral(10, 18, 1), 4, "Speed zone boosts ball speed briefly. Keep control."));
            // 19-21 Zigzag
            all.Add(Make(18, FormationNames[6], BuildZigzag(7, 4, 19, false), 4, "Zigzag bands alternate direction through the grid."));
            all.Add(Make(19, FormationNames[6], BuildZigzag(8, 5, 20, true), 4, "Moving barrier and internal wall combine in this zigzag."));
            all.Add(Make(20, FormationNames[6], BuildZigzag(9, 4, 21, false), 4, "Electric and multicolor blocks appear in the zigzag."));
            // 22-24 Armored wall
            all.Add(Make(21, FormationNames[7], BuildArmoredWall(8, 22, 4, 0), 5, "Armored wall: explosive blocks crack the shell."));
            all.Add(Make(22, FormationNames[7], BuildArmoredWall(9, 23, 5, 4), 5, "Indestructible pillars force angled rebounds."));
            all.Add(Make(23, FormationNames[7], BuildArmoredWall(9, 24, 6, 3), 5, "Sliding block and bounce field guard the fortress."));
            // 25-27 Symmetrical
            all.Add(Make(24, FormationNames[8], BuildSymmetric(8, 25, 0), 5, "Symmetrical wings with power-up blocks at the core."));
            all.Add(Make(25, FormationNames[8], BuildSymmetric(9, 26, 1), 5, "Mirror heart with portal shortcuts."));
            all.Add(Make(26, FormationNames[8], BuildSymmetric(9, 27, 2), 5, "Double-width symmetry with electric nodes."));
            // 28-30 Irregular
            all.Add(Make(27, FormationNames[9], BuildIrregular(8, 1281, 0.70f, 1), 5, "Irregular cluster: every run is a fresh tactical puzzle."));
            all.Add(Make(28, FormationNames[9], BuildIrregular(9, 2293, 0.76f, 2), 5, "Dense irregular formation with speed zone support."));
            all.Add(Make(29, FormationNames[9], BuildIrregular(10, 3307, 0.80f, 3), 5, "The final irregular core. Break every destructible block!"));
            return all;
        }

        /// <summary>
        /// Formationses the index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The string</returns>
        private static string Formations(int index) => FormationNames[index];

        /// <summary>
        /// Creates the blocks using the specified level
        /// </summary>
        /// <param name="level">The level</param>
        /// <returns>The blocks</returns>
        public static List<Block> CreateBlocks(LevelDefinition level)
        {
            List<Block> blocks = new List<Block>();
            if (level == null) return blocks;
            int id = 1;
            int rows = Math.Min(15, level.Layout.Length);
            for (int r = 0; r < rows; r++)
            {
                string row = level.Layout[r] ?? string.Empty;
                for (int c = 0; c < Math.Min(Columns, row.Length); c++)
                {
                    char ch = row[c];
                    if (ch == '.' || ch == ' ') continue;
                    Block b = new Block
                    {
                        Id = id++, X = GridStartX + c * BlockWidth, Y = GridStartY + r * RowStep,
                        Width = BlockWidth, Height = BlockHeight, GridRow = r, GridCol = c
                    };
                    switch (ch)
                    {
                        case 'R': b.Type = BlockType.Resistant; b.Hp = b.MaxHp = 2; b.BaseScore = 20; break;
                        case 'A': b.Type = BlockType.Armored; b.Hp = b.MaxHp = 4; b.BaseScore = 40; break;
                        case 'X': b.Type = BlockType.Explosive; b.Hp = b.MaxHp = 1; b.BaseScore = 30; break;
                        case 'I': b.Type = BlockType.Indestructible; b.Hp = b.MaxHp = -1; b.BaseScore = 0; break;
                        case 'O': b.Type = BlockType.Bonus; b.Hp = b.MaxHp = 1; b.BaseScore = 100; break;
                        case 'P': b.Type = BlockType.PowerUp; b.Hp = b.MaxHp = 1; b.BaseScore = 20; break;
                        case 'G': b.Type = BlockType.Regenerative; b.Hp = b.MaxHp = 2; b.BaseScore = 35; b.RegenInterval = 5.5f; break;
                        case 'E': b.Type = BlockType.Electric; b.Hp = b.MaxHp = 2; b.BaseScore = 40; break;
                        case 'M': b.Type = BlockType.Multicolor; b.Hp = b.MaxHp = 3; b.BaseScore = 50; break;
                        default: b.Type = BlockType.Basic; b.Hp = b.MaxHp = 1; b.BaseScore = 10; break;
                    }
                    blocks.Add(b);
                }
            }
            return blocks;
        }

        /// <summary>
        /// Creates the obstacles using the specified level
        /// </summary>
        /// <param name="level">The level</param>
        /// <returns>The list</returns>
        public static List<Obstacle> CreateObstacles(LevelDefinition level)
        {
            List<Obstacle> list = new List<Obstacle>();
            if (level == null) return list;
            int id = 1;
            foreach (ObstacleDefinition def in level.Obstacles)
            {
                list.Add(new Obstacle
                {
                    Id = id, Type = def.Type, BaseX = def.X, BaseY = def.Y, X = def.X, Y = def.Y,
                    Width = def.Width, Height = def.Height, MoveAxisX = def.MoveAxisX, MoveAxisY = def.MoveAxisY,
                    MoveRange = def.MoveRange, MoveSpeed = def.MoveSpeed, Phase = def.Phase, Period = def.Period,
                    OnFraction = def.OnFraction, AngleSpeed = def.AngleSpeed, LinkedObstacleId = def.LinkedIndex >= 0 ? id + (def.LinkedIndex - Array.IndexOf(level.Obstacles.ToArray(), def)) : -1,
                    Strength = def.Strength, Label = def.Label
                });
                id++;
            }
            // Fix portal links based on level definition order.
            for (int i = 0; i < list.Count; i++)
            {
                ObstacleDefinition def = level.Obstacles[i];
                if (def.LinkedIndex >= 0 && def.LinkedIndex < list.Count) list[i].LinkedObstacleId = list[def.LinkedIndex].Id;
            }
            return list;
        }

        /// <summary>
        /// Generates the wave using the specified wave
        /// </summary>
        /// <param name="wave">The wave</param>
        /// <param name="seed">The seed</param>
        /// <param name="survival">The survival</param>
        /// <returns>The level</returns>
        public static LevelDefinition GenerateWave(int wave, int seed, bool survival)
        {
            int w = Math.Max(1, wave);
            Random rng = new Random(seed ^ (w * 7919));
            int formation = (w + seed) % FormationNames.Length;
            char[][] grid;
            int rows = Math.Min(10, 5 + w / 3);
            switch (formation % 10)
            {
                case 0: grid = BuildWall(rows, Math.Min(12, 8 + w % 4), seed + w, Math.Min(3, w / 4)); break;
                case 1: grid = BuildPyramid(Math.Min(8, 4 + w / 2), seed + w, w % 2 == 0); break;
                case 2: grid = BuildStairs(Math.Min(9, 5 + w / 2), 1 + w % 2, seed + w, w % 2 == 1); break;
                case 3: grid = BuildDiamond(Math.Min(5, 2 + w / 2), seed + w); break;
                case 4: grid = BuildCross(Math.Min(9, 5 + w / 2), 2 + w % 3, seed + w, w % 2 == 0); break;
                case 5: grid = BuildSpiral(Math.Min(9, 5 + w / 3), seed + w, 1 + w % 2); break;
                case 6: grid = BuildZigzag(Math.Min(8, 4 + w / 2), 3 + w % 3, seed + w, w % 2 == 0); break;
                case 7: grid = BuildArmoredWall(Math.Min(8, 5 + w / 3), seed + w, 2 + Math.Min(4, w / 3), w >= 6 ? 4 : 0); break;
                case 8: grid = BuildSymmetric(Math.Min(8, 5 + w / 3), seed + w, w % 3); break;
                default: grid = BuildIrregular(rows, seed + w * 101, Math.Min(0.82f, 0.55f + w * 0.025f), 1 + Math.Min(2, w / 5)); break;
            }
            string[] layout = new string[grid.Length];
            for (int r = 0; r < grid.Length; r++) layout[r] = new string(grid[r]).PadRight(Columns, '.').Substring(0, Columns);
            float hue = (wave * 53f + seed * 11f) % 360f;
            LevelDefinition level = new LevelDefinition
            {
                Index = w, Id = "wave_" + w, Name = (survival ? "Survival Wave " : "Endless Wave ") + w,
                Formation = FormationNames[formation % 10], PaletteName = "Dynamic " + wave,
                BackgroundStyle = BackgroundStyles[(wave + seed) % BackgroundStyles.Length],
                PrimaryColor = Hsl(hue, 0.82f, 0.56f), AccentColor = Hsl(hue + 130f, 0.82f, 0.58f),
                SecondaryColor = Hsl(hue + 240f, 0.8f, 0.6f), Layout = layout,
                Obstacles = new List<ObstacleDefinition>(), AvailablePowerups = AllowedPowerups(Math.Min(29, wave + 3)),
                InitialSpeed = Math.Min(520f, 345f + w * 9f + (survival ? 20f : 0f)), SpeedMultiplier = 1f + Math.Min(0.55f, w * 0.018f),
                Hint = "Generated wave " + w + " - keep the ball alive!", Difficulty = Math.Min(5, 1 + w / 4),
                Generated = true, WaveSeed = seed
            };
            if (w >= 2)
            {
                ObstacleDefinition ob = (w % 4) switch
                {
                    0 => new ObstacleDefinition { Type = ObstacleType.MovingBarrier, X = 280f, Y = 515f, Width = 150f, Height = 12f, MoveAxisX = 1f, MoveRange = 200f, MoveSpeed = 80f + Math.Min(60f, w * 3f), Label = "Moving Barrier" },
                    1 => new ObstacleDefinition { Type = ObstacleType.BounceField, X = 360f, Y = 480f, Width = 210f, Height = 76f, Strength = 1.28f, Label = "Bounce Field" },
                    2 => new ObstacleDefinition { Type = ObstacleType.TemporaryBarrier, X = 360f, Y = 500f, Width = 200f, Height = 12f, Period = 4f, OnFraction = 0.55f, Label = "Pulse Barrier" },
                    _ => new ObstacleDefinition { Type = ObstacleType.SpeedZone, X = 340f, Y = 495f, Width = 230f, Height = 66f, Strength = 1.24f, Label = "Speed Zone" }
                };
                level.Obstacles.Add(ob);
            }
            return level;
        }
    }

    /// <summary>
    /// The challenge definitions class
    /// </summary>
    public static class ChallengeDefinitions
    {
        /// <summary>
        /// The min score
        /// </summary>
        private static readonly List<ChallengeDefinition> Challenges = new List<ChallengeDefinition>
        {
            new ChallengeDefinition { Id = "no_miss", Name = "No Miss", Description = "Clear Neon Gate without losing a single life.", ObjectiveText = "Clear all bricks with 3 lives and no life lost.", LevelNumber = 1, Lives = 3, NoLifeLoss = true },
            new ChallengeDefinition { Id = "speed_clear", Name = "Speed Clear", Description = "Clear Crimson Curtain within 60 seconds.", ObjectiveText = "Complete the level under 60 seconds.", LevelNumber = 2, Lives = 3, MaxTime = 60f },
            new ChallengeDefinition { Id = "point_rush", Name = "Point Rush", Description = "Destroy the wall and reach 500 points.", ObjectiveText = "Score at least 500 points.", LevelNumber = 3, Lives = 3, MinScore = 500 },
            new ChallengeDefinition { Id = "limited_launches", Name = "Limited Launches", Description = "Clear the pyramid using at most 4 ball launches.", ObjectiveText = "Complete the level with no more than 4 launches.", LevelNumber = 5, Lives = 3, MaxLaunches = 4 },
            new ChallengeDefinition { Id = "iron_wall", Name = "Iron Wall", Description = "Break the armored staircase without losing a life.", ObjectiveText = "Clear the level with no life lost.", LevelNumber = 8, Lives = 3, NoLifeLoss = true },
            new ChallengeDefinition { Id = "time_trial", Name = "Time Trial", Description = "Clear Crystal Crown in 90 seconds.", ObjectiveText = "Complete the level under 90 seconds.", LevelNumber = 10, Lives = 3, MaxTime = 90f },
            new ChallengeDefinition { Id = "explosive_expert", Name = "Explosive Expert", Description = "Score at least 1000 points in the cross vault.", ObjectiveText = "Score at least 1000 points.", LevelNumber = 13, Lives = 3, MinScore = 1000 },
            new ChallengeDefinition { Id = "untouchable", Name = "Untouchable", Description = "Clear Helix Rush without losing a life.", ObjectiveText = "Clear the level with no life lost.", LevelNumber = 16, Lives = 3, NoLifeLoss = true },
            new ChallengeDefinition { Id = "laser_precision", Name = "Laser Precision", Description = "Clear the armored wall with at most 5 launches.", ObjectiveText = "Complete the level with no more than 5 launches.", LevelNumber = 20, Lives = 3, MaxLaunches = 5 },
            new ChallengeDefinition { Id = "ultimate", Name = "Ultimate Breakout", Description = "Beat the final challenge: no misses, under 120 seconds and at least 1500 points.", ObjectiveText = "No life lost, under 120s and score at least 1500.", LevelNumber = 25, Lives = 3, NoLifeLoss = true, MaxTime = 120f, MinScore = 1500 }
        };

        /// <summary>
        /// Gets the value of the all
        /// </summary>
        public static IReadOnlyList<ChallengeDefinition> All => Challenges;
        /// <summary>
        /// Gets the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The challenge definition</returns>
        public static ChallengeDefinition Get(string id)
        {
            foreach (ChallengeDefinition c in Challenges) if (string.Equals(c.Id, id, StringComparison.OrdinalIgnoreCase)) return c;
            return Challenges[0];
        }
    }
}
