// --------------------------------------------------------------------------
//  File:ChallengeCatalog.cs
//  Alis: TETRIS BLOCK MASTER - verifiable challenge definitions and progress
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Tetris
{
    /// <summary>A challenge is a normal game run plus verifiable completion/failure conditions evaluated by the engine.</summary>
    public sealed class TetrisChallengeDefinition
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The goal lines
        /// </summary>
        public int GoalLines;
        /// <summary>
        /// The max pieces
        /// </summary>
        public int MaxPieces;
        /// <summary>
        /// The target spins
        /// </summary>
        public int TargetTSpins;
        /// <summary>
        /// The target consecutive tetrises
        /// </summary>
        public int TargetConsecutiveTetrises;
        /// <summary>
        /// The no hold
        /// </summary>
        public bool NoHold;
        /// <summary>
        /// The start level
        /// </summary>
        public int StartLevel = 1;
        /// <summary>
        /// The gravity scale
        /// </summary>
        public double GravityScale = 1.0;
        /// <summary>
        /// The level progression
        /// </summary>
        public bool LevelProgression = false;
        /// <summary>
        /// The fixed sequence
        /// </summary>
        public TetrominoType[] FixedSequence;
        /// <summary>
        /// The empty
        /// </summary>
        public string RewardText = string.Empty;

        /// <summary>
        /// Objectives the text
        /// </summary>
        /// <returns>The description</returns>
        public string ObjectiveText()
        {
            if (!string.IsNullOrEmpty(RewardText)) return RewardText;
            if (GoalLines > 0) return "Clear " + GoalLines + " lines.";
            if (TargetTSpins > 0) return "Perform " + TargetTSpins + " T-Spins.";
            if (TargetConsecutiveTetrises > 0) return "Land " + TargetConsecutiveTetrises + " consecutive Tetrises.";
            return Description;
        }

        /// <summary>
        /// Clones this instance
        /// </summary>
        /// <returns>The tetris challenge definition</returns>
        public TetrisChallengeDefinition Clone()
        {
            return new TetrisChallengeDefinition
            {
                Id = Id, Name = Name, Description = Description, GoalLines = GoalLines, MaxPieces = MaxPieces,
                TargetTSpins = TargetTSpins, TargetConsecutiveTetrises = TargetConsecutiveTetrises, NoHold = NoHold,
                StartLevel = StartLevel, GravityScale = GravityScale, LevelProgression = LevelProgression,
                FixedSequence = FixedSequence != null ? (TetrominoType[])FixedSequence.Clone() : null,
                RewardText = RewardText
            };
        }

        /// <summary>
        /// Creates the options
        /// </summary>
        /// <returns>The </returns>
        public TetrisGameOptions CreateOptions()
        {
            TetrisGameOptions o = TetrisModeCatalog.CreateOptions(GameMode.Challenge);
            ApplyToOptions(o);
            return o;
        }

        /// <summary>
        /// Applies the to options using the specified o
        /// </summary>
        /// <param name="o">The </param>
        public void ApplyToOptions(TetrisGameOptions o)
        {
            if (o == null) return;
            o.Mode = GameMode.Challenge;
            o.Challenge = Clone();
            o.StartLevel = Math.Max(1, StartLevel);
            o.GravityScale = Math.Max(0.05, GravityScale);
            o.LevelProgression = LevelProgression;
            o.GoalLines = Math.Max(0, GoalLines);
            o.PieceLimit = Math.Max(0, MaxPieces);
            o.FixedPieceSequence = FixedSequence != null ? (TetrominoType[])FixedSequence.Clone() : null;
            o.HoldEnabled = true;
            o.GhostEnabled = true;
        }
    }

    /// <summary>
    /// The challenge progress class
    /// </summary>
    public sealed class ChallengeProgress
    {
        /// <summary>
        /// The completed
        /// </summary>
        public bool Completed;
        /// <summary>
        /// The attempts
        /// </summary>
        public int Attempts;
        /// <summary>
        /// The best score
        /// </summary>
        public int BestScore;
        /// <summary>
        /// The best lines
        /// </summary>
        public int BestLines;
        /// <summary>
        /// The best pieces
        /// </summary>
        public int BestPieces;
        /// <summary>
        /// The best time seconds
        /// </summary>
        public double BestTimeSeconds;
        /// <summary>
        /// The completed utc
        /// </summary>
        public DateTime CompletedUtc;
    }

    /// <summary>
    /// The tetris challenge catalog class
    /// </summary>
    public static class TetrisChallengeCatalog
    {
        /// <summary>
        /// The build
        /// </summary>
        public static readonly IReadOnlyList<TetrisChallengeDefinition> All = Build();

        /// <summary>
        /// Builds
        /// </summary>
        /// <returns>A read only list of tetris challenge definition</returns>
        private static IReadOnlyList<TetrisChallengeDefinition> Build()
        {
            return new List<TetrisChallengeDefinition>
            {
                new TetrisChallengeDefinition
                {
                    Id = "no_hold_ten", Name = "Clean Hands", Description = "Clear ten lines without touching HOLD. Using HOLD fails the challenge immediately.",
                    GoalLines = 10, NoHold = true, StartLevel = 1, LevelProgression = true,
                    RewardText = "Clear 10 lines without using HOLD."
                },
                new TetrisChallengeDefinition
                {
                    Id = "triple_tetris", Name = "Triple Tetris", Description = "Land three Tetris line clears back-to-back. Any single, double or triple resets the streak.",
                    TargetConsecutiveTetrises = 3, StartLevel = 1, LevelProgression = true,
                    RewardText = "Land 3 consecutive Tetrises (other line clears reset the streak)."
                },
                new TetrisChallengeDefinition
                {
                    Id = "efficient_sprint", Name = "Efficient Sprint", Description = "Complete forty lines using at most one hundred and forty pieces.",
                    GoalLines = 40, MaxPieces = 140, StartLevel = 1, LevelProgression = false,
                    RewardText = "Clear 40 lines with at most 140 pieces."
                },
                new TetrisChallengeDefinition
                {
                    Id = "spin_doctor", Name = "Spin Doctor", Description = "Perform three T-Spins. Mini and full T-Spins both count, with or without a line clear.",
                    TargetTSpins = 3, StartLevel = 1, LevelProgression = true,
                    RewardText = "Perform 3 T-Spins (Mini or full)."
                },
                new TetrisChallengeDefinition
                {
                    Id = "gravity_gauntlet", Name = "Gravity Gauntlet", Description = "Clear ten lines while the board is already falling at level twelve speed.",
                    GoalLines = 10, StartLevel = 12, LevelProgression = false,
                    RewardText = "Clear 10 lines at fixed level-12 gravity."
                },
                new TetrisChallengeDefinition
                {
                    Id = "lucky_seven", Name = "Lucky Seven", Description = "Clear ten lines with the generator locked to the repeating sequence I, O, T, S, Z, J, L.",
                    GoalLines = 10, StartLevel = 1, LevelProgression = true,
                    FixedSequence = new[] { TetrominoType.I, TetrominoType.O, TetrominoType.T, TetrominoType.S, TetrominoType.Z, TetrominoType.J, TetrominoType.L },
                    RewardText = "Clear 10 lines with the fixed I-O-T-S-Z-J-L cycle."
                }
            };
        }

        /// <summary>
        /// Finds the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The tetris challenge definition</returns>
        public static TetrisChallengeDefinition Find(string id)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].Id == id) return All[i];
            return null;
        }
    }
}
