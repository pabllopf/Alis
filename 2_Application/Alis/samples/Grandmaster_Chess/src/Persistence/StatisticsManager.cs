// --------------------------------------------------------------------------
//  File:StatisticsManager.cs
//  Alis: GRANDMASTER CHESS - progression, estimated rating and achievements
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.GrandmasterChess
{
    /// <summary>
    /// The statistics manager class
    /// </summary>
    public static class StatisticsManager
    {
        /// <summary>
        /// Opponents the rating using the specified level
        /// </summary>
        /// <param name="level">The level</param>
        /// <returns>The int</returns>
        public static int OpponentRating(DifficultyLevel level)
        {
            switch (level)
            {
                case DifficultyLevel.Beginner: return 800;
                case DifficultyLevel.Easy: return 1100;
                case DifficultyLevel.Normal: return 1400;
                case DifficultyLevel.Hard: return 1700;
                case DifficultyLevel.Expert: return 2000;
                default: return 2300;
            }
        }

        /// <summary>
        /// Expecteds the score using the specified player rating
        /// </summary>
        /// <param name="playerRating">The player rating</param>
        /// <param name="opponentRating">The opponent rating</param>
        /// <returns>The int</returns>
        public static int ExpectedScore(int playerRating, int opponentRating)
        {
            double expected = 1.0 / (1.0 + Math.Pow(10.0, (opponentRating - playerRating) / 400.0));
            return (int)Math.Round(expected * 100.0);
        }

        /// <summary>Updates aggregate statistics once per match. Returns newly unlocked achievement ids.</summary>
        public static List<string> RecordGame(ChessSaveData data, ChessMatch match)
        {
            List<string> unlocked = new List<string>();
            if (data == null || match == null || match.Outcome == null || match.StatsRecorded) return unlocked;
            match.StatsRecorded = true;
            PlayerStatistics st = data.Stats;
            GameOutcome outcome = match.Outcome;
            bool playerWhite = match.HumanColor == PieceColor.White;
            GameResultKind playerResult;
            if (match.Mode == GameMode.VsAI)
                playerResult = outcome.PlayerWon ? (playerWhite ? GameResultKind.WhiteWins : GameResultKind.BlackWins)
                    : outcome.Result == GameResultKind.Draw ? GameResultKind.Draw
                    : (playerWhite ? GameResultKind.BlackWins : GameResultKind.WhiteWins);
            else
                playerResult = outcome.Result;

            st.GamesPlayed++;
            if (playerResult == GameResultKind.Draw) st.Draws++;
            else if ((playerResult == GameResultKind.WhiteWins && playerWhite) || (playerResult == GameResultKind.BlackWins && !playerWhite)) st.Wins++;
            else st.Losses++;
            st.ElapsedSeconds += match.ElapsedSeconds;
            st.MovesPlayed += match.MovesPlayedTotal;

            if (match.Mode == GameMode.VsAI)
            {
                int before = st.EstimatedRating;
                outcome.RatingBefore = before;
                int k = st.GamesPlayed <= 10 ? 40 : 24;
                int opponent = OpponentRating(match.Difficulty);
                double expected = ExpectedScore(before, opponent) / 100.0;
                double humanScore = outcome.Result == GameResultKind.Draw ? 0.5 : (outcome.PlayerWon ? 1.0 : 0.0);
                int delta = (int)Math.Round(k * (humanScore - expected));
                st.EstimatedRating = Math.Max(100, Math.Min(4000, before + delta));
                outcome.RatingAfter = st.EstimatedRating;
                st.RatingHistory.Add(st.EstimatedRating);
                while (st.RatingHistory.Count > 30) st.RatingHistory.RemoveAt(0);
                if (outcome.PlayerWon)
                    st.HighestDifficultyBeaten = Math.Max(st.HighestDifficultyBeaten, (int)match.Difficulty);
            }

            game_checks(st, match, outcome, unlocked);
            return unlocked;
        }

        /// <summary>
        /// Games the checks using the specified st
        /// </summary>
        /// <param name="st">The st</param>
        /// <param name="match">The match</param>
        /// <param name="outcome">The outcome</param>
        /// <param name="unlocked">The unlocked</param>
        private static void game_checks(PlayerStatistics st, ChessMatch match, GameOutcome outcome, List<string> unlocked)
        {
            bool won = match.Mode == GameMode.VsAI ? outcome.PlayerWon : outcome.Result != GameResultKind.Draw;
            MoveRecord last = match.History.TotalPlies > 0 ? match.History.Records[match.History.TotalPlies - 1] : null;
            PieceColor winnerColor = outcome.Result == GameResultKind.WhiteWins ? PieceColor.White
                : outcome.Result == GameResultKind.BlackWins ? PieceColor.Black : PieceColor.None;
            if (won) Unlock(st, unlocked, "first_win");
            if (outcome.Reason == TerminationReason.Checkmate) Unlock(st, unlocked, "first_checkmate");
            if (st.Wins >= 10) Unlock(st, unlocked, "ten_wins");
            if (st.MovesPlayed >= 100) Unlock(st, unlocked, "hundred_moves");
            if (outcome.PlayerWon && match.Mode == GameMode.VsAI && match.Difficulty >= DifficultyLevel.Expert)
                Unlock(st, unlocked, "expert_slayer");
            if (won && outcome.Reason == TerminationReason.Checkmate)
            {
                bool lostPiece = winnerColor == PieceColor.White ? match.CapturedByBlack.Pieces.Count > 0 : match.CapturedByWhite.Pieces.Count > 0;
                if (!lostPiece) Unlock(st, unlocked, "flawless");
                if (last != null && last.MovedType == PieceType.Rook) Unlock(st, unlocked, "rook_mate");
                if (last != null && last.MovedType == PieceType.Queen) Unlock(st, unlocked, "queen_mate");
            }
        }

        /// <summary>
        /// Records the puzzle using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="session">The session</param>
        /// <returns>The unlocked</returns>
        public static List<string> RecordPuzzle(ChessSaveData data, PuzzleSession session)
        {
            List<string> unlocked = new List<string>();
            if (data == null || session == null || !session.Solved) return unlocked;
            string id = session.Puzzle.Id;
            int points = session.EarnedPoints();
            bool first = !data.CompletedPuzzles.Contains(id);
            if (first)
            {
                data.CompletedPuzzles.Add(id);
                data.PuzzleScores[id] = Math.Max(0, points);
                data.Stats.PuzzlesSolved++;
                data.Stats.PuzzlePoints += points;
                data.Stats.CurrentPuzzleStreak++;
                data.Stats.BestPuzzleStreak = Math.Max(data.Stats.BestPuzzleStreak, data.Stats.CurrentPuzzleStreak);
            }
            else if (points > (data.PuzzleScores.TryGetValue(id, out int old) ? old : 0))
            {
                int gain = points - (data.PuzzleScores.TryGetValue(id, out old) ? old : 0);
                data.PuzzleScores[id] = points;
                data.Stats.PuzzlePoints += gain;
            }
            if (data.CompletedPuzzles.Count >= 10 && data.Stats.PuzzlesSolved >= 10) Unlock(data.Stats, unlocked, "ten_puzzles");
            return unlocked;
        }

        /// <summary>
        /// Records the lesson using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="lesson">The lesson</param>
        public static void RecordLesson(ChessSaveData data, TrainingLesson lesson)
        {
            if (data == null || lesson == null) return;
            data.CompletedLessons.Add(lesson.Exercise.Id);
        }

        /// <summary>
        /// Progresses the summary using the specified stats
        /// </summary>
        /// <param name="stats">The stats</param>
        /// <returns>The string</returns>
        public static string ProgressSummary(PlayerStatistics stats)
        {
            if (stats.GamesPlayed == 0) return "No games yet. Your estimated rating starts at 1200.";
            return "Estimated rating: " + stats.EstimatedRating + " (not a FIDE rating)";
        }

        /// <summary>
        /// Unlocks the st
        /// </summary>
        /// <param name="st">The st</param>
        /// <param name="unlocked">The unlocked</param>
        /// <param name="id">The id</param>
        private static void Unlock(PlayerStatistics st, List<string> unlocked, string id)
        {
            if (st.Achievements.Add(id)) unlocked.Add(id);
        }
    }
}
