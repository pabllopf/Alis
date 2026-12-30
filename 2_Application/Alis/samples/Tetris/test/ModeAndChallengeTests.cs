using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Sample.Tetris;
using Xunit;

namespace Alis.Sample.Tetris.Tests
{
    /// <summary>
    /// The mode and challenge tests class
    /// </summary>
    public sealed class ModeAndChallengeTests
    {
        /// <summary>
        /// Collects the game
        /// </summary>
        /// <param name="game">The game</param>
        /// <returns>The events</returns>
        private static List<GameEvent> Collect(TetrisGame game)
        {
            List<GameEvent> events = new List<GameEvent>();
            game.DrainEvents(events);
            return events;
        }

        /// <summary>
        /// Tests that mode catalog defines faithful rules for every mode
        /// </summary>
        [Fact]
        public void ModeCatalog_DefinesFaithfulRulesForEveryMode()
        {
            TetrisGameOptions marathon = TetrisModeCatalog.CreateOptions(GameMode.Marathon, 7);
            Assert.Equal(GameMode.Marathon, marathon.Mode);
            Assert.Equal(7, marathon.StartLevel);
            Assert.Equal(10, marathon.LinesPerLevel);
            Assert.True(marathon.LevelProgression);
            Assert.Equal(0, marathon.GoalLines);
            Assert.Equal(0.0, marathon.TimeLimitSeconds);
            Assert.True(marathon.HoldEnabled);
            Assert.True(marathon.GhostEnabled);
            Assert.Equal(ScoringStyle.Modern, marathon.Scoring);
            Assert.Equal(RotationRule.SRS, marathon.Rotation);
            Assert.Equal(0.5, marathon.LockDelay);

            TetrisGameOptions sprint = TetrisModeCatalog.CreateOptions(GameMode.Sprint40);
            Assert.Equal(40, sprint.GoalLines);
            Assert.False(sprint.LevelProgression);
            Assert.Equal(1, sprint.StartLevel);
            Assert.Equal(0.0, sprint.TimeLimitSeconds);

            TetrisGameOptions ultra = TetrisModeCatalog.CreateOptions(GameMode.Ultra, 4);
            Assert.Equal(120.0, ultra.TimeLimitSeconds);
            Assert.Equal(4, ultra.StartLevel);

            TetrisGameOptions survival = TetrisModeCatalog.CreateOptions(GameMode.Survival);
            Assert.True(survival.StartLevel >= 8);
            Assert.Equal(5, survival.LinesPerLevel);
            Assert.True(survival.LevelProgression);

            TetrisGameOptions master = TetrisModeCatalog.CreateOptions(GameMode.Master);
            Assert.True(master.StartLevel >= 10);
            Assert.True(master.GravityScale < 1.0);
            Assert.True(master.LockDelay < marathon.LockDelay);
            Assert.True(master.MaxLockResets < marathon.MaxLockResets);
            Assert.True(master.LinesPerLevel < marathon.LinesPerLevel);
            Assert.True(master.NextCount <= 5);

            TetrisGameOptions custom = TetrisModeCatalog.CreateOptions(GameMode.Custom, 5);
            Assert.Equal(GameMode.Custom, custom.Mode);
            Assert.Equal(5, custom.StartLevel);

            TetrisGame survivalGame = TetrisGame.Create(survival);
            TetrisGame marathonGame = TetrisGame.Create(marathon);
            TetrisGame masterGame = TetrisGame.Create(master);
            TetrisGame marathonAtTen = TetrisGame.Create(TetrisModeCatalog.CreateOptions(GameMode.Marathon, 10));
            Assert.True(survivalGame.GravitySeconds < TetrisGame.Create(TetrisModeCatalog.CreateOptions(GameMode.Marathon, 1)).GravitySeconds);
            Assert.True(masterGame.GravitySeconds < marathonAtTen.GravitySeconds);
            Assert.Equal(8, survivalGame.StartLevel);
            Assert.Equal(10, masterGame.Level);
        }

        /// <summary>
        /// Tests that ultra ends at time limit and records expired result
        /// </summary>
        [Fact]
        public void Ultra_EndsAtTimeLimitAndRecordsExpiredResult()
        {
            TetrisGameOptions options = TetrisModeCatalog.CreateOptions(GameMode.Ultra);
            options.TimeLimitSeconds = 0.25;
            options.Seed = 1;
            TetrisGame game = TetrisGame.Create(options);
            Assert.True(game.HasTimeLimit);
            Assert.Equal(0.25, game.TimeRemaining, 9);
            game.Update(0.2);
            Assert.Equal(TetrisGameState.Playing, game.State);
            Assert.Equal(0.05, game.TimeRemaining, 9);
            game.Update(0.1);
            Assert.Equal(TetrisGameState.Completed, game.State);
            Assert.True(game.GameEnded);
            Assert.True(game.TimeExpired);
            Assert.True(game.CompletedSuccessfully);
            Assert.Equal(0.0, game.TimeRemaining, 9);
            Assert.Equal(0.3, game.ElapsedTime, 9);
            TetrisRunResult result = game.CreateResult();
            Assert.True(result.Completed);
            Assert.True(result.TimeExpired);
            Assert.Equal(GameMode.Ultra, result.Mode);
            Assert.Contains(Collect(game), e => e.Type == GameEventType.Completed);
            double elapsed = game.ElapsedTime;
            game.Update(10.0);
            Assert.Equal(elapsed, game.ElapsedTime);
        }

        /// <summary>
        /// Tests that sprint 40 completes at goal without level progression
        /// </summary>
        [Fact]
        public void Sprint40_CompletesAtGoalWithoutLevelProgression()
        {
            TetrisGameOptions options = TetrisModeCatalog.CreateOptions(GameMode.Sprint40);
            options.FixedPieceSequence = new[] { TetrominoType.I, TetrominoType.I, TetrominoType.I };
            TetrisGame game = TetrisGame.Create(options);
            TestSupport.SetupDoubleLine(game);
            game.ForceLock();
            Assert.Equal(2, game.LinesCleared);
            Assert.Equal(1, game.Level);
            Assert.Equal(TetrisGameState.Playing, game.State);
            Assert.Equal(300, game.Score);

            // Reach the configured 40-line goal with a second double plus a synthetic sprint goal override below.
            TetrisGameOptions shortSprint = options.Clone();
            shortSprint.GoalLines = 2;
            TetrisGame shortGame = TetrisGame.Create(shortSprint);
            TestSupport.SetupDoubleLine(shortGame);
            shortGame.ForceLock();
            Assert.Equal(2, shortGame.LinesCleared);
            Assert.Equal(TetrisGameState.Completed, shortGame.State);
            Assert.True(shortGame.CompletedSuccessfully);
            Assert.True(shortGame.CreateResult().Completed);
            Assert.Equal(1, shortGame.Level);
            Assert.Equal(300, shortGame.Score);
            Assert.Contains(Collect(shortGame), e => e.Type == GameEventType.Completed);
        }

        /// <summary>
        /// Tests that custom applies user rules to the same core engine
        /// </summary>
        [Fact]
        public void Custom_AppliesUserRulesToTheSameCoreEngine()
        {
            TetrisGameOptions options = TetrisModeCatalog.CreateOptions(GameMode.Custom);
            options.StartLevel = 3;
            options.GoalLines = 2;
            options.LinesPerLevel = 1;
            options.LevelProgression = true;
            options.HoldEnabled = false;
            options.GhostEnabled = false;
            options.Scoring = ScoringStyle.Classic;
            options.Rotation = RotationRule.Simple;
            options.HardDropScorePerCell = 4;
            options.Seed = 77;
            TetrisGame game = TetrisGame.Create(options);
            Assert.False(game.Hold());
            Assert.Null(game.HoldPiece);
            Assert.False(game.HoldEnabled);
            Assert.False(game.Options.GhostEnabled);
            Assert.Equal(RotationRule.Simple, game.Options.Rotation);
            Assert.Equal(3, game.Level);

            TestSupport.SetupDoubleLine(game);
            game.ForceLock();
            Assert.Equal(2, game.LinesCleared);
            Assert.Equal(5, game.Level); // start 3 + 2 lines / 1 line per level
            Assert.Equal(900, game.Score); // 300 x level 3 (level for the locking piece)
            Assert.Equal(TetrisGameState.Completed, game.State);
            Assert.True(game.CompletedSuccessfully);
            Assert.True(game.CreateResult().Completed);
        }

        /// <summary>
        /// Tests that challenge catalog has six verifiable definitions with real rule options
        /// </summary>
        [Fact]
        public void ChallengeCatalog_HasSixVerifiableDefinitionsWithRealRuleOptions()
        {
            Assert.Equal(6, TetrisChallengeCatalog.All.Count);
            Assert.Equal(6, TetrisChallengeCatalog.All.Select(c => c.Id).Distinct().Count());
            string[] expected = { "no_hold_ten", "triple_tetris", "efficient_sprint", "spin_doctor", "gravity_gauntlet", "lucky_seven" };
            foreach (string id in expected) Assert.NotNull(TetrisChallengeCatalog.Find(id));
            Assert.Null(TetrisChallengeCatalog.Find("missing"));
            foreach (TetrisChallengeDefinition def in TetrisChallengeCatalog.All)
            {
                Assert.False(string.IsNullOrWhiteSpace(def.Name));
                Assert.False(string.IsNullOrWhiteSpace(def.Description));
                Assert.False(string.IsNullOrWhiteSpace(def.ObjectiveText()));
                TetrisGameOptions options = def.CreateOptions();
                Assert.Equal(GameMode.Challenge, options.Mode);
                Assert.NotNull(options.Challenge);
                Assert.Equal(def.Id, options.Challenge.Id);
                Assert.NotSame(def, options.Challenge);
                Assert.True(options.GoalLines > 0 || def.TargetTSpins > 0 || def.TargetConsecutiveTetrises > 0 || def.MaxPieces > 0);
            }
            TetrisChallengeDefinition efficient = TetrisChallengeCatalog.Find("efficient_sprint");
            Assert.Equal(40, efficient.GoalLines);
            Assert.Equal(140, efficient.MaxPieces);
            TetrisChallengeDefinition gauntlet = TetrisChallengeCatalog.Find("gravity_gauntlet");
            TetrisGameOptions gauntletOptions = gauntlet.CreateOptions();
            Assert.Equal(12, gauntletOptions.StartLevel);
            Assert.False(gauntletOptions.LevelProgression);
            Assert.Equal(10, gauntletOptions.GoalLines);
        }

        /// <summary>
        /// Tests that challenge no hold fails immediately when hold is used
        /// </summary>
        [Fact]
        public void Challenge_NoHoldFailsImmediatelyWhenHoldIsUsed()
        {
            TetrisChallengeDefinition def = TetrisChallengeCatalog.Find("no_hold_ten");
            TetrisGame game = TetrisGame.Create(def.CreateOptions());
            Assert.Equal(GameMode.Challenge, game.Options.Mode);
            Assert.Equal(TetrisGameState.Playing, game.State);
            Assert.False(game.Hold()); // touching HOLD breaks the challenge
            Assert.Equal(1, game.HoldUses);
            Assert.Equal(TetrisGameState.Completed, game.State);
            Assert.True(game.ChallengeFailed);
            Assert.False(game.ChallengeWon);
            Assert.False(game.CompletedSuccessfully);
            TetrisRunResult result = game.CreateResult();
            Assert.True(result.ChallengeFailed);
            Assert.False(result.Completed);
            Assert.False(result.ChallengeWon);
            Assert.Equal("no_hold_ten", result.ChallengeId);
            Assert.Contains(Collect(game), e => e.Type == GameEventType.Completed);
        }

        /// <summary>
        /// Tests that challenge spin doctor completes after three real t spins
        /// </summary>
        [Fact]
        public void Challenge_SpinDoctorCompletesAfterThreeRealTSpins()
        {
            TetrisChallengeDefinition def = TetrisChallengeCatalog.Find("spin_doctor");
            TetrisGame game = TetrisGame.Create(def.CreateOptions());
            for (int i = 1; i <= 3; i++)
            {
                TestSupport.SetupTSpinMiniNoLine(game);
                game.ForceLock();
                Assert.Equal(i, game.TSpinsTotal);
                if (i < 3)
                {
                    Assert.Equal(TetrisGameState.Playing, game.State);
                    Assert.False(game.ChallengeFailed);
                }
            }
            Assert.Equal(TetrisGameState.Completed, game.State);
            Assert.True(game.ChallengeWon);
            Assert.True(game.CompletedSuccessfully);
            Assert.False(game.ChallengeFailed);
            Assert.Equal(300, game.Score);
            Assert.Equal(3, game.TSpinMinis);
            TetrisRunResult result = game.CreateResult();
            Assert.True(result.ChallengeWon);
            Assert.True(result.Completed);
            Assert.Equal("spin_doctor", result.ChallengeId);
            Assert.Equal(3, result.TSpins);
        }

        /// <summary>
        /// Tests that challenge efficient sprint completes at forty lines and fails when piece budget is exceeded
        /// </summary>
        [Fact]
        public void Challenge_EfficientSprintCompletesAtFortyLinesAndFailsWhenPieceBudgetIsExceeded()
        {
            TetrisChallengeDefinition def = TetrisChallengeCatalog.Find("efficient_sprint");
            TetrisGame winner = TetrisGame.Create(def.CreateOptions());
            for (int i = 0; i < 10; i++)
            {
                TestSupport.SetupTetris(winner);
                winner.ForceLock();
            }
            Assert.Equal(40, winner.LinesCleared);
            Assert.Equal(10, winner.PiecesUsed);
            Assert.Equal(TetrisGameState.Completed, winner.State);
            Assert.True(winner.ChallengeWon);
            Assert.True(winner.CompletedSuccessfully);
            Assert.Equal(1, winner.Level); // level progression disabled for this sprint challenge

            TetrisGame loser = TetrisGame.Create(def.CreateOptions());
            for (int i = 0; i < 140; i++)
            {
                loser.SetCurrentPiece(TetrominoType.O, 3, 18, RotationState.Spawn);
                loser.ForceLock();
                Assert.Equal(TetrisGameState.Playing, loser.State);
            }
            loser.SetCurrentPiece(TetrominoType.O, 3, 18, RotationState.Spawn);
            loser.ForceLock();
            Assert.Equal(141, loser.PiecesUsed);
            Assert.Equal(TetrisGameState.Completed, loser.State);
            Assert.True(loser.ChallengeFailed);
            Assert.False(loser.ChallengeWon);
            Assert.False(loser.CompletedSuccessfully);
        }

        /// <summary>
        /// Tests that challenge triple tetris requires three consecutive tetrises and resets on other line clears
        /// </summary>
        [Fact]
        public void Challenge_TripleTetrisRequiresThreeConsecutiveTetrisesAndResetsOnOtherLineClears()
        {
            TetrisChallengeDefinition def = TetrisChallengeCatalog.Find("triple_tetris");
            TetrisGame game = TetrisGame.Create(def.CreateOptions());
            TestSupport.SetupTetris(game); game.ForceLock();
            TestSupport.SetupTetris(game); game.ForceLock();
            Assert.Equal(2, game.ConsecutiveTetrises);
            Assert.Equal(TetrisGameState.Playing, game.State);
            TestSupport.SetupSingleLine(game); game.ForceLock();
            Assert.Equal(0, game.ConsecutiveTetrises);
            Assert.Equal(2, game.MaxConsecutiveTetrises);
            Assert.Equal(TetrisGameState.Playing, game.State); // non-Tetris clear broke the streak
            TestSupport.SetupTetris(game); game.ForceLock();
            Assert.Equal(1, game.ConsecutiveTetrises);
            Assert.Equal(TetrisGameState.Playing, game.State);
            TestSupport.SetupTetris(game); game.ForceLock();
            Assert.Equal(TetrisGameState.Playing, game.State);
            TestSupport.SetupTetris(game); game.ForceLock();
            Assert.Equal(TetrisGameState.Completed, game.State);
            Assert.True(game.ChallengeWon);
            Assert.Equal(3, game.MaxConsecutiveTetrises);
            Assert.Equal(21, game.LinesCleared); // 8 lines from the opening Tetrises + 1 single + 12 from the winning streak
        }

        /// <summary>
        /// Tests that challenge gravity gauntlet runs at fixed level twelve and completes at ten lines
        /// </summary>
        [Fact]
        public void Challenge_GravityGauntletRunsAtFixedLevelTwelveAndCompletesAtTenLines()
        {
            TetrisChallengeDefinition def = TetrisChallengeCatalog.Find("gravity_gauntlet");
            TetrisGame game = TetrisGame.Create(def.CreateOptions());
            Assert.Equal(12, game.Level);
            Assert.Equal(12, game.StartLevel);
            Assert.Equal(GravityTable.GetSeconds(12, game.Options.GravityScale), game.GravitySeconds, 9);
            Assert.True(game.GravitySeconds < 0.05);
            TestSupport.SetupTetris(game); game.ForceLock();
            TestSupport.SetupTetris(game); game.ForceLock();
            Assert.Equal(TetrisGameState.Playing, game.State);
            TestSupport.SetupTetris(game); game.ForceLock();
            Assert.Equal(12, game.LinesCleared);
            Assert.Equal(12, game.Level);
            Assert.Equal(TetrisGameState.Completed, game.State);
            Assert.True(game.ChallengeWon);
        }

        /// <summary>
        /// Tests that challenge lucky seven uses deterministic seven piece sequence
        /// </summary>
        [Fact]
        public void Challenge_LuckySevenUsesDeterministicSevenPieceSequence()
        {
            TetrisChallengeDefinition def = TetrisChallengeCatalog.Find("lucky_seven");
            TetrisGame game = TetrisGame.Create(def.CreateOptions());
            Assert.Equal(TetrominoType.I, game.Current.Type);
            TetrominoType[] expected = { TetrominoType.O, TetrominoType.T, TetrominoType.S, TetrominoType.Z, TetrominoType.J };
            for (int i = 0; i < expected.Length; i++) Assert.Equal(expected[i], game.NextPreview[i]);
            game.HardDrop(); // locks I, spawns O
            Assert.Equal(TetrominoType.O, game.Current.Type);
            Assert.Equal(TetrominoType.T, game.NextPreview[0]);
            Assert.Equal(GameMode.Challenge, game.Options.Mode);
            Assert.False(game.ChallengeFailed);

            // Reaching ten lines completes the challenge just like any other line-based challenge.
            for (int i = 0; i < 3; i++)
            {
                TestSupport.SetupTetris(game);
                game.ForceLock();
            }
            Assert.Equal(12, game.LinesCleared);
            Assert.Equal(TetrisGameState.Completed, game.State);
            Assert.True(game.ChallengeWon);
        }
    }
}
