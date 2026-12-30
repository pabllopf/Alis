// --------------------------------------------------------------------------
//  File:PoolProgression.cs
//  Alis: POOL LEGENDS - player profile, statistics, career ladder, tournaments, unlocks and customization
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.PoolLegends
{
    /// <summary>
    /// The pool stats class
    /// </summary>
    public sealed class PoolStats
    {
        /// <summary>
        /// The matches played
        /// </summary>
        public int MatchesPlayed;
        /// <summary>
        /// The wins
        /// </summary>
        public int Wins;
        /// <summary>
        /// The losses
        /// </summary>
        public int Losses;
        /// <summary>
        /// The balls pocketed
        /// </summary>
        public int BallsPocketed;
        /// <summary>
        /// The fouls
        /// </summary>
        public int Fouls;
        /// <summary>
        /// The shots
        /// </summary>
        public int Shots;
        /// <summary>
        /// The best run
        /// </summary>
        public int BestRun;
        /// <summary>
        /// The current win streak
        /// </summary>
        public int CurrentWinStreak;
        /// <summary>
        /// The longest win streak
        /// </summary>
        public int LongestWinStreak;
        /// <summary>
        /// The tournaments completed
        /// </summary>
        public int TournamentsCompleted;
        /// <summary>
        /// The challenges completed
        /// </summary>
        public int ChallengesCompleted;
        /// <summary>
        /// The training completed
        /// </summary>
        public int TrainingCompleted;
        /// <summary>
        /// The total power
        /// </summary>
        public double TotalPower;
        /// <summary>
        /// The total match seconds
        /// </summary>
        public double TotalMatchSeconds;

        /// <summary>
        /// Gets the value of the win rate
        /// </summary>
        public double WinRate => MatchesPlayed > 0 ? Wins * 100.0 / MatchesPlayed : 0.0;
        /// <summary>
        /// Gets the value of the average power
        /// </summary>
        public double AveragePower => Shots > 0 ? TotalPower / Shots : 0.0;
        /// <summary>
        /// Gets the value of the accuracy
        /// </summary>
        public double Accuracy => Shots > 0 ? Math.Max(0.0, Math.Min(100.0, (Shots - Fouls) * 100.0 / Shots)) : 0.0;
        /// <summary>
        /// Gets the value of the average match seconds
        /// </summary>
        public double AverageMatchSeconds => MatchesPlayed > 0 ? TotalMatchSeconds / MatchesPlayed : 0.0;

        /// <summary>
        /// Records the match using the specified won
        /// </summary>
        /// <param name="won">The won</param>
        /// <param name="ballsPocketed">The balls pocketed</param>
        /// <param name="fouls">The fouls</param>
        /// <param name="shots">The shots</param>
        /// <param name="powerSum">The power sum</param>
        /// <param name="seconds">The seconds</param>
        /// <param name="bestRunInMatch">The best run in match</param>
        public void RecordMatch(bool won, int ballsPocketed, int fouls, int shots, double powerSum, double seconds, int bestRunInMatch)
        {
            MatchesPlayed++;
            if (won) { Wins++; CurrentWinStreak++; if (CurrentWinStreak > LongestWinStreak) LongestWinStreak = CurrentWinStreak; }
            else { Losses++; CurrentWinStreak = 0; }
            BallsPocketed += Math.Max(0, ballsPocketed);
            Fouls += Math.Max(0, fouls);
            Shots += Math.Max(0, shots);
            TotalPower += Math.Max(0, powerSum);
            TotalMatchSeconds += Math.Max(0, seconds);
            if (bestRunInMatch > BestRun) BestRun = bestRunInMatch;
        }

        /// <summary>
        /// Clones this instance
        /// </summary>
        /// <returns>The pool stats</returns>
        public PoolStats Clone() => (PoolStats)MemberwiseClone();
    }

    /// <summary>
    /// The match history entry class
    /// </summary>
    public sealed class MatchHistoryEntry
    {
        /// <summary>
        /// The index
        /// </summary>
        public int Index;
        /// <summary>
        /// The empty
        /// </summary>
        public string Opponent = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Mode = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Rules = string.Empty;
        /// <summary>
        /// The won
        /// </summary>
        public bool Won;
        /// <summary>
        /// The player score
        /// </summary>
        public int PlayerScore;
        /// <summary>
        /// The opponent score
        /// </summary>
        public int OpponentScore;
        /// <summary>
        /// The balls pocketed
        /// </summary>
        public int BallsPocketed;
        /// <summary>
        /// The fouls
        /// </summary>
        public int Fouls;
        /// <summary>
        /// The shots
        /// </summary>
        public int Shots;
        /// <summary>
        /// The seconds
        /// </summary>
        public double Seconds;
        /// <summary>
        /// The rating delta
        /// </summary>
        public int RatingDelta;
        /// <summary>
        /// The coins earned
        /// </summary>
        public int CoinsEarned;
        /// <summary>
        /// The empty
        /// </summary>
        public string Date = string.Empty;
    }

    /// <summary>
    /// The career stage def class
    /// </summary>
    public sealed class CareerStageDef
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Title = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string OpponentName = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The beginner
        /// </summary>
        public AIDifficulty Difficulty = AIDifficulty.Beginner;
        /// <summary>
        /// The eight ball
        /// </summary>
        public RulesMode Rules = RulesMode.EightBall;
        /// <summary>
        /// The race to racks
        /// </summary>
        public int RaceToRacks = 1;
        /// <summary>
        /// The reward coins
        /// </summary>
        public int RewardCoins = 300;
        /// <summary>
        /// The reward rating
        /// </summary>
        public int RewardRating = 40;
        /// <summary>
        /// The empty
        /// </summary>
        public string UnlockTableId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string UnlockCueId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string UnlockBallSetId = string.Empty;
    }

    /// <summary>
    /// The career catalog class
    /// </summary>
    public static class CareerCatalog
    {
        /// <summary>
        /// The unlock ball set id
        /// </summary>
        public static readonly CareerStageDef[] Stages =
        {
            new CareerStageDef { Id = "rookie", Title = "Rookie Night", OpponentName = "Danny Chalk", Description = "Your first public table. Learn the pace of competitive 8-ball.", Difficulty = AIDifficulty.Beginner, Rules = RulesMode.SimplifiedEightBall, RewardCoins = 250, RewardRating = 35 },
            new CareerStageDef { Id = "club", Title = "Local Club Ladder", OpponentName = "Mara Banks", Description = "A local club regular who rarely misses a straight shot.", Difficulty = AIDifficulty.Beginner, Rules = RulesMode.EightBall, RewardCoins = 320, RewardRating = 40, UnlockBallSetId = "modern" },
            new CareerStageDef { Id = "city", Title = "City Open Qualifier", OpponentName = "Victor Cue", Description = "Fast 9-ball under arena lights. Hit the lowest ball or give away ball in hand.", Difficulty = AIDifficulty.Intermediate, Rules = RulesMode.QuickNine, RewardCoins = 420, RewardRating = 50 },
            new CareerStageDef { Id = "regional", Title = "Regional Tour", OpponentName = "Sofia Slate", Description = "A tactical 8-ball match against a patient intermediate rival.", Difficulty = AIDifficulty.Intermediate, Rules = RulesMode.EightBall, RewardCoins = 520, RewardRating = 60, UnlockTableId = "blue" },
            new CareerStageDef { Id = "national", Title = "National Qualifier", OpponentName = "Kaito Break", Description = "10-ball with called shots and tight safety play.", Difficulty = AIDifficulty.Advanced, Rules = RulesMode.TenBall, RewardCoins = 680, RewardRating = 75, UnlockCueId = "professional" },
            new CareerStageDef { Id = "pro", Title = "Pro Circuit Night", OpponentName = "Elena Frost", Description = "Professional 9-ball race to two racks. Position play is everything.", Difficulty = AIDifficulty.Advanced, Rules = RulesMode.NineBall, RaceToRacks = 2, RewardCoins = 850, RewardRating = 90, UnlockTableId = "red" },
            new CareerStageDef { Id = "masters", Title = "Masters Invitational", OpponentName = "Marcus Black", Description = "A straight pool masterclass. Every ball is a point and every foul hurts.", Difficulty = AIDifficulty.Professional, Rules = RulesMode.StraightPool, RewardCoins = 1100, RewardRating = 110, UnlockTableId = "dark" },
            new CareerStageDef { Id = "legend", Title = "Legend Final", OpponentName = "The Emperor", Description = "The final table. One pocket against the toughest player in the hall.", Difficulty = AIDifficulty.Professional, Rules = RulesMode.OnePocket, RewardCoins = 1800, RewardRating = 150, UnlockTableId = "luxury", UnlockCueId = "special", UnlockBallSetId = "custom" }
        };

        /// <summary>
        /// Gets the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The career stage def</returns>
        public static CareerStageDef Get(string id)
        {
            for (int i = 0; i < Stages.Length; i++) if (Stages[i].Id == id) return Stages[i];
            return null;
        }
    }

    /// <summary>
    /// The tournament participant class
    /// </summary>
    public sealed class TournamentParticipant
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The is human
        /// </summary>
        public bool IsHuman;
        /// <summary>
        /// The rating
        /// </summary>
        public int Rating = 1000;
        /// <summary>
        /// The intermediate
        /// </summary>
        public AIDifficulty Difficulty = AIDifficulty.Intermediate;
    }

    /// <summary>
    /// The tournament state class
    /// </summary>
    public sealed class TournamentState
    {
        /// <summary>
        /// The id
        /// </summary>
        public string Id = "tournament";
        /// <summary>
        /// The name
        /// </summary>
        public string Name = "Club Knockout";
        /// <summary>
        /// The size
        /// </summary>
        public int Size = 4;
        /// <summary>
        /// The seed
        /// </summary>
        public int Seed = 777;
        /// <summary>
        /// The eight ball
        /// </summary>
        public RulesMode Rules = RulesMode.EightBall;
        /// <summary>
        /// The round index
        /// </summary>
        public int RoundIndex;
        /// <summary>
        /// The active
        /// </summary>
        public bool Active;
        /// <summary>
        /// The completed
        /// </summary>
        public bool Completed;
        /// <summary>
        /// The player eliminated
        /// </summary>
        public bool PlayerEliminated;
        /// <summary>
        /// The player participant index
        /// </summary>
        public int PlayerParticipantIndex;
        /// <summary>
        /// The champion index
        /// </summary>
        public int ChampionIndex = -1;
        /// <summary>
        /// The reward coins
        /// </summary>
        public int RewardCoins = 800;
        /// <summary>
        /// The reward rating
        /// </summary>
        public int RewardRating = 80;
        /// <summary>
        /// The matches won
        /// </summary>
        public int MatchesWon;
        /// <summary>
        /// The tournament participant
        /// </summary>
        public List<TournamentParticipant> Participants = new List<TournamentParticipant>();
        /// <summary>
        /// The list
        /// </summary>
        public List<int> Bracket = new List<int>();

        /// <summary>
        /// Gets the value of the remaining count
        /// </summary>
        public int RemainingCount => Bracket.Count;
        /// <summary>
        /// Gets the value of the round name
        /// </summary>
        public string RoundName
        {
            get
            {
                int n = Bracket.Count;
                if (Completed) return "Completed";
                if (n == 8) return "Quarterfinals";
                if (n == 4) return "Semifinals";
                if (n == 2) return "Final";
                return "Knockout";
            }
        }
    }

    /// <summary>
    /// The tournament report class
    /// </summary>
    public sealed class TournamentReport
    {
        /// <summary>
        /// The player won match
        /// </summary>
        public bool PlayerWonMatch;
        /// <summary>
        /// The player eliminated
        /// </summary>
        public bool PlayerEliminated;
        /// <summary>
        /// The tournament completed
        /// </summary>
        public bool TournamentCompleted;
        /// <summary>
        /// The player champion
        /// </summary>
        public bool PlayerChampion;
        /// <summary>
        /// The champion participant index
        /// </summary>
        public int ChampionParticipantIndex = -1;
        /// <summary>
        /// The empty
        /// </summary>
        public string ChampionName = string.Empty;
        /// <summary>
        /// The next opponent participant index
        /// </summary>
        public int NextOpponentParticipantIndex = -1;
        /// <summary>
        /// The coins earned
        /// </summary>
        public int CoinsEarned;
        /// <summary>
        /// The rating earned
        /// </summary>
        public int RatingEarned;
        /// <summary>
        /// The empty
        /// </summary>
        public string Message = string.Empty;
    }

    /// <summary>
    /// The pool profile class
    /// </summary>
    public sealed class PoolProfile
    {
        /// <summary>
        /// The version
        /// </summary>
        public int Version = PoolConstants.Version;
        /// <summary>
        /// The player name
        /// </summary>
        public string PlayerName = "Player 1";
        /// <summary>
        /// The coins
        /// </summary>
        public int Coins = 500;
        /// <summary>
        /// The rating
        /// </summary>
        public int Rating = 1000;
        /// <summary>
        /// The career stage index
        /// </summary>
        public int CareerStageIndex;
        /// <summary>
        /// The tournaments completed
        /// </summary>
        public int TournamentsCompleted;
        /// <summary>
        /// The challenges completed
        /// </summary>
        public int ChallengesCompleted;
        /// <summary>
        /// The training completed
        /// </summary>
        public int TrainingCompleted;
        /// <summary>
        /// The pool stats
        /// </summary>
        public PoolStats Stats = new PoolStats();
        /// <summary>
        /// The ordinal
        /// </summary>
        public Dictionary<string, PoolStats> ModeStats = new Dictionary<string, PoolStats>(StringComparer.Ordinal);
        /// <summary>
        /// The ordinal
        /// </summary>
        public Dictionary<string, int> ExerciseBestScores = new Dictionary<string, int>(StringComparer.Ordinal);
        /// <summary>
        /// The ordinal
        /// </summary>
        public Dictionary<string, int> ExerciseBestStars = new Dictionary<string, int>(StringComparer.Ordinal);
        /// <summary>
        /// The list
        /// </summary>
        public List<string> CompletedChallenges = new List<string>();
        /// <summary>
        /// The list
        /// </summary>
        public List<string> CompletedExercises = new List<string>();
        /// <summary>
        /// The list
        /// </summary>
        public List<string> UnlockedTables = new List<string> { "classic" };
        /// <summary>
        /// The list
        /// </summary>
        public List<string> UnlockedBallSets = new List<string> { "classic" };
        /// <summary>
        /// The list
        /// </summary>
        public List<string> UnlockedCues = new List<string> { "traditional" };
        /// <summary>
        /// The selected table
        /// </summary>
        public string SelectedTable = "classic";
        /// <summary>
        /// The selected ball set
        /// </summary>
        public string SelectedBallSet = "classic";
        /// <summary>
        /// The selected cue
        /// </summary>
        public string SelectedCue = "traditional";
        /// <summary>
        /// The list
        /// </summary>
        public List<string> Achievements = new List<string>();
        /// <summary>
        /// The match history entry
        /// </summary>
        public List<MatchHistoryEntry> MatchHistory = new List<MatchHistoryEntry>();
        /// <summary>
        /// The active tournament
        /// </summary>
        public TournamentState ActiveTournament;
        /// <summary>
        /// The career completed
        /// </summary>
        public bool CareerCompleted;

        /// <summary>
        /// Hases the achievement using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The bool</returns>
        public bool HasAchievement(string id) => Achievements.Contains(id);
        /// <summary>
        /// Ensures the defaults
        /// </summary>
        public void EnsureDefaults()
        {
            if (Stats == null) Stats = new PoolStats();
            if (ModeStats == null) ModeStats = new Dictionary<string, PoolStats>(StringComparer.Ordinal);
            if (ExerciseBestScores == null) ExerciseBestScores = new Dictionary<string, int>(StringComparer.Ordinal);
            if (ExerciseBestStars == null) ExerciseBestStars = new Dictionary<string, int>(StringComparer.Ordinal);
            if (CompletedChallenges == null) CompletedChallenges = new List<string>();
            if (CompletedExercises == null) CompletedExercises = new List<string>();
            if (UnlockedTables == null) UnlockedTables = new List<string>();
            if (UnlockedBallSets == null) UnlockedBallSets = new List<string>();
            if (UnlockedCues == null) UnlockedCues = new List<string>();
            if (Achievements == null) Achievements = new List<string>();
            if (MatchHistory == null) MatchHistory = new List<MatchHistoryEntry>();
            if (string.IsNullOrEmpty(PlayerName)) PlayerName = "Player 1";
            if (!UnlockedTables.Contains("classic")) UnlockedTables.Add("classic");
            if (!UnlockedBallSets.Contains("classic")) UnlockedBallSets.Add("classic");
            if (!UnlockedCues.Contains("traditional")) UnlockedCues.Add("traditional");
            if (Rating < 500) Rating = 1000;
            if (Coins < 0) Coins = 0;
            if (CareerStageIndex < 0) CareerStageIndex = 0;
            if (CareerStageIndex >= CareerCatalog.Stages.Length) { CareerStageIndex = CareerCatalog.Stages.Length; CareerCompleted = true; }
            if (string.IsNullOrEmpty(SelectedTable) || !UnlockedTables.Contains(SelectedTable)) SelectedTable = "classic";
            if (string.IsNullOrEmpty(SelectedBallSet) || !UnlockedBallSets.Contains(SelectedBallSet)) SelectedBallSet = "classic";
            if (string.IsNullOrEmpty(SelectedCue) || !UnlockedCues.Contains(SelectedCue)) SelectedCue = "traditional";
        }
    }

    /// <summary>
    /// The match summary class
    /// </summary>
    public sealed class MatchSummary
    {
        /// <summary>
        /// The won
        /// </summary>
        public bool Won;
        /// <summary>
        /// The mode
        /// </summary>
        public PoolGameMode Mode;
        /// <summary>
        /// The rules
        /// </summary>
        public RulesMode Rules;
        /// <summary>
        /// The empty
        /// </summary>
        public string Opponent = string.Empty;
        /// <summary>
        /// The player score
        /// </summary>
        public int PlayerScore;
        /// <summary>
        /// The opponent score
        /// </summary>
        public int OpponentScore;
        /// <summary>
        /// The balls pocketed
        /// </summary>
        public int BallsPocketed;
        /// <summary>
        /// The fouls
        /// </summary>
        public int Fouls;
        /// <summary>
        /// The shots
        /// </summary>
        public int Shots;
        /// <summary>
        /// The power sum
        /// </summary>
        public double PowerSum;
        /// <summary>
        /// The seconds
        /// </summary>
        public double Seconds;
        /// <summary>
        /// The best run
        /// </summary>
        public int BestRun;
        /// <summary>
        /// The coins earned
        /// </summary>
        public int CoinsEarned;
        /// <summary>
        /// The rating delta
        /// </summary>
        public int RatingDelta;
        /// <summary>
        /// The empty
        /// </summary>
        public string Date = string.Empty;
    }

    /// <summary>
    /// The profile manager class
    /// </summary>
    public static class ProfileManager
    {
        /// <summary>
        /// Gets the mode stats using the specified profile
        /// </summary>
        /// <param name="profile">The profile</param>
        /// <param name="rules">The rules</param>
        /// <returns>The stats</returns>
        public static PoolStats GetModeStats(PoolProfile profile, RulesMode rules)
        {
            profile.EnsureDefaults();
            string key = PoolNames.RulesName(rules);
            if (!profile.ModeStats.TryGetValue(key, out PoolStats stats)) { stats = new PoolStats(); profile.ModeStats[key] = stats; }
            return stats;
        }

        /// <summary>
        /// Records the match using the specified profile
        /// </summary>
        /// <param name="profile">The profile</param>
        /// <param name="summary">The summary</param>
        public static void RecordMatch(PoolProfile profile, MatchSummary summary)
        {
            if (profile == null || summary == null) return;
            profile.EnsureDefaults();
            profile.Stats.RecordMatch(summary.Won, summary.BallsPocketed, summary.Fouls, summary.Shots, summary.PowerSum, summary.Seconds, summary.BestRun);
            PoolStats modeStats = GetModeStats(profile, summary.Rules);
            modeStats.RecordMatch(summary.Won, summary.BallsPocketed, summary.Fouls, summary.Shots, summary.PowerSum, summary.Seconds, summary.BestRun);
            profile.Coins = Math.Max(0, profile.Coins + summary.CoinsEarned);
            profile.Rating = Math.Max(500, profile.Rating + summary.RatingDelta);
            profile.MatchHistory.Add(new MatchHistoryEntry
            {
                Index = profile.Stats.MatchesPlayed, Opponent = summary.Opponent ?? string.Empty, Mode = PoolNames.ModeName(summary.Mode),
                Rules = PoolNames.RulesName(summary.Rules), Won = summary.Won, PlayerScore = summary.PlayerScore, OpponentScore = summary.OpponentScore,
                BallsPocketed = summary.BallsPocketed, Fouls = summary.Fouls, Shots = summary.Shots, Seconds = summary.Seconds,
                RatingDelta = summary.RatingDelta, CoinsEarned = summary.CoinsEarned, Date = string.IsNullOrEmpty(summary.Date) ? DateTime.Now.ToString("yyyy-MM-dd HH:mm") : summary.Date
            });
            while (profile.MatchHistory.Count > 40) profile.MatchHistory.RemoveAt(0);
            CheckAchievements(profile);
        }

        /// <summary>
        /// Checks the achievements using the specified profile
        /// </summary>
        /// <param name="profile">The profile</param>
        public static void CheckAchievements(PoolProfile profile)
        {
            if (profile == null) return;
            AddAchievement(profile, "first_match", profile.Stats.MatchesPlayed >= 1);
            AddAchievement(profile, "first_win", profile.Stats.Wins >= 1);
            AddAchievement(profile, "ten_wins", profile.Stats.Wins >= 10);
            AddAchievement(profile, "break_run", profile.Stats.BestRun >= 8);
            AddAchievement(profile, "tournament_champion", profile.TournamentsCompleted >= 1);
            AddAchievement(profile, "student", profile.TrainingCompleted >= 5);
            AddAchievement(profile, "challenger", profile.ChallengesCompleted >= 3);
            AddAchievement(profile, "career_legend", profile.CareerCompleted);
        }

        /// <summary>
        /// Adds the achievement using the specified profile
        /// </summary>
        /// <param name="profile">The profile</param>
        /// <param name="id">The id</param>
        /// <param name="condition">The condition</param>
        private static void AddAchievement(PoolProfile profile, string id, bool condition)
        {
            if (condition && !profile.Achievements.Contains(id)) profile.Achievements.Add(id);
        }
    }

    /// <summary>
    /// The career manager class
    /// </summary>
    public static class CareerManager
    {
        /// <summary>
        /// Currents the stage using the specified profile
        /// </summary>
        /// <param name="profile">The profile</param>
        /// <returns>The career stage def</returns>
        public static CareerStageDef CurrentStage(PoolProfile profile)
        {
            profile.EnsureDefaults();
            if (profile.CareerStageIndex >= CareerCatalog.Stages.Length) return null;
            return CareerCatalog.Stages[profile.CareerStageIndex];
        }

        /// <summary>
        /// Creates the setup using the specified profile
        /// </summary>
        /// <param name="profile">The profile</param>
        /// <param name="stage">The stage</param>
        /// <returns>The setup</returns>
        public static MatchSetup CreateSetup(PoolProfile profile, out CareerStageDef stage)
        {
            profile.EnsureDefaults();
            stage = CurrentStage(profile);
            if (stage == null) return null;
            MatchSetup setup = MatchSetup.ForMode(PoolGameMode.Career, stage.Rules, stage.Difficulty);
            setup.Player1Name = profile.PlayerName;
            setup.Player2Name = stage.OpponentName;
            setup.Player2IsAI = true;
            setup.Player3IsAI = true;
            setup.CareerStageId = stage.Id;
            setup.RuleConfig = RulesConfig.ForMode(stage.Rules);
            setup.RuleConfig.RaceToRacks = Math.Max(1, stage.RaceToRacks);
            setup.TableId = profile.SelectedTable; setup.BallSetId = profile.SelectedBallSet; setup.CueId = profile.SelectedCue;
            return setup;
        }

        /// <summary>
        /// Completes the stage using the specified profile
        /// </summary>
        /// <param name="profile">The profile</param>
        /// <param name="won">The won</param>
        /// <param name="summary">The summary</param>
        /// <returns>The stage</returns>
        public static CareerStageDef CompleteStage(PoolProfile profile, bool won, out string summary)
        {
            profile.EnsureDefaults();
            CareerStageDef stage = CurrentStage(profile);
            summary = string.Empty;
            if (stage == null) { summary = "Career already completed."; return null; }
            if (!won)
            {
                int loss = -15;
                profile.Rating = Math.Max(500, profile.Rating + loss);
                summary = "Lost to " + stage.OpponentName + ". Rating " + loss + ". You can retry the stage.";
                ProfileManager.CheckAchievements(profile);
                return stage;
            }
            profile.Coins += stage.RewardCoins;
            profile.Rating += stage.RewardRating;
            profile.CareerStageIndex++;
            if (!string.IsNullOrEmpty(stage.UnlockTableId) && !profile.UnlockedTables.Contains(stage.UnlockTableId)) profile.UnlockedTables.Add(stage.UnlockTableId);
            if (!string.IsNullOrEmpty(stage.UnlockCueId) && !profile.UnlockedCues.Contains(stage.UnlockCueId)) profile.UnlockedCues.Add(stage.UnlockCueId);
            if (!string.IsNullOrEmpty(stage.UnlockBallSetId) && !profile.UnlockedBallSets.Contains(stage.UnlockBallSetId)) profile.UnlockedBallSets.Add(stage.UnlockBallSetId);
            if (profile.CareerStageIndex >= CareerCatalog.Stages.Length) { profile.CareerCompleted = true; summary = "Career complete! You defeated " + stage.OpponentName + " and became a pool legend. +" + stage.RewardCoins + " coins, +" + stage.RewardRating + " rating."; }
            else summary = "Defeated " + stage.OpponentName + "! +" + stage.RewardCoins + " coins, +" + stage.RewardRating + " rating. Next: " + CareerCatalog.Stages[profile.CareerStageIndex].Title + ".";
            ProfileManager.CheckAchievements(profile);
            return stage;
        }
    }

    /// <summary>
    /// The tournament manager class
    /// </summary>
    public static class TournamentManager
    {
        /// <summary>
        /// The ai names
        /// </summary>
        private static readonly string[] AiNames = { "Alex Stone", "Mia Vector", "Rafa Break", "Nina Frost", "Owen Rail", "Luna Spin", "Theo Draw", "Kira Ace" };

        /// <summary>
        /// Creates the profile
        /// </summary>
        /// <param name="profile">The profile</param>
        /// <param name="size">The size</param>
        /// <param name="difficulty">The difficulty</param>
        /// <param name="rules">The rules</param>
        /// <param name="name">The name</param>
        /// <param name="seed">The seed</param>
        /// <returns>The </returns>
        public static TournamentState Create(PoolProfile profile, int size = 4, AIDifficulty difficulty = AIDifficulty.Intermediate, RulesMode rules = RulesMode.EightBall, string name = null, int seed = 777)
        {
            profile.EnsureDefaults();
            size = size <= 4 ? 4 : 8;
            TournamentState t = new TournamentState
            {
                Id = "tour_" + DateTime.Now.Ticks, Name = string.IsNullOrWhiteSpace(name) ? (size == 8 ? "Grand Open" : "Club Knockout") : name,
                Size = size, Seed = seed, Rules = rules, Active = true, Completed = false, PlayerEliminated = false, PlayerParticipantIndex = 0,
                RoundIndex = 0, RewardCoins = (size == 8 ? 1600 : 800) + (int)difficulty * 150, RewardRating = (size == 8 ? 120 : 70) + (int)difficulty * 15
            };
            t.Participants.Add(new TournamentParticipant { Name = profile.PlayerName, IsHuman = true, Rating = profile.Rating, Difficulty = AIDifficulty.Intermediate });
            for (int i = 1; i < size; i++)
            {
                int diffShift = (i % 3 == 0) ? 1 : (i % 3 == 1 ? 0 : -1);
                AIDifficulty d = (AIDifficulty)Math.Max(0, Math.Min(3, (int)difficulty + diffShift));
                int rating = 900 + (int)d * 110 + ((i * 37 + seed) % 90);
                t.Participants.Add(new TournamentParticipant { Name = AiNames[(i - 1) % AiNames.Length] + (i > AiNames.Length ? " II" : string.Empty), IsHuman = false, Rating = rating, Difficulty = d });
            }
            for (int i = 0; i < size; i++) t.Bracket.Add(i);
            return t;
        }

        /// <summary>
        /// Finds the player match pair using the specified t
        /// </summary>
        /// <param name="t">The </param>
        /// <returns>The int</returns>
        public static int FindPlayerMatchPair(TournamentState t)
        {
            if (t == null || !t.Active || t.Completed) return -1;
            int player = t.PlayerParticipantIndex;
            for (int i = 0; i + 1 < t.Bracket.Count; i += 2)
                if (t.Bracket[i] == player || t.Bracket[i + 1] == player) return i / 2;
            return -1;
        }

        /// <summary>
        /// Currents the opponent using the specified t
        /// </summary>
        /// <param name="t">The </param>
        /// <returns>The int</returns>
        public static int CurrentOpponent(TournamentState t)
        {
            if (t == null || !t.Active || t.Completed) return -1;
            int player = t.PlayerParticipantIndex;
            for (int i = 0; i + 1 < t.Bracket.Count; i += 2)
            {
                if (t.Bracket[i] == player) return t.Bracket[i + 1];
                if (t.Bracket[i + 1] == player) return t.Bracket[i];
            }
            return -1;
        }

        /// <summary>
        /// Creates the match setup using the specified profile
        /// </summary>
        /// <param name="profile">The profile</param>
        /// <param name="state">The state</param>
        /// <returns>The setup</returns>
        public static MatchSetup CreateMatchSetup(PoolProfile profile, TournamentState state)
        {
            if (profile == null || state == null || !state.Active || state.Completed) return null;
            int opp = CurrentOpponent(state);
            if (opp < 0) return null;
            TournamentParticipant rival = state.Participants[opp];
            MatchSetup setup = MatchSetup.ForMode(PoolGameMode.Tournament, state.Rules, rival.Difficulty);
            setup.Player1Name = profile.PlayerName;
            setup.Player2Name = rival.Name;
            setup.Player2IsAI = true;
            setup.Player3IsAI = true;
            setup.TournamentId = state.Id;
            setup.TableId = profile.SelectedTable; setup.BallSetId = profile.SelectedBallSet; setup.CueId = profile.SelectedCue;
            setup.RuleConfig = RulesConfig.ForMode(state.Rules);
            if (state.Rules == RulesMode.NineBall) setup.RuleConfig.RaceToRacks = 1; // single deciding rack per knockout match
            return setup;
        }

        /// <summary>
        /// Simulates the winner using the specified t
        /// </summary>
        /// <param name="t">The </param>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="roundIndex">The round index</param>
        /// <param name="matchIndex">The match index</param>
        /// <returns>The int</returns>
        private static int SimulateWinner(TournamentState t, int a, int b, int roundIndex, int matchIndex)
        {
            TournamentParticipant pa = t.Participants[a], pb = t.Participants[b];
            if (pa.IsHuman) return a;
            if (pb.IsHuman) return b;
            Random rng = new Random(t.Seed + roundIndex * 7919 + matchIndex * 104729);
            double chanceA = (pa.Rating + 40.0) / (pa.Rating + pb.Rating + 80.0);
            return rng.NextDouble() < chanceA ? a : b;
        }

        /// <summary>
        /// Completes the player match using the specified profile
        /// </summary>
        /// <param name="profile">The profile</param>
        /// <param name="state">The state</param>
        /// <param name="playerWon">The player won</param>
        /// <returns>The report</returns>
        public static TournamentReport CompletePlayerMatch(PoolProfile profile, TournamentState state, bool playerWon)
        {
            TournamentReport report = new TournamentReport();
            if (state == null || !state.Active || state.Completed) { report.TournamentCompleted = state != null && state.Completed; report.Message = "Tournament is not active."; return report; }
            int pairBase = FindPlayerMatchPair(state) * 2;
            if (pairBase < 0) { report.Message = "Player match not found in bracket."; return report; }
            int player = state.PlayerParticipantIndex;
            int a = state.Bracket[pairBase], b = state.Bracket[pairBase + 1];
            int opponent = a == player ? b : a;
            report.PlayerWonMatch = playerWon;
            List<int> nextBracket = new List<int>();
            int pairCount = state.Bracket.Count / 2;
            for (int m = 0; m < pairCount; m++)
            {
                int x = state.Bracket[m * 2], y = state.Bracket[m * 2 + 1];
                int winner;
                if (m == pairBase) winner = playerWon ? player : opponent;
                else winner = SimulateWinner(state, x, y, state.RoundIndex, m);
                nextBracket.Add(winner);
            }
            if (playerWon)
            {
                state.MatchesWon++;
                if (nextBracket.Count == 1)
                {
                    state.Bracket = nextBracket; state.ChampionIndex = player; state.Completed = true; state.Active = false; state.PlayerEliminated = false;
                    profile.TournamentsCompleted++; profile.Stats.TournamentsCompleted++;
                    int coins = state.RewardCoins, rating = state.RewardRating;
                    profile.Coins += coins; profile.Rating += rating;
                    report.TournamentCompleted = true; report.PlayerChampion = true; report.ChampionParticipantIndex = player; report.ChampionName = state.Participants[player].Name;
                    report.CoinsEarned = coins; report.RatingEarned = rating;
                    report.Message = "Tournament champion! +" + coins + " coins, +" + rating + " rating.";
                    ProfileManager.CheckAchievements(profile);
                    return report;
                }
                state.Bracket = nextBracket; state.RoundIndex++;
                int nextOpp = CurrentOpponent(state);
                report.NextOpponentParticipantIndex = nextOpp;
                report.Message = "Won the " + (state.Bracket.Count == 2 ? "semifinal" : "match") + "! Next: " + state.RoundName + " vs " + (nextOpp >= 0 ? state.Participants[nextOpp].Name : "TBD") + ".";
                return report;
            }
            // Player eliminated: finish the remaining bracket with AI simulation so the tournament has a champion.
            state.PlayerEliminated = true; state.Active = false;
            List<int> bracket = nextBracket;
            int simRound = state.RoundIndex + 1;
            while (bracket.Count > 1)
            {
                List<int> next = new List<int>();
                for (int m = 0; m < bracket.Count / 2; m++) next.Add(SimulateWinner(state, bracket[m * 2], bracket[m * 2 + 1], simRound, m + 20));
                bracket = next; simRound++;
            }
            state.ChampionIndex = bracket.Count > 0 ? bracket[0] : opponent;
            state.Bracket = bracket; state.Completed = true;
            report.TournamentCompleted = true; report.PlayerChampion = false; report.PlayerEliminated = true;
            report.ChampionParticipantIndex = state.ChampionIndex; report.ChampionName = state.ChampionIndex >= 0 ? state.Participants[state.ChampionIndex].Name : "Unknown";
            report.Message = "Eliminated. " + report.ChampionName + " wins the tournament.";
            return report;
        }
    }

    /// <summary>
    /// The customization manager class
    /// </summary>
    public static class CustomizationManager
    {
        /// <summary>
        /// Ises the table unlocked using the specified profile
        /// </summary>
        /// <param name="profile">The profile</param>
        /// <param name="id">The id</param>
        /// <returns>The bool</returns>
        public static bool IsTableUnlocked(PoolProfile profile, string id) { profile.EnsureDefaults(); return profile.UnlockedTables.Contains(id); }
        /// <summary>
        /// Ises the ball set unlocked using the specified profile
        /// </summary>
        /// <param name="profile">The profile</param>
        /// <param name="id">The id</param>
        /// <returns>The bool</returns>
        public static bool IsBallSetUnlocked(PoolProfile profile, string id) { profile.EnsureDefaults(); return profile.UnlockedBallSets.Contains(id); }
        /// <summary>
        /// Ises the cue unlocked using the specified profile
        /// </summary>
        /// <param name="profile">The profile</param>
        /// <param name="id">The id</param>
        /// <returns>The bool</returns>
        public static bool IsCueUnlocked(PoolProfile profile, string id) { profile.EnsureDefaults(); return profile.UnlockedCues.Contains(id); }

        /// <summary>
        /// Unlocks the table using the specified profile
        /// </summary>
        /// <param name="profile">The profile</param>
        /// <param name="id">The id</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool UnlockTable(PoolProfile profile, string id, out string msg)
        {
            TableDef d = TableCatalog.Get(id); profile.EnsureDefaults();
            if (profile.UnlockedTables.Contains(d.Id)) { msg = d.Name + " is already unlocked."; return true; }
            if (profile.Rating < d.UnlockRating) { msg = "Requires rating " + d.UnlockRating + " (current " + profile.Rating + ")."; return false; }
            if (profile.Coins < d.Price) { msg = "Not enough coins: need " + d.Price.ToString("0") + "."; return false; }
            profile.Coins -= (int)Math.Round(d.Price); profile.UnlockedTables.Add(d.Id);
            msg = "Unlocked " + d.Name + "!"; return true;
        }

        /// <summary>
        /// Unlocks the ball set using the specified profile
        /// </summary>
        /// <param name="profile">The profile</param>
        /// <param name="id">The id</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool UnlockBallSet(PoolProfile profile, string id, out string msg)
        {
            BallSetDef d = BallSetCatalog.Get(id); profile.EnsureDefaults();
            if (profile.UnlockedBallSets.Contains(d.Id)) { msg = d.Name + " balls are already unlocked."; return true; }
            if (profile.Rating < d.UnlockRating) { msg = "Requires rating " + d.UnlockRating + " (current " + profile.Rating + ")."; return false; }
            if (profile.Coins < d.Price) { msg = "Not enough coins: need " + d.Price.ToString("0") + "."; return false; }
            profile.Coins -= (int)Math.Round(d.Price); profile.UnlockedBallSets.Add(d.Id);
            msg = "Unlocked " + d.Name + " ball set!"; return true;
        }

        /// <summary>
        /// Unlocks the cue using the specified profile
        /// </summary>
        /// <param name="profile">The profile</param>
        /// <param name="id">The id</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool UnlockCue(PoolProfile profile, string id, out string msg)
        {
            CueDef d = CueCatalog.Get(id); profile.EnsureDefaults();
            if (profile.UnlockedCues.Contains(d.Id)) { msg = d.Name + " is already unlocked."; return true; }
            if (profile.Rating < d.UnlockRating) { msg = "Requires rating " + d.UnlockRating + " (current " + profile.Rating + ")."; return false; }
            if (profile.Coins < d.Price) { msg = "Not enough coins: need " + d.Price.ToString("0") + "."; return false; }
            profile.Coins -= (int)Math.Round(d.Price); profile.UnlockedCues.Add(d.Id);
            msg = "Unlocked " + d.Name + " cue!"; return true;
        }

        /// <summary>
        /// Selects the table using the specified profile
        /// </summary>
        /// <param name="profile">The profile</param>
        /// <param name="id">The id</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool SelectTable(PoolProfile profile, string id, out string msg)
        {
            profile.EnsureDefaults(); TableDef d = TableCatalog.Get(id);
            if (!profile.UnlockedTables.Contains(d.Id)) { msg = d.Name + " is locked."; return false; }
            profile.SelectedTable = d.Id; msg = "Table selected: " + d.Name + " (visual only)."; return true;
        }

        /// <summary>
        /// Selects the ball set using the specified profile
        /// </summary>
        /// <param name="profile">The profile</param>
        /// <param name="id">The id</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool SelectBallSet(PoolProfile profile, string id, out string msg)
        {
            profile.EnsureDefaults(); BallSetDef d = BallSetCatalog.Get(id);
            if (!profile.UnlockedBallSets.Contains(d.Id)) { msg = d.Name + " balls are locked."; return false; }
            profile.SelectedBallSet = d.Id; msg = "Ball set selected: " + d.Name + " (visual only)."; return true;
        }

        /// <summary>
        /// Selects the cue using the specified profile
        /// </summary>
        /// <param name="profile">The profile</param>
        /// <param name="id">The id</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool SelectCue(PoolProfile profile, string id, out string msg)
        {
            profile.EnsureDefaults(); CueDef d = CueCatalog.Get(id);
            if (!profile.UnlockedCues.Contains(d.Id)) { msg = d.Name + " is locked."; return false; }
            profile.SelectedCue = d.Id; msg = "Cue selected: " + d.Name + " (visual only)."; return true;
        }
    }
}
