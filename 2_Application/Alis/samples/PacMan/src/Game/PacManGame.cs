// --------------------------------------------------------------------------
//  File:PacManGame.cs
//  Alis: PAC-MAN THE MAZE MASTER - fixed-step simulation, modes, ghosts, scoring, lives and levels
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.PacMan
{
    /// <summary>Complete arcade simulation independent from rendering, input devices, audio and persistence.</summary>
    public sealed class PacManGame
    {
        public const double FixedStep = 1.0 / 120.0;
        public const double DeathDuration = 1.9;
        public const double LevelTransitionDuration = 2.1;
        public const double TimeAttackLevelBonus = 15.0;
        public const int TimeAttackLevelBonusScore = 1000;

        private readonly List<GameEvent> _events = new List<GameEvent>();
        private double _accumulator;
        private double _frightenedTimer;
        private double _frightenedDuration;
        private double _phaseTimer;
        private double _fruitTimer;
        private int _phaseIndex;
        private bool _currentScatter = true;
        private int _ghostChain;
        private int _ghostsEaten;
        private int _fruitsCollected;
        private int _pelletsCollected;
        private int _maxGhostChain;
        private int _fruitThresholdsTriggered;
        private bool _extraLifeAwarded;
        private bool _fruitActive;
        private FruitType _activeFruit;
        private bool _challengeFailedOnDeath;

        public PacManGameOptions Options { get; private set; }
        public MazeGrid Maze { get; private set; }
        public PacManActor PacMan { get; private set; } = new PacManActor();
        public Ghost[] Ghosts { get; private set; } = new Ghost[4];
        public LevelConfig LevelConfig { get; private set; }
        public GameState State { get; private set; } = GameState.Ready;
        public double StateTimer { get; private set; }
        public bool Paused { get; set; }
        public bool StatsRecorded { get; set; }
        public bool ChallengeFailed { get; private set; }
        public bool EndedByAbandon { get; private set; }
        public bool TimeExpired { get; private set; }

        public int Score { get; private set; }
        public int Lives { get; private set; }
        public int Level { get; private set; }
        public int LevelsCleared { get; private set; }
        public double ElapsedTime { get; private set; }
        public double TimeRemaining { get; private set; }
        public bool HasTimeLimit { get; private set; }
        public int GhostsEatenTotal => _ghostsEaten;
        public int FruitsCollectedTotal => _fruitsCollected;
        public int PelletsCollectedTotal => _pelletsCollected;
        public int MaxGhostChain => _maxGhostChain;
        public int GhostChain => _ghostChain;
        public int LevelStartScore { get; private set; }
        public int LastLevelScore { get; private set; }
        public bool FruitActive => _fruitActive;
        public FruitType ActiveFruit => _activeFruit;
        public int ActiveFruitValue => FruitCatalog.Value(_activeFruit);
        public double FruitTimeRemaining => _fruitTimer;
        public TilePoint FruitTile => Maze.FruitSpawn;
        public double FrightenedTimer => _frightenedTimer;
        public double FrightenedDuration => _frightenedDuration;
        public bool FrightenedActive => _frightenedTimer > 0.0 && State == GameState.Playing;
        public bool CurrentPhaseIsScatter => _currentScatter;
        public int PhaseIndex => _phaseIndex;
        public double PhaseTimer => _phaseTimer;
        public GhostState GlobalGhostMode => _currentScatter ? GhostState.Scatter : GhostState.Chase;
        public bool GameEnded => State == GameState.GameOver || State == GameState.ChallengeWon;
        public bool IsWaitingForReady => State == GameState.Ready;
        public bool IsDying => State == GameState.Dying;
        public bool IsLevelTransition => State == GameState.LevelTransition;
        public GhostChallengeDefinition Challenge => Options != null ? Options.Challenge : null;
        public int ActiveGhostMask { get; private set; }

        private PacManGame(PacManGameOptions options)
        {
            Options = options ?? new PacManGameOptions();
            if (Options.Mode == GameMode.GhostChallenge && Options.Challenge == null)
                Options.Challenge = GhostChallengeCatalog.Get("first_feast");
            if (Options.Mode == GameMode.TimeAttack) Options.TimeAttackSeconds = Math.Max(1, Options.TimeAttackSeconds);
            ActiveGhostMask = Options.EnableGhosts ? (Options.Mode == GameMode.GhostChallenge && Options.Challenge != null ? Options.Challenge.ActiveGhostMask : Options.ActiveGhostMask) : 0;
            if (!Options.EnableGhosts) ActiveGhostMask = 0;
            string[] names = { "Blinky", "Pinky", "Inky", "Clyde" };
            for (int i = 0; i < 4; i++) Ghosts[i] = new Ghost((GhostId)i, names[i]);
            PacMan = new PacManActor();
            LevelConfig = LevelConfig.ForLevel(Math.Max(1, Options.StartingLevel), Options.Difficulty, Options);
            StartRun();
        }

        public static PacManGame Create(PacManGameOptions options = null) => new PacManGame(options);

        private int InitialLives()
        {
            if (Options.Mode == GameMode.GhostChallenge && Options.Challenge != null) return Math.Max(1, Options.Challenge.Lives);
            return Math.Max(1, Options.StartingLives);
        }

        /// <summary>Starts a brand new run, clearing score, timers, ghosts, fruit and event queues.</summary>
        public void StartRun()
        {
            _events.Clear();
            Score = 0;
            Lives = InitialLives();
            Level = Math.Max(1, Options.StartingLevel);
            LevelsCleared = 0;
            ElapsedTime = 0.0;
            TimeRemaining = 0.0;
            HasTimeLimit = false;
            if (Options.Mode == GameMode.TimeAttack) { HasTimeLimit = true; TimeRemaining = Options.TimeAttackSeconds; }
            else if (Options.Mode == GameMode.GhostChallenge && Options.Challenge != null && Options.Challenge.TimeLimitSeconds > 0.0)
            { HasTimeLimit = true; TimeRemaining = Options.Challenge.TimeLimitSeconds; }
            _ghostsEaten = 0;
            _fruitsCollected = 0;
            _pelletsCollected = 0;
            _maxGhostChain = 0;
            _ghostChain = 0;
            _extraLifeAwarded = false;
            _challengeFailedOnDeath = false;
            ChallengeFailed = false;
            EndedByAbandon = false;
            TimeExpired = false;
            Paused = false;
            StatsRecorded = false;
            _accumulator = 0.0;
            LastLevelScore = 0;
            LevelStartScore = 0;
            PrepareLevel();
        }

        /// <summary>Restarts the current mode with fresh state; never keeps stale timers, ghosts, fruit or score.</summary>
        public void Restart()
        {
            StartRun();
        }

        public void Abandon()
        {
            if (GameEnded) return;
            EndedByAbandon = true;
            TimeExpired = false;
            if (Options.Mode == GameMode.GhostChallenge) ChallengeFailed = true;
            State = GameState.GameOver;
            Emit(new GameEvent { Type = GameEventType.GameOver });
        }

        private void PrepareLevel()
        {
            LevelConfig = LevelConfig.ForLevel(Level, Options.Difficulty, Options);
            Maze = new MazeGrid(Options.Variant);
            ResetActorsForLevel();
            _fruitActive = false;
            _fruitTimer = 0.0;
            _fruitThresholdsTriggered = 0;
            _frightenedTimer = 0.0;
            _frightenedDuration = LevelConfig.FrightenedSeconds;
            _ghostChain = 0;
            ResetPhaseSchedule();
            LevelStartScore = Score;
            State = GameState.Ready;
            StateTimer = Math.Max(0.0, Options.ReadyDelay);
            UpdateOccupancy();
            Emit(new GameEvent { Type = GameEventType.LevelStart, Points = Level });
            if (StateTimer <= 0.0) BeginPlaying();
        }

        private void ResetActorsForLevel()
        {
            PacMan.Reset(Maze.PacStart);
            for (int i = 0; i < 4; i++)
            {
                double delay = i < LevelConfig.ReleaseDelays.Length ? LevelConfig.ReleaseDelays[i] : 0.0;
                bool active = (ActiveGhostMask & (1 << i)) != 0;
                Ghosts[i].ResetForLevel(Maze, delay, active);
            }
        }

        private void BeginPlaying()
        {
            State = GameState.Playing;
            StateTimer = 0.0;
        }

        private void ResetPhaseSchedule()
        {
            _phaseIndex = 0;
            _currentScatter = true;
            _phaseTimer = _levelConfigPhase(0);
        }

        private double _levelConfigPhase(int index)
        {
            if (LevelConfig == null || LevelConfig.Phases == null || LevelConfig.Phases.Length == 0) return double.PositiveInfinity;
            return index < LevelConfig.Phases.Length ? LevelConfig.Phases[index] : double.PositiveInfinity;
        }

        /// <summary>Advances the simulation using a fixed 120 Hz accumulator; delta time is clamped to avoid spiral-of-death.</summary>
        public void Update(double deltaSeconds)
        {
            if (Paused || deltaSeconds <= 0.0) return;
            _accumulator += Math.Min(deltaSeconds, 0.25);
            int guard = 0;
            while (_accumulator >= FixedStep && guard++ < 256)
            {
                TickFixed(FixedStep);
                _accumulator -= FixedStep;
            }
        }

        /// <summary>One deterministic simulation step. Exposed for tests and frame-rate independence checks.</summary>
        public void TickFixed(double dt)
        {
            if (dt <= 0.0) return;
            if (State == GameState.Ready)
            {
                StateTimer -= dt;
                if (StateTimer <= 0.0) BeginPlaying();
                return;
            }
            if (State == GameState.Dying)
            {
                StateTimer -= dt;
                if (StateTimer <= 0.0)
                {
                    if (Lives <= 0 || _challengeFailedOnDeath)
                    {
                        if (Options.Mode == GameMode.GhostChallenge) ChallengeFailed = true;
                        State = GameState.GameOver;
                        Emit(new GameEvent { Type = GameEventType.GameOver });
                    }
                    else RespawnAfterDeath();
                }
                return;
            }
            if (State == GameState.LevelTransition)
            {
                StateTimer -= dt;
                if (StateTimer <= 0.0) AdvanceLevel();
                return;
            }
            if (State != GameState.Playing) return;

            ElapsedTime += dt;
            if (HasTimeLimit)
            {
                TimeRemaining -= dt;
                if (TimeRemaining <= 0.0)
                {
                    TimeRemaining = 0.0;
                    TimeExpired = true;
                    if (Options.Mode == GameMode.GhostChallenge) ChallengeFailed = true;
                    State = GameState.GameOver;
                    Emit(new GameEvent { Type = GameEventType.GameOver });
                    return;
                }
            }

            if (_frightenedTimer > 0.0)
            {
                _frightenedTimer -= dt;
                if (_frightenedTimer <= 0.0)
                {
                    _frightenedTimer = 0.0;
                    EndFrightened();
                }
            }
            if (_frightenedTimer <= 0.0)
            {
                _phaseTimer -= dt;
                if (_phaseTimer <= 0.0) AdvancePhase();
            }

            float pacSpeed = ComputePacSpeed();
            PacMan.Update(Maze, dt, pacSpeed, OnPacCenter);

            GhostState globalMode = CurrentPhaseIsScatter ? GhostState.Scatter : GhostState.Chase;
            bool frightenedActive = _frightenedTimer > 0.0;
            for (int i = 0; i < 4; i++)
            {
                Ghost g = Ghosts[i];
                if (!g.Active) continue;
                float speed = ComputeGhostSpeed(g);
                g.Update(Maze, dt, speed, PacMan, Ghosts, globalMode, frightenedActive, LevelConfig.ClydeDistance);
            }

            if (_fruitActive)
            {
                _fruitTimer -= dt;
                if (_fruitTimer <= 0.0)
                {
                    _fruitActive = false;
                    _fruitTimer = 0.0;
                    Emit(new GameEvent { Type = GameEventType.FruitExpired, Fruit = _activeFruit });
                }
            }

            CheckActorCollisions();
            if (State != GameState.Playing) return;
            CheckFruitCollection();
            if (State != GameState.Playing) return;
            CheckChallengeProgress();
            if (State != GameState.Playing) return;
            if (Maze.PelletsRemaining <= 0) CompleteLevel();
            UpdateOccupancy();
        }

        private float ComputePacSpeed()
        {
            float speed = LevelConfig.PacSpeed;
            if (Maze.IsTunnel(PacMan.TileX, PacMan.TileY)) speed *= LevelConfig.TunnelPacMultiplier;
            return speed;
        }

        private float ComputeGhostSpeed(Ghost ghost)
        {
            if (ghost.State == GhostState.Eaten) return LevelConfig.EatenSpeed;
            if (ghost.State == GhostState.Exiting || ghost.State == GhostState.Home || ghost.State == GhostState.Respawning)
                return LevelConfig.GhostSpeed;
            bool tunnel = Maze.IsTunnel(ghost.TileX, ghost.TileY);
            if (ghost.State == GhostState.Frightened)
            {
                float fs = LevelConfig.FrightenedSpeed;
                if (tunnel) fs *= LevelConfig.TunnelGhostMultiplier;
                return fs;
            }
            float speed = LevelConfig.GhostSpeed;
            if (ghost.Id == GhostId.Blinky && ghost.State == GhostState.Chase || ghost.Id == GhostId.Blinky && ghost.State == GhostState.Scatter)
            {
                int dots = Maze.PelletsRemaining;
                if (dots <= LevelConfig.Elroy2Dots) speed += LevelConfig.Elroy2Bonus;
                else if (dots <= LevelConfig.Elroy1Dots) speed += LevelConfig.Elroy1Bonus;
            }
            if (tunnel) speed *= LevelConfig.TunnelGhostMultiplier;
            return speed;
        }

        private void OnPacCenter(int tileIndex)
        {
            if (State != GameState.Playing) return;
            int tx = tileIndex % MazeGrid.Width, ty = tileIndex / MazeGrid.Width;
            if (Maze.TryCollectPellet(tx, ty, out CellType collected))
            {
                _pelletsCollected++;
                if (collected == CellType.PowerPellet)
                {
                    Score += 50;
                    Emit(new GameEvent { Type = GameEventType.PowerPelletEaten, Points = 50, TileX = tx, TileY = ty });
                    ActivateFrightened();
                }
                else
                {
                    Score += 10;
                    Emit(new GameEvent { Type = GameEventType.PelletEaten, Points = 10, TileX = tx, TileY = ty });
                }
                TryAwardExtraLife();
                TrySpawnFruits();
            }
        }

        private void TryAwardExtraLife()
        {
            if (_extraLifeAwarded || Score < LevelConfig.ExtraLifeAt) return;
            _extraLifeAwarded = true;
            Lives++;
            Emit(new GameEvent { Type = GameEventType.ExtraLife, Points = LevelConfig.ExtraLifeAt });
        }

        private void TrySpawnFruits()
        {
            if (LevelConfig.FruitThresholds == null) return;
            int dots = Maze.DotsEaten;
            for (int i = 0; i < LevelConfig.FruitThresholds.Length && i < 2; i++)
            {
                if ((_fruitThresholdsTriggered & (1 << i)) != 0) continue;
                if (dots < LevelConfig.FruitThresholds[i]) continue;
                _fruitThresholdsTriggered |= 1 << i;
                _fruitActive = true;
                _activeFruit = LevelConfig.Fruit;
                _fruitTimer = LevelConfig.FruitDuration;
                Emit(new GameEvent { Type = GameEventType.FruitSpawned, Points = FruitCatalog.Value(_activeFruit), TileX = Maze.FruitSpawn.X, TileY = Maze.FruitSpawn.Y, Fruit = _activeFruit });
            }
        }

        private void ActivateFrightened()
        {
            _frightenedDuration = LevelConfig.FrightenedSeconds;
            _frightenedTimer = _frightenedDuration;
            _ghostChain = 0;
            for (int i = 0; i < 4; i++)
            {
                Ghost g = Ghosts[i];
                if (!g.Active) continue;
                if (g.State == GhostState.Scatter || g.State == GhostState.Chase)
                {
                    g.State = GhostState.Frightened;
                    g.Reverse(Maze);
                }
                else if (g.State == GhostState.Frightened) g.Reverse(Maze);
            }
        }

        private void EndFrightened()
        {
            _ghostChain = 0;
            GhostState globalMode = CurrentPhaseIsScatter ? GhostState.Scatter : GhostState.Chase;
            for (int i = 0; i < 4; i++)
            {
                Ghost g = Ghosts[i];
                if (!g.Active) continue;
                if (g.State == GhostState.Frightened)
                {
                    g.State = globalMode;
                    g.Reverse(Maze);
                }
            }
            Emit(new GameEvent { Type = GameEventType.FrightenedEnd });
        }

        private void AdvancePhase()
        {
            if (LevelConfig.Phases == null || _phaseIndex >= LevelConfig.Phases.Length - 1)
            {
                _phaseTimer = double.PositiveInfinity;
                return;
            }
            _phaseIndex++;
            _currentScatter = (_phaseIndex % 2) == 0;
            _phaseTimer = _levelConfigPhase(_phaseIndex);
            GhostState globalMode = _currentScatter ? GhostState.Scatter : GhostState.Chase;
            for (int i = 0; i < 4; i++)
            {
                Ghost g = Ghosts[i];
                if (!g.Active) continue;
                if (g.State == GhostState.Scatter || g.State == GhostState.Chase)
                {
                    g.State = globalMode;
                    g.Reverse(Maze);
                }
            }
            Emit(new GameEvent { Type = GameEventType.ModeChanged });
        }

        private void CheckActorCollisions()
        {
            bool deadly = false;
            for (int i = 0; i < 4; i++)
            {
                Ghost g = Ghosts[i];
                if (!g.Active) continue;
                if (!CollisionSystem.Overlaps(PacMan, g, MazeGrid.Width)) continue;
                if (g.State == GhostState.Frightened)
                {
                    EatGhost(g, i);
                    if (State != GameState.Playing) return;
                }
                else if (g.IsHarmful)
                {
                    deadly = true;
                    break;
                }
            }
            if (deadly) Die();
        }

        private void EatGhost(Ghost ghost, int index)
        {
            int points = FruitCatalog.GhostEatScore(_ghostChain);
            Score += points;
            _ghostChain++;
            _ghostsEaten++;
            if (_ghostChain > _maxGhostChain) _maxGhostChain = _ghostChain;
            ghost.State = GhostState.Eaten;
            ghost.IgnoreFrightened = true;
            Emit(new GameEvent { Type = GameEventType.GhostEaten, Points = points, TileX = ghost.X, TileY = ghost.Y, GhostIndex = index });
            TryAwardExtraLife();
            CheckChallengeProgress();
        }

        private void CheckFruitCollection()
        {
            if (!_fruitActive) return;
            if (!CollisionSystem.PacAtTile(PacMan, Maze.FruitSpawn.X, Maze.FruitSpawn.Y)) return;
            int value = ActiveFruitValue;
            Score += value;
            _fruitsCollected++;
            _fruitActive = false;
            _fruitTimer = 0.0;
            Emit(new GameEvent { Type = GameEventType.FruitEaten, Points = value, TileX = Maze.FruitSpawn.X, TileY = Maze.FruitSpawn.Y, Fruit = _activeFruit });
            TryAwardExtraLife();
        }

        private void Die()
        {
            if (State != GameState.Playing) return;
            Lives = Math.Max(0, Lives - 1);
            if (Options.Mode == GameMode.GhostChallenge && Options.Challenge != null && Options.Challenge.FailOnDeath)
                _challengeFailedOnDeath = true;
            _frightenedTimer = 0.0;
            _ghostChain = 0;
            _fruitActive = false;
            _fruitTimer = 0.0;
            PacMan.CurrentDir = Direction.None;
            PacMan.DesiredDir = Direction.None;
            State = GameState.Dying;
            StateTimer = DeathDuration;
            Emit(new GameEvent { Type = GameEventType.Death, TileX = PacMan.X, TileY = PacMan.Y });
        }

        private void RespawnAfterDeath()
        {
            PacMan.ResetForRespawn(Maze.PacStart);
            for (int i = 0; i < 4; i++)
            {
                double delay = i < LevelConfig.ReleaseDelays.Length ? LevelConfig.ReleaseDelays[i] : 0.0;
                bool active = (ActiveGhostMask & (1 << i)) != 0;
                Ghosts[i].ResetForLevel(Maze, delay, active);
            }
            _frightenedTimer = 0.0;
            _ghostChain = 0;
            _fruitActive = false;
            _fruitTimer = 0.0;
            ResetPhaseSchedule();
            State = GameState.Ready;
            StateTimer = Math.Max(0.0, Options.ReadyDelay);
            UpdateOccupancy();
            if (StateTimer <= 0.0) BeginPlaying();
        }

        private void CompleteLevel()
        {
            if (State != GameState.Playing) return;
            LevelsCleared++;
            _frightenedTimer = 0.0;
            _ghostChain = 0;
            _fruitActive = false;
            _fruitTimer = 0.0;

            if (Options.Mode == GameMode.GhostChallenge && Options.Challenge != null && Options.Challenge.LevelsToClear > 0 && LevelsCleared >= Options.Challenge.LevelsToClear)
            {
                LastLevelScore = Score - LevelStartScore;
                Emit(new GameEvent { Type = GameEventType.LevelComplete, Points = LastLevelScore });
                WinChallenge();
                return;
            }
            if (Options.Mode == GameMode.Endless && LevelsCleared % 5 == 0)
            {
                Lives++;
                Emit(new GameEvent { Type = GameEventType.ExtraLife, Points = 0 });
            }
            if (Options.Mode == GameMode.TimeAttack && HasTimeLimit)
            {
                TimeRemaining += TimeAttackLevelBonus;
                Score += TimeAttackLevelBonusScore;
            }
            LastLevelScore = Score - LevelStartScore;
            Emit(new GameEvent { Type = GameEventType.LevelComplete, Points = LastLevelScore });
            State = GameState.LevelTransition;
            StateTimer = LevelTransitionDuration;
        }

        private void AdvanceLevel()
        {
            Level++;
            PrepareLevel();
        }

        private void CheckChallengeProgress()
        {
            if (Options.Mode != GameMode.GhostChallenge || Options.Challenge == null || State != GameState.Playing) return;
            GhostChallengeDefinition c = Options.Challenge;
            if (c.GhostsEatenTarget > 0 && _ghostsEaten >= c.GhostsEatenTarget) { WinChallenge(); return; }
            if (c.MaxChainTarget > 0 && _ghostChain >= c.MaxChainTarget) { WinChallenge(); return; }
            if (c.SurviveSeconds > 0.0 && ElapsedTime >= c.SurviveSeconds) { WinChallenge(); }
        }

        private void WinChallenge()
        {
            if (GameEnded) return;
            ChallengeFailed = false;
            TimeExpired = false;
            State = GameState.ChallengeWon;
            Emit(new GameEvent { Type = GameEventType.ChallengeWon });
        }

        private void UpdateOccupancy()
        {
            if (Maze == null) return;
            Maze.ClearOccupancy();
            if (PacMan != null) Maze.MarkOccupied(PacMan.TileX, PacMan.TileY);
            for (int i = 0; i < 4; i++)
                if (Ghosts[i] != null && Ghosts[i].Active) Maze.MarkOccupied(Ghosts[i].TileX, Ghosts[i].TileY);
        }

        private void Emit(GameEvent evt)
        {
            _events.Add(evt);
        }

        /// <summary>Copies queued simulation events for audio/visual feedback and clears the queue.</summary>
        public void DrainEvents(List<GameEvent> destination)
        {
            if (destination == null) { _events.Clear(); return; }
            for (int i = 0; i < _events.Count; i++) destination.Add(_events[i]);
            _events.Clear();
        }

        /// <summary>Produces a complete run summary for records, statistics and result overlays.</summary>
        public PacManRunResult CreateResult()
        {
            return new PacManRunResult
            {
                Mode = Options.Mode, Variant = Options.Variant, Difficulty = Options.Difficulty,
                ChallengeId = Options.Challenge != null ? Options.Challenge.Id : string.Empty,
                Score = Score, LevelReached = Level, LevelsCleared = LevelsCleared,
                GhostsEaten = _ghostsEaten, FruitsCollected = _fruitsCollected, PelletsCollected = _pelletsCollected,
                ElapsedTime = ElapsedTime, MaxGhostChain = _maxGhostChain, LivesRemaining = Lives,
                ChallengeWon = State == GameState.ChallengeWon, ChallengeFailed = ChallengeFailed,
                EndedByAbandon = EndedByAbandon, TimeUp = TimeExpired
            };
        }

        public int PelletsRemaining => Maze != null ? Maze.PelletsRemaining : 0;
        public int PowerPelletsRemaining => Maze != null ? Maze.PowerPelletsRemaining : 0;
        public string ModeLabel => Options.Mode == GameMode.GhostChallenge && Options.Challenge != null
            ? "Ghost Challenge: " + Options.Challenge.Name
            : FruitCatalog.ModeName(Options.Mode);
    }
}
