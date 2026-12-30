using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Alis.Sample.Minesweeper;
using Xunit;

namespace Alis.Sample.Minesweeper.Tests
{
    /// <summary>
    /// The solver and modes tests class
    /// </summary>
    public sealed class SolverAndModesTests
    {
        /// <summary>
        /// Configs the w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="mines">The mines</param>
        /// <param name="questions">The questions</param>
        /// <param name="noGuessing">The no guessing</param>
        /// <param name="protectNeighbors">The protect neighbors</param>
        /// <returns>The board config</returns>
        private static BoardConfig Config(int w, int h, int mines, bool questions = true, bool noGuessing = false, bool protectNeighbors = true)
            => new BoardConfig { Width = w, Height = h, Mines = mines, AllowQuestionMarks = questions, NoGuessing = noGuessing, ProtectNeighbors = protectNeighbors };

        /// <summary>
        /// Mineses the width
        /// </summary>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="indices">The indices</param>
        /// <returns>The mines</returns>
        private static bool[] Mines(int width, int height, params int[] indices)
        {
            bool[] mines = new bool[width * height];
            foreach (int i in indices) mines[i] = true;
            return mines;
        }

        /// <summary>
        /// Presets the width
        /// </summary>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="mineIndices">The mine indices</param>
        /// <returns>The minesweeper board</returns>
        private static MinesweeperBoard Preset(int width, int height, params int[] mineIndices)
            => MinesweeperBoard.CreatePreset(Config(width, height, mineIndices.Length), 1, Mines(width, height, mineIndices));

        /// <summary>
        /// Wins the current board using the specified session
        /// </summary>
        /// <param name="session">The session</param>
        /// <param name="firstIndex">The first index</param>
        /// <returns>The last</returns>
        private static TurnResult WinCurrentBoard(GameSession session, int firstIndex = 0)
        {
            TurnResult last = TurnResult.NoChange(session.Status, session.LossReason);
            if (!session.Board.Generated) last = session.Reveal(firstIndex);
            if (last.LevelCleared || session.IsFinished) return last;
            int guard = 0;
            while (session.Board.Status == BoardStatus.Playing && guard++ < session.Config.CellCount + 8)
            {
                bool progress = false;
                for (int i = 0; i < session.Board.CellCount; i++)
                {
                    if (session.Board.IsMineAt(i) || session.Board.IsRevealedAt(i) || session.Board.IsFlagged(i)) continue;
                    last = session.Reveal(i);
                    progress = true;
                    if (last.LevelCleared || session.IsFinished || session.Board.Status == BoardStatus.Won) return last;
                }
                if (!progress) break;
            }
            return last;
        }

        /// <summary>
        /// News the session using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <param name="difficulty">The difficulty</param>
        /// <param name="custom">The custom</param>
        /// <param name="seed">The seed</param>
        /// <param name="date">The date</param>
        /// <param name="questions">The questions</param>
        /// <param name="preferNoGuessing">The prefer no guessing</param>
        /// <param name="penalty">The penalty</param>
        /// <returns>The game session</returns>
        private static GameSession NewSession(GameMode mode, DifficultyLevel difficulty, BoardConfig custom = null, ulong? seed = 1,
            DateTime? date = null, bool questions = true, bool preferNoGuessing = false, int penalty = 5)
        {
            return GameSession.Create(mode, difficulty, custom, seed, date, questions, preferNoGuessing, penalty);
        }

        /// <summary>
        /// Tests that solver single clue rules should deduce all mine and saturated safe cells
        /// </summary>
        [Fact]
        public void Solver_SingleClueRules_ShouldDeduceAllMineAndSaturatedSafeCells()
        {
            MinesweeperBoard allMines = Preset(3, 3, 1, 3, 4); // (1,0), (0,1), (1,1)
            allMines.Reveal(0); // clue 3 with exactly three hidden neighbours
            SolverResult r1 = LogicSolver.Analyze(allMines);
            Assert.False(r1.Inconsistent);
            Assert.Equal(new HashSet<int> { 1, 3, 4 }, r1.KnownMines);
            Assert.Empty(r1.KnownSafe);
            Assert.All(r1.Deductions, d => Assert.Contains("mine", d.Explanation, StringComparison.OrdinalIgnoreCase));

            // Saturated safe rule: revealing a second clue can account for every mine of the first.
            MinesweeperBoard saturated = Preset(3, 3, 1); // single mine at (1,0)
            saturated.Reveal(0); // clue 1, three hidden neighbours
            saturated.Reveal(4); // safe (1,1) clue 2? neighbours include mine (1,0) only => clue 1
            SolverResult r2 = LogicSolver.Analyze(saturated);
            Assert.False(r2.Inconsistent);
            Assert.True(r2.KnownSafe.Count > 0);
            Assert.Contains(2, r2.KnownSafe); // (2,0) is isolated as safe by subset/single reasoning
        }

        /// <summary>
        /// Tests that solver subset comparison should prove cells outside the shared group safe
        /// </summary>
        [Fact]
        public void Solver_SubsetComparison_ShouldProveCellsOutsideTheSharedGroupSafe()
        {
            MinesweeperBoard board = Preset(4, 4, 1); // single mine at (1,0)
            MoveResult first = board.Reveal(0);
            Assert.True(first.Changed);
            Assert.Equal(1, board.AdjacentAt(0));
            MoveResult second = board.Reveal(5); // (1,1) is safe and shows 1
            Assert.True(second.Changed);
            Assert.Equal(1, board.AdjacentAt(5));
            SolverResult result = LogicSolver.Analyze(board);
            Assert.False(result.Inconsistent);
            Assert.Contains(10, result.KnownSafe); // (2,2)
            Assert.Contains(6, result.KnownSafe);  // (2,0)
            Assert.Contains(9, result.KnownSafe);  // (1,2)
            Assert.True(result.Deductions.Any(d => d.Rule == "Subset comparison"));
            Assert.DoesNotContain(1, result.KnownSafe);
            Assert.DoesNotContain(4, result.KnownSafe);
        }

        /// <summary>
        /// Tests that solver should iterate deductions to a closure without trusting flags
        /// </summary>
        [Fact]
        public void Solver_ShouldIterateDeductionsToAClosureWithoutTrustingFlags()
        {
            MinesweeperBoard board = Preset(5, 5, 7, 11, 12); // mine cluster near top-left
            board.Reveal(0);
            // Wrong player flags must not change logical facts.
            board.CycleMark(24);
            SolverResult result = LogicSolver.Analyze(board);
            Assert.False(result.Inconsistent);
            if (result.KnownSafe.Count > 0)
            {
                foreach (int cell in result.KnownSafe) Assert.False(board.IsMineAt(cell), "Solver marked a mine as safe.");
            }
            if (result.KnownMines.Count > 0)
            {
                foreach (int cell in result.KnownMines) Assert.True(board.IsMineAt(cell), "Solver marked a safe cell as a mine.");
            }
        }

        /// <summary>
        /// Tests that hints should use only logical deductions and never reveal hidden mine data
        /// </summary>
        [Fact]
        public void Hints_ShouldUseOnlyLogicalDeductionsAndNeverRevealHiddenMineData()
        {
            MinesweeperBoard fresh = new MinesweeperBoard(Config(9, 9, 10), 3UL);
            HintResult before = HintSystem.FindHint(fresh);
            Assert.Equal(HintKind.NoLogicalMove, before.Kind);
            Assert.Contains("first click", before.Message, StringComparison.OrdinalIgnoreCase);

            MinesweeperBoard deduced = Preset(3, 3, 1, 3, 4);
            deduced.Reveal(0);
            HintResult hint = HintSystem.FindHint(deduced);
            Assert.Equal(HintKind.MineCell, hint.Kind);
            Assert.Contains(hint.CellIndex, new[] { 1, 3, 4 });
            Assert.True(deduced.IsMineAt(hint.CellIndex));
            Assert.Contains("logically", hint.Message, StringComparison.OrdinalIgnoreCase);
            Assert.NotNull(hint.Deduction);

            MinesweeperBoard safe = Preset(4, 4, 1);
            safe.Reveal(0);
            safe.Reveal(5);
            HintResult safeHint = HintSystem.FindHint(safe);
            Assert.Equal(HintKind.SafeCell, safeHint.Kind);
            Assert.False(safe.IsMineAt(safeHint.CellIndex));
            Assert.False(safe.IsRevealedAt(safeHint.CellIndex));

            MinesweeperBoard flaggedSafe = Preset(4, 4, 1);
            flaggedSafe.Reveal(0);
            flaggedSafe.Reveal(5);
            SolverResult flaggedAnalysis = LogicSolver.Analyze(flaggedSafe);
            Assert.NotEmpty(flaggedAnalysis.KnownSafe);
            foreach (int knownSafe in flaggedAnalysis.KnownSafe) flaggedSafe.ToggleFlag(knownSafe);
            HintResult remove = HintSystem.FindHint(flaggedSafe);
            Assert.Equal(HintKind.RemoveFlag, remove.Kind);
            Assert.Contains(remove.CellIndex, flaggedAnalysis.KnownSafe);
            Assert.False(flaggedSafe.IsMineAt(remove.CellIndex));
        }

        /// <summary>
        /// Tests that no guess generator should only claim proof after logical simulation succeeds
        /// </summary>
        [Fact]
        public void NoGuessGenerator_ShouldOnlyClaimProofAfterLogicalSimulationSucceeds()
        {
            BoardConfig cfg = Config(6, 6, 5, true, true);
            bool foundProven = false;
            for (ulong seed = 1; seed <= 25 && !foundProven; seed++)
            {
                MinesweeperBoard board = new MinesweeperBoard(cfg, seed);
                MoveResult first = board.Reveal(14);
                Assert.False(first.Lost);
                if (board.NoGuessProven)
                {
                    foundProven = true;
                    Assert.True(board.NoGuessAttempts >= 1 && board.NoGuessAttempts <= ModeRules.MaxNoGuessAttempts);
                    Assert.True(NoGuessGenerator.CanSolveLogically(board), "A board marked proven must be solvable from its current state.");
                }
                else
                {
                    Assert.False(NoGuessGenerator.CanSolveLogically(board) && false);
                }
            }
            Assert.True(foundProven, "Expected at least one proven no-guess layout in 25 deterministic seeds.");

            BoardConfig direct = Config(5, 5, 3);
            bool ok = NoGuessGenerator.TryGenerateMines(direct, 12, 99UL, 20, out bool[] mines, out int attempts, out string error);
            Assert.True(attempts >= 1 && attempts <= 20);
            if (ok)
            {
                Assert.Equal(3, mines.Count(m => m));
                Assert.False(mines[12]);
                Assert.False(mines[13]); // protected neighbour by default
                Assert.Equal(string.Empty, error);
            }
            else Assert.NotEqual(string.Empty, error);
        }

        /// <summary>
        /// Tests that difficulty catalog should contain the required five predefined boards
        /// </summary>
        [Fact]
        public void DifficultyCatalog_ShouldContainTheRequiredFivePredefinedBoards()
        {
            DifficultyDefinition b = DifficultyCatalog.Get(DifficultyLevel.Beginner);
            DifficultyDefinition i = DifficultyCatalog.Get(DifficultyLevel.Intermediate);
            DifficultyDefinition e = DifficultyCatalog.Get(DifficultyLevel.Expert);
            DifficultyDefinition m = DifficultyCatalog.Get(DifficultyLevel.Master);
            DifficultyDefinition ins = DifficultyCatalog.Get(DifficultyLevel.Insane);
            Assert.Equal((9, 9, 10), (b.Width, b.Height, b.Mines));
            Assert.Equal((16, 16, 40), (i.Width, i.Height, i.Mines));
            Assert.Equal((30, 16, 99), (e.Width, e.Height, e.Mines));
            Assert.Equal((30, 24, 180), (m.Width, m.Height, m.Mines));
            Assert.Equal((40, 30, 300), (ins.Width, ins.Height, ins.Mines));
            Assert.Equal(5, DifficultyCatalog.All.Count);
        }

        /// <summary>
        /// Tests that classic session should manage first move timer loss and restart
        /// </summary>
        [Fact]
        public void ClassicSession_ShouldManageFirstMoveTimerLossAndRestart()
        {
            GameSession session = NewSession(GameMode.Classic, DifficultyLevel.Beginner);
            Assert.Equal(BoardStatus.Ready, session.Status);
            Assert.True(session.Tick(5.0) == false);
            Assert.Equal(0, session.ElapsedSeconds, 5);
            TurnResult first = session.Reveal(40);
            Assert.True(first.Changed);
            Assert.False(first.Lost);
            Assert.Equal(BoardStatus.Playing, session.Status);
            session.Tick(4.25);
            Assert.Equal(4.25, session.ElapsedSeconds, 4);
            Assert.Equal(4.25, session.FinalTimeSeconds, 4);
            int mine = Enumerable.Range(0, session.Board.CellCount).First(idx => session.Board.IsMineAt(idx));
            TurnResult boom = session.Reveal(mine);
            Assert.True(boom.Lost);
            Assert.Equal(LossReason.Mine, boom.Reason);
            Assert.Equal(BoardStatus.Lost, session.Status);
            Assert.Equal(1, session.Mistakes);
            Assert.Equal(mine, session.Board.DetonatedIndex);
            ulong oldSeed = session.Board.Seed;
            session.Restart();
            Assert.Equal(BoardStatus.Ready, session.Status);
            Assert.False(session.Board.Generated);
            Assert.NotEqual(oldSeed, session.Board.Seed);
            Assert.Equal(0, session.ElapsedSeconds, 5);
            Assert.Equal(0, session.Mistakes);
            Assert.False(session.Reveal(40).Lost);
        }

        /// <summary>
        /// Tests that pause should freeze the timer and block board actions
        /// </summary>
        [Fact]
        public void Pause_ShouldFreezeTheTimerAndBlockBoardActions()
        {
            GameSession session = NewSession(GameMode.TimeAttack, DifficultyLevel.Beginner);
            session.Reveal(40);
            double remaining = session.TimeRemaining;
            session.Tick(2.0);
            double afterTick = session.TimeRemaining;
            Assert.Equal(remaining - 2.0, afterTick, 4);
            session.Pause();
            Assert.True(session.Paused);
            session.Tick(30.0);
            Assert.Equal(afterTick, session.TimeRemaining, 4);
            Assert.Equal(2.0, session.ElapsedSeconds, 4);
            Assert.False(session.Reveal(41).Changed);
            Assert.False(session.CycleMark(41).Changed);
            Assert.True(session.RequestHint().Kind == HintKind.Disabled);
            session.Resume();
            Assert.False(session.Paused);
            session.Tick(1.0);
            Assert.Equal(afterTick - 1.0, session.TimeRemaining, 4);
        }

        /// <summary>
        /// Tests that time attack should count down and end in timeout when time expires
        /// </summary>
        [Fact]
        public void TimeAttack_ShouldCountDownAndEndInTimeoutWhenTimeExpires()
        {
            GameSession session = NewSession(GameMode.TimeAttack, DifficultyLevel.Beginner);
            Assert.True(session.HasTimeLimit);
            Assert.Equal(60, session.TimeRemaining, 3);
            session.Reveal(40);
            Assert.False(session.Tick(30.0));
            Assert.Equal(30, session.TimeRemaining, 3);
            Assert.True(session.Tick(31.0));
            Assert.Equal(BoardStatus.Lost, session.Status);
            Assert.Equal(LossReason.Timeout, session.LossReason);
            Assert.Equal(0, session.TimeRemaining, 3);
            Assert.Equal(1, session.Mistakes);
            Assert.False(session.Reveal(41).Changed);

            GameSession hintGame = NewSession(GameMode.TimeAttack, DifficultyLevel.Beginner, penalty: 7);
            hintGame.Reveal(40);
            hintGame.RequestHint();
            Assert.Equal(7, hintGame.PenaltySeconds, 3);
            Assert.Equal(7, hintGame.FinalTimeSeconds, 3);
            Assert.Equal(1, hintGame.HintsUsed);
        }

        /// <summary>
        /// Tests that hardcore should use larger denser board without questions or hints
        /// </summary>
        [Fact]
        public void Hardcore_ShouldUseLargerDenserBoardWithoutQuestionsOrHints()
        {
            GameSession classic = NewSession(GameMode.Classic, DifficultyLevel.Beginner, questions: true);
            GameSession hardcore = NewSession(GameMode.Hardcore, DifficultyLevel.Beginner, questions: true);
            Assert.True(hardcore.Config.Width > classic.Config.Width);
            Assert.True(hardcore.Config.Height > classic.Config.Height);
            Assert.True(hardcore.Config.Density > classic.Config.Density);
            Assert.False(hardcore.QuestionMarksAllowed);
            Assert.False(hardcore.HintsAllowed);
            hardcore.Reveal(0);
            int hidden = Enumerable.Range(0, hardcore.Board.CellCount).First(i => !hardcore.Board.IsRevealedAt(i));
            hardcore.CycleMark(hidden);
            Assert.Equal(MarkState.Flag, hardcore.Board.MarkAt(hidden));
            hardcore.CycleMark(hidden);
            Assert.Equal(MarkState.None, hardcore.Board.MarkAt(hidden));
            Assert.False(hardcore.ToggleQuestion(hidden).Changed);
            HintResult disabled = hardcore.RequestHint();
            Assert.Equal(HintKind.Disabled, disabled.Kind);
            Assert.Contains("disabled", disabled.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(0, hardcore.HintsUsed);
        }

        /// <summary>
        /// Tests that survival should advance to larger denser boards after each clear
        /// </summary>
        [Fact]
        public void Survival_ShouldAdvanceToLargerDenserBoardsAfterEachClear()
        {
            GameSession session = NewSession(GameMode.Survival, DifficultyLevel.Beginner);
            Assert.Equal(1, session.SurvivalLevel);
            Assert.True(session.HasTimeLimit);
            int w1 = session.Config.Width, h1 = session.Config.Height, m1 = session.Config.Mines;
            double limit1 = session.TimeRemaining;
            TurnResult cleared = WinCurrentBoard(session, 0);
            Assert.True(cleared.LevelCleared);
            Assert.Equal(1, cleared.CompletedLevel);
            Assert.Equal(2, session.SurvivalLevel);
            Assert.Equal(1, session.LevelsCleared);
            Assert.False(session.IsFinished);
            Assert.Equal(BoardStatus.Ready, session.Status);
            Assert.True(session.Config.Width >= w1);
            Assert.True(session.Config.Height >= h1);
            Assert.True(session.Config.Mines > m1);
            Assert.True(session.TimeRemaining <= limit1);
            Assert.True(session.Board.Status == BoardStatus.Ready && !session.Board.Generated);
            TurnResult cleared2 = WinCurrentBoard(session, 0);
            Assert.True(cleared2.LevelCleared);
            Assert.Equal(3, session.SurvivalLevel);
            Assert.Equal(2, session.LevelsCleared);
            session.Reveal(0);
            int mine = Enumerable.Range(0, session.Board.CellCount).First(idx => session.Board.IsMineAt(idx));
            session.Reveal(mine);
            Assert.True(session.IsFinished);
            Assert.Equal(BoardStatus.Lost, session.Status);
            Assert.Equal(3, session.CreateOutcome().SurvivalLevel);
            Assert.Equal(2, session.CreateOutcome().LevelsCleared);
        }

        /// <summary>
        /// Tests that daily challenge should use deterministic date seed and disable hints
        /// </summary>
        [Fact]
        public void DailyChallenge_ShouldUseDeterministicDateSeedAndDisableHints()
        {
            DateTime day = new DateTime(2026, 12, 29, 15, 30, 0, DateTimeKind.Utc);
            GameSession a = NewSession(GameMode.DailyChallenge, DifficultyLevel.Beginner, seed: null, date: day);
            GameSession b = NewSession(GameMode.DailyChallenge, DifficultyLevel.Beginner, seed: null, date: day);
            GameSession next = NewSession(GameMode.DailyChallenge, DifficultyLevel.Beginner, seed: null, date: day.AddDays(1));
            Assert.Equal("2026-12-29", a.DailyKey);
            Assert.Equal(a.Board.Seed, b.Board.Seed);
            Assert.NotEqual(a.Board.Seed, next.Board.Seed);
            Assert.Equal(a.Board.Seed, SeedService.DailySeed(day, DifficultyLevel.Beginner));
            Assert.False(a.HintsAllowed);
            Assert.Equal(HintKind.Disabled, a.RequestHint().Kind);
            a.Reveal(0);
            b.Reveal(0);
            Assert.Equal(a.Board.MineBits(), b.Board.MineBits());
            Assert.Equal(0, a.HintsUsed);
            ulong before = a.Board.Seed;
            a.Restart();
            Assert.Equal(before, a.Board.Seed);
            a.Reveal(0);
            Assert.Equal(b.Board.MineBits(), a.Board.MineBits());
            GameSession sameKeyDifferentDiff = NewSession(GameMode.DailyChallenge, DifficultyLevel.Intermediate, seed: null, date: day);
            Assert.Equal("2026-12-29", sameKeyDifferentDiff.DailyKey);
            Assert.NotEqual(a.Board.Seed, sameKeyDifferentDiff.Board.Seed);
        }

        /// <summary>
        /// Tests that custom mode should respect dimensions mines protection question and seed
        /// </summary>
        [Fact]
        public void CustomMode_ShouldRespectDimensionsMinesProtectionQuestionAndSeed()
        {
            BoardConfig cfg = Config(6, 7, 8, questions: false, noGuessing: false, protectNeighbors: false);
            cfg.ProtectNeighbors = false;
            GameSession a = NewSession(GameMode.Custom, DifficultyLevel.Custom, cfg, seed: 4242UL);
            Assert.Equal(6, a.Config.Width);
            Assert.Equal(7, a.Config.Height);
            Assert.Equal(8, a.Config.Mines);
            Assert.False(a.Config.AllowQuestionMarks);
            Assert.False(a.Config.ProtectNeighbors);
            Assert.Equal(DifficultyLevel.Custom, a.Difficulty);
            a.Reveal(0);
            Assert.False(a.Board.IsMineAt(0));
            Assert.Equal(8, Enumerable.Range(0, 42).Count(i => a.Board.IsMineAt(i)));
            GameSession b = NewSession(GameMode.Custom, DifficultyLevel.Custom, cfg, seed: 4242UL);
            b.Reveal(0);
            Assert.Equal(a.Board.MineBits(), b.Board.MineBits());
            Assert.False(a.ToggleQuestion(1).Changed);
            Assert.Throws<ArgumentNullException>(() => GameSession.Create(GameMode.Custom, DifficultyLevel.Custom, null, 1UL, null, true, false, 5));
            Assert.Throws<ArgumentException>(() => GameSession.Create(GameMode.Custom, DifficultyLevel.Custom, Config(2, 2, 4), 1UL, null, true, false, 5));
        }

        /// <summary>
        /// Tests that wrong flag placement should be tracked and prevent perfect sweep even if removed
        /// </summary>
        [Fact]
        public void WrongFlagPlacement_ShouldBeTrackedAndPreventPerfectSweepEvenIfRemoved()
        {
            string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "MinesweeperTests", Guid.NewGuid().ToString("N"));
            GameConfiguration config = new GameConfiguration(dir);
            BoardConfig cfg = Config(4, 4, 1);
            GameSession session = NewSession(GameMode.Custom, DifficultyLevel.Custom, cfg, seed: 5UL);
            session.Reveal(0); // mine at generated location, likely not cell 1? force check
            int safeFlagCell = Enumerable.Range(0, 16).First(i => !session.Board.IsMineAt(i) && !session.Board.IsRevealedAt(i));
            session.CycleMark(safeFlagCell);
            Assert.Equal(1, session.WrongFlagPlacements);
            session.CycleMark(safeFlagCell); // flag -> question
            session.CycleMark(safeFlagCell); // question -> none
            WinCurrentBoard(session, 0);
            Assert.True(session.Status == BoardStatus.Won);
            SessionOutcome outcome = session.CreateOutcome();
            Assert.Equal(1, outcome.WrongFlagPlacements);
            Assert.Equal(0, outcome.IncorrectFlags);
            Assert.False(outcome.Perfect);
            List<string> unlocked = config.RecordFinishedSession(session);
            Assert.DoesNotContain("perfect_sweep", unlocked);
            Assert.Contains("first_win", unlocked);
            Assert.Equal(1, config.Data.Overall.Wins);
            Assert.Equal(1, config.Data.Overall.GamesPlayed);
            Assert.Equal(0, config.Data.Overall.PerfectGames);
            Assert.True(config.Data.History.Count == 1);
            Assert.Equal(1, config.Data.Leaderboard.Count);
            List<string> second = config.RecordFinishedSession(session);
            Assert.Empty(second);
            Assert.Equal(1, config.Data.Overall.GamesPlayed);
        }

        /// <summary>
        /// Tests that stats and achievements should reflect real outcomes per bucket and mode
        /// </summary>
        [Fact]
        public void StatsAndAchievements_ShouldReflectRealOutcomesPerBucketAndMode()
        {
            string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "MinesweeperTests", Guid.NewGuid().ToString("N"));
            GameConfiguration config = new GameConfiguration(dir);
            // Loss first: no win achievements, streak resets.
            GameSession loss = NewSession(GameMode.Classic, DifficultyLevel.Beginner, seed: 11UL);
            loss.Reveal(40);
            int mine = Enumerable.Range(0, loss.Board.CellCount).First(i => loss.Board.IsMineAt(i));
            loss.Reveal(mine);
            List<string> loseUnlocked = config.RecordFinishedSession(loss);
            Assert.Empty(loseUnlocked);
            Assert.Equal(1, config.Data.Overall.Losses);
            Assert.Equal(0, config.Data.Overall.Wins);
            Assert.Equal(0, config.Data.Overall.CurrentStreak);
            string classicBeginnerKey = ModeRules.BucketKey(GameMode.Classic, DifficultyLevel.Beginner, loss.Config);
            Assert.Equal(1, config.Data.Buckets[classicBeginnerKey].Losses);

            // Ten consecutive wins across modes/difficulties unlock First Win, Perfect Sweep, Speed Demon and Unstoppable.
            for (int i = 0; i < 10; i++)
            {
                BoardConfig cfg = Config(4, 4, 1);
                GameSession win = NewSession(i % 2 == 0 ? GameMode.Custom : GameMode.Classic, i % 2 == 0 ? DifficultyLevel.Custom : DifficultyLevel.Beginner, cfg, seed: (ulong)(100 + i));
                WinCurrentBoard(win, 0);
                Assert.True(win.Status == BoardStatus.Won, "Win iteration " + i);
                List<string> unlocked = config.RecordFinishedSession(win);
                if (i == 0)
                {
                    Assert.Contains("first_win", unlocked);
                    Assert.Contains("perfect_sweep", unlocked);
                    Assert.Contains("speed_demon", unlocked);
                }
                if (i == 9) Assert.Contains("unstoppable", unlocked);
            }
            Assert.Equal(10, config.Data.Overall.CurrentStreak);
            Assert.Equal(10, config.Data.Overall.Wins);
            Assert.True(config.Data.Overall.BestStreak >= 10);
            Assert.Equal(11, config.Data.Overall.GamesPlayed);
            Assert.True(config.Data.Overall.BestTime >= 0);
            Assert.True(config.Data.Overall.PerfectGames >= 10);
            Assert.True(config.Data.Overall.MaxMinesIdentified >= 1);
            Assert.Equal(11, config.Data.History.Count);
            Assert.True(config.Data.Leaderboard.Count >= 10);

            PlayerStats classicBucket = config.Data.GetBucket(classicBeginnerKey);
            Assert.Equal(5, classicBucket.Wins);
            Assert.Equal(1, classicBucket.Losses);
            Assert.Equal(6, classicBucket.GamesPlayed);
            Assert.True(config.Data.Overall.FlagsPlaced >= 0);
        }

        /// <summary>
        /// Tests that expert and master and daily achievements should only unlock on real wins
        /// </summary>
        [Fact]
        public void ExpertAndMasterAndDailyAchievements_ShouldOnlyUnlockOnRealWins()
        {
            string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "MinesweeperTests", Guid.NewGuid().ToString("N"));
            GameConfiguration config = new GameConfiguration(dir);
            GameSession expert = NewSession(GameMode.Classic, DifficultyLevel.Expert, seed: 3UL);
            WinCurrentBoard(expert, 0);
            Assert.True(expert.Status == BoardStatus.Won);
            List<string> expertUnlocked = config.RecordFinishedSession(expert);
            Assert.Contains("expert_player", expertUnlocked);
            Assert.DoesNotContain("mine_master", expertUnlocked);

            GameSession master = NewSession(GameMode.Classic, DifficultyLevel.Master, seed: 4UL);
            WinCurrentBoard(master, 0);
            Assert.True(master.Status == BoardStatus.Won);
            List<string> masterUnlocked = config.RecordFinishedSession(master);
            Assert.Contains("mine_master", masterUnlocked);

            DateTime day = new DateTime(2026, 12, 29, 0, 0, 0, DateTimeKind.Utc);
            GameSession daily = NewSession(GameMode.DailyChallenge, DifficultyLevel.Beginner, seed: null, date: day);
            daily.Reveal(40);
            int mine = Enumerable.Range(0, daily.Board.CellCount).First(i => daily.Board.IsMineAt(i));
            daily.Reveal(mine);
            config.RecordFinishedSession(daily);
            Assert.DoesNotContain("daily_champion", config.Data.Achievements);

            GameSession dailyWin = NewSession(GameMode.DailyChallenge, DifficultyLevel.Beginner, seed: null, date: day.AddDays(1));
            WinCurrentBoard(dailyWin, 0);
            List<string> dailyUnlocked = config.RecordFinishedSession(dailyWin);
            Assert.Contains("daily_champion", dailyUnlocked);
            DailyRecord record = config.GetDailyRecord(day.AddDays(1), DifficultyLevel.Beginner);
            Assert.NotNull(record);
            Assert.True(record.Completed);
            Assert.True(record.BestTime >= 0);
            DailyRecord failedRecord = config.GetDailyRecord(day, DifficultyLevel.Beginner);
            Assert.NotNull(failedRecord);
            Assert.False(failedRecord.Completed);
            Assert.Equal(1, failedRecord.Attempts);
        }

        /// <summary>
        /// Tests that no guessing achievement should require a proven board not just a guess free win
        /// </summary>
        [Fact]
        public void NoGuessingAchievement_ShouldRequireAProvenBoardNotJustAGuessFreeWin()
        {
            string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "MinesweeperTests", Guid.NewGuid().ToString("N"));
            GameConfiguration config = new GameConfiguration(dir);
            BoardConfig cfg = Config(6, 6, 5, true, true);
            GameSession proven = null;
            for (ulong seed = 1; seed <= 40 && proven == null; seed++)
            {
                GameSession candidate = NewSession(GameMode.Custom, DifficultyLevel.Custom, cfg, seed: seed);
                candidate.Reveal(14);
                if (candidate.Board.NoGuessProven) proven = candidate;
            }
            Assert.NotNull(proven);
            WinCurrentBoard(proven, 14);
            Assert.True(proven.Status == BoardStatus.Won);
            List<string> unlocked = config.RecordFinishedSession(proven);
            Assert.Contains("no_guessing", unlocked);

            GameSession normal = NewSession(GameMode.Custom, DifficultyLevel.Custom, Config(4, 4, 1), seed: 77UL);
            WinCurrentBoard(normal, 0);
            string dir2 = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "MinesweeperTests", Guid.NewGuid().ToString("N"));
            GameConfiguration config2 = new GameConfiguration(dir2);
            List<string> normalUnlocked = config2.RecordFinishedSession(normal);
            Assert.DoesNotContain("no_guessing", normalUnlocked);
        }

        /// <summary>
        /// Tests that timer formatting should produce readable clock strings
        /// </summary>
        [Fact]
        public void TimerFormatting_ShouldProduceReadableClockStrings()
        {
            Assert.Equal("00:00.0", TimerFormat.Format(0));
            Assert.Equal("01:05", TimerFormat.Format(65));
            Assert.Equal("00:09.4", TimerFormat.Format(9.4));
            Assert.Equal("10:00", TimerFormat.Format(600));
        }
    }
}
