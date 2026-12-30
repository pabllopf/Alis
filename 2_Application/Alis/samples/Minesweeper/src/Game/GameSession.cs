// --------------------------------------------------------------------------
//  File:GameSession.cs
//  Alis: MINESWEEPER EVOLUTION - mode rules, timers, hints, survival progression and resumable state
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.Minesweeper
{
    /// <summary>Owns one playable run across modes while delegating all cell rules to MinesweeperBoard.</summary>
    public sealed class GameSession
    {
        /// <summary>
        /// The base difficulty
        /// </summary>
        private DifficultyDefinition _baseDifficulty;
        /// <summary>
        /// The base config
        /// </summary>
        private BoardConfig _baseConfig;
        /// <summary>
        /// The question marks setting
        /// </summary>
        private bool _questionMarksSetting;
        /// <summary>
        /// The prefer no guessing
        /// </summary>
        private bool _preferNoGuessing;

        /// <summary>
        /// Gets or sets the value of the mode
        /// </summary>
        public GameMode Mode { get; private set; }
        /// <summary>
        /// Gets or sets the value of the difficulty
        /// </summary>
        public DifficultyLevel Difficulty { get; private set; }
        /// <summary>
        /// Gets or sets the value of the board
        /// </summary>
        public MinesweeperBoard Board { get; private set; }
        /// <summary>
        /// Gets or sets the value of the daily key
        /// </summary>
        public string DailyKey { get; private set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the survival level
        /// </summary>
        public int SurvivalLevel { get; private set; } = 1;
        /// <summary>
        /// Gets or sets the value of the levels cleared
        /// </summary>
        public int LevelsCleared { get; private set; }
        /// <summary>
        /// Gets or sets the value of the elapsed seconds
        /// </summary>
        public double ElapsedSeconds { get; private set; }
        /// <summary>
        /// Gets or sets the value of the time remaining
        /// </summary>
        public double TimeRemaining { get; private set; }
        /// <summary>
        /// Gets or sets the value of the has time limit
        /// </summary>
        public bool HasTimeLimit { get; private set; }
        /// <summary>
        /// Gets or sets the value of the paused
        /// </summary>
        public bool Paused { get; private set; }
        /// <summary>
        /// Gets or sets the value of the hints used
        /// </summary>
        public int HintsUsed { get; private set; }
        /// <summary>
        /// Gets or sets the value of the hint penalty seconds
        /// </summary>
        public int HintPenaltySeconds { get; private set; }
        /// <summary>
        /// Gets or sets the value of the flags placed total
        /// </summary>
        public int FlagsPlacedTotal { get; private set; }
        /// <summary>
        /// Gets or sets the value of the wrong flag placements
        /// </summary>
        public int WrongFlagPlacements { get; private set; }
        /// <summary>
        /// Gets or sets the value of the mistakes
        /// </summary>
        public int Mistakes { get; private set; }
        /// <summary>
        /// Gets or sets the value of the penalty seconds
        /// </summary>
        public double PenaltySeconds { get; private set; }
        /// <summary>
        /// Gets or sets the value of the stats recorded
        /// </summary>
        public bool StatsRecorded { get; set; }

        /// <summary>
        /// Gets the value of the config
        /// </summary>
        public BoardConfig Config => Board.Config;
        /// <summary>
        /// Gets the value of the status
        /// </summary>
        public BoardStatus Status => Board.Status;
        /// <summary>
        /// Gets the value of the loss reason
        /// </summary>
        public LossReason LossReason => Board.LossReason;
        /// <summary>
        /// Gets the value of the is finished
        /// </summary>
        public bool IsFinished => Board.Status == BoardStatus.Won || Board.Status == BoardStatus.Lost;
        /// <summary>
        /// Gets the value of the hints allowed
        /// </summary>
        public bool HintsAllowed => ModeRules.AllowsHints(Mode);
        /// <summary>
        /// Gets the value of the question marks allowed
        /// </summary>
        public bool QuestionMarksAllowed => Board.Config.AllowQuestionMarks;
        /// <summary>
        /// Gets the value of the final time seconds
        /// </summary>
        public double FinalTimeSeconds => ElapsedSeconds + PenaltySeconds;
        /// <summary>
        /// Gets the value of the mode label
        /// </summary>
        public string ModeLabel => DifficultyCatalog.ModeName(Mode);
        /// <summary>
        /// Gets the value of the difficulty label
        /// </summary>
        public string DifficultyLabel => Difficulty == DifficultyLevel.Custom ? "Custom " + Config.Signature : DifficultyCatalog.Name(Difficulty);
        /// <summary>
        /// Gets the value of the bucket key
        /// </summary>
        public string BucketKey => ModeRules.BucketKey(Mode, Difficulty, _baseConfig);
        /// <summary>
        /// Gets the value of the bucket label
        /// </summary>
        public string BucketLabel => ModeRules.BucketLabel(BucketKey);
        /// <summary>
        /// Gets the value of the display time
        /// </summary>
        public double DisplayTime => HasTimeLimit ? TimeRemaining : ElapsedSeconds;

        /// <summary>
        /// Initializes a new instance of the <see cref="GameSession"/> class
        /// </summary>
        private GameSession() { }

        /// <summary>Creates a new run with mode-specific configuration, timers and deterministic or random seed.</summary>
        public static GameSession Create(GameMode mode, DifficultyLevel difficulty, BoardConfig customConfig, ulong? seed,
            DateTime? dailyDate, bool questionMarksSetting, bool preferNoGuessing, int hintPenaltySeconds)
        {
            GameSession session = new GameSession();
            session.Mode = mode;
            session._questionMarksSetting = questionMarksSetting;
            session._preferNoGuessing = preferNoGuessing;
            session.HintPenaltySeconds = Math.Max(0, Math.Min(60, hintPenaltySeconds));
            if (mode == GameMode.Custom)
            {
                if (customConfig == null) throw new ArgumentNullException(nameof(customConfig));
                if (!customConfig.Validate(out string cfgError)) throw new ArgumentException(cfgError, nameof(customConfig));
                session.Difficulty = DifficultyLevel.Custom;
                session._baseDifficulty = DifficultyCatalog.Custom(customConfig);
                session._baseConfig = customConfig.Clone();
                session._baseConfig.AllowQuestionMarks = customConfig.AllowQuestionMarks;
                session._baseConfig.NoGuessing = customConfig.NoGuessing;
            }
            else if (mode == GameMode.Hardcore)
            {
                session.Difficulty = difficulty == DifficultyLevel.Custom ? DifficultyLevel.Expert : difficulty;
                session._baseDifficulty = DifficultyCatalog.Get(session.Difficulty);
                session._baseConfig = ModeRules.HardcoreConfig(session._baseDifficulty, questionMarksSetting);
            }
            else if (mode == GameMode.DailyChallenge)
            {
                session.Difficulty = difficulty == DifficultyLevel.Custom ? DifficultyLevel.Intermediate : difficulty;
                session._baseDifficulty = DifficultyCatalog.Get(session.Difficulty);
                session._baseConfig = ModeRules.BuildConfig(mode, session.Difficulty, null, true, false);
            }
            else
            {
                session.Difficulty = difficulty == DifficultyLevel.Custom ? DifficultyLevel.Beginner : difficulty;
                session._baseDifficulty = DifficultyCatalog.Get(session.Difficulty);
                session._baseConfig = ModeRules.BuildConfig(mode, session.Difficulty, null, questionMarksSetting, preferNoGuessing);
            }
            if (!session._baseConfig.Validate(out string error)) throw new ArgumentException(error, nameof(customConfig));

            ulong sessionSeed;
            if (mode == GameMode.DailyChallenge)
            {
                DateTime date = dailyDate ?? DateTime.UtcNow;
                session.DailyKey = SeedService.DailyKey(date);
                sessionSeed = seed ?? SeedService.DailySeed(date, session.Difficulty);
            }
            else sessionSeed = seed ?? SeedService.NewSeed();

            session.SurvivalLevel = 1;
            BoardConfig boardConfig = mode == GameMode.Survival
                ? ModeRules.SurvivalConfig(session._baseDifficulty, 1, questionMarksSetting)
                : session._baseConfig.Clone();
            session.Board = new MinesweeperBoard(boardConfig, sessionSeed);
            session.ConfigureTimer();
            return session;
        }

        /// <summary>
        /// Configures the timer
        /// </summary>
        private void ConfigureTimer()
        {
            DifficultyDefinition def = Difficulty == DifficultyLevel.Custom ? DifficultyCatalog.Custom(_baseConfig) : DifficultyCatalog.Get(Difficulty);
            int limit = ModeRules.TimeLimitSeconds(Mode, def, SurvivalLevel);
            HasTimeLimit = limit > 0;
            TimeRemaining = limit;
        }

        /// <summary>Restarts with a fresh board. Daily challenges keep their deterministic seed; other modes get a new one unless supplied.</summary>
        public void Restart(ulong? seedOverride = null)
        {
            ulong seed = Mode == GameMode.DailyChallenge ? Board.Seed : (seedOverride ?? SeedService.NewSeed());
            SurvivalLevel = 1;
            LevelsCleared = 0;
            ElapsedSeconds = 0;
            PenaltySeconds = 0;
            HintsUsed = 0;
            FlagsPlacedTotal = 0;
            WrongFlagPlacements = 0;
            Mistakes = 0;
            Paused = false;
            StatsRecorded = false;
            BoardConfig cfg = Mode == GameMode.Survival
                ? ModeRules.SurvivalConfig(_baseDifficulty, 1, _questionMarksSetting)
                : _baseConfig.Clone();
            Board = new MinesweeperBoard(cfg, seed);
            ConfigureTimer();
        }

        /// <summary>Advances real-time timers; paused or Ready boards do not tick. Returns true when a timeout ends the run.</summary>
        public bool Tick(double deltaSeconds)
        {
            if (Paused || deltaSeconds <= 0.0 || Board.Status != BoardStatus.Playing) return false;
            ElapsedSeconds += deltaSeconds;
            if (!HasTimeLimit) return false;
            TimeRemaining = Math.Max(0.0, TimeRemaining - deltaSeconds);
            if (TimeRemaining <= 0.0)
            {
                Board.ForceLoss(LossReason.Timeout);
                Mistakes++;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Pauses this instance
        /// </summary>
        public void Pause() { Paused = true; }
        /// <summary>
        /// Resumes this instance
        /// </summary>
        public void Resume() { if (!IsFinished) Paused = false; }
        /// <summary>
        /// Toggles the pause
        /// </summary>
        public void TogglePause() { if (!IsFinished) Paused = !Paused; }

        /// <summary>
        /// Reveals the index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The turn result</returns>
        public TurnResult Reveal(int index)
        {
            if (Paused || IsFinished) return TurnResult.NoChange(Status, LossReason);
            MoveResult result = Board.Reveal(index);
            if (!result.Changed) return TurnResult.NoChange(Status, LossReason);
            if (result.Lost) Mistakes++;
            return CompleteBoardResult(result);
        }

        /// <summary>
        /// Chords the index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The turn result</returns>
        public TurnResult Chord(int index)
        {
            if (Paused || IsFinished) return TurnResult.NoChange(Status, LossReason);
            MoveResult result = Board.Chord(index);
            if (!result.Changed) return TurnResult.NoChange(Status, LossReason);
            if (result.Lost) Mistakes++;
            return CompleteBoardResult(result);
        }

        /// <summary>
        /// Completes the board result using the specified result
        /// </summary>
        /// <param name="result">The result</param>
        /// <returns>The turn</returns>
        private TurnResult CompleteBoardResult(MoveResult result)
        {
            TurnResult turn = new TurnResult
            {
                Changed = result.Changed, Won = result.Won, Lost = result.Lost,
                TriggeredMine = result.TriggeredMine, ChordOpened = result.ChordOpened,
                Status = result.Status, Reason = result.Reason
            };
            turn.Revealed.AddRange(result.Revealed);
            if (result.Won && Mode == GameMode.Survival)
            {
                int completed = SurvivalLevel;
                LevelsCleared++;
                SurvivalLevel++;
                ulong nextSeed = SeedService.Mix(Board.Seed, (ulong)SurvivalLevel * 0x9E3779B97F4A7C15UL);
                BoardConfig nextConfig = ModeRules.SurvivalConfig(_baseDifficulty, SurvivalLevel, _questionMarksSetting);
                Board = new MinesweeperBoard(nextConfig, nextSeed);
                ConfigureTimer();
                Paused = false;
                turn.LevelCleared = true;
                turn.CompletedLevel = completed;
                turn.Won = false;
                turn.Lost = false;
                turn.Changed = true;
                turn.Status = BoardStatus.Ready;
                turn.Reason = LossReason.None;
                turn.TriggeredMine = -1;
                turn.Revealed.Clear();
            }
            else if (result.Won)
            {
                Paused = false;
            }
            else if (result.Lost)
            {
                Paused = false;
            }
            return turn;
        }

        /// <summary>
        /// Cycles the mark using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The change</returns>
        public MarkChange CycleMark(int index)
        {
            if (Paused || IsFinished) return new MarkChange();
            MarkChange change = Board.CycleMark(index);
            TrackMarkChange(index, change);
            return change;
        }

        /// <summary>
        /// Toggles the flag using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The change</returns>
        public MarkChange ToggleFlag(int index)
        {
            if (Paused || IsFinished) return new MarkChange();
            MarkChange change = Board.ToggleFlag(index);
            TrackMarkChange(index, change);
            return change;
        }

        /// <summary>
        /// Toggles the question using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The mark change</returns>
        public MarkChange ToggleQuestion(int index)
        {
            if (Paused || IsFinished) return new MarkChange();
            return Board.ToggleQuestion(index);
        }

        /// <summary>
        /// Tracks the mark change using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <param name="change">The change</param>
        private void TrackMarkChange(int index, MarkChange change)
        {
            if (!change.Changed) return;
            if (change.OldMark != MarkState.Flag && change.NewMark == MarkState.Flag)
            {
                FlagsPlacedTotal++;
                if (Board.Generated && !Board.IsMineAt(index)) WrongFlagPlacements++;
            }
        }

        /// <summary>Requests a logically derived hint. Hardcore and Daily never allow hints.</summary>
        public HintResult RequestHint()
        {
            if (!HintsAllowed) return new HintResult { Kind = HintKind.Disabled, Message = "Hints are disabled in " + ModeLabel + "." };
            if (Paused) return new HintResult { Kind = HintKind.Disabled, Message = "Resume the game to request a hint." };
            if (IsFinished) return new HintResult { Kind = HintKind.None, Message = "The game is over." };
            HintResult hint = HintSystem.FindHint(Board);
            if (hint.Kind == HintKind.SafeCell || hint.Kind == HintKind.MineCell || hint.Kind == HintKind.RemoveFlag)
            {
                HintsUsed++;
                PenaltySeconds += HintPenaltySeconds;
            }
            return hint;
        }

        /// <summary>Snapshot of current counts and board layout used by persistence and results.</summary>
        public SessionOutcome CreateOutcome()
        {
            bool won = Board.Status == BoardStatus.Won;
            int incorrect = Board.Generated ? Board.IncorrectFlagCount() : 0;
            int correct = Board.Generated ? Board.CorrectFlagCount() : 0;
            bool perfect = won && WrongFlagPlacements == 0 && incorrect == 0 && Mistakes == 0 && HintsUsed == 0;
            double par = ModeRules.ParTimeSeconds(_baseConfig, Difficulty);
            return new SessionOutcome
            {
                Mode = Mode, Difficulty = Difficulty, BoardLabel = _baseConfig.Signature,
                ModeLabel = ModeLabel, Won = won, Reason = Board.LossReason, TimeSeconds = FinalTimeSeconds,
                Mines = Board.MineCount, Width = Config.Width, Height = Config.Height,
                FlagsPlaced = FlagsPlacedTotal, Mistakes = Mistakes, HintsUsed = HintsUsed,
                IncorrectFlags = incorrect, WrongFlagPlacements = WrongFlagPlacements, CorrectFlags = correct,
                Perfect = perfect, NoGuessProven = Board.NoGuessProven, UsedNoGuessing = _baseConfig.NoGuessing,
                SurvivalLevel = SurvivalLevel, LevelsCleared = LevelsCleared, DailyKey = DailyKey, Seed = Board.Seed,
                SpeedDemonEligible = won && FinalTimeSeconds <= par
            };
        }

        /// <summary>
        /// Creates the snapshot
        /// </summary>
        /// <returns>The session snapshot</returns>
        public SessionSnapshot CreateSnapshot()
        {
            return new SessionSnapshot
            {
                Mode = Mode, Difficulty = Difficulty, BaseConfig = _baseConfig.Clone(), Config = Config.Clone(),
                Seed = Board.Seed, DailyKey = DailyKey, SurvivalLevel = SurvivalLevel, LevelsCleared = LevelsCleared,
                ElapsedSeconds = ElapsedSeconds, TimeRemaining = TimeRemaining, PenaltySeconds = PenaltySeconds,
                HasTimeLimit = HasTimeLimit, HintsUsed = HintsUsed, HintPenaltySeconds = HintPenaltySeconds,
                FlagsPlacedTotal = FlagsPlacedTotal, WrongFlagPlacements = WrongFlagPlacements, Mistakes = Mistakes,
                Generated = Board.Generated, Status = Board.Status, Reason = Board.LossReason,
                DetonatedIndex = Board.DetonatedIndex, FirstRevealIndex = Board.FirstRevealIndex,
                MineBits = Board.MineBits(), RevealedBits = Board.RevealedBits(), MarkDigits = Board.MarkDigits(),
                NoGuessProven = Board.NoGuessProven, NoGuessAttempts = Board.NoGuessAttempts
            };
        }

        /// <summary>Validates and restores a resumable session snapshot.</summary>
        public static bool TryRestore(SessionSnapshot snapshot, out GameSession session, out string error)
        {
            session = null;
            error = string.Empty;
            if (snapshot == null) { error = "No snapshot."; return false; }
            if (snapshot.Mode == GameMode.Custom && snapshot.Difficulty != DifficultyLevel.Custom) { error = "Custom mode requires custom difficulty."; return false; }
            if (snapshot.SurvivalLevel < 1 || snapshot.SurvivalLevel > ModeRules.MaxSurvivalLevel + 1) { error = "Invalid survival level."; return false; }
            if (snapshot.HintPenaltySeconds < 0 || snapshot.HintPenaltySeconds > 60) { error = "Invalid hint penalty."; return false; }
            if (!MinesweeperBoard.TryRestore(snapshot.Config, snapshot.Seed, snapshot.Generated, snapshot.Status, snapshot.Reason,
                    snapshot.DetonatedIndex, snapshot.FirstRevealIndex, snapshot.MineBits, snapshot.RevealedBits, snapshot.MarkDigits,
                    snapshot.NoGuessProven, snapshot.NoGuessAttempts, out MinesweeperBoard board, out error))
                return false;
            if (snapshot.BaseConfig == null || !snapshot.BaseConfig.Validate(out error)) return false;
            GameSession restored = new GameSession();
            restored.Mode = snapshot.Mode;
            restored.Difficulty = snapshot.Difficulty;
            restored._baseConfig = snapshot.BaseConfig.Clone();
            restored._questionMarksSetting = restored._baseConfig.AllowQuestionMarks;
            restored._preferNoGuessing = restored._baseConfig.NoGuessing;
            restored._baseDifficulty = snapshot.Difficulty == DifficultyLevel.Custom
                ? DifficultyCatalog.Custom(restored._baseConfig)
                : DifficultyCatalog.Get(snapshot.Difficulty);
            if (snapshot.Mode == GameMode.Survival)
            {
                BoardConfig expected = ModeRules.SurvivalConfig(restored._baseDifficulty, snapshot.SurvivalLevel, restored._baseConfig.AllowQuestionMarks);
                if (expected.Width != snapshot.Config.Width || expected.Height != snapshot.Config.Height || expected.Mines != snapshot.Config.Mines)
                { error = "Snapshot survival board does not match its level configuration."; return false; }
            }
            restored.Board = board;
            restored.DailyKey = snapshot.DailyKey ?? string.Empty;
            restored.SurvivalLevel = snapshot.Mode == GameMode.Survival ? snapshot.SurvivalLevel : 1;
            restored.LevelsCleared = Math.Max(0, snapshot.LevelsCleared);
            restored.ElapsedSeconds = Math.Max(0, snapshot.ElapsedSeconds);
            restored.TimeRemaining = Math.Max(0, snapshot.TimeRemaining);
            restored.PenaltySeconds = Math.Max(0, snapshot.PenaltySeconds);
            restored.HasTimeLimit = snapshot.HasTimeLimit;
            restored.HintsUsed = Math.Max(0, snapshot.HintsUsed);
            restored.HintPenaltySeconds = snapshot.HintPenaltySeconds;
            restored.FlagsPlacedTotal = Math.Max(0, snapshot.FlagsPlacedTotal);
            restored.WrongFlagPlacements = Math.Max(0, snapshot.WrongFlagPlacements);
            restored.Mistakes = Math.Max(0, snapshot.Mistakes);
            restored.Paused = false;
            restored.StatsRecorded = snapshot.Status == BoardStatus.Won || snapshot.Status == BoardStatus.Lost;
            if (restored.HasTimeLimit && restored.TimeRemaining <= 0 && restored.Status == BoardStatus.Playing)
            { error = "Timed snapshot has no remaining time while still playing."; return false; }
            session = restored;
            return true;
        }
    }
}
