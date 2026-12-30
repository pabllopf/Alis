// --------------------------------------------------------------------------
//  File:PoolDirector.cs
//  Alis: POOL LEGENDS - ImmediateModeGame director: lifecycle, input, match flow, career/tournament/training actions, audio, particles and persistence hand-off
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs.Components.Audio;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Input;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.PoolLegends
{
    /// <summary>
    /// The pool particle class
    /// </summary>
    internal sealed class PoolParticle
    {
        /// <summary>
        /// The vy
        /// </summary>
        public float X, Y, VX, VY;
        /// <summary>
        /// The size
        /// </summary>
        public float Life, MaxLife, Size;
        /// <summary>
        /// The color
        /// </summary>
        public Color Color;
        /// <summary>
        /// The image
        /// </summary>
        public string Image = "Props/particle_spark.bmp";
        /// <summary>
        /// The gravity
        /// </summary>
        public float Gravity;
    }

    /// <summary>
    /// The pool toast class
    /// </summary>
    internal sealed class PoolToast
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Text = string.Empty;
        /// <summary>
        /// The color
        /// </summary>
        public Color Color;
        /// <summary>
        /// The life
        /// </summary>
        public float Life;
        /// <summary>
        /// The max life
        /// </summary>
        public float MaxLife;
    }

    /// <summary>
    /// The pool director class
    /// </summary>
    /// <seealso cref="ImmediateModeGame"/>
    public sealed partial class PoolDirector : ImmediateModeGame
    {
        /// <summary>
        /// The design
        /// </summary>
        public const float DesignW = 1280f;
        /// <summary>
        /// The design
        /// </summary>
        public const float DesignH = 720f;

        /// <summary>
        /// The config
        /// </summary>
        private readonly PoolConfiguration _config;
        /// <summary>
        /// The game
        /// </summary>
        private readonly PoolGame _game;
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private readonly Dictionary<string, Image> _images = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The pool particle
        /// </summary>
        private readonly List<PoolParticle> _particles = new List<PoolParticle>();
        /// <summary>
        /// The pool toast
        /// </summary>
        private readonly List<PoolToast> _toasts = new List<PoolToast>();
        /// <summary>
        /// The console key
        /// </summary>
        private readonly HashSet<ConsoleKey> _keysDown = new HashSet<ConsoleKey>();
        /// <summary>
        /// The random
        /// </summary>
        private readonly Random _rng = new Random(20260501);

        /// <summary>
        /// The main menu
        /// </summary>
        private PoolScreen _screen = PoolScreen.MainMenu;
        /// <summary>
        /// The main menu
        /// </summary>
        private PoolScreen _optionsReturn = PoolScreen.MainMenu;
        /// <summary>
        /// The main menu
        /// </summary>
        private PoolScreen _loadReturn = PoolScreen.MainMenu;
        /// <summary>
        /// The quick match
        /// </summary>
        private PoolGameMode _selectedMode = PoolGameMode.QuickMatch;
        /// <summary>
        /// The eight ball
        /// </summary>
        private RulesMode _selectedRules = RulesMode.EightBall;
        /// <summary>
        /// The intermediate
        /// </summary>
        private AIDifficulty _selectedDifficulty = AIDifficulty.Intermediate;
        /// <summary>
        /// The player setup kind
        /// </summary>
        private int _playerSetupKind; // 0 solo vs AI, 1 local 2P, 2 cutthroat 3P
        /// <summary>
        /// The name
        /// </summary>
        private string _p1Name = "Player 1";
        /// <summary>
        /// The name
        /// </summary>
        private string _p2Name = "Player 2";
        /// <summary>
        /// The name
        /// </summary>
        private string _p3Name = "Rival";
        /// <summary>
        /// The editing name
        /// </summary>
        private int _editingName = -1;
        /// <summary>
        /// The eight ball
        /// </summary>
        private RulesConfig _draftConfig = RulesConfig.ForMode(RulesMode.EightBall);
        /// <summary>
        /// The mode card
        /// </summary>
        private int _modeCard;
        /// <summary>
        /// The training tab
        /// </summary>
        private int _trainingTab;
        /// <summary>
        /// The training selected
        /// </summary>
        private int _trainingSelected;
        /// <summary>
        /// The challenge selected
        /// </summary>
        private int _challengeSelected;
        /// <summary>
        /// The scenario selected
        /// </summary>
        private int _scenarioSelected;
        /// <summary>
        /// The custom tab
        /// </summary>
        private int _customTab;
        /// <summary>
        /// The custom selected
        /// </summary>
        private int _customSelected;
        /// <summary>
        /// The editor preset
        /// </summary>
        private int _editorPreset;
        /// <summary>
        /// The editor tool
        /// </summary>
        private int _editorTool;
        /// <summary>
        /// The editor add ball
        /// </summary>
        private int _editorAddBall = 3;
        /// <summary>
        /// The editor save slot
        /// </summary>
        private int _editorSaveSlot = 1;
        /// <summary>
        /// The editor dragging ball
        /// </summary>
        private int _editorDraggingBall = -1;
        /// <summary>
        /// The editor versus ai
        /// </summary>
        private bool _editorVersusAi;
        /// <summary>
        /// The tournament size
        /// </summary>
        private int _tournamentSize = 4;
        /// <summary>
        /// The eight ball
        /// </summary>
        private RulesMode _tournamentRules = RulesMode.EightBall;
        /// <summary>
        /// The intermediate
        /// </summary>
        private AIDifficulty _tournamentDifficulty = AIDifficulty.Intermediate;

        /// <summary>
        /// The paused
        /// </summary>
        private bool _paused;
        /// <summary>
        /// The match finished handled
        /// </summary>
        private bool _matchFinishedHandled;
        /// <summary>
        /// The training finished handled
        /// </summary>
        private bool _trainingFinishedHandled;
        /// <summary>
        /// The challenge finished handled
        /// </summary>
        private bool _challengeFinishedHandled;
        /// <summary>
        /// The result dismissed
        /// </summary>
        private bool _resultDismissed;
        /// <summary>
        /// The result won
        /// </summary>
        private bool _resultWon;
        /// <summary>
        /// The empty
        /// </summary>
        private string _resultTitle = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private string _lastRewardMessage = string.Empty;
        /// <summary>
        /// The last summary
        /// </summary>
        private MatchSummary _lastSummary;
        /// <summary>
        /// The last tournament report
        /// </summary>
        private TournamentReport _lastTournamentReport;
        /// <summary>
        /// The empty
        /// </summary>
        private string _lastCareerSummary = string.Empty;
        /// <summary>
        /// The last history count
        /// </summary>
        private int _lastHistoryCount;
        /// <summary>
        /// The pending table click
        /// </summary>
        private bool _pendingTableClick;
        /// <summary>
        /// The pending click
        /// </summary>
        private float _pendingClickX, _pendingClickY;
        /// <summary>
        /// The was ai preparing
        /// </summary>
        private bool _wasAiPreparing;

        /// <summary>
        /// The time
        /// </summary>
        private float _time;
        /// <summary>
        /// The screen fade
        /// </summary>
        private float _screenFade = 1f;
        /// <summary>
        /// The frame time smoothed
        /// </summary>
        private float _frameTimeSmoothed = 1f / 60f;
        /// <summary>
        /// The last mouse
        /// </summary>
        private float _mouseX, _mouseY, _lastMouseX, _lastMouseY;
        /// <summary>
        /// The mouse moved
        /// </summary>
        private bool _mouseValid, _mouseMoved;
        /// <summary>
        /// The right down
        /// </summary>
        private bool _leftPressed, _leftDown, _rightPressed, _rightDown;
        /// <summary>
        /// The shake
        /// </summary>
        private float _shakeTime, _shakeAmount, _shakeX, _shakeY;
        /// <summary>
        /// The empty
        /// </summary>
        private string _bannerText = string.Empty;
        /// <summary>
        /// The color
        /// </summary>
        private Color _bannerColor = new Color(255, 210, 110, 255);
        /// <summary>
        /// The banner timer
        /// </summary>
        private float _bannerTimer;
        /// <summary>
        /// The cached prediction
        /// </summary>
        private TrajectoryPrediction _cachedPrediction;
        /// <summary>
        /// The empty
        /// </summary>
        private string _predictionKey = string.Empty;

        /// <summary>
        /// The music
        /// </summary>
        private AudioSource _music;
        /// <summary>
        /// The music ready
        /// </summary>
        private bool _musicReady;
        /// <summary>
        /// The empty
        /// </summary>
        private string _musicTrack = string.Empty;
        /// <summary>
        /// The last music volume
        /// </summary>
        private float _lastMusicVolume = -1f;

        /// <summary>
        /// Gets the value of the configuration
        /// </summary>
        public PoolConfiguration Configuration => _config;
        /// <summary>
        /// Gets the value of the game
        /// </summary>
        public PoolGame Game => _game;
        /// <summary>
        /// Gets the value of the profile
        /// </summary>
        public PoolProfile Profile => _config.Profile;
        /// <summary>
        /// Gets the value of the settings
        /// </summary>
        public PoolSettings Settings => _config.Settings;
        /// <summary>
        /// Gets the value of the screen
        /// </summary>
        public PoolScreen Screen => _screen;
        /// <summary>
        /// Gets the value of the design width
        /// </summary>
        protected override float DesignWidth => DesignW;
        /// <summary>
        /// Gets the value of the design height
        /// </summary>
        protected override float DesignHeight => DesignH;

        /// <summary>
        /// Initializes a new instance of the <see cref="PoolDirector"/> class
        /// </summary>
        public PoolDirector() : this(null) { }

        /// <summary>
        /// Initializes a new instance of the <see cref="PoolDirector"/> class
        /// </summary>
        /// <param name="config">The config</param>
        public PoolDirector(PoolConfiguration config)
        {
            _config = config ?? new PoolConfiguration();
            _config.Settings.Sanitize();
            _config.Profile.EnsureDefaults();
            _game = new PoolGame(_config.Settings, _config.Profile);
            _p1Name = _config.Profile.PlayerName;
            _draftConfig = RulesConfig.ForMode(_selectedRules);
            RefreshThemeColors();
        }

        // ------------------------------------------------------------------
        //  Lifecycle, assets, audio, toasts and particles
        // ------------------------------------------------------------------

        /// <summary>
        /// Ons the game start
        /// </summary>
        protected override void OnGameStart()
        {
            _config.Settings.Sanitize();
            _game.Settings = _config.Settings;
            PoolSaveSystem.SaveSettings(_config.Directory, _config.Settings, out _);
            UpdateMusicTrack();
        }

        /// <summary>
        /// Ons the game exit
        /// </summary>
        protected override void OnGameExit()
        {
            try { _config.SaveSettings(); _config.SaveProfile(); } catch (Exception) { }
            try { if (_musicReady) _music.Stop(); } catch (Exception) { }
        }

        /// <summary>
        /// Gets the image using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <returns>The loaded</returns>
        private Image GetImage(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            if (_images.TryGetValue(name, out Image img)) return img;
            Image loaded = TryLoadImage(name);
            _images[name] = loaded;
            return loaded;
        }

        /// <summary>
        /// Sfxes the file
        /// </summary>
        /// <param name="file">The file</param>
        /// <param name="scale">The scale</param>
        private void Sfx(string file, float scale = 1f)
        {
            if (string.IsNullOrEmpty(file)) return;
            PoolSettings s = _config.Settings;
            if (!s.SfxEnabled || s.SfxVolume <= 0 || s.MasterVolume <= 0) return;
            float volume = Math.Max(1f, Math.Min(100f, s.SfxVolume * (s.MasterVolume / 100f) * scale));
            try { PlaySound(file, volume); } catch (Exception) { }
        }

        /// <summary>
        /// Updates the music track
        /// </summary>
        private void UpdateMusicTrack()
        {
            string wanted = "Audio/music_menu.wav";
            if (_screen == PoolScreen.Game && (_game.TrainingActive || _game.ChallengeActive)) wanted = "Audio/music_practice.wav";
            else if (_screen == PoolScreen.Game) wanted = "Audio/music_match.wav";
            else if (_screen == PoolScreen.Tournaments || _screen == PoolScreen.Career) wanted = "Audio/music_tournament.wav";
            else if (_screen == PoolScreen.Training || _screen == PoolScreen.Editor) wanted = "Audio/music_practice.wav";
            PoolSettings s = _config.Settings;
            float target = s.MusicEnabled && s.MusicVolume > 0 && s.MasterVolume > 0 ? Math.Min(100f, s.MusicVolume * (s.MasterVolume / 100f)) * 0.28f : 0f;
            try
            {
                if (wanted != _musicTrack)
                {
                    if (_musicReady) { _music.Stop(); _musicReady = false; }
                    _musicTrack = wanted; _lastMusicVolume = -1f;
                    if (target > 0.1f) { _music = CreateAudioSource(wanted, true, target); _music.Play(); _musicReady = true; _lastMusicVolume = target; }
                }
                else if (_musicReady && Math.Abs(target - _lastMusicVolume) > 0.3f)
                {
                    if (target <= 0.1f) { _music.Stop(); _musicReady = false; _lastMusicVolume = target; }
                    else { _music.Volume = target; _lastMusicVolume = target; }
                }
                else if (!_musicReady && target > 0.1f)
                {
                    _music = CreateAudioSource(wanted, true, target); _music.Play(); _musicReady = true; _lastMusicVolume = target;
                }
            }
            catch (Exception) { }
        }

        /// <summary>
        /// Shows the toast using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="color">The color</param>
        /// <param name="life">The life</param>
        private void ShowToast(string text, Color color, float life = 3.4f)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            if (_toasts.Count > 0 && _toasts[_toasts.Count - 1].Text == text && _toasts[_toasts.Count - 1].Life > life * 0.5f) return;
            _toasts.Add(new PoolToast { Text = text, Color = color, Life = life, MaxLife = life });
            while (_toasts.Count > 6) _toasts.RemoveAt(0);
        }

        /// <summary>
        /// Shows the banner using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="color">The color</param>
        /// <param name="seconds">The seconds</param>
        private void ShowBanner(string text, Color color, float seconds = 2.4f)
        {
            _bannerText = text ?? string.Empty; _bannerColor = color; _bannerTimer = seconds;
        }

        /// <summary>
        /// Spawns the particle using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="vx">The vx</param>
        /// <param name="vy">The vy</param>
        /// <param name="life">The life</param>
        /// <param name="size">The size</param>
        /// <param name="color">The color</param>
        /// <param name="image">The image</param>
        /// <param name="gravity">The gravity</param>
        private void SpawnParticle(float x, float y, float vx, float vy, float life, float size, Color color, string image = "Props/particle_spark.bmp", float gravity = 0f)
        {
            if (!_config.Settings.Particles || _particles.Count >= 320) return;
            _particles.Add(new PoolParticle { X = x, Y = y, VX = vx, VY = vy, Life = life, MaxLife = life, Size = size, Color = color, Image = image, Gravity = gravity });
        }

        /// <summary>
        /// Spawns the burst using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="color">The color</param>
        /// <param name="count">The count</param>
        /// <param name="speed">The speed</param>
        /// <param name="image">The image</param>
        private void SpawnBurst(float x, float y, Color color, int count = 8, float speed = 90f, string image = "Props/particle_spark.bmp")
        {
            for (int i = 0; i < count; i++)
            {
                float a = (float)(_rng.NextDouble() * Math.PI * 2.0);
                float sp = speed * (0.35f + (float)_rng.NextDouble() * 0.8f);
                SpawnParticle(x, y, (float)Math.Cos(a) * sp, (float)Math.Sin(a) * sp, 0.28f + (float)_rng.NextDouble() * 0.28f, 4f + (float)_rng.NextDouble() * 4f, color, image, 90f);
            }
        }

        /// <summary>
        /// Updates the particles using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateParticles(float dt)
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                PoolParticle p = _particles[i];
                p.Life -= dt;
                if (p.Life <= 0f) { _particles.RemoveAt(i); continue; }
                p.VY += p.Gravity * dt; p.X += p.VX * dt; p.Y += p.VY * dt; p.VX *= 0.985f; p.VY *= 0.985f;
            }
        }

        /// <summary>
        /// Reads the pointer
        /// </summary>
        private void ReadPointer()
        {
            _lastMouseX = _mouseX; _lastMouseY = _mouseY;
            PointerState pointer = Context?.Pointer;
            _leftPressed = false; _leftDown = false; _rightPressed = false; _rightDown = false;
            if (pointer != null && pointer.HasData)
            {
                Vector2F logical = Viewport.ToLogical(pointer.X, pointer.Y);
                _mouseX = logical.X; _mouseY = logical.Y; _mouseValid = true;
                _leftPressed = pointer.WasPressed(PointerButton.Left);
                _leftDown = pointer.IsDown(PointerButton.Left);
                _rightPressed = pointer.WasPressed(PointerButton.Right);
                _rightDown = pointer.IsDown(PointerButton.Right);
            }
            else _mouseValid = false;
            _mouseMoved = _mouseValid && (Math.Abs(_mouseX - _lastMouseX) > 0.15f || Math.Abs(_mouseY - _lastMouseY) > 0.15f);
        }

        // ------------------------------------------------------------------
        //  Frame update
        // ------------------------------------------------------------------

        /// <summary>
        /// Updates the game using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        protected override void UpdateGame(float deltaTime)
        {
            _time += deltaTime;
            _frameTimeSmoothed = _frameTimeSmoothed * 0.92f + deltaTime * 0.08f;
            ReadPointer();
            if (_screenFade > 0f) _screenFade = Math.Max(0f, _screenFade - deltaTime * 3.2f);
            if (_bannerTimer > 0f) _bannerTimer = Math.Max(0f, _bannerTimer - deltaTime);
            for (int i = _toasts.Count - 1; i >= 0; i--) { _toasts[i].Life -= deltaTime; if (_toasts[i].Life <= 0f) _toasts.RemoveAt(i); }
            UpdateParticles(deltaTime);
            UpdateShake(deltaTime);
            if (_screen == PoolScreen.Game && _game.Physics != null && !_paused) UpdateGameplay(deltaTime);
            if ((_screen == PoolScreen.Game || _screen == PoolScreen.Editor) && _leftDown) { /* hover/drag handled while drawing */ }
            UpdateMusicTrack();
        }

        /// <summary>
        /// Updates the shake using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateShake(float dt)
        {
            if (_shakeTime > 0f)
            {
                _shakeTime = Math.Max(0f, _shakeTime - dt);
                float k = _shakeTime > 0f ? _shakeAmount * (_shakeTime / 0.22f) : 0f;
                _shakeX = (float)(_rng.NextDouble() * 2.0 - 1.0) * k;
                _shakeY = (float)(_rng.NextDouble() * 2.0 - 1.0) * k;
                if (_shakeTime <= 0f) { _shakeX = 0f; _shakeY = 0f; _shakeAmount = 0f; }
            }
        }

        /// <summary>
        /// Adds the shake using the specified amount
        /// </summary>
        /// <param name="amount">The amount</param>
        private void AddShake(float amount)
        {
            if (!_config.Settings.ScreenShake) return;
            _shakeAmount = Math.Max(_shakeAmount, Math.Min(7f, amount)); _shakeTime = 0.22f;
        }

        /// <summary>
        /// Updates the gameplay using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateGameplay(float dt)
        {
            if (_game.Match == null) return;
            if (_game.IsShotInProgress) _pendingTableClick = false;
            bool humanCanAct = !_game.Match.GameOver && !_game.IsAiTurn && !_game.IsShotInProgress && !IsResultOverlayVisible();
            if (!_paused)
            {
                if (humanCanAct)
                {
                    PoolTable table = _game.Physics.Table;
                    if (_mouseMoved && _mouseValid && !_game.IsBallInHand && !_game.PracticeFreeMode && InTableArea(_mouseX, _mouseY))
                    {
                        TableLayout layout = GetTableLayout();
                        _game.AimAt(layout.WorldX(_mouseX), layout.WorldY(_mouseY));
                    }
                    float aimDir = 0f;
                    if (_keysDown.Contains(ConsoleKey.LeftArrow) || _keysDown.Contains(ConsoleKey.A)) aimDir -= 1f;
                    if (_keysDown.Contains(ConsoleKey.RightArrow) || _keysDown.Contains(ConsoleKey.D)) aimDir += 1f;
                    if (Math.Abs(aimDir) > 0f) _game.RotateAim(aimDir * _config.Settings.KeyAimSpeed * dt);
                    float powerDir = 0f;
                    if (_keysDown.Contains(ConsoleKey.W) || _keysDown.Contains(ConsoleKey.UpArrow)) powerDir += 1f;
                    if (_keysDown.Contains(ConsoleKey.S) || _keysDown.Contains(ConsoleKey.DownArrow)) powerDir -= 1f;
                    if (_config.Settings.InvertPowerKeys) powerDir = -powerDir;
                    if (Math.Abs(powerDir) > 0f) _game.AdjustPower(powerDir * 0.12f * _config.Settings.PowerStep * dt);
                    float sideDir = 0f;
                    if (_keysDown.Contains(ConsoleKey.Q)) sideDir -= 1f;
                    if (_keysDown.Contains(ConsoleKey.E)) sideDir += 1f;
                    if (Math.Abs(sideDir) > 0f) _game.SetSpin(_game.SideSpin + sideDir * 0.9f * dt, _game.TopSpin, _game.Masse);
                    float topDir = 0f;
                    if (_keysDown.Contains(ConsoleKey.R)) topDir += 1f;
                    if (_keysDown.Contains(ConsoleKey.F)) topDir -= 1f;
                    if (Math.Abs(topDir) > 0f) _game.SetSpin(_game.SideSpin, _game.TopSpin + topDir * 0.9f * dt, _game.Masse);
                    float masseDir = 0f;
                    if (_keysDown.Contains(ConsoleKey.Z)) masseDir -= 1f;
                    if (_keysDown.Contains(ConsoleKey.X)) masseDir += 1f;
                    if (Math.Abs(masseDir) > 0f) _game.SetSpin(_game.SideSpin, _game.TopSpin, _game.Masse + masseDir * 0.8f * dt);
                }
                _game.Update(dt);
                if (_game.AiPreparing && !_wasAiPreparing) Sfx("Audio/cue_prepare.wav", 0.4f);
                _wasAiPreparing = _game.AiPreparing;
                ProcessGameEvents();
                HandleResultDetection();
                AutoSaveAfterShot();
                if (humanCanAct && !_game.Match.GameOver && !IsResultOverlayVisible())
                {
                    if (_rightPressed && _mouseValid && InTableArea(_mouseX, _mouseY) && _game.PracticeFreeMode)
                    {
                        TableLayout layout = GetTableLayout();
                        if (_game.PlaceCueBall(layout.WorldX(_mouseX), layout.WorldY(_mouseY))) { Sfx("Audio/ball_place.wav", 0.55f); }
                    }
                    if (_leftPressed && _mouseValid && InTableArea(_mouseX, _mouseY))
                    {
                        _pendingTableClick = true; _pendingClickX = _mouseX; _pendingClickY = _mouseY;
                    }
                    else _pendingTableClick = false;
                }
                else _pendingTableClick = false;
            }
            else _pendingTableClick = false;
        }

        /// <summary>
        /// Ins the table area using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        private bool InTableArea(float x, float y) => x >= 14f && x <= 1018f && y >= 74f && y <= 656f;

        /// <summary>
        /// Ises the result overlay visible
        /// </summary>
        /// <returns>The bool</returns>
        public bool IsResultOverlayVisible()
        {
            if (_resultDismissed) return false;
            return (_matchFinishedHandled && _game.Match != null && _game.Match.GameOver) || (_game.TrainingActive && _trainingFinishedHandled) || (_game.ChallengeActive && _challengeFinishedHandled);
        }

        /// <summary>
        /// Processes the game events
        /// </summary>
        private void ProcessGameEvents()
        {
            List<PoolEvent> events = _game.DrainEvents();
            for (int i = 0; i < events.Count; i++)
            {
                PoolEvent ev = events[i];
                TableLayout layout = GetTableLayout();
                float sx = layout.X(ev.X), sy = layout.Y(ev.Y);
                switch (ev.Type)
                {
                    case PoolEventType.CueStrike:
                        Sfx("Audio/cue_hit.wav", 0.85f);
                        SpawnBurst(sx, sy, new Color(170, 214, 255, 180), 6, 55f, "Props/particle_chalk.bmp");
                        AddShake(1.2f + (float)Math.Min(2.5, ev.Value * 0.35));
                        break;
                    case PoolEventType.BallHit:
                        if (ev.Value > 0.22) { Sfx("Audio/ball_hit.wav", (float)Math.Min(1.0, 0.35 + ev.Value * 0.12)); SpawnBurst(sx, sy, new Color(255, 240, 200, 200), 4, 48f); }
                        if (ev.Value > 2.2) AddShake(0.8f + (float)Math.Min(2f, ev.Value * 0.15));
                        break;
                    case PoolEventType.Cushion:
                        if (ev.Value > 0.3) Sfx("Audio/cushion_hit.wav", (float)Math.Min(1.0, 0.3 + ev.Value * 0.09));
                        break;
                    case PoolEventType.Pocket:
                        Sfx("Audio/pocket_drop.wav", 0.85f);
                        SpawnBurst(sx, sy, new Color(255, 214, 120, 220), 12, 100f);
                        break;
                    case PoolEventType.Foul:
                        Sfx("Audio/foul.wav", 0.7f);
                        ShowToast(ev.Text, new Color(255, 128, 120, 255), 3.8f);
                        ShowBanner("FOUL", new Color(255, 128, 120, 255), 1.5f);
                        break;
                    case PoolEventType.TurnChange:
                        Sfx("Audio/turn_change.wav", 0.45f);
                        if (!_game.ChallengeActive && !_game.TrainingActive && !string.IsNullOrEmpty(ev.Text)) ShowToast(ev.Text, new Color(232, 240, 250, 255), 3.2f);
                        break;
                    case PoolEventType.Win:
                        Sfx("Audio/win.wav", 0.8f);
                        ShowBanner("VICTORY", new Color(150, 244, 172, 255), 2.6f);
                        ShowToast(ev.Text, new Color(150, 244, 172, 255), 4f);
                        break;
                    case PoolEventType.Lose:
                        Sfx("Audio/lose.wav", 0.75f);
                        ShowToast(ev.Text, new Color(255, 140, 132, 255), 4f);
                        break;
                    case PoolEventType.Challenge:
                        Sfx("Audio/challenge_pass.wav", 0.75f);
                        ShowToast(ev.Text, new Color(255, 220, 140, 255), 4f);
                        break;
                    case PoolEventType.BallPlace:
                        Sfx("Audio/ball_place.wav", 0.5f);
                        break;
                }
            }
        }

        /// <summary>
        /// Autoes the save after shot
        /// </summary>
        private void AutoSaveAfterShot()
        {
            if (_game.History == null) return;
            if (_game.History.Count != _lastHistoryCount)
            {
                _lastHistoryCount = _game.History.Count;
                if (!_game.TrainingActive && !_game.ChallengeActive && !_game.Match.GameOver)
                    PoolSaveSystem.SaveAutoMatch(_config.Directory, _game.CreateSnapshot(), out _);
            }
        }

        // ------------------------------------------------------------------
        //  Result handling and match summaries
        // ------------------------------------------------------------------

        /// <summary>
        /// Handles the result detection
        /// </summary>
        private void HandleResultDetection()
        {
            if (_game.Match != null && _game.Match.GameOver && !_matchFinishedHandled) HandleMatchFinished();
            if (_game.TrainingActive && _game.Training != null && (_game.Training.Completed || _game.Training.Failed) && !_trainingFinishedHandled) HandleTrainingFinished();
            if (_game.ChallengeActive && _game.Challenges != null && (_game.Challenges.Completed || _game.Challenges.Failed) && !_challengeFinishedHandled) HandleChallengeFinished();
        }

        /// <summary>
        /// Handles the match finished
        /// </summary>
        private void HandleMatchFinished()
        {
            _matchFinishedHandled = true;
            bool humanWon = _game.Match.WinnerIndex == 0;
            _resultWon = humanWon;
            _resultTitle = humanWon ? "VICTORY" : "DEFEAT";
            string opponent = _game.Match.Players.Count > 1 ? _game.Match.Players[1].Name : "Rival";
            PoolProfile profile = _config.Profile;
            profile.EnsureDefaults();
            _lastRewardMessage = string.Empty;
            if (_game.Setup.Mode == PoolGameMode.Career)
            {
                MatchSummary summary = _game.BuildSummary(humanWon, 0, 0, opponent);
                ProfileManager.RecordMatch(profile, summary);
                _lastSummary = summary;
                CareerStageDef stage = CareerManager.CompleteStage(profile, humanWon, out string careerMsg);
                _lastCareerSummary = careerMsg;
                _lastRewardMessage = careerMsg;
                if (profile.MatchHistory.Count > 0)
                {
                    MatchHistoryEntry last = profile.MatchHistory[profile.MatchHistory.Count - 1];
                    last.CoinsEarned = humanWon && stage != null ? stage.RewardCoins : 0;
                    last.RatingDelta = humanWon && stage != null ? stage.RewardRating : -15;
                }
                ShowBanner(humanWon ? "STAGE CLEARED" : "STAGE LOST", humanWon ? new Color(150, 244, 172, 255) : new Color(255, 140, 132, 255), 2.4f);
            }
            else if (_game.Setup.Mode == PoolGameMode.Tournament && profile.ActiveTournament != null)
            {
                MatchSummary summary = _game.BuildSummary(humanWon, 0, 0, opponent);
                ProfileManager.RecordMatch(profile, summary);
                _lastSummary = summary;
                TournamentReport report = TournamentManager.CompletePlayerMatch(profile, profile.ActiveTournament, humanWon);
                _lastTournamentReport = report;
                _lastRewardMessage = report.Message;
                if (profile.MatchHistory.Count > 0)
                {
                    MatchHistoryEntry last = profile.MatchHistory[profile.MatchHistory.Count - 1];
                    last.CoinsEarned = report.CoinsEarned; last.RatingDelta = report.RatingEarned;
                }
                if (report.PlayerChampion) Sfx("Audio/tournament_win.wav", 0.8f);
                ShowBanner(report.PlayerChampion ? "TOURNAMENT CHAMPION" : humanWon ? "MATCH WON" : "ELIMINATED", humanWon ? new Color(255, 220, 140, 255) : new Color(255, 140, 132, 255), 2.6f);
            }
            else
            {
                int coins = 0, rating = 0;
                if (_game.Setup.Mode == PoolGameMode.QuickMatch) { coins = humanWon ? 60 : 15; rating = humanWon ? 25 : -10; }
                else if (_game.Setup.Mode == PoolGameMode.LocalMultiplayer) { coins = humanWon ? 35 : 10; rating = humanWon ? 12 : -5; }
                else { coins = humanWon ? 20 : 5; rating = humanWon ? 8 : -3; }
                MatchSummary summary = _game.BuildSummary(humanWon, coins, rating, opponent);
                ProfileManager.RecordMatch(profile, summary);
                _lastSummary = summary;
                _lastRewardMessage = (humanWon ? "Victory" : "Defeat") + "  -  +" + coins + " coins, " + (rating >= 0 ? "+" : "") + rating + " rating";
                Sfx(humanWon ? "Audio/win.wav" : "Audio/lose.wav", 0.75f);
            }
            if (_game.Setup.Mode != PoolGameMode.Practice) PoolSaveSystem.SaveProfile(_config.Directory, profile, out _);
            _config.SaveSettings();
        }

        /// <summary>
        /// Handles the training finished
        /// </summary>
        private void HandleTrainingFinished()
        {
            _trainingFinishedHandled = true;
            TrainingManager t = _game.Training;
            _resultWon = t.Completed;
            _resultTitle = t.Completed ? "EXERCISE COMPLETE" : "EXERCISE FAILED";
            _lastRewardMessage = t.LastFeedback;
            _lastSummary = null;
            if (t.Completed)
            {
                Sfx("Audio/challenge_pass.wav", 0.8f);
                PoolProfile profile = _config.Profile; profile.EnsureDefaults();
                bool first = !profile.CompletedExercises.Contains(t.Current.Id);
                if (first) { profile.CompletedExercises.Add(t.Current.Id); profile.TrainingCompleted++; profile.Stats.TrainingCompleted++; }
                int prevScore = profile.ExerciseBestScores.TryGetValue(t.Current.Id, out int ps) ? ps : 0;
                if (t.Score > prevScore) profile.ExerciseBestScores[t.Current.Id] = t.Score;
                int prevStars = profile.ExerciseBestStars.TryGetValue(t.Current.Id, out int pst) ? pst : 0;
                if (t.BestStars > prevStars) profile.ExerciseBestStars[t.Current.Id] = t.BestStars;
                if (first) { profile.Coins += 60; profile.Rating += 10; }
                ProfileManager.CheckAchievements(profile);
                PoolSaveSystem.SaveProfile(_config.Directory, profile, out _);
                ShowBanner("EXERCISE COMPLETE", new Color(150, 244, 172, 255), 2.2f);
            }
            else
            {
                Sfx("Audio/lose.wav", 0.65f);
                ShowBanner("EXERCISE FAILED", new Color(255, 140, 132, 255), 2.2f);
            }
        }

        /// <summary>
        /// Handles the challenge finished
        /// </summary>
        private void HandleChallengeFinished()
        {
            _challengeFinishedHandled = true;
            ChallengeManager c = _game.Challenges;
            _resultWon = c.Completed;
            _resultTitle = c.Completed ? "CHALLENGE COMPLETE" : "CHALLENGE FAILED";
            _lastRewardMessage = c.LastFeedback;
            _lastSummary = null;
            if (c.Completed)
            {
                Sfx("Audio/challenge_pass.wav", 0.8f);
                PoolSaveSystem.SaveProfile(_config.Directory, _config.Profile, out _);
                ShowBanner("CHALLENGE COMPLETE", new Color(150, 244, 172, 255), 2.2f);
            }
            else
            {
                Sfx("Audio/lose.wav", 0.65f);
                ShowBanner("CHALLENGE FAILED", new Color(255, 140, 132, 255), 2.2f);
            }
        }

        // ------------------------------------------------------------------
        //  Navigation and match setup actions
        // ------------------------------------------------------------------

        /// <summary>
        /// Goes the to screen using the specified screen
        /// </summary>
        /// <param name="screen">The screen</param>
        private void GoToScreen(PoolScreen screen)
        {
            _screen = screen; _screenFade = 0.55f; _paused = false; _editingName = -1;
            Sfx("Audio/ui_button.wav", 0.35f);
        }

        /// <summary>
        /// Opens the options using the specified return to
        /// </summary>
        /// <param name="returnTo">The return to</param>
        private void OpenOptions(PoolScreen returnTo) { _optionsReturn = returnTo; GoToScreen(PoolScreen.Options); }
        /// <summary>
        /// Opens the load using the specified return to
        /// </summary>
        /// <param name="returnTo">The return to</param>
        private void OpenLoad(PoolScreen returnTo) { _loadReturn = returnTo; GoToScreen(PoolScreen.LoadGame); }

        /// <summary>
        /// Resets the round state
        /// </summary>
        private void ResetRoundState()
        {
            _paused = false; _matchFinishedHandled = false; _trainingFinishedHandled = false; _challengeFinishedHandled = false; _resultDismissed = false;
            _matchFinishedHandled = false; _lastSummary = null; _lastTournamentReport = null; _lastCareerSummary = string.Empty; _lastRewardMessage = string.Empty;
            _pendingTableClick = false; _cachedPrediction = null; _predictionKey = string.Empty; _lastHistoryCount = 0; _editorDraggingBall = -1;
            _lastMouseX = _mouseX; _lastMouseY = _mouseY; _wasAiPreparing = false;
            _draftConfig = _game.Setup.RuleConfig != null ? _game.Setup.RuleConfig.Clone() : RulesConfig.ForMode(_game.Setup.Rules);
        }

        /// <summary>
        /// Starts the configured match
        /// </summary>
        private void StartConfiguredMatch()
        {
            PoolProfile profile = _config.Profile; profile.EnsureDefaults();
            MatchSetup setup = new MatchSetup
            {
                Mode = _selectedMode, Rules = _selectedRules, Difficulty = _selectedDifficulty,
                Player1Name = string.IsNullOrWhiteSpace(_p1Name) ? "Player 1" : _p1Name, Player2Name = string.IsNullOrWhiteSpace(_p2Name) ? "Player 2" : _p2Name, Player3Name = string.IsNullOrWhiteSpace(_p3Name) ? "Rival" : _p3Name,
                Player1IsAI = false, RuleConfig = _draftConfig.Clone(), TableId = profile.SelectedTable, BallSetId = profile.SelectedBallSet, CueId = profile.SelectedCue,
                Seed = 20260501 + (int)(_time * 1000f)
            };
            bool local = _playerSetupKind == 1 || _selectedMode == PoolGameMode.LocalMultiplayer;
            setup.Player2IsAI = !local;
            if (setup.Rules == RulesMode.Cutthroat)
            {
                setup.Player2IsAI = local ? false : true;
                setup.RuleConfig = RulesConfig.ForMode(RulesMode.Cutthroat);
            }
            if (setup.Rules == RulesMode.FreePractice) setup.Mode = PoolGameMode.Practice;
            _game.NewMatch(setup, profile, _config.Settings);
            ResetRoundState();
            _screen = PoolScreen.Game;
            _lastHistoryCount = _game.History.Count;
            ShowBanner(PoolNames.RulesName(setup.Rules).ToUpperInvariant() + "  -  " + PoolNames.ModeName(setup.Mode).ToUpperInvariant(), new Color(255, 214, 120, 255), 2.2f);
        }

        /// <summary>
        /// Starts the free practice
        /// </summary>
        private void StartFreePractice()
        {
            MatchSetup setup = MatchSetup.ForMode(PoolGameMode.Practice, RulesMode.FreePractice, AIDifficulty.Intermediate);
            setup.Player1Name = _config.Profile.PlayerName; setup.Player1IsAI = false; setup.Player2IsAI = false; setup.TrainingMode = true;
            setup.RuleConfig = RulesConfig.ForMode(RulesMode.FreePractice);
            _game.NewMatch(setup, _config.Profile, _config.Settings);
            ResetRoundState(); _screen = PoolScreen.Game; _lastHistoryCount = 0;
            ShowBanner("FREE PRACTICE", new Color(158, 212, 255, 255), 2f);
        }

        /// <summary>
        /// Starts the career stage
        /// </summary>
        private void StartCareerStage()
        {
            PoolProfile profile = _config.Profile; profile.EnsureDefaults();
            MatchSetup setup = CareerManager.CreateSetup(profile, out CareerStageDef stage);
            if (setup == null) { ShowToast("Career complete! Start a tournament or customize your legend.", new Color(255, 220, 140, 255)); return; }
            setup.Seed = 20260501 + profile.CareerStageIndex * 97;
            _selectedMode = PoolGameMode.Career; _selectedRules = stage.Rules; _selectedDifficulty = stage.Difficulty;
            _game.NewMatch(setup, profile, _config.Settings);
            ResetRoundState(); _screen = PoolScreen.Game; _lastHistoryCount = 0;
            ShowBanner("CAREER: " + stage.Title.ToUpperInvariant(), new Color(255, 214, 120, 255), 2.2f);
        }

        /// <summary>
        /// Starts the tournament using the specified size
        /// </summary>
        /// <param name="size">The size</param>
        private void StartTournament(int size)
        {
            PoolProfile profile = _config.Profile; profile.EnsureDefaults();
            profile.ActiveTournament = TournamentManager.Create(profile, size, _tournamentDifficulty, _tournamentRules, null, 700 + profile.TournamentsCompleted * 37);
            PoolSaveSystem.SaveProfile(_config.Directory, profile, out _);
            _tournamentSize = size;
            Sfx("Audio/challenge_pass.wav", 0.5f);
            ShowToast(profile.ActiveTournament.Name + " started: " + profile.ActiveTournament.Size + " players, " + PoolNames.RulesName(_tournamentRules) + ".", new Color(255, 220, 140, 255), 2.4f);
        }

        /// <summary>
        /// Plays the tournament match
        /// </summary>
        private void PlayTournamentMatch()
        {
            PoolProfile profile = _config.Profile; profile.EnsureDefaults();
            if (profile.ActiveTournament == null || !profile.ActiveTournament.Active) { ShowToast("Start a tournament first.", new Color(255, 180, 100, 255)); return; }
            MatchSetup setup = TournamentManager.CreateMatchSetup(profile, profile.ActiveTournament);
            if (setup == null) { ShowToast("No tournament opponent available.", new Color(255, 180, 100, 255)); return; }
            _selectedMode = PoolGameMode.Tournament; _selectedRules = profile.ActiveTournament.Rules; _selectedDifficulty = setup.Difficulty;
            _game.NewMatch(setup, profile, _config.Settings);
            ResetRoundState(); _screen = PoolScreen.Game; _lastHistoryCount = 0;
            ShowBanner(profile.ActiveTournament.RoundName.ToUpperInvariant() + "  vs " + setup.Player2Name.ToUpperInvariant(), new Color(255, 214, 120, 255), 2.4f);
        }

        /// <summary>
        /// Starts the training index using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        private void StartTrainingIndex(int index)
        {
            _game.StartTraining(_config.Profile, index, _config.Settings);
            ResetRoundState(); _screen = PoolScreen.Game; _lastHistoryCount = 0;
            ShowBanner("TRAINING: " + _game.Training.Current.Name.ToUpperInvariant(), new Color(158, 212, 255, 255), 2f);
        }

        /// <summary>
        /// Starts the challenge index using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        private void StartChallengeIndex(int index)
        {
            _game.StartChallenge(_config.Profile, index, _config.Settings);
            ResetRoundState(); _screen = PoolScreen.Game; _lastHistoryCount = 0;
            ShowBanner("CHALLENGE: " + _game.Challenges.Current.Name.ToUpperInvariant(), new Color(255, 214, 120, 255), 2f);
        }

        /// <summary>
        /// Plays the scenario using the specified scenario
        /// </summary>
        /// <param name="scenario">The scenario</param>
        /// <param name="versusAi">The versus ai</param>
        private void PlayScenario(PoolScenario scenario, bool versusAi)
        {
            if (scenario == null) return;
            _game.StartScenario(scenario, versusAi, _config.Profile, _config.Settings);
            ResetRoundState(); _screen = PoolScreen.Game; _lastHistoryCount = 0;
            ShowBanner("SCENARIO: " + scenario.Name.ToUpperInvariant(), new Color(158, 212, 255, 255), 2f);
        }

        /// <summary>
        /// Restarts the current match
        /// </summary>
        private void RestartCurrentMatch()
        {
            if (_game.TrainingActive && _game.Training != null) StartTrainingIndex(_game.Training.CurrentIndex);
            else if (_game.ChallengeActive && _game.Challenges != null) StartChallengeIndex(_game.Challenges.CurrentIndex);
            else { _game.RestartMatch(); ResetRoundState(); _screen = PoolScreen.Game; _lastHistoryCount = 0; ShowBanner("RACK RESET", new Color(158, 212, 255, 255), 1.6f); }
        }

        /// <summary>
        /// Exits the to menu
        /// </summary>
        private void ExitToMenu()
        {
            if (_game.Match != null && _game.Setup.Mode != PoolGameMode.Practice && !_game.Match.GameOver && !_game.TrainingActive && !_game.ChallengeActive)
                PoolSaveSystem.SaveAutoMatch(_config.Directory, _game.CreateSnapshot(), out _);
            _config.SaveProfile(); _config.SaveSettings();
            _paused = false; _screen = PoolScreen.MainMenu; _screenFade = 0.7f;
        }

        /// <summary>
        /// Dismisses the result and go using the specified target
        /// </summary>
        /// <param name="target">The target</param>
        /// <param name="trainingTab">The training tab</param>
        private void DismissResultAndGo(PoolScreen target, int trainingTab = 0)
        {
            _resultDismissed = true; _paused = false; _trainingTab = trainingTab; GoToScreen(target);
        }

        // ------------------------------------------------------------------
        //  Table click resolution (called from DrawGame after UI buttons had priority)
        // ------------------------------------------------------------------

        /// <summary>
        /// Resolves the pending table click
        /// </summary>
        private void ResolvePendingTableClick()
        {
            if (!_pendingTableClick) return;
            _pendingTableClick = false;
            if (!_leftPressed) return; // consumed by a HUD/panel button
            _leftPressed = false;
            if (_screen != PoolScreen.Game || _paused || _game.Match == null || _game.Match.GameOver || _game.IsAiTurn || _game.IsShotInProgress || IsResultOverlayVisible()) return;
            TableLayout layout = GetTableLayout();
            float wx = layout.WorldX(_pendingClickX), wy = layout.WorldY(_pendingClickY);
            if (_game.IsBallInHand)
            {
                if (_game.PlaceCueBall(wx, wy)) Sfx("Audio/ball_place.wav", 0.55f);
                return;
            }
            _game.AimAt(wx, wy);
            ShootCurrent();
        }

        /// <summary>
        /// Shoots the current
        /// </summary>
        /// <returns>The ok</returns>
        private bool ShootCurrent()
        {
            if (_game.Match == null || _game.Match.GameOver || _game.IsAiTurn || _game.IsShotInProgress) return false;
            int calledBall = -1, calledPocket = -1;
            if (_game.Rules.Mode == RulesMode.TenBall && _game.Match.Config.CallShot)
            {
                FirstCollisionPrediction fc = _game.PredictFirstCollision();
                TrajectoryPrediction full = _game.PredictTrajectory();
                calledBall = fc.ObjectBallId;
                calledPocket = full.PredictedObjectPocket >= 0 ? full.PredictedObjectPocket : fc.PredictedObjectPocket;
                if (calledBall < 0) { List<int> legal = _game.GetLegalTargetBallIds(); if (legal.Count > 0) calledBall = legal[0]; }
                if (calledPocket < 0) calledPocket = NearestPocketToBall(calledBall);
            }
            if (_game.Match.IsBreak) Sfx("Audio/break_rack.wav", 0.65f);
            bool ok = _game.Shoot(_game.AimAngle, _game.CurrentPower, _game.SideSpin, _game.TopSpin, _game.Masse, calledBall, calledPocket);
            if (ok) { _pendingTableClick = false; }
            return ok;
        }

        /// <summary>
        /// Nearests the pocket to ball using the specified ball id
        /// </summary>
        /// <param name="ballId">The ball id</param>
        /// <returns>The best</returns>
        private int NearestPocketToBall(int ballId)
        {
            if (ballId < 0 || _game.Physics == null) return -1;
            PoolBall b = _game.Physics.GetBall(ballId);
            if (b == null) return -1;
            int best = -1; float bestD = float.MaxValue;
            for (int i = 0; i < _game.Physics.Table.Pockets.Length; i++)
            {
                PocketDef p = _game.Physics.Table.Pockets[i];
                float d = PoolMath.Length(p.X - b.X, p.Y - b.Y);
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        // ------------------------------------------------------------------
        //  Save / load
        // ------------------------------------------------------------------

        /// <summary>
        /// Saves the match slot using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <returns>The ok</returns>
        private bool SaveMatchSlot(int slot)
        {
            if (_game.Physics == null || _game.Match == null) return false;
            bool ok = PoolSaveSystem.SaveMatch(_config.Directory, slot, _game.CreateSnapshot(), out string err);
            ShowToast(ok ? "Match saved to slot " + slot + "." : err, ok ? new Color(150, 244, 172, 255) : new Color(255, 128, 120, 255));
            Sfx(ok ? "Audio/ui_button.wav" : "Audio/foul.wav", 0.5f);
            return ok;
        }

        /// <summary>
        /// Loads the match slot using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <returns>The bool</returns>
        private bool LoadMatchSlot(int slot)
        {
            PoolMatchSnapshot snap = PoolSaveSystem.LoadMatch(_config.Directory, slot, out string err);
            if (snap == null) { ShowToast(string.IsNullOrEmpty(err) ? "Slot is empty." : err, new Color(255, 140, 132, 255)); Sfx("Audio/foul.wav", 0.45f); return false; }
            return ApplyLoadedSnapshot(snap);
        }

        /// <summary>
        /// Loads the auto match
        /// </summary>
        /// <returns>The bool</returns>
        private bool LoadAutoMatch()
        {
            PoolMatchSnapshot snap = PoolSaveSystem.LoadAutoMatch(_config.Directory, out string err);
            if (snap == null) { ShowToast(string.IsNullOrEmpty(err) ? "No autosave found." : err, new Color(255, 180, 100, 255)); return false; }
            return ApplyLoadedSnapshot(snap);
        }

        /// <summary>
        /// Applies the loaded snapshot using the specified snap
        /// </summary>
        /// <param name="snap">The snap</param>
        /// <returns>The bool</returns>
        private bool ApplyLoadedSnapshot(PoolMatchSnapshot snap)
        {
            if (!_game.LoadSnapshot(snap, _config.Profile, _config.Settings)) { ShowToast("Could not load match.", new Color(255, 140, 132, 255)); return false; }
            ResetRoundState(); _screen = PoolScreen.Game; _lastHistoryCount = _game.History.Count;
            ShowBanner("MATCH LOADED", new Color(158, 212, 255, 255), 1.8f); Sfx("Audio/ball_place.wav", 0.5f);
            return true;
        }

        // ------------------------------------------------------------------
        //  Input
        // ------------------------------------------------------------------

        /// <summary>
        /// Ons the game key pressed using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {
            if (key == ConsoleKey.F11)
            {
                if (Context?.GraphicManager != null) Context.GraphicManager.SetFullscreen(!Context.GraphicManager.IsFullscreen);
                return;
            }
            _keysDown.Add(key);
            if (_editingName >= 0)
            {
                HandleNameKey(key);
                return;
            }
            if (_screen == PoolScreen.MainMenu)
            {
                if (key == ConsoleKey.Escape) Context?.Exit();
                return;
            }
            if (_screen == PoolScreen.Options) { if (key == ConsoleKey.Escape) { _config.SaveSettings(); GoToScreen(_optionsReturn); } return; }
            if (_screen == PoolScreen.LoadGame) { if (key == ConsoleKey.Escape) GoToScreen(_loadReturn == PoolScreen.Game ? PoolScreen.Game : PoolScreen.MainMenu); return; }
            if (_screen == PoolScreen.ModeSelect || _screen == PoolScreen.DifficultySelect || _screen == PoolScreen.PlayerSelect || _screen == PoolScreen.MatchSetup)
            {
                if (key == ConsoleKey.Escape) BackFromSetup();
                return;
            }
            if (_screen == PoolScreen.Career || _screen == PoolScreen.Tournaments || _screen == PoolScreen.Training || _screen == PoolScreen.Editor || _screen == PoolScreen.Statistics || _screen == PoolScreen.Customization)
            {
                if (key == ConsoleKey.Escape) GoToScreen(PoolScreen.MainMenu);
                return;
            }
            if (_screen != PoolScreen.Game || _game.Match == null) return;
            if (key == ConsoleKey.Escape) { if (IsResultOverlayVisible()) { } else { _paused = !_paused; Sfx("Audio/ui_button.wav", 0.3f); } return; }
            if (_paused || IsResultOverlayVisible()) return;
            if (key == ConsoleKey.Spacebar) { ShootCurrent(); return; }
            if (key == ConsoleKey.T) { CycleAimHelp(); return; }
            if (key == ConsoleKey.G) { _game.SetSpin(0f, 0f, 0f); ShowToast("Spin reset to centre.", new Color(158, 212, 255, 255), 1.2f); return; }
            if (key == ConsoleKey.D1) { _game.SetPower(0.25f); ShowToast("Power 25%", new Color(158, 212, 255, 255), 1f); return; }
            if (key == ConsoleKey.D2) { _game.SetPower(0.55f); ShowToast("Power 55%", new Color(158, 212, 255, 255), 1f); return; }
            if (key == ConsoleKey.D3) { _game.SetPower(0.85f); ShowToast("Power 85%", new Color(158, 212, 255, 255), 1f); return; }
            if (key == ConsoleKey.F5) { SaveMatchSlot(1); return; }
            if (key == ConsoleKey.F9) { LoadMatchSlot(1); return; }
            if (key == ConsoleKey.P) { _game.SetPower(_game.CurrentPower + 0.04f); return; }
            if (key == ConsoleKey.O) { _game.SetPower(_game.CurrentPower - 0.04f); return; }
        }

        /// <summary>
        /// Ons the game key released using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        protected override void OnGameKeyReleased(ConsoleKey key)
        {
            _keysDown.Remove(key);
        }

        /// <summary>
        /// Handles the name key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandleNameKey(ConsoleKey key)
        {
            if (key == ConsoleKey.Backspace)
            {
                string s = CurrentEditingName();
                if (!string.IsNullOrEmpty(s)) CurrentEditingNameSet(s.Substring(0, s.Length - 1));
                return;
            }
            if (key == ConsoleKey.Enter || key == ConsoleKey.Tab || key == ConsoleKey.Escape) { _editingName = -1; return; }
            if (key == ConsoleKey.Spacebar) { string s = CurrentEditingName(); if (s.Length < 18) CurrentEditingNameSet(s + " "); return; }
            if (key >= ConsoleKey.A && key <= ConsoleKey.Z) { string s = CurrentEditingName(); if (s.Length < 18) CurrentEditingNameSet(s + (char)('A' + (int)(key - ConsoleKey.A))); return; }
            if (key >= ConsoleKey.D0 && key <= ConsoleKey.D9) { string s = CurrentEditingName(); if (s.Length < 18) CurrentEditingNameSet(s + (char)('0' + (int)(key - ConsoleKey.D0))); return; }
        }

        /// <summary>
        /// Currents the editing name
        /// </summary>
        /// <returns>The string</returns>
        private string CurrentEditingName()
        {
            switch (_editingName) { case 1: return _p2Name; case 2: return _p3Name; default: return _p1Name; }
        }

        /// <summary>
        /// Currents the editing name set using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        private void CurrentEditingNameSet(string value)
        {
            switch (_editingName)
            {
                case 1: _p2Name = value; break;
                case 2: _p3Name = value; break;
                default: _p1Name = value; _config.Profile.PlayerName = string.IsNullOrWhiteSpace(value) ? "Player 1" : value; break;
            }
        }

        /// <summary>
        /// Backs the from setup
        /// </summary>
        private void BackFromSetup()
        {
            switch (_screen)
            {
                case PoolScreen.ModeSelect: GoToScreen(PoolScreen.MainMenu); break;
                case PoolScreen.PlayerSelect: GoToScreen(PoolScreen.ModeSelect); break;
                case PoolScreen.DifficultySelect: GoToScreen(PoolScreen.PlayerSelect); break;
                case PoolScreen.MatchSetup: GoToScreen(PoolScreen.DifficultySelect); break;
                default: GoToScreen(PoolScreen.MainMenu); break;
            }
        }

        /// <summary>
        /// Cycles the aim help
        /// </summary>
        private void CycleAimHelp()
        {
            _config.Settings.AimHelp = (AimHelpMode)(((int)_config.Settings.AimHelp + 1) % 5);
            _config.SaveSettings(); _cachedPrediction = null; _predictionKey = string.Empty;
            ShowToast("Aim help: " + PoolNames.HelpName(_config.Settings.AimHelp), new Color(255, 220, 140, 255), 1.8f);
            Sfx("Audio/aim_tick.wav", 0.5f);
        }

        // ------------------------------------------------------------------
        //  Shared gameplay calls used by render overlays
        // ------------------------------------------------------------------

        /// <summary>
        /// Toggles the pause
        /// </summary>
        private void TogglePause() { _paused = !_paused; Sfx("Audio/ui_button.wav", 0.3f); }
    }
}
