using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Sample.PoolLegends;
using Xunit;

namespace Alis.Sample.PoolLegends.Tests
{
    /// <summary>
    /// The pool rules tests class
    /// </summary>
    public sealed class PoolRulesTests
    {
        /// <summary>
        /// News the match using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <param name="config">The config</param>
        /// <param name="players">The players</param>
        /// <returns>The match state match rules engine rules</returns>
        private static (MatchState match, RulesEngine rules) NewMatch(RulesMode mode, RulesConfig config = null, int players = 2)
        {
            RulesEngine rules = RulesFactory.Create(mode);
            if (config != null) rules.Config = config;
            MatchState m = new MatchState { Mode = PoolGameMode.QuickMatch, Rules = mode, Config = rules.Config.Clone(), Players = new List<PlayerState>() };
            for (int i = 0; i < players; i++) m.Players.Add(new PlayerState { Index = i, Name = i == 0 ? "P1" : i == 1 ? "P2" : "P3" });
            rules.InitializeMatch(m);
            m.Config = rules.Config.Clone();
            return (m, rules);
        }

        /// <summary>
        /// Ctxes the shooter
        /// </summary>
        /// <param name="shooter">The shooter</param>
        /// <param name="ballsAtStart">The balls at start</param>
        /// <param name="firstContact">The first contact</param>
        /// <param name="pockets">The pockets</param>
        /// <param name="scratch">The scratch</param>
        /// <param name="cushion">The cushion</param>
        /// <param name="isBreak">The is break</param>
        /// <param name="calledBall">The called ball</param>
        /// <param name="calledPocket">The called pocket</param>
        /// <returns>The ctx</returns>
        private static ShotContext Ctx(int shooter, int[] ballsAtStart, int firstContact, (int id, int pocket)[] pockets = null, bool scratch = false, bool cushion = false, bool isBreak = false, int calledBall = -1, int calledPocket = -1)
        {
            ShotContext ctx = new ShotContext
            {
                IsBreak = isBreak, ShooterIndex = shooter, FirstContactBallId = firstContact, CueBallPocketed = scratch,
                CushionAfterContact = cushion, CushionHitsAfterContact = cushion ? 1 : 0, CalledBallId = calledBall, CalledPocketIndex = calledPocket
            };
            if (ballsAtStart != null) foreach (int id in ballsAtStart) ctx.BallsOnTableAtStart.Add(id);
            if (firstContact >= 0) { ctx.CueContactBallIds.Add(firstContact); ctx.CushionBallIdsAfterContact.Add(0); }
            if (pockets != null) foreach (var p in pockets) ctx.PocketedInfos.Add(new PocketedInfo { BallId = p.id, PocketIndex = p.pocket, AfterFirstContact = true });
            if (scratch) ctx.PocketedInfos.Add(new PocketedInfo { BallId = 0, PocketIndex = 0, AfterFirstContact = firstContact >= 0 });
            return ctx;
        }

        /// <summary>
        /// Alls the 15
        /// </summary>
        /// <returns>The int array</returns>
        private static int[] All15() => Enumerable.Range(1, 15).ToArray();

        /// <summary>
        /// Tests that eight ball open table assigns groups on first legal pocket
        /// </summary>
        [Fact]
        public void EightBall_OpenTableAssignsGroupsOnFirstLegalPocket()
        {
            var (m, rules) = NewMatch(RulesMode.EightBall);
            ShotOutcome o = rules.ProcessShot(m, Ctx(0, All15(), 3, new[] { (3, 2) }));
            Assert.False(o.Foul);
            Assert.Equal(PlayerGroup.Solids, m.Players[0].Group);
            Assert.Equal(PlayerGroup.Stripes, m.Players[1].Group);
            Assert.False(m.IsOpenTable); Assert.True(o.Scored); Assert.True(o.ContinueTurn);
            Assert.Equal(0, m.CurrentPlayerIndex);
            Assert.Equal(PlayerGroup.Solids, m.Players[0].Group);
            Assert.NotEqual(PlayerGroup.None, m.Players[1].Group);
        }

        /// <summary>
        /// Tests that eight ball legal miss switches turn and foul cue scratch gives ball in hand
        /// </summary>
        [Fact]
        public void EightBall_LegalMissSwitchesTurnAndFoulCueScratchGivesBallInHand()
        {
            var (m, rules) = NewMatch(RulesMode.EightBall);
            ShotOutcome miss = rules.ProcessShot(m, Ctx(0, All15(), 1, cushion: true));
            Assert.False(miss.Foul); Assert.False(miss.ContinueTurn); Assert.Equal(1, m.CurrentPlayerIndex); Assert.False(m.IsBallInHand);
            m.CurrentPlayerIndex = 0;
            ShotOutcome scratch = rules.ProcessShot(m, Ctx(0, All15(), 1, scratch: true));
            Assert.True(scratch.Foul); Assert.Contains("Cue ball", scratch.FoulReason); Assert.True(scratch.BallInHand); Assert.True(m.IsBallInHand);
            Assert.Equal(1, m.CurrentPlayerIndex); Assert.Equal(1, m.Players[0].Fouls); Assert.False(scratch.ContinueTurn);
        }

        /// <summary>
        /// Tests that eight ball wrong group initial contact is foul
        /// </summary>
        [Fact]
        public void EightBall_WrongGroupInitialContactIsFoul()
        {
            var (m, rules) = NewMatch(RulesMode.EightBall);
            m.Players[0].Group = PlayerGroup.Solids; m.Players[1].Group = PlayerGroup.Stripes; m.IsOpenTable = false;
            ShotOutcome o = rules.ProcessShot(m, Ctx(0, All15(), 9, new[] { (9, 2) }));
            Assert.True(o.Foul); Assert.Contains("Wrong group", o.FoulReason); Assert.True(o.BallInHand); Assert.Equal(1, m.CurrentPlayerIndex);
            Assert.False(o.ContinueTurn);
        }

        /// <summary>
        /// Tests that eight ball early eight ball loses and legal eight ball wins
        /// </summary>
        [Fact]
        public void EightBall_EarlyEightBallLosesAndLegalEightBallWins()
        {
            var (early, rules1) = NewMatch(RulesMode.EightBall);
            early.Players[0].Group = PlayerGroup.Solids; early.Players[1].Group = PlayerGroup.Stripes; early.IsOpenTable = false;
            ShotOutcome lose = rules1.ProcessShot(early, Ctx(0, new[] { 1, 2, 8, 9, 10 }, 1, new[] { (8, 5) }));
            Assert.True(lose.GameOver); Assert.Equal(1, lose.WinnerIndex); Assert.False(lose.ContinueTurn);
            Assert.Contains("too early", lose.Message);

            var (legal, rules2) = NewMatch(RulesMode.EightBall);
            legal.Players[0].Group = PlayerGroup.Solids; legal.Players[1].Group = PlayerGroup.Stripes; legal.IsOpenTable = false;
            ShotOutcome win = rules2.ProcessShot(legal, Ctx(0, new[] { 8, 9, 10 }, 8, new[] { (8, 5) }));
            Assert.True(win.GameOver); Assert.Equal(0, win.WinnerIndex); Assert.Contains("wins", win.Message);
            Assert.True(legal.GameOver); Assert.Equal(0, legal.WinnerIndex);

            var (foulEight, rules3) = NewMatch(RulesMode.EightBall);
            foulEight.Players[0].Group = PlayerGroup.Solids; foulEight.Players[1].Group = PlayerGroup.Stripes; foulEight.IsOpenTable = false;
            ShotOutcome loseOnFoul = rules3.ProcessShot(foulEight, Ctx(0, new[] { 8, 9, 10 }, 8, new[] { (8, 5) }, scratch: true));
            Assert.True(loseOnFoul.GameOver); Assert.Equal(1, loseOnFoul.WinnerIndex);
        }

        /// <summary>
        /// Tests that eight ball rail requirement and simplified opponent pocket foul
        /// </summary>
        [Fact]
        public void EightBall_RailRequirementAndSimplifiedOpponentPocketFoul()
        {
            var (m, rules) = NewMatch(RulesMode.EightBall);
            ShotOutcome noRail = rules.ProcessShot(m, Ctx(0, All15(), 1));
            Assert.True(noRail.Foul); Assert.Contains("cushion", noRail.FoulReason);
            Assert.True(rules.Config.RequireRailAfterContact);
            var (m2, rules2) = NewMatch(RulesMode.EightBall);
            ShotOutcome withRail = rules2.ProcessShot(m2, Ctx(0, All15(), 1, cushion: true));
            Assert.False(withRail.Foul);
            // Disabling the rail rule makes the same no-pocket shot legal.
            var cfg = RulesConfig.ForMode(RulesMode.EightBall); cfg.RequireRailAfterContact = false;
            var (m3, rules3) = NewMatch(RulesMode.EightBall, cfg);
            Assert.False(rules3.ProcessShot(m3, Ctx(0, All15(), 1)).Foul);

            // Simplified bar rules make pocketing an opponent ball a foul.
            var (s1, simplified) = NewMatch(RulesMode.SimplifiedEightBall);
            s1.Players[0].Group = PlayerGroup.Solids; s1.Players[1].Group = PlayerGroup.Stripes; s1.IsOpenTable = false;
            ShotOutcome sf = simplified.ProcessShot(s1, Ctx(0, All15(), 1, new[] { (9, 2) }));
            Assert.True(sf.Foul); Assert.Contains("opponent", sf.FoulReason);

            var (s2, standard) = NewMatch(RulesMode.EightBall);
            s2.Players[0].Group = PlayerGroup.Solids; s2.Players[1].Group = PlayerGroup.Stripes; s2.IsOpenTable = false;
            ShotOutcome st = standard.ProcessShot(s2, Ctx(0, All15(), 1, new[] { (9, 2) }));
            Assert.False(st.Foul); Assert.False(st.ContinueTurn); Assert.Equal(1, s2.CurrentPlayerIndex);
        }

        /// <summary>
        /// Tests that eight ball break rules four cushions and eight respot
        /// </summary>
        [Fact]
        public void EightBall_BreakRulesFourCushionsAndEightRespot()
        {
            RulesConfig cfg = RulesConfig.ForMode(RulesMode.EightBall); cfg.BreakRequiresFourCushions = true;
            var (m, rules) = NewMatch(RulesMode.EightBall, cfg);
            ShotContext legal = Ctx(0, All15(), 1, new[] { (8, 5) }, isBreak: true);
            for (int i = 0; i < 4; i++) legal.CushionBallIdsAfterContact.Add(i);
            legal.CushionHitsAfterContact = 4;
            ShotOutcome ok = rules.ProcessShot(m, legal);
            Assert.False(ok.Foul); Assert.Contains(8, ok.RespotBallIds); Assert.False(ok.GameOver); Assert.True(m.IsOpenTable);
            Assert.Equal(PlayerGroup.None, m.Players[0].Group); Assert.False(m.IsBreak);

            var (m2, rules2) = NewMatch(RulesMode.EightBall, cfg);
            ShotContext shortBreak = Ctx(0, All15(), 1, isBreak: true);
            shortBreak.CushionBallIdsAfterContact.Add(0); shortBreak.CushionBallIdsAfterContact.Add(1); shortBreak.CushionBallIdsAfterContact.Add(2);
            ShotOutcome bad = rules2.ProcessShot(m2, shortBreak);
            Assert.True(bad.Foul); Assert.Contains("four balls", bad.FoulReason); Assert.Equal(1, m2.CurrentPlayerIndex);

            var (m3, rules3) = NewMatch(RulesMode.EightBall);
            ShotOutcome pocketOnBreak = rules3.ProcessShot(m3, Ctx(0, All15(), 1, new[] { (1, 2) }, isBreak: true));
            Assert.False(pocketOnBreak.Foul); Assert.True(pocketOnBreak.ContinueTurn); Assert.True(m3.IsOpenTable); Assert.Equal(PlayerGroup.None, m3.Players[0].Group);
        }

        /// <summary>
        /// Tests that nine ball lowest ball order foul and legal combo
        /// </summary>
        [Fact]
        public void NineBall_LowestBallOrderFoulAndLegalCombo()
        {
            var (m, rules) = NewMatch(RulesMode.NineBall, RulesConfig.ForMode(RulesMode.QuickNine));
            int[] balls = Enumerable.Range(1, 9).ToArray();
            ShotOutcome wrong = rules.ProcessShot(m, Ctx(0, balls, 2));
            Assert.True(wrong.Foul); Assert.Contains("1 ball", wrong.FoulReason); Assert.True(wrong.BallInHand); Assert.Equal(1, m.CurrentPlayerIndex);
            m.CurrentPlayerIndex = 0;
            ShotOutcome combo = rules.ProcessShot(m, Ctx(0, balls, 1, new[] { (3, 4) }, cushion: false));
            Assert.False(combo.Foul); Assert.True(combo.ContinueTurn); Assert.True(combo.Scored); Assert.Equal(0, m.CurrentPlayerIndex);
            ShotOutcome noHit = rules.ProcessShot(m, Ctx(0, balls, -1));
            Assert.True(noHit.Foul); Assert.Contains("No ball", noHit.FoulReason);
        }

        /// <summary>
        /// Tests that nine ball legal nine wins foul nine respots and race to two
        /// </summary>
        [Fact]
        public void NineBall_LegalNineWinsFoulNineRespotsAndRaceToTwo()
        {
            RulesConfig cfg = RulesConfig.ForMode(RulesMode.QuickNine); cfg.RaceToRacks = 1;
            var (m, rules) = NewMatch(RulesMode.QuickNine, cfg);
            int[] balls = Enumerable.Range(1, 9).ToArray();
            ShotOutcome win = rules.ProcessShot(m, Ctx(0, balls, 1, new[] { (9, 2) }));
            Assert.True(win.GameOver); Assert.Equal(0, win.WinnerIndex); Assert.Contains("wins", win.Message);

            var (mf, rulesf) = NewMatch(RulesMode.QuickNine, RulesConfig.ForMode(RulesMode.QuickNine));
            ShotOutcome foulNine = rulesf.ProcessShot(mf, Ctx(0, balls, 1, new[] { (9, 2) }, scratch: true));
            Assert.True(foulNine.Foul); Assert.False(foulNine.GameOver); Assert.Contains(9, foulNine.RespotBallIds); Assert.True(foulNine.BallInHand);
            Assert.Equal(1, mf.CurrentPlayerIndex);

            RulesConfig race = RulesConfig.ForMode(RulesMode.NineBall); race.RaceToRacks = 2;
            var (mr, rulesr) = NewMatch(RulesMode.NineBall, race);
            ShotOutcome rack1 = rulesr.ProcessShot(mr, Ctx(0, balls, 1, new[] { (9, 2) }));
            Assert.False(rack1.GameOver); Assert.True(rack1.RackWon); Assert.True(rack1.ReRack); Assert.Equal(1, mr.Players[0].RacksWon);
            Assert.True(mr.IsBreak); Assert.Equal(2, mr.RackNumber); Assert.Equal(0, mr.CurrentPlayerIndex);
            ShotOutcome rack2 = rulesr.ProcessShot(mr, Ctx(0, balls, 1, new[] { (9, 2) }));
            Assert.True(rack2.GameOver); Assert.Equal(0, rack2.WinnerIndex); Assert.Equal(2, mr.Players[0].RacksWon);
        }

        /// <summary>
        /// Tests that nine ball break nine respots when magic nine disabled
        /// </summary>
        [Fact]
        public void NineBall_BreakNineRespotsWhenMagicNineDisabled()
        {
            RulesConfig cfg = RulesConfig.ForMode(RulesMode.QuickNine); cfg.MagicNineOnBreak = false; cfg.RaceToRacks = 1;
            var (m, rules) = NewMatch(RulesMode.QuickNine, cfg);
            int[] balls = Enumerable.Range(1, 9).ToArray();
            ShotOutcome o = rules.ProcessShot(m, Ctx(0, balls, 1, new[] { (9, 2) }, cushion: true, isBreak: true));
            Assert.False(o.Foul); Assert.False(o.GameOver); Assert.Contains(9, o.RespotBallIds); Assert.Equal(1, m.CurrentPlayerIndex);
        }

        /// <summary>
        /// Tests that ten ball lowest ball order and direct win
        /// </summary>
        [Fact]
        public void TenBall_LowestBallOrderAndDirectWin()
        {
            int[] balls = Enumerable.Range(1, 10).ToArray();
            var (m, rules) = NewMatch(RulesMode.TenBall);
            Assert.True(rules.ProcessShot(m, Ctx(0, balls, 2)).Foul);
            var (m2, rules2) = NewMatch(RulesMode.TenBall);
            ShotOutcome win = rules2.ProcessShot(m2, Ctx(0, balls, 1, new[] { (10, 5) }));
            Assert.False(win.Foul); Assert.True(win.GameOver); Assert.Equal(0, win.WinnerIndex);
        }

        /// <summary>
        /// Tests that ten ball called shot requires call and handles wrong pocket and spotting
        /// </summary>
        [Fact]
        public void TenBall_CalledShotRequiresCallAndHandlesWrongPocketAndSpotting()
        {
            RulesConfig cfg = RulesConfig.ForMode(RulesMode.TenBall); cfg.CallShot = true; cfg.RaceToRacks = 1;
            int[] balls = Enumerable.Range(1, 10).ToArray();
            var (m, rules) = NewMatch(RulesMode.TenBall, cfg);
            ShotOutcome noCall = rules.ProcessShot(m, Ctx(0, balls, 1, new[] { (5, 4) }));
            Assert.True(noCall.Foul); Assert.Contains("called", noCall.FoulReason);

            var (mw, rulesw) = NewMatch(RulesMode.TenBall, cfg);
            ShotOutcome win = rulesw.ProcessShot(mw, Ctx(0, balls, 1, new[] { (10, 5) }, calledBall: 10, calledPocket: 5));
            Assert.False(win.Foul); Assert.True(win.GameOver); Assert.Equal(0, win.WinnerIndex);

            var (mwrong, rulesWrong) = NewMatch(RulesMode.TenBall, cfg);
            ShotOutcome wrong = rulesWrong.ProcessShot(mwrong, Ctx(0, balls, 1, new[] { (10, 4) }, calledBall: 10, calledPocket: 5));
            Assert.False(wrong.Foul); Assert.False(wrong.GameOver); Assert.Contains(10, wrong.RespotBallIds); Assert.Equal(1, mwrong.CurrentPlayerIndex);
            Assert.Contains("wrong pocket", wrong.Message.ToLowerInvariant());

            var (mspot, rulesSpot) = NewMatch(RulesMode.TenBall, cfg);
            ShotOutcome spot = rulesSpot.ProcessShot(mspot, Ctx(0, balls, 1, new[] { (5, 4), (3, 2) }, calledBall: 5, calledPocket: 4));
            Assert.False(spot.Foul); Assert.True(spot.ContinueTurn); Assert.Contains(3, spot.RespotBallIds); Assert.DoesNotContain(5, spot.RespotBallIds);
            Assert.True(spot.Scored);
        }

        /// <summary>
        /// Tests that straight pool scores balls fouls and wins at target
        /// </summary>
        [Fact]
        public void StraightPool_ScoresBallsFoulsAndWinsAtTarget()
        {
            RulesConfig cfg = RulesConfig.ForMode(RulesMode.StraightPool); cfg.StraightPoolTarget = 5;
            var (m, rules) = NewMatch(RulesMode.StraightPool, cfg);
            ShotOutcome score = rules.ProcessShot(m, Ctx(0, All15(), 4, new[] { (2, 2), (5, 4) }));
            Assert.False(score.Foul); Assert.Equal(2, m.Players[0].Score); Assert.Equal(2, score.PointsScored); Assert.True(score.ContinueTurn);
            m.CurrentPlayerIndex = 0;
            ShotOutcome foul = rules.ProcessShot(m, Ctx(0, All15(), 1, new[] { (3, 2) }, scratch: true));
            Assert.True(foul.Foul); Assert.Equal(1, m.Players[0].Score); Assert.Equal(-1, foul.PointsScored); Assert.Contains(3, foul.RespotBallIds);
            Assert.True(foul.BallInHand); Assert.Equal(1, m.CurrentPlayerIndex);

            var (mw, rulesw) = NewMatch(RulesMode.StraightPool, cfg);
            mw.Players[0].Score = 4;
            ShotOutcome win = rulesw.ProcessShot(mw, Ctx(0, All15(), 1, new[] { (4, 2) }));
            Assert.True(win.GameOver); Assert.Equal(0, win.WinnerIndex); Assert.Equal(5, mw.Players[0].Score);
        }

        /// <summary>
        /// Tests that straight pool re racks fourteen or full rack when needed
        /// </summary>
        [Fact]
        public void StraightPool_ReRacksFourteenOrFullRackWhenNeeded()
        {
            var (m14, rules14) = NewMatch(RulesMode.StraightPool);
            ShotOutcome o14 = rules14.ProcessShot(m14, Ctx(0, new[] { 4, 9, 12 }, 4, new[] { (4, 2), (9, 4) }));
            Assert.True(o14.ReRack14); Assert.False(o14.ReRackFull); Assert.Contains("re-racks 14", o14.Message);
            var (mFull, rulesFull) = NewMatch(RulesMode.StraightPool);
            ShotOutcome full = rulesFull.ProcessShot(mFull, Ctx(0, new[] { 5 }, 5, new[] { (5, 2) }));
            Assert.True(full.ReRackFull); Assert.Contains("full re-rack", full.Message);
        }

        /// <summary>
        /// Tests that one pocket only assigned foot pocket scores and others are spotted
        /// </summary>
        [Fact]
        public void OnePocket_OnlyAssignedFootPocketScoresAndOthersAreSpotted()
        {
            RulesConfig cfg = RulesConfig.ForMode(RulesMode.OnePocket); cfg.OnePocketTarget = 3;
            var (m, rules) = NewMatch(RulesMode.OnePocket, cfg);
            Assert.Equal(2, OnePocketRules.TargetPocketForPlayer(0));
            Assert.Equal(5, OnePocketRules.TargetPocketForPlayer(1));
            ShotOutcome good = rules.ProcessShot(m, Ctx(0, All15(), 1, new[] { (3, 2) }));
            Assert.False(good.Foul); Assert.Equal(1, m.Players[0].Score); Assert.Empty(good.RespotBallIds); Assert.True(good.ContinueTurn);
            m.CurrentPlayerIndex = 0;
            ShotOutcome wrongPocket = rules.ProcessShot(m, Ctx(0, All15(), 1, new[] { (4, 5), (5, 1) }));
            Assert.False(wrongPocket.Foul); Assert.Equal(1, m.Players[0].Score); Assert.Contains(4, wrongPocket.RespotBallIds); Assert.Contains(5, wrongPocket.RespotBallIds);
            Assert.False(wrongPocket.ContinueTurn); Assert.Equal(1, m.CurrentPlayerIndex);
            m.CurrentPlayerIndex = 0;
            ShotOutcome foul = rules.ProcessShot(m, Ctx(0, All15(), 1, new[] { (6, 2) }, scratch: true));
            Assert.True(foul.Foul); Assert.Equal(0, m.Players[0].Score); Assert.Contains(6, foul.RespotBallIds); Assert.True(foul.BallInHand);

            var (mw, rulesw) = NewMatch(RulesMode.OnePocket, cfg);
            mw.Players[0].Score = 2;
            ShotOutcome win = rulesw.ProcessShot(mw, Ctx(0, All15(), 1, new[] { (7, 2) }));
            Assert.True(win.GameOver); Assert.Equal(0, win.WinnerIndex);
        }

        /// <summary>
        /// Tests that cutthroat scores opponent balls eliminates and handles fouls
        /// </summary>
        [Fact]
        public void Cutthroat_ScoresOpponentBallsEliminatesAndHandlesFouls()
        {
            var (m, rules) = NewMatch(RulesMode.Cutthroat, null, 3);
            ShotOutcome score = rules.ProcessShot(m, Ctx(0, All15(), 6, new[] { (6, 4) }));
            Assert.False(score.Foul); Assert.Equal(1, m.Players[0].Score); Assert.True(score.Scored); Assert.True(score.ContinueTurn);
            Assert.False(m.Players[1].Eliminated);
            // Foul switches to the next active player with ball in hand.
            ShotOutcome foul = rules.ProcessShot(m, Ctx(0, All15(), -1));
            Assert.True(foul.Foul); Assert.True(foul.BallInHand); Assert.Equal(1, m.Players[0].Fouls); Assert.Equal(1, m.CurrentPlayerIndex);

            // When only one player remains, the game ends.
            var (me, rulese) = NewMatch(RulesMode.Cutthroat, null, 3);
            me.Players[0].Eliminated = true;
            ShotOutcome elim = rulese.ProcessShot(me, Ctx(1, new[] { 6, 11 }, 6, new[] { (6, 2) }));
            Assert.True(me.Players[1].Eliminated); Assert.True(elim.GameOver); Assert.Equal(2, elim.WinnerIndex); Assert.Equal(2, me.CurrentPlayerIndex);
        }

        /// <summary>
        /// Tests that free practice ignores fouls and keeps same player
        /// </summary>
        [Fact]
        public void FreePractice_IgnoresFoulsAndKeepsSamePlayer()
        {
            var (m, rules) = NewMatch(RulesMode.FreePractice, null, 1);
            ShotOutcome o = rules.ProcessShot(m, Ctx(0, All15(), -1, scratch: true));
            Assert.False(o.Foul); Assert.True(o.ContinueTurn); Assert.False(o.GameOver); Assert.True(o.BallInHand);
            Assert.Equal(0, m.CurrentPlayerIndex);
            Assert.Empty(rules.GetLegalTargetBallIds(m, All15()).Where(id => id <= 0));
        }

        /// <summary>
        /// Tests that rules factory provides distinct engines for every mode
        /// </summary>
        [Fact]
        public void RulesFactory_ProvidesDistinctEnginesForEveryMode()
        {
            RulesMode[] modes = (RulesMode[])Enum.GetValues(typeof(RulesMode));
            var engines = modes.Select(m => RulesFactory.Create(m)).ToList();
            Assert.Equal(modes.Length, engines.Count);
            Assert.All(modes, m => Assert.Equal(1, engines.Count(e => e.Mode == m)));
            Assert.Equal(RulesMode.SimplifiedEightBall, engines.Single(e => e.Mode == RulesMode.SimplifiedEightBall).Mode);
            Assert.Contains("8-ball", RulesFactory.RulesSummary(RulesMode.EightBall).ToLowerInvariant());
            Assert.NotEmpty(RulesFactory.RulesSummary(RulesMode.Cutthroat));
        }
    }
}
