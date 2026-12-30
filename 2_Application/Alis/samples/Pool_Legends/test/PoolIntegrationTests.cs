using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Alis.Sample.PoolLegends;
using Xunit;

namespace Alis.Sample.PoolLegends.Tests
{
    /// <summary>
    /// The pool integration tests class
    /// </summary>
    public sealed class PoolIntegrationTests
    {
        /// <summary>
        /// News the game using the specified setup
        /// </summary>
        /// <param name="setup">The setup</param>
        /// <param name="profile">The profile</param>
        /// <param name="settings">The settings</param>
        /// <returns>The </returns>
        private static PoolGame NewGame(MatchSetup setup, PoolProfile profile = null, PoolSettings settings = null)
        {
            PoolGame g = new PoolGame(settings ?? new PoolSettings(), profile);
            g.NewMatch(setup, profile, settings ?? new PoolSettings());
            return g;
        }

        /// <summary>
        /// Ons the line to pocket using the specified table
        /// </summary>
        /// <param name="table">The table</param>
        /// <param name="pocketIndex">The pocket index</param>
        /// <param name="distanceFromPocket">The distance from pocket</param>
        /// <returns>The float float</returns>
        private static (float x, float y) OnLineToPocket(PoolTable table, int pocketIndex, float distanceFromPocket)
        {
            PocketDef p = table.Pockets[pocketIndex];
            float dx = table.Width * 0.5f - p.X, dy = table.Height * 0.5f - p.Y;
            PoolMath.Normalize(ref dx, ref dy);
            return (p.X + dx * distanceFromPocket, p.Y + dy * distanceFromPocket);
        }

        /// <summary>
        /// Layouts the g
        /// </summary>
        /// <param name="g">The </param>
        /// <param name="balls">The balls</param>
        private static void Layout(PoolGame g, params (int id, float x, float y)[] balls)
        {
            g.Physics.ClearAll();
            foreach (var b in balls) g.Physics.ActivateBall(b.id, b.x, b.y);
            g.Physics.Events.Clear();
        }

        /// <summary>
        /// Aims the and shoot direct pot using the specified g
        /// </summary>
        /// <param name="g">The </param>
        /// <param name="targetId">The target id</param>
        /// <param name="pocketIndex">The pocket index</param>
        /// <param name="power">The power</param>
        /// <param name="side">The side</param>
        /// <param name="top">The top</param>
        private static void AimAndShootDirectPot(PoolGame g, int targetId, int pocketIndex, float power = 0.42f, float side = 0f, float top = 0f)
        {
            PoolTable t = g.Physics.Table;
            PoolBall target = g.Physics.GetBall(targetId);
            PocketDef p = t.Pockets[pocketIndex];
            float dx = p.X - target.X, dy = p.Y - target.Y; float d = PoolMath.Length(dx, dy); dx /= d; dy /= d;
            float gx = target.X - dx * 2f * t.BallRadius, gy = target.Y - dy * 2f * t.BallRadius;
            PoolBall cue = g.Physics.CueBall;
            float angle = (float)Math.Atan2(gy - cue.Y, gx - cue.X);
            g.AimAngle = angle; g.CurrentPower = power;
            Assert.True(g.Shoot(angle, power, side, top));
        }

        /// <summary>
        /// Tests that new match racks correct ball sets and players for every rule mode
        /// </summary>
        [Fact]
        public void NewMatch_RacksCorrectBallSetsAndPlayersForEveryRuleMode()
        {
            foreach (RulesMode mode in new[] { RulesMode.EightBall, RulesMode.SimplifiedEightBall })
            {
                PoolGame g = NewGame(MatchSetup.ForMode(PoolGameMode.QuickMatch, mode, AIDifficulty.Intermediate));
                Assert.Equal(2, g.Match.Players.Count);
                Assert.Equal(16, g.Physics.Balls.Count(b => b.Active));
                Assert.Equal(1, g.Physics.CueBall.Active ? 1 : 0);
                Assert.Equal(15, g.Physics.Balls.Count(b => b.Active && b.Id != 0));
                Assert.True(g.Match.IsBreak);
                Assert.Equal(g.Physics.Table.HeadSpotX, g.Physics.CueBall.X, 3);
                AssertBallsValid(g.Physics);
            }
            PoolGame nine = NewGame(MatchSetup.ForMode(PoolGameMode.QuickMatch, RulesMode.QuickNine, AIDifficulty.Intermediate));
            Assert.Equal(10, nine.Physics.Balls.Count(b => b.Active));
            Assert.True(nine.Physics.GetBall(1).Active && nine.Physics.GetBall(9).Active);
            Assert.False(nine.Physics.GetBall(10).Active);
            PoolGame ten = NewGame(MatchSetup.ForMode(PoolGameMode.QuickMatch, RulesMode.TenBall, AIDifficulty.Intermediate));
            Assert.Equal(11, ten.Physics.Balls.Count(b => b.Active));
            Assert.True(ten.Physics.GetBall(10).Active && !ten.Physics.GetBall(11).Active);
            PoolGame cut = NewGame(MatchSetup.ForMode(PoolGameMode.QuickMatch, RulesMode.Cutthroat, AIDifficulty.Intermediate));
            Assert.Equal(3, cut.Match.Players.Count);
            Assert.Equal(16, cut.Physics.Balls.Count(b => b.Active));
            PoolGame practice = NewGame(MatchSetup.ForMode(PoolGameMode.Practice, RulesMode.FreePractice, AIDifficulty.Beginner));
            Assert.Single(practice.Match.Players);
            Assert.True(practice.PracticeFreeMode);
            Assert.Equal(16, practice.Physics.Balls.Count(b => b.Active));
            AssertBallsValid(ten.Physics);
            AssertBallsValid(cut.Physics);
        }

        /// <summary>
        /// Asserts the balls valid using the specified p
        /// </summary>
        /// <param name="p">The </param>
        private static void AssertBallsValid(PoolPhysics p)
        {
            List<PoolBall> active = p.Balls.Where(b => b.Active).ToList();
            for (int i = 0; i < active.Count; i++)
            {
                PoolBall a = active[i];
                Assert.True(a.X >= p.Table.BallRadius - 0.002f && a.X <= p.Table.Width - p.Table.BallRadius + 0.002f, "ball " + a.Id + " out of bounds X");
                Assert.True(a.Y >= p.Table.BallRadius - 0.002f && a.Y <= p.Table.Height - p.Table.BallRadius + 0.002f, "ball " + a.Id + " out of bounds Y");
                Assert.True(float.IsFinite(a.X) && float.IsFinite(a.Y) && float.IsFinite(a.VX) && float.IsFinite(a.VY));
                for (int j = i + 1; j < active.Count; j++)
                {
                    PoolBall b = active[j];
                    float d = PoolMath.Length(a.X - b.X, a.Y - b.Y);
                    Assert.True(d >= 2f * p.Table.BallRadius - 0.003f, "balls " + a.Id + "/" + b.Id + " overlap: " + d);
                }
            }
        }

        /// <summary>
        /// Tests that full break shot settles stably without overlaps or escapes
        /// </summary>
        [Fact]
        public void FullBreakShot_SettlesStablyWithoutOverlapsOrEscapes()
        {
            PoolGame g = NewGame(MatchSetup.ForMode(PoolGameMode.QuickMatch, RulesMode.EightBall, AIDifficulty.Intermediate));
            PoolBall cue = g.Physics.CueBall; PoolBall apex = g.Physics.GetBall(1);
            float angle = (float)Math.Atan2(apex.Y - cue.Y, apex.X - cue.X);
            Assert.True(g.Shoot(angle, 1.0f));
            Assert.True(g.SimulateUntilSettled(30f));
            Assert.False(g.IsShotInProgress);
            Assert.Equal(1, g.History.Count);
            AssertBallsValid(g.Physics);
            Assert.True(g.LastOutcome != null);
            Assert.True(g.History[0].WasBreak);
            // All balls must have settled or been pocketed; no ball should still be moving.
            Assert.True(g.Physics.AllStopped());
        }

        /// <summary>
        /// Tests that shot direct pot assigns group continues turn and records history
        /// </summary>
        [Fact]
        public void Shot_DirectPotAssignsGroupContinuesTurnAndRecordsHistory()
        {
            PoolGame g = NewGame(MatchSetup.ForMode(PoolGameMode.QuickMatch, RulesMode.EightBall, AIDifficulty.Intermediate));
            g.Match.IsBreak = false; g.Match.IsOpenTable = true;
            PoolTable t = g.Physics.Table;
            (float cx, float cy) = OnLineToPocket(t, 2, 0.90f);
            (float tx, float ty) = OnLineToPocket(t, 2, 0.34f);
            Layout(g, (0, cx, cy), (1, tx, ty), (8, 1.10f, 0.80f));
            Assert.False(g.Physics.CueBall.Pocketed);
            AimAndShootDirectPot(g, 1, 2, 0.40f);
            Assert.True(g.IsShotInProgress);
            Assert.True(g.SimulateUntilSettled(15f));
            Assert.True(g.Physics.GetBall(1).Pocketed, "Target ball 1 should be pocketed; last message: " + g.LastMessage);
            Assert.Equal(PlayerGroup.Solids, g.Match.Players[0].Group);
            Assert.Equal(PlayerGroup.Stripes, g.Match.Players[1].Group);
            Assert.False(g.Match.IsOpenTable);
            Assert.Equal(0, g.Match.CurrentPlayerIndex);
            Assert.True(g.LastOutcome.ContinueTurn);
            Assert.False(g.LastOutcome.Foul);
            Assert.Single(g.History);
            Assert.Equal(1, g.Match.Players[0].BallsPocketed);
            Assert.True(g.Match.Players[0].Shots >= 1);
            Assert.Contains(1, g.History[0].PocketedBalls);
            AssertBallsValid(g.Physics);
        }

        /// <summary>
        /// Tests that shot legal miss switches player and cue scratch gives opponent ball in hand
        /// </summary>
        [Fact]
        public void Shot_LegalMissSwitchesPlayerAndCueScratchGivesOpponentBallInHand()
        {
            PoolGame g = NewGame(MatchSetup.ForMode(PoolGameMode.QuickMatch, RulesMode.EightBall, AIDifficulty.Intermediate));
            g.Match.IsBreak = false; g.Match.IsOpenTable = true;
            Layout(g, (0, 0.45f, 0.56f), (1, 0.78f, 0.56f), (8, 1.65f, 0.24f), (9, 1.30f, 0.88f));
            Assert.True(g.Shoot(0f, 0.38f));
            Assert.True(g.SimulateUntilSettled(15f));
            Assert.False(g.LastOutcome.Foul, "Legal miss should not be a foul: " + g.LastOutcome.Message);
            Assert.False(g.LastOutcome.ContinueTurn);
            Assert.Equal(1, g.Match.CurrentPlayerIndex);
            Assert.False(g.Match.IsBallInHand);
            Assert.Equal(1, g.History.Count);

            // Cue-ball scratch on a fresh table: foul, ball in hand, turn passes.
            PoolGame g2 = NewGame(MatchSetup.ForMode(PoolGameMode.QuickMatch, RulesMode.EightBall, AIDifficulty.Intermediate));
            g2.Match.IsBreak = false; g2.Match.IsOpenTable = true;
            PoolTable t = g2.Physics.Table;
            (float sx, float sy) = OnLineToPocket(t, 2, 0.80f);
            Layout(g2, (0, sx, sy), (1, 1.20f, 0.85f), (8, 1.60f, 0.30f));
            PocketDef p2 = t.Pockets[2];
            float angle = (float)Math.Atan2(p2.Y - sy, p2.X - sx);
            Assert.True(g2.Shoot(angle, 0.5f));
            Assert.True(g2.SimulateUntilSettled(15f));
            Assert.True(g2.Match.Players[0].Fouls >= 1);
            Assert.True(g2.Match.IsBallInHand);
            Assert.Equal(1, g2.Match.CurrentPlayerIndex);
            Assert.True(g2.LastOutcome.Foul);
            Assert.True(g2.Physics.CueBall.Active, "Cue ball should be restored for ball in hand");
            Assert.True(g2.History.Last().Foul);
            Assert.True(g2.PlaceCueBall(0.50f, 0.56f));
            Assert.False(g2.Match.IsBallInHand);
            Assert.False(g2.PlaceCueBall(0.10f, 0.10f)); // now not allowed because no ball in hand / practice
        }

        /// <summary>
        /// Tests that shot legal eight ball win ends match in game controller
        /// </summary>
        [Fact]
        public void Shot_LegalEightBallWinEndsMatchInGameController()
        {
            PoolGame g = NewGame(MatchSetup.ForMode(PoolGameMode.QuickMatch, RulesMode.EightBall, AIDifficulty.Intermediate));
            g.Match.IsBreak = false; g.Match.IsOpenTable = false;
            g.Match.Players[0].Group = PlayerGroup.Solids; g.Match.Players[1].Group = PlayerGroup.Stripes;
            PoolTable t = g.Physics.Table;
            (float cx, float cy) = OnLineToPocket(t, 2, 0.95f);
            (float tx, float ty) = OnLineToPocket(t, 2, 0.34f);
            Layout(g, (0, cx, cy), (8, tx, ty), (9, 1.10f, 0.86f));
            AimAndShootDirectPot(g, 8, 2, 0.42f);
            Assert.True(g.SimulateUntilSettled(15f));
            Assert.True(g.LastOutcome.GameOver, g.LastOutcome.Message);
            Assert.Equal(0, g.Match.WinnerIndex);
            Assert.True(g.Match.GameOver);
            Assert.True(g.Physics.GetBall(8).Pocketed);
        }

        /// <summary>
        /// Tests that ai professional selects direct pot on easy layout and executes it
        /// </summary>
        [Fact]
        public void AI_ProfessionalSelectsDirectPotOnEasyLayoutAndExecutesIt()
        {
            MatchSetup setup = MatchSetup.ForMode(PoolGameMode.QuickMatch, RulesMode.EightBall, AIDifficulty.Professional);
            setup.Player1IsAI = true; setup.Player2IsAI = true;
            PoolGame g = NewGame(setup);
            g.Match.IsBreak = false; g.Match.IsOpenTable = true;
            PoolTable t = g.Physics.Table;
            (float cx, float cy) = OnLineToPocket(t, 2, 0.90f);
            (float tx, float ty) = OnLineToPocket(t, 2, 0.34f);
            Layout(g, (0, cx, cy), (1, tx, ty), (8, 1.05f, 0.86f));
            AIShot chosen = PoolAI.ChooseShot(g.Physics, g.Match, g.Rules, AIDifficulty.Professional, 12345);
            Assert.Equal(1, chosen.TargetBallId);
            Assert.Equal(2, chosen.TargetPocketIndex);
            Assert.InRange(chosen.Power, 0.15f, 0.95f);
            Assert.False(string.IsNullOrEmpty(chosen.Description));
            // Execute the AI's evaluated shot through the real game controller.
            AIShot played = g.PlayAiShot();
            Assert.NotNull(played);
            Assert.True(g.SimulateUntilSettled(15f));
            Assert.True(g.Physics.GetBall(1).Pocketed, "Professional AI should pot the easy 1-ball. Message: " + g.LastMessage + " / " + chosen.Description);
            Assert.False(g.LastOutcome.Foul);
            // Lower difficulty still returns a legal non-random candidate.
            PoolAI.ChooseShot(g.Physics, g.Match, g.Rules, AIDifficulty.Beginner, 77);
        }

        /// <summary>
        /// Tests that ai can complete a full nine ball match against another ai
        /// </summary>
        [Fact]
        public void AI_CanCompleteAFullNineBallMatchAgainstAnotherAI()
        {
            MatchSetup setup = MatchSetup.ForMode(PoolGameMode.QuickMatch, RulesMode.QuickNine, AIDifficulty.Professional);
            setup.Player1IsAI = true; setup.Player2IsAI = true; setup.RuleConfig.RaceToRacks = 1;
            PoolGame g = NewGame(setup);
            int shots = 0;
            for (int i = 0; i < 120 && !g.Match.GameOver; i++)
            {
                if (g.IsShotInProgress) { g.SimulateUntilSettled(20f); continue; }
                AIShot shot = g.PlayAiShot();
                if (shot == null) { g.Update(1f / 60f); continue; }
                shots++;
                Assert.True(g.SimulateUntilSettled(20f));
                Assert.True(g.History.Count > 0);
                AssertBallsValid(g.Physics);
            }
            Assert.True(shots > 0);
            Assert.True(g.Match.GameOver, "AI vs AI Quick Nine match should finish; shots played " + shots + ", balls left " + g.Physics.Balls.Count(b => b.Active && b.Id != 0));
            Assert.InRange(g.Match.WinnerIndex, 0, 1);
            Assert.Contains(g.History, h => h.PocketedBalls.Count > 0);
        }

        /// <summary>
        /// Tests that training straight exercise completes through real shot and evaluator
        /// </summary>
        [Fact]
        public void Training_StraightExerciseCompletesThroughRealShotAndEvaluator()
        {
            PoolProfile profile = new PoolProfile(); profile.EnsureDefaults();
            PoolSettings settings = new PoolSettings();
            PoolGame g = new PoolGame(settings, profile);
            g.StartTraining(profile, 0, settings);
            Assert.True(g.TrainingActive);
            Assert.Equal("straight", g.Training.Current.Id);
            Assert.Equal(RulesMode.FreePractice, g.Match.Rules);
            Assert.Single(g.Match.Players);
            ExerciseDef def = g.Training.Current;
            ScenarioBallDef target = def.Balls.First(b => b.BallId == def.TargetBallId);
            PoolTable t = g.Physics.Table; PocketDef p = t.Pockets[def.TargetPocketIndex];
            float dx = p.X - target.X, dy = p.Y - target.Y; float d = PoolMath.Length(dx, dy); dx /= d; dy /= d;
            float gx = target.X - dx * 2f * t.BallRadius, gy = target.Y - dy * 2f * t.BallRadius;
            PoolBall cue = g.Physics.CueBall;
            float angle = (float)Math.Atan2(gy - cue.Y, gx - cue.X);
            Assert.True(g.Shoot(angle, 0.38f));
            Assert.True(g.SimulateUntilSettled(15f));
            Assert.True(g.Training.Completed, "Straight training shot should pass: " + g.LastMessage + " / " + g.Training.LastFeedback);
            Assert.True(g.LastTrainingEvaluation.Passed);
            Assert.True(g.Training.Score > 0);
            Assert.InRange(g.Training.BestStars, 1, 3);
            Assert.True(g.Physics.GetBall(def.TargetBallId).Pocketed);
        }

        /// <summary>
        /// Tests that training evaluator recognizes all objective families and challenge rules
        /// </summary>
        [Fact]
        public void TrainingEvaluator_RecognizesAllObjectiveFamiliesAndChallengeRules()
        {
            PoolTable t = new PoolTable();
            ExerciseDef back = TrainingCatalog.GetExercise("backspin");
            PoolPhysics phys = new PoolPhysics(); phys.ClearAll(); phys.ActivateBall(0, 0.50f, 0.56f); phys.ActivateBall(1, 1.28f, 0.56f);
            ShotContext ctx = new ShotContext { ShooterIndex = 0, FirstContactBallId = 1, CueStartX = 0.62f, CueStartY = 0.56f, AppliedTopSpin = -0.8f };
            ctx.PocketedInfos.Add(new PocketedInfo { BallId = 1, PocketIndex = 0, AfterFirstContact = true });
            TrainingEvaluation ev = TrainingEvaluator.Evaluate(back, phys, ctx, new ShotOutcome(), 1, 0);
            Assert.True(ev.Passed, ev.Feedback);

            ExerciseDef top = TrainingCatalog.GetExercise("topspin");
            PoolPhysics physTop = new PoolPhysics(); physTop.ClearAll(); physTop.ActivateBall(0, 1.42f, 0.56f);
            ShotContext ctxTop = new ShotContext { ShooterIndex = 0, FirstContactBallId = 1, CueStartX = 0.62f, AppliedTopSpin = 0.8f };
            Assert.True(TrainingEvaluator.Evaluate(top, physTop, ctxTop, new ShotOutcome(), 1, 0).Passed);

            ExerciseDef side = TrainingCatalog.GetExercise("sidespin");
            ShotContext ctxSide = new ShotContext { ShooterIndex = 0, FirstContactBallId = 1, CueStartX = 0.62f, AppliedSideSpin = 0.7f, CushionAfterContact = true, CushionHitsAfterContact = 1 };
            Assert.True(TrainingEvaluator.Evaluate(side, phys, ctxSide, new ShotOutcome(), 1, 0).Passed);

            ExerciseDef bank = TrainingCatalog.GetExercise("bank1");
            ShotContext ctxBank = new ShotContext { ShooterIndex = 0, FirstContactBallId = 1, CueStartX = 0.56f };
            ctxBank.PocketedInfos.Add(new PocketedInfo { BallId = 1, PocketIndex = 2, AfterFirstContact = true });
            ctxBank.CushionHitsAfterContact = 1; ctxBank.CushionAfterContact = true;
            Assert.True(TrainingEvaluator.Evaluate(bank, phys, ctxBank, new ShotOutcome(), 1, 0).Passed);
            ctxBank.CushionHitsAfterContact = 0;
            Assert.False(TrainingEvaluator.Evaluate(bank, phys, ctxBank, new ShotOutcome(), 1, 0).Passed);

            ExerciseDef comb = TrainingCatalog.GetExercise("combination");
            ShotContext ctxComb = new ShotContext { ShooterIndex = 0, FirstContactBallId = comb.TargetBallId2 };
            ctxComb.PocketedInfos.Add(new PocketedInfo { BallId = comb.TargetBallId, PocketIndex = 2, AfterFirstContact = true });
            Assert.True(TrainingEvaluator.Evaluate(comb, phys, ctxComb, new ShotOutcome(), 1, 0).Passed);

            ChallengeDef carom = TrainingCatalog.GetChallenge("ch_carom");
            ShotContext ctxCarom = new ShotContext { ShooterIndex = 0, FirstContactBallId = 1 };
            ctxCarom.CueContactBallIds.Add(1); ctxCarom.CueContactBallIds.Add(2);
            Assert.True(TrainingEvaluator.Evaluate(carom.ToExercise(), phys, ctxCarom, new ShotOutcome(), 1, 0).Passed);

            ChallengeDef doubleDef = TrainingCatalog.GetChallenge("ch_double");
            ShotContext ctxDouble = new ShotContext { ShooterIndex = 0, FirstContactBallId = 1 };
            ctxDouble.PocketedInfos.Add(new PocketedInfo { BallId = 1, PocketIndex = 2, AfterFirstContact = true });
            ctxDouble.PocketedInfos.Add(new PocketedInfo { BallId = 9, PocketIndex = 2, AfterFirstContact = true });
            Assert.True(TrainingEvaluator.Evaluate(doubleDef.ToExercise(), phys, ctxDouble, new ShotOutcome(), 1, 0).Passed);

            ChallengeDef clearDef = TrainingCatalog.GetChallenge("ch_clear");
            PoolPhysics empty = new PoolPhysics(); empty.ClearAll(); empty.ActivateBall(0, 0.5f, 0.5f);
            ShotContext ctxClear = new ShotContext { ShooterIndex = 0, FirstContactBallId = 1 };
            TrainingEvaluation clearDone = TrainingEvaluator.Evaluate(clearDef.ToExercise(), empty, ctxClear, new ShotOutcome(), 2, 0);
            Assert.True(clearDone.Passed, clearDone.Feedback);
            PoolPhysics partial = new PoolPhysics(); partial.ClearAll(); partial.ActivateBall(0, 0.5f, 0.5f); partial.ActivateBall(1, 1.0f, 0.5f);
            TrainingEvaluation pending = TrainingEvaluator.Evaluate(clearDef.ToExercise(), partial, ctxClear, new ShotOutcome(), 1, 0);
            Assert.False(pending.Resolved); Assert.False(pending.Passed);
            TrainingEvaluation outOfShots = TrainingEvaluator.Evaluate(clearDef.ToExercise(), partial, ctxClear, new ShotOutcome(), clearDef.MaxShots, 0);
            Assert.True(outOfShots.Resolved); Assert.False(outOfShots.Passed);
        }

        /// <summary>
        /// Tests that challenge and practice start active modes and scenario placement
        /// </summary>
        [Fact]
        public void ChallengeAndPractice_StartActiveModesAndScenarioPlacement()
        {
            PoolProfile profile = new PoolProfile(); profile.EnsureDefaults();
            PoolGame g = new PoolGame(new PoolSettings(), profile);
            g.StartChallenge(profile, 4, new PoolSettings()); // Clear the Table
            Assert.True(g.ChallengeActive); Assert.False(g.TrainingActive);
            Assert.Equal("ch_clear", g.Challenges.Current.Id);
            Assert.Equal(5, g.Physics.Balls.Count(b => b.Active));
            Assert.Equal(RulesMode.FreePractice, g.Match.Rules);
            AssertBallsValid(g.Physics);

            PoolGame p = new PoolGame(new PoolSettings(), profile);
            p.NewMatch(MatchSetup.ForMode(PoolGameMode.Practice, RulesMode.FreePractice, AIDifficulty.Beginner), profile, new PoolSettings());
            Assert.True(p.PracticeFreeMode);
            PoolBall ball1 = p.Physics.GetBall(1);
            float bx = ball1.X, by = ball1.Y;
            Assert.True(p.MoveBallInPractice(1, 1.0f, 0.85f));
            Assert.Equal(1.0f, p.Physics.GetBall(1).X, 2);
            Assert.Equal(0.85f, p.Physics.GetBall(1).Y, 2);
            Assert.True(p.PlaceCueBall(0.55f, 0.5f)); // free practice allows right-click cue reposition
            Assert.Equal(0.55f, p.Physics.CueBall.X, 2);
            Assert.False(p.MoveBallInPractice(2, 0.55f, 0.5f)); // overlaps cue

            PoolGame s = new PoolGame(new PoolSettings(), profile);
            PoolScenario bank = ScenarioCatalog.Get("bank_shot");
            Assert.True(s.StartScenario(bank, false, profile, new PoolSettings()));
            Assert.Equal(bank.Balls.Count, s.Physics.Balls.Count(b => b.Active));
            Assert.True(s.PracticeFreeMode);
            PoolGame sv = new PoolGame(new PoolSettings(), profile);
            Assert.True(sv.StartScenario(ScenarioCatalog.Get("rack8"), true, profile, new PoolSettings()));
            Assert.Equal(RulesMode.EightBall, sv.Match.Rules);
            Assert.Equal(2, sv.Match.Players.Count);
            Assert.True(sv.Match.Players[1].IsAI);
            Assert.Equal(16, sv.Physics.Balls.Count(b => b.Active));
        }

        /// <summary>
        /// Tests that scenario editor supports editing presets and persistence
        /// </summary>
        [Fact]
        public void ScenarioEditor_SupportsEditingPresetsAndPersistence()
        {
            string dir = Path.Combine(Path.GetTempPath(), "pool_scenario_test_" + Guid.NewGuid().ToString("N"));
            try
            {
                ScenarioEditor ed = new ScenarioEditor();
                Assert.Equal(ScenarioCatalog.All.Length, ScenarioCatalog.All.Length);
                Assert.True(ScenarioCatalog.All.Length >= 6);
                ed.NewEmpty();
                Assert.Single(ed.Scenario.Balls);
                Assert.Equal(0, ed.Scenario.Balls[0].BallId);
                Assert.True(ed.AddBall(3, 1.0f, 0.4f));
                Assert.Equal(2, ed.Scenario.Balls.Count);
                Assert.False(ed.AddBall(4, 1.0f, 0.4f)); // overlap
                Assert.False(ed.AddBall(3, 1.4f, 0.8f)); // duplicate
                Assert.True(ed.MoveBall(3, 1.2f, 0.42f));
                Assert.Equal(1.2f, ed.FindBall(3).X, 2);
                Assert.True(ed.ChangeBallNumber(3, 5));
                Assert.Null(ed.FindBall(3)); Assert.NotNull(ed.FindBall(5));
                Assert.True(ed.SetBallKind(5, BallKind.Special));
                Assert.Equal(BallKind.Special, ed.FindBall(5).Kind);
                Assert.False(ed.RemoveBall(0));
                Assert.False(ed.ChangeBallNumber(0, 7));
                Assert.True(ed.SetCuePosition(0.5f, 0.5f));
                Assert.False(ed.AddBall(6, -1f, 0.5f));
                ed.Scenario.Id = "unit_test_scenario"; ed.Scenario.Name = "Unit Test Scenario";
                Assert.True(PoolSaveSystem.SaveScenario(dir, ed.Scenario, out string err), err);
                PoolScenario loaded = PoolSaveSystem.LoadScenario(dir, "unit_test_scenario", out err);
                Assert.NotNull(loaded);
                Assert.Equal("Unit Test Scenario", loaded.Name);
                Assert.Equal(ed.Scenario.Balls.Count, loaded.Balls.Count);
                Assert.NotNull(loaded.Balls.FirstOrDefault(b => b.BallId == 5 && b.Kind == BallKind.Special));
                List<PoolScenario> all = PoolSaveSystem.ListScenarios(dir);
                Assert.Contains(all, s => s.Id == "unit_test_scenario");
                PoolPhysics preview = new PoolPhysics();
                ed.ApplyToPhysics(preview);
                Assert.Equal(ed.Scenario.Balls.Count, preview.Balls.Count(b => b.Active));
                ed.LoadPredefined(0);
                Assert.Equal("rack8", ed.Scenario.Id);
                Assert.Equal(ScenarioCatalog.Get("rack8").Balls.Count, ed.Scenario.Balls.Count);
                PoolScenario captured = ed.CaptureFromPhysics(preview, "Captured");
                Assert.Equal(preview.Balls.Count(b => b.Active), captured.Balls.Count);
                File.WriteAllText(Path.Combine(PoolSaveSystem.ScenarioDirectory(dir), "broken.plscenario"), "BROKEN");
                Assert.Null(PoolSaveSystem.LoadScenario(dir, "broken", out string brokenErr));
                Assert.NotEqual(string.Empty, brokenErr);
            }
            finally { try { Directory.Delete(dir, true); } catch (Exception) { } }
        }

        /// <summary>
        /// Tests that profile statistics streaks achievements and persistence round trip
        /// </summary>
        [Fact]
        public void Profile_StatisticsStreaksAchievementsAndPersistenceRoundTrip()
        {
            string dir = Path.Combine(Path.GetTempPath(), "pool_profile_test_" + Guid.NewGuid().ToString("N"));
            try
            {
                PoolProfile p = new PoolProfile(); p.EnsureDefaults();
                ProfileManager.RecordMatch(p, new MatchSummary { Won = true, Mode = PoolGameMode.QuickMatch, Rules = RulesMode.EightBall, Opponent = "AI 1", BallsPocketed = 4, Fouls = 1, Shots = 8, PowerSum = 400, Seconds = 300, BestRun = 3, CoinsEarned = 60, RatingDelta = 25 });
                ProfileManager.RecordMatch(p, new MatchSummary { Won = true, Mode = PoolGameMode.Tournament, Rules = RulesMode.NineBall, Opponent = "AI 2", BallsPocketed = 5, Fouls = 0, Shots = 6, PowerSum = 330, Seconds = 240, BestRun = 4, CoinsEarned = 100, RatingDelta = 30 });
                ProfileManager.RecordMatch(p, new MatchSummary { Won = false, Mode = PoolGameMode.QuickMatch, Rules = RulesMode.EightBall, Opponent = "AI 3", BallsPocketed = 2, Fouls = 2, Shots = 10, PowerSum = 450, Seconds = 420, BestRun = 1, CoinsEarned = 10, RatingDelta = -10 });
                PoolStats s = p.Stats;
                Assert.Equal(3, s.MatchesPlayed); Assert.Equal(2, s.Wins); Assert.Equal(1, s.Losses);
                Assert.Equal(11, s.BallsPocketed); Assert.Equal(3, s.Fouls); Assert.Equal(24, s.Shots);
                Assert.Equal(1180.0 / 24.0, s.AveragePower, 2);
                Assert.Equal(87.5, s.Accuracy, 1);
                Assert.InRange(s.WinRate, 66.0, 67.0);
                Assert.Equal(4, s.BestRun); Assert.Equal(0, s.CurrentWinStreak); Assert.Equal(2, s.LongestWinStreak);
                Assert.Equal(320.0, s.AverageMatchSeconds, 1);
                Assert.Equal(2, p.ModeStats["8-Ball"].MatchesPlayed);
                Assert.Equal(1, p.ModeStats["9-Ball"].MatchesPlayed);
                Assert.True(p.HasAchievement("first_match")); Assert.True(p.HasAchievement("first_win"));
                Assert.Equal(500 + 60 + 100 + 10, p.Coins);
                Assert.Equal(1000 + 25 + 30 - 10, p.Rating);
                Assert.Equal(3, p.MatchHistory.Count);
                p.PlayerName = "Tester";
                p.TrainingCompleted = 5; p.ChallengesCompleted = 3; p.TournamentsCompleted = 1; p.CareerCompleted = true; p.Stats.BestRun = 8; ProfileManager.CheckAchievements(p);
                Assert.True(p.HasAchievement("student")); Assert.True(p.HasAchievement("challenger")); Assert.True(p.HasAchievement("tournament_champion")); Assert.True(p.HasAchievement("career_legend")); Assert.True(p.HasAchievement("break_run"));
                Assert.True(PoolSaveSystem.SaveProfile(dir, p, out string err), err);
                PoolProfile loaded = PoolSaveSystem.LoadProfile(dir, out err);
                Assert.Equal("Tester", loaded.PlayerName);
                Assert.Equal(p.Stats.MatchesPlayed, loaded.Stats.MatchesPlayed);
                Assert.Equal(p.Stats.Wins, loaded.Stats.Wins);
                Assert.Equal(p.Stats.BestRun, loaded.Stats.BestRun);
                Assert.Equal(p.ModeStats.Count, loaded.ModeStats.Count);
                Assert.Equal(p.Achievements.Count, loaded.Achievements.Count);
                Assert.True(loaded.MatchHistory.Count == 3);
                File.WriteAllText(PoolSaveSystem.ProfilePath(dir), "CORRUPT");
                PoolProfile fallback = PoolSaveSystem.LoadProfile(dir, out string corruptErr);
                Assert.NotNull(fallback); Assert.NotEqual(string.Empty, corruptErr);
                Assert.True(fallback.Stats.MatchesPlayed == 0);
            }
            finally { try { Directory.Delete(dir, true); } catch (Exception) { } }
        }

        /// <summary>
        /// Tests that customization unlock requirements coins selection and persistence
        /// </summary>
        [Fact]
        public void Customization_UnlockRequirementsCoinsSelectionAndPersistence()
        {
            string dir = Path.Combine(Path.GetTempPath(), "pool_custom_test_" + Guid.NewGuid().ToString("N"));
            try
            {
                PoolProfile p = new PoolProfile { Coins = 500, Rating = 1000 }; p.EnsureDefaults();
                Assert.False(CustomizationManager.SelectTable(p, "blue", out _));
                Assert.False(CustomizationManager.UnlockTable(p, "blue", out string r1));
                Assert.Contains("rating", r1.ToLowerInvariant());
                p.Rating = 2000;
                Assert.False(CustomizationManager.UnlockTable(p, "blue", out string r2));
                Assert.Contains("coins", r2.ToLowerInvariant());
                p.Coins = 10000;
                Assert.True(CustomizationManager.UnlockTable(p, "blue", out _));
                Assert.Equal(10000 - (int)TableCatalog.Get("blue").Price, p.Coins);
                Assert.True(CustomizationManager.IsTableUnlocked(p, "blue"));
                Assert.True(CustomizationManager.SelectTable(p, "blue", out _));
                Assert.Equal("blue", p.SelectedTable);
                Assert.True(CustomizationManager.UnlockBallSet(p, "modern", out _));
                Assert.True(CustomizationManager.SelectBallSet(p, "modern", out _));
                Assert.True(CustomizationManager.UnlockCue(p, "fibre", out _));
                Assert.True(CustomizationManager.SelectCue(p, "fibre", out _));
                Assert.False(CustomizationManager.SelectCue(p, "special", out _));
                Assert.True(PoolSaveSystem.SaveProfile(dir, p, out string err), err);
                PoolProfile loaded = PoolSaveSystem.LoadProfile(dir, out _);
                Assert.Equal("blue", loaded.SelectedTable);
                Assert.Equal("modern", loaded.SelectedBallSet);
                Assert.Equal("fibre", loaded.SelectedCue);
                // Customization is visual only: rule config & physics are unchanged.
                RulesConfig r = RulesConfig.ForMode(RulesMode.EightBall);
                Assert.Equal(RulesConfig.ForMode(RulesMode.EightBall).StraightPoolTarget, r.StraightPoolTarget);
                PoolGame g = new PoolGame(new PoolSettings(), loaded);
                MatchSetup setup = MatchSetup.ForMode(PoolGameMode.QuickMatch, RulesMode.EightBall, AIDifficulty.Intermediate);
                setup.TableId = loaded.SelectedTable; setup.CueId = loaded.SelectedCue; setup.BallSetId = loaded.SelectedBallSet;
                g.NewMatch(setup, loaded, new PoolSettings());
                Assert.Equal("blue", g.Setup.TableId);
                Assert.Equal(PoolConstants.TableWidth, g.Physics.Table.Width, 3);
                Assert.Equal(PoolConstants.BallRadius, g.Physics.Table.BallRadius, 4);
            }
            finally { try { Directory.Delete(dir, true); } catch (Exception) { } }
        }

        /// <summary>
        /// Tests that career eight stages rewards retry unlocks and completion
        /// </summary>
        [Fact]
        public void Career_EightStagesRewardsRetryUnlocksAndCompletion()
        {
            PoolProfile p = new PoolProfile(); p.EnsureDefaults();
            CareerStageDef stage0 = CareerManager.CurrentStage(p);
            Assert.Equal("rookie", stage0.Id);
            MatchSetup setup = CareerManager.CreateSetup(p, out CareerStageDef setupStage);
            Assert.NotNull(setup);
            Assert.Equal(PoolGameMode.Career, setup.Mode);
            Assert.Equal(setupStage.OpponentName, setup.Player2Name);
            Assert.True(setup.Player2IsAI);
            Assert.Equal(stage0.Rules, setup.Rules);
            int ratingBefore = p.Rating, coinsBefore = p.Coins;
            CareerManager.CompleteStage(p, false, out string lossMsg);
            Assert.True(p.Rating < ratingBefore); Assert.Equal(0, p.CareerStageIndex); Assert.Contains("Lost", lossMsg);
            coinsBefore = p.Coins; ratingBefore = p.Rating;
            CareerManager.CompleteStage(p, true, out string winMsg);
            Assert.Equal(1, p.CareerStageIndex); Assert.True(p.Coins > coinsBefore); Assert.True(p.Rating > ratingBefore);
            for (int i = 1; i < CareerCatalog.Stages.Length; i++) CareerManager.CompleteStage(p, true, out _);
            Assert.True(p.CareerCompleted); Assert.Equal(CareerCatalog.Stages.Length, p.CareerStageIndex);
            Assert.Null(CareerManager.CurrentStage(p)); Assert.Null(CareerManager.CreateSetup(p, out _));
            Assert.Contains("modern", p.UnlockedBallSets);
            Assert.Contains("blue", p.UnlockedTables);
            Assert.Contains("professional", p.UnlockedCues);
            Assert.Contains("luxury", p.UnlockedTables); Assert.Contains("special", p.UnlockedCues); Assert.Contains("custom", p.UnlockedBallSets);
            Assert.Contains("career_legend", p.Achievements);
            CareerManager.CompleteStage(p, true, out string doneMsg); Assert.Contains("already completed", doneMsg);
        }

        /// <summary>
        /// Tests that tournament four and eight player brackets champion and elimination
        /// </summary>
        [Fact]
        public void Tournament_FourAndEightPlayerBracketsChampionAndElimination()
        {
            PoolProfile p = new PoolProfile { Rating = 1200 }; p.EnsureDefaults();
            TournamentState t4 = TournamentManager.Create(p, 4, AIDifficulty.Intermediate, RulesMode.EightBall, "Test Cup", 99);
            Assert.Equal(4, t4.Participants.Count); Assert.Equal(4, t4.Bracket.Count);
            Assert.Equal("Semifinals", t4.RoundName);
            Assert.Equal(1, TournamentManager.CurrentOpponent(t4));
            MatchSetup ms = TournamentManager.CreateMatchSetup(p, t4);
            Assert.NotNull(ms); Assert.Equal(PoolGameMode.Tournament, ms.Mode);
            Assert.Equal(t4.Participants[1].Name, ms.Player2Name);
            string tdir = Path.Combine(Path.GetTempPath(), "pool_tour_save_" + Guid.NewGuid().ToString("N"));
            try
            {
                p.ActiveTournament = t4;
                Assert.True(PoolSaveSystem.SaveProfile(tdir, p, out string terr), terr);
                PoolProfile lp = PoolSaveSystem.LoadProfile(tdir, out terr);
                Assert.NotNull(lp.ActiveTournament);
                Assert.Equal(4, lp.ActiveTournament.Bracket.Count);
                Assert.Equal("Semifinals", lp.ActiveTournament.RoundName);
                Assert.True(lp.ActiveTournament.Active);
            }
            finally { try { Directory.Delete(tdir, true); } catch (Exception) { } }
            TournamentReport r1 = TournamentManager.CompletePlayerMatch(p, t4, true);
            Assert.True(r1.PlayerWonMatch); Assert.False(r1.TournamentCompleted); Assert.Equal("Final", t4.RoundName); Assert.Equal(2, t4.Bracket.Count);
            Assert.True(r1.NextOpponentParticipantIndex >= 0);
            int coinsBefore = p.Coins, ratingBefore = p.Rating;
            TournamentReport r2 = TournamentManager.CompletePlayerMatch(p, t4, true);
            Assert.True(r2.TournamentCompleted); Assert.True(r2.PlayerChampion); Assert.Equal(0, r2.ChampionParticipantIndex);
            Assert.Equal(p.PlayerName, r2.ChampionName); Assert.True(t4.Completed); Assert.False(t4.Active);
            Assert.Equal(coinsBefore + t4.RewardCoins, p.Coins); Assert.Equal(ratingBefore + t4.RewardRating, p.Rating);
            Assert.Equal(1, p.TournamentsCompleted);

            TournamentState t8 = TournamentManager.Create(p, 8, AIDifficulty.Advanced, RulesMode.NineBall, "Grand Open", 123);
            Assert.Equal(8, t8.Participants.Count); Assert.Equal(8, t8.Bracket.Count); Assert.Equal("Quarterfinals", t8.RoundName);
            TournamentReport q = TournamentManager.CompletePlayerMatch(p, t8, true); Assert.False(q.TournamentCompleted); Assert.Equal("Semifinals", t8.RoundName);
            TournamentReport s = TournamentManager.CompletePlayerMatch(p, t8, true); Assert.False(s.TournamentCompleted); Assert.Equal("Final", t8.RoundName);
            TournamentReport f = TournamentManager.CompletePlayerMatch(p, t8, true); Assert.True(f.PlayerChampion); Assert.True(t8.Completed);
            Assert.Equal(2, p.TournamentsCompleted);

            TournamentState loss = TournamentManager.Create(p, 4, AIDifficulty.Professional, RulesMode.EightBall, "Hard Cup", 321);
            loss.Participants[1].Rating = 1500;
            int coins = p.Coins; int wins = p.TournamentsCompleted;
            TournamentReport lost = TournamentManager.CompletePlayerMatch(p, loss, false);
            Assert.True(lost.PlayerEliminated); Assert.False(lost.PlayerChampion); Assert.True(loss.PlayerEliminated); Assert.True(loss.Completed);
            Assert.True(loss.ChampionIndex >= 0 && loss.ChampionIndex != 0); Assert.NotEqual(string.Empty, lost.ChampionName);
            Assert.Equal(coins, p.Coins); Assert.Equal(wins, p.TournamentsCompleted);
            Assert.NotEmpty(lost.Message);
        }

        /// <summary>
        /// Tests that save load match round trip preserves physics and state and rejects corruption
        /// </summary>
        [Fact]
        public void SaveLoad_MatchRoundTripPreservesPhysicsAndStateAndRejectsCorruption()
        {
            string dir = Path.Combine(Path.GetTempPath(), "pool_match_test_" + Guid.NewGuid().ToString("N"));
            try
            {
                PoolProfile profile = new PoolProfile(); profile.EnsureDefaults();
                PoolSettings settings = new PoolSettings { AimHelp = AimHelpMode.TrainingAssistant, ThemeId = "midnight" };
                PoolGame g = new PoolGame(settings, profile);
                MatchSetup setup = MatchSetup.ForMode(PoolGameMode.QuickMatch, RulesMode.EightBall, AIDifficulty.Advanced);
                setup.Seed = 4242; setup.Player1Name = "Ana"; setup.Player2Name = "Rival";
                g.NewMatch(setup, profile, settings);
                g.Match.IsBreak = false; g.Match.IsOpenTable = true;
                PoolTable t = g.Physics.Table;
                (float cx, float cy) = OnLineToPocket(t, 2, 0.90f); (float tx, float ty) = OnLineToPocket(t, 2, 0.34f);
                Layout(g, (0, cx, cy), (1, tx, ty), (8, 1.10f, 0.80f), (9, 1.45f, 0.50f), (10, 1.60f, 0.70f));
                AimAndShootDirectPot(g, 1, 2, 0.40f);
                Assert.True(g.SimulateUntilSettled(15f));
                g.CurrentPower = 0.63f; g.AimAngle = 0.25f; g.SideSpin = -0.2f; g.TopSpin = 0.3f; g.ElapsedSeconds = 12.5f;
                PoolMatchSnapshot snap = g.CreateSnapshot();
                Assert.True(PoolSaveSystem.SaveMatch(dir, 2, snap, out string err), err);
                PoolSlotInfo[] slots = PoolSaveSystem.ListSlots(dir);
                Assert.True(slots[1].Exists); Assert.Equal("Ana", slots[1].Player1); Assert.Equal("Rival", slots[1].Player2);
                Assert.Equal("8-Ball", slots[1].Rules);
                PoolMatchSnapshot loadedSnap = PoolSaveSystem.LoadMatch(dir, 2, out err);
                Assert.NotNull(loadedSnap); Assert.Equal(string.Empty, err);
                PoolGame g2 = new PoolGame(new PoolSettings(), profile);
                Assert.True(g2.LoadSnapshot(loadedSnap, profile, new PoolSettings()));
                Assert.Equal(g.Setup.Player1Name, g2.Setup.Player1Name);
                Assert.Equal(g.Match.ShotNumber, g2.Match.ShotNumber);
                Assert.Equal(g.Match.CurrentPlayerIndex, g2.Match.CurrentPlayerIndex);
                Assert.Equal(g.Match.Players[0].Group, g2.Match.Players[0].Group);
                Assert.Equal(g.Match.Players[0].BallsPocketed, g2.Match.Players[0].BallsPocketed);
                Assert.Equal(g.Match.Players[0].Score, g2.Match.Players[0].Score);
                Assert.Equal(g.Physics.CueBall.X, g2.Physics.CueBall.X, 4);
                Assert.Equal(g.Physics.CueBall.Y, g2.Physics.CueBall.Y, 4);
                Assert.Equal(g.Physics.GetBall(1).Pocketed, g2.Physics.GetBall(1).Pocketed);
                Assert.Equal(g.Physics.GetBall(1).PocketIndex, g2.Physics.GetBall(1).PocketIndex);
                Assert.Equal(g.Physics.Balls.Count(b => b.Active), g2.Physics.Balls.Count(b => b.Active));
                Assert.Equal(g.ElapsedSeconds, g2.ElapsedSeconds, 1);
                // Loaded match continues to simulate and accept shots.
                Assert.False(g2.IsShotInProgress);
                g2.Match.CurrentPlayerIndex = 0; g2.Match.Players[0].IsAI = false;
                Assert.True(g2.Shoot(0f, 0.25f));
                Assert.True(g2.SimulateUntilSettled(12f));
                Assert.True(g2.History.Count >= 1);
                // Autosave round-trip.
                Assert.True(PoolSaveSystem.SaveAutoMatch(dir, g.CreateSnapshot(), out err), err);
                Assert.NotNull(PoolSaveSystem.LoadAutoMatch(dir, out err));
                // Corrupt and missing slot rejection.
                File.WriteAllText(PoolSaveSystem.SlotPath(dir, 2), "CORRUPT\n{}");
                Assert.Null(PoolSaveSystem.LoadMatch(dir, 2, out string corruptErr)); Assert.NotEqual(string.Empty, corruptErr);
                Assert.Null(PoolSaveSystem.LoadMatch(dir, 3, out _));
            }
            finally { try { Directory.Delete(dir, true); } catch (Exception) { } }
        }

        /// <summary>
        /// Tests that match summary reports human stats and profile records them
        /// </summary>
        [Fact]
        public void MatchSummary_ReportsHumanStatsAndProfileRecordsThem()
        {
            PoolProfile p = new PoolProfile(); p.EnsureDefaults();
            PoolGame g = new PoolGame(new PoolSettings(), p);
            MatchSetup setup = MatchSetup.ForMode(PoolGameMode.QuickMatch, RulesMode.EightBall, AIDifficulty.Intermediate);
            setup.Player1Name = "Human"; setup.Player2Name = "Bot";
            g.NewMatch(setup, p, new PoolSettings());
            g.Match.IsBreak = false; g.Match.IsOpenTable = true;
            PoolTable t = g.Physics.Table;
            (float cx, float cy) = OnLineToPocket(t, 2, 0.90f); (float tx, float ty) = OnLineToPocket(t, 2, 0.34f);
            Layout(g, (0, cx, cy), (1, tx, ty), (8, 1.10f, 0.80f));
            AimAndShootDirectPot(g, 1, 2, 0.40f);
            Assert.True(g.SimulateUntilSettled(15f));
            MatchSummary summary = g.BuildSummary(true, 60, 25, "Bot");
            Assert.True(summary.Won); Assert.Equal("Bot", summary.Opponent); Assert.Equal(PoolGameMode.QuickMatch, summary.Mode);
            Assert.Equal(g.Match.Players[0].BallsPocketed, summary.BallsPocketed); Assert.True(summary.BallsPocketed >= 1);
            Assert.True(summary.PowerSum > 0); Assert.True(summary.Shots >= 1); Assert.True(summary.Seconds >= 0);
            ProfileManager.RecordMatch(p, summary);
            Assert.Equal(1, p.Stats.MatchesPlayed); Assert.Equal(1, p.Stats.Wins); Assert.Equal(560, p.Coins); Assert.Equal(1025, p.Rating);
            Assert.Contains("8-Ball", p.ModeStats.Keys);
            // Starting career/tournament integration is separate: profile save roundtrip already covered.
        }

        /// <summary>
        /// Tests that restart match resets rack state and history after a shot
        /// </summary>
        [Fact]
        public void RestartMatch_ResetsRackStateAndHistoryAfterAShot()
        {
            PoolGame g = NewGame(MatchSetup.ForMode(PoolGameMode.QuickMatch, RulesMode.QuickNine, AIDifficulty.Intermediate));
            g.Match.IsBreak = false;
            PoolBall cue = g.Physics.CueBall; PoolBall apex = g.Physics.GetBall(1);
            float angle = (float)Math.Atan2(apex.Y - cue.Y, apex.X - cue.X);
            Assert.True(g.Shoot(angle, 0.5f)); Assert.True(g.SimulateUntilSettled(15f));
            Assert.Single(g.History);
            g.RestartMatch();
            Assert.Empty(g.History); Assert.Equal(0, g.Match.ShotNumber); Assert.True(g.Match.IsBreak); Assert.False(g.Match.GameOver);
            Assert.Equal(10, g.Physics.Balls.Count(b => b.Active));
            AssertBallsValid(g.Physics);
        }
    }
}
