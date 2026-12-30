// --------------------------------------------------------------------------
//  File:ChessEngine.cs
//  Alis: GRANDMASTER CHESS - public AI engine, difficulty profiles and move analysis
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Alis.Sample.GrandmasterChess
{
    /// <summary>
    /// The engine profile class
    /// </summary>
    public sealed class EngineProfile
    {
        /// <summary>
        /// The level
        /// </summary>
        public DifficultyLevel Level;
        /// <summary>
        /// The name
        /// </summary>
        public string Name;
        /// <summary>
        /// The max depth
        /// </summary>
        public int MaxDepth;
        /// <summary>
        /// The time milliseconds
        /// </summary>
        public int TimeMilliseconds;
        /// <summary>
        /// The blunder chance
        /// </summary>
        public double BlunderChance;
        /// <summary>
        /// The candidate window
        /// </summary>
        public int CandidateWindow;
        /// <summary>
        /// The description
        /// </summary>
        public string Description;
    }

    /// <summary>
    /// The move quality enum
    /// </summary>
    public enum MoveQuality { /// <summary>
/// The excellent move quality
/// </summary>
Excellent, /// <summary>
/// The good move quality
/// </summary>
Good, /// <summary>
/// The inaccuracy move quality
/// </summary>
Inaccuracy, /// <summary>
/// The mistake move quality
/// </summary>
Mistake, /// <summary>
/// The blunder move quality
/// </summary>
Blunder }

    /// <summary>
    /// The move analysis class
    /// </summary>
    public sealed class MoveAnalysis
    {
        /// <summary>
        /// The played san
        /// </summary>
        public string PlayedSan;
        /// <summary>
        /// The best san
        /// </summary>
        public string BestSan;
        /// <summary>
        /// The evaluation before white
        /// </summary>
        public int EvaluationBeforeWhite;
        /// <summary>
        /// The evaluation after white
        /// </summary>
        public int EvaluationAfterWhite;
        /// <summary>
        /// The centipawn loss
        /// </summary>
        public int CentipawnLoss;
        /// <summary>
        /// The quality
        /// </summary>
        public MoveQuality Quality;
        /// <summary>
        /// The was best move
        /// </summary>
        public bool WasBestMove;
        /// <summary>
        /// The forced mate found
        /// </summary>
        public bool ForcedMateFound;
        /// <summary>
        /// The summary
        /// </summary>
        public string Summary;
    }

    /// <summary>Negamax AI with six genuinely different difficulty profiles and time-bounded search.</summary>
    public static class ChessEngine
    {
        /// <summary>
        /// The mate score
        /// </summary>
        public const int MateThreshold = AlphaBetaSearch.MateScore - 1000;
        /// <summary>
        /// The description
        /// </summary>
        private static readonly EngineProfile[] Profiles =
        {
            new EngineProfile { Level = DifficultyLevel.Beginner, Name = "Beginner", MaxDepth = 1, TimeMilliseconds = 40, BlunderChance = 0.45, CandidateWindow = 180, Description = "Sees one ply, often chooses an imprecise legal move and gives away material in simple positions." },
            new EngineProfile { Level = DifficultyLevel.Easy, Name = "Easy", MaxDepth = 2, TimeMilliseconds = 90, BlunderChance = 0.16, CandidateWindow = 90, Description = "Spots simple captures and avoids obvious free losses most of the time." },
            new EngineProfile { Level = DifficultyLevel.Normal, Name = "Normal", MaxDepth = 3, TimeMilliseconds = 260, BlunderChance = 0.0, CandidateWindow = 0, Description = "Evaluates exchanges, immediate threats and short tactical combinations." },
            new EngineProfile { Level = DifficultyLevel.Hard, Name = "Hard", MaxDepth = 4, TimeMilliseconds = 650, BlunderChance = 0.0, CandidateWindow = 0, Description = "Deeper search with quiescence, killer moves and positional evaluation." },
            new EngineProfile { Level = DifficultyLevel.Expert, Name = "Expert", MaxDepth = 6, TimeMilliseconds = 1300, BlunderChance = 0.0, CandidateWindow = 0, Description = "Strong tactical search within a strict time budget and transposition table." },
            new EngineProfile { Level = DifficultyLevel.Master, Name = "Master", MaxDepth = 12, TimeMilliseconds = 2600, BlunderChance = 0.0, CandidateWindow = 0, Description = "Maximum iterative-deepening search allowed by the response-time budget." }
        };

        /// <summary>
        /// Gets the profile using the specified level
        /// </summary>
        /// <param name="level">The level</param>
        /// <returns>The engine profile</returns>
        public static EngineProfile GetProfile(DifficultyLevel level)
        {
            int i = Math.Max(1, Math.Min(6, (int)level)) - 1;
            return Profiles[i];
        }

        /// <summary>
        /// Gets the value of the all profiles
        /// </summary>
        public static IReadOnlyList<EngineProfile> AllProfiles => Profiles;

        /// <summary>Selects a legal move for the side to move. The passed position is never modified.</summary>
        public static SearchResult FindBestMove(ChessPosition position, DifficultyLevel level, int timeOverrideMs = 0, CancellationToken token = default(CancellationToken))
        {
            if (position == null) throw new ArgumentNullException(nameof(position));
            EngineProfile profile = GetProfile(level);
            ChessPosition clone = position.Clone();
            List<ChessMove> legal = MoveGenerator.GenerateLegalMoves(clone);
            SearchResult result = new SearchResult();
            if (legal.Count == 0) return result;
            if (token.IsCancellationRequested) return new SearchResult { BestMove = legal[0], RootMoves = { new RootMoveScore { Move = legal[0], San = PGNManager.ToSan(clone, legal[0]) } } };

            AlphaBetaSearch search = new AlphaBetaSearch(clone);
            int budget = timeOverrideMs > 0 ? timeOverrideMs : profile.TimeMilliseconds;
            result = search.Search(profile.MaxDepth, budget, token);
            if (result.RootMoves.Count == 0)
                result.RootMoves.Add(new RootMoveScore { Move = result.BestMove, San = PGNManager.ToSan(clone, result.BestMove) });

            if (token.IsCancellationRequested) return result;
            if (!LegalMoveGenerator.IsLegal(clone, result.BestMove))
            {
                result.BestMove = legal[0];
                return result;
            }

            int bestScore = result.Score;
            bool forcedMate = Math.Abs(bestScore) >= MateThreshold;
            if (profile.BlunderChance > 0.0 && !forcedMate && legal.Count > 1)
            {
                Random rng = new Random(unchecked((int)(position.Hash ^ (ulong)position.FullmoveNumber * 7919UL)));
                if (rng.NextDouble() < profile.BlunderChance)
                {
                    int idx = rng.Next(legal.Count);
                    result.BestMove = legal[idx];
                    result.MateIn = 0;
                    return result;
                }
                if (profile.CandidateWindow > 0 && result.RootMoves.Count > 1)
                {
                    List<RootMoveScore> pool = new List<RootMoveScore>();
                    for (int i = 0; i < result.RootMoves.Count; i++)
                        if (result.RootMoves[i].Score >= bestScore - profile.CandidateWindow) pool.Add(result.RootMoves[i]);
                    if (pool.Count > 1)
                    {
                        RootMoveScore pick = pool[rng.Next(pool.Count)];
                        result.BestMove = pick.Move;
                        result.Score = pick.Score;
                        result.MateIn = 0;
                    }
                }
            }
            return result;
        }

        /// <summary>Runs a search on a worker thread so rendering and clocks are never blocked.</summary>
        public static Task<SearchResult> FindBestMoveAsync(ChessPosition position, DifficultyLevel level, CancellationToken token = default(CancellationToken))
        {
            ChessPosition snapshot = position.Clone();
            return Task.Run(() => FindBestMove(snapshot, level, 0, token), token);
        }

        /// <summary>
        /// Formats the score using the specified score
        /// </summary>
        /// <param name="score">The score</param>
        /// <param name="sideToMoveIsWhite">The side to move is white</param>
        /// <param name="mateIn">The mate in</param>
        /// <returns>The string</returns>
        public static string FormatScore(int score, bool sideToMoveIsWhite, int mateIn)
        {
            if (mateIn != 0) return "M" + Math.Abs(mateIn);
            int white = sideToMoveIsWhite ? score : -score;
            double pawns = white / 100.0;
            return (pawns >= 0 ? "+" : string.Empty) + pawns.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Whites the score using the specified result
        /// </summary>
        /// <param name="result">The result</param>
        /// <param name="sideToMove">The side to move</param>
        /// <returns>The int</returns>
        public static int WhiteScore(SearchResult result, PieceColor sideToMove)
        {
            if (result == null) return 0;
            return sideToMove == PieceColor.White ? result.Score : -result.Score;
        }

        /// <summary>
        /// Evaluations the summary using the specified white score
        /// </summary>
        /// <param name="whiteScore">The white score</param>
        /// <param name="estimating">The estimating</param>
        /// <returns>The string</returns>
        public static string EvaluationSummary(int whiteScore, bool estimating = true)
        {
            string prefix = estimating ? "Engine estimate: " : string.Empty;
            if (whiteScore > 500) return prefix + "White is winning";
            if (whiteScore > 150) return prefix + "White is clearly better";
            if (whiteScore > 40) return prefix + "White has a slight advantage";
            if (whiteScore < -500) return prefix + "Black is winning";
            if (whiteScore < -150) return prefix + "Black is clearly better";
            if (whiteScore < -40) return prefix + "Black has a slight advantage";
            return prefix + "Position is balanced";
        }

        /// <summary>
        /// Qualities the name using the specified quality
        /// </summary>
        /// <param name="quality">The quality</param>
        /// <returns>The string</returns>
        public static string QualityName(MoveQuality quality)
        {
            switch (quality)
            {
                case MoveQuality.Excellent: return "Excellent";
                case MoveQuality.Good: return "Good";
                case MoveQuality.Inaccuracy: return "Inaccuracy";
                case MoveQuality.Mistake: return "Mistake";
                default: return "Grave error";
            }
        }

        /// <summary>Compares a played legal move against the engine's preferred alternative.</summary>
        public static MoveAnalysis AnalyzeMove(ChessPosition before, ChessMove played, int timeMs = 180)
        {
            MoveAnalysis analysis = new MoveAnalysis();
            PieceColor mover = before.SideToMove;
            List<ChessMove> legal = MoveGenerator.GenerateLegalMoves(before);
            if (legal.Count == 0) return analysis;
            bool playedLegal = legal.Exists(m => m.Equals(played));
            if (!playedLegal) played = legal[0];
            analysis.PlayedSan = PGNManager.ToSan(before, played);

            AlphaBetaSearch preSearch = new AlphaBetaSearch(before.Clone());
            SearchResult pre = preSearch.Search(3, Math.Max(60, timeMs), CancellationToken.None);
            analysis.BestSan = pre.RootMoves.Count > 0 ? pre.RootMoves[0].San : analysis.PlayedSan;
            bool wasBest = pre.BestMove.Equals(played);
            analysis.WasBestMove = wasBest;

            ChessPosition after = before.Clone();
            after.MakeMove(played);
            SearchResult post = new AlphaBetaSearch(after).Search(3, Math.Max(60, timeMs), CancellationToken.None);
            int scoreForMoverAfter = post.RootMoves.Count == 0 && !post.LegalFound ? -AlphaBetaSearch.MateScore + 1 : -post.Score;
            if (MoveGenerator.GenerateLegalMoves(after).Count == 0)
            {
                GameStatus terminal = ChessRules.Evaluate(after);
                scoreForMoverAfter = terminal.IsCheckmate ? AlphaBetaSearch.MateScore - 1 : 0;
            }
            int beforeScore = pre.Score;
            int loss = Math.Max(0, beforeScore - scoreForMoverAfter);
            if (Math.Abs(beforeScore) >= MateThreshold || Math.Abs(scoreForMoverAfter) >= MateThreshold)
                loss = wasBest ? 0 : 800;
            analysis.CentipawnLoss = loss;
            analysis.EvaluationBeforeWhite = mover == PieceColor.White ? beforeScore : -beforeScore;
            analysis.EvaluationAfterWhite = mover == PieceColor.White ? scoreForMoverAfter : -scoreForMoverAfter;
            analysis.ForcedMateFound = Math.Abs(beforeScore) >= MateThreshold;
            if (wasBest && loss <= 15) analysis.Quality = MoveQuality.Excellent;
            else if (loss <= 70) analysis.Quality = MoveQuality.Good;
            else if (loss <= 150) analysis.Quality = MoveQuality.Inaccuracy;
            else if (loss <= 300) analysis.Quality = MoveQuality.Mistake;
            else analysis.Quality = MoveQuality.Blunder;
            analysis.Summary = analysis.Quality + ": " + (wasBest ? "matches the engine's first choice" : "best alternative " + analysis.BestSan) +
                               " (" + (loss > 0 ? "-" + loss + " cp" : "no loss") + "). Engine estimate only.";
            return analysis;
        }
    }
}
