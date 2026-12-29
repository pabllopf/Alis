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
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Description = string.Empty;
        public int GoalLines;
        public int MaxPieces;
        public int TargetTSpins;
        public int TargetConsecutiveTetrises;
        public bool NoHold;
        public int StartLevel = 1;
        public double GravityScale = 1.0;
        public bool LevelProgression = false;
        public TetrominoType[] FixedSequence;
        public string RewardText = string.Empty;

        public string ObjectiveText()
        {
            if (!string.IsNullOrEmpty(RewardText)) return RewardText;
            if (GoalLines > 0) return "Clear " + GoalLines + " lines.";
            if (TargetTSpins > 0) return "Perform " + TargetTSpins + " T-Spins.";
            if (TargetConsecutiveTetrises > 0) return "Land " + TargetConsecutiveTetrises + " consecutive Tetrises.";
            return Description;
        }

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

        public TetrisGameOptions CreateOptions()
        {
            TetrisGameOptions o = TetrisModeCatalog.CreateOptions(GameMode.Challenge);
            ApplyToOptions(o);
            return o;
        }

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

    public sealed class ChallengeProgress
    {
        public bool Completed;
        public int Attempts;
        public int BestScore;
        public int BestLines;
        public int BestPieces;
        public double BestTimeSeconds;
        public DateTime CompletedUtc;
    }

    public static class TetrisChallengeCatalog
    {
        public static readonly IReadOnlyList<TetrisChallengeDefinition> All = Build();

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

        public static TetrisChallengeDefinition Find(string id)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].Id == id) return All[i];
            return null;
        }
    }
}
