// --------------------------------------------------------------------------
//  File:LevelConfig.cs
//  Alis: PAC-MAN THE MAZE MASTER - centralized level speed, frightened and mode timing table
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.PacMan
{
    /// <summary>All per-level tuning in one place: speeds, tunnel slowdown, frightened time, scatter/chase schedule and release delays.</summary>
    public sealed class LevelConfig
    {
        /// <summary>
        /// The level
        /// </summary>
        public int Level = 1;
        /// <summary>
        /// The pac speed
        /// </summary>
        public float PacSpeed = 7.4f;
        /// <summary>
        /// The ghost speed
        /// </summary>
        public float GhostSpeed = 6.8f;
        /// <summary>
        /// The frightened speed
        /// </summary>
        public float FrightenedSpeed = 4.6f;
        /// <summary>
        /// The eaten speed
        /// </summary>
        public float EatenSpeed = 13.0f;
        /// <summary>
        /// The tunnel pac multiplier
        /// </summary>
        public float TunnelPacMultiplier = 1.0f;
        /// <summary>
        /// The tunnel ghost multiplier
        /// </summary>
        public float TunnelGhostMultiplier = 0.55f;
        /// <summary>
        /// The frightened seconds
        /// </summary>
        public double FrightenedSeconds = 7.0;
        /// <summary>
        /// The phases
        /// </summary>
        public double[] Phases = new double[0];
        /// <summary>
        /// The release delays
        /// </summary>
        public double[] ReleaseDelays = new double[4];
        /// <summary>
        /// The elroy dots
        /// </summary>
        public int Elroy1Dots = 20;
        /// <summary>
        /// The elroy dots
        /// </summary>
        public int Elroy2Dots = 10;
        /// <summary>
        /// The elroy bonus
        /// </summary>
        public float Elroy1Bonus = 0.35f;
        /// <summary>
        /// The elroy bonus
        /// </summary>
        public float Elroy2Bonus = 0.75f;
        /// <summary>
        /// The cherry
        /// </summary>
        public FruitType Fruit = FruitType.Cherry;
        /// <summary>
        /// The fruit thresholds
        /// </summary>
        public int[] FruitThresholds = { 70, 170 };
        /// <summary>
        /// The fruit duration
        /// </summary>
        public double FruitDuration = 9.0;
        /// <summary>
        /// The extra life at
        /// </summary>
        public int ExtraLifeAt = 10000;
        /// <summary>
        /// The clyde distance
        /// </summary>
        public float ClydeDistance = 8f;
        /// <summary>
        /// The speed multiplier
        /// </summary>
        public float SpeedMultiplier = 1f;
        /// <summary>
        /// The frightened duration multiplier
        /// </summary>
        public float FrightenedDurationMultiplier = 1f;

        /// <summary>
        /// Fors the level using the specified level
        /// </summary>
        /// <param name="level">The level</param>
        /// <param name="preset">The preset</param>
        /// <param name="options">The options</param>
        /// <returns>The </returns>
        public static LevelConfig ForLevel(int level, DifficultyPreset preset, PacManGameOptions options = null)
        {
            int l = Math.Max(1, level);
            float speedMult = 1f, frightMult = 1f;
            switch (preset)
            {
                case DifficultyPreset.Easy: speedMult = 0.86f; frightMult = 1.25f; break;
                case DifficultyPreset.Hard: speedMult = 1.12f; frightMult = 0.85f; break;
                case DifficultyPreset.Expert: speedMult = 1.25f; frightMult = 0.70f; break;
            }
            LevelConfig c = new LevelConfig
            {
                Level = l,
                SpeedMultiplier = speedMult,
                FrightenedDurationMultiplier = frightMult,
                PacSpeed = Math.Min(11.0f, (7.4f + 0.12f * (l - 1)) * speedMult),
                GhostSpeed = Math.Min(11.0f, (6.8f + 0.20f * (l - 1)) * speedMult),
                FrightenedSpeed = Math.Min(7.2f, (4.6f + 0.10f * (l - 1)) * speedMult),
                TunnelPacMultiplier = 1.0f,
                TunnelGhostMultiplier = Math.Max(0.42f, 0.58f - 0.02f * (l - 1)),
                FrightenedSeconds = Math.Max(1.5, (7.0 - 0.55 * (l - 1)) * frightMult),
                Fruit = FruitCatalog.ForLevel(l),
                ExtraLifeAt = options != null && options.ExtraLifeAtOverride > 0 ? options.ExtraLifeAtOverride : 10000,
                ClydeDistance = (float)(options != null ? options.ClydeDistance : GhostAI.DefaultClydeDistance)
            };
            if (l == 1) c.Phases = new[] { 7.0, 20.0, 7.0, 20.0, 5.0, 20.0, 5.0, double.PositiveInfinity };
            else if (l <= 4) c.Phases = new[] { 7.0, 20.0, 7.0, 20.0, 5.0, 1033.0, 0.02, double.PositiveInfinity };
            else c.Phases = new[] { 5.0, 20.0, 5.0, 20.0, 5.0, 1037.0, 0.02, double.PositiveInfinity };
            c.ReleaseDelays[0] = 0.0;
            c.ReleaseDelays[1] = 0.0;
            c.ReleaseDelays[2] = Math.Max(1.5, 4.0 - 0.20 * (l - 1));
            c.ReleaseDelays[3] = Math.Max(3.0, 9.0 - 0.45 * (l - 1));
            int[] elroy1 = { 20, 30, 40, 50, 60, 80, 100, 120 };
            int[] elroy2 = { 10, 15, 20, 25, 30, 40, 50, 60 };
            c.Elroy1Dots = elroy1[Math.Min(l - 1, elroy1.Length - 1)];
            c.Elroy2Dots = elroy2[Math.Min(l - 1, elroy2.Length - 1)];
            c.Elroy1Bonus = 0.35f * speedMult;
            c.Elroy2Bonus = 0.75f * speedMult;

            if (options != null)
            {
                if (options.ScatterChasePhasesOverride != null && options.ScatterChasePhasesOverride.Length >= 2)
                    c.Phases = (double[])options.ScatterChasePhasesOverride.Clone();
                if (options.FrightenedSecondsOverride.HasValue)
                    c.FrightenedSeconds = Math.Max(0.05, options.FrightenedSecondsOverride.Value);
                if (options.ReleaseDelaysOverride != null && options.ReleaseDelaysOverride.Length >= 4)
                    c.ReleaseDelays = (double[])options.ReleaseDelaysOverride.Clone();
                if (options.FruitThresholdsOverride != null && options.FruitThresholdsOverride.Length >= 2)
                    c.FruitThresholds = (int[])options.FruitThresholdsOverride.Clone();
                c.FruitDuration = Math.Max(0.1, options.FruitDurationSeconds);
            }
            return c;
        }
    }

    /// <summary>Optional run configuration shared by the game and UI; test-friendly overrides keep simulations deterministic.</summary>
    public sealed class PacManGameOptions
    {
        /// <summary>
        /// The classic arcade
        /// </summary>
        public GameMode Mode = GameMode.ClassicArcade;
        /// <summary>
        /// The classic
        /// </summary>
        public MazeVariant Variant = MazeVariant.Classic;
        /// <summary>
        /// The normal
        /// </summary>
        public DifficultyPreset Difficulty = DifficultyPreset.Normal;
        /// <summary>
        /// The challenge
        /// </summary>
        public GhostChallengeDefinition Challenge;
        /// <summary>
        /// The starting lives
        /// </summary>
        public int StartingLives = 3;
        /// <summary>
        /// The starting level
        /// </summary>
        public int StartingLevel = 1;
        /// <summary>
        /// The ready delay
        /// </summary>
        public double ReadyDelay = 1.6;
        /// <summary>
        /// The enable ghosts
        /// </summary>
        public bool EnableGhosts = true;
        /// <summary>
        /// The active ghost mask
        /// </summary>
        public int ActiveGhostMask = 15;
        /// <summary>
        /// The time attack seconds
        /// </summary>
        public int TimeAttackSeconds = 120;
        /// <summary>
        /// The default clyde distance
        /// </summary>
        public double ClydeDistance = GhostAI.DefaultClydeDistance;
        /// <summary>
        /// The scatter chase phases override
        /// </summary>
        public double[] ScatterChasePhasesOverride;
        /// <summary>
        /// The frightened seconds override
        /// </summary>
        public double? FrightenedSecondsOverride;
        /// <summary>
        /// The release delays override
        /// </summary>
        public double[] ReleaseDelaysOverride;
        /// <summary>
        /// The fruit thresholds override
        /// </summary>
        public int[] FruitThresholdsOverride;
        /// <summary>
        /// The fruit duration seconds
        /// </summary>
        public double FruitDurationSeconds = 9.0;
        /// <summary>
        /// The extra life at override
        /// </summary>
        public int ExtraLifeAtOverride = 0;
    }
}
