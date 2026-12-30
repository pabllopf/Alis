// --------------------------------------------------------------------------
//  File:BreakoutGame.cs
//  Alis: BREAKOUT ULTIMATE ARCADE EDITION - state, modes, scoring, paddle, power-ups and flow
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.Breakout
{
    /// <summary>
    /// The breakout game class
    /// </summary>
    public sealed partial class BreakoutGame
    {
        /// <summary>
        /// The field width
        /// </summary>
        public const float FieldWidth = 960f;
        /// <summary>
        /// The field height
        /// </summary>
        public const float FieldHeight = 640f;
        /// <summary>
        /// The fixed step
        /// </summary>
        public const float FixedStep = 1f / 120f;
        /// <summary>
        /// The max ball speed
        /// </summary>
        public const float MaxBallSpeed = 980f;
        /// <summary>
        /// The min ball speed
        /// </summary>
        public const float MinBallSpeed = 220f;
        /// <summary>
        /// The paddle base width
        /// </summary>
        public const float PaddleBaseWidth = 120f;
        /// <summary>
        /// The paddle height
        /// </summary>
        public const float PaddleHeight = 14f;
        /// <summary>
        /// The field height
        /// </summary>
        public const float PaddleY = FieldHeight - 38f;
        /// <summary>
        /// The max bounce angle degrees
        /// </summary>
        public const float MaxBounceAngleDegrees = 60f;
        /// <summary>
        /// The min vertical ratio
        /// </summary>
        public const float MinVerticalRatio = 0.18f;
        /// <summary>
        /// The survival wave interval
        /// </summary>
        public const float SurvivalWaveInterval = 12f;
        /// <summary>
        /// The time attack duration
        /// </summary>
        public const float TimeAttackDuration = 120f;
        /// <summary>
        /// The field height
        /// </summary>
        public const float ShieldY = FieldHeight - 8f;
        /// <summary>
        /// The max balls
        /// </summary>
        public const int MaxBalls = 8;

        /// <summary>
        /// Gets or sets the value of the screen
        /// </summary>
        public BreakoutScreen Screen { get; set; } = BreakoutScreen.MainMenu;
        /// <summary>
        /// Gets or sets the value of the mode
        /// </summary>
        public BreakoutMode Mode { get; private set; } = BreakoutMode.Classic;
        /// <summary>
        /// Gets or sets the value of the active challenge
        /// </summary>
        public ChallengeDefinition ActiveChallenge { get; private set; }
        /// <summary>
        /// Gets or sets the value of the current level
        /// </summary>
        public LevelDefinition CurrentLevel { get; private set; } = LevelDefinitions.Get(1);
        /// <summary>
        /// Gets or sets the value of the level number
        /// </summary>
        public int LevelNumber { get; private set; } = 1;
        /// <summary>
        /// Gets or sets the value of the level index
        /// </summary>
        public int LevelIndex { get; private set; }
        /// <summary>
        /// Gets or sets the value of the wave counter
        /// </summary>
        public int WaveCounter { get; private set; }
        /// <summary>
        /// Gets or sets the value of the wave seed
        /// </summary>
        public int WaveSeed { get; private set; } = 4242;
        /// <summary>
        /// Gets or sets the value of the lives
        /// </summary>
        public int Lives { get; private set; } = 3;
        /// <summary>
        /// Gets or sets the value of the combo
        /// </summary>
        public int Combo { get; private set; }
        /// <summary>
        /// Gets or sets the value of the max combo
        /// </summary>
        public int MaxCombo { get; private set; }
        /// <summary>
        /// Gets or sets the value of the blocks destroyed
        /// </summary>
        public int BlocksDestroyed { get; private set; }
        /// <summary>
        /// Gets or sets the value of the level blocks destroyed
        /// </summary>
        public int LevelBlocksDestroyed { get; private set; }
        /// <summary>
        /// Gets or sets the value of the launches
        /// </summary>
        public int Launches { get; private set; }
        /// <summary>
        /// Gets or sets the value of the level launches
        /// </summary>
        public int LevelLaunches { get; private set; }
        /// <summary>
        /// Gets or sets the value of the score
        /// </summary>
        public double Score { get; private set; }
        /// <summary>
        /// Gets or sets the value of the level score
        /// </summary>
        public double LevelScore { get; private set; }
        /// <summary>
        /// Gets or sets the value of the elapsed time
        /// </summary>
        public float ElapsedTime { get; private set; }
        /// <summary>
        /// Gets or sets the value of the level time
        /// </summary>
        public float LevelTime { get; private set; }
        /// <summary>
        /// Gets or sets the value of the time remaining
        /// </summary>
        public float TimeRemaining { get; private set; }
        /// <summary>
        /// Gets or sets the value of the survival timer
        /// </summary>
        public float SurvivalTimer { get; private set; }
        /// <summary>
        /// Gets or sets the value of the shake amount
        /// </summary>
        public float ShakeAmount { get; private set; }
        /// <summary>
        /// Gets or sets the value of the level flash
        /// </summary>
        public float LevelFlash { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last level bonus
        /// </summary>
        public int LastLevelBonus { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last level score
        /// </summary>
        public int LastLevelScore { get; private set; }
        /// <summary>
        /// Gets or sets the value of the challenge passed
        /// </summary>
        public bool ChallengePassed { get; private set; }
        /// <summary>
        /// Gets or sets the value of the challenge failed
        /// </summary>
        public bool ChallengeFailed { get; private set; }
        /// <summary>
        /// Gets or sets the value of the campaign completed
        /// </summary>
        public bool CampaignCompleted { get; private set; }
        /// <summary>
        /// Gets or sets the value of the time attack complete
        /// </summary>
        public bool TimeAttackComplete { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last run new record
        /// </summary>
        public bool LastRunNewRecord { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last run score
        /// </summary>
        public float LastRunScore { get; private set; }
        /// <summary>
        /// Gets or sets the value of the banner text
        /// </summary>
        public string BannerText { get; private set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the banner timer
        /// </summary>
        public float BannerTimer { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last status
        /// </summary>
        public string LastStatus { get; private set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the run records committed
        /// </summary>
        public bool RunRecordsCommitted { get; private set; }
        /// <summary>
        /// Gets or sets the value of the level cleared
        /// </summary>
        public bool LevelCleared { get; private set; }
        /// <summary>
        /// Gets or sets the value of the life lost in run
        /// </summary>
        public bool LifeLostInRun { get; private set; }
        /// <summary>
        /// Gets or sets the value of the show hitboxes
        /// </summary>
        public bool ShowHitboxes { get; set; }

        /// <summary>
        /// The paddle
        /// </summary>
        public readonly Paddle Paddle = new Paddle();
        /// <summary>
        /// The block
        /// </summary>
        public readonly List<Block> Blocks = new List<Block>();
        /// <summary>
        /// The ball
        /// </summary>
        public readonly List<Ball> Balls = new List<Ball>();
        /// <summary>
        /// The obstacle
        /// </summary>
        public readonly List<Obstacle> Obstacles = new List<Obstacle>();
        /// <summary>
        /// The power up drop
        /// </summary>
        public readonly List<PowerUpDrop> Drops = new List<PowerUpDrop>();
        /// <summary>
        /// The laser shot
        /// </summary>
        public readonly List<LaserShot> Lasers = new List<LaserShot>();
        /// <summary>
        /// The particle
        /// </summary>
        public readonly List<Particle> Particles = new List<Particle>();
        /// <summary>
        /// The floating text
        /// </summary>
        public readonly List<FloatingText> FloatingTexts = new List<FloatingText>();
        /// <summary>
        /// The power up type
        /// </summary>
        public readonly Dictionary<PowerUpType, float> PowerUpTimers = new Dictionary<PowerUpType, float>();
        /// <summary>
        /// The list
        /// </summary>
        public readonly List<string> SoundCues = new List<string>();
        /// <summary>
        /// The breakout save data
        /// </summary>
        public readonly BreakoutSaveData Save = new BreakoutSaveData();
        /// <summary>
        /// Gets or sets the value of the save directory
        /// </summary>
        public string SaveDirectory { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the last save error
        /// </summary>
        public string LastSaveError { get; private set; } = string.Empty;

        /// <summary>
        /// Gets or sets the value of the rng
        /// </summary>
        public Random Rng { get; private set; } = new Random(1337);
        /// <summary>
        /// The accumulator
        /// </summary>
        private float _accumulator;
        /// <summary>
        /// The laser cooldown
        /// </summary>
        private float _laserCooldown;
        /// <summary>
        /// The paddle base width
        /// </summary>
        private float _paddleWidthCurrent = PaddleBaseWidth;
        /// <summary>
        /// The desired ball speed
        /// </summary>
        private float _desiredBallSpeed = 350f;
        /// <summary>
        /// The shield flash
        /// </summary>
        private float _shieldFlash;
        /// <summary>
        /// The input left
        /// </summary>
        private bool _inputLeft;
        /// <summary>
        /// The input right
        /// </summary>
        private bool _inputRight;
        /// <summary>
        /// The mouse active
        /// </summary>
        private bool _mouseActive;
        /// <summary>
        /// The mouse target
        /// </summary>
        private float _mouseTargetX;
        /// <summary>
        /// The high score at run start
        /// </summary>
        private int _highScoreAtRunStart;

        /// <summary>
        /// Gets the value of the settings
        /// </summary>
        public BreakoutSettings Settings => Save.Settings;
        /// <summary>
        /// Gets the value of the records
        /// </summary>
        public BreakoutRecords Records => Save.Records;
        /// <summary>
        /// Gets the value of the has continue
        /// </summary>
        public bool HasContinue => Save.ContinueRun != null;
        /// <summary>
        /// Gets the value of the shield strength
        /// </summary>
        public float ShieldStrength => HasEffect(PowerUpType.Shield) ? 1f - Math.Max(0f, Math.Min(1f, _shieldFlash)) : 0f;
        /// <summary>
        /// Gets the value of the combo multiplier
        /// </summary>
        public int ComboMultiplier => Math.Max(1, Math.Min(5, 1 + Combo / 3));
        /// <summary>
        /// Gets the value of the mode score multiplier
        /// </summary>
        public float ModeScoreMultiplier => Mode == BreakoutMode.Hardcore ? 2f : 1f;
        /// <summary>
        /// Gets the value of the paddle speed
        /// </summary>
        public float PaddleSpeed => Settings.PaddleSpeed;
        /// <summary>
        /// Gets the value of the laser cooldown remaining
        /// </summary>
        public float LaserCooldownRemaining => _laserCooldown;
        /// <summary>
        /// Gets the value of the desired ball speed
        /// </summary>
        public float DesiredBallSpeed => _desiredBallSpeed;

        /// <summary>
        /// Initializes a new instance of the <see cref="BreakoutGame"/> class
        /// </summary>
        /// <param name="saveDirectory">The save directory</param>
        public BreakoutGame(string saveDirectory = null)
        {
            SaveDirectory = string.IsNullOrWhiteSpace(saveDirectory) ? BreakoutSaveSystem.GetDefaultDirectory() : saveDirectory;
            LoadSave();
        }

        /// <summary>
        /// Loads the save
        /// </summary>
        public void LoadSave()
        {
            BreakoutSaveData loaded = BreakoutSaveSystem.Load(SaveDirectory, out string error);
            if (loaded != null && string.IsNullOrEmpty(error))
            {
                Save.Settings = loaded.Settings;
                Save.Records = loaded.Records;
                Save.ContinueRun = loaded.ContinueRun;
                LastSaveError = string.Empty;
            }
            else if (!string.IsNullOrEmpty(error) && error != "No save file.")
            {
                LastSaveError = error;
            }
        }

        /// <summary>
        /// Saves the progress
        /// </summary>
        /// <returns>The ok</returns>
        public bool SaveProgress()
        {
            bool ok = BreakoutSaveSystem.Save(SaveDirectory, Save, out string error);
            if (!ok) LastSaveError = error;
            return ok;
        }

        /// <summary>
        /// Deletes the save
        /// </summary>
        /// <returns>The bool</returns>
        public bool DeleteSave()
        {
            return BreakoutSaveSystem.Delete(SaveDirectory, out _);
        }

        /// <summary>
        /// Plays the cue using the specified cue
        /// </summary>
        /// <param name="cue">The cue</param>
        public void PlayCue(string cue)
        {
            if (string.IsNullOrEmpty(cue)) return;
            SoundCues.Add(cue);
            if (SoundCues.Count > 24) SoundCues.RemoveAt(0);
        }

        /// <summary>
        /// Drains the sound cues using the specified target
        /// </summary>
        /// <param name="target">The target</param>
        public void DrainSoundCues(List<string> target)
        {
            if (target == null) return;
            target.AddRange(SoundCues);
            SoundCues.Clear();
        }

        /// <summary>
        /// Shows the banner using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="seconds">The seconds</param>
        public void ShowBanner(string text, float seconds = 2.4f)
        {
            BannerText = text ?? string.Empty;
            BannerTimer = seconds;
        }

        /// <summary>
        /// Returns the to menu
        /// </summary>
        public void ReturnToMenu()
        {
            Screen = BreakoutScreen.MainMenu;
        }

        /// <summary>
        /// Starts the classic
        /// </summary>
        public void StartClassic()
        {
            StartRun(BreakoutMode.Classic, 0);
        }

        /// <summary>
        /// Starts the level using the specified one based level
        /// </summary>
        /// <param name="oneBasedLevel">The one based level</param>
        public void StartLevel(int oneBasedLevel)
        {
            StartRun(BreakoutMode.Classic, Math.Max(0, Math.Min(LevelDefinitions.All.Count - 1, oneBasedLevel - 1)));
        }

        /// <summary>
        /// Starts the mode using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        public void StartMode(BreakoutMode mode)
        {
            if (mode == BreakoutMode.Challenge) { Screen = BreakoutScreen.ChallengeSelect; return; }
            StartRun(mode, 0);
        }

        /// <summary>
        /// Starts the challenge using the specified challenge id
        /// </summary>
        /// <param name="challengeId">The challenge id</param>
        public void StartChallenge(string challengeId)
        {
            ChallengeDefinition def = ChallengeDefinitions.Get(challengeId);
            StartRun(BreakoutMode.Challenge, Math.Max(0, def.LevelNumber - 1), def.Id);
        }

        /// <summary>
        /// Starts the run using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <param name="levelIndex">The level index</param>
        /// <param name="challengeId">The challenge id</param>
        public void StartRun(BreakoutMode mode, int levelIndex, string challengeId = null)
        {
            Mode = mode;
            ActiveChallenge = mode == BreakoutMode.Challenge ? ChallengeDefinitions.Get(challengeId) : null;
            Score = 0;
            LevelScore = 0;
            Lives = mode == BreakoutMode.Hardcore ? 1 : ActiveChallenge != null ? ActiveChallenge.Lives : 3;
            Combo = 0;
            MaxCombo = 0;
            BlocksDestroyed = 0;
            LevelBlocksDestroyed = 0;
            Launches = 0;
            LevelLaunches = 0;
            ElapsedTime = 0f;
            LevelTime = 0f;
            TimeAttackComplete = false;
            CampaignCompleted = false;
            ChallengePassed = false;
            ChallengeFailed = false;
            LastRunNewRecord = false;
            LifeLostInRun = false;
            RunRecordsCommitted = false;
            SurvivalTimer = 0f;
            WaveCounter = 0;
            WaveSeed = 7919 + levelIndex * 101 + (int)mode * 37;
            _highScoreAtRunStart = Save.Records.HighScore;
            Rng = new Random(WaveSeed);
            LevelIndex = mode == BreakoutMode.Challenge && ActiveChallenge != null ? Math.Max(0, Math.Min(29, ActiveChallenge.LevelNumber - 1)) : Math.Max(0, Math.Min(29, levelIndex));
            LevelNumber = LevelIndex + 1;
            TimeRemaining = mode == BreakoutMode.TimeAttack ? TimeAttackDuration : ActiveChallenge != null && ActiveChallenge.MaxTime > 0f ? ActiveChallenge.MaxTime : 0f;
            if (mode == BreakoutMode.Survival || mode == BreakoutMode.Endless || mode == BreakoutMode.TimeAttack)
            {
                WaveCounter = 1;
                LevelNumber = 1;
                LevelIndex = 1;
                LoadLevel(LevelDefinitions.GenerateWave(1, WaveSeed, mode == BreakoutMode.Survival), 1, 0, false);
            }
            else LoadLevel(LevelDefinitions.Get(LevelNumber), LevelNumber, LevelIndex, false);
            Screen = BreakoutScreen.Playing;
            ShowBanner(ModeName(mode) + "  -  " + CurrentLevel.Name, 2.2f);
            SaveContinue();
        }

        /// <summary>
        /// Modes the name using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The string</returns>
        public static string ModeName(BreakoutMode mode)
        {
            switch (mode)
            {
                case BreakoutMode.Classic: return "CLASSIC MODE";
                case BreakoutMode.TimeAttack: return "TIME ATTACK";
                case BreakoutMode.Survival: return "SURVIVAL";
                case BreakoutMode.Hardcore: return "HARDCORE";
                case BreakoutMode.Endless: return "ENDLESS";
                default: return "CHALLENGE MODE";
            }
        }

        /// <summary>
        /// Loads the level using the specified level
        /// </summary>
        /// <param name="level">The level</param>
        /// <param name="levelNumber">The level number</param>
        /// <param name="levelIndex">The level index</param>
        /// <param name="preserveRunStats">The preserve run stats</param>
        private void LoadLevel(LevelDefinition level, int levelNumber, int levelIndex, bool preserveRunStats)
        {
            CurrentLevel = level;
            LevelNumber = levelNumber;
            LevelIndex = levelIndex;
            Blocks.Clear();
            Blocks.AddRange(LevelDefinitions.CreateBlocks(level));
            Obstacles.Clear();
            Obstacles.AddRange(LevelDefinitions.CreateObstacles(level));
            Drops.Clear();
            Lasers.Clear();
            Balls.Clear();
            Particles.Clear();
            FloatingTexts.Clear();
            PowerUpTimers.Clear();
            LevelCleared = false;
            LevelTime = 0f;
            LevelScore = 0;
            LevelBlocksDestroyed = 0;
            LevelLaunches = 0;
            LevelFlash = 1f;
            LastLevelBonus = 0;
            if (!preserveRunStats) { ElapsedTime = 0f; } // called from StartRun
            Paddle.X = FieldWidth * 0.5f;
            Paddle.Velocity = 0f;
            Paddle.HitFlash = 0f;
            Paddle.ImpactPulse = 0f;
            Paddle.Width = PaddleBaseWidth;
            _paddleWidthCurrent = PaddleBaseWidth;
            SpawnStuckBall(0f);
            RecomputeDesiredBallSpeed();
            _accumulator = 0f;
            _laserCooldown = 0f;
            LevelFlash = 1f;
            ShowBanner(Mode == BreakoutMode.Survival ? "SURVIVE WAVE " + WaveCounter + " - " + level.Name : level.Name, 1.9f);
            if (Mode == BreakoutMode.Endless || Mode == BreakoutMode.Survival)
            {
                TimeRemaining = 0f;
            }
        }

        /// <summary>
        /// Spawns the stuck ball using the specified offset
        /// </summary>
        /// <param name="offset">The offset</param>
        private void SpawnStuckBall(float offset)
        {
            Ball b = new Ball
            {
                X = Paddle.X + offset, Y = Paddle.Top - 9f, Radius = 8f, State = BallState.Stuck, StuckOffset = offset,
                VX = 0f, VY = 0f, PortalCooldown = 0f
            };
            Balls.Add(b);
        }

        /// <summary>
        /// Sets the paddle control using the specified left
        /// </summary>
        /// <param name="left">The left</param>
        /// <param name="right">The right</param>
        public void SetPaddleControl(bool left, bool right)
        {
            _inputLeft = left;
            _inputRight = right;
            if (left || right) _mouseActive = false;
        }

        /// <summary>
        /// Sets the paddle mouse using the specified mouse field x
        /// </summary>
        /// <param name="mouseFieldX">The mouse field</param>
        /// <param name="active">The active</param>
        public void SetPaddleMouse(float mouseFieldX, bool active)
        {
            _mouseTargetX = mouseFieldX;
            _mouseActive = active && Settings.UseMouse;
        }

        /// <summary>
        /// Updates the delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        public void Update(float deltaTime)
        {
            if (Screen != BreakoutScreen.Playing) return;
            if (deltaTime <= 0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return;
            _accumulator += Math.Min(deltaTime, 0.1f);
            int steps = 0;
            while (_accumulator >= FixedStep && steps < 240)
            {
                StepFixed(FixedStep);
                _accumulator -= FixedStep;
                steps++;
                if (Screen != BreakoutScreen.Playing) break;
            }
            if (steps >= 240) _accumulator = 0f;
        }

        /// <summary>
        /// Steps the fixed using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        public void StepFixed(float dt)
        {
            if (Screen != BreakoutScreen.Playing) return;
            ElapsedTime += dt;
            LevelTime += dt;
            if (BannerTimer > 0f) BannerTimer = Math.Max(0f, BannerTimer - dt);
            if (ShakeAmount > 0f) ShakeAmount = Math.Max(0f, ShakeAmount - dt * 5.5f);
            if (LevelFlash > 0f) LevelFlash = Math.Max(0f, LevelFlash - dt * 2.8f);
            if (_shieldFlash > 0f) _shieldFlash = Math.Max(0f, _shieldFlash - dt * 5f);
            if (_laserCooldown > 0f) _laserCooldown = Math.Max(0f, _laserCooldown - dt);

            UpdatePowerUpTimers(dt);
            UpdateModeTimers(dt);
            if (Screen != BreakoutScreen.Playing) return;
            UpdatePaddle(dt);
            UpdateObstacles(dt);
            UpdateBlocks(dt);
            UpdateBalls(dt);
            UpdateDrops(dt);
            UpdateLasers(dt);
            EffectsSystem.Update(Particles, FloatingTexts, Balls, dt);
            if (Screen != BreakoutScreen.Playing) return;
            CheckLevelCompletion();
        }

        /// <summary>
        /// Updates the mode timers using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateModeTimers(float dt)
        {
            if (Mode == BreakoutMode.TimeAttack)
            {
                TimeRemaining -= dt;
                if (TimeRemaining <= 0f)
                {
                    TimeRemaining = 0f;
                    TimeAttackComplete = true;
                    EndRun(true, "TIME ATTACK COMPLETE");
                }
            }
            else if (Mode == BreakoutMode.Challenge && ActiveChallenge != null && ActiveChallenge.MaxTime > 0f)
            {
                TimeRemaining -= dt;
                if (TimeRemaining <= 0f)
                {
                    TimeRemaining = 0f;
                    FailChallenge("Time limit reached.");
                }
            }
            else if (Mode == BreakoutMode.Survival)
            {
                SurvivalTimer += dt;
                if (SurvivalTimer >= SurvivalWaveInterval)
                {
                    SurvivalTimer = 0f;
                    AdvanceGeneratedWave(110, false);
                }
            }
        }

        /// <summary>
        /// Updates the power up timers using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdatePowerUpTimers(float dt)
        {
            if (PowerUpTimers.Count == 0) return;
            List<PowerUpType> keys = new List<PowerUpType>(PowerUpTimers.Keys);
            foreach (PowerUpType type in keys)
            {
                float remaining = PowerUpTimers[type] - dt;
                if (remaining <= 0f)
                {
                    PowerUpTimers.Remove(type);
                    OnPowerUpExpired(type);
                }
                else PowerUpTimers[type] = remaining;
            }
        }

        /// <summary>
        /// Ons the power up expired using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        private void OnPowerUpExpired(PowerUpType type)
        {
            if (type == PowerUpType.Expand || type == PowerUpType.Shrink)
            {
            }
            else if (type == PowerUpType.SlowBall || type == PowerUpType.FastBall)
            {
                RecomputeDesiredBallSpeed();
            }
            else if (type == PowerUpType.Magnet)
            {
                ReleaseStuckBalls();
            }
        }

        /// <summary>
        /// Updates the paddle using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdatePaddle(float dt)
        {
            float oldX = Paddle.X;
            bool accelerating = false;
            if (_inputLeft ^ _inputRight)
            {
                float targetVelocity = (_inputRight ? 1f : -1f) * Settings.PaddleSpeed;
                if (Settings.AccelerationEnabled)
                    Paddle.Velocity = MoveTowards(Paddle.Velocity, targetVelocity, Settings.PaddleAcceleration * dt);
                else Paddle.Velocity = targetVelocity;
                accelerating = true;
            }
            if (!accelerating && _mouseActive && Settings.UseMouse)
            {
                float target = Math.Max(Paddle.Width * 0.5f, Math.Min(FieldWidth - Paddle.Width * 0.5f, _mouseTargetX));
                float dx = target - Paddle.X;
                float maxStep = Settings.PaddleSpeed * 1.65f * Math.Max(0.25f, Settings.MouseSensitivity) * dt;
                float move = Math.Max(-maxStep, Math.Min(maxStep, dx));
                Paddle.X += move;
                Paddle.Velocity = dt > 0.0001f ? move / dt : 0f;
            }
            else if (!accelerating)
            {
                if (Settings.AccelerationEnabled) Paddle.Velocity = MoveTowards(Paddle.Velocity, 0f, Settings.PaddleDeceleration * dt);
                else Paddle.Velocity = 0f;
                Paddle.X += Paddle.Velocity * dt;
            }
            else
            {
                Paddle.X += Paddle.Velocity * dt;
            }
            float targetWidth = ComputeTargetPaddleWidth();
            _paddleWidthCurrent = MoveTowards(_paddleWidthCurrent, targetWidth, 360f * dt);
            Paddle.Width = Math.Max(56f, Math.Min(FieldWidth - 40f, _paddleWidthCurrent));
            float minX = Paddle.Width * 0.5f;
            float maxX = FieldWidth - Paddle.Width * 0.5f;
            if (Paddle.X < minX) { Paddle.X = minX; if (Paddle.Velocity < 0f) Paddle.Velocity = 0f; }
            if (Paddle.X > maxX) { Paddle.X = maxX; if (Paddle.Velocity > 0f) Paddle.Velocity = 0f; }
            Paddle.Y = PaddleY;
            if (Paddle.HitFlash > 0f) Paddle.HitFlash = Math.Max(0f, Paddle.HitFlash - dt * 4.5f);
            if (Paddle.ImpactPulse > 0f) Paddle.ImpactPulse = Math.Max(0f, Paddle.ImpactPulse - dt * 3.2f);
            Paddle.Glow += dt * 3f;
            foreach (Ball ball in Balls)
            {
                if (ball.State == BallState.Stuck)
                {
                    float half = Paddle.Width * 0.5f - ball.Radius * 0.5f;
                    ball.StuckOffset = Math.Max(-half, Math.Min(half, ball.StuckOffset));
                    ball.X = Paddle.X + ball.StuckOffset;
                    ball.Y = Paddle.Top - ball.Radius - 1f;
                }
            }
        }

        /// <summary>
        /// Computes the target paddle width
        /// </summary>
        /// <returns>The float</returns>
        private float ComputeTargetPaddleWidth()
        {
            float width = PaddleBaseWidth;
            if (HasEffect(PowerUpType.Expand)) width *= 1.55f;
            else if (HasEffect(PowerUpType.Shrink)) width *= 0.68f;
            return Math.Max(48f, Math.Min(FieldWidth - 60f, width));
        }

        /// <summary>
        /// Moves the towards using the specified current
        /// </summary>
        /// <param name="current">The current</param>
        /// <param name="target">The target</param>
        /// <param name="maxDelta">The max delta</param>
        /// <returns>The float</returns>
        private static float MoveTowards(float current, float target, float maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta) return target;
            return current + Math.Sign(target - current) * maxDelta;
        }

        /// <summary>
        /// Recomputes the desired ball speed
        /// </summary>
        private void RecomputeDesiredBallSpeed()
        {
            float baseSpeed = CurrentLevel.InitialSpeed;
            if (Mode == BreakoutMode.Hardcore) baseSpeed *= 1.25f;
            if (HasEffect(PowerUpType.SlowBall)) baseSpeed *= 0.78f;
            if (HasEffect(PowerUpType.FastBall)) baseSpeed *= 1.28f;
            float previous = _desiredBallSpeed;
            _desiredBallSpeed = Math.Max(MinBallSpeed, Math.Min(MaxBallSpeed, baseSpeed));
            if (previous > 0.001f && Math.Abs(previous - _desiredBallSpeed) > 0.001f)
            {
                float ratio = _desiredBallSpeed / previous;
                foreach (Ball ball in Balls)
                {
                    if (ball.State != BallState.Active) continue;
                    ball.VX *= ratio; ball.VY *= ratio;
                    BallPhysics.ClampSpeed(ref ball.VX, ref ball.VY, MinBallSpeed, MaxBallSpeed);
                }
            }
        }

        /// <summary>
        /// Bases the ball speed for level
        /// </summary>
        /// <returns>The </returns>
        public float BaseBallSpeedForLevel()
        {
            float s = CurrentLevel.InitialSpeed;
            if (Mode == BreakoutMode.Hardcore) s *= 1.25f;
            return s;
        }

        /// <summary>
        /// Launches the balls
        /// </summary>
        public void LaunchBalls()
        {
            if (Screen != BreakoutScreen.Playing) return;
            int launched = 0;
            int index = 0;
            foreach (Ball ball in Balls.ToList())
            {
                if (ball.State != BallState.Stuck) { index++; continue; }
                float angleDeg = 0f;
                float norm = ball.StuckOffset / Math.Max(1f, Paddle.Width * 0.5f);
                if (Math.Abs(norm) > 0.04f) angleDeg = norm * 45f;
                else angleDeg = (index % 2 == 0 ? 1f : -1f) * 8f;
                float angle = angleDeg * (float)Math.PI / 180f;
                float speed = _desiredBallSpeed;
                ball.VX = (float)Math.Sin(angle) * speed;
                ball.VY = -(float)Math.Cos(angle) * speed;
                BallPhysics.EnforceVertical(ref ball.VX, ref ball.VY, MinVerticalRatio, speed);
                ball.State = BallState.Active;
                ball.PortalCooldown = 0f;
                launched++;
                index++;
            }
            if (launched > 0)
            {
                Launches += launched;
                LevelLaunches += launched;
                PlayCue("sfx_launch.wav");
                if (ActiveChallenge != null && ActiveChallenge.MaxLaunches > 0 && Launches > ActiveChallenge.MaxLaunches)
                {
                    FailChallenge("Launch limit exceeded (" + ActiveChallenge.MaxLaunches + ").");
                }
            }
        }

        /// <summary>
        /// Fires the laser
        /// </summary>
        /// <returns>The bool</returns>
        public bool FireLaser()
        {
            if (Screen != BreakoutScreen.Playing || !HasEffect(PowerUpType.Laser) || _laserCooldown > 0f) return false;
            _laserCooldown = 0.24f;
            float y = Paddle.Top - 8f;
            Lasers.Add(new LaserShot { X = Paddle.X - Paddle.Width * 0.28f, Y = y });
            Lasers.Add(new LaserShot { X = Paddle.X + Paddle.Width * 0.28f, Y = y });
            PlayCue("sfx_laser.wav");
            EffectsSystem.SpawnSparkBurst(Particles, Paddle.X, Paddle.Top, new ColorRgba(255, 72, 108), Settings.ParticlesEnabled, Rng, 5);
            return true;
        }

        /// <summary>
        /// Hases the effect using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The bool</returns>
        public bool HasEffect(PowerUpType type) => PowerUpTimers.ContainsKey(type) && PowerUpTimers[type] > 0f;

        /// <summary>
        /// Effects the remaining using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The float</returns>
        public float EffectRemaining(PowerUpType type) => PowerUpTimers.TryGetValue(type, out float value) ? Math.Max(0f, value) : 0f;

        /// <summary>
        /// Collects the power up using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        public void CollectPowerUp(PowerUpType type)
        {
            if (Screen != BreakoutScreen.Playing) return;
            PlayCue("sfx_powerup.wav");
            ColorRgba color = PowerUpSystem.Color(type);
            FloatingTexts.Add(new FloatingText
            {
                X = Paddle.X, Y = Paddle.Top - 24f, Life = 1.1f, MaxLife = 1.1f, Text = PowerUpSystem.Name(type), Color = color, Scale = 1.1f
            });
            EffectsSystem.SpawnSparkBurst(Particles, Paddle.X, Paddle.Y - 8f, color, Settings.ParticlesEnabled, Rng, 14);
            if (type == PowerUpType.ExtraLife)
            {
                Lives = Math.Min(9, Lives + 1);
                return;
            }
            if (type == PowerUpType.Bonus)
            {
                int points = (int)Math.Round(250 * ModeScoreMultiplier);
                Score += points; LevelScore += points;
                UpdateHighScoreLive();
                return;
            }
            if (type == PowerUpType.Multiball)
            {
                SpawnExtraBalls(2);
                return;
            }
            if (type == PowerUpType.Expand && PowerUpTimers.ContainsKey(PowerUpType.Shrink)) PowerUpTimers.Remove(PowerUpType.Shrink);
            if (type == PowerUpType.Shrink && PowerUpTimers.ContainsKey(PowerUpType.Expand)) PowerUpTimers.Remove(PowerUpType.Expand);
            if (type == PowerUpType.SlowBall && PowerUpTimers.ContainsKey(PowerUpType.FastBall)) PowerUpTimers.Remove(PowerUpType.FastBall);
            if (type == PowerUpType.FastBall && PowerUpTimers.ContainsKey(PowerUpType.SlowBall)) PowerUpTimers.Remove(PowerUpType.SlowBall);
            float baseDuration = PowerUpSystem.BaseDuration(type);
            float current = EffectRemaining(type);
            float duration = current <= 0f ? baseDuration : Math.Min(PowerUpSystem.MaxDuration(type), current + baseDuration);
            if (type == PowerUpType.Laser) _laserCooldown = 0f;
            PowerUpTimers[type] = duration;
            if (type == PowerUpType.SlowBall || type == PowerUpType.FastBall) RecomputeDesiredBallSpeed();
        }

        /// <summary>
        /// Spawns the drop using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="type">The type</param>
        public void SpawnDrop(float x, float y, PowerUpType type)
        {
            Drops.Add(new PowerUpDrop
            {
                Type = type, X = Math.Max(24f, Math.Min(FieldWidth - 24f, x)), Y = y,
                VY = 135f, Spin = (float)(Rng.NextDouble() * 6.28), Life = 18f, Active = true
            });
        }

        /// <summary>
        /// Chooses the drop type using the specified block
        /// </summary>
        /// <param name="block">The block</param>
        /// <returns>The power up type</returns>
        public PowerUpType ChooseDropType(Block block)
        {
            if (block.HasDropOverride) return block.DropPowerUp;
            if (Mode == BreakoutMode.Hardcore)
            {
                PowerUpType[] hardcore = { PowerUpType.Multiball, PowerUpType.Fireball, PowerUpType.Laser, PowerUpType.Bonus };
                return hardcore[(BlocksDestroyed + block.GridCol + block.GridRow) % hardcore.Length];
            }
            List<PowerUpType> allowed = CurrentLevel.AvailablePowerups;
            if (allowed == null || allowed.Count == 0) return PowerUpType.Bonus;
            int pick = Math.Abs(BlocksDestroyed * 7 + block.GridCol * 3 + block.GridRow * 5 + WaveSeed) % allowed.Count;
            return allowed[pick];
        }

        /// <summary>
        /// Spawns the extra balls using the specified count
        /// </summary>
        /// <param name="count">The count</param>
        private void SpawnExtraBalls(int count)
        {
            List<Ball> sources = Balls.Where(b => b.State == BallState.Active || b.State == BallState.Stuck).ToList();
            if (sources.Count == 0) return;
            int added = 0;
            for (int i = 0; i < count && Balls.Count < MaxBalls; i++)
            {
                Ball source = sources[i % sources.Count];
                float baseSpeed = _desiredBallSpeed;
                float sourceAngle;
                if (source.State == BallState.Active && source.Speed > 1f) sourceAngle = (float)Math.Atan2(source.VY, source.VX);
                else sourceAngle = -(float)Math.PI / 2f;
                float offsetAngle = ((i % 2 == 0) ? 1f : -1f) * (28f + i * 13f) * (float)Math.PI / 180f;
                float angle = sourceAngle + offsetAngle;
                Ball nb = new Ball
                {
                    X = source.X, Y = source.Y - 2f, Radius = 8f, State = BallState.Active,
                    VX = (float)Math.Cos(angle) * baseSpeed, VY = (float)Math.Sin(angle) * baseSpeed
                };
                BallPhysics.EnforceVertical(ref nb.VX, ref nb.VY, MinVerticalRatio, baseSpeed);
                BallPhysics.ClampSpeed(ref nb.VX, ref nb.VY, MinBallSpeed, MaxBallSpeed);
                Balls.Add(nb);
                added++;
            }
            if (added == 0) return;
        }

        /// <summary>
        /// Releases the stuck balls
        /// </summary>
        private void ReleaseStuckBalls()
        {
            foreach (Ball ball in Balls)
            {
                if (ball.State == BallState.Stuck)
                {
                    float speed = _desiredBallSpeed;
                    ball.VX = (ball.StuckOffset >= 0f ? 90f : -90f);
                    ball.VY = -(float)Math.Sqrt(Math.Max(1f, speed * speed - ball.VX * ball.VX));
                    BallPhysics.ClampSpeed(ref ball.VX, ref ball.VY, MinBallSpeed, MaxBallSpeed);
                    ball.State = BallState.Active;
                }
            }
        }

        /// <summary>
        /// Adds the score using the specified base points
        /// </summary>
        /// <param name="basePoints">The base points</param>
        /// <returns>The points</returns>
        public int AddScore(int basePoints)
        {
            int points = (int)Math.Round(Math.Max(0, basePoints) * ComboMultiplier * ModeScoreMultiplier);
            Score += points;
            LevelScore += points;
            UpdateHighScoreLive();
            return points;
        }

        /// <summary>
        /// Updates the high score live
        /// </summary>
        private void UpdateHighScoreLive()
        {
            if (Score > Records.HighScore) Records.HighScore = (int)Score;
        }

        /// <summary>
        /// Adds the bonus score using the specified points
        /// </summary>
        /// <param name="points">The points</param>
        public void AddBonusScore(int points)
        {
            Score += points;
            LevelScore += points;
            UpdateHighScoreLive();
        }

        /// <summary>
        /// Hases the destructible blocks
        /// </summary>
        /// <returns>The bool</returns>
        public bool HasDestructibleBlocks()
        {
            for (int i = 0; i < Blocks.Count; i++)
            {
                Block b = Blocks[i];
                if (b.Alive && b.Type != BlockType.Indestructible) return true;
            }
            return false;
        }

        /// <summary>
        /// Counts the blocks using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The </returns>
        public int CountBlocks(BlockType type)
        {
            int n = 0;
            for (int i = 0; i < Blocks.Count; i++) if (Blocks[i].Alive && Blocks[i].Type == type) n++;
            return n;
        }

        /// <summary>
        /// Alives the block count
        /// </summary>
        /// <returns>The </returns>
        public int AliveBlockCount()
        {
            int n = 0;
            for (int i = 0; i < Blocks.Count; i++) if (Blocks[i].Alive) n++;
            return n;
        }

        /// <summary>
        /// Checks the level completion
        /// </summary>
        private void CheckLevelCompletion()
        {
            if (LevelCleared || HasDestructibleBlocks()) return;
            LevelCleared = true;
            HandleLevelCleared();
        }

        /// <summary>
        /// Handles the level cleared
        /// </summary>
        private void HandleLevelCleared()
        {
            int bonus = 200 + Lives * 50 + Math.Max(0, (int)(70f - LevelTime)) * 2;
            if (Mode == BreakoutMode.Classic || Mode == BreakoutMode.Hardcore || Mode == BreakoutMode.Challenge)
            {
                LastLevelBonus = bonus;
                AddBonusScore(bonus);
                LastLevelScore = (int)Math.Round(LevelScore);
                if (Mode == BreakoutMode.Challenge && ActiveChallenge != null)
                {
                    bool pass = ChallengeSucceeded();
                    if (!pass)
                    {
                        ChallengeFailed = true;
                        ChallengePassed = false;
                        EndRun(false, "CHALLENGE FAILED");
                        return;
                    }
                    ChallengePassed = true;
                    Records.CompletedChallenges.Add(ActiveChallenge.Id);
                    int best = 0;
                    Records.ChallengeScores.TryGetValue(ActiveChallenge.Id, out best);
                    if ((int)Score > best) Records.ChallengeScores[ActiveChallenge.Id] = (int)Score;
                    CommitRunToRecords(true);
                    Screen = BreakoutScreen.Victory;
                    PlayCue("sfx_level_complete.wav");
                    SaveProgress();
                    ClearContinue();
                    return;
                }
                if (Mode == BreakoutMode.Classic && LevelNumber >= LevelDefinitions.All.Count)
                {
                    CampaignCompleted = true;
                    CommitRunToRecords(true);
                    ClearContinue();
                }
                else if (Mode == BreakoutMode.Hardcore && LevelNumber >= LevelDefinitions.All.Count)
                {
                    CampaignCompleted = true;
                    CommitRunToRecords(true);
                    ClearContinue();
                }
                Screen = BreakoutScreen.Victory;
                ClearContinue();
                PlayCue("sfx_level_complete.wav");
                SaveProgress();
                return;
            }
            if (Mode == BreakoutMode.TimeAttack)
            {
                AddBonusScore(150);
                TimeRemaining = Math.Min(TimeAttackDuration, TimeRemaining + 8f);
                AdvanceGeneratedWave(150, true);
                ShowBanner("WAVE CLEAR  +8s  +150", 1.8f);
                PlayCue("sfx_level_complete.wav");
                return;
            }
            // Survival / Endless: advance to a fresh generated wave.
            int waveBonus = 120 + LevelNumber * 20;
            AddBonusScore(waveBonus);
            AdvanceGeneratedWave(0, false);
            ShowBanner("WAVE " + WaveCounter + " CLEAR  +" + waveBonus, 1.7f);
            PlayCue("sfx_level_complete.wav");
        }

        /// <summary>
        /// Challenges the succeeded
        /// </summary>
        /// <returns>The bool</returns>
        private bool ChallengeSucceeded()
        {
            if (ActiveChallenge == null) return true;
            if (ActiveChallenge.NoLifeLoss && LifeLostInRun) return false;
            if (ActiveChallenge.MaxTime > 0f && LevelTime > ActiveChallenge.MaxTime) return false;
            if (ActiveChallenge.MaxLaunches > 0 && Launches > ActiveChallenge.MaxLaunches) return false;
            if (ActiveChallenge.MinScore > 0 && Score < ActiveChallenge.MinScore) return false;
            return true;
        }

        /// <summary>
        /// Advances the generated wave using the specified bonus points
        /// </summary>
        /// <param name="bonusPoints">The bonus points</param>
        /// <param name="timeAttack">The time attack</param>
        private void AdvanceGeneratedWave(int bonusPoints, bool timeAttack)
        {
            WaveCounter++;
            LevelNumber++;
            LevelIndex = WaveCounter;
            TimeAttackComplete = false;
            int keepLives = Lives;
            double keepScore = Score;
            float keepElapsed = ElapsedTime;
            if (bonusPoints > 0 && Mode != BreakoutMode.TimeAttack) AddBonusScore(bonusPoints);
            LevelDefinition next = LevelDefinitions.GenerateWave(WaveCounter, WaveSeed, Mode == BreakoutMode.Survival);
            LoadLevel(next, LevelNumber, LevelIndex, true);
            Lives = keepLives;
            Score = keepScore;
            LevelScore = 0;
            ElapsedTime = keepElapsed;
            if (Mode == BreakoutMode.TimeAttack) TimeRemaining = Math.Max(TimeRemaining, 4f);
            Screen = BreakoutScreen.Playing;
            SaveContinue();
        }

        /// <summary>
        /// Fails the challenge using the specified reason
        /// </summary>
        /// <param name="reason">The reason</param>
        private void FailChallenge(string reason)
        {
            ChallengeFailed = true;
            ChallengePassed = false;
            ShowBanner(reason, 2.5f);
            EndRun(false, "CHALLENGE FAILED");
        }

        /// <summary>
        /// Nexts the level after victory
        /// </summary>
        public void NextLevelAfterVictory()
        {
            if (Screen != BreakoutScreen.Victory) return;
            if (Mode == BreakoutMode.Challenge)
            {
                Screen = BreakoutScreen.ChallengeSelect;
                return;
            }
            if (CampaignCompleted)
            {
                Screen = BreakoutScreen.MainMenu;
                return;
            }
            LevelNumber++;
            LevelIndex = Math.Min(LevelDefinitions.All.Count - 1, LevelNumber - 1);
            double keepScore = Score;
            int keepLives = Lives;
            float keepElapsed = ElapsedTime;
            LoadLevel(LevelDefinitions.Get(LevelNumber), LevelNumber, LevelIndex, true);
            Score = keepScore;
            Lives = keepLives;
            ElapsedTime = keepElapsed;
            LevelScore = 0;
            Screen = BreakoutScreen.Playing;
            PlayCue("sfx_launch.wav");
            SaveContinue();
        }

        /// <summary>
        /// Restarts the level
        /// </summary>
        public void RestartLevel()
        {
            if (Mode == BreakoutMode.Challenge && ActiveChallenge != null) { StartChallenge(ActiveChallenge.Id); return; }
            if (Mode == BreakoutMode.TimeAttack || Mode == BreakoutMode.Survival || Mode == BreakoutMode.Endless)
            {
                StartRun(Mode, 0);
                return;
            }
            StartRun(Mode, LevelIndex);
        }

        /// <summary>
        /// Loses the life
        /// </summary>
        public void LoseLife()
        {
            if (Screen != BreakoutScreen.Playing) return;
            Lives--;
            LifeLostInRun = true;
            Combo = 0;
            ClearTimedEffectsForLifeLoss();
            Drops.Clear();
            Lasers.Clear();
            PlayCue("sfx_life_lost.wav");
            EffectsSystem.SpawnSparkBurst(Particles, Paddle.X, FieldHeight - 20f, new ColorRgba(255, 86, 120), Settings.ParticlesEnabled, Rng, 18);
            if (ActiveChallenge != null && ActiveChallenge.NoLifeLoss)
            {
                FailChallenge("No life may be lost in this challenge.");
                return;
            }
            if (Lives <= 0)
            {
                Lives = 0;
                EndRun(false, "GAME OVER");
                return;
            }
            Balls.Clear();
            Paddle.Width = PaddleBaseWidth;
            _paddleWidthCurrent = PaddleBaseWidth;
            SpawnStuckBall(0f);
            RecomputeDesiredBallSpeed();
            ShowBanner("LIFE LOST  -  " + Lives + " LEFT", 1.6f);
        }

        /// <summary>
        /// Clears the timed effects for life loss
        /// </summary>
        private void ClearTimedEffectsForLifeLoss()
        {
            PowerUpTimers.Clear();
            _paddleWidthCurrent = PaddleBaseWidth;
            RecomputeDesiredBallSpeed();
        }

        /// <summary>
        /// Ends the run using the specified won
        /// </summary>
        /// <param name="won">The won</param>
        /// <param name="title">The title</param>
        private void EndRun(bool won, string title)
        {
            if (Screen != BreakoutScreen.Playing) return;
            LastRunScore = (float)Score;
            CommitRunToRecords(won);
            Screen = BreakoutScreen.GameOver;
            ShowBanner(title, 4f);
            PlayCue(won ? "sfx_level_complete.wav" : "sfx_game_over.wav");
            if (LastRunNewRecord) PlayCue("sfx_record.wav");
            ClearContinue();
            SaveProgress();
        }

        /// <summary>
        /// Commits the run to records using the specified won
        /// </summary>
        /// <param name="won">The won</param>
        private void CommitRunToRecords(bool won)
        {
            if (RunRecordsCommitted) return;
            RunRecordsCommitted = true;
            Records.RunsPlayed++;
            Records.TotalPlayTime += ElapsedTime;
            Records.TotalBlocksDestroyed += BlocksDestroyed;
            Records.MaxCombo = Math.Max(Records.MaxCombo, MaxCombo);
            Records.BestLevel = Math.Max(Records.BestLevel, Math.Min(LevelDefinitions.All.Count, Math.Max(1, LevelNumber)));
            if (Score > Records.HighScore) Records.HighScore = (int)Score;
            LastRunNewRecord = Score > _highScoreAtRunStart;
            Records.BestLevel = Math.Max(Records.BestLevel, Math.Min(LevelDefinitions.All.Count, Math.Max(1, LevelNumber)));
            if (won) Records.GamesWon++; else Records.GamesLost++;
            SaveProgress();
        }

        /// <summary>
        /// Clears the continue
        /// </summary>
        private void ClearContinue()
        {
            Save.ContinueRun = null;
        }

        /// <summary>
        /// Captures the snapshot
        /// </summary>
        /// <returns>The snap</returns>
        public BreakoutRunSnapshot CaptureSnapshot()
        {
            BreakoutRunSnapshot snap = new BreakoutRunSnapshot
            {
                Mode = Mode, ChallengeId = ActiveChallenge != null ? ActiveChallenge.Id : string.Empty,
                LevelNumber = LevelNumber, LevelIndex = LevelIndex, GeneratedSeed = WaveSeed, GeneratedWave = WaveCounter,
                Score = Score, Lives = Lives, Combo = Combo, BlocksDestroyed = BlocksDestroyed, Launches = Launches,
                ElapsedTime = ElapsedTime, LevelTime = LevelTime, TimeRemaining = TimeRemaining, SurvivalTimer = SurvivalTimer,
                PaddleX = Paddle.X, LevelInitialSpeed = CurrentLevel.InitialSpeed, LevelName = CurrentLevel.Name,
                LevelFormation = CurrentLevel.Formation, LevelPalette = CurrentLevel.PaletteName,
                LevelBackground = CurrentLevel.BackgroundStyle, LevelHint = CurrentLevel.Hint
            };
            foreach (Block b in Blocks)
            {
                snap.Blocks.Add(new Block
                {
                    Id = b.Id, Type = b.Type, X = b.X, Y = b.Y, Width = b.Width, Height = b.Height,
                    Hp = b.Hp, MaxHp = b.MaxHp, Alive = b.Alive, BaseScore = b.BaseScore,
                    GridRow = b.GridRow, GridCol = b.GridCol, RegenTimer = b.RegenTimer, RegenInterval = b.RegenInterval,
                    ColorPhase = b.ColorPhase, ColorTimer = b.ColorTimer, DestroyAnim = b.DestroyAnim
                });
            }
            foreach (KeyValuePair<PowerUpType, float> pair in PowerUpTimers) snap.Effects[pair.Key] = pair.Value;
            return snap;
        }

        /// <summary>
        /// Saves the continue
        /// </summary>
        /// <returns>The bool</returns>
        public bool SaveContinue()
        {
            if (Screen != BreakoutScreen.Playing && Screen != BreakoutScreen.Paused) return false;
            Save.ContinueRun = CaptureSnapshot();
            return SaveProgress();
        }

        /// <summary>
        /// Pauses this instance
        /// </summary>
        public void Pause()
        {
            if (Screen != BreakoutScreen.Playing) return;
            Screen = BreakoutScreen.Paused;
            SaveContinue();
        }

        /// <summary>
        /// Resumes this instance
        /// </summary>
        public void Resume()
        {
            if (Screen == BreakoutScreen.Paused) Screen = BreakoutScreen.Playing;
        }

        /// <summary>
        /// Saves the and return to menu
        /// </summary>
        public void SaveAndReturnToMenu()
        {
            if (Screen == BreakoutScreen.Playing || Screen == BreakoutScreen.Paused) SaveContinue();
            Screen = BreakoutScreen.MainMenu;
        }

        /// <summary>
        /// Continues the run
        /// </summary>
        /// <returns>The bool</returns>
        public bool ContinueRun()
        {
            BreakoutRunSnapshot snap = Save.ContinueRun;
            if (snap == null) return false;
            Mode = snap.Mode;
            ActiveChallenge = Mode == BreakoutMode.Challenge ? ChallengeDefinitions.Get(snap.ChallengeId) : null;
            LevelNumber = Math.Max(1, snap.LevelNumber);
            LevelIndex = snap.LevelIndex;
            WaveSeed = snap.GeneratedSeed;
            WaveCounter = snap.GeneratedWave;
            Rng = new Random(WaveSeed + 77);
            LevelDefinition level;
            if (Mode == BreakoutMode.Endless || Mode == BreakoutMode.Survival)
                level = LevelDefinitions.GenerateWave(Math.Max(1, WaveCounter), WaveSeed, Mode == BreakoutMode.Survival);
            else level = LevelDefinitions.Get(LevelNumber);
            CurrentLevel = level;
            Blocks.Clear();
            if (snap.Blocks.Count > 0) Blocks.AddRange(snap.Blocks);
            else Blocks.AddRange(LevelDefinitions.CreateBlocks(level));
            Obstacles.Clear();
            Obstacles.AddRange(LevelDefinitions.CreateObstacles(level));
            Drops.Clear(); Lasers.Clear(); Particles.Clear(); FloatingTexts.Clear(); Balls.Clear();
            PowerUpTimers.Clear();
            foreach (KeyValuePair<PowerUpType, float> pair in snap.Effects) PowerUpTimers[pair.Key] = pair.Value;
            Score = snap.Score; Lives = snap.Lives; Combo = snap.Combo; BlocksDestroyed = snap.BlocksDestroyed;
            Launches = snap.Launches; ElapsedTime = snap.ElapsedTime; LevelTime = snap.LevelTime;
            TimeRemaining = snap.TimeRemaining; SurvivalTimer = snap.SurvivalTimer;
            LevelScore = 0; LevelBlocksDestroyed = 0; LevelLaunches = 0;
            LevelCleared = false; ChallengePassed = false; ChallengeFailed = false; CampaignCompleted = false;
            TimeAttackComplete = false; RunRecordsCommitted = false; LifeLostInRun = false;
            Paddle.X = Math.Max(40f, Math.Min(FieldWidth - 40f, snap.PaddleX));
            Paddle.Velocity = 0f;
            _paddleWidthCurrent = PaddleBaseWidth;
            Paddle.Width = PaddleBaseWidth;
            _desiredBallSpeed = Math.Max(MinBallSpeed, Math.Min(MaxBallSpeed, snap.LevelInitialSpeed > 1f ? snap.LevelInitialSpeed : level.InitialSpeed));
            SpawnStuckBall(0f);
            _accumulator = 0f;
            _laserCooldown = 0f;
            Screen = BreakoutScreen.Playing;
            ShowBanner("CONTINUE  -  " + level.Name, 1.8f);
            return true;
        }

        /// <summary>
        /// Deletes the continue
        /// </summary>
        public void DeleteContinue()
        {
            ClearContinue();
            SaveProgress();
        }

        /// <summary>
        /// Updates the blocks using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateBlocks(float dt)
        {
            for (int i = Blocks.Count - 1; i >= 0; i--)
            {
                Block b = Blocks[i];
                if (b.SpawnDelay > 0f) b.SpawnDelay = Math.Max(0f, b.SpawnDelay - dt);
                if (b.HitFlash > 0f) b.HitFlash = Math.Max(0f, b.HitFlash - dt * 5f);
                if (b.ShakeTimer > 0f) b.ShakeTimer = Math.Max(0f, b.ShakeTimer - dt);
                if (!b.Alive)
                {
                    b.DestroyAnim -= dt;
                    if (b.DestroyAnim <= 0f) Blocks.RemoveAt(i);
                    continue;
                }
                if (b.Type == BlockType.Regenerative && b.Hp > 0 && b.Hp < b.MaxHp)
                {
                    b.RegenTimer += dt;
                    if (b.RegenTimer >= b.RegenInterval)
                    {
                        b.RegenTimer = 0f;
                        b.Hp++;
                        b.HitFlash = 0.5f;
                        FloatingTexts.Add(new FloatingText
                        {
                            X = b.CenterX, Y = b.CenterY, Life = 0.7f, MaxLife = 0.7f, Text = "REGEN",
                            Color = new ColorRgba(112, 240, 156), Scale = 0.82f
                        });
                    }
                }
                if (b.Type == BlockType.Multicolor)
                {
                    b.ColorTimer += dt;
                    if (b.ColorTimer >= 1.0f)
                    {
                        b.ColorTimer = 0f;
                        b.ColorPhase = (b.ColorPhase + 1) % 6;
                    }
                }
            }
        }

        /// <summary>
        /// Updates the obstacles using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateObstacles(float dt)
        {
            foreach (Obstacle ob in Obstacles)
            {
                ob.Phase += dt;
                ob.Pulse += dt * 4f;
                if (ob.Type == ObstacleType.RotatingBarrier)
                {
                    ob.Angle += ob.AngleSpeed * dt;
                }
                else if (ob.Type == ObstacleType.MovingBarrier || ob.Type == ObstacleType.SlidingBlock)
                {
                    float wave = (float)Math.Sin(ob.Phase * ob.MoveSpeed / 90f) * ob.MoveRange * 0.5f;
                    ob.X = ob.BaseX + ob.MoveAxisX * wave;
                    ob.Y = ob.BaseY + ob.MoveAxisY * wave;
                    ob.X = Math.Max(8f, Math.Min(FieldWidth - ob.Width - 8f, ob.X));
                    ob.Y = Math.Max(8f, Math.Min(FieldHeight - ob.Height - 74f, ob.Y));
                }
            }
        }
    }
}
