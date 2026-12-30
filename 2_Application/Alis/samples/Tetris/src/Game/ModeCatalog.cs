// --------------------------------------------------------------------------
//  File:ModeCatalog.cs
//  Alis: TETRIS BLOCK MASTER - gravity table and per-mode rule presets
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.Tetris
{
    /// <summary>Configurable, numerically safe falling-speed curve. Values are seconds per row.</summary>
    public static class GravityTable
    {
        /// <summary>
        /// The minimum gravity seconds
        /// </summary>
        public const double MinimumGravitySeconds = 0.0005;

        /// <summary>Classic guideline-style curve: 1.0 s at level 1, steadily accelerating to sub-millisecond speeds.</summary>
        public static double GetBaseSeconds(int level)
        {
            int l = Math.Max(1, level);
            double seconds;
            if (l <= 15)
            {
                double factor = Math.Max(0.1, 0.8 - (l - 1) * 0.007);
                seconds = Math.Pow(factor, l - 1);
            }
            else
            {
                double baseAt15 = Math.Pow(Math.Max(0.1, 0.8 - 14 * 0.007), 14);
                seconds = baseAt15 * Math.Pow(0.78, l - 15);
            }
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < MinimumGravitySeconds) return MinimumGravitySeconds;
            return Math.Max(MinimumGravitySeconds, Math.Min(1e6, seconds));
        }

        /// <summary>
        /// Gets the seconds using the specified level
        /// </summary>
        /// <param name="level">The level</param>
        /// <param name="gravityScale">The gravity scale</param>
        /// <returns>The double</returns>
        public static double GetSeconds(int level, double gravityScale)
        {
            double scale = double.IsNaN(gravityScale) || double.IsInfinity(gravityScale) ? 1.0 : Math.Max(0.05, Math.Min(20.0, gravityScale));
            return Math.Max(MinimumGravitySeconds, GetBaseSeconds(level) * scale);
        }

        /// <summary>
        /// Gets the soft drop seconds using the specified gravity seconds
        /// </summary>
        /// <param name="gravitySeconds">The gravity seconds</param>
        /// <returns>The double</returns>
        public static double GetSoftDropSeconds(double gravitySeconds)
        {
            return Math.Max(0.004, gravitySeconds / 20.0);
        }
    }

    /// <summary>Mode presets. Every mode still runs through the same deterministic <see cref="TetrisGame"/> engine.</summary>
    public static class TetrisModeCatalog
    {
        /// <summary>
        /// The challenge
        /// </summary>
        public static readonly GameMode[] SelectableModes =
        {
            GameMode.Marathon, GameMode.Sprint40, GameMode.Ultra, GameMode.Survival, GameMode.Master, GameMode.Custom, GameMode.Challenge
        };

        /// <summary>
        /// Creates the options using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <param name="marathonStartLevel">The marathon start level</param>
        /// <returns>The </returns>
        public static TetrisGameOptions CreateOptions(GameMode mode, int marathonStartLevel = 1)
        {
            int startLevel = Math.Max(1, Math.Min(15, marathonStartLevel));
            TetrisGameOptions o = new TetrisGameOptions
            {
                Mode = mode, StartLevel = 1, GravityScale = 1.0, LinesPerLevel = 10, LevelProgression = true,
                GoalLines = 0, TimeLimitSeconds = 0, PieceLimit = 0, HoldEnabled = true, GhostEnabled = true,
                GhostOpacity = 0.35, Scoring = ScoringStyle.Modern, Rotation = RotationRule.SRS,
                LockDelay = 0.5, MaxLockResets = 15, NextCount = 5, DasSeconds = 0.167, ArrSeconds = 0.033,
                SoftDropScorePerCell = 1, HardDropScorePerCell = 2
            };
            switch (mode)
            {
                case GameMode.Marathon:
                    o.StartLevel = startLevel;
                    break;
                case GameMode.Sprint40:
                    o.StartLevel = 1;
                    o.GoalLines = 40;
                    o.LevelProgression = false;
                    break;
                case GameMode.Ultra:
                    o.StartLevel = startLevel;
                    o.TimeLimitSeconds = 120.0;
                    break;
                case GameMode.Survival:
                    o.StartLevel = 8;
                    o.LinesPerLevel = 5;
                    break;
                case GameMode.Master:
                    o.StartLevel = 10;
                    o.LinesPerLevel = 5;
                    o.GravityScale = 0.85;
                    o.LockDelay = 0.35;
                    o.MaxLockResets = 5;
                    o.NextCount = 4;
                    break;
                case GameMode.Custom:
                    o.StartLevel = startLevel;
                    break;
            }
            return o;
        }
    }
}
