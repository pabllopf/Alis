// --------------------------------------------------------------------------
//  File:PoolGame.cs
//  Alis: POOL LEGENDS - match orchestration, shot lifecycle, fixed-step simulation, AI turn flow, training/challenge integration and snapshots
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.PoolLegends
{
    /// <summary>
    /// The shot history entry class
    /// </summary>
    public sealed class ShotHistoryEntry
    {
        /// <summary>
        /// The shot number
        /// </summary>
        public int ShotNumber;
        /// <summary>
        /// The player index
        /// </summary>
        public int PlayerIndex;
        /// <summary>
        /// The empty
        /// </summary>
        public string PlayerName = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string PlayerAction = string.Empty;
        /// <summary>
        /// The power
        /// </summary>
        public float Power;
        /// <summary>
        /// The masse
        /// </summary>
        public float SideSpin, TopSpin, Masse;
        /// <summary>
        /// The list
        /// </summary>
        public List<int> PocketedBalls = new List<int>();
        /// <summary>
        /// The foul
        /// </summary>
        public bool Foul;
        /// <summary>
        /// The empty
        /// </summary>
        public string FoulReason = string.Empty;
        /// <summary>
        /// The cue scratch
        /// </summary>
        public bool CueScratch;
        /// <summary>
        /// The continue turn
        /// </summary>
        public bool ContinueTurn;
        /// <summary>
        /// The score change
        /// </summary>
        public int ScoreChange;
        /// <summary>
        /// The empty
        /// </summary>
        public string Message = string.Empty;
        /// <summary>
        /// The was break
        /// </summary>
        public bool WasBreak;
    }

    /// <summary>
    /// The pool game class
    /// </summary>
    public sealed class PoolGame
    {
        /// <summary>
        /// Gets or sets the value of the physics
        /// </summary>
        public PoolPhysics Physics { get; private set; }
        /// <summary>
        /// Gets or sets the value of the match
        /// </summary>
        public MatchState Match { get; private set; }
        /// <summary>
        /// Gets or sets the value of the rules
        /// </summary>
        public RulesEngine Rules { get; private set; }
        /// <summary>
        /// Gets or sets the value of the setup
        /// </summary>
        public MatchSetup Setup { get; private set; } = new MatchSetup();
        /// <summary>
        /// Gets or sets the value of the profile
        /// </summary>
        public PoolProfile Profile { get; private set; }
        /// <summary>
        /// Gets or sets the value of the settings
        /// </summary>
        public PoolSettings Settings { get; set; } = new PoolSettings();
        /// <summary>
        /// Gets or sets the value of the training
        /// </summary>
        public TrainingManager Training { get; private set; } = new TrainingManager();
        /// <summary>
        /// Gets or sets the value of the challenges
        /// </summary>
        public ChallengeManager Challenges { get; private set; } = new ChallengeManager();
        /// <summary>
        /// Gets or sets the value of the editor
        /// </summary>
        public ScenarioEditor Editor { get; private set; } = new ScenarioEditor();
        /// <summary>
        /// Gets or sets the value of the training active
        /// </summary>
        public bool TrainingActive { get; private set; }
        /// <summary>
        /// Gets or sets the value of the challenge active
        /// </summary>
        public bool ChallengeActive { get; private set; }

        /// <summary>
        /// The aim angle
        /// </summary>
        public float AimAngle;
        /// <summary>
        /// The current power
        /// </summary>
        public float CurrentPower = 0.55f;
        /// <summary>
        /// The side spin
        /// </summary>
        public float SideSpin;
        /// <summary>
        /// The top spin
        /// </summary>
        public float TopSpin;
        /// <summary>
        /// The masse
        /// </summary>
        public float Masse;
        /// <summary>
        /// The elapsed seconds
        /// </summary>
        public float ElapsedSeconds;
        /// <summary>
        /// The cue anim time
        /// </summary>
        public float CueAnimTime;
        /// <summary>
        /// The idle
        /// </summary>
        public CueAnimState CueAnimState = CueAnimState.Idle;
        /// <summary>
        /// The ai think timer
        /// </summary>
        public float AiThinkTimer;
        /// <summary>
        /// The ai think seconds
        /// </summary>
        public float AiThinkSeconds = 0.6f;
        /// <summary>
        /// Gets or sets the value of the ai preparing
        /// </summary>
        public bool AiPreparing { get; private set; }
        /// <summary>
        /// The empty
        /// </summary>
        public string LastAiDescription = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string LastMessage = string.Empty;
        /// <summary>
        /// Gets or sets the value of the last shot power
        /// </summary>
        public float LastShotPower { get; private set; }
        /// <summary>
        /// Gets or sets the value of the shots fired
        /// </summary>
        public int ShotsFired { get; private set; }
        /// <summary>
        /// Gets the value of the best run
        /// </summary>
        public int BestRun => _bestRun;
        /// <summary>
        /// Gets the value of the current run
        /// </summary>
        public int CurrentRun => _run;
        /// <summary>
        /// Gets or sets the value of the last cue strike
        /// </summary>
        public PoolEvent LastCueStrike { get; private set; }
        /// <summary>
        /// Gets or sets the value of the accumulator
        /// </summary>
        public float Accumulator { get; private set; }
        /// <summary>
        /// The max steps per frame
        /// </summary>
        public int MaxStepsPerFrame = 20;
        /// <summary>
        /// Gets or sets the value of the last step count
        /// </summary>
        public int LastStepCount { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last context
        /// </summary>
        public ShotContext LastContext { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last outcome
        /// </summary>
        public ShotOutcome LastOutcome { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last training evaluation
        /// </summary>
        public TrainingEvaluation LastTrainingEvaluation { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last challenge evaluation
        /// </summary>
        public TrainingEvaluation LastChallengeEvaluation { get; private set; }
        /// <summary>
        /// Gets or sets the value of the history
        /// </summary>
        public List<ShotHistoryEntry> History { get; private set; } = new List<ShotHistoryEntry>();
        /// <summary>
        /// Gets or sets the value of the game events
        /// </summary>
        public List<PoolEvent> GameEvents { get; private set; } = new List<PoolEvent>();
        /// <summary>
        /// Gets the value of the is shot in progress
        /// </summary>
        public bool IsShotInProgress => _shotActive || (Physics != null && !Physics.AllStopped());

        /// <summary>
        /// The shot active
        /// </summary>
        private bool _shotActive;
        /// <summary>
        /// The shot was break
        /// </summary>
        private bool _shotWasBreak;
        /// <summary>
        /// The shot shooter index
        /// </summary>
        private int _shotShooterIndex;
        /// <summary>
        /// The hash set
        /// </summary>
        private HashSet<int> _ballsAtStart = new HashSet<int>();
        /// <summary>
        /// The pool event
        /// </summary>
        private List<PoolEvent> _shotEvents = new List<PoolEvent>();
        /// <summary>
        /// The shot cue start
        /// </summary>
        private float _shotCueStartX, _shotCueStartY;
        /// <summary>
        /// The last masse
        /// </summary>
        private float _lastSide, _lastTop, _lastMasse;
        /// <summary>
        /// The pending ai shot
        /// </summary>
        private AIShot _pendingAiShot;
        /// <summary>
        /// The run
        /// </summary>
        private int _run;
        /// <summary>
        /// The best run
        /// </summary>
        private int _bestRun;
        /// <summary>
        /// The challenge rewarded
        /// </summary>
        private bool _challengeRewarded;

        /// <summary>
        /// Initializes a new instance of the <see cref="PoolGame"/> class
        /// </summary>
        /// <param name="settings">The settings</param>
        /// <param name="profile">The profile</param>
        public PoolGame(PoolSettings settings = null, PoolProfile profile = null)
        {
            Settings = settings ?? new PoolSettings();
            Settings.Sanitize();
            Profile = profile;
        }

        // ------------------------------------------------------------------
        //  Match creation and mode setup
        // ------------------------------------------------------------------

        /// <summary>
        /// News the match using the specified setup
        /// </summary>
        /// <param name="setup">The setup</param>
        /// <param name="profile">The profile</param>
        /// <param name="settings">The settings</param>
        public void NewMatch(MatchSetup setup, PoolProfile profile = null, PoolSettings settings = null)
        {
            Setup = (setup ?? new MatchSetup()).Clone();
            if (Setup.RuleConfig == null) Setup.RuleConfig = RulesConfig.ForMode(Setup.Rules);
            if (profile != null) Profile = profile;
            if (settings != null) { Settings = settings; Settings.Sanitize(); }
            bool trainingRequested = Setup.Mode == PoolGameMode.Practice && !string.IsNullOrEmpty(Setup.ExerciseId);
            bool challengeRequested = Setup.Mode == PoolGameMode.Challenge;
            if (trainingRequested || challengeRequested)
            {
                Setup.Rules = RulesMode.FreePractice;
                Setup.RuleConfig = RulesConfig.ForMode(RulesMode.FreePractice);
            }
            TrainingActive = trainingRequested;
            ChallengeActive = challengeRequested;
            if (TrainingActive)
            {
                if (Training == null || Training.Current == null || Training.Current.Id != Setup.ExerciseId)
                {
                    Training = new TrainingManager();
                    ExerciseDef def = TrainingCatalog.GetExercise(Setup.ExerciseId);
                    int idx = Array.IndexOf(TrainingCatalog.Exercises, def);
                    Training.Select(Math.Max(0, idx));
                }
            }
            else if (!ChallengeActive) Training = new TrainingManager();
            if (ChallengeActive)
            {
                if (Challenges == null || Challenges.Current == null || Challenges.Current.Id != Setup.ChallengeId)
                {
                    Challenges = new ChallengeManager();
                    ChallengeDef def = TrainingCatalog.GetChallenge(Setup.ChallengeId);
                    int idx = Array.IndexOf(TrainingCatalog.Challenges, def);
                    Challenges.Select(Math.Max(0, idx));
                }
            }
            else if (!TrainingActive) Challenges = new ChallengeManager();

            List<PlayerState> players = BuildPlayers(Setup);
            Match = new MatchState
            {
                Mode = Setup.Mode, Rules = Setup.Rules, Config = Setup.RuleConfig.Clone(), Players = players, CurrentPlayerIndex = 0,
                FreePractice = Setup.Rules == RulesMode.FreePractice, IsOpenTable = true, IsBreak = true, IsBallInHand = false, GameOver = false, WinnerIndex = -1
            };
            Rules = RulesFactory.Create(Setup.Rules);
            Rules.Config = Setup.RuleConfig.Clone();
            Rules.InitializeMatch(Match);
            Match.Config = Setup.RuleConfig.Clone();

            Physics = new PoolPhysics();
            if (TrainingActive && Training != null) Training.ApplyToPhysics(Physics);
            else if (ChallengeActive && Challenges != null) Challenges.ApplyToPhysics(Physics);
            else RackSystem.RackMode(Physics, Setup.Rules, Setup.Seed);
            Physics.Events.Clear();

            History.Clear(); GameEvents.Clear();
            ElapsedSeconds = 0f; ShotsFired = 0; _run = 0; _bestRun = 0; _challengeRewarded = false;
            AimAngle = 0f; CurrentPower = 0.55f; SideSpin = TopSpin = Masse = 0f;
            CueAnimState = CueAnimState.Idle; CueAnimTime = 0f; AiThinkTimer = 0f; AiPreparing = false; AiThinkSeconds = 0.45f + (int)Setup.Difficulty * 0.12f;
            LastAiDescription = string.Empty; LastMessage = string.Empty; LastContext = null; LastOutcome = null; LastTrainingEvaluation = null; LastChallengeEvaluation = null; LastCueStrike = null;
            _shotActive = false; _shotEvents.Clear(); _pendingAiShot = null;
            Accumulator = 0f; LastStepCount = 0;
            if (TrainingActive && Training != null) LastMessage = "Training: " + Training.Current.Name;
            else if (ChallengeActive && Challenges != null) LastMessage = "Challenge: " + Challenges.Current.Name;
            else if (Match.IsBreak) LastMessage = Setup.Rules == RulesMode.FreePractice ? "Free practice - aim and shoot." : "Break shot - " + Match.CurrentPlayer.Name + " to break.";
            else LastMessage = Match.CurrentPlayer.Name + " to shoot.";
        }

        /// <summary>
        /// Builds the players using the specified setup
        /// </summary>
        /// <param name="setup">The setup</param>
        /// <returns>The players</returns>
        private static List<PlayerState> BuildPlayers(MatchSetup setup)
        {
            List<PlayerState> players = new List<PlayerState>();
            bool free = setup.Rules == RulesMode.FreePractice;
            if (free)
            {
                players.Add(new PlayerState { Index = 0, Name = setup.Player1Name, IsAI = false });
                return players;
            }
            if (setup.Rules == RulesMode.Cutthroat)
            {
                bool p1Ai = setup.Player1IsAI;
                bool p2Human = setup.Mode == PoolGameMode.LocalMultiplayer && !setup.Player2IsAI;
                players.Add(new PlayerState { Index = 0, Name = setup.Player1Name, IsAI = p1Ai });
                players.Add(new PlayerState { Index = 1, Name = setup.Player2Name, IsAI = !p2Human });
                players.Add(new PlayerState { Index = 2, Name = setup.Player3Name, IsAI = true });
                return players;
            }
            players.Add(new PlayerState { Index = 0, Name = setup.Player1Name, IsAI = setup.Player1IsAI });
            bool secondAi = setup.Mode == PoolGameMode.LocalMultiplayer ? false : setup.Player2IsAI;
            players.Add(new PlayerState { Index = 1, Name = setup.Player2Name, IsAI = secondAi });
            return players;
        }

        /// <summary>
        /// Starts the training using the specified profile
        /// </summary>
        /// <param name="profile">The profile</param>
        /// <param name="index">The index</param>
        /// <param name="settings">The settings</param>
        public void StartTraining(PoolProfile profile, int index, PoolSettings settings = null)
        {
            index = ((index % TrainingCatalog.Exercises.Length) + TrainingCatalog.Exercises.Length) % TrainingCatalog.Exercises.Length;
            ExerciseDef def = TrainingCatalog.Exercises[index];
            Training = new TrainingManager(); Training.Select(index);
            MatchSetup setup = MatchSetup.ForMode(PoolGameMode.Practice, RulesMode.FreePractice, AIDifficulty.Intermediate);
            setup.ExerciseId = def.Id; setup.Player1Name = profile != null ? profile.PlayerName : "Player 1"; setup.Player1IsAI = false; setup.Player2IsAI = false;
            setup.TrainingMode = true;
            NewMatch(setup, profile, settings);
        }

        /// <summary>
        /// Starts the challenge using the specified profile
        /// </summary>
        /// <param name="profile">The profile</param>
        /// <param name="index">The index</param>
        /// <param name="settings">The settings</param>
        public void StartChallenge(PoolProfile profile, int index, PoolSettings settings = null)
        {
            index = ((index % TrainingCatalog.Challenges.Length) + TrainingCatalog.Challenges.Length) % TrainingCatalog.Challenges.Length;
            ChallengeDef def = TrainingCatalog.Challenges[index];
            Challenges = new ChallengeManager(); Challenges.Select(index);
            MatchSetup setup = MatchSetup.ForMode(PoolGameMode.Challenge, RulesMode.FreePractice, AIDifficulty.Intermediate);
            setup.ChallengeId = def.Id; setup.Player1Name = profile != null ? profile.PlayerName : "Player 1"; setup.Player1IsAI = false; setup.Player2IsAI = false;
            NewMatch(setup, profile, settings);
        }

        /// <summary>
        /// Starts the scenario using the specified scenario
        /// </summary>
        /// <param name="scenario">The scenario</param>
        /// <param name="versusAi">The versus ai</param>
        /// <param name="profile">The profile</param>
        /// <param name="settings">The settings</param>
        /// <returns>The bool</returns>
        public bool StartScenario(PoolScenario scenario, bool versusAi = false, PoolProfile profile = null, PoolSettings settings = null)
        {
            if (scenario == null) return false;
            RulesMode rules = RulesMode.FreePractice;
            if (versusAi)
            {
                switch (scenario.PlayMode)
                {
                    case ScenarioPlayMode.EightBall: rules = RulesMode.EightBall; break;
                    case ScenarioPlayMode.NineBall: rules = RulesMode.NineBall; break;
                    case ScenarioPlayMode.TenBall: rules = RulesMode.TenBall; break;
                    case ScenarioPlayMode.StraightPool: rules = RulesMode.StraightPool; break;
                    default: rules = RulesMode.FreePractice; break;
                }
            }
            MatchSetup setup = MatchSetup.ForMode(versusAi ? PoolGameMode.QuickMatch : PoolGameMode.Practice, rules, AIDifficulty.Intermediate);
            setup.Player1Name = profile != null ? profile.PlayerName : "Player 1";
            setup.Player2IsAI = versusAi;
            setup.Player2Name = versusAi ? "Scenario Rival" : "Player 2";
            NewMatch(setup, profile, settings);
            ApplyScenario(scenario);
            LastMessage = "Scenario: " + scenario.Name;
            return true;
        }

        /// <summary>
        /// Applies the scenario using the specified scenario
        /// </summary>
        /// <param name="scenario">The scenario</param>
        public void ApplyScenario(PoolScenario scenario)
        {
            if (scenario == null || Physics == null) return;
            Physics.ClearAll();
            bool hasCue = false;
            foreach (ScenarioBallDef b in scenario.Balls)
            {
                if (b.BallId < 0 || b.BallId > 15) continue;
                float x = PoolMath.Clamp(b.X, Physics.Table.BallRadius, Physics.Table.Width - Physics.Table.BallRadius);
                float y = PoolMath.Clamp(b.Y, Physics.Table.BallRadius, Physics.Table.Height - Physics.Table.BallRadius);
                Physics.ActivateBall(b.BallId, x, y);
                PoolBall pb = Physics.GetBall(b.BallId);
                if (pb != null) pb.Kind = b.Kind;
                if (b.BallId == 0) hasCue = true;
            }
            if (!hasCue) { (float x, float y) = RackSystem.FindCueBallSpot(Physics, false); Physics.ActivateBall(0, x, y); }
            Physics.Events.Clear();
            ClearActiveShotState();
        }

        /// <summary>
        /// Clears the active shot state
        /// </summary>
        private void ClearActiveShotState()
        {
            _shotActive = false; _shotEvents.Clear(); Accumulator = 0f; AiPreparing = false; _pendingAiShot = null; AiThinkTimer = 0f; CueAnimState = CueAnimState.Idle; CueAnimTime = 0f;
        }

        /// <summary>
        /// Restarts the match
        /// </summary>
        public void RestartMatch()
        {
            if (Setup == null) return;
            MatchSetup copy = Setup.Clone();
            NewMatch(copy, Profile, Settings);
        }

        // ------------------------------------------------------------------
        //  Aiming, spin, power, placement and shooting
        // ------------------------------------------------------------------

        /// <summary>
        /// Gets the value of the current player
        /// </summary>
        public PlayerState CurrentPlayer => Match?.CurrentPlayer;
        /// <summary>
        /// Gets the value of the is ai turn
        /// </summary>
        public bool IsAiTurn => Match != null && !Match.GameOver && Match.CurrentPlayer != null && Match.CurrentPlayer.IsAI && !TrainingActive && !ChallengeActive;
        /// <summary>
        /// Gets the value of the is ball in hand
        /// </summary>
        public bool IsBallInHand => Match != null && Match.IsBallInHand;
        /// <summary>
        /// Gets the value of the practice free mode
        /// </summary>
        public bool PracticeFreeMode => Match != null && Match.FreePractice && !TrainingActive && !ChallengeActive;

        /// <summary>
        /// Aims the at using the specified world x
        /// </summary>
        /// <param name="worldX">The world</param>
        /// <param name="worldY">The world</param>
        public void AimAt(float worldX, float worldY)
        {
            if (Physics == null || IsShotInProgress || Match == null || Match.GameOver) return;
            PoolBall cue = Physics.CueBall;
            if (cue == null || !cue.Active) return;
            float dx = worldX - cue.X, dy = worldY - cue.Y;
            if (Math.Abs(dx) + Math.Abs(dy) < 0.0001f) return;
            AimAngle = (float)Math.Atan2(dy, dx);
        }

        /// <summary>
        /// Rotates the aim using the specified delta radians
        /// </summary>
        /// <param name="deltaRadians">The delta radians</param>
        public void RotateAim(float deltaRadians)
        {
            AimAngle += deltaRadians;
            if (AimAngle > (float)Math.PI) AimAngle -= (float)(Math.PI * 2.0);
            if (AimAngle < -(float)Math.PI) AimAngle += (float)(Math.PI * 2.0);
        }

        /// <summary>
        /// Sets the power using the specified power 01
        /// </summary>
        /// <param name="power01">The power 01</param>
        public void SetPower(float power01) { CurrentPower = PoolMath.Clamp(power01, 0.05f, 1f); }
        /// <summary>
        /// Adjusts the power using the specified delta
        /// </summary>
        /// <param name="delta">The delta</param>
        public void AdjustPower(float delta) => SetPower(CurrentPower + delta);
        /// <summary>
        /// Sets the spin using the specified side
        /// </summary>
        /// <param name="side">The side</param>
        /// <param name="top">The top</param>
        /// <param name="masse">The masse</param>
        public void SetSpin(float side, float top, float masse = 0f) { SideSpin = PoolMath.Clamp(side, -1f, 1f); TopSpin = PoolMath.Clamp(top, -1f, 1f); Masse = PoolMath.Clamp(masse, -1f, 1f); }

        /// <summary>
        /// Places the cue ball using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        public bool PlaceCueBall(float x, float y)
        {
            if (Physics == null || Match == null || Match.GameOver || IsShotInProgress) return false;
            bool allowed = Match.IsBallInHand || PracticeFreeMode;
            if (!allowed) return false;
            bool behind = Match.IsBallInHand && Match.BallInHandBehindHeadString;
            if (!RackSystem.PlaceCueBall(Physics, x, y, behind))
            {
                LastMessage = "Cannot place the cue ball there.";
                return false;
            }
            Match.IsBallInHand = false; Match.BallInHandBehindHeadString = false;
            Emit(PoolEventType.BallPlace, "Cue ball placed.", x, y);
            LastMessage = "Cue ball placed.";
            return true;
        }

        /// <summary>
        /// Moves the ball in practice using the specified ball id
        /// </summary>
        /// <param name="ballId">The ball id</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        public bool MoveBallInPractice(int ballId, float x, float y)
        {
            if (Physics == null || Match == null || Match.GameOver || IsShotInProgress) return false;
            if (!PracticeFreeMode && !TrainingActive && !ChallengeActive) return false;
            if (ballId == 0) return PlaceCueBall(x, y);
            if (ballId < 1 || ballId > 15) return false;
            PoolTable t = Physics.Table;
            if (!RackSystem.IsPositionFree(Physics, x, y, t.BallRadius, ballId, true)) { LastMessage = "Position overlaps another ball or pocket."; return false; }
            Physics.ActivateBall(ballId, x, y);
            Emit(PoolEventType.BallPlace, "Ball " + ballId + " placed.", x, y);
            LastMessage = "Moved ball " + ballId + ".";
            return true;
        }

        /// <summary>
        /// Shoots the angle
        /// </summary>
        /// <param name="angle">The angle</param>
        /// <param name="power">The power</param>
        /// <param name="sideSpin">The side spin</param>
        /// <param name="topSpin">The top spin</param>
        /// <param name="masse">The masse</param>
        /// <param name="calledBallId">The called ball id</param>
        /// <param name="calledPocketIndex">The called pocket index</param>
        /// <returns>The bool</returns>
        public bool Shoot(float angle, float power, float sideSpin = 0f, float topSpin = 0f, float masse = 0f, int calledBallId = -1, int calledPocketIndex = -1)
        {
            if (Physics == null || Match == null || Match.GameOver || IsShotInProgress) return false;
            PoolBall cue = Physics.CueBall;
            if (cue == null) return false;
            if (Match.IsBallInHand)
            {
                if (!cue.Active || cue.Pocketed)
                {
                    (float x, float y) = RackSystem.FindCueBallSpot(Physics, Match.BallInHandBehindHeadString);
                    Physics.ActivateBall(0, x, y);
                }
                Match.IsBallInHand = false; Match.BallInHandBehindHeadString = false;
            }
            if (!cue.Active || cue.Pocketed) return false;
            if (!Physics.AllStopped()) return false;
            power = PoolMath.Clamp(power, 0.05f, 1f);
            AimAngle = angle; CurrentPower = power; SideSpin = PoolMath.Clamp(sideSpin, -1f, 1f); TopSpin = PoolMath.Clamp(topSpin, -1f, 1f); Masse = PoolMath.Clamp(masse, -1f, 1f);
            _shotWasBreak = Match.IsBreak;
            _shotShooterIndex = Match.CurrentPlayerIndex;
            _ballsAtStart = new HashSet<int>(Physics.Balls.Where(b => b.Active && b.Id != 0).Select(b => b.Id));
            _shotCueStartX = cue.X; _shotCueStartY = cue.Y;
            _lastSide = SideSpin; _lastTop = TopSpin; _lastMasse = Masse;
            Match.CalledBallId = calledBallId; Match.CalledPocketIndex = calledPocketIndex;
            _shotEvents.Clear();
            Physics.Events.Clear();
            if (!Physics.StrikeCue(angle, power, SideSpin, TopSpin, Masse)) return false;
            List<PoolEvent> initial = Physics.DrainEvents();
            _shotEvents.AddRange(initial);
            foreach (PoolEvent ev in initial) { GameEvents.Add(ev); if (ev.Type == PoolEventType.CueStrike) LastCueStrike = ev; }
            _shotActive = true;
            ShotsFired++;
            if (Match.CurrentPlayer != null) Match.CurrentPlayer.Shots++;
            LastShotPower = power;
            AiPreparing = false; _pendingAiShot = null; AiThinkTimer = 0f;
            CueAnimState = CueAnimState.FollowThrough; CueAnimTime = 0.42f;
            Accumulator = 0f;
            LastMessage = Match.CurrentPlayer != null ? Match.CurrentPlayer.Name + " shoots at " + Math.Round(power * 100) + "% power." : "Shot fired.";
            return true;
        }

        // ------------------------------------------------------------------
        //  Simulation update
        // ------------------------------------------------------------------

        /// <summary>
        /// Updates the delta seconds
        /// </summary>
        /// <param name="deltaSeconds">The delta seconds</param>
        public void Update(float deltaSeconds)
        {
            if (Physics == null || Match == null || deltaSeconds <= 0f) return;
            float dt = Math.Min(0.1f, deltaSeconds);
            if (!Match.GameOver) ElapsedSeconds += dt;
            UpdateCueAnimation(dt);

            bool hadPhysicsWork = _shotActive || !Physics.AllStopped();
            if (hadPhysicsWork)
            {
                Accumulator += dt;
                int steps = 0;
                while (Accumulator >= PoolConstants.FixedStep && steps < MaxStepsPerFrame)
                {
                    StepPhysics(PoolConstants.FixedStep);
                    Accumulator -= PoolConstants.FixedStep;
                    steps++;
                }
                if (steps >= MaxStepsPerFrame) Accumulator = 0f;
                LastStepCount = steps;
            }
            else { Accumulator = 0f; LastStepCount = 0; }

            bool resolvedThisFrame = false;
            if (_shotActive && Physics.AllStopped())
            {
                ResolveActiveShot();
                resolvedThisFrame = true;
            }

            if (!resolvedThisFrame && !Match.GameOver && !_shotActive && Physics.AllStopped() && IsAiTurn)
            {
                if (!AiPreparing) PrepareAiShot();
                if (AiPreparing)
                {
                    AiThinkTimer += dt;
                    CueAnimState = CueAnimState.PullBack;
                    if (AiThinkTimer >= AiThinkSeconds)
                    {
                        ExecutePreparedAiShot();
                    }
                }
            }
        }

        /// <summary>
        /// Updates the cue animation using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateCueAnimation(float dt)
        {
            if (CueAnimTime <= 0f) return;
            CueAnimTime = Math.Max(0f, CueAnimTime - dt);
            if (CueAnimTime <= 0f)
            {
                if (CueAnimState == CueAnimState.FollowThrough) { CueAnimState = CueAnimState.Recover; CueAnimTime = 0.22f; }
                else if (CueAnimState == CueAnimState.Recover) { CueAnimState = CueAnimState.Idle; }
            }
        }

        /// <summary>
        /// Steps the physics using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void StepPhysics(float dt)
        {
            Physics.Step(dt);
            List<PoolEvent> events = Physics.DrainEvents();
            if (events.Count == 0) return;
            for (int i = 0; i < events.Count; i++)
            {
                PoolEvent ev = events[i];
                if (_shotActive) _shotEvents.Add(ev);
                if (ev.Type == PoolEventType.CueStrike) LastCueStrike = ev;
                GameEvents.Add(ev);
            }
            while (GameEvents.Count > 400) GameEvents.RemoveAt(0);
        }

        /// <summary>
        /// Simulates the until settled using the specified max seconds
        /// </summary>
        /// <param name="maxSeconds">The max seconds</param>
        /// <returns>The bool</returns>
        public bool SimulateUntilSettled(float maxSeconds = 30f)
        {
            float t = 0f;
            while (t < maxSeconds)
            {
                if (!_shotActive && Physics.AllStopped()) break;
                Update(1f / 60f);
                t += 1f / 60f;
            }
            return !_shotActive && Physics.AllStopped();
        }

        /// <summary>
        /// Resolves the active shot
        /// </summary>
        private void ResolveActiveShot()
        {
            if (!_shotActive) return;
            _shotActive = false;
            ShotContext ctx = ShotContext.Build(_shotEvents, _shotWasBreak, _shotShooterIndex, _ballsAtStart, Match.CalledBallId, Match.CalledPocketIndex);
            ctx.CueStartX = _shotCueStartX; ctx.CueStartY = _shotCueStartY;
            ctx.AppliedPower = LastShotPower; ctx.AppliedSideSpin = _lastSide; ctx.AppliedTopSpin = _lastTop; ctx.AppliedMasse = _lastMasse;
            int shooter = _shotShooterIndex;
            PlayerState shooterState = Match.Players.Count > shooter ? Match.Players[shooter] : Match.CurrentPlayer;
            string shooterName = shooterState != null ? shooterState.Name : "Player";
            ShotOutcome outcome = Rules.ProcessShot(Match, ctx);
            if (shooterState != null && ctx.PocketedObjectBallIds.Count > 0) shooterState.BallsPocketed += ctx.PocketedObjectBallIds.Count;
            ApplyOutcomeToPhysics(ctx, outcome);

            // Run statistics for the human player (index 0).
            if (shooter == 0)
            {
                if (outcome.Foul || !outcome.ContinueTurn) _run = 0;
                else if (outcome.Scored) { _run += ctx.PocketedObjectBallIds.Count; if (_run > _bestRun) _bestRun = _run; }
            }

            History.Add(new ShotHistoryEntry
            {
                ShotNumber = Match.ShotNumber, PlayerIndex = shooter, PlayerName = shooterName, PlayerAction = shooterState != null && shooterState.IsAI ? "AI" : "Player",
                Power = LastShotPower, SideSpin = _lastSide, TopSpin = _lastTop, Masse = _lastMasse, PocketedBalls = new List<int>(ctx.PocketedObjectBallIds),
                Foul = outcome.Foul, FoulReason = outcome.FoulReason, CueScratch = ctx.CueBallPocketed, ContinueTurn = outcome.ContinueTurn,
                ScoreChange = outcome.PointsScored, Message = outcome.Message, WasBreak = _shotWasBreak
            });
            while (History.Count > 30) History.RemoveAt(0);

            LastContext = ctx; LastOutcome = outcome;
            LastMessage = outcome.Message;

            // Training / challenge evaluation runs on the real post-shot table, using the same physics and shot context.
            if (TrainingActive && Training != null)
            {
                TrainingEvaluation tev = Training.EvaluateShot(Physics, ctx, outcome);
                LastTrainingEvaluation = tev;
                LastMessage = tev.Feedback;
                if (Training.NeedsReset) Training.BeginNextAttempt(Physics);
            }
            else if (ChallengeActive && Challenges != null)
            {
                TrainingEvaluation cev = Challenges.EvaluateShot(Physics, ctx, outcome);
                LastChallengeEvaluation = cev;
                LastMessage = cev.Feedback;
                if (Challenges.NeedsReset) Challenges.BeginNextAttempt(Physics);
                if (Challenges.Completed && Profile != null && !_challengeRewarded)
                {
                    _challengeRewarded = true;
                    if (!Profile.CompletedChallenges.Contains(Challenges.Current.Id)) Profile.CompletedChallenges.Add(Challenges.Current.Id);
                    Profile.ChallengesCompleted++; Profile.Stats.ChallengesCompleted++;
                    Profile.Coins += Challenges.CoinsEarned; Profile.Rating += Challenges.RatingEarned;
                    ProfileManager.CheckAchievements(Profile);
                    Emit(PoolEventType.Challenge, "Challenge complete! +" + Challenges.CoinsEarned + " coins.", Match.Players.Count > 0 ? 0 : 0);
                }
                else if (Challenges.Failed && !_challengeRewarded) Emit(PoolEventType.Lose, "Challenge failed: " + (Challenges.Current != null ? Challenges.Current.Name : string.Empty));
            }

            // Emit readable game events for audio/toasts.
            if (outcome.Foul) Emit(PoolEventType.Foul, outcome.Message);
            if (outcome.GameOver)
            {
                if (Match.WinnerIndex == 0) Emit(PoolEventType.Win, outcome.Message);
                else Emit(PoolEventType.Lose, outcome.Message);
            }
            else if (!outcome.ContinueTurn && !outcome.Foul && !Match.FreePractice) Emit(PoolEventType.TurnChange, outcome.Message);

            Match.CalledBallId = -1; Match.CalledPocketIndex = -1;
            _pendingAiShot = null; AiPreparing = false; AiThinkTimer = 0f;
        }

        /// <summary>
        /// Applies the outcome to physics using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        /// <param name="outcome">The outcome</param>
        private void ApplyOutcomeToPhysics(ShotContext ctx, ShotOutcome outcome)
        {
            for (int i = 0; i < outcome.RespotBallIds.Count; i++)
            {
                int id = outcome.RespotBallIds[i];
                if (id >= 1 && id <= 15) RackSystem.RespotBall(Physics, id);
            }
            if (outcome.ReRack)
            {
                RackSystem.RackMode(Physics, Setup.Rules, Setup.Seed + Match.RackNumber * 131 + 7);
                Physics.Events.Clear();
            }
            else if (outcome.ReRack14)
            {
                RackSystem.ReRack14(Physics, Setup.Seed + Match.ShotNumber * 17 + 3);
                Physics.Events.Clear();
            }
            else if (outcome.ReRackFull)
            {
                RackSystem.RackMode(Physics, Setup.Rules, Setup.Seed + Match.ShotNumber * 19 + 3);
                Physics.Events.Clear();
            }
            PoolBall cue = Physics.CueBall;
            if (outcome.BallInHand)
            {
                if (cue == null || !cue.Active || cue.Pocketed)
                {
                    bool behind = _shotWasBreak;
                    (float x, float y) = RackSystem.FindCueBallSpot(Physics, behind);
                    Physics.ActivateBall(0, x, y);
                    Match.BallInHandBehindHeadString = behind;
                }
                else Match.BallInHandBehindHeadString = _shotWasBreak;
            }
            else if (cue != null && !cue.Active && !cue.Pocketed && !Match.GameOver)
            {
                (float x, float y) = RackSystem.FindCueBallSpot(Physics, false);
                Physics.ActivateBall(0, x, y);
            }
            else Match.BallInHandBehindHeadString = false;
        }

        // ------------------------------------------------------------------
        //  AI turn
        // ------------------------------------------------------------------

        /// <summary>
        /// Prepares the ai shot
        /// </summary>
        public void PrepareAiShot()
        {
            if (Physics == null || Match == null || Match.GameOver || IsShotInProgress) return;
            PlayerState p = Match.CurrentPlayer;
            if (p == null || !p.IsAI) return;
            if (Match.IsBallInHand)
            {
                bool behind = Match.BallInHandBehindHeadString;
                (float x, float y) = RackSystem.FindCueBallSpot(Physics, behind);
                RackSystem.PlaceCueBall(Physics, x, y, behind);
                Match.IsBallInHand = false; Match.BallInHandBehindHeadString = false;
            }
            if (!Physics.CueBall.Active || Physics.CueBall.Pocketed)
            {
                (float x, float y) = RackSystem.FindCueBallSpot(Physics, false);
                Physics.ActivateBall(0, x, y);
            }
            AIShot s = PoolAI.ChooseShot(Physics, Match, Rules, Setup.Difficulty);
            if (s == null) return;
            _pendingAiShot = s;
            AimAngle = s.AimAngle; CurrentPower = s.Power; SideSpin = s.SideSpin; TopSpin = s.TopSpin; Masse = s.Masse;
            AiPreparing = true; AiThinkTimer = 0f; AiThinkSeconds = 0.45f + (int)Setup.Difficulty * 0.12f;
            CueAnimState = CueAnimState.PullBack; CueAnimTime = 0f;
            LastAiDescription = "Opponent is studying the table...";
        }

        /// <summary>
        /// Executes the prepared ai shot
        /// </summary>
        /// <returns>The shot</returns>
        public AIShot ExecutePreparedAiShot()
        {
            if (!AiPreparing || _pendingAiShot == null) return null;
            AIShot shot = _pendingAiShot;
            AiPreparing = false; AiThinkTimer = 0f;
            LastAiDescription = shot.Description;
            bool ok = Shoot(shot.AimAngle, shot.Power, shot.SideSpin, shot.TopSpin, shot.Masse, shot.CalledBallId, shot.CalledPocketIndex);
            _pendingAiShot = null;
            if (!ok) return null;
            return shot;
        }

        /// <summary>
        /// Plays the ai shot
        /// </summary>
        /// <returns>The ai shot</returns>
        public AIShot PlayAiShot()
        {
            if (Physics == null || Match == null || Match.GameOver || IsShotInProgress) return null;
            if (Match.CurrentPlayer == null || !Match.CurrentPlayer.IsAI) return null;
            if (!AiPreparing) PrepareAiShot();
            return ExecutePreparedAiShot();
        }

        // ------------------------------------------------------------------
        //  Prediction helpers and events
        // ------------------------------------------------------------------

        /// <summary>
        /// Gets the legal target ball ids
        /// </summary>
        /// <returns>A list of int</returns>
        public List<int> GetLegalTargetBallIds()
        {
            if (Physics == null || Match == null) return new List<int>();
            return Rules.GetLegalTargetBallIds(Match, Physics.Balls.Where(b => b.Active && b.Id != 0).Select(b => b.Id).ToList());
        }

        /// <summary>
        /// Gets the objective text
        /// </summary>
        /// <returns>The string</returns>
        public string GetObjectiveText()
        {
            if (Physics == null || Match == null) return string.Empty;
            return Rules.ObjectiveText(Match, Physics.Balls.Where(b => b.Active && b.Id != 0).Select(b => b.Id).ToList());
        }

        /// <summary>
        /// Predicts the first collision
        /// </summary>
        /// <returns>The first collision prediction</returns>
        public FirstCollisionPrediction PredictFirstCollision()
        {
            return Physics == null ? new FirstCollisionPrediction() : TrajectoryPredictor.PredictFirstCollision(Physics, AimAngle, 0);
        }

        /// <summary>
        /// Predicts the trajectory
        /// </summary>
        /// <returns>The trajectory prediction</returns>
        public TrajectoryPrediction PredictTrajectory()
        {
            if (Physics == null || Match == null || Match.GameOver) return new TrajectoryPrediction();
            return TrajectoryPredictor.PredictFull(Physics, AimAngle, CurrentPower, SideSpin, TopSpin, Masse, 0, 6f);
        }

        /// <summary>
        /// Emits the type
        /// </summary>
        /// <param name="type">The type</param>
        /// <param name="text">The text</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="value">The value</param>
        public void Emit(PoolEventType type, string text, float x = 0f, float y = 0f, double value = 0)
        {
            GameEvents.Add(new PoolEvent { Type = type, Text = text ?? string.Empty, X = x, Y = y, Value = value });
            while (GameEvents.Count > 400) GameEvents.RemoveAt(0);
        }

        /// <summary>
        /// Drains the events
        /// </summary>
        /// <returns>The copy</returns>
        public List<PoolEvent> DrainEvents()
        {
            List<PoolEvent> copy = new List<PoolEvent>(GameEvents);
            GameEvents.Clear();
            return copy;
        }

        // ------------------------------------------------------------------
        //  Persistence snapshot and match summary
        // ------------------------------------------------------------------

        /// <summary>
        /// Creates the snapshot
        /// </summary>
        /// <returns>The </returns>
        public PoolMatchSnapshot CreateSnapshot()
        {
            if (Physics == null || Match == null) return null;
            PoolMatchSnapshot s = new PoolMatchSnapshot
            {
                Version = PoolConstants.Version, SavedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                Setup = Setup.Clone(), Match = Match.Clone(), ElapsedSeconds = ElapsedSeconds, CueAnimTime = CueAnimTime
            };
            foreach (PoolBall b in Physics.Balls)
            {
                s.Balls.Add(new PoolBallSnapshot
                {
                    Id = b.Id, Kind = b.Kind, Active = b.Active, Pocketed = b.Pocketed, X = b.X, Y = b.Y, VX = b.VX, VY = b.VY,
                    Radius = b.Radius, Mass = b.Mass, Restitution = b.Restitution, Friction = b.Friction, State = b.State,
                    SideSpin = b.SideSpin, TopSpin = b.TopSpin, SpinTime = b.SpinTime, Masse = b.Masse, Rotation = b.Rotation,
                    AngularVelocity = b.AngularVelocity, CaptureProgress = b.CaptureProgress, PocketX = b.PocketX, PocketY = b.PocketY,
                    PocketFromX = b.PocketFromX, PocketFromY = b.PocketFromY, PocketIndex = b.PocketIndex
                });
            }
            if (TrainingActive && Training != null)
            {
                s.TrainingExerciseId = Training.Current != null ? Training.Current.Id : string.Empty;
                s.TrainingAttemptsUsed = Training.AttemptsUsed; s.TrainingShotsUsed = Training.ShotsUsed; s.TrainingScore = Training.Score;
                s.TrainingCompleted = Training.Completed; s.TrainingFailed = Training.Failed;
            }
            if (ChallengeActive && Challenges != null)
            {
                s.ChallengeId = Challenges.Current != null ? Challenges.Current.Id : string.Empty;
                s.ChallengeAttemptsUsed = Challenges.AttemptsUsed; s.ChallengeShotsUsed = Challenges.ShotsUsed; s.ChallengeScore = Challenges.Score;
                s.ChallengeCompleted = Challenges.Completed; s.ChallengeFailed = Challenges.Failed;
            }
            return s;
        }

        /// <summary>
        /// Loads the snapshot using the specified snapshot
        /// </summary>
        /// <param name="snapshot">The snapshot</param>
        /// <param name="profile">The profile</param>
        /// <param name="settings">The settings</param>
        /// <returns>The bool</returns>
        public bool LoadSnapshot(PoolMatchSnapshot snapshot, PoolProfile profile = null, PoolSettings settings = null)
        {
            if (snapshot == null || snapshot.Setup == null || snapshot.Match == null) return false;
            Setup = snapshot.Setup.Clone();
            if (Setup.RuleConfig == null) Setup.RuleConfig = RulesConfig.ForMode(Setup.Rules);
            if (profile != null) Profile = profile;
            if (settings != null) { Settings = settings; Settings.Sanitize(); }
            Match = snapshot.Match.Clone();
            Match.Config = Setup.RuleConfig.Clone();
            if (Match.Players == null) Match.Players = new List<PlayerState>();
            foreach (PlayerState p in Match.Players) { if (p == null) continue; }
            Rules = RulesFactory.Create(Setup.Rules);
            Rules.Config = Setup.RuleConfig.Clone();
            Physics = new PoolPhysics();
            foreach (PoolBallSnapshot bs in snapshot.Balls)
            {
                if (bs.Id < 0 || bs.Id > 15) continue;
                PoolBall b = Physics.GetBall(bs.Id);
                b.Kind = bs.Kind; b.Active = bs.Active; b.Pocketed = bs.Pocketed; b.X = bs.X; b.Y = bs.Y; b.VX = bs.VX; b.VY = bs.VY;
                b.Radius = bs.Radius; b.Mass = bs.Mass; b.Restitution = bs.Restitution; b.Friction = bs.Friction; b.State = bs.State;
                b.SideSpin = bs.SideSpin; b.TopSpin = bs.TopSpin; b.SpinTime = bs.SpinTime; b.Masse = bs.Masse; b.Rotation = bs.Rotation;
                b.AngularVelocity = bs.AngularVelocity; b.CaptureProgress = bs.CaptureProgress; b.PocketX = bs.PocketX; b.PocketY = bs.PocketY;
                b.PocketFromX = bs.PocketFromX; b.PocketFromY = bs.PocketFromY; b.PocketIndex = bs.PocketIndex;
            }
            Physics.Events.Clear();
            TrainingActive = Setup.Mode == PoolGameMode.Practice && !string.IsNullOrEmpty(snapshot.TrainingExerciseId);
            ChallengeActive = Setup.Mode == PoolGameMode.Challenge && !string.IsNullOrEmpty(snapshot.ChallengeId);
            if (TrainingActive)
            {
                Training = new TrainingManager();
                ExerciseDef def = TrainingCatalog.GetExercise(snapshot.TrainingExerciseId);
                Training.Select(Math.Max(0, Array.IndexOf(TrainingCatalog.Exercises, def)));
                Training.AttemptsUsed = snapshot.TrainingAttemptsUsed; Training.ShotsUsed = snapshot.TrainingShotsUsed; Training.Score = snapshot.TrainingScore;
                Training.Completed = snapshot.TrainingCompleted; Training.Failed = snapshot.TrainingFailed; Training.NeedsReset = false;
            }
            else Training = new TrainingManager();
            if (ChallengeActive)
            {
                Challenges = new ChallengeManager();
                ChallengeDef def = TrainingCatalog.GetChallenge(snapshot.ChallengeId);
                Challenges.Select(Math.Max(0, Array.IndexOf(TrainingCatalog.Challenges, def)));
                Challenges.AttemptsUsed = snapshot.ChallengeAttemptsUsed; Challenges.ShotsUsed = snapshot.ChallengeShotsUsed; Challenges.Score = snapshot.ChallengeScore;
                Challenges.Completed = snapshot.ChallengeCompleted; Challenges.Failed = snapshot.ChallengeFailed; Challenges.NeedsReset = false;
            }
            else Challenges = new ChallengeManager();
            ElapsedSeconds = snapshot.ElapsedSeconds; CueAnimTime = snapshot.CueAnimTime; CueAnimState = CueAnimState.Idle;
            ShotsFired = Match.ShotNumber; History.Clear(); GameEvents.Clear(); LastContext = null; LastOutcome = null; LastTrainingEvaluation = null; LastChallengeEvaluation = null;
            LastCueStrike = null; AimAngle = 0f; CurrentPower = 0.55f; SideSpin = TopSpin = Masse = 0f; _run = 0; _bestRun = 0; _challengeRewarded = false;
            ClearActiveShotState();
            LastMessage = "Match loaded.";
            return true;
        }

        /// <summary>
        /// Builds the summary using the specified player won
        /// </summary>
        /// <param name="playerWon">The player won</param>
        /// <param name="coinsEarned">The coins earned</param>
        /// <param name="ratingDelta">The rating delta</param>
        /// <param name="opponentName">The opponent name</param>
        /// <returns>The match summary</returns>
        public MatchSummary BuildSummary(bool playerWon, int coinsEarned = 0, int ratingDelta = 0, string opponentName = null)
        {
            PlayerState p0 = Match != null && Match.Players.Count > 0 ? Match.Players[0] : null;
            PlayerState opp = Match != null && Match.Players.Count > 1 ? Match.Players[1] : null;
            double powerSum = 0; int humanShots = 0;
            foreach (ShotHistoryEntry h in History) if (h.PlayerIndex == 0) { powerSum += h.Power * 100.0; humanShots++; }
            return new MatchSummary
            {
                Won = playerWon, Mode = Setup.Mode, Rules = Setup.Rules, Opponent = opponentName ?? (opp != null ? opp.Name : "Practice"),
                PlayerScore = p0 != null ? p0.Score : 0, OpponentScore = opp != null ? opp.Score : 0,
                BallsPocketed = p0 != null ? p0.BallsPocketed : 0, Fouls = p0 != null ? p0.Fouls : 0,
                Shots = p0 != null ? Math.Max(p0.Shots, humanShots) : humanShots, PowerSum = powerSum, Seconds = ElapsedSeconds, BestRun = _bestRun,
                CoinsEarned = coinsEarned, RatingDelta = ratingDelta, Date = DateTime.Now.ToString("yyyy-MM-dd HH:mm")
            };
        }
    }
}
