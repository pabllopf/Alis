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
    public sealed partial class BreakoutGame
    {
        public const float FieldWidth = 960f;
        public const float FieldHeight = 640f;
        public const float FixedStep = 1f / 120f;
        public const float MaxBallSpeed = 980f;
        public const float MinBallSpeed = 220f;
        public const float PaddleBaseWidth = 120f;
        public const float PaddleHeight = 14f;
        public const float PaddleY = FieldHeight - 38f;
        public const float MaxBounceAngleDegrees = 60f;
        public const float MinVerticalRatio = 0.18f;
        public const float SurvivalWaveInterval = 12f;
        public const float TimeAttackDuration = 120f;
        public const float ShieldY = FieldHeight - 8f;
        public const int MaxBalls = 8;

        public BreakoutScreen Screen { get; set; } = BreakoutScreen.MainMenu;
        public BreakoutMode Mode { get; private set; } = BreakoutMode.Classic;
        public ChallengeDefinition ActiveChallenge { get; private set; }
        public LevelDefinition CurrentLevel { get; private set; } = LevelDefinitions.Get(1);
        public int LevelNumber { get; private set; } = 1;
        public int LevelIndex { get; private set; }
        public int WaveCounter { get; private set; }
        public int WaveSeed { get; private set; } = 4242;
        public int Lives { get; private set; } = 3;
        public int Combo { get; private set; }
        public int MaxCombo { get; private set; }
        public int BlocksDestroyed { get; private set; }
        public int LevelBlocksDestroyed { get; private set; }
        public int Launches { get; private set; }
        public int LevelLaunches { get; private set; }
        public double Score { get; private set; }
        public double LevelScore { get; private set; }
        public float ElapsedTime { get; private set; }
        public float LevelTime { get; private set; }
        public float TimeRemaining { get; private set; }
        public float SurvivalTimer { get; private set; }
        public float ShakeAmount { get; private set; }
        public float LevelFlash { get; private set; }
        public int LastLevelBonus { get; private set; }
        public int LastLevelScore { get; private set; }
        public bool ChallengePassed { get; private set; }
        public bool ChallengeFailed { get; private set; }
        public bool CampaignCompleted { get; private set; }
        public bool TimeAttackComplete { get; private set; }
        public bool LastRunNewRecord { get; private set; }
        public float LastRunScore { get; private set; }
        public string BannerText { get; private set; } = string.Empty;
        public float BannerTimer { get; private set; }
        public string LastStatus { get; private set; } = string.Empty;
        public bool RunRecordsCommitted { get; private set; }
        public bool LevelCleared { get; private set; }
        public bool LifeLostInRun { get; private set; }
        public bool ShowHitboxes { get; set; }

        public readonly Paddle Paddle = new Paddle();
        public readonly List<Block> Blocks = new List<Block>();
        public readonly List<Ball> Balls = new List<Ball>();
        public readonly List<Obstacle> Obstacles = new List<Obstacle>();
        public readonly List<PowerUpDrop> Drops = new List<PowerUpDrop>();
        public readonly List<LaserShot> Lasers = new List<LaserShot>();
        public readonly List<Particle> Particles = new List<Particle>();
        public readonly List<FloatingText> FloatingTexts = new List<FloatingText>();
        public readonly Dictionary<PowerUpType, float> PowerUpTimers = new Dictionary<PowerUpType, float>();
        public readonly List<string> SoundCues = new List<string>();
        public readonly BreakoutSaveData Save = new BreakoutSaveData();
        public string SaveDirectory { get; set; } = string.Empty;
        public string LastSaveError { get; private set; } = string.Empty;

        public Random Rng { get; private set; } = new Random(1337);
        private float _accumulator;
        private float _laserCooldown;
        private float _paddleWidthCurrent = PaddleBaseWidth;
        private float _desiredBallSpeed = 350f;
        private float _shieldFlash;
        private bool _inputLeft;
        private bool _inputRight;
        private bool _mouseActive;
        private float _mouseTargetX;
        private int _highScoreAtRunStart;

        public BreakoutSettings Settings => Save.Settings;
        public BreakoutRecords Records => Save.Records;
        public bool HasContinue => Save.ContinueRun != null;
        public float ShieldStrength => HasEffect(PowerUpType.Shield) ? 1f - Math.Max(0f, Math.Min(1f, _shieldFlash)) : 0f;
        public int ComboMultiplier => Math.Max(1, Math.Min(5, 1 + Combo / 3));
        public float ModeScoreMultiplier => Mode == BreakoutMode.Hardcore ? 2f : 1f;
        public float PaddleSpeed => Settings.PaddleSpeed;
        public float LaserCooldownRemaining => _laserCooldown;
        public float DesiredBallSpeed => _desiredBallSpeed;

        public BreakoutGame(string saveDirectory = null)
        {
            SaveDirectory = string.IsNullOrWhiteSpace(saveDirectory) ? BreakoutSaveSystem.GetDefaultDirectory() : saveDirectory;
            LoadSave();
        }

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

        public bool SaveProgress()
        {
            bool ok = BreakoutSaveSystem.Save(SaveDirectory, Save, out string error);
            if (!ok) LastSaveError = error;
            return ok;
        }

        public bool DeleteSave()
        {
            return BreakoutSaveSystem.Delete(SaveDirectory, out _);
        }

        public void PlayCue(string cue)
        {
            if (string.IsNullOrEmpty(cue)) return;
            SoundCues.Add(cue);
            if (SoundCues.Count > 24) SoundCues.RemoveAt(0);
        }

        public void DrainSoundCues(List<string> target)
        {
            if (target == null) return;
            target.AddRange(SoundCues);
            SoundCues.Clear();
        }

        public void ShowBanner(string text, float seconds = 2.4f)
        {
            BannerText = text ?? string.Empty;
            BannerTimer = seconds;
        }

        public void ReturnToMenu()
        {
            Screen = BreakoutScreen.MainMenu;
        }

        public void StartClassic()
        {
            StartRun(BreakoutMode.Classic, 0);
        }

        public void StartLevel(int oneBasedLevel)
        {
            StartRun(BreakoutMode.Classic, Math.Max(0, Math.Min(LevelDefinitions.All.Count - 1, oneBasedLevel - 1)));
        }

        public void StartMode(BreakoutMode mode)
        {
            if (mode == BreakoutMode.Challenge) { Screen = BreakoutScreen.ChallengeSelect; return; }
            StartRun(mode, 0);
        }

        public void StartChallenge(string challengeId)
        {
            ChallengeDefinition def = ChallengeDefinitions.Get(challengeId);
            StartRun(BreakoutMode.Challenge, Math.Max(0, def.LevelNumber - 1), def.Id);
        }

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

        private void SpawnStuckBall(float offset)
        {
            Ball b = new Ball
            {
                X = Paddle.X + offset, Y = Paddle.Top - 9f, Radius = 8f, State = BallState.Stuck, StuckOffset = offset,
                VX = 0f, VY = 0f, PortalCooldown = 0f
            };
            Balls.Add(b);
        }

        public void SetPaddleControl(bool left, bool right)
        {
            _inputLeft = left;
            _inputRight = right;
            if (left || right) _mouseActive = false;
        }

        public void SetPaddleMouse(float mouseFieldX, bool active)
        {
            _mouseTargetX = mouseFieldX;
            _mouseActive = active && Settings.UseMouse;
        }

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

        private float ComputeTargetPaddleWidth()
        {
            float width = PaddleBaseWidth;
            if (HasEffect(PowerUpType.Expand)) width *= 1.55f;
            else if (HasEffect(PowerUpType.Shrink)) width *= 0.68f;
            return Math.Max(48f, Math.Min(FieldWidth - 60f, width));
        }

        private static float MoveTowards(float current, float target, float maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta) return target;
            return current + Math.Sign(target - current) * maxDelta;
        }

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

        public float BaseBallSpeedForLevel()
        {
            float s = CurrentLevel.InitialSpeed;
            if (Mode == BreakoutMode.Hardcore) s *= 1.25f;
            return s;
        }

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

        public bool HasEffect(PowerUpType type) => PowerUpTimers.ContainsKey(type) && PowerUpTimers[type] > 0f;

        public float EffectRemaining(PowerUpType type) => PowerUpTimers.TryGetValue(type, out float value) ? Math.Max(0f, value) : 0f;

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

        public void SpawnDrop(float x, float y, PowerUpType type)
        {
            Drops.Add(new PowerUpDrop
            {
                Type = type, X = Math.Max(24f, Math.Min(FieldWidth - 24f, x)), Y = y,
                VY = 135f, Spin = (float)(Rng.NextDouble() * 6.28), Life = 18f, Active = true
            });
        }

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

        public int AddScore(int basePoints)
        {
            int points = (int)Math.Round(Math.Max(0, basePoints) * ComboMultiplier * ModeScoreMultiplier);
            Score += points;
            LevelScore += points;
            UpdateHighScoreLive();
            return points;
        }

        private void UpdateHighScoreLive()
        {
            if (Score > Records.HighScore) Records.HighScore = (int)Score;
        }

        public void AddBonusScore(int points)
        {
            Score += points;
            LevelScore += points;
            UpdateHighScoreLive();
        }

        public bool HasDestructibleBlocks()
        {
            for (int i = 0; i < Blocks.Count; i++)
            {
                Block b = Blocks[i];
                if (b.Alive && b.Type != BlockType.Indestructible) return true;
            }
            return false;
        }

        public int CountBlocks(BlockType type)
        {
            int n = 0;
            for (int i = 0; i < Blocks.Count; i++) if (Blocks[i].Alive && Blocks[i].Type == type) n++;
            return n;
        }

        public int AliveBlockCount()
        {
            int n = 0;
            for (int i = 0; i < Blocks.Count; i++) if (Blocks[i].Alive) n++;
            return n;
        }

        private void CheckLevelCompletion()
        {
            if (LevelCleared || HasDestructibleBlocks()) return;
            LevelCleared = true;
            HandleLevelCleared();
        }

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

        private bool ChallengeSucceeded()
        {
            if (ActiveChallenge == null) return true;
            if (ActiveChallenge.NoLifeLoss && LifeLostInRun) return false;
            if (ActiveChallenge.MaxTime > 0f && LevelTime > ActiveChallenge.MaxTime) return false;
            if (ActiveChallenge.MaxLaunches > 0 && Launches > ActiveChallenge.MaxLaunches) return false;
            if (ActiveChallenge.MinScore > 0 && Score < ActiveChallenge.MinScore) return false;
            return true;
        }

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

        private void FailChallenge(string reason)
        {
            ChallengeFailed = true;
            ChallengePassed = false;
            ShowBanner(reason, 2.5f);
            EndRun(false, "CHALLENGE FAILED");
        }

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

        private void ClearTimedEffectsForLifeLoss()
        {
            PowerUpTimers.Clear();
            _paddleWidthCurrent = PaddleBaseWidth;
            RecomputeDesiredBallSpeed();
        }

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

        private void ClearContinue()
        {
            Save.ContinueRun = null;
        }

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

        public bool SaveContinue()
        {
            if (Screen != BreakoutScreen.Playing && Screen != BreakoutScreen.Paused) return false;
            Save.ContinueRun = CaptureSnapshot();
            return SaveProgress();
        }

        public void Pause()
        {
            if (Screen != BreakoutScreen.Playing) return;
            Screen = BreakoutScreen.Paused;
            SaveContinue();
        }

        public void Resume()
        {
            if (Screen == BreakoutScreen.Paused) Screen = BreakoutScreen.Playing;
        }

        public void SaveAndReturnToMenu()
        {
            if (Screen == BreakoutScreen.Playing || Screen == BreakoutScreen.Paused) SaveContinue();
            Screen = BreakoutScreen.MainMenu;
        }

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

        public void DeleteContinue()
        {
            ClearContinue();
            SaveProgress();
        }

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
