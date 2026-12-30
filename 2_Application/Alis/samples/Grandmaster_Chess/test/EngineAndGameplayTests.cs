using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Sample.GrandmasterChess;
using Xunit;

namespace Alis.Sample.GrandmasterChess.Tests
{
    /// <summary>
    /// The engine and gameplay tests class
    /// </summary>
    public sealed class EngineAndGameplayTests
    {
        /// <summary>
        /// Parses the fen
        /// </summary>
        /// <param name="fen">The fen</param>
        /// <returns>The chess position</returns>
        private static ChessPosition Parse(string fen) => FENManager.Parse(fen);

        /// <summary>
        /// Plays the match using the specified match
        /// </summary>
        /// <param name="match">The match</param>
        /// <param name="sans">The sans</param>
        /// <returns>The match</returns>
        private static ChessMatch PlayMatch(ChessMatch match, params string[] sans)
        {
            foreach (string san in sans)
            {
                Assert.True(PGNManager.TryParseSan(match.Position, san, out ChessMove move), "Illegal test move " + san);
                Assert.True(match.TryMakeMove(move), "Match rejected legal move " + san);
            }
            return match;
        }

        /// <summary>
        /// Tests that ai profiles should be distinct and bounded
        /// </summary>
        [Fact]
        public void Ai_Profiles_ShouldBeDistinctAndBounded()
        {
            IReadOnlyList<EngineProfile> profiles = ChessEngine.AllProfiles;
            Assert.Equal(6, profiles.Count);
            Assert.Equal(Enumerable.Range(1, 6), profiles.Select(p => (int)p.Level));
            Assert.Equal(1, profiles[0].MaxDepth);
            Assert.True(profiles[5].MaxDepth > profiles[2].MaxDepth);
            Assert.True(profiles[5].TimeMilliseconds > profiles[0].TimeMilliseconds);
            Assert.True(profiles[0].BlunderChance > profiles[1].BlunderChance);
            Assert.Equal(0.0, profiles[3].BlunderChance);
            Assert.True(ChessEngine.GetProfile(DifficultyLevel.Master).TimeMilliseconds <= 3000);
        }

        /// <summary>
        /// Tests that ai should always return a legal move for every difficulty
        /// </summary>
        [Fact]
        public void Ai_ShouldAlwaysReturnALegalMoveForEveryDifficulty()
        {
            string[] fens =
            {
                FENManager.StartFen,
                "r1bqkbnr/pppp1ppp/2n5/4p3/2B1P3/5N2/PPPP1PPP/RNBQK2R w KQkq - 4 4",
                "8/8/8/8/8/8/6k1/4K2R w - - 0 1",
                "7k/5Q2/6K1/8/8/8/8/8 b - - 0 1"
            };
            foreach (string fen in fens)
            {
                ChessPosition pos = Parse(fen);
                List<ChessMove> legal = MoveGenerator.GenerateLegalMoves(pos);
                foreach (DifficultyLevel level in Enum.GetValues(typeof(DifficultyLevel)))
                {
                    SearchResult result = ChessEngine.FindBestMove(pos, level, 60);
                    if (legal.Count == 0)
                    {
                        Assert.False(result.LegalFound);
                        continue;
                    }
                    Assert.True(result.LegalFound, "No move returned for " + fen + " at " + level);
                    Assert.Contains(legal, m => m.Equals(result.BestMove));
                    Assert.True(result.Nodes >= 0);
                    Assert.True(result.ElapsedMilliseconds <= 1500);
                    Assert.Equal(fen, FENManager.ToFen(pos));
                }
            }
        }

        /// <summary>
        /// Tests that ai normal should find mate in one and win a hanging queen
        /// </summary>
        [Fact]
        public void Ai_NormalShouldFindMateInOneAndWinAHangingQueen()
        {
            ChessPosition mate = Parse("6k1/5ppp/8/8/8/8/5PPP/3Q2K1 w - - 0 1");
            SearchResult mateResult = ChessEngine.FindBestMove(mate, DifficultyLevel.Normal, 250);
            Assert.Equal("Qd8#", PGNManager.ToSan(mate, mateResult.BestMove));
            Assert.Equal(1, mateResult.MateIn);
            Assert.True(mateResult.Score > 29000);

            ChessPosition hanging = Parse("4k3/8/8/8/3q4/8/8/3QK3 w - - 0 1");
            SearchResult capture = ChessEngine.FindBestMove(hanging, DifficultyLevel.Normal, 250);
            Assert.Equal("Qxd4", PGNManager.ToSan(hanging, capture.BestMove));
            Assert.True(capture.Score > 500);
            Assert.True(capture.Depth >= 2);
        }

        /// <summary>
        /// Tests that ai search should use iterative deepening and transposition table
        /// </summary>
        [Fact]
        public void Ai_SearchShouldUseIterativeDeepeningAndTranspositionTable()
        {
            AlphaBetaSearch shallow = new AlphaBetaSearch(ChessPosition.StartPosition());
            SearchResult r1 = shallow.Search(1, 300, System.Threading.CancellationToken.None);
            Assert.Equal(1, r1.Depth);
            Assert.True(r1.Nodes > 0);
            AlphaBetaSearch deeper = new AlphaBetaSearch(ChessPosition.StartPosition());
            SearchResult r3 = deeper.Search(3, 1000, System.Threading.CancellationToken.None);
            Assert.True(r3.Depth >= 1);
            Assert.True(r3.Nodes > r1.Nodes);
            Assert.True(deeper.Table.Stores >= 0);
            TranspositionTable table = new TranspositionTable(10);
            ChessMove move = MoveGenerator.GenerateLegalMoves(ChessPosition.StartPosition())[0];
            table.Store(12345UL, 4, 55, TranspositionTable.Exact, move);
            Assert.True(table.TryProbe(12345UL, out TTEntry entry));
            Assert.Equal(4, entry.Depth);
            Assert.Equal(55, entry.Score);
            Assert.Equal(move, entry.BestMove);
            Assert.False(table.TryProbe(999UL, out _));
            Assert.Equal(1024, table.Capacity);
        }

        /// <summary>
        /// Tests that ai analysis should classify moves against the engine choice
        /// </summary>
        [Fact]
        public void Ai_Analysis_ShouldClassifyMovesAgainstTheEngineChoice()
        {
            ChessPosition before = Parse("4k3/8/8/8/3q4/8/8/3QK3 w - - 0 1");
            Assert.True(PGNManager.TryParseSan(before, "Qxd4", out ChessMove best));
            MoveAnalysis excellent = ChessEngine.AnalyzeMove(before, best, 90);
            Assert.True(excellent.WasBestMove);
            Assert.Equal(MoveQuality.Excellent, excellent.Quality);
            Assert.Equal("Qxd4", excellent.PlayedSan);

            Assert.True(PGNManager.TryParseSan(before, "Qa4", out ChessMove blunder));
            MoveAnalysis bad = ChessEngine.AnalyzeMove(before, blunder, 90);
            Assert.False(bad.WasBestMove);
            Assert.Equal(MoveQuality.Blunder, bad.Quality);
            Assert.True(bad.CentipawnLoss > 300);
            Assert.Contains("estimate only", bad.Summary, StringComparison.OrdinalIgnoreCase);
            Assert.Equal("Grave error", ChessEngine.QualityName(MoveQuality.Blunder));
            Assert.False(string.IsNullOrEmpty(ChessEngine.EvaluationSummary(0, true)));
        }

        /// <summary>
        /// Tests that clocks should tick independent sides add increment and flag
        /// </summary>
        [Fact]
        public void Clocks_ShouldTickIndependentSidesAddIncrementAndFlag()
        {
            ClockManager clock = new ClockManager(TimeControl.Preset(TimeControlKind.Blitz, "Blitz 1+2", 60, 2));
            Assert.True(clock.Enabled);
            Assert.Equal(PieceColor.None, clock.Tick(5.5, PieceColor.White));
            Assert.Equal(54500, clock.WhiteMilliseconds, 3);
            Assert.Equal(60000, clock.BlackMilliseconds, 3);
            clock.AddIncrement(PieceColor.White);
            Assert.Equal(56500, clock.WhiteMilliseconds, 3);
            Assert.Equal(PieceColor.None, clock.Tick(30, PieceColor.Black));
            Assert.Equal(30000, clock.BlackMilliseconds, 3);
            Assert.Equal(PieceColor.Black, clock.Tick(31, PieceColor.Black));
            Assert.Equal(0, clock.BlackMilliseconds, 3);
            Assert.Equal("00:56", ClockManager.Format(56500));
            Assert.Equal("00:18.5", ClockManager.Format(18500));
            Assert.Equal("01:03", ClockManager.Format(63000));
            ClockManager none = new ClockManager(TimeControl.None());
            Assert.False(none.Enabled);
            Assert.Equal(PieceColor.None, none.Tick(999, PieceColor.White));

            ChessMatch lost = ChessMatch.Create(GameMode.Local, PieceColor.White, DifficultyLevel.Normal,
                TimeControl.Preset(TimeControlKind.Bullet, "Bullet 1+0", 1, 0), "A", "B");
            lost.Tick(1.2);
            Assert.True(lost.IsFinished);
            Assert.Equal(TerminationReason.Timeout, lost.Outcome.Reason);
            Assert.Equal(GameResultKind.BlackWins, lost.Outcome.Result);

            // Flag fall with no mating material for the opponent is a draw under FIDE rules.
            ChessMatch draw = ChessMatch.Create(GameMode.Local, PieceColor.White, DifficultyLevel.Normal,
                TimeControl.Preset(TimeControlKind.Bullet, "Bullet 1+0", 1, 0), "A", "B", "7k/8/8/8/8/8/8/K7 w - - 0 1");
            draw.Tick(1.2);
            Assert.True(draw.IsFinished);
            Assert.Equal(TerminationReason.Timeout, draw.Outcome.Reason);
            Assert.Equal(GameResultKind.Draw, draw.Outcome.Result);
        }

        /// <summary>
        /// Tests that local match should enforce rules turn flow history and mate
        /// </summary>
        [Fact]
        public void LocalMatch_ShouldEnforceRulesTurnFlowHistoryAndMate()
        {
            ChessMatch match = ChessMatch.Create(GameMode.Local, PieceColor.White, DifficultyLevel.Normal, TimeControl.None(), "White Player", "Black Player");
            ChessMove illegal = new ChessMove(0, 16); // rook cannot jump over the pawn on a2
            Assert.False(match.TryMakeMove(illegal));
            PlayMatch(match, "e4", "e5", "Bc4", "Nc6", "Qh5", "Nf6", "Qxf7#");
            Assert.True(match.IsFinished);
            Assert.Equal(GameResultKind.WhiteWins, match.Outcome.Result);
            Assert.Equal(TerminationReason.Checkmate, match.Outcome.Reason);
            Assert.Equal("1-0", match.Outcome.Result.ResultText());
            Assert.Equal(7, match.MovesPlayedTotal);
            Assert.Equal("Qxf7#", match.History.Records[match.History.TotalPlies - 1].San);
            Assert.False(match.TryMakeMove(new ChessMove(0, 1)));
            Assert.Contains("1-0", match.ExportPgn());

            Assert.True(match.JumpToPly(4));
            Assert.False(match.IsFinished);
            Assert.Equal("r1bqkbnr/pppp1ppp/2n5/4p3/2B1P3/8/PPPP1PPP/RNBQK1NR w KQkq - 2 3", match.Fen);
            Assert.True(match.JumpToPly(7));
            Assert.True(match.IsFinished);
            Assert.Equal(7, match.History.TotalPlies);
            Assert.Equal(7, match.History.Records.Count);

            ChessMatch undoTarget = ChessMatch.Create(GameMode.Local, PieceColor.White, DifficultyLevel.Normal, TimeControl.None(), "A", "B");
            PlayMatch(undoTarget, "e4", "e5", "Nf3");
            Assert.True(undoTarget.UndoLast());
            Assert.Equal(3, undoTarget.History.TotalPlies);
            Assert.Equal(2, undoTarget.History.CurrentPly);
            Assert.True(undoTarget.RedoNext());
            Assert.Equal(3, undoTarget.History.CurrentPly);
        }

        /// <summary>
        /// Tests that match resign draw claim and ai turn rules should work
        /// </summary>
        [Fact]
        public void MatchResignDrawClaimAndAiTurnRules_ShouldWork()
        {
            ChessMatch ai = ChessMatch.Create(GameMode.VsAI, PieceColor.White, DifficultyLevel.Normal, TimeControl.None(), null, null);
            Assert.False(ai.IsAiTurn);
            Assert.False(ai.TryMakeMove(MoveGenerator.GenerateLegalMoves(ai.Position)[0], true)); // AI cannot move for human
            ai.Resign(PieceColor.White);
            Assert.True(ai.IsFinished);
            Assert.False(ai.Outcome.PlayerWon);
            Assert.Equal(GameResultKind.BlackWins, ai.Outcome.Result);

            ChessMatch draw = ChessMatch.Create(GameMode.Local, PieceColor.White, DifficultyLevel.Normal, TimeControl.None(), "A", "B");
            PlayMatch(draw, "Nf3", "Nf6", "Ng1", "Ng8", "Nf3", "Nf6", "Ng1", "Ng8");
            Assert.True(draw.ClaimDraw());
            Assert.Equal(TerminationReason.ThreefoldClaim, draw.Outcome.Reason);
            Assert.Equal(GameResultKind.Draw, draw.Outcome.Result);
            Assert.False(draw.ClaimDraw());

            ChessMatch resigned = ChessMatch.Create(GameMode.Local, PieceColor.White, DifficultyLevel.Normal, TimeControl.None(), "A", "B");
            PlayMatch(resigned, "e4", "e5");
            resigned.Resign(PieceColor.Black);
            Assert.Equal(TerminationReason.Resignation, resigned.Outcome.Reason);
            Assert.True(resigned.JumpToPly(1));
            Assert.False(resigned.IsFinished);
            Assert.True(resigned.JumpToPly(2));
            Assert.True(resigned.IsFinished);
            Assert.Equal(TerminationReason.Resignation, resigned.Outcome.Reason);
            Assert.Equal(GameResultKind.WhiteWins, resigned.Outcome.Result);

            ChessMatch agree = ChessMatch.Create(GameMode.Local, PieceColor.White, DifficultyLevel.Normal, TimeControl.None(), "A", "B");
            agree.AgreeDraw();
            Assert.Equal(TerminationReason.Agreement, agree.Outcome.Reason);
            Assert.Equal(GameResultKind.Draw, agree.Outcome.Result);

            ChessMatch insufficient = ChessMatch.Create(GameMode.Local, PieceColor.White, DifficultyLevel.Normal, TimeControl.None(), "A", "B", "7k/8/8/8/8/8/8/KB6 w - - 0 1");
            PlayMatch(insufficient, "Bd3");
            Assert.True(insufficient.IsFinished);
            Assert.Equal(TerminationReason.InsufficientMaterial, insufficient.Outcome.Reason);
            Assert.Equal(GameResultKind.Draw, insufficient.Outcome.Result);

            ChessMatch turn = ChessMatch.Create(GameMode.VsAI, PieceColor.Black, DifficultyLevel.Normal, TimeControl.None(), "Human", "AI");
            Assert.True(turn.IsAiTurn);
            ChessMove e4 = MoveGenerator.GenerateLegalMoves(turn.Position).Single(m => m.To == 36);
            Assert.False(turn.TryMakeMove(e4, false)); // human is black, white AI must move
            Assert.True(turn.TryMakeMove(e4, true));
            Assert.False(turn.IsAiTurn);
            Assert.True(turn.IsHumanTurn);
        }

        /// <summary>
        /// Tests that analysis and free play should explore variations at earlier plies
        /// </summary>
        [Fact]
        public void AnalysisAndFreePlay_ShouldExploreVariationsAtEarlierPlies()
        {
            ChessMatch analysis = ChessMatch.Create(GameMode.Analysis, PieceColor.White, DifficultyLevel.Normal, TimeControl.None(), "W", "B");
            PlayMatch(analysis, "e4", "e5", "Nf3", "Nc6");
            Assert.True(analysis.JumpToPly(1));
            Assert.False(analysis.ViewingLivePosition);
            Assert.True(analysis.IsOngoing);
            Assert.True(PGNManager.TryParseSan(analysis.Position, "c5", out ChessMove sicilian));
            Assert.True(analysis.TryMakeMove(sicilian));
            Assert.Equal(2, analysis.History.TotalPlies);
            Assert.Equal(2, analysis.History.CurrentPly);
            Assert.Equal("c5", analysis.History.Records[1].San);
            Assert.Equal(PieceColor.White, analysis.Position.SideToMove);

            ChessMatch free = ChessMatch.Create(GameMode.FreePlay, PieceColor.White, DifficultyLevel.Normal, TimeControl.None(), "W", "B");
            PlayMatch(free, "d4", "d5");
            Assert.True(free.JumpToPly(1));
            Assert.True(PGNManager.TryParseSan(free.Position, "Nf6", out ChessMove reply));
            Assert.True(free.TryMakeMove(reply));
            Assert.Equal(2, free.History.TotalPlies);
            Assert.Equal("Nf6", free.History.Records[1].San);
        }

        /// <summary>
        /// Tests that puzzle library should cover every category and all accepted lines must be legal and correct
        /// </summary>
        [Fact]
        public void PuzzleLibrary_ShouldCoverEveryCategoryAndAllAcceptedLinesMustBeLegalAndCorrect()
        {
            IReadOnlyList<PuzzleDefinition> all = PuzzleManager.All;
            Assert.True(all.Count >= 12);
            Assert.Equal(Enum.GetValues(typeof(PuzzleCategory)).Length, all.Select(p => p.Category).Distinct().Count());
            Assert.Equal(all.Count, all.Select(p => p.Id).Distinct().Count());
            foreach (PuzzleDefinition puzzle in all)
            {
                Assert.False(string.IsNullOrWhiteSpace(puzzle.Title));
                Assert.False(string.IsNullOrWhiteSpace(puzzle.Explanation));
                Assert.NotEmpty(puzzle.AcceptedLines);
                foreach (List<string> line in puzzle.AcceptedLines)
                {
                    Assert.NotEmpty(line);
                    ChessPosition pos = FENManager.Parse(puzzle.Fen);
                    PieceColor starter = pos.SideToMove;
                    ChessPosition end = OpeningManager.ApplySanMoves(pos, line, out string error);
                    Assert.True(string.IsNullOrEmpty(error), puzzle.Id + ": " + error);
                    if (puzzle.IsMate)
                    {
                        GameStatus status = ChessRules.Evaluate(end);
                        Assert.True(status.IsCheckmate, puzzle.Id + " line " + string.Join(" ", line) + " did not end in checkmate.");
                        Assert.Equal(starter, status.Result == GameResultKind.WhiteWins ? PieceColor.White : PieceColor.Black);
                    }
                }
                PuzzleSession session = new PuzzleSession(puzzle);
                Assert.Equal(starterOf(puzzle), session.Match.Position.SideToMove);
                List<string> first = puzzle.AcceptedLines[0];
                int guard = 0;
                while (!session.Solved && !session.Failed && guard++ < 16)
                {
                    int step = session.ExpectedPly;
                    if (step >= first.Count) break;
                    Assert.True(PGNManager.TryParseSan(session.Match.Position, first[step], out ChessMove move), puzzle.Id + " step " + step);
                    session.TryMove(move);
                }
                Assert.True(session.Solved, puzzle.Id + " was not marked solved. " + session.Feedback);
                Assert.True(session.EarnedPoints() > 0);
            }
        }

        /// <summary>
        /// Starters the of using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <returns>The piece color</returns>
        private static PieceColor starterOf(PuzzleDefinition p) => FENManager.Parse(p.Fen).SideToMove;

        /// <summary>
        /// Tests that puzzle session should reject wrong moves and support restart hints
        /// </summary>
        [Fact]
        public void PuzzleSession_ShouldRejectWrongMovesAndSupportRestartHints()
        {
            PuzzleDefinition puzzle = PuzzleManager.Get("p01");
            PuzzleSession session = new PuzzleSession(puzzle);
            Assert.Equal(0, session.ExpectedPly);
            Assert.True(PGNManager.TryParseSan(session.Match.Position, "Ra2", out ChessMove wrong));
            Assert.False(session.TryMove(wrong));
            Assert.True(session.Failed);
            Assert.False(session.Solved);
            session.Restart();
            Assert.False(session.Failed);
            string hint = session.Hint();
            Assert.Contains("R", hint);
            Assert.Equal(1, session.HintsUsed);
            Assert.True(PGNManager.TryParseSan(session.Match.Position, "Ra8#", out ChessMove right));
            Assert.True(session.TryMove(right));
            Assert.True(session.Solved);
            Assert.True(session.EarnedPoints() < puzzle.Points);
            Assert.True(puzzle.Points - 25 == session.EarnedPoints());
        }

        /// <summary>
        /// Tests that training lessons should all be solvable and tracked
        /// </summary>
        [Fact]
        public void TrainingLessons_ShouldAllBeSolvableAndTracked()
        {
            IReadOnlyList<TrainingLesson> lessons = TrainingManager.All;
            Assert.True(lessons.Count >= 6);
            foreach (TrainingLesson lesson in lessons)
            {
                PuzzleSession session = new PuzzleSession(lesson.Exercise);
                List<string> line = lesson.Exercise.AcceptedLines[0];
                int guard = 0;
                while (!session.Solved && !session.Failed && guard++ < 12)
                {
                    int step = session.ExpectedPly;
                    if (step >= line.Count) break;
                    Assert.True(PGNManager.TryParseSan(session.Match.Position, line[step], out ChessMove move), lesson.Title + " " + line[step]);
                    session.TryMove(move);
                }
                Assert.True(session.Solved, lesson.Title + ": " + session.Feedback);
                string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ChessTests", Guid.NewGuid().ToString("N"));
                GameConfiguration config = new GameConfiguration(dir);
                config.RecordPuzzleSession(session, true, lesson);
                Assert.Contains(lesson.Exercise.Id, config.Data.CompletedLessons);
                Assert.True(System.IO.File.Exists(SaveManager.SavePath(dir)));
            }
        }

        /// <summary>
        /// Tests that opening library should contain required openings with valid main lines and variations
        /// </summary>
        [Fact]
        public void OpeningLibrary_ShouldContainRequiredOpeningsWithValidMainLinesAndVariations()
        {
            IReadOnlyList<OpeningDefinition> all = OpeningManager.All;
            Assert.True(all.Count >= 10);
            string[] required = { "Spanish", "Italian", "Queen's Gambit", "Sicilian", "French", "Caro-Kann", "King's Indian", "Slav", "English", "Réti" };
            foreach (string name in required)
                Assert.Contains(all, o => o.Name.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0);
            foreach (OpeningDefinition o in all)
            {
                Assert.NotEmpty(o.MovesSan);
                Assert.True(o.Variations.Count >= 2, o.Name);
                Assert.False(string.IsNullOrWhiteSpace(o.Description));
                ChessPosition end = OpeningManager.ApplySanMoves(ChessPosition.StartPosition(), o.MovesSan, out string error);
                Assert.True(string.IsNullOrEmpty(error), o.Name + ": " + error);
                Assert.Equal(o.ResultingFen, FENManager.ToFen(end));
                Assert.True(FENManager.TryParse(o.ResultingFen, out _, out _));
                Assert.NotEqual(FENManager.StartFen, o.ResultingFen);
            }
            OpeningDefinition spanish = all.First(o => o.Id == "spanish");
            ChessMatch explorer = OpeningManager.CreateExplorer(spanish, 0);
            Assert.Equal(0, explorer.History.CurrentPly);
            Assert.True(PGNManager.TryParseSan(explorer.Position, spanish.MovesSan[0], out ChessMove m1));
            Assert.True(explorer.TryMakeMove(m1));
            Assert.True(PGNManager.TryParseSan(explorer.Position, spanish.MovesSan[1], out ChessMove m2));
            Assert.True(explorer.TryMakeMove(m2));
            Assert.Equal(2, explorer.History.TotalPlies);
            Assert.True(explorer.JumpToPly(1));
            Assert.Equal(1, explorer.History.CurrentPly);
            Assert.True(explorer.JumpToPly(2));
            Assert.Equal(2, explorer.History.TotalPlies);
        }
    }
}
