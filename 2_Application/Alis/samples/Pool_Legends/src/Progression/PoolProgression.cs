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
    public sealed class PoolStats
    {
        public int MatchesPlayed;
        public int Wins;
        public int Losses;
        public int BallsPocketed;
        public int Fouls;
        public int Shots;
        public int BestRun;
        public int CurrentWinStreak;
        public int LongestWinStreak;
        public int TournamentsCompleted;
        public int ChallengesCompleted;
        public int TrainingCompleted;
        public double TotalPower;
        public double TotalMatchSeconds;

        public double WinRate => MatchesPlayed > 0 ? Wins * 100.0 / MatchesPlayed : 0.0;
        public double AveragePower => Shots > 0 ? TotalPower / Shots : 0.0;
        public double Accuracy => Shots > 0 ? Math.Max(0.0, Math.Min(100.0, (Shots - Fouls) * 100.0 / Shots)) : 0.0;
        public double AverageMatchSeconds => MatchesPlayed > 0 ? TotalMatchSeconds / MatchesPlayed : 0.0;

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

        public PoolStats Clone() => (PoolStats)MemberwiseClone();
    }

    public sealed class MatchHistoryEntry
    {
        public int Index;
        public string Opponent = string.Empty;
        public string Mode = string.Empty;
        public string Rules = string.Empty;
        public bool Won;
        public int PlayerScore;
        public int OpponentScore;
        public int BallsPocketed;
        public int Fouls;
        public int Shots;
        public double Seconds;
        public int RatingDelta;
        public int CoinsEarned;
        public string Date = string.Empty;
    }

    public sealed class CareerStageDef
    {
        public string Id = string.Empty;
        public string Title = string.Empty;
        public string OpponentName = string.Empty;
        public string Description = string.Empty;
        public AIDifficulty Difficulty = AIDifficulty.Beginner;
        public RulesMode Rules = RulesMode.EightBall;
        public int RaceToRacks = 1;
        public int RewardCoins = 300;
        public int RewardRating = 40;
        public string UnlockTableId = string.Empty;
        public string UnlockCueId = string.Empty;
        public string UnlockBallSetId = string.Empty;
    }

    public static class CareerCatalog
    {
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

        public static CareerStageDef Get(string id)
        {
            for (int i = 0; i < Stages.Length; i++) if (Stages[i].Id == id) return Stages[i];
            return null;
        }
    }

    public sealed class TournamentParticipant
    {
        public string Name = string.Empty;
        public bool IsHuman;
        public int Rating = 1000;
        public AIDifficulty Difficulty = AIDifficulty.Intermediate;
    }

    public sealed class TournamentState
    {
        public string Id = "tournament";
        public string Name = "Club Knockout";
        public int Size = 4;
        public int Seed = 777;
        public RulesMode Rules = RulesMode.EightBall;
        public int RoundIndex;
        public bool Active;
        public bool Completed;
        public bool PlayerEliminated;
        public int PlayerParticipantIndex;
        public int ChampionIndex = -1;
        public int RewardCoins = 800;
        public int RewardRating = 80;
        public int MatchesWon;
        public List<TournamentParticipant> Participants = new List<TournamentParticipant>();
        public List<int> Bracket = new List<int>();

        public int RemainingCount => Bracket.Count;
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

    public sealed class TournamentReport
    {
        public bool PlayerWonMatch;
        public bool PlayerEliminated;
        public bool TournamentCompleted;
        public bool PlayerChampion;
        public int ChampionParticipantIndex = -1;
        public string ChampionName = string.Empty;
        public int NextOpponentParticipantIndex = -1;
        public int CoinsEarned;
        public int RatingEarned;
        public string Message = string.Empty;
    }

    public sealed class PoolProfile
    {
        public int Version = PoolConstants.Version;
        public string PlayerName = "Player 1";
        public int Coins = 500;
        public int Rating = 1000;
        public int CareerStageIndex;
        public int TournamentsCompleted;
        public int ChallengesCompleted;
        public int TrainingCompleted;
        public PoolStats Stats = new PoolStats();
        public Dictionary<string, PoolStats> ModeStats = new Dictionary<string, PoolStats>(StringComparer.Ordinal);
        public Dictionary<string, int> ExerciseBestScores = new Dictionary<string, int>(StringComparer.Ordinal);
        public Dictionary<string, int> ExerciseBestStars = new Dictionary<string, int>(StringComparer.Ordinal);
        public List<string> CompletedChallenges = new List<string>();
        public List<string> CompletedExercises = new List<string>();
        public List<string> UnlockedTables = new List<string> { "classic" };
        public List<string> UnlockedBallSets = new List<string> { "classic" };
        public List<string> UnlockedCues = new List<string> { "traditional" };
        public string SelectedTable = "classic";
        public string SelectedBallSet = "classic";
        public string SelectedCue = "traditional";
        public List<string> Achievements = new List<string>();
        public List<MatchHistoryEntry> MatchHistory = new List<MatchHistoryEntry>();
        public TournamentState ActiveTournament;
        public bool CareerCompleted;

        public bool HasAchievement(string id) => Achievements.Contains(id);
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

    public sealed class MatchSummary
    {
        public bool Won;
        public PoolGameMode Mode;
        public RulesMode Rules;
        public string Opponent = string.Empty;
        public int PlayerScore;
        public int OpponentScore;
        public int BallsPocketed;
        public int Fouls;
        public int Shots;
        public double PowerSum;
        public double Seconds;
        public int BestRun;
        public int CoinsEarned;
        public int RatingDelta;
        public string Date = string.Empty;
    }

    public static class ProfileManager
    {
        public static PoolStats GetModeStats(PoolProfile profile, RulesMode rules)
        {
            profile.EnsureDefaults();
            string key = PoolNames.RulesName(rules);
            if (!profile.ModeStats.TryGetValue(key, out PoolStats stats)) { stats = new PoolStats(); profile.ModeStats[key] = stats; }
            return stats;
        }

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

        private static void AddAchievement(PoolProfile profile, string id, bool condition)
        {
            if (condition && !profile.Achievements.Contains(id)) profile.Achievements.Add(id);
        }
    }

    public static class CareerManager
    {
        public static CareerStageDef CurrentStage(PoolProfile profile)
        {
            profile.EnsureDefaults();
            if (profile.CareerStageIndex >= CareerCatalog.Stages.Length) return null;
            return CareerCatalog.Stages[profile.CareerStageIndex];
        }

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

    public static class TournamentManager
    {
        private static readonly string[] AiNames = { "Alex Stone", "Mia Vector", "Rafa Break", "Nina Frost", "Owen Rail", "Luna Spin", "Theo Draw", "Kira Ace" };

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

        public static int FindPlayerMatchPair(TournamentState t)
        {
            if (t == null || !t.Active || t.Completed) return -1;
            int player = t.PlayerParticipantIndex;
            for (int i = 0; i + 1 < t.Bracket.Count; i += 2)
                if (t.Bracket[i] == player || t.Bracket[i + 1] == player) return i / 2;
            return -1;
        }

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

        private static int SimulateWinner(TournamentState t, int a, int b, int roundIndex, int matchIndex)
        {
            TournamentParticipant pa = t.Participants[a], pb = t.Participants[b];
            if (pa.IsHuman) return a;
            if (pb.IsHuman) return b;
            Random rng = new Random(t.Seed + roundIndex * 7919 + matchIndex * 104729);
            double chanceA = (pa.Rating + 40.0) / (pa.Rating + pb.Rating + 80.0);
            return rng.NextDouble() < chanceA ? a : b;
        }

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

    public static class CustomizationManager
    {
        public static bool IsTableUnlocked(PoolProfile profile, string id) { profile.EnsureDefaults(); return profile.UnlockedTables.Contains(id); }
        public static bool IsBallSetUnlocked(PoolProfile profile, string id) { profile.EnsureDefaults(); return profile.UnlockedBallSets.Contains(id); }
        public static bool IsCueUnlocked(PoolProfile profile, string id) { profile.EnsureDefaults(); return profile.UnlockedCues.Contains(id); }

        public static bool UnlockTable(PoolProfile profile, string id, out string msg)
        {
            TableDef d = TableCatalog.Get(id); profile.EnsureDefaults();
            if (profile.UnlockedTables.Contains(d.Id)) { msg = d.Name + " is already unlocked."; return true; }
            if (profile.Rating < d.UnlockRating) { msg = "Requires rating " + d.UnlockRating + " (current " + profile.Rating + ")."; return false; }
            if (profile.Coins < d.Price) { msg = "Not enough coins: need " + d.Price.ToString("0") + "."; return false; }
            profile.Coins -= (int)Math.Round(d.Price); profile.UnlockedTables.Add(d.Id);
            msg = "Unlocked " + d.Name + "!"; return true;
        }

        public static bool UnlockBallSet(PoolProfile profile, string id, out string msg)
        {
            BallSetDef d = BallSetCatalog.Get(id); profile.EnsureDefaults();
            if (profile.UnlockedBallSets.Contains(d.Id)) { msg = d.Name + " balls are already unlocked."; return true; }
            if (profile.Rating < d.UnlockRating) { msg = "Requires rating " + d.UnlockRating + " (current " + profile.Rating + ")."; return false; }
            if (profile.Coins < d.Price) { msg = "Not enough coins: need " + d.Price.ToString("0") + "."; return false; }
            profile.Coins -= (int)Math.Round(d.Price); profile.UnlockedBallSets.Add(d.Id);
            msg = "Unlocked " + d.Name + " ball set!"; return true;
        }

        public static bool UnlockCue(PoolProfile profile, string id, out string msg)
        {
            CueDef d = CueCatalog.Get(id); profile.EnsureDefaults();
            if (profile.UnlockedCues.Contains(d.Id)) { msg = d.Name + " is already unlocked."; return true; }
            if (profile.Rating < d.UnlockRating) { msg = "Requires rating " + d.UnlockRating + " (current " + profile.Rating + ")."; return false; }
            if (profile.Coins < d.Price) { msg = "Not enough coins: need " + d.Price.ToString("0") + "."; return false; }
            profile.Coins -= (int)Math.Round(d.Price); profile.UnlockedCues.Add(d.Id);
            msg = "Unlocked " + d.Name + " cue!"; return true;
        }

        public static bool SelectTable(PoolProfile profile, string id, out string msg)
        {
            profile.EnsureDefaults(); TableDef d = TableCatalog.Get(id);
            if (!profile.UnlockedTables.Contains(d.Id)) { msg = d.Name + " is locked."; return false; }
            profile.SelectedTable = d.Id; msg = "Table selected: " + d.Name + " (visual only)."; return true;
        }

        public static bool SelectBallSet(PoolProfile profile, string id, out string msg)
        {
            profile.EnsureDefaults(); BallSetDef d = BallSetCatalog.Get(id);
            if (!profile.UnlockedBallSets.Contains(d.Id)) { msg = d.Name + " balls are locked."; return false; }
            profile.SelectedBallSet = d.Id; msg = "Ball set selected: " + d.Name + " (visual only)."; return true;
        }

        public static bool SelectCue(PoolProfile profile, string id, out string msg)
        {
            profile.EnsureDefaults(); CueDef d = CueCatalog.Get(id);
            if (!profile.UnlockedCues.Contains(d.Id)) { msg = d.Name + " is locked."; return false; }
            profile.SelectedCue = d.Id; msg = "Cue selected: " + d.Name + " (visual only)."; return true;
        }
    }
}
